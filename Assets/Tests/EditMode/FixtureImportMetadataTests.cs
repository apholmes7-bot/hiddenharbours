using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Guard the two fixture import failures observed before the test runner starts.</summary>
    public class FixtureImportMetadataTests
    {
        [TestCase("Fixtures/DefIdentityLedger.json", "062d598ae80f430894f44aed6abdc297")]
        [TestCase("DoryOarMathTests.cs", "5d2ae1e6643343848000fff30a14d774")]
        public void FixtureAndMetaArePresent_WithOriginalGuid(string relativePath, string guid)
        {
            string path = Path.Combine("Assets", "Tests", "EditMode", relativePath);
            Assert.That(File.Exists(path), Is.True,
                "The fixture must be materialized before Unity imports its meta; check sparse-checkout exclusions.");
            Assert.That(File.Exists(path + ".meta"), Is.True, "Preserve the fixture's original meta.");
            var matches = Regex.Matches(File.ReadAllText(path + ".meta"), @"(?m)^guid: ([0-9a-f]+)\r?$");
            Assert.That(matches.Count, Is.EqualTo(1));
            Assert.That(matches[0].Groups[1].Value, Is.EqualTo(guid), "Do not regenerate fixture identities.");
        }

        [TestCase("Fixtures/DefIdentityLedger.json")]
        [TestCase("DoryOarMathTests.cs")]
        public void MetaHasCompleteYamlLines(string relativePath)
        {
            string path = Path.Combine("Assets", "Tests", "EditMode", relativePath + ".meta");
            string text = File.ReadAllText(path);
            Assert.That(text, Does.StartWith("fileFormatVersion: 2"));
            Assert.That(Regex.IsMatch(text, @"\r(?!\n)"), Is.False,
                "Use LF or CRLF throughout: the oar fixture's lone trailing CR caused a native YAML warning.");
            Assert.That(text.EndsWith("\n"), Is.True, "Terminate the final YAML line.");
        }
    }
}
