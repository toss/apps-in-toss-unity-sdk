using UnityEditor;
using UnityEngine;

namespace AppsInToss.Editor.Menu
{
    /// <summary>
    /// 선택 기능: Assets 아래의 스크립트·에셋이 저장되면 Dev 서버를 자동으로 다시 빌드하고 브라우저를 새로 고친다.
    /// 기본값은 꺼짐이다 — WebGL 빌드는 수 분이 걸려 저장할 때마다 돌리면 에디터가 계속 바쁘다.
    /// 설정은 개발자별 EditorPrefs에만 두고 프로젝트 파일에는 쓰지 않는다.
    ///
    /// 저장 감지는 AssetPostprocessor(임포트 완료), 연속 저장 묶기는 디바운스, 도메인 리로드 중 유실 방지는
    /// SessionState의 대기 플래그로 한다. 빌드가 만드는 에셋 변경으로 다시 빌드되는 루프는
    /// 빌드 중 무시 + 빌드 후 쿨다운으로 막는다.
    /// </summary>
    [InitializeOnLoad]
    internal static class AITAutoRebuild
    {
        internal const string PrefKey = "AppsInToss.AutoRebuildOnSave";
        private const string PendingKey = "AppsInToss.AutoRebuildPending";
        internal const double DebounceSeconds = 3.0;
        internal const double CooldownSeconds = 10.0;

        private static double _dueAt;
        private static double _cooldownUntil;
        private static bool _scheduled;

        static AITAutoRebuild()
        {
            // 스크립트 컴파일로 도메인이 리로드되면 정적 상태가 사라지므로 대기 플래그로 이어 받는다.
            if (SessionState.GetBool(PendingKey, false) && Enabled)
            {
                Schedule();
            }
        }

        internal static bool Enabled
        {
            get => EditorPrefs.GetBool(PrefKey, false);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        /// <summary>
        /// 자동 재빌드를 유발하지 않아야 하는 경로인지 판정한다 (순수 함수 — 테스트 대상).
        /// Assets 아래의 런타임 스크립트·에셋만 대상이고, 에디터 전용 폴더·SDK 설정·.meta·문서는 제외한다.
        /// </summary>
        internal static bool IsRelevantAssetPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            path = path.Replace('\\', '/');
            if (!path.StartsWith("Assets/")) return false;
            if (path.EndsWith(".meta") || path.EndsWith(".md")) return false;
            if (path.StartsWith("Assets/AppsInToss/")) return false;
            if (path.Contains("/Editor/")) return false;
            return true;
        }

        internal static bool AnyRelevant(string[] paths)
        {
            if (paths == null) return false;
            foreach (var p in paths)
            {
                if (IsRelevantAssetPath(p)) return true;
            }
            return false;
        }

        /// <summary>임포트·삭제·이동 알림에서 호출. 조건이 맞으면 디바운스된 재빌드를 예약한다.</summary>
        internal static void OnAssetsChanged(string[] imported, string[] deleted, string[] moved)
        {
            if (!Enabled) return;
            if (EditorApplication.timeSinceStartup < _cooldownUntil) return;
            if (AppsInTossMenu.IsDevServerBuildInProgress) return;
            if (!AppsInTossMenu.IsDevServerRunning) return;
            if (!AnyRelevant(imported) && !AnyRelevant(deleted) && !AnyRelevant(moved)) return;

            SessionState.SetBool(PendingKey, true);
            _dueAt = EditorApplication.timeSinceStartup + DebounceSeconds; // 연속 저장은 마지막 저장 기준으로 다시 센다
            Schedule();
        }

        /// <summary>빌드가 끝나면(성공·실패·취소 모두) 빌드가 만든 에셋 변경을 무시하도록 쿨다운을 건다.</summary>
        internal static void NotifyBuildFinished()
        {
            _cooldownUntil = EditorApplication.timeSinceStartup + CooldownSeconds;
            SessionState.SetBool(PendingKey, false);
        }

        private static void Schedule()
        {
            if (_dueAt <= 0) _dueAt = EditorApplication.timeSinceStartup + DebounceSeconds;
            if (_scheduled) return;
            _scheduled = true;
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (EditorApplication.timeSinceStartup < _dueAt) return;

            // 컴파일·임포트·다른 빌드가 끝날 때까지 기다린다.
            if (EditorApplication.isCompiling || EditorApplication.isUpdating
                || BuildPipeline.isBuildingPlayer || AppsInTossMenu.IsDevServerBuildInProgress)
            {
                _dueAt = EditorApplication.timeSinceStartup + 1.0;
                return;
            }

            EditorApplication.update -= Tick;
            _scheduled = false;
            _dueAt = 0;
            SessionState.SetBool(PendingKey, false);

            if (!Enabled || !AppsInTossMenu.IsDevServerRunning) return;
            Debug.Log("AIT: 저장된 변경을 감지해 Dev 서버를 자동으로 다시 빌드합니다. (AIT > Local Debug > Auto Rebuild on Save로 끌 수 있습니다)");
            AppsInTossMenu.RebuildAndReloadDevServer();
        }
    }

    /// <summary>에셋 임포트 완료 알림을 <see cref="AITAutoRebuild"/>로 전달한다.</summary>
    internal class AITAutoRebuildPostprocessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(
            string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
        {
            AITAutoRebuild.OnAssetsChanged(importedAssets, deletedAssets, movedAssets);
        }
    }
}
