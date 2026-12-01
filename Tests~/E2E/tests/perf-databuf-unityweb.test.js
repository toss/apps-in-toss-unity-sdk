// @ts-check
import { test, expect } from '@playwright/test';
import * as fs from 'fs';
import * as http from 'http';
import * as path from 'path';
import * as zlib from 'zlib';
import { fileURLToPath } from 'url';

/**
 * Apps in Toss Unity SDK — Decompression Fallback(.unityweb) data 재포장(ait-databuf.js) 검증
 *
 * Unity 빌드 없이 Chromium + 로컬 HTTP 서버로 돈다. 로더의 fetch(dataUrl) 를 페이지 스크립트가 흉내 낸다
 * (응답 Content-Length 와 본문 바이트를 읽어 window.__result 에 둔다).
 *
 *  A) 같은 출처, Content-Encoding: br → 브라우저가 풀어 "UnityWebData1.0" 으로 시작 → Content-Length=RAW 로 재포장, 본문 동일
 *  B) Content-Encoding 없이 마커 brotli 본문(Content-Length 있음) → 본문 판별로 compressed, 그대로 통과(로더가 JS 로 해제)
 *  C) Content-Encoding 없이 마커 brotli 본문(청크 전송, Content-Length 없음) → 본문 판별로 compressed, 같은 바이트 그대로
 *  D) 교차 출처 + CE/CL 가 CORS 로 가려진 br 응답 → 본문 판별로 data, 재포장
 *  E) 작은 청크(5바이트씩)로 풀린 data 가 와도 앞 16바이트 판별 + 재포장, 본문 동일
 *  F) exactDataBody=false → 래퍼 미설치
 */

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const DATABUF_SRC = fs.readFileSync(
  path.resolve(__dirname, '../../../WebGLTemplates/AITTemplate/Runtime/ait-databuf.js'),
  'utf8'
);

const MAGIC = Buffer.from('UnityWebData1.0\0', 'latin1');
const RAW_BODY = Buffer.concat([MAGIC, Buffer.alloc(200000, 7), Buffer.from('tail-marker')]);
const RAW = RAW_BODY.length;
// Unity 가 붙이는 마커(brotli 메타데이터 블록) 뒤에 brotli 본문이 오는 모양. 표준 디코더가 마커를 건너뛰므로 서버의 CE br 응답은 마커 없는 일반 brotli 로 만든다.
const MARKER_BODY = Buffer.concat([Buffer.from('UnityWeb Compressed Content (brotli)', 'latin1'), zlib.brotliCompressSync(RAW_BODY)]);
const BR_BODY = zlib.brotliCompressSync(RAW_BODY);

function pageHtml() {
  return `<!DOCTYPE html><html><head><meta charset="utf-8"><script>
  var q = new URLSearchParams(location.search);
  window.__AIT_PERF = { exactDataBody: q.get('exact') !== 'off', dataRawSize: ${RAW}, unityweb: true };
  </script><script src="/ait-databuf.js"></script></head><body><script>
  (async function () {
    var dataUrl = q.get('base') + '/Build/a.data.unityweb';
    window.__AIT_DATABUF.configure({ dataUrl: dataUrl });
    var res = await fetch(dataUrl, { cache: 'no-store' });
    var cl = res.headers.get('content-length');
    var ce = res.headers.get('content-encoding');
    var buf = new Uint8Array(await res.arrayBuffer());
    var hex = Array.prototype.map.call(buf.subarray(0, 40), function (b) { return b.toString(16).padStart(2, '0'); }).join('');
    var sum = 0; for (var i = 0; i < buf.length; i += 997) sum = (sum + buf[i]) | 0;
    window.__result = { cl: cl, ce: ce, len: buf.length, head: hex, sum: sum, state: window.__AIT_DATABUF.getState() };
  })().catch(function (e) { window.__result = { error: String(e && e.message || e) }; });
  </script></body></html>`;
}

function sumOf(/** @type {Buffer} */ b) {
  let s = 0;
  for (let i = 0; i < b.length; i += 997) s = (s + b[i]) | 0;
  return s;
}

