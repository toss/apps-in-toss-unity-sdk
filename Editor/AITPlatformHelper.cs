using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace AppsInToss.Editor
{
    /// <summary>
    /// 크로스 플랫폼 유틸리티 클래스
    /// Windows, macOS, Linux에서 동일하게 동작하는 헬퍼 메서드 제공
    /// </summary>
    public static class AITPlatformHelper
    {
        /// <summary>
        /// 현재 플랫폼 열거형
        /// </summary>
        public enum Platform
        {
            Windows,
            MacOS,
            Linux,
            Unknown
        }

        /// <summary>
        /// 현재 플랫폼 반환
        /// </summary>
        public static Platform CurrentPlatform
        {
            get
            {
#if UNITY_EDITOR_WIN
                return Platform.Windows;
#elif UNITY_EDITOR_OSX
                return Platform.MacOS;
#elif UNITY_EDITOR_LINUX
                return Platform.Linux;
#else
                return Platform.Unknown;
#endif
            }
        }

        /// <summary>
        /// Windows 플랫폼 여부
        /// </summary>
        public static bool IsWindows => CurrentPlatform == Platform.Windows;

        /// <summary>
        /// macOS 플랫폼 여부
        /// </summary>
        public static bool IsMacOS => CurrentPlatform == Platform.MacOS;

        /// <summary>
        /// Linux 플랫폼 여부
        /// </summary>
        public static bool IsLinux => CurrentPlatform == Platform.Linux;

        /// <summary>
        /// Unix 계열 (macOS 또는 Linux) 여부
        /// </summary>
        public static bool IsUnix => IsMacOS || IsLinux;

        /// <summary>
        /// CI 환경 또는 배치 모드 여부 확인
        /// CI=true/1 환경변수 또는 Unity -batchmode 실행 시 true 반환
        /// non-interactive 모드에서는 사용자 확인 Dialog를 자동 처리함
        /// </summary>
        public static bool IsNonInteractive
        {
            get
            {
                // Unity 배치 모드 체크
                if (Application.isBatchMode)
                    return true;

                // CI 환경변수 체크 (CI=true, CI=1 등)
                string ciEnv = Environment.GetEnvironmentVariable("CI");
                if (!string.IsNullOrEmpty(ciEnv))
                {
                    return ciEnv.Equals("true", StringComparison.OrdinalIgnoreCase) ||
                           ciEnv.Equals("1", StringComparison.Ordinal);
                }

                return false;
            }
        }

        /// <summary>
        /// CI 환경에서 자동 승인되는 확인 다이얼로그
        /// 일반 환경에서는 EditorUtility.DisplayDialog 호출, CI에서는 자동 응답 반환
        /// </summary>
        /// <param name="title">다이얼로그 제목</param>
        /// <param name="message">메시지</param>
        /// <param name="ok">확인 버튼 텍스트</param>
        /// <param name="cancel">취소 버튼 텍스트</param>
        /// <param name="autoApprove">CI에서 자동 승인 여부 (false면 자동 취소)</param>
        /// <returns>사용자 응답 또는 CI 자동 응답</returns>
        public static bool ShowConfirmDialog(string title, string message, string ok, string cancel, bool autoApprove = true)
        {
            if (IsNonInteractive)
            {
                Debug.Log($"[AIT/CI] 자동 {(autoApprove ? "승인" : "취소")}: {title}");
                return autoApprove;
            }
            return EditorUtility.DisplayDialog(title, message, ok, cancel);
        }

        /// <summary>
        /// CI 환경에서 스킵되는 정보 다이얼로그
        /// 일반 환경에서는 EditorUtility.DisplayDialog 호출, CI에서는 로그만 출력
        /// </summary>
        /// <param name="title">다이얼로그 제목</param>
        /// <param name="message">메시지</param>
        /// <param name="ok">확인 버튼 텍스트</param>
        public static void ShowInfoDialog(string title, string message, string ok)
        {
            if (IsNonInteractive)
            {
                Debug.Log($"[AIT/CI] 정보: {title}");
                return;
            }
            EditorUtility.DisplayDialog(title, message, ok);
        }

        /// <summary>
        /// CI 환경에서 기본값을 반환하는 복합 선택 다이얼로그
        /// 일반 환경에서는 EditorUtility.DisplayDialogComplex 호출, CI에서는 기본값 반환
        /// </summary>
        /// <param name="title">다이얼로그 제목</param>
        /// <param name="message">메시지</param>
        /// <param name="alt">첫 번째 버튼 텍스트 (반환값 0)</param>
        /// <param name="cancel">두 번째 버튼 텍스트 (반환값 1)</param>
        /// <param name="other">세 번째 버튼 텍스트 (반환값 2, null 가능)</param>
        /// <param name="defaultChoice">CI에서 반환할 기본 선택값 (0, 1, 2)</param>
        /// <returns>사용자 선택 또는 CI 기본값</returns>
        public static int ShowComplexDialog(string title, string message, string alt, string cancel, string other, int defaultChoice = 0)
        {
            if (IsNonInteractive)
            {
                Debug.Log($"[AIT/CI] 자동 선택 ({defaultChoice}): {title}");
                return defaultChoice;
            }
            return EditorUtility.DisplayDialogComplex(title, message, alt, cancel, other);
        }

        /// <summary>
        /// 플랫폼별 실행 파일 확장자
        /// </summary>
        public static string ExecutableExtension => IsWindows ? ".exe" : "";

        /// <summary>
        /// 플랫폼별 배치/셸 스크립트 확장자
        /// </summary>
        public static string ScriptExtension => IsWindows ? ".cmd" : "";

        /// <summary>
        /// 플랫폼별 PATH 구분자
        /// </summary>
        public static char PathSeparator => IsWindows ? ';' : ':';

        /// <summary>
        /// 플랫폼별 표준 실행 파일 검색 경로
        /// </summary>
        public static string[] StandardBinPaths
        {
            get
            {
                if (IsWindows)
                {
                    return new string[]
                    {
                        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "nodejs"),
                        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "nodejs"),
                        Path.Combine(Environment.GetEnvironmentVariable("APPDATA") ?? "", "npm"),
                    };
                }
                else
                {
                    return new string[]
                    {
                        "/opt/homebrew/bin",     // Apple Silicon Mac (Homebrew)
                        "/usr/local/bin",        // Intel Mac (Homebrew) / Linux
                        "/usr/bin",              // System default
                        "/home/linuxbrew/.linuxbrew/bin", // Linux Homebrew
                    };
                }
            }
        }

        /// <summary>
        /// 플랫폼별 기본 PATH 환경변수 값
        /// </summary>
        public static string DefaultPathEnv
        {
            get
            {
                if (IsWindows)
                {
                    return Environment.GetEnvironmentVariable("PATH") ?? "";
                }
                else
                {
                    return "/usr/local/bin:/usr/bin:/bin:/opt/homebrew/bin";
                }
            }
        }

        /// <summary>
        /// PATH 환경변수 문자열 생성
        /// </summary>
        /// <param name="paths">추가할 경로들</param>
        /// <returns>플랫폼에 맞는 PATH 문자열</returns>
        public static string BuildPathEnv(params string[] paths)
        {
            var validPaths = new System.Collections.Generic.List<string>();

            foreach (var path in paths)
            {
                if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
                {
                    validPaths.Add(path);
                }
            }

            // 기본 경로 추가
            if (IsWindows)
            {
                string systemPath = Environment.GetEnvironmentVariable("PATH") ?? "";
                if (!string.IsNullOrEmpty(systemPath))
                {
                    validPaths.Add(systemPath);
                }
            }
            else
            {
                validPaths.Add("/usr/local/bin");
                validPaths.Add("/usr/bin");
                validPaths.Add("/bin");
                validPaths.Add("/opt/homebrew/bin");
            }

            return string.Join(PathSeparator.ToString(), validPaths);
        }

        /// <summary>
        /// 실행 파일 전체 이름 반환 (플랫폼별 확장자 포함)
        /// </summary>
        /// <param name="name">실행 파일 기본 이름 (예: "node", "npm", "pnpm")</param>
        /// <returns>플랫폼별 실행 파일 이름 (예: Windows에서 "node.exe")</returns>
        public static string GetExecutableName(string name)
        {
            if (IsWindows)
            {
                // npm, pnpm은 .cmd 파일
                if (name == "npm" || name == "pnpm" || name == "npx")
                {
                    return name + ".cmd";
                }
                return name + ".exe";
            }
            return name;
        }

        /// <summary>
        /// 크로스 플랫폼 프로세스 시작 정보 생성
        /// ExecuteCommand, AITNpmRunner, AITAsyncCommandRunner, PnpmRunner가 공유하는
        /// 유일한 Windows/Unix 셸 래핑 구현이다 (Windows: BuildPowerShellArguments, Unix: bash -l -c).
        /// </summary>
        internal static ProcessStartInfo CreateProcessStartInfo(
            string command,
            string workingDirectory,
            string[] additionalPaths,
            Dictionary<string, string> additionalEnvVars = null)
        {
            string pathEnv = BuildPathEnv(additionalPaths ?? new string[0]);
            string shell, shellArgs;

            if (IsWindows)
            {
                shell = "powershell.exe";
                shellArgs = BuildPowerShellArguments(command, pathEnv);
            }
            else
            {
                shell = "/bin/bash";
                string envExports = "export CI=true";
                string escapedCommand = EscapeForBashDoubleQuotes(command);
                string escapedPathEnv = EscapeForBashDoubleQuotes(pathEnv);
                shellArgs = $"-l -c \"{envExports} && export PATH=\\\"{escapedPathEnv}\\\" && {escapedCommand}\"";
            }

            var processInfo = new ProcessStartInfo
            {
                FileName = shell,
                Arguments = shellArgs,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8,
                StandardErrorEncoding = System.Text.Encoding.UTF8
            };

            if (!string.IsNullOrEmpty(workingDirectory) && Directory.Exists(workingDirectory))
            {
                processInfo.WorkingDirectory = workingDirectory;
            }

            if (additionalPaths != null && additionalPaths.Length > 0)
            {
                processInfo.EnvironmentVariables["PATH"] = pathEnv;
            }

            processInfo.EnvironmentVariables["CI"] = "true";

            if (additionalEnvVars != null)
            {
                foreach (var kvp in additionalEnvVars)
                {
                    // 값이 null이면 부모 환경에서 상속된 변수를 자식에게서 제거한다
                    // (예: token add가 AIT_API_KEY 환경변수를 stdin 입력보다 먼저 쓰는 것을 막는다).
                    if (kvp.Value == null) processInfo.EnvironmentVariables.Remove(kvp.Key);
                    else processInfo.EnvironmentVariables[kvp.Key] = kvp.Value;
                }
            }

            return processInfo;
        }

        /// <summary>
        /// 셸 명령 실행 (크로스 플랫폼)
        /// </summary>
        /// <param name="command">실행할 명령</param>
        /// <param name="workingDirectory">작업 디렉토리</param>
        /// <param name="additionalPaths">PATH에 추가할 경로들</param>
        /// <param name="timeoutMs">타임아웃 (밀리초)</param>
        /// <param name="verbose">상세 로그 출력 여부</param>
        /// <param name="sensitiveValues">
        /// 로그·결과에서 마스킹할 값들 (예: 배포 키). 명령 실행 로그, 셸 인자 로그, 타임아웃 로그,
        /// result.Output/Error, 예외 메시지에 모두 적용된다. null이면 마스킹하지 않는다.
        /// </param>
        /// <returns>명령 실행 결과</returns>
        public static CommandResult ExecuteCommand(
            string command,
            string workingDirectory = null,
            string[] additionalPaths = null,
            int timeoutMs = 300000,
            bool verbose = true,
            Dictionary<string, string> additionalEnvVars = null,
            IReadOnlyList<string> sensitiveValues = null,
            string stdinInput = null)
        {
            var result = new CommandResult();

            try
            {
                if (verbose)
                {
                    Debug.Log($"[Platform] 명령 실행: {RedactSecrets(command, sensitiveValues)}");
                    if (!string.IsNullOrEmpty(workingDirectory))
                    {
                        Debug.Log($"[Platform] 작업 디렉토리: {workingDirectory}");
                    }
                }

                var processInfo = CreateProcessStartInfo(command, workingDirectory, additionalPaths, additionalEnvVars);
                if (stdinInput != null) processInfo.RedirectStandardInput = true;

                if (verbose)
                {
                    Debug.Log($"[Platform] 셸: {processInfo.FileName} {RedactSecrets(processInfo.Arguments, sensitiveValues)}");
                }

                // 프로세스 실행 + 타임아웃 + 출력 캡처의 공통 패턴은 AITProcessExecutor가 담당.
                var run = AITProcessExecutor.Run(processInfo, timeoutMs, stdinInput);

                if (run.TimedOut)
                {
                    result.Success = false;
                    result.Error = "명령 실행 시간 초과";
                    result.ExitCode = -1;

                    if (verbose)
                    {
                        Debug.LogError($"[Platform] 명령 시간 초과 ({timeoutMs}ms): {RedactSecrets(command, sensitiveValues)}");
                    }

                    return result;
                }

                result.Output = RedactSecrets(StripAnsiCodes(run.StdOut), sensitiveValues);
                result.Error = RedactSecrets(StripAnsiCodes(run.StdErr), sensitiveValues);
                result.ExitCode = run.ExitCode;
                result.Success = run.ExitCode == 0;

                if (verbose)
                {
                    if (result.Success)
                    {
                        Debug.Log($"[Platform] ✓ 명령 성공 (Exit Code: {result.ExitCode})");
                        if (!string.IsNullOrEmpty(result.Output))
                        {
                            Debug.Log($"[Platform] 출력:\n{result.Output.Trim()}");
                        }
                    }
                    else
                    {
                        Debug.LogError($"[Platform] ✗ 명령 실패 (Exit Code: {result.ExitCode})");
                        // stdout/stderr는 Console에만 출력 (Sentry에는 최종 실패 메시지만 전송되도록)
                        if (!string.IsNullOrEmpty(result.Output))
                        {
                            AppsInToss.Editor.AITLog.Error(
                                $"[Platform] stdout:\n{result.Output.Trim()}",
                                sentryCapture: false);
                        }
                        if (!string.IsNullOrEmpty(result.Error))
                        {
                            AppsInToss.Editor.AITLog.Error(
                                $"[Platform] stderr:\n{result.Error.Trim()}",
                                sentryCapture: false);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                result.Success = false;
                result.Error = RedactSecrets(e.Message, sensitiveValues);
                result.ExitCode = -1;

                if (verbose)
                {
                    Debug.LogError($"[Platform] 명령 실행 예외: {RedactSecrets(e.ToString(), sensitiveValues)}");
                }
            }

            return result;
        }

        /// <summary>
        /// 실행 파일 경로 찾기 (크로스 플랫폼)
        /// </summary>
        /// <param name="executableName">실행 파일 이름 (예: "node", "npm")</param>
        /// <param name="additionalPaths">추가 검색 경로</param>
        /// <param name="verbose">상세 로그 출력 여부</param>
        /// <returns>실행 파일 절대 경로 또는 null</returns>
        public static string FindExecutable(string executableName, string[] additionalPaths = null, bool verbose = true)
        {
            if (verbose)
            {
                Debug.Log($"[Platform] '{executableName}' 검색 중...");
            }

            // 1. 추가 경로에서 찾기
            if (additionalPaths != null)
            {
                foreach (var dir in additionalPaths)
                {
                    string path = FindExecutableInDirectory(dir, executableName);
                    if (path != null)
                    {
                        if (verbose) Debug.Log($"[Platform] ✓ 발견 (추가 경로): {path}");
                        return path;
                    }
                }
            }

            // 2. 표준 경로에서 찾기
            foreach (var dir in StandardBinPaths)
            {
                string path = FindExecutableInDirectory(dir, executableName);
                if (path != null)
                {
                    if (verbose) Debug.Log($"[Platform] ✓ 발견 (표준 경로): {path}");
                    return path;
                }
            }

            // 3. 시스템 명령으로 찾기 (where/which)
            string systemPath = FindExecutableViaSystem(executableName, verbose);
            if (systemPath != null)
            {
                if (verbose) Debug.Log($"[Platform] ✓ 발견 (시스템): {systemPath}");
                return systemPath;
            }

            if (verbose)
            {
                Debug.Log($"[Platform] ✗ '{executableName}' 찾을 수 없음");
            }

            return null;
        }

        /// <summary>
        /// 특정 디렉토리에서 실행 파일 찾기
        /// </summary>
        private static string FindExecutableInDirectory(string directory, string executableName)
        {
            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
            {
                return null;
            }

            // 플랫폼별 실행 파일 이름 시도
            string[] possibleNames;

            if (IsWindows)
            {
                possibleNames = new string[]
                {
                    executableName + ".exe",
                    executableName + ".cmd",
                    executableName + ".bat",
                    executableName
                };
            }
            else
            {
                possibleNames = new string[] { executableName };
            }

            foreach (var name in possibleNames)
            {
                string fullPath = Path.Combine(directory, name);
                if (File.Exists(fullPath))
                {
                    return fullPath;
                }
            }

            return null;
        }

        /// <summary>
        /// 시스템 명령으로 실행 파일 찾기 (where/which/type)
        /// </summary>
        private static string FindExecutableViaSystem(string executableName, bool verbose)
        {
            try
            {
                string shell;
                string shellArgs;

                if (IsWindows)
                {
                    shell = "cmd.exe";
                    shellArgs = $"/c where {executableName}";
                }
                else
                {
                    shell = "/bin/bash";
                    // type -P는 함수가 아닌 실제 실행 파일만 찾음
                    shellArgs = $"-l -c \"type -P {executableName}\"";
                }

                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = shell,
                        Arguments = shellArgs,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true,
                        StandardOutputEncoding = System.Text.Encoding.UTF8,
                        StandardErrorEncoding = System.Text.Encoding.UTF8
                    }
                };

                process.Start();
                string output = process.StandardOutput.ReadToEnd().Trim();
                process.WaitForExit();

                if (process.ExitCode == 0 && !string.IsNullOrEmpty(output))
                {
                    // Windows의 where 명령은 여러 줄을 반환할 수 있음
                    string firstLine = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)[0];

                    if (File.Exists(firstLine))
                    {
                        return firstLine;
                    }
                }
            }
            catch (Exception e)
            {
                if (verbose)
                {
                    Debug.LogWarning($"[Platform] 시스템 검색 실패: {e}");
                }
            }

            return null;
        }

        /// <summary>
        /// 파일에 실행 권한 부여 (Unix 전용, Windows에서는 무시)
        /// </summary>
        /// <param name="filePath">파일 경로</param>
        /// <param name="verbose">상세 로그 출력 여부</param>
        public static void SetExecutablePermission(string filePath, bool verbose = true)
        {
            if (IsWindows)
            {
                // Windows에서는 실행 권한이 필요 없음
                return;
            }

            if (!File.Exists(filePath))
            {
                if (verbose)
                {
                    Debug.LogWarning($"[Platform] 파일이 존재하지 않음: {filePath}");
                }
                return;
            }

            try
            {
                var process = Process.Start(new ProcessStartInfo
                {
                    FileName = "/bin/chmod",
                    Arguments = $"+x \"{filePath}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                process?.WaitForExit();

                if (verbose)
                {
                    Debug.Log($"[Platform] 실행 권한 부여: {filePath}");
                }
            }
            catch (Exception e)
            {
                if (verbose)
                {
                    Debug.LogWarning($"[Platform] 실행 권한 부여 실패: {e}");
                }
            }
        }

        /// <summary>
        /// Finder/Explorer에서 폴더 열기
        /// </summary>
        /// <param name="path">열 경로</param>
        public static void RevealInFileManager(string path)
        {
            if (IsWindows)
            {
                Process.Start("explorer.exe", $"/select,\"{path}\"");
            }
            else if (IsMacOS)
            {
                Process.Start("open", $"-R \"{path}\"");
            }
            else if (IsLinux)
            {
                // xdg-open은 파일 선택을 지원하지 않으므로 디렉토리만 열기
                string directory = File.Exists(path) ? Path.GetDirectoryName(path) : path;
                Process.Start("xdg-open", $"\"{directory}\"");
            }
        }

        /// <summary>
        /// PowerShell -Command 스크립트 전체를 "-ExecutionPolicy ... -Command &lt;script&gt;" 인자
        /// 문자열로 조립한다. PowerShell 5.1은 자신의 명령줄을 CommandLineToArgvW/MSVCRT 규칙으로
        /// 쪼갠 뒤 -Command 다음에 오는 인자들을 공백 하나로 다시 join한다. 스크립트를 argv 원소
        /// "하나"로 정확히 인용하지 않으면(=따옴표를 이스케이프하지 않으면) 안쪽 "가 quote 토글로
        /// 소비되어 사라지고, 공백을 포함한 인자(-m memo, 공백 포함 경로, --store-dir)가 여러 개로
        /// 쪼개진다 (포럼 제보: `ait deploy` "Extraneous positional argument").
        /// </summary>
        internal static string BuildPowerShellArguments(string command, string pathEnv)
        {
            return "-ExecutionPolicy Bypass -NoProfile -NoLogo -Command "
                + QuoteWindowsCommandLineArgument(BuildPowerShellScript(command, pathEnv));
        }

        /// <summary>
        /// -Command 뒤에 올 PowerShell 스크립트 본문을 조립한다. UTF-8 출력 인코딩과 CI/PATH
        /// 환경변수 설정을 앞에 붙이고, 뒤에 실제 명령을 잇는다.
        /// </summary>
        internal static string BuildPowerShellScript(string command, string pathEnv)
        {
            string body = EscapeForPowerShell(command ?? string.Empty).TrimStart();

            // "C:\p\pnpm.cmd" args 형태는 PowerShell에서 문자열 리터럴 식 + 뒤따르는 토큰으로
            // 파싱되어 ParserError(Unexpected token)가 난다. 인용된 경로(" 또는 ')로 시작하는
            // 명령에만 호출 연산자 & 를 붙인다. cmdlet/taskkill/exit N 등 비인용 시작 명령은
            // & 없이도 유효한 구문이므로 그대로 둔다.
            if (body.Length > 0 && (body[0] == '"' || IsPowerShellSingleQuote(body[0])))
            {
                body = "& " + body;
            }

            return "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8; "
                 + "$env:CI = 'true'; "
                 + "$env:PATH = " + ToPowerShellSingleQuotedLiteral(pathEnv ?? string.Empty) + "; "
                 + body;
        }

        /// <summary>
        /// CommandLineToArgvW/MSVCRT가 원문 그대로 argv 원소 하나로 복원하도록 인용한다.
        /// 항상 "..."로 감싼다. " 앞의 백슬래시 n개는 2n+1개로 늘리고 \"를 붙인다.
        /// 문자열 끝의 백슬래시 n개는 2n개로 늘린다(뒤에 오는 닫는 "와 결합하지 않도록). 그 외의
        /// 백슬래시는 그대로 둔다.
        /// </summary>
        internal static string QuoteWindowsCommandLineArgument(string arg)
        {
            arg = arg ?? string.Empty;
            var sb = new StringBuilder(arg.Length + 8).Append('"');
            int i = 0;
            while (true)
            {
                int backslashCount = 0;
                while (i < arg.Length && arg[i] == '\\')
                {
                    backslashCount++;
                    i++;
                }

                if (i == arg.Length)
                {
                    sb.Append('\\', backslashCount * 2);
                    break;
                }

                if (arg[i] == '"')
                {
                    sb.Append('\\', backslashCount * 2 + 1).Append('"');
                }
                else
                {
                    sb.Append('\\', backslashCount).Append(arg[i]);
                }

                i++;
            }

            return sb.Append('"').ToString();
        }

        /// <summary>
        /// PowerShell 단일 인용 리터럴을 조립한다. PowerShell 토크나이저는 ASCII ' 외에
        /// U+2018/2019/201A/201B(스마트 홑따옴표 변형)도 단일 인용 구분자로 인식하며,
        /// "구분자 뒤에 같은 부류의 구분자가 또 오면" 두 번째 문자를 리터럴로 취급한다
        /// (ScanStringLiteral의 ''-이스케이프 규칙과 동일). 그래서 값에 등장하는 구분자 문자는
        /// 자기 자신을 두 번 써서 이스케이프한다.
        /// </summary>
        internal static string ToPowerShellSingleQuotedLiteral(string value)
        {
            value = value ?? string.Empty;
            var sb = new StringBuilder(value.Length + 2).Append('\'');
            foreach (char c in value)
            {
                if (IsPowerShellSingleQuote(c))
                {
                    sb.Append(c);
                }

                sb.Append(c);
            }

            return sb.Append('\'').ToString();
        }

        /// <summary>
        /// PowerShell 토크나이저가 단일 인용 구분자로 인식하는 문자인지 판별한다
        /// (ASCII ' 및 U+2018/2019/201A/201B 스마트 홑따옴표 변형).
        /// </summary>
        internal static bool IsPowerShellSingleQuote(char c)
        {
            return c == '\'' || c == '\u2018' || c == '\u2019' || c == '\u201A' || c == '\u201B';
        }

        /// <summary>
        /// PowerShell 명령용 문자열 이스케이프 (Windows 전용). ` → ``(백틱 이스케이프),
        /// $ → `$(변수 확장 방지)만 처리한다 — 이 함수는 PowerShell 파서 계층만 다룬다.
        /// </summary>
        /// <remarks>
        /// 이력: d39392de(2025-12-31)가 cmd.exe→powershell.exe 전환 시 "를 백틱으로 이스케이프했으나,
        /// 백틱은 CommandLineToArgvW/argv 계층의 이스케이프 문자가 아니라서 npm.cmd 호출 자체가
        /// 깨졌다. 69a22013이 그 이스케이프를 제거했고, 그 뒤로는 "가 argv 계층에서 그대로 벗겨져
        /// "우연히" 동작해 왔다 — "따옴표는 PowerShell 구문의 일부라 이스케이프하면 안 된다"는
        /// 과거 주석은 오진이었다. 실제로는 PowerShell 자신의 명령줄이 CommandLineToArgvW 규칙으로
        /// 쪼개질 때 -Command 스크립트 전체가 argv 원소 하나로 인용되지 않아 내부 "가 quote 토글로
        /// 소비되어 사라진 것이다. argv 계층의 인용은 이제 <see cref="QuoteWindowsCommandLineArgument"/>
        /// 가 전담한다.
        ///
        /// 알려진 한계(코드 변경 없이 문서화):
        /// - PowerShell 5.1의 네이티브 인자 전달 규칙은 "공백을 포함하고 `\`로 끝나는" 인자를
        ///   표현할 방법이 없다.
        /// - .cmd/.bat 셈(pnpm.cmd 등)은 Windows가 내부적으로 cmd.exe를 통해 재실행하므로, 인용
        ///   안에서도 cmd.exe가 정의된 `%VAR%`를 확장한다.
        /// - `$`는 항상 이스케이프되므로 명령 문자열 안에서 PowerShell 변수를 사용할 수 없다.
        ///   환경변수가 필요하면 `[Environment]::GetEnvironmentVariable('X')`를 쓴다.
        /// </remarks>
        /// <param name="command">이스케이프할 명령</param>
        /// <returns>PowerShell에서 안전하게 사용 가능한 문자열</returns>
        internal static string EscapeForPowerShell(string command)
        {
            return command
                .Replace("`", "``")   // 백틱 먼저 이스케이프
                .Replace("$", "`$");  // 변수 확장 방지만
        }

        /// <summary>
        /// Bash -c "..." 내부에서 사용할 문자열의 특수 문자 이스케이프
        /// AITAsyncCommandRunner, AppsInTossMenu에서도 공유하여 사용
        /// </summary>
        internal static string EscapeForBashDoubleQuotes(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            return input
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("$", "\\$")
                .Replace("`", "\\`");
        }

        /// <summary>
        /// 로그·결과 문자열에서 비밀값을 마스킹할 때 대신 채우는 자리표시자.
        /// </summary>
        internal const string RedactedPlaceholder = "***";

        /// <summary>
        /// <paramref name="text"/>에서 <paramref name="secrets"/>에 담긴 값들을 찾아
        /// <see cref="RedactedPlaceholder"/>로 치환한다. 배포 키 등 비밀값이 로그(명령 실행/셸/타임아웃)나
        /// result.Output/Error, 예외 메시지에 그대로 남지 않도록 ExecuteCommand가 사용한다.
        /// </summary>
        /// <param name="text">마스킹 대상 문자열 (null/빈 문자열이면 그대로 반환)</param>
        /// <param name="secrets">마스킹할 값 목록 (null이면 마스킹하지 않음)</param>
        /// <returns>비밀값이 치환된 문자열</returns>
        internal static string RedactSecrets(string text, IReadOnlyList<string> secrets)
        {
            if (string.IsNullOrEmpty(text) || secrets == null)
            {
                return text;
            }

            foreach (var secret in secrets)
            {
                if (string.IsNullOrWhiteSpace(secret))
                {
                    continue; // string.Replace("", ...)는 예외를 던진다
                }

                // 로그에 등장 가능한 모든 형태를 치환한다: 원문, bash -c 이스케이프형, PowerShell 이스케이프형.
                // (Windows argv 인용(QuoteWindowsCommandLineArgument)은 " 앞 백슬래시만 바꾸므로,
                // " 를 포함하지 않는 값은 원문/PowerShell 이스케이프형이 그대로 부분 문자열로 남는다.)
                foreach (var candidate in new[] { EscapeForBashDoubleQuotes(secret), EscapeForPowerShell(secret), secret })
                {
                    if (!string.IsNullOrEmpty(candidate))
                    {
                        text = text.Replace(candidate, RedactedPlaceholder);
                    }
                }
            }

            return text;
        }

        /// <summary>
        /// ANSI 이스케이프 코드 제거
        /// </summary>
        /// <param name="input">입력 문자열</param>
        /// <returns>ANSI 코드가 제거된 문자열</returns>
        public static string StripAnsiCodes(string input)
        {
            if (string.IsNullOrEmpty(input))
            {
                return input;
            }

            // ANSI 이스케이프 시퀀스 패턴:
            // - \x1B\[..m : 표준 ANSI (ESC[...m)
            // - \x1B\]....\x07 : OSC 시퀀스
            // - \[..m : ESC 없이 시작하는 경우 (일부 터미널)
            return Regex.Replace(input, @"\x1B\[[0-9;]*[a-zA-Z]|\x1B\][^\x07]*\x07|\[[0-9;]*[a-zA-Z]", "");
        }

        /// <summary>
        /// 명령 실행 결과
        /// </summary>
        public class CommandResult
        {
            public bool Success { get; set; }
            public string Output { get; set; } = "";
            public string Error { get; set; } = "";
            public int ExitCode { get; set; }
        }
    }
}
