// -----------------------------------------------------------------------
// AITDeployKeyStoreTests.cs
// Level 0: 배포 키 저장 경로(ait token add 프로필) 회귀 가드.
//   - 프로필 이름 검증, 자격 증명 JSON에서 이름만 추출, 키가 명령 문자열·환경변수에 실리지 않는지
//   - stdin 전달 + 로그 마스킹 (실제 자식 프로세스, Windows는 건너뜀)
//   - 레거시 AITCredentials.asset을 새로 만들지 않는지
// 서버·실제 ait CLI는 호출하지 않는다.
// -----------------------------------------------------------------------

using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using AppsInToss;
using AppsInToss.Editor;
using AppsInToss.Editor.Menu;

[TestFixture]
public class AITDeployKeyStoreTests
{
    private const string FakeKey = "fake-key-DO-NOT-LEAK-12345";
    private string _savedProfilePref;
    private bool _hadProfilePref;

    [SetUp]
    public void SetUp()
    {
        _hadProfilePref = EditorPrefs.HasKey(AITDeployKeyStore.ProfilePrefKey);
        _savedProfilePref = EditorPrefs.GetString(AITDeployKeyStore.ProfilePrefKey, "");
        EditorPrefs.DeleteKey(AITDeployKeyStore.ProfilePrefKey);
    }

    [TearDown]
    public void TearDown()
    {
        if (_hadProfilePref) EditorPrefs.SetString(AITDeployKeyStore.ProfilePrefKey, _savedProfilePref);
        else EditorPrefs.DeleteKey(AITDeployKeyStore.ProfilePrefKey);
    }

    // ---- 프로필 이름 ----

    [TestCase("default", true)]
    [TestCase("dev", true)]
    [TestCase("my-app_1.prod", true)]
    [TestCase("", false)]
    [TestCase(null, false)]
    [TestCase("-flag", false)]
    [TestCase(".hidden", false)]
    [TestCase("a b", false)]
    [TestCase("a;b", false)]
    [TestCase("a\"b", false)]
    [TestCase("a$b", false)]
    [TestCase("한글", false)]
    public void IsValidProfileName_Cases(string name, bool expected)
    {
        Assert.AreEqual(expected, AITDeployKeyStore.IsValidProfileName(name));
    }

    [Test]
    public void IsValidProfileName_TooLong_ReturnsFalse()
    {
        Assert.IsFalse(AITDeployKeyStore.IsValidProfileName(new string('a', AITDeployKeyStore.MaxProfileNameLength + 1)));
        Assert.IsTrue(AITDeployKeyStore.IsValidProfileName(new string('a', AITDeployKeyStore.MaxProfileNameLength)));
    }

    // ---- 프로필 선택 (EditorPrefs, 이름만) ----

    [Test]
    public void GetSelectedProfile_Unset_ReturnsDefault()
    {
        Assert.AreEqual("default", AITDeployKeyStore.GetSelectedProfile());
    }

    [Test]
    public void SetSelectedProfile_ValidName_RoundTrips()
    {
        AITDeployKeyStore.SetSelectedProfile("staging");
        Assert.AreEqual("staging", AITDeployKeyStore.GetSelectedProfile());
    }

    [Test]
    public void SetSelectedProfile_InvalidName_IsIgnored()
    {
        AITDeployKeyStore.SetSelectedProfile("a;b c");
        Assert.AreEqual("default", AITDeployKeyStore.GetSelectedProfile());
    }

    [Test]
    public void GetSelectedProfile_CorruptedPref_FallsBackToDefault()
    {
        EditorPrefs.SetString(AITDeployKeyStore.ProfilePrefKey, "bad name;");
        Assert.AreEqual("default", AITDeployKeyStore.GetSelectedProfile());
    }

    // ---- 자격 증명 JSON에서 이름만 ----

    [Test]
    public void ParseProfileNames_ReturnsSortedNamesOnly()
    {
        var names = AITDeployKeyStore.ParseProfileNames("{\"prod\":\"" + FakeKey + "\",\"default\":\"x\"}");
        CollectionAssert.AreEqual(new[] { "default", "prod" }, names);
        CollectionAssert.DoesNotContain(names, FakeKey);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("not json")]
    [TestCase("[1,2]")]
    public void ParseProfileNames_EmptyOrBroken_ReturnsEmpty(string json)
    {
        Assert.IsEmpty(AITDeployKeyStore.ParseProfileNames(json));
    }

    // ---- 키 입력 검증 ----

    [Test]
    public void IsKeyInputSafe_Cases()
    {
        Assert.IsTrue(AITDeployKeyStore.IsKeyInputSafe("ait_sk_1a2b3c4d5e6f"));
        Assert.IsFalse(AITDeployKeyStore.IsKeyInputSafe(null));
        Assert.IsFalse(AITDeployKeyStore.IsKeyInputSafe("   "));
        Assert.IsFalse(AITDeployKeyStore.IsKeyInputSafe("ab\ncd"));
        Assert.IsFalse(AITDeployKeyStore.IsKeyInputSafe("ab\rcd"));
        Assert.IsFalse(AITDeployKeyStore.IsKeyInputSafe("ab\tcd"));
    }

