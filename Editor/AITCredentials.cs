using UnityEngine;
using UnityEditor;
using System.IO;

namespace AppsInToss
{
    /// <summary>
    /// [레거시] 이전 SDK 버전이 배포 키를 프로젝트 파일(Assets/AppsInToss/Editor/AITCredentials.asset)에
    /// 저장하던 ScriptableObject. 지금은 배포 키를 ait CLI 자격 증명 프로필(ait token add)에만 저장한다.
    /// 기존 에셋을 읽어 프로필로 옮기고 지울 수 있도록 클래스(스크립트 GUID)만 유지하며,
    /// 새 에셋은 더 이상 만들지 않는다. 마이그레이션: Editor/Menu/AITLegacyCredentialsMigration.cs
    /// </summary>
    [System.Serializable]
    public class AITCredentials : ScriptableObject
    {
        [Header("배포 설정")]
        [Tooltip("(레거시) 이전 버전에서 저장한 배포 키. 'ait token add'로 옮긴 뒤 삭제됩니다.")]
        public string deploymentKey = "";

        /// <summary>
        /// 배포 키가 유효한지 확인
        /// </summary>
        public bool IsDeploymentKeyValid()
        {
            return !string.IsNullOrWhiteSpace(deploymentKey);
        }
    }

    /// <summary>
    /// 레거시 AITCredentials 에셋 조회 유틸리티 (읽기 전용, 생성하지 않음)
    /// </summary>
    public static class AITCredentialsUtil
    {
        internal const string CREDENTIALS_PATH = "Assets/AppsInToss/Editor/AITCredentials.asset";

        /// <summary>
        /// 레거시 에셋이 있으면 로드하고, 없으면 null을 반환한다. 에셋을 새로 만들지 않는다.
        /// </summary>
        internal static AITCredentials LoadLegacyIfExists()
        {
            if (!File.Exists(CREDENTIALS_PATH)) return null;
            return AssetDatabase.LoadAssetAtPath<AITCredentials>(CREDENTIALS_PATH);
        }

        /// <summary>
        /// 레거시 에셋에 아직 키가 남아 있는지 확인한다.
        /// </summary>
        internal static bool HasLegacyKey()
        {
            var legacy = LoadLegacyIfExists();
            return legacy != null && legacy.IsDeploymentKeyValid();
        }
    }
}
