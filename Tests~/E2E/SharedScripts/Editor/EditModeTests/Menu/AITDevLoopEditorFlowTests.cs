// -----------------------------------------------------------------------
// AITDevLoopEditorFlowTests.cs
// Level 0: GUI로만 확인하던 에디터 개발 루프 흐름의 대리 검증.
//   - AIT 메뉴 항목(배포 키 설정, Rebuild && Reload Browser, Auto Rebuild on Save) 등록과 validate 함수
//   - 자동 재빌드 디바운스(3초)·쿨다운(10초)을 주입한 시계로 검증
//   - 배포 키 창 생성·닫기와 입력란 구성
//   - 레거시 AITCredentials 에셋 마이그레이션 중 사용자 확인이 필요 없는 분기
// 실제 WebGL 빌드와 'ait token add' 실행은 하지 않는다.
// -----------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using AppsInToss;
using AppsInToss.Editor;
using AppsInToss.Editor.Menu;

[TestFixture]
public class AITDevLoopEditorFlowTests
{
    private const string DeployKeyMenu = "AIT/Set Deploy Key (배포 키 설정)";
    private const string RebuildMenu = "AIT/Local Debug/Rebuild && Reload Browser";
    private const string AutoRebuildMenu = "AIT/Local Debug/Auto Rebuild on Save";

    private bool _hadPref;
    private bool _savedPref;

    [SetUp]
    public void SetUp()
    {
        _hadPref = EditorPrefs.HasKey(AITAutoRebuild.PrefKey);
        _savedPref = EditorPrefs.GetBool(AITAutoRebuild.PrefKey, false);
        EditorPrefs.DeleteKey(AITAutoRebuild.PrefKey);
        AITAutoRebuild.ResetStateForTests();
    }

    [TearDown]
    public void TearDown()
    {
        if (_hadPref) EditorPrefs.SetBool(AITAutoRebuild.PrefKey, _savedPref);
        else EditorPrefs.DeleteKey(AITAutoRebuild.PrefKey);
        AITAutoRebuild.ResetStateForTests();
    }

    // ==================== 메뉴 등록 ====================

    private static List<(MethodInfo Method, MenuItem Attr)> CollectMenuItems()
    {
        var result = new List<(MethodInfo, MenuItem)>();
        const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        foreach (var type in typeof(AITAutoRebuild).Assembly.GetTypes())
        {
            foreach (var m in type.GetMethods(flags))
            {
                foreach (var attr in m.GetCustomAttributes(typeof(MenuItem), false).Cast<MenuItem>())
                {
                    result.Add((m, attr));
                }
            }
        }
        return result;
    }

    [TestCase(DeployKeyMenu)]
    [TestCase(RebuildMenu)]
    [TestCase(AutoRebuildMenu)]
    public void MenuItem_IsRegistered(string path)
    {
        var items = CollectMenuItems();
        Assert.IsTrue(items.Any(i => i.Attr.menuItem == path && !i.Attr.validate),
            $"메뉴 항목이 등록되어 있지 않습니다: {path}");
    }

    [TestCase(RebuildMenu)]
    [TestCase(AutoRebuildMenu)]
    public void MenuItem_HasValidateFunctionReturningBool(string path)
    {
        var validators = CollectMenuItems().Where(i => i.Attr.menuItem == path && i.Attr.validate).ToList();
        Assert.AreEqual(1, validators.Count, $"validate 함수가 정확히 1개여야 합니다: {path}");
        var method = validators[0].Method;
        Assert.AreEqual(typeof(bool), method.ReturnType);
        Assert.AreEqual(0, method.GetParameters().Length);
    }

    [Test]
    public void MenuItem_RebuildValidate_AllowsWhenNoBuildRunning()
    {
        var validator = CollectMenuItems().Single(i => i.Attr.menuItem == RebuildMenu && i.Attr.validate).Method;
        Assert.IsFalse(AppsInTossMenu.IsDevServerBuildInProgress, "테스트 전제: Dev 서버 빌드가 진행 중이 아니어야 합니다.");
        Assert.IsTrue((bool)validator.Invoke(null, null));
    }

