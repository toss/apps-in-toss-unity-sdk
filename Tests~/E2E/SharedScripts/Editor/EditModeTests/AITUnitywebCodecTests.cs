// -----------------------------------------------------------------------
// AITUnitywebCodecTests.cs - .unityweb(Unity 마커 brotli) 코덱 검증
//
// 합성 텍스트를 만들어 AITUnitywebCodec 로 마커를 붙이고 다시 풀어 같은지 본다. 내장 Node 가 없으면 건너뛴다.
// Unity JS 디코더(Brotli.js)는 설치된 에디터에서 찾을 수 있을 때만 검증 항목에 들어간다(못 찾으면 unity="skipped").
// 마커 접두부·비트 이동 자체는 Tests~/E2E/tests/perf-unityweb-codec.test.js 가 Unity 로더 판정으로 확인한다.
// -----------------------------------------------------------------------

using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using AppsInToss.Editor;

[TestFixture]
[Category("Unit")]
public class AITUnitywebCodecTests
{
    private string _tempDir;

    [SetUp]
    public void SetUp()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "ait-uwcodec-" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(_tempDir);
    }

    [TearDown]
    public void TearDown()
    {
        try { if (_tempDir != null && Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true); } catch { /* best-effort */ }
    }

    private static void Require(out string node, out string codec)
    {
        if (!AITBrotliCompressor.TryResolveNode(out node) || string.IsNullOrEmpty(node))
        {
            Assert.Ignore("내장 Node 미가용 — 코덱 테스트 건너뜀");
        }

        codec = AITUnitywebCodec.ResolveCodecPath();
        Assert.IsFalse(string.IsNullOrEmpty(codec), "Editor/FrameworkPatch~ 의 코덱 JS 를 찾아야 한다");
    }

    private static string Synthetic(int seed)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < 4000; i++)
        {
            sb.Append("function f").Append(i).Append("(a,b){return a*").Append(seed + i).Append("+b}\n");
        }

        return sb.ToString();
    }

    [Test]
    public void ResolveCodecPath_FindsFile()
    {
        string path = AITUnitywebCodec.ResolveCodecPath();
        Assert.IsFalse(string.IsNullOrEmpty(path));
        Assert.IsTrue(File.Exists(path));
        StringAssert.EndsWith(AITUnitywebCodec.CodecFileName, path);
    }

    [TestCase(0)]
    [TestCase(1)]
    public void EncodeWithMarker_ThenDecode_RoundTrips(int seed)
    {
        Require(out string node, out string codec);
        string src = Path.Combine(_tempDir, "src.js");
        string enc = Path.Combine(_tempDir, "enc.unityweb");
        string dec = Path.Combine(_tempDir, "dec.js");
        File.WriteAllText(src, Synthetic(seed), new UTF8Encoding(false));

        bool ok = AITUnitywebCodec.EncodeWithMarker(node, codec, src, enc, AITUnitywebCodec.ResolveUnityBrotliPath(), out var result, out string err);

        Assert.IsTrue(ok, err);
        Assert.IsTrue(File.Exists(enc));
        Assert.IsTrue(result.unity == "ok" || result.unity == "skipped", "Unity JS 디코더 검증은 통과하거나(ok) 디코더를 못 찾아 건너뛴다(skipped): " + result.unity);
        Assert.IsTrue(AITUnitywebCodec.Decode(node, codec, enc, dec, out err), err);
        CollectionAssert.AreEqual(File.ReadAllBytes(src), File.ReadAllBytes(dec));
    }

    [Test]
    public void Decode_RejectsInputWithoutUnityMarker()
    {
        Require(out string node, out string codec);
        string plain = Path.Combine(_tempDir, "plain.bin");
        File.WriteAllBytes(plain, new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 });

        bool ok = AITUnitywebCodec.Decode(node, codec, plain, Path.Combine(_tempDir, "out.js"), out string err);

        Assert.IsFalse(ok);
        Assert.IsFalse(string.IsNullOrEmpty(err));
        Assert.IsFalse(File.Exists(Path.Combine(_tempDir, "out.js")), "실패하면 출력 파일을 만들지 않는다");
    }

    [Test]
    public void EncodeWithMarker_MissingSource_FailsWithoutOutput()
    {
        Require(out string node, out string codec);
        string dst = Path.Combine(_tempDir, "x.unityweb");

        bool ok = AITUnitywebCodec.EncodeWithMarker(node, codec, Path.Combine(_tempDir, "nope.js"), dst, null, out _, out string err);

        Assert.IsFalse(ok);
        Assert.IsFalse(string.IsNullOrEmpty(err));
        Assert.IsFalse(File.Exists(dst));
    }
}
