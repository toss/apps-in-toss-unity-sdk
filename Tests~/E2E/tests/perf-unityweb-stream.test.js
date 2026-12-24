// @ts-check
import { test, expect } from '@playwright/test';
import * as fs from 'fs';
import * as http from 'http';
import * as path from 'path';
import * as zlib from 'zlib';
import { fileURLToPath } from 'url';

/**
 * Apps in Toss Unity SDK — Decompression Fallback(.unityweb) wasm 스트리밍 컴파일 검증
 *
 * index.html 의 AIT-WASM-LOAD 마커 블록만 잘라 합성 페이지에서 실행한다(Unity 빌드 불필요).
 * 로더 동작은 페이지 스크립트가 흉내 낸다: fetch(codeUrl) → 본문을 ArrayBuffer 로 받고(= 로더가 받는 wasmBinary)
 * → config.instantiateWasm.call({ wasmBinary }, imports, receive) 를 부른다(emscripten 은 Module.instantiateWasm(...) 으로 부른다).
 *
 *  A) Content-Encoding: br 로 서빙(브라우저가 풀어 줌) → mode 'unityweb-stream', 로더에는 빈 본문, 인스턴스화 성공, 서버 요청 1회
 *  B) Content-Encoding 없이 Unity 압축 마커 본문 → 기존 경로('unityweb', jsDecompress=true), 로더는 원본 바이트 전부를 받음
 *  C) 기능 플래그 off(__AIT_PERF.unitywebWasmStream=false) + br → 래퍼 미설치, 로더가 풀린 wasm 전체를 받음
 *  D) br 이지만 \0asm 뒤가 깨진 wasm → 스트리밍 컴파일 실패, __AIT_WASM_STREAMING_FALLBACK__ 기록
 *  E) 프리웜 진입점(__AIT_UNITYWEB_WASM.prewarm) 이 먼저 컴파일하면 로더 요청은 빈 본문이고 서버 요청은 1회
 */

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const INDEX_HTML = fs.readFileSync(path.resolve(__dirname, '../../../WebGLTemplates/AITTemplate/index.html'), 'utf8');

function extractBlock(name) {
  const begin = `/* ${name}:BEGIN */`;
  const end = `/* ${name}:END */`;
  const b = INDEX_HTML.indexOf(begin);
  const e = INDEX_HTML.indexOf(end);
  if (b < 0 || e < b) throw new Error(`index.html 에 ${name} 마커 블록이 없다`);
  return INDEX_HTML.slice(b + begin.length, e);
}
const WASM_LOAD_BLOCK = extractBlock('AIT-WASM-LOAD');

// (module (func (export "f") (result i32) i32.const 42)) — compileStreaming 이 받아들이는 최소 모듈.
const WASM = Buffer.from([
  0x00, 0x61, 0x73, 0x6d, 0x01, 0x00, 0x00, 0x00,
  0x01, 0x05, 0x01, 0x60, 0x00, 0x01, 0x7f,
  0x03, 0x02, 0x01, 0x00,
  0x07, 0x05, 0x01, 0x01, 0x66, 0x00, 0x00,
  0x0a, 0x06, 0x01, 0x04, 0x00, 0x41, 0x2a, 0x0b,
]);
const BROKEN_WASM = Buffer.concat([WASM.subarray(0, 8), Buffer.from([0x01, 0x7f, 0x7f, 0x7f, 0x7f, 0x7f])]);
const MARKER_BODY = Buffer.concat([Buffer.from('UnityWeb Compressed Content (brotli)\0', 'latin1'), WASM]);