    [Test]
    public void MenuItem_AutoRebuildValidate_AlwaysEnabled()
    {
        var validator = CollectMenuItems().Single(i => i.Attr.menuItem == AutoRebuildMenu && i.Attr.validate).Method;
        Assert.IsTrue((bool)validator.Invoke(null, null));
        AITAutoRebuild.Enabled = true;
        Assert.IsTrue((bool)validator.Invoke(null, null));
    }

    [Test]
    public void MenuItem_AutoRebuildToggle_FlipsAndRestores()
    {
        var toggle = CollectMenuItems().Single(i => i.Attr.menuItem == AutoRebuildMenu && !i.Attr.validate).Method;
        Assert.IsFalse(AITAutoRebuild.Enabled, "기본값은 꺼짐이어야 합니다.");
        toggle.Invoke(null, null);
        Assert.IsTrue(AITAutoRebuild.Enabled);
        Assert.IsTrue(EditorPrefs.GetBool(AITAutoRebuild.PrefKey, false), "EditorPrefs에 영속되어야 합니다.");
        toggle.Invoke(null, null);
        Assert.IsFalse(AITAutoRebuild.Enabled);
    }

    // ==================== 디바운스 / 쿨다운 ====================

    private static readonly string[] RelevantPaths = { "Assets/Scripts/Player.cs" };
    private static readonly string[] IrrelevantPaths = { "Assets/Scripts/Player.cs.meta" };
    private static readonly string[] None = new string[0];

    [Test]
    public void TryArm_Disabled_DoesNothing()
    {
        AITAutoRebuild.Clock = () => 100.0;
        Assert.IsFalse(AITAutoRebuild.TryArm(RelevantPaths, None, None, serverRunning: true, buildInProgress: false));
        Assert.IsFalse(AITAutoRebuild.IsPending);
        Assert.AreEqual(0.0, AITAutoRebuild.DueAt);
    }

    [Test]
    public void TryArm_ServerStoppedOrBuildRunning_DoesNothing()
    {
        AITAutoRebuild.Enabled = true;
        AITAutoRebuild.Clock = () => 100.0;
        Assert.IsFalse(AITAutoRebuild.TryArm(RelevantPaths, None, None, serverRunning: false, buildInProgress: false));
        Assert.IsFalse(AITAutoRebuild.TryArm(RelevantPaths, None, None, serverRunning: true, buildInProgress: true));
        Assert.IsFalse(AITAutoRebuild.IsPending);
    }

    [Test]
    public void TryArm_IrrelevantPaths_DoesNothing()
    {
        AITAutoRebuild.Enabled = true;
        AITAutoRebuild.Clock = () => 100.0;
        Assert.IsFalse(AITAutoRebuild.TryArm(IrrelevantPaths, None, None, serverRunning: true, buildInProgress: false));
        Assert.IsFalse(AITAutoRebuild.IsPending);
    }

    [Test]
    public void TryArm_Relevant_SchedulesAfterDebounce()
    {
        AITAutoRebuild.Enabled = true;
        AITAutoRebuild.Clock = () => 100.0;
        Assert.AreEqual(3.0, AITAutoRebuild.DebounceSeconds);
        Assert.IsTrue(AITAutoRebuild.TryArm(RelevantPaths, None, None, serverRunning: true, buildInProgress: false));
        Assert.IsTrue(AITAutoRebuild.IsPending);
        Assert.AreEqual(103.0, AITAutoRebuild.DueAt, 1e-9);
    }

    [Test]
    public void TryArm_DeletedOrMovedPaths_AlsoCount()
    {
        AITAutoRebuild.Enabled = true;
        AITAutoRebuild.Clock = () => 100.0;
        Assert.IsTrue(AITAutoRebuild.TryArm(None, RelevantPaths, None, serverRunning: true, buildInProgress: false));
        Assert.IsTrue(AITAutoRebuild.TryArm(None, None, RelevantPaths, serverRunning: true, buildInProgress: false));
    }

