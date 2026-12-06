using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AppsInToss.Editor.Menu
{
    /// <summary>
    /// 배포 키 설정 창. 키를 <c>ait token add &lt;프로필&gt;</c>(CLI 자격 증명 프로필)에 등록하고
    /// 배포에 쓸 프로필을 고른다. 키는 프로젝트 파일·EditorPrefs·Unity 설정 어디에도 저장하지 않고,
    /// 입력란은 저장 직후와 창이 닫힐 때 비운다.
    /// </summary>
    internal class AITDeployKeyWindow : EditorWindow
    {
        private string _profile = AITDeployKeyStore.DefaultProfile;
        private string _key = "";
        private List<string> _profiles = new List<string>();
        private bool _busy;
        private string _status;
        private MessageType _statusType = MessageType.None;

        [MenuItem("AIT/Set Deploy Key (배포 키 설정)", false, 33)]
        internal static void ShowWindow()
        {
            var window = GetWindow<AITDeployKeyWindow>(true, "Apps in Toss - 배포 키 설정", true);
            window.minSize = new Vector2(420, 250);
            window._profile = AITDeployKeyStore.GetSelectedProfile();
            window.RefreshProfiles();
            window.Show();
        }

        private void OnEnable() => RefreshProfiles();

        // 도메인 리로드·창 닫힘 때 입력란에 남은 키를 버린다.
        private void OnDisable() => _key = "";

        private void RefreshProfiles() => _profiles = AITDeployKeyStore.ListProfiles();

        private void OnGUI()
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.HelpBox(
                "배포 키는 ait CLI의 자격 증명 프로필(ait token add)에만 저장됩니다. " +
                "프로젝트 파일에는 남지 않고, 명령행 인자로도 전달되지 않습니다.",
                MessageType.Info);

            EditorGUILayout.Space(6);
            using (new EditorGUI.DisabledScope(_busy))
            {
                DrawProfileField();

                bool exists = _profiles.Contains(_profile);
                EditorGUILayout.LabelField("저장 상태",
                    AITDeployKeyStore.IsValidProfileName(_profile)
                        ? (exists ? "저장된 키 있음 (다시 입력하면 덮어씁니다)" : "저장된 키 없음")
                        : "프로필 이름이 올바르지 않습니다");

                _key = EditorGUILayout.PasswordField("배포 키 (API Key)", _key);

                EditorGUILayout.Space(4);
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(
                        !AITDeployKeyStore.IsValidProfileName(_profile) || !AITDeployKeyStore.IsKeyInputSafe(_key)))
                    {
                        if (GUILayout.Button(_busy ? "저장 중..." : "저장 (ait token add)", GUILayout.Height(24)))
                        {
                            Save();
                        }
                    }
                    if (GUILayout.Button("닫기", GUILayout.Height(24), GUILayout.Width(70)))
                    {
                        Close();
                    }
                }
            }

            if (!string.IsNullOrEmpty(_status))
            {
                EditorGUILayout.Space(6);
                EditorGUILayout.HelpBox(_status, _statusType);
            }
        }

        private void DrawProfileField()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                _profile = EditorGUILayout.TextField("프로필", _profile);
                if (_profiles.Count > 0 && GUILayout.Button("선택", GUILayout.Width(50)))
                {
                    var menu = new GenericMenu();
                    foreach (var name in _profiles)
                    {
                        string captured = name;
                        menu.AddItem(new GUIContent(name), name == _profile, () => { _profile = captured; Repaint(); });
                    }
                    menu.ShowAsContext();
                }
            }
        }

        private void Save()
        {
            if (_busy) return;
            string profile = _profile;
            _busy = true;
            _status = null;

            AITDeployKeyStore.TokenAddResult result;
            try
            {
                // PathValidator가 Unity API(Application.dataPath)를 쓰므로 메인 스레드에서 실행한다.
                // 호출은 수 초 안에 끝나며 키는 stdin으로만 전달된다.
                EditorUtility.DisplayProgressBar("Apps in Toss", "배포 키를 저장하는 중...", 0.5f);
                result = AITDeployKeyStore.AddToken(profile, _key);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                _busy = false;
            }

            _status = result.Message;
            _statusType = result.Success ? MessageType.Info : MessageType.Error;
            if (result.Success)
            {
                _key = "";
                AITDeployKeyStore.SetSelectedProfile(profile);
            }
            RefreshProfiles();
            Repaint();
        }
    }
}