/** 합성 페이지: 마커 블록 실행 뒤 로더 흉내를 돌리고 결과를 window.__result 에 둔다. */
function pageHtml() {
  return `<!DOCTYPE html><html><head><meta charset="utf-8"><script>
  var q = new URLSearchParams(location.search);
  window.__AIT_PERF = q.get('flag') === 'off' ? { unitywebWasmStream: false } : {};
  window.__marks = [];
  window.__aitMark = function (n) { window.__marks.push(n); };
  window.__banners = [];
  var unityShowBanner = function (m) { window.__banners.push(String(m)); };
  var config = { codeUrl: 'Build/a.wasm.unityweb' };
  var aitWasmPath = window.__AIT_WASM_PATH = { ce: null, ct: null, mode: 'pending', jsDecompress: null, enc: -1, dec: -1 };
  function aitWasmPathLog() {}
  ${WASM_LOAD_BLOCK}
  window.__result = null;
  window.__runLoader = function (prewarmFirst) {
    var pre = prewarmFirst ? window.__AIT_UNITYWEB_WASM.prewarm() : Promise.resolve(null);
    return pre.then(function (m) {
      var res = { prewarmModule: !!m };
      return fetch(config.codeUrl, { credentials: 'same-origin' }).then(function (r) {
        res.loaderStatus = r.status;
        return r.arrayBuffer();
      }).then(function (buf) {
        res.loaderBytes = buf.byteLength;
        // 로더가 JS 로 푸는 경로 흉내: 마커 본문이면 마커 뒤 wasm 을 wasmBinary 로 준다.
        var u8 = new Uint8Array(buf);
        var wasmBinary = u8;
        if (u8.length > 36 && String.fromCharCode.apply(null, u8.subarray(0, 8)) === 'UnityWeb') wasmBinary = u8.subarray(37);
        // instantiateWasm 훅이 없으면 emscripten 기본 경로(wasmBinary 직접 인스턴스화)를 탄다.
        if (!config.instantiateWasm) {
          return WebAssembly.instantiate(wasmBinary, {}).then(function (r) {
            res.instantiated = true; res.answer = r.instance.exports.f(); return res;
          });
        }
        return new Promise(function (resolve) {
          var timer = setTimeout(function () { res.instantiated = false; resolve(res); }, 4000);
          config.instantiateWasm.call({ wasmBinary: wasmBinary }, {}, function (instance) {
            clearTimeout(timer);
            res.instantiated = true;
            try { res.answer = instance.exports.f(); } catch (e) { res.answer = 'err:' + e; }
            resolve(res);
          });
        });
      });
    });
  };
</script></head><body></body></html>`;
}

/** @param {'br'|'marker'|'broken-br'} mode */
async function startServer(mode) {
  const hits = { code: 0 };
  const html = pageHtml();
  const server = http.createServer((req, res) => {
    const u = new URL(req.url || '/', 'http://x');
    if (u.pathname === '/Build/a.wasm.unityweb') {
      hits.code++;
      if (mode === 'br') {
        const body = zlib.brotliCompressSync(WASM);
        res.writeHead(200, { 'Content-Type': 'application/octet-stream', 'Content-Encoding': 'br', 'Content-Length': String(body.length) });
        res.end(body);
      } else if (mode === 'broken-br') {
        const body = zlib.brotliCompressSync(BROKEN_WASM);
        res.writeHead(200, { 'Content-Type': 'application/octet-stream', 'Content-Encoding': 'br', 'Content-Length': String(body.length) });
        res.end(body);
      } else {
        res.writeHead(200, { 'Content-Type': 'application/octet-stream', 'Content-Length': String(MARKER_BODY.length) });
        res.end(MARKER_BODY);
      }
      return;
    }
    res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' });
    res.end(html);
  });
  await new Promise((r) => server.listen(0, '127.0.0.1', () => r(undefined)));
  const port = /** @type {import('net').AddressInfo} */ (server.address()).port;
  return { url: `http://127.0.0.1:${port}/`, hits, close: () => new Promise((r) => server.close(() => r(undefined))) };
}

