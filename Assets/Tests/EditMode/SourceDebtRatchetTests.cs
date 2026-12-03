using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;

namespace HiddenHarbours.Tests.EditMode
{
    public class SourceDebtRatchetTests
    {
        const string Baseline = "Assets/Tests/EditMode/Fixtures/SourceDebtNov2026.tsv";

        [Test]
        public void HistoricalFileScope_IsCompleteAndCannotLoseRows()
        {
            string[] paths = Files().Select(row => (string)row.Arguments[0])
                .OrderBy(p => p, StringComparer.Ordinal).ToArray();
            Assert.That(paths.Length, Is.EqualTo(426), "The historical audit scope is fixed; do not drop inconvenient rows.");
            using (var sha = SHA256.Create())
            {
                string hash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(string.Join("\n", paths))))
                    .Replace("-", "").ToLowerInvariant();
                Assert.That(hash, Is.EqualTo("26ac635b47ed5c0d656cdbac9d9f744943744a358ef5f055c1128c48042ed4e9"),
                    "A moved or deleted source needs an explicit scope migration, never silent loss of coverage.");
            }
        }

        public static IEnumerable<TestCaseData> Files()
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string line in File.ReadAllLines(Baseline))
            {
                if (line.StartsWith("#", StringComparison.Ordinal) || line.Length == 0) continue;
                string[] cells = line.Split('\t');
                if (cells.Length != 7 || !cells[0].StartsWith("Assets/_Project/", StringComparison.Ordinal) ||
                    !cells[0].EndsWith(".cs", StringComparison.Ordinal) || cells[0].Contains("..") || !seen.Add(cells[0]))
                    throw new FormatException("Malformed or duplicate source census row: " + line);
                int[] expected = cells.Skip(1).Select(v => int.Parse(v, CultureInfo.InvariantCulture)).ToArray();
                yield return new TestCaseData(cells[0], expected).SetName("SourceDebt_" + cells[0]);
            }
            if (seen.Count == 0) throw new FormatException("Empty source census cannot pass.");
        }

        [TestCaseSource(nameof(Files))]
        public void PerFileCandidateCounts_CanOnlyBeLowered(string path, int[] expected)
        {
            Assert.That(File.Exists(path), Is.True, "Source moved/deleted: review scope and retire or move its row, never silently skip it.");
            var sites = SourceDebtScan.Read(File.ReadAllText(path));
            var errors = SourceDebtScan.Compare(SourceDebtScan.Counts(sites), expected);
            Assert.That(errors, Is.Empty, path + "\n" + string.Join("\n", errors) + "\n" +
                string.Join("\n", sites.Select(s => SourceDebtScan.Categories[s.Category] + " line " + s.Line + ": " + s.Token)));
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
            Assert.That(SourceDebtScan.Compare(new[] { 0, 0, 2, 0, 0, 0 }, new[] { 1, 0, 1, 0, 0, 0 }).Count, Is.EqualTo(2));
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
        public void RemovedSite_RequiresLowerBaselineAndCannotReturnAfterLowering()
        {
            var old = new[] { 1, 0, 0, 0, 0, 0 };
            Assert.That(SourceDebtScan.Compare(new int[6], old).Single(), Does.Contain("lower"));
            Assert.That(SourceDebtScan.Compare(new int[6], new int[6]), Is.Empty);
            Assert.That(SourceDebtScan.Compare(old, new int[6]).Single(), Does.Contain("grew"));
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
