// @ts-check
import { test, expect } from '@playwright/test';
import * as fs from 'fs';
import * as http from 'http';
import * as os from 'os';
import * as path from 'path';
import * as zlib from 'zlib';
import { createRequire } from 'module';
import { fileURLToPath } from 'url';

/**
 * Apps in Toss Unity SDK — .unityweb(Unity 마커 brotli) 코덱(Editor/FrameworkPatch~/ait-unityweb-codec.cjs) 검증
 *
 * 빌드 없이 돈다. 테스트용 원문을 테스트 안에서 만들고 공용 인코더를 그대로 호출한다. 설치된 Unity 가 있으면
 * 실제 로더(UnityLoader.js)의 hasUnityMarker 와 번들 JS 디코더(Brotli.js)로도 확인한다(없으면 그 항목만 건너뜀).
 * Unity 원본 텍스트는 저장소에 복사하지 않고 실행 때 설치본에서 읽기만 한다.
 *
 *  A) 합성 원문: 인코딩 결과가 Node 해제 일치 · 마커 판정 · (있으면) Unity JS 디코더 일치
 *  B) 원문 1바이트 변경본도 같은 확인
 *  C) lgwin 별 WBITS 헤더 길이(1/4/7비트)를 모두 거쳐도 통과
 *  D) 설치된 모든 Unity 로더의 hasUnityMarker 가 true, 마커 없는 일반 brotli 는 false
 *  E) 마커 없는 입력은 decode 가 던진다
 *  F) 실제 샘플(로컬 빌드 산출물이 있을 때): 그대로 재압축해도 같고, 1바이트 변경본도 통과
 *  G) Chromium 이 Content-Encoding: br 로 마커 본문을 풀어도 원문과 같다(표준 디코더가 메타데이터 블록을 건너뛴다)
 */

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const require = createRequire(import.meta.url);
const codec = require(path.resolve(__dirname, '../../../Editor/FrameworkPatch~/ait-unityweb-codec.cjs'));

/** 설치된 Unity 의 UnityLoader 디렉토리들(UNITY_LOADER_DIR 로 하나 지정할 수도 있다). */
function findLoaderDirs() {
  const dirs = [];
  if (process.env.UNITY_LOADER_DIR) dirs.push(process.env.UNITY_LOADER_DIR);
  const hub = '/Applications/Unity/Hub/Editor';
  try {
    for (const v of fs.readdirSync(hub)) {
      const d = path.join(hub, v, 'PlaybackEngines/WebGLSupport/BuildTools/UnityLoader');
      if (fs.existsSync(path.join(d, 'UnityLoader.js')) && fs.existsSync(path.join(d, 'Brotli.js'))) dirs.push(d);
    }
  } catch { /* Unity 미설치 */ }
  return dirs;
}
const LOADER_DIRS = findLoaderDirs();

/** 실제 로더의 br.hasUnityMarker 를 꺼내 함수로 만든다(마지막 hasUnityMarker 가 br 쪽). */
function loadRealHasUnityMarker(loaderDir) {
  const src = fs.readFileSync(path.join(loaderDir, 'UnityLoader.js'), 'utf8');
  const start = src.lastIndexOf('hasUnityMarker: function');
  const end = src.indexOf('\n      },', start);
  if (start < 0 || end < 0) throw new Error('hasUnityMarker 를 찾지 못함: ' + loaderDir);
  // 로더 원문은 commentOffset 을 var 없이 쓰므로 sloppy 모드로 만든다.
  return new Function('return {' + src.slice(start, end + '\n      }'.length) + '}')().hasUnityMarker;
}

function synthetic(seed) {
  const lines = [];
  for (let i = 0; i < 6000; i++) lines.push(`function f${i}(a,b){return a*${seed + i}+b}`);
  return Buffer.from(lines.join('\n') + '\n', 'utf8');
}

function flipByte(buf, at) {
  const c = Buffer.from(buf);
  c[at] ^= 1;
  return c;
}

/** 공용 검증. Unity JS 디코더가 있는 첫 로더로 풀어 비교하고, 못 찾으면 'skipped'. */
function expectEncodable(original, opts = {}) {
  const unityBrotliPath = LOADER_DIRS.length ? path.join(LOADER_DIRS[0], 'Brotli.js') : undefined;
  const r = codec.encodeWithMarker(original, { unityBrotliPath, ...opts });
  expect(r.verify.nodeOk).toBe(true);
  expect(r.verify.markerOk).toBe(true);
  expect(r.verify.unity).toBe(unityBrotliPath ? 'ok' : 'skipped');
  expect(Buffer.compare(zlib.brotliDecompressSync(r.data), original)).toBe(0);
  expect(Buffer.compare(codec.decode(r.data), original)).toBe(0);
  return r;
}