test.describe('.unityweb wasm 스트리밍 컴파일', () => {
  test('A) 브라우저가 br 을 풀어 주면 스트리밍 컴파일하고 로더에는 빈 본문', async ({ page }) => {
    const srv = await startServer('br');
    try {
      await page.goto(srv.url);
      const res = await page.evaluate(() => /** @type {any} */ (window).__runLoader(false));
      expect(res.loaderBytes).toBe(0);
      expect(res.loaderStatus).toBe(200);
      expect(res.instantiated).toBe(true);
      expect(res.answer).toBe(42);
      const wp = await page.evaluate(() => /** @type {any} */ (window).__AIT_WASM_PATH);
      expect(wp.mode).toBe('unityweb-stream');
      expect(wp.jsDecompress).toBe(false);
      expect(wp.ce).toBe('br');
      expect(await page.evaluate(() => /** @type {any} */ (window).__AIT_WASM_STREAMING_FALLBACK__)).toBeUndefined();
      expect(srv.hits.code).toBe(1);
    } finally { await srv.close(); }
  });

  test('B) Content-Encoding 없이 Unity 마커 본문이면 기존 경로 그대로', async ({ page }) => {
    const srv = await startServer('marker');
    try {
      await page.goto(srv.url);
      const res = await page.evaluate(() => /** @type {any} */ (window).__runLoader(false));
      expect(res.loaderBytes).toBe(MARKER_BODY.length);
      expect(res.instantiated).toBe(true);
      expect(res.answer).toBe(42);
      const wp = await page.evaluate(() => /** @type {any} */ (window).__AIT_WASM_PATH);
      expect(wp.mode).toBe('unityweb');
      expect(wp.jsDecompress).toBe(true);
      expect(srv.hits.code).toBe(1);
    } finally { await srv.close(); }
  });

  test('C) 플래그 off 면 래퍼를 설치하지 않아 로더가 풀린 wasm 전체를 받는다', async ({ page }) => {
    const srv = await startServer('br');
    try {
      await page.goto(srv.url + '?flag=off');
      const res = await page.evaluate(() => /** @type {any} */ (window).__runLoader(false));
      expect(res.loaderBytes).toBe(WASM.length);
      expect(res.instantiated).toBe(true);
      expect(res.answer).toBe(42);
      expect(await page.evaluate(() => /** @type {any} */ (window).__AIT_WASM_PATH.mode)).toBe('unityweb');
      expect(await page.evaluate(() => typeof (/** @type {any} */ (window)).__AIT_UNITYWEB_WASM)).toBe('undefined');
      expect(srv.hits.code).toBe(1);
    } finally { await srv.close(); }
  });

  test('D) 스트리밍 컴파일이 실패하면 사유를 남기고 재다운로드로 복구를 시도한다', async ({ page }) => {
    const srv = await startServer('broken-br');
    try {
      await page.goto(srv.url);
      const res = await page.evaluate(() => /** @type {any} */ (window).__runLoader(false));
      expect(res.loaderBytes).toBe(0);
      // 재다운로드한 바이트도 깨져 있으므로 최종 인스턴스화는 실패하지만, 복구 경로(codeUrl 재요청)를 탔다.
      expect(res.instantiated).toBe(false);
      expect(await page.evaluate(() => /** @type {any} */ (window).__AIT_WASM_STREAMING_FALLBACK__)).toBe('unityweb-stream-compile-failed');
      expect(srv.hits.code).toBe(2);
      expect(await page.evaluate(() => /** @type {any} */ (window).__banners.length)).toBe(1);
    } finally { await srv.close(); }
  });

  test('E) 프리웜 진입점이 먼저 컴파일하면 로더 요청은 빈 본문이고 서버 요청은 1회', async ({ page }) => {
    const srv = await startServer('br');
    try {
      await page.goto(srv.url);
      const res = await page.evaluate(() => /** @type {any} */ (window).__runLoader(true));
      expect(res.prewarmModule).toBe(true);
      expect(res.loaderBytes).toBe(0);
      expect(res.instantiated).toBe(true);
      expect(res.answer).toBe(42);
      expect(srv.hits.code).toBe(1);
    } finally { await srv.close(); }
  });

  test('E2) 프리웜이 마커 본문을 만나면 null 이고 로더가 정상 경로로 새로 받는다', async ({ page }) => {
    const srv = await startServer('marker');
    try {
      await page.goto(srv.url);
      const res = await page.evaluate(() => /** @type {any} */ (window).__runLoader(true));
      expect(res.prewarmModule).toBe(false);
      expect(res.loaderBytes).toBe(MARKER_BODY.length);
      expect(res.instantiated).toBe(true);
      expect(res.answer).toBe(42);
      expect(srv.hits.code).toBe(2);
    } finally { await srv.close(); }
  });
});
