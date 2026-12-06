// -----------------------------------------------------------------------
// AITDevLoopTests.cs
// Level 0: 에디터 개발 루프(재빌드 후 브라우저 자동 새로 고침, 저장 시 자동 재빌드 옵션) 회귀 가드.
//   - 자동 재빌드는 기본 꺼짐, 대상 경로 필터
//   - 신호 파일 이름이 Editor(AITDevReload)와 vite.config.ts 템플릿에서 일치하고 플러그인이 등록되는지
// -----------------------------------------------------------------------

using System;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using AppsInToss;
using AppsInToss.Editor;
using AppsInToss.Editor.Menu;

[TestFixture]
public class AITDevLoopTests
{
    private bool _hadPref;
    private bool _savedPref;
    private string _tmp;

    [SetUp]
    public void SetUp()
    {
        _hadPref = EditorPrefs.HasKey(AITAutoRebuild.PrefKey);
        _savedPref = EditorPrefs.GetBool(AITAutoRebuild.PrefKey, false);
        EditorPrefs.DeleteKey(AITAutoRebuild.PrefKey);
        _tmp = Path.Combine(Path.GetTempPath(), "ait-devloop-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tmp);
    }

    [TearDown]
    public void TearDown()
    {
        if (_hadPref) EditorPrefs.SetBool(AITAutoRebuild.PrefKey, _savedPref);
        else EditorPrefs.DeleteKey(AITAutoRebuild.PrefKey);
        try { if (Directory.Exists(_tmp)) Directory.Delete(_tmp, true); } catch { /* 임시 폴더 정리 실패 무시 */ }
    }

    [Test]
    public void AutoRebuild_DefaultsToOff()
    {
        Assert.IsFalse(AITAutoRebuild.Enabled);
    }

    [Test]
    public void AutoRebuild_Toggle_RoundTrips()
    {
        AITAutoRebuild.Enabled = true;
        Assert.IsTrue(AITAutoRebuild.Enabled);
        AITAutoRebuild.Enabled = false;
        Assert.IsFalse(AITAutoRebuild.Enabled);
    }

    [TestCase("Assets/Scripts/Player.cs", true)]
    [TestCase("Assets/Scenes/Main.unity", true)]
    [TestCase("Assets/Art/hero.png", true)]
    [TestCase("Assets\\Scripts\\Player.cs", true)]
    [TestCase("Assets/Scripts/Player.cs.meta", false)]
    [TestCase("Assets/Scripts/Editor/Tool.cs", false)]
    [TestCase("Assets/AppsInToss/Editor/AITConfig.asset", false)]
    [TestCase("Assets/AppsInToss/AITConfig.asset", false)]
    [TestCase("Assets/Docs/notes.md", false)]
    [TestCase("Packages/manifest.json", false)]
    [TestCase("ProjectSettings/ProjectSettings.asset", false)]
    [TestCase("", false)]
    [TestCase(null, false)]
    public void IsRelevantAssetPath_Cases(string path, bool expected)
    {
        Assert.AreEqual(expected, AITAutoRebuild.IsRelevantAssetPath(path));
    }

    [Test]
    public void AnyRelevant_NullAndMixed()
    {
        Assert.IsFalse(AITAutoRebuild.AnyRelevant(null));
        Assert.IsFalse(AITAutoRebuild.AnyRelevant(new[] { "Assets/A.meta", "Packages/x" }));
        Assert.IsTrue(AITAutoRebuild.AnyRelevant(new[] { "Packages/x", "Assets/A.cs" }));
    }

    [Test]
    public void DevReload_Signal_WritesAndUpdatesSentinel()
    {
        Assert.IsTrue(AITDevReload.Signal(_tmp));
        string path = AITDevReload.GetSentinelPath(_tmp);
        Assert.IsTrue(File.Exists(path));
        string first = File.ReadAllText(path);

        System.Threading.Thread.Sleep(20);
        Assert.IsTrue(AITDevReload.Signal(_tmp));
        Assert.AreNotEqual(first, File.ReadAllText(path), "신호는 매번 파일을 갱신해야 합니다.");
    }

    [Test]
    public void DevReload_Signal_MissingDirectory_ReturnsFalseWithoutThrowing()
    {
        Assert.IsFalse(AITDevReload.Signal(Path.Combine(_tmp, "nope")));
        Assert.IsFalse(AITDevReload.Signal(null));
    }

    [Test]
    public void ViteTemplate_RegistersRebuildReloadPluginWithMatchingSentinel()
    {
        Assert.IsTrue(
            AITPackagePathResolver.TryResolveDirectory("WebGLTemplates", out string templates, typeof(AITConvertCore)),
            "SDK WebGLTemplates 폴더를 찾지 못했습니다.");
        string vite = File.ReadAllText(Path.Combine(templates, "AITTemplate", "BuildConfig~", "vite.config.ts"));

        StringAssert.Contains("'" + AITDevReload.SentinelFileName + "'", vite,
            "vite.config.ts의 신호 파일 이름이 AITDevReload.SentinelFileName과 달라졌습니다.");
        StringAssert.Contains("function aitRebuildReloadPlugin", vite);
        StringAssert.Contains("aitRebuildReloadPlugin()]", vite, "플러그인이 plugins 배열에 등록되어야 합니다.");
        StringAssert.Contains("apply: 'serve'", vite);
    }
}
