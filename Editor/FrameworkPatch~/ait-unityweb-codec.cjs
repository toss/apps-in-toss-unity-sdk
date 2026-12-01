'use strict';
// -----------------------------------------------------------------------
// ait-unityweb-codec.cjs - Decompression Fallback(.unityweb) 의 Unity 마커 brotli 를 풀고 다시 만드는 코덱
//
// .unityweb 은 "표준 brotli 스트림 앞에 Unity 마커(brotli 메타데이터 meta-block)를 붙인 것"이다. 로더의 hasUnityMarker 가
// 앞 몇 바이트와 36바이트 코멘트를 보고 JS 디컴프레서를 고른다. 표준 디코더(Node zlib, 브라우저 CE)는 메타데이터 블록을 건너뛴다.
// 그래서 풀 때는 Node 로 그냥 풀면 되고, 다시 만들 때는 새 brotli 스트림의 WBITS 헤더 뒤에 같은 접두부를 끼워 넣는다.
//
// 쓰는 곳: AITUnitywebCodec.cs(빌드 때 CLI 로 호출), Tests~/E2E/tests/perf-unityweb-codec.test.js(require).
// CLI: node ait-unityweb-codec.cjs decode <src> <dst>
//      node ait-unityweb-codec.cjs encode <src> <dst> [unityBrotliJsPath]
//   stdout 에 JSON 한 줄({ok, ...}) 을 쓰고, 실패하면 종료 코드 1.
// 의존성은 Node 내장(zlib, fs, path)뿐이다. Unity 원본 소스는 저장소에 두지 않고, 검증용 Unity JS 디코더는 설치된 에디터에서 읽는다.
// -----------------------------------------------------------------------

const zlib = require('zlib');
const fs = require('fs');

const COMMENT = 'UnityWeb Compressed Content (brotli)';

/** 로더 UnityLoader.js 의 decompressors.br.hasUnityMarker 와 같은 판정(재구현). */
function hasUnityMarker(data) {
  if (!data || !data.length) return false;
  const WBITS_length = (data[0] & 0x01) ? ((data[0] & 0x0E) ? 4 : 7) : 1;
  const WBITS = data[0] & ((1 << WBITS_length) - 1);
  const MSKIPBYTES = 1 + ((Math.log(COMMENT.length - 1) / Math.log(2)) >> 3);
  const commentOffset = (WBITS_length + 1 + 2 + 1 + 2 + (MSKIPBYTES << 3) + 7) >> 3;
  if (WBITS === 0x11 || commentOffset > data.length) return false;
  let prefix = WBITS + (((3 << 1) + (MSKIPBYTES << 4) + ((COMMENT.length - 1) << 6)) << WBITS_length);
  for (let i = 0; i < commentOffset; i++, prefix >>>= 8) {
    if (data[i] !== (prefix & 0xFF)) return false;
  }
  return String.fromCharCode.apply(null, data.subarray(commentOffset, commentOffset + COMMENT.length)) === COMMENT;
}

/** brotli 스트림 첫 바이트에서 WBITS 헤더 길이(비트)와 값을 읽는다(로더와 같은 규칙). */
function readWbits(b0) {
  const length = (b0 & 0x01) ? ((b0 & 0x0E) ? 4 : 7) : 1;
  return { length, value: b0 & ((1 << length) - 1) };
}

/** 마커 접두부(WBITS 헤더 + 메타데이터 meta-block 헤더 + 코멘트 36바이트). */
function buildPrefix(wbits) {
  const L = wbits.length;
  const MSKIPBYTES = 1 + ((Math.log(COMMENT.length - 1) / Math.log(2)) >> 3);
  const commentOffset = (L + 1 + 2 + 1 + 2 + (MSKIPBYTES << 3) + 7) >> 3;
  let v = wbits.value + (((3 << 1) + (MSKIPBYTES << 4) + ((COMMENT.length - 1) << 6)) << L);
  const head = Buffer.alloc(commentOffset);
  for (let i = 0; i < commentOffset; i++, v >>>= 8) head[i] = v & 0xFF;
  return Buffer.concat([head, Buffer.from(COMMENT, 'latin1')]);
}

/** 앞 L 비트를 버리고 나머지 비트를 바이트 경계부터 다시 채운다(brotli 는 LSB-first). 길이는 입력과 같고 끝에 패딩 0 이 남을 수 있다. */
function shiftBits(s, L) {
  const out = Buffer.alloc(s.length);
  for (let k = 0; k < s.length; k++) {
    const next = k + 1 < s.length ? s[k + 1] : 0;
    out[k] = ((s[k] >> L) | (next << (8 - L))) & 0xFF;
  }
  return out;
}

function tryDecode(buf) {
  try { return zlib.brotliDecompressSync(buf); } catch (e) { return null; }
}

/** 설치된 Unity 의 Brotli.js(로더가 번들하는 JS 디코더)를 읽어 디코드 함수로 돌려준다. 없거나 못 읽으면 null. */
function loadUnityDecoder(brotliJsPath) {
  if (!brotliJsPath || !fs.existsSync(brotliJsPath)) return null;
  try {
    // 로더는 이 파일을 `require: <함수>` 로 박고 require("decompress.js") 로 꺼낸다. 같은 방식으로 꺼낸다.
    const req = new Function(fs.readFileSync(brotliJsPath, 'utf8') + '\n;return require;')();
    const fn = req('decompress.js');
    return typeof fn === 'function' ? fn : null;
  } catch (e) {
    return null;
  }
}