test.describe('.unityweb 코덱', () => {
  test('A) 합성 원문: 마커 재부착 결과가 세 검증을 통과한다', () => {
    const r = expectEncodable(synthetic(1));
    // 마커 접두부 뒤에 코멘트 36바이트가 온다.
    const prefix = codec.buildPrefix(codec.readWbits(r.data[0]));
    expect(Buffer.compare(r.data.subarray(0, prefix.length), prefix)).toBe(0);
    expect(r.data.subarray(prefix.length - 36, prefix.length).toString('latin1')).toBe(codec.COMMENT);
  });

  test('B) 1바이트를 바꾼 원문도 통과한다', () => {
    const base = synthetic(2);
    expectEncodable(base);
    expectEncodable(flipByte(base, 1000));
  });

  for (const lgwin of [10, 16, 17, 18, 22, 24]) {
    test(`C) lgwin=${lgwin}: WBITS 헤더 길이가 달라도 통과한다`, () => {
      const r = expectEncodable(synthetic(3), { lgwin });
      expect(r.lgwin).toBe(lgwin);
    });
  }

  test('D) 설치된 모든 Unity 로더가 마커를 인정하고 일반 brotli 는 거부한다', () => {
    test.skip(LOADER_DIRS.length === 0, '설치된 Unity 로더를 찾지 못함(UNITY_LOADER_DIR 로 지정 가능)');
    const original = synthetic(4);
    for (const dir of LOADER_DIRS) {
      const realHas = loadRealHasUnityMarker(dir);
      const r = codec.encodeWithMarker(original, { unityBrotliPath: path.join(dir, 'Brotli.js') });
      expect(realHas(r.data), `${dir}: 마커 판정`).toBeTruthy();
      expect(realHas(zlib.brotliCompressSync(original)), `${dir}: 일반 brotli`).toBeFalsy();
      const dec = codec.loadUnityDecoder(path.join(dir, 'Brotli.js'));
      expect(dec, `${dir}: Unity JS 디코더`).toBeTruthy();
      const out = dec(new Uint8Array(r.data));
      expect(Buffer.compare(Buffer.from(out), original), `${dir}: JS 디코더 결과`).toBe(0);
    }
  });

  test('E) 마커 없는 입력은 decode 가 던지고 hasUnityMarker 는 false', () => {
    const plain = zlib.brotliCompressSync(synthetic(5));
    expect(codec.hasUnityMarker(plain)).toBe(false);
    expect(() => codec.decode(plain)).toThrow();
    expect(codec.hasUnityMarker(Buffer.alloc(0))).toBe(false);
  });

  test('F) 실제 샘플(로컬 빌드 산출물): 그대로 재압축·1바이트 변경 모두 통과한다', () => {
    const buildDir = path.join(os.homedir(), '.ait-local-build/e6-stream/webgl-full/Build');
    let sample = null;
    try {
      const f = fs.readdirSync(buildDir).find((n) => n.endsWith('.framework.js.unityweb'));
      if (f) sample = path.join(buildDir, f);
    } catch { /* 샘플 없음 */ }
    test.skip(!sample, '로컬 .framework.js.unityweb 샘플이 없음');
    const orig = fs.readFileSync(/** @type {string} */ (sample));
    expect(codec.hasUnityMarker(orig)).toBe(true);
    const text = codec.decode(orig);
    expectEncodable(text);
    expectEncodable(flipByte(text, 1000));
  });

  test('G) Chromium 이 Content-Encoding: br 로 풀어도 원문과 같다', async ({ page }) => {
    const original = synthetic(6);
    const { data } = codec.encodeWithMarker(original);
    const server = http.createServer((req, res) => {
      if (req.url === '/') {
        res.writeHead(200, { 'Content-Type': 'text/html' });
        res.end('<!DOCTYPE html><html><body></body></html>');
      } else if (req.url === '/a.framework.js.unityweb') {
        res.writeHead(200, { 'Content-Type': 'application/octet-stream', 'Content-Encoding': 'br', 'Content-Length': data.length, 'Cache-Control': 'no-store' });
        res.end(data);
      } else {
        res.writeHead(404);
        res.end();
      }
    });
    await new Promise((resolve) => server.listen(0, '127.0.0.1', () => resolve(undefined)));
    try {
      const port = /** @type {import('net').AddressInfo} */ (server.address()).port;
      await page.goto(`http://127.0.0.1:${port}/`);
      const got = await page.evaluate(async () => {
        const buf = new Uint8Array(await (await fetch('/a.framework.js.unityweb', { cache: 'no-store' })).arrayBuffer());
        return { len: buf.length, text: new TextDecoder().decode(buf) };
      });
      expect(got.len).toBe(original.length);
      expect(got.text).toBe(original.toString('utf8'));
    } finally {
      server.close();
    }
  });
});