    [Test]
    public void TryArm_RepeatedSaves_PushDueTimeFromLastSave()
    {
        AITAutoRebuild.Enabled = true;
        double now = 100.0;
        AITAutoRebuild.Clock = () => now;
        AITAutoRebuild.TryArm(RelevantPaths, None, None, true, false);
        Assert.AreEqual(103.0, AITAutoRebuild.DueAt, 1e-9);

        now = 102.0; // 첫 마감 전에 다시 저장
        AITAutoRebuild.TryArm(RelevantPaths, None, None, true, false);
        Assert.AreEqual(105.0, AITAutoRebuild.DueAt, 1e-9, "연속 저장은 마지막 저장 기준으로 다시 세어야 합니다.");
    }

    [Test]
    public void NotifyBuildFinished_StartsCooldownAndClearsPending()
    {
        AITAutoRebuild.Enabled = true;
        double now = 200.0;
        AITAutoRebuild.Clock = () => now;
        AITAutoRebuild.TryArm(RelevantPaths, None, None, true, false);
        Assert.IsTrue(AITAutoRebuild.IsPending);

        AITAutoRebuild.NotifyBuildFinished();
        Assert.IsFalse(AITAutoRebuild.IsPending);
        Assert.AreEqual(10.0, AITAutoRebuild.CooldownSeconds);
        Assert.AreEqual(210.0, AITAutoRebuild.CooldownUntil, 1e-9);

        // 쿨다운 동안(빌드가 만든 에셋 변경)은 무시
        now = 209.9;
        Assert.IsFalse(AITAutoRebuild.TryArm(RelevantPaths, None, None, true, false));
        Assert.IsFalse(AITAutoRebuild.IsPending);

        // 쿨다운이 끝나면 다시 예약
        now = 210.0;
        Assert.IsTrue(AITAutoRebuild.TryArm(RelevantPaths, None, None, true, false));
        Assert.AreEqual(213.0, AITAutoRebuild.DueAt, 1e-9);
    }

    // ==================== 배포 키 창 ====================

    [Test]
    public void DeployKeyWindow_CreateAndDestroy_HasProfileAndKeyFields()
    {
        var window = ScriptableObject.CreateInstance<AITDeployKeyWindow>();
        try
        {
            Assert.IsNotNull(window);
            const BindingFlags f = BindingFlags.Instance | BindingFlags.NonPublic;
            var profile = typeof(AITDeployKeyWindow).GetField("_profile", f);
            var key = typeof(AITDeployKeyWindow).GetField("_key", f);
            Assert.IsNotNull(profile, "프로필 입력 필드가 있어야 합니다.");
            Assert.IsNotNull(key, "배포 키 입력 필드가 있어야 합니다.");
            Assert.AreEqual(typeof(string), profile.FieldType);
            Assert.AreEqual(typeof(string), key.FieldType);
            Assert.AreEqual(AITDeployKeyStore.DefaultProfile, (string)profile.GetValue(window));

            // 창이 닫힐 때(OnDisable) 입력란에 남은 키를 비운다.
            key.SetValue(window, "dummy-value");
            typeof(AITDeployKeyWindow).GetMethod("OnDisable", f).Invoke(window, null);
            Assert.AreEqual("", (string)key.GetValue(window));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(window);
        }
    }