/**
 * @param {'br'|'marker'|'marker-chunked'|'raw-chunked'} mode
 * @param {boolean} cors
 */
function startServer(mode, cors) {
  return new Promise((resolve) => {
    const server = http.createServer((req, res) => {
      const u = new URL(req.url || '/', 'http://x');
      if (u.pathname === '/') {
        res.writeHead(200, { 'Content-Type': 'text/html' });
        res.end(pageHtml());
        return;
      }
      if (u.pathname === '/ait-databuf.js') {
        res.writeHead(200, { 'Content-Type': 'text/javascript' });
        res.end(DATABUF_SRC);
        return;
      }
      if (u.pathname === '/Build/a.data.unityweb') {
        /** @type {Record<string,string|number>} */
        const h = { 'Content-Type': 'application/octet-stream', 'Cache-Control': 'no-store' };
        if (cors) h['Access-Control-Allow-Origin'] = '*'; // Expose-Headers 를 일부러 주지 않는다(CE/CL 가 가려진다)
        if (mode === 'br') {
          h['Content-Encoding'] = 'br';
          h['Content-Length'] = BR_BODY.length;
          res.writeHead(200, h);
          res.end(BR_BODY);
        } else if (mode === 'marker') {
          h['Content-Length'] = MARKER_BODY.length;
          res.writeHead(200, h);
          res.end(MARKER_BODY);
        } else if (mode === 'marker-chunked') {
          res.writeHead(200, h); // Content-Length 없음 → chunked
          res.write(MARKER_BODY.subarray(0, 100));
          setTimeout(() => res.end(MARKER_BODY.subarray(100)), 20);
        } else {
          // 풀린 data 를 CE 없이 작은 청크로(앞 16바이트가 여러 청크에 걸친다)
          res.writeHead(200, h);
          let off = 0;
          const tick = () => {
            if (off >= 40) { res.end(RAW_BODY.subarray(40)); return; }
            res.write(RAW_BODY.subarray(off, off + 5));
            off += 5;
            setTimeout(tick, 5);
          };
          tick();
        }
        return;
      }
      res.writeHead(404);
      res.end();
    });
    server.listen(0, '127.0.0.1', () => {
      const addr = /** @type {import('net').AddressInfo} */ (server.address());
      resolve({ server, port: addr.port });
    });
  });
}

/**
 * @param {import('@playwright/test').Page} page
 * @param {string} pageOrigin
 * @param {string} dataBase
 * @param {string} [extra]
 */
async function run(page, pageOrigin, dataBase, extra = '') {
  await page.goto(`${pageOrigin}/?base=${encodeURIComponent(dataBase)}${extra}`);
  await page.waitForFunction(() => /** @type {any} */ (window).__result !== undefined, undefined, { timeout: 15000 });
  return /** @type {any} */ (await page.evaluate(() => /** @type {any} */ (window).__result));
}

