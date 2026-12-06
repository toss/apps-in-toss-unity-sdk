using System;
using UnityEditor;
using UnityEngine;

namespace AppsInToss.Editor.Menu
{
    /// <summary>
    /// 이전 버전이 프로젝트 파일(AITCredentials.asset)에 저장한 배포 키를 ait CLI 자격 증명 프로필로
    /// 한 번 옮기고, 에셋에서 키를 지운다. 사용자가 다이얼로그에서 동의해야만 진행하며
    /// 키는 stdin으로만 <c>ait token add</c>에 전달된다 (<see cref="AITDeployKeyStore.AddToken"/>).
    /// </summary>
    [InitializeOnLoad]
    internal static class AITLegacyCredentialsMigration
    {
        private const string SessionPromptedKey = "AppsInToss.LegacyKeyPrompted";

        static AITLegacyCredentialsMigration()
        {
            // 에디터 기동·도메인 리로드 직후 한 세션에 한 번만 안내 (배치 모드 제외)
            EditorApplication.delayCall += () =>
            {
                try
                {
                    if (Application.isBatchMode) return;
                    if (SessionState.GetBool(SessionPromptedKey, false)) return;
                    if (!AITCredentialsUtil.HasLegacyKey()) return;
                    SessionState.SetBool(SessionPromptedKey, true);
                    Run(userInitiated: false);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"AIT: 레거시 배포 키 확인 중 오류 (무시됨): {e.Message}");
                }
            };
        }

        /// <summary>
        /// 레거시 키가 있으면 이동 여부를 묻고 진행한다.
        /// </summary>
        /// <returns>
        /// 레거시 키가 없거나 이동을 마쳤으면 true, 사용자가 미루었거나 실패했으면 false.
        /// </returns>
        internal static bool Run(bool userInitiated)
        {
            var legacy = AITCredentialsUtil.LoadLegacyIfExists();
            if (legacy == null) return true;

            if (!legacy.IsDeploymentKeyValid())
            {
                // 키가 비어 있는 빈 껍데기 에셋은 조용히 정리한다.
                AssetDatabase.DeleteAsset(AITCredentialsUtil.CREDENTIALS_PATH);
                return true;
            }

            // CI·배치처럼 사람이 없는 환경에서는 묻지 않고 건드리지 않는다.
            if (AITPlatformHelper.IsNonInteractive) return false;

            string profile = AITDeployKeyStore.GetSelectedProfile();
            string overwriteNote = AITDeployKeyStore.HasProfile(profile)
                ? $"\n\n주의: '{profile}' 프로필에는 이미 키가 저장되어 있어 이 키로 덮어씁니다."
                : "";

            bool move = EditorUtility.DisplayDialog(
                "배포 키를 안전한 곳으로 옮길까요?",
                $"이전 버전에서 프로젝트 파일({AITCredentialsUtil.CREDENTIALS_PATH})에 저장한 배포 키가 남아 있습니다.\n\n" +
                $"'ait token add'로 ait CLI 자격 증명 프로필 '{profile}'에 옮기고, 이 파일에서 키를 삭제합니다. " +
                "키는 프로젝트가 아니라 사용자 홈 디렉터리에 저장되며 명령행 인자로 전달되지 않습니다." +
                overwriteNote +
                "\n\n이 파일이 Git에 커밋된 적이 있다면 콘솔에서 키를 재발급하는 것을 권장합니다.",
                "옮기기",
                "나중에");

            if (!move) return false;

            AITDeployKeyStore.TokenAddResult result;
            try
            {
                EditorUtility.DisplayProgressBar("Apps in Toss", "배포 키를 옮기는 중...", 0.5f);
                result = AITDeployKeyStore.AddToken(profile, legacy.deploymentKey);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            if (!result.Success)
            {
                EditorUtility.DisplayDialog(
                    "배포 키 이동 실패",
                    result.Message + "\n\n기존 파일은 그대로 두었습니다. AIT > Set Deploy Key에서 직접 등록하거나 나중에 다시 시도해주세요.",
                    "확인");
                return false;
            }

            // 키를 먼저 지워 저장한 뒤 에셋 자체를 삭제한다 (삭제가 실패해도 키는 남지 않는다).
            legacy.deploymentKey = "";
            EditorUtility.SetDirty(legacy);
            AssetDatabase.SaveAssets();
            AssetDatabase.DeleteAsset(AITCredentialsUtil.CREDENTIALS_PATH);

            EditorUtility.DisplayDialog(
                "배포 키 이동 완료",
                $"배포 키를 '{profile}' 프로필로 옮기고 프로젝트 파일에서 삭제했습니다.\n\n이제 배포는 이 프로필로 실행됩니다. 프로필은 AIT > Set Deploy Key에서 바꿀 수 있습니다.",
                "확인");
            return true;
        }
    }
}