    // ---- 키는 인자·환경변수에 실리지 않는다 ----

    [Test]
    public void BuildTokenAddCommand_ContainsProfileButNoKey()
    {
        string cmd = AITDeployKeyStore.BuildTokenAddCommand("/x/pnpm", "dev");
        StringAssert.Contains("exec ait token add dev", cmd);
        StringAssert.DoesNotContain("--api-key", cmd);
        StringAssert.DoesNotContain(FakeKey, cmd);
    }

    [Test]
    public void BuildStdinPayload_TrimsAndEndsWithCarriageReturn()
    {
        Assert.AreEqual(FakeKey + "\r", AITDeployKeyStore.BuildStdinPayload("  " + FakeKey + " "));
    }

    [Test]
    public void BuildTokenAddEnv_RemovesInheritedAitApiKey()
    {
        // 환경변수는 stdin 입력보다 우선하므로 자식에게서 반드시 제거해야 한다.
        string prev = Environment.GetEnvironmentVariable("AIT_API_KEY");
        try
        {
            Environment.SetEnvironmentVariable("AIT_API_KEY", "inherited-should-be-removed");
            var psi = AITPlatformHelper.CreateProcessStartInfo("echo hi", null, null, AITDeployKeyStore.BuildTokenAddEnv());
            Assert.IsFalse(psi.EnvironmentVariables.ContainsKey("AIT_API_KEY"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("AIT_API_KEY", prev);
        }
    }

    [Test]
    public void CreateProcessStartInfo_NonNullEnv_IsStillSet()
    {
        var psi = AITPlatformHelper.CreateProcessStartInfo(
            "echo hi", null, null, new Dictionary<string, string> { { "AIT_TEST_VAR", "v" } });
        Assert.AreEqual("v", psi.EnvironmentVariables["AIT_TEST_VAR"]);
    }

    [Test]
    public void AddToken_InvalidProfile_FailsWithoutRunningAnything()
    {
        var r = AITDeployKeyStore.AddToken("bad name;", FakeKey);
        Assert.IsFalse(r.Success);
        StringAssert.DoesNotContain(FakeKey, r.Message);
    }

    [Test]
    public void AddToken_ControlCharInKey_FailsAndMessageHasNoKey()
    {
        var r = AITDeployKeyStore.AddToken("default", FakeKey + "\n");
        Assert.IsFalse(r.Success);
        StringAssert.DoesNotContain(FakeKey, r.Message);
    }

    // ---- stdin 전달 + 마스킹 (실제 프로세스) ----

    [Test]
    public void ExecuteCommand_StdinInput_ReachesChildAndIsRedactedFromResult()
    {
        if (AITPlatformHelper.IsWindows) Assert.Ignore("cat 기반 검증은 Unix 전용");

        var result = AITPlatformHelper.ExecuteCommand(
            "cat",
            verbose: false,
            timeoutMs: 15000,
            sensitiveValues: new[] { FakeKey },
            stdinInput: AITDeployKeyStore.BuildStdinPayload(FakeKey));

        Assert.IsTrue(result.Success, result.Error);
        // 자식은 stdin을 받았고(출력이 비어 있지 않음), 결과에는 키 원문이 남지 않는다.
        Assert.IsNotEmpty(result.Output.Trim());
        StringAssert.DoesNotContain(FakeKey, result.Output);
    }

    [Test]
    public void TokenAddProcessStartInfo_DoesNotCarryKeyInArgumentsOrEnvironment()
    {
        var psi = AITPlatformHelper.CreateProcessStartInfo(
            AITDeployKeyStore.BuildTokenAddCommand("/x/pnpm", "default"), null, null, AITDeployKeyStore.BuildTokenAddEnv());
        StringAssert.DoesNotContain(FakeKey, psi.Arguments);
        foreach (string k in psi.EnvironmentVariables.Keys)
        {
            StringAssert.DoesNotContain(FakeKey, psi.EnvironmentVariables[k]);
        }
    }

    // ---- 레거시 에셋 ----

    [Test]
    public void LegacyCredentials_LoadIfExists_DoesNotCreateAsset()
    {
        bool existedBefore = System.IO.File.Exists(AITCredentialsUtil.CREDENTIALS_PATH);
        AITCredentialsUtil.LoadLegacyIfExists();
        AITCredentialsUtil.HasLegacyKey();
        Assert.AreEqual(existedBefore, System.IO.File.Exists(AITCredentialsUtil.CREDENTIALS_PATH),
            "레거시 조회가 AITCredentials.asset을 새로 만들면 안 됩니다.");
    }
}