test.describe('ait-databuf .unityweb data 재포장', () => {
  test('A) 같은 출처 CE br: 풀린 data 를 Content-Length=RAW 로 재포장한다', async ({ page }) => {
    const { server, port } = await startServer('br', false);
    try {
      const origin = `http://127.0.0.1:${port}`;
      const r = await run(page, origin, origin);
      expect(r.error).toBeUndefined();
      expect(r.state.installed).toBe(true);
      expect(r.state.unityweb).toBe(true);
      expect(r.state.sniff).toBe('data');
      expect(r.state.rewrapped).toBe(1);
      expect(r.cl).toBe(String(RAW));
      expect(r.ce).toBeNull();
      expect(r.len).toBe(RAW);
      expect(r.sum).toBe(sumOf(RAW_BODY));
      expect(Buffer.from(r.head, 'hex').subarray(0, 16).equals(MAGIC)).toBe(true);
    } finally {
      server.close();
    }
  });

  test('B) CE 없음 + 마커 brotli(Content-Length 있음): 건드리지 않는다', async ({ page }) => {
    const { server, port } = await startServer('marker', false);
    try {
      const origin = `http://127.0.0.1:${port}`;
      const r = await run(page, origin, origin);
      expect(r.error).toBeUndefined();
      expect(r.state.installed).toBe(true);
      expect(r.state.sniff).toBe('compressed');
      expect(r.state.rewrapped).toBe(0);
      expect(r.state.lastResult).toBe('skip:unityweb-compressed');
      expect(r.cl).toBe(String(MARKER_BODY.length));
      expect(r.len).toBe(MARKER_BODY.length);
      expect(r.sum).toBe(sumOf(MARKER_BODY));
    } finally {
      server.close();
    }
  });

  test('C) CE 없음 + 마커 brotli(청크 전송): 본문 판별로 compressed, 바이트는 그대로', async ({ page }) => {
    const { server, port } = await startServer('marker-chunked', false);
    try {
      const origin = `http://127.0.0.1:${port}`;
      const r = await run(page, origin, origin);
      expect(r.error).toBeUndefined();
      expect(r.state.sniff).toBe('compressed');
      expect(r.state.rewrapped).toBe(0);
      expect(r.state.lastResult).toBe('skip:unityweb-compressed');
      expect(r.cl).toBeNull();
      expect(r.len).toBe(MARKER_BODY.length);
      expect(r.sum).toBe(sumOf(MARKER_BODY));
      expect(Buffer.from(r.head, 'hex').subarray(0, 8).toString('latin1')).toBe('UnityWeb');
    } finally {
      server.close();
    }
  });

  test('D) 교차 출처 + CE/CL 가려진 br 응답: 본문으로 판별해 재포장한다', async ({ page }) => {
    const data = await startServer('br', true);
    const site = await startServer('br', false);
    try {
      const r = await run(page, `http://127.0.0.1:${site.port}`, `http://127.0.0.1:${data.port}`);
      expect(r.error).toBeUndefined();
      expect(r.state.lastEncoding).toBe(''); // 헤더가 가려져 CE 를 못 봤다
      expect(r.state.lastContentLength).toBe(String(BR_BODY.length)); // Content-Length 는 CORS 안전 목록이라 보이지만 압축 크기다
      expect(r.state.sniff).toBe('data');
      expect(r.state.rewrapped).toBe(1);
      expect(r.cl).toBe(String(RAW));
      expect(r.len).toBe(RAW);
      expect(r.sum).toBe(sumOf(RAW_BODY));
    } finally {
      data.server.close();
      site.server.close();
    }
  });

  test('D2) 교차 출처 + CE/CL 가려진 마커 brotli(청크): 그대로 통과', async ({ page }) => {
    const data = await startServer('marker-chunked', true);
    const site = await startServer('br', false);
    try {
      const r = await run(page, `http://127.0.0.1:${site.port}`, `http://127.0.0.1:${data.port}`);
      expect(r.error).toBeUndefined();
      expect(r.state.sniff).toBe('compressed');
      expect(r.len).toBe(MARKER_BODY.length);
      expect(r.sum).toBe(sumOf(MARKER_BODY));
    } finally {
      data.server.close();
      site.server.close();
    }
  });

  test('E) 작은 청크로 도착해도 앞 16바이트를 모아 판별하고 본문은 동일하다', async ({ page }) => {
    const { server, port } = await startServer('raw-chunked', false);
    try {
      const origin = `http://127.0.0.1:${port}`;
      const r = await run(page, origin, origin);
      expect(r.error).toBeUndefined();
      expect(r.state.sniff).toBe('data');
      expect(r.state.rewrapped).toBe(1);
      expect(r.cl).toBe(String(RAW));
      expect(r.len).toBe(RAW);
      expect(r.sum).toBe(sumOf(RAW_BODY));
    } finally {
      server.close();
    }
  });

  test('F) exactDataBody=false 면 래퍼를 설치하지 않는다', async ({ page }) => {
    const { server, port } = await startServer('br', false);
    try {
      const origin = `http://127.0.0.1:${port}`;
      const r = await run(page, origin, origin, '&exact=off');
      expect(r.error).toBeUndefined();
      expect(r.state.installed).toBe(false);
      expect(r.state.reason).toBe('exactDataBody=off');
      expect(r.len).toBe(RAW); // 브라우저가 푼 본문은 그대로 도착한다
    } finally {
      server.close();
    }
  });
});
