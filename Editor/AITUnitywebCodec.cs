// -----------------------------------------------------------------------
// AITUnitywebCodec.cs - Decompression Fallback(.unityweb) framework 를 빌드 때 풀고 Unity 마커를 유지한 채 다시 만든다
//
// .unityweb 은 표준 brotli 스트림 앞에 Unity 마커(brotli 메타데이터 블록)가 붙은 포맷이다. 로더가 앞 바이트와 코멘트로 JS 디컴프레서를 고른다.
// 푸는 쪽은 표준 디코더가 마커를 건너뛰므로 Node 로 그대로 풀고, 만드는 쪽은 새 brotli 스트림의 WBITS 헤더 뒤에 같은 접두부를 끼워 넣는다.
// 실제 비트 작업·검증은 Editor/FrameworkPatch~/ait-unityweb-codec.cjs 한 곳에 있고(Playwright 테스트도 같은 파일을 쓴다),
// 여기서는 내장 Node 로 그 파일을 CLI 로 부르고 결과 JSON 을 읽는다.
//
// 검증(셋 다 통과해야 채택): Node 로 풀어 원문과 비교, 로더 hasUnityMarker 와 같은 판정, 설치된 Unity 의 JS 브로틀리 디코더로 풀어 비교.
// 세 번째는 에디터에서 Brotli.js 를 못 찾으면 건너뛴다(unity="skipped"). 어떤 실패도 예외를 밖으로 던지지 않는다(호출부는 원본 유지).
// -----------------------------------------------------------------------

using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AppsInToss.Editor
{
    internal static class AITUnitywebCodec
    {
        /// <summary>코덱 JS 파일 이름(Editor/FrameworkPatch~ 안, '~' 폴더라 Unity 미임포트).</summary>
        internal const string CodecFileName = "ait-unityweb-codec.cjs";

        /// <summary>q11 재압축 + Unity JS 디코더 검증 시간 상한(ms). 샘플 80KB 프레임워크는 1초 미만이다.</summary>
        private const int TimeoutMs = 300000;

        [Serializable]
        internal class CodecResult
        {
            public bool ok;
            public long bytes;
            public long rawBytes;
            public int wbits;
            public int lgwin;
            public string unity;
            public string error;
        }

        /// <summary>코덱 JS 경로(없으면 null). 패키지 경로 → 소스 파일 위치 순으로 찾는다.</summary>
        internal static string ResolveCodecPath()
        {
            try
            {
                var pkg = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(AITUnitywebCodec).Assembly);
                if (pkg != null && !string.IsNullOrEmpty(pkg.resolvedPath))
                {
                    string p = Path.Combine(pkg.resolvedPath, "Editor", AITFrameworkPatcher.RuntimePayloadDirName, CodecFileName);
                    if (File.Exists(p))
                    {
                        return p;
                    }
                }
            }
            catch
            {
                // PackageInfo 미해석(Assets 내 임베드 개발) → 소스 파일 위치 폴백
            }

            string here = CallerDir();
            string fallback = string.IsNullOrEmpty(here) ? null : Path.Combine(here, AITFrameworkPatcher.RuntimePayloadDirName, CodecFileName);
            return fallback != null && File.Exists(fallback) ? fallback : null;
        }

        private static string CallerDir([System.Runtime.CompilerServices.CallerFilePath] string thisFile = "")
            => string.IsNullOrEmpty(thisFile) ? null : Path.GetDirectoryName(thisFile);

        /// <summary>설치된 Unity WebGL 로더가 번들하는 JS 브로틀리 디코더(Brotli.js) 경로. 못 찾으면 null(검증 항목을 건너뛴다).</summary>
        internal static string ResolveUnityBrotliPath()
        {
            try
            {
                string dir = BuildPipeline.GetPlaybackEngineDirectory(BuildTarget.WebGL, BuildOptions.None);
                if (string.IsNullOrEmpty(dir))
                {
                    return null;
                }

                string p = Path.Combine(dir, "BuildTools", "UnityLoader", "Brotli.js");
                return File.Exists(p) ? p : null;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>.unityweb 을 풀어 dst 에 쓴다. Unity 마커가 없거나 brotli 가 아니면 false.</summary>
        internal static bool Decode(string node, string codecPath, string src, string dst, out string error)
        {
            return Run(node, codecPath, "decode", src, dst, null, out _, out error);
        }

        /// <summary>
        /// 원문 파일을 q11 로 눌러 Unity 마커를 붙여 dst 에 쓴다. 세 가지 검증(Node 해제 일치·마커 판정·Unity JS 디코더)을
        /// 모두 통과했을 때만 true. 실패하면 dst 는 만들어지지 않는다.
        /// </summary>
        internal static bool EncodeWithMarker(string node, string codecPath, string src, string dst, string unityBrotliPath, out CodecResult result, out string error)
        {
            return Run(node, codecPath, "encode", src, dst, unityBrotliPath, out result, out error);
        }

        private static bool Run(string node, string codecPath, string op, string src, string dst, string unityBrotliPath, out CodecResult result, out string error)
        {
            result = null;
            error = null;
            try
            {
                if (string.IsNullOrEmpty(codecPath) || !File.Exists(codecPath))
                {
                    error = "코덱 JS 를 찾지 못했습니다: " + codecPath;
                    return false;
                }

                var args = new System.Collections.Generic.List<string> { codecPath, op, src, dst };
                if (!string.IsNullOrEmpty(unityBrotliPath))
                {
                    args.Add(unityBrotliPath);
                }

                bool exited = AITFrameworkPatcher.RunProcess(node, args.ToArray(), null, out string stdout, out string stderr, TimeoutMs);
                try
                {
                    result = JsonUtility.FromJson<CodecResult>(stdout);
                }
                catch
                {
                    // 아래에서 실패로 처리
                }

                if (exited && result != null && result.ok && File.Exists(dst))
                {
                    return true;
                }

                error = result != null && !string.IsNullOrEmpty(result.error)
                    ? result.error
                    : (string.IsNullOrEmpty(stderr) ? (string.IsNullOrEmpty(stdout) ? "(출력 없음)" : stdout.Trim()) : stderr.Trim());
                if (error.Length > 300)
                {
                    error = error.Substring(0, 300) + "…";
                }

                return false;
            }
            catch (Exception e)
            {
                error = e.GetType().Name + ": " + e.Message;
                return false;
            }
        }
    }
}
