using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using AppsInToss.Editor.Package;

namespace AppsInToss.Editor.Menu
{
    /// <summary>
    /// 배포 키(API 키) 관리. 키는 프로젝트 파일에 저장하지 않고 ait CLI의 자격 증명 프로필
    /// (<c>ait token add &lt;프로필&gt;</c>, 홈 디렉터리의 .ait/credentials)에만 둔다.
    /// 에디터가 보관하는 것은 프로필 이름뿐이다(EditorPrefs).
    ///
    /// 키 전달 경로 (인자·환경변수에 키를 싣지 않는다):
    /// - <c>ait token add</c>는 키를 --api-key 인자, AIT_API_KEY 환경변수, 대화형 입력 순서로 읽는다.
    ///   여기서는 표준 입력으로 대화형 프롬프트에 키 + CR을 써 넣는다. 환경변수가 있으면 stdin보다
    ///   우선하므로 자식 프로세스에서 AIT_API_KEY를 제거한다.
    /// - 배포는 <c>ait deploy --profile &lt;프로필&gt;</c>로 저장된 토큰을 읽는다.
    ///
    /// internal 멤버는 Editor/AssemblyInfo.cs 의 InternalsVisibleTo 를 통해 테스트 어셈블리에서 접근됩니다.
    /// </summary>
    internal static class AITDeployKeyStore
    {
        internal const string DefaultProfile = "default";
        internal const string ProfilePrefKey = "AppsInToss.DeployProfile";
        internal const int MaxProfileNameLength = 64;
        private const int TokenAddTimeoutMs = 60000;

        /// <summary>token add 결과. Message는 사용자에게 보여줄 한국어 문장이며 키를 포함하지 않는다.</summary>
        internal struct TokenAddResult
        {
            public bool Success;
            public string Message;
        }

        // ==================== 프로필 선택 (EditorPrefs, 이름만) ====================

        internal static string GetSelectedProfile()
        {
            string name = EditorPrefs.GetString(ProfilePrefKey, DefaultProfile);
            return IsValidProfileName(name) ? name : DefaultProfile;
        }

        internal static void SetSelectedProfile(string name)
        {
            if (!IsValidProfileName(name)) return;
            EditorPrefs.SetString(ProfilePrefKey, name);
        }