    [Test]
    public void DeployKeyWindow_ShowAndClose_DoesNotThrow()
    {
        // 그래픽 장치가 없는 배치 실행(-nographics)에서는 창을 띄우면 "No graphic device is available" 오류가 로그에 남는다.
        if (Application.isBatchMode || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
        {
            Assert.Ignore("그래픽 장치가 없는 배치 모드에서는 EditorWindow를 열 수 없어 건너뜁니다. (생성·필드 검증은 DeployKeyWindow_CreateAndDestroy_* 테스트가 담당)");
        }

        AITDeployKeyWindow window = null;
        try
        {
            AITDeployKeyWindow.ShowWindow();
            var open = Resources.FindObjectsOfTypeAll<AITDeployKeyWindow>();
            Assert.AreEqual(1, open.Length, "창이 하나 열려야 합니다.");
            window = open[0];
        }
        finally
        {
            if (window != null) window.Close();
        }
        Assert.AreEqual(0, Resources.FindObjectsOfTypeAll<AITDeployKeyWindow>().Length, "닫은 뒤에는 창이 남지 않아야 합니다.");
    }

    // ==================== 레거시 자격 증명 마이그레이션 ====================

    [Test]
    public void LegacyMigration_NoAsset_ReturnsTrue()
    {
        Assume.That(File.Exists(AITCredentialsUtil.CREDENTIALS_PATH), Is.False, "프로젝트에 실제 레거시 에셋이 있어 건너뜁니다.");
        Assert.IsTrue(AITLegacyCredentialsMigration.Run(userInitiated: false));
    }

    [Test]
    public void LegacyMigration_EmptyLegacyAsset_IsDeletedSilently()
    {
        Assume.That(File.Exists(AITCredentialsUtil.CREDENTIALS_PATH), Is.False, "프로젝트에 실제 레거시 에셋이 있어 건너뜁니다.");
        var createdFolders = EnsureFolders(Path.GetDirectoryName(AITCredentialsUtil.CREDENTIALS_PATH).Replace('\\', '/'));
        try
        {
            var asset = ScriptableObject.CreateInstance<AITCredentials>();
            asset.deploymentKey = "";
            AssetDatabase.CreateAsset(asset, AITCredentialsUtil.CREDENTIALS_PATH);
            AssetDatabase.SaveAssets();
            Assert.IsTrue(File.Exists(AITCredentialsUtil.CREDENTIALS_PATH));

            // 빈 키는 다이얼로그·'ait token add' 없이 정리되어야 한다.
            Assert.IsTrue(AITLegacyCredentialsMigration.Run(userInitiated: false));
            Assert.IsFalse(File.Exists(AITCredentialsUtil.CREDENTIALS_PATH), "빈 레거시 에셋은 삭제되어야 합니다.");
        }
        finally
        {
            AssetDatabase.DeleteAsset(AITCredentialsUtil.CREDENTIALS_PATH);
            foreach (var folder in createdFolders) AssetDatabase.DeleteAsset(folder);
        }
    }

    [Test]
    public void LegacyMigration_KeyPresent_NonInteractive_KeepsAssetAndDoesNotMigrate()
    {
        Assume.That(AITPlatformHelper.IsNonInteractive, Is.True, "대화형 환경에서는 확인 다이얼로그가 떠서 건너뜁니다.");
        Assume.That(File.Exists(AITCredentialsUtil.CREDENTIALS_PATH), Is.False, "프로젝트에 실제 레거시 에셋이 있어 건너뜁니다.");
        var createdFolders = EnsureFolders(Path.GetDirectoryName(AITCredentialsUtil.CREDENTIALS_PATH).Replace('\\', '/'));
        try
        {
            var asset = ScriptableObject.CreateInstance<AITCredentials>();
            asset.deploymentKey = "dummy-value-not-a-real-key";
            AssetDatabase.CreateAsset(asset, AITCredentialsUtil.CREDENTIALS_PATH);
            AssetDatabase.SaveAssets();

            Assert.IsFalse(AITLegacyCredentialsMigration.Run(userInitiated: false), "사람이 없으면 이동하지 않고 false를 반환해야 합니다.");
            Assert.IsTrue(File.Exists(AITCredentialsUtil.CREDENTIALS_PATH), "이동하지 않았으면 에셋은 그대로여야 합니다.");
        }
        finally
        {
            AssetDatabase.DeleteAsset(AITCredentialsUtil.CREDENTIALS_PATH);
            foreach (var folder in createdFolders) AssetDatabase.DeleteAsset(folder);
        }
    }

    /// <summary>없는 폴더만 만들고, 만든 폴더 경로를 (깊은 것부터) 반환한다.</summary>
    private static List<string> EnsureFolders(string folderPath)
    {
        var created = new List<string>();
        var parts = folderPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
                created.Insert(0, next);
            }
            current = next;
        }
        return created;
    }
}