/** .unityweb(Unity 마커 brotli) 본문을 푼다. 마커가 아니거나 brotli 가 아니면 던진다. */
function decode(buf) {
  if (!hasUnityMarker(buf)) throw new Error('Unity 마커가 없는 입력');
  return zlib.brotliDecompressSync(buf);
}

/**
 * 인코딩 결과를 검증한다. 세 가지가 모두 통과해야 ok.
 *  - nodeOk:  Node 표준 디코더로 원문과 바이트 단위로 같게 풀린다.
 *  - markerOk: 로더 hasUnityMarker 와 같은 판정이 true.
 *  - unity:   'ok' | 'skipped'(Unity JS 디코더를 못 찾음) | 'fail'. 번들 JS 디코더로 풀어 원문과 비교한다.
 */
function verify(original, encoded, opts) {
  const o = opts || {};
  const res = { nodeOk: false, markerOk: false, unity: 'skipped' };
  const back = tryDecode(encoded);
  res.nodeOk = !!back && back.length === original.length && Buffer.compare(back, original) === 0;
  res.markerOk = hasUnityMarker(encoded);
  const dec = o.unityDecoder || loadUnityDecoder(o.unityBrotliPath);
  if (dec) {
    try {
      const out = dec(new Uint8Array(encoded.buffer, encoded.byteOffset, encoded.length));
      const ob = out ? Buffer.from(out.buffer, out.byteOffset, out.length) : null;
      res.unity = ob && ob.length === original.length && Buffer.compare(ob, original) === 0 ? 'ok' : 'fail';
    } catch (e) {
      res.unity = 'fail';
    }
  }
  res.ok = res.nodeOk && res.markerOk && res.unity !== 'fail';
  return res;
}

/**
 * 원문을 brotli q11 로 눌러 Unity 마커를 붙인다. 검증(verify)에 실패하면 던진다(호출부는 원본 유지).
 * opts: { quality=11, lgwin=22, unityBrotliPath, unityDecoder }
 * 반환: { data, wbits, lgwin, verify }
 */
function encodeWithMarker(original, opts) {
  const o = opts || {};
  const quality = o.quality || 11;
  const start = o.lgwin || 22;
  const unityDecoder = o.unityDecoder || loadUnityDecoder(o.unityBrotliPath);
  let lastErr = 'unknown';
  // WBITS==0x11(large window 표식)은 로더가 거부한다. 일반 lgwin 에서는 나오지 않지만 다른 값으로 한 번씩 더 시도한다.
  for (const lgwin of [start, 21, 23, 20, 24]) {
    const S = zlib.brotliCompressSync(original, {
      params: {
        [zlib.constants.BROTLI_PARAM_QUALITY]: quality,
        [zlib.constants.BROTLI_PARAM_LGWIN]: lgwin,
        [zlib.constants.BROTLI_PARAM_SIZE_HINT]: original.length,
      },
    });
    const wbits = readWbits(S[0]);
    if (wbits.value === 0x11) { lastErr = 'WBITS 0x11'; continue; }

    const prefix = buildPrefix(wbits);
    const shifted = shiftBits(S, wbits.length);
    // 끝에 패딩만 남은 0 바이트가 생길 수 있다. N-1 이 같은 원문으로 풀리면 그쪽을 쓴다.
    let body = shifted;
    if (shifted.length > 1 && shifted[shifted.length - 1] === 0) {
      const shorter = shifted.subarray(0, shifted.length - 1);
      const back = tryDecode(Buffer.concat([prefix, shorter]));
      if (back && back.length === original.length && Buffer.compare(back, original) === 0) body = shorter;
    }
    const data = Buffer.concat([prefix, body]);
    const v = verify(original, data, { unityDecoder });
    if (v.ok) return { data, wbits: wbits.value, lgwin, verify: v };
    lastErr = 'verify ' + JSON.stringify(v);
  }
  throw new Error('마커 재부착 검증 실패: ' + lastErr);
}

function main(argv) {
  const [op, src, dst, unityBrotliPath] = argv;
  try {
    const input = fs.readFileSync(src);
    if (op === 'decode') {
      const out = decode(input);
      fs.writeFileSync(dst, out);
      process.stdout.write(JSON.stringify({ ok: true, bytes: out.length }));
    } else if (op === 'encode') {
      const r = encodeWithMarker(input, { unityBrotliPath });
      fs.writeFileSync(dst, r.data);
      process.stdout.write(JSON.stringify({ ok: true, bytes: r.data.length, rawBytes: input.length, wbits: r.wbits, lgwin: r.lgwin, unity: r.verify.unity }));
    } else {
      throw new Error('unknown op');
    }
  } catch (e) {
    process.stdout.write(JSON.stringify({ ok: false, error: String((e && e.message) || e) }));
    process.exitCode = 1;
  }
}

module.exports = { COMMENT, hasUnityMarker, readWbits, buildPrefix, shiftBits, loadUnityDecoder, decode, encodeWithMarker, verify };

if (require.main === module) main(process.argv.slice(2));
