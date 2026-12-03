using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace HiddenHarbours.Tests.EditMode
{
    public class SourceDebtRatchetTests
    {
        const string Baseline = "Assets/Tests/EditMode/Fixtures/SourceDebtNov2026.tsv";

        [Test]
        public void EveryGuardedFile_IsTiedToANamedFinding()
        {
            string[] findings = File.ReadAllLines("docs/tooling/source-debt-nov2026.md");
            foreach (TestCaseData row in Files())
            {
                string path = (string)row.Arguments[0];
                string relative = path.Substring("Assets/_Project/Code/".Length);
                foreach (string id in ((string)row.Arguments[1]).Split(','))
                    Assert.That(findings.Single(line => line.StartsWith("| " + id + " ·", StringComparison.Ordinal)),
                        Does.Contain("`" + relative + ":"), path + " must be cited by " + id);
            }
        }

        public static IEnumerable<TestCaseData> Files()
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string line in File.ReadAllLines(Baseline))
            {
                if (line.StartsWith("#", StringComparison.Ordinal) || line.Length == 0) continue;
                string[] cells = line.Split('\t');
                if (cells.Length != 8 || !cells[0].StartsWith("Assets/_Project/Code/", StringComparison.Ordinal) ||
                    !cells[0].EndsWith(".cs", StringComparison.Ordinal) || cells[0].Contains("..") || !seen.Add(cells[0]))
                    throw new FormatException("Malformed or duplicate source census row: " + line);
                if (!Regex.IsMatch(cells[1], @"^D[0-9]{2}(,D[0-9]{2})*$"))
                    throw new FormatException("Every guarded row needs named findings: " + line);
                int[] expected = cells.Skip(2).Select(v => int.Parse(v, CultureInfo.InvariantCulture)).ToArray();
                yield return new TestCaseData(cells[0], cells[1], expected).SetName("SourceDebt_" + cells[0]);
            }
            if (seen.Count == 0) throw new FormatException("Empty source census cannot pass.");
        }

        [TestCaseSource(nameof(Files))]
        public void NamedFindingCandidateCounts_FailOnlyOnGrowth(string path, string findings, int[] expected)
        {
            string source = ReadCandidateSource(path);
            var sites = SourceDebtScan.Read(source);
            var errors = SourceDebtScan.CompareFile(path, source,
                new Dictionary<string, int[]> { { path, expected } });
            Assert.That(errors, Is.Empty, path + "\n" + string.Join("\n", errors) + "\n" +
                string.Join("\n", sites.Select(s => SourceDebtScan.Categories[s.Category] + " line " + s.Line + ": " + s.Token)));
        }

        static string ReadCandidateSource(string path) => File.Exists(path) ? File.ReadAllText(path) : string.Empty;

        [Test]
        public void DeletedFindingFile_IsAReductionAndPasses()
        {
            const string path = "Assets/_Project/Code/DeletedDebtFixture.cs";
            Assert.That(File.Exists(path), Is.False);
            var baseline = new Dictionary<string, int[]> { { path, new[] { 1, 1, 1, 1, 1, 1 } } };
            Assert.That(SourceDebtScan.CompareFile(path, ReadCandidateSource(path), baseline), Is.Empty);
        }

        [Test]
        public void CommentsStringsCharactersAndIdentifiers_AreNotCode()
        {
            const string code = "// new 12 ToList()\n/* 77 */ var x2 = \"new 88\"; var s = @\"\"\"99\"\"\"; var c = '9';";
            Assert.That(SourceDebtScan.Counts(SourceDebtScan.Read(code)), Is.EqualTo(new int[6]));
        }

        [Test]
        public void Interpolation_VisitsExpressionsIncludingNestedStringsAndKeepsLines()
        {
            const string code = "// 44\nvar s = $\"{{literal 99}} {string.Join(\"7\", new int[12])}\";";
            var sites = SourceDebtScan.Read(code);
            Assert.That(SourceDebtScan.Counts(sites), Is.EqualTo(new[] { 1, 1, 2, 0, 0, 0 }));
            Assert.That(sites.All(s => s.Line == 2), Is.True);
        }

        [Test]
        public void NumericSpellingAndSuffixes_DoNotHideSites()
        {
            const string code = "0 1 1f 1.0 0e2 0x01 0b1 -1 2 .25f 2e-3D 0x10UL 0b10 1_024m 0xFF";
            Assert.That(SourceDebtScan.Counts(SourceDebtScan.Read(code)), Is.EqualTo(new[] { 7, 0, 0, 0, 0, 0 }));
        }

        [Test]
        public void EveryCandidateCategory_IsDetectedAndDoesNotPoolAllowances()
        {
            const string code = "for (;;) { var p = new Vector2(2, 3); items.ToArray(); GetComponents<A>(); x.ToString(); }";
            Assert.That(SourceDebtScan.Counts(SourceDebtScan.Read(code)), Is.EqualTo(new[] { 2, 1, 1, 2, 1, 1 }));
            Assert.That(SourceDebtScan.Compare(new[] { 0, 0, 2, 0, 0, 0 }, new[] { 1, 0, 1, 0, 0, 0 }).Single(),
                Does.StartWith("Formatting grew"));
        }

        [Test]
        public void AddedSite_FailsEvenWhenBaselineWasZero()
        {
            foreach (int category in Enumerable.Range(0, 6))
            {
                var actual = new int[6]; actual[category] = 1;
                Assert.That(SourceDebtScan.Compare(actual, new int[6]).Single(), Does.Contain("grew"));
            }
        }

        [Test]
        public void RemovedSites_PassWithoutBaselineEditsAndCannotReturnAfterLowering()
        {
            foreach (int category in Enumerable.Range(0, 6))
            {
                var old = new int[6]; old[category] = 1;
                Assert.That(SourceDebtScan.Compare(new int[6], old), Is.Empty);
                Assert.That(SourceDebtScan.Compare(new int[6], new int[6]), Is.Empty);
                Assert.That(SourceDebtScan.Compare(old, new int[6]).Single(), Does.Contain("grew"));
            }
        }

        [Test]
        public void NamedFindingSourceReduction_PassesWithoutBaselineEdits()
        {
            const string path = "Assets/_Project/Code/Art/Headlamp.cs";
            var baseline = new Dictionary<string, int[]> { { path, new[] { 2, 2, 0, 0, 0, 0 } } };
            Assert.That(SourceDebtScan.CompareFile(path, "new int[3]", baseline), Is.Empty);
            Assert.That(SourceDebtScan.CompareFile(path, "new int[3]; new int[4]; new int[5]", baseline).Count, Is.EqualTo(2));
        }

        [Test]
        public void UnrelatedFileGrowth_PassesAgainstTheActualFindingScope()
        {
            const string path = "Assets/_Project/Code/Core/Interaction/SinglePlayerActorServices.cs";
            var baseline = Files().ToDictionary(row => (string)row.Arguments[0], row => (int[])row.Arguments[2]);
            Assert.That(baseline.ContainsKey(path), Is.False);
            Assert.That(SourceDebtScan.CompareFile(path, "new int[2]; new int[3]; new int[4]", baseline), Is.Empty);
            Assert.That(SourceDebtScan.CompareFile("Assets/_Project/Code/UnrelatedNewFile.cs", "/* not scanned", baseline), Is.Empty);
        }

        [TestCase("/* unfinished")]
        [TestCase("\"unfinished")]
        [TestCase("$\"{x")]
        public void MalformedLexicalInput_FailsClosed(string code)
            => Assert.Throws<FormatException>(() => SourceDebtScan.Read(code));

        [Test]
        public void UnsupportedRawStrings_FailClosed()
            => Assert.Throws<NotSupportedException>(() => SourceDebtScan.Read("var x = \"\"\"raw\"\"\";"));
    }
}
