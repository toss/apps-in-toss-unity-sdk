using System;
using System.IO;
using UnityEngine;

namespace AppsInToss.Editor.Menu
{
    /// <summary>
    /// 재빌드가 끝났음을 실행 중인 Vite dev 서버에 알린다. ait-build 루트의 신호 파일(.ait-reload)을
    /// 갱신하면 vite.config.ts의 aitRebuildReloadPlugin이 이를 감지해 연결된 브라우저 탭을 전체 새로 고침한다.
    /// 신호 파일 내용은 의미가 없고(타임스탬프) 갱신 자체가 신호다.
    /// internal 멤버는 Editor/AssemblyInfo.cs 의 InternalsVisibleTo 를 통해 테스트 어셈블리에서 접근됩니다.
    /// </summary>
    internal static class AITDevReload
    {
        /// <summary>vite.config.ts의 aitRebuildReloadPlugin과 일치해야 하는 신호 파일 이름.</summary>
        internal const string SentinelFileName = ".ait-reload";

        internal static string GetSentinelPath(string buildProjectPath) =>
            Path.Combine(buildProjectPath, SentinelFileName);

        /// <summary>
        /// 신호 파일을 갱신한다. 실패해도 throw하지 않으며(개발 루프 편의 기능), 성공 여부를 반환한다.
        /// </summary>
        internal static bool Signal(string buildProjectPath)
        {
            try
            {
                if (string.IsNullOrEmpty(buildProjectPath) || !Directory.Exists(buildProjectPath)) return false;
                File.WriteAllText(GetSentinelPath(buildProjectPath), DateTime.UtcNow.ToString("o"));
                Debug.Log("AIT: 브라우저 새로 고침 신호를 보냈습니다.");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"AIT: 브라우저 새로 고침 신호 전송 실패 (수동으로 새로 고침하세요): {e.Message}");
                return false;
            }
        }
    }
}