        /// <summary>
        /// 프로필 이름이 셸 명령에 무인용으로 넣어도 안전한 형태인지 검사한다 (영문·숫자·. _ -, 첫 글자는 영문/숫자).
        /// </summary>
        internal static bool IsValidProfileName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length > MaxProfileNameLength) return false;
            if (!IsAsciiAlnum(name[0])) return false;
            foreach (char c in name)
            {
                if (!(IsAsciiAlnum(c) || c == '.' || c == '_' || c == '-')) return false;
            }
            return true;
        }

        private static bool IsAsciiAlnum(char c) =>
            (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');

        // ==================== 저장된 프로필 조회 (이름만 읽는다) ====================

        /// <summary>CLI 자격 증명 파일 경로 (CLI가 쓰는 os.homedir()/.ait/credentials와 같은 위치).</summary>
        internal static string GetCredentialsFilePath()
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(home, ".ait", "credentials");
        }

        /// <summary>
        /// 자격 증명 JSON 텍스트에서 프로필 이름(키)만 추출한다. 값(토큰)은 읽어도 반환·로그하지 않는다.
        /// 파싱 실패 시 빈 목록.
        /// </summary>
        internal static List<string> ParseProfileNames(string credentialsJson)
        {
            var names = new List<string>();
            if (string.IsNullOrWhiteSpace(credentialsJson)) return names;
            try
            {
                if (MiniJson.Deserialize(credentialsJson) is Dictionary<string, object> map)
                {
                    foreach (var key in map.Keys) names.Add(key);
                }
            }
            catch (Exception)
            {
                // 형식이 깨진 파일은 프로필 없음으로 취급 (예외 메시지에 파일 내용이 섞일 수 있어 버린다)
                names.Clear();
            }
            names.Sort(StringComparer.Ordinal);
            return names;
        }

        internal static List<string> ListProfiles()
        {
            try
            {
                string path = GetCredentialsFilePath();
                if (!File.Exists(path)) return new List<string>();
                return ParseProfileNames(File.ReadAllText(path));
            }
            catch (Exception)
            {
                return new List<string>();
            }
        }

        internal static bool HasProfile(string profile) => ListProfiles().Contains(profile);

        // ==================== token add ====================

        /// <summary>stdin으로 넘길 수 있는 키인지 검사한다 (비어 있지 않고 제어 문자가 없어야 한다).</summary>
        internal static bool IsKeyInputSafe(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return false;
            foreach (char c in key)
            {
                if (char.IsControl(c)) return false;
            }
            return true;
        }

        /// <summary>stdin 페이로드: 키 + CR. 비TTY stdin에서 CLI 프롬프트는 CR을 Enter로 처리한다.</summary>
        internal static string BuildStdinPayload(string key) => key.Trim() + "\r";

        /// <summary>token add 명령 문자열 (키 미포함). profile은 <see cref="IsValidProfileName"/> 통과 값이어야 한다.</summary>
        internal static string BuildTokenAddCommand(string pnpmPath, string profile) =>
            $"\"{pnpmPath}\" exec ait token add {profile}";

        /// <summary>자식 프로세스 환경 조정: AIT_API_KEY를 제거해 stdin 입력이 항상 쓰이게 한다.</summary>
        internal static Dictionary<string, string> BuildTokenAddEnv() =>
            new Dictionary<string, string> { { "AIT_API_KEY", null } };

        /// <summary>
        /// 키를 <c>ait token add &lt;profile&gt;</c>로 등록한다. 키는 stdin으로만 전달하고 로그에 남기지 않는다.
        /// 블로킹 호출(수 초)이며 Unity API를 쓰므로 메인 스레드에서 부른다.
        /// </summary>
        internal static TokenAddResult AddToken(string profile, string key)
        {
            if (!IsValidProfileName(profile))
                return Fail("프로필 이름은 영문·숫자·점·밑줄·하이픈만 쓸 수 있고 영문/숫자로 시작해야 합니다.");
            if (!IsKeyInputSafe(key))
                return Fail("배포 키가 비어 있거나 제어 문자(개행 등)가 들어 있습니다. 콘솔에서 키를 다시 복사해주세요.");

            string buildPath = PathValidator.GetBuildTemplatePath();
            string npmPath = PathValidator.FindNpmPath();
            if (string.IsNullOrEmpty(npmPath))
                return Fail("npm을 찾을 수 없습니다. Node.js가 설치되어 있는지 확인하세요.");
            if (!File.Exists(Path.Combine(buildPath, "node_modules", ".bin", AITPlatformHelper.IsWindows ? "ait.cmd" : "ait")))
                return Fail("ait CLI가 아직 설치되어 있지 않습니다. AIT > Local Debug > Start Server 또는 AIT > Advanced > Build & Package를 한 번 실행한 뒤 다시 시도해주세요.");

            string pnpmName = AITPlatformHelper.IsWindows ? "pnpm.cmd" : "pnpm";
            string pnpmPath = Path.Combine(Path.GetDirectoryName(npmPath), pnpmName);
            var additionalPaths = AITNpmRunner.BuildAdditionalPaths(npmPath, buildPath);

            var result = AITPlatformHelper.ExecuteCommand(
                BuildTokenAddCommand(pnpmPath, profile),
                buildPath,
                additionalPaths.ToArray(),
                timeoutMs: TokenAddTimeoutMs,
                verbose: false,
                additionalEnvVars: BuildTokenAddEnv(),
                sensitiveValues: new[] { key.Trim() },
                stdinInput: BuildStdinPayload(key));

            if (!result.Success)
            {
                string reason = result.ExitCode == -1 ? "시간이 초과되었습니다." : $"ait token add가 실패했습니다 (종료 코드 {result.ExitCode}).";
                return Fail(reason);
            }

            // CLI는 입력 취소·빈 입력에서도 0으로 끝나므로 실제로 프로필이 생겼는지 확인한다.
            if (!HasProfile(profile))
                return Fail("ait token add가 끝났지만 프로필이 저장되지 않았습니다. 키를 다시 확인해주세요.");

            return new TokenAddResult { Success = true, Message = $"'{profile}' 프로필에 배포 키를 저장했습니다." };
        }

        private static TokenAddResult Fail(string message) => new TokenAddResult { Success = false, Message = message };
    }
}
