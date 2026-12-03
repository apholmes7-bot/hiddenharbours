using System;
using System.Collections.Generic;
using System.IO;
using HiddenHarbours.Core;
using NUnit.Framework;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Pure path contracts only: no directories, saves or PlayerPrefs are read or written.</summary>
    public class SaveRootResolverTests
    {
        static string TestRoot => Path.DirectorySeparatorChar == '\\'
            ? @"Q:\hh-save-root-tests" : "/hh-save-root-tests";

        [TestCase(false)]
        [TestCase(true)]
        public void NoOverrideMatchesTodaysDefaultExactly(bool demo)
        {
            string persistent = Path.Combine(TestRoot, "legacy");
            string expected = demo
                ? Path.Combine(persistent, "demo", "savegame.json")
                : Path.Combine(persistent, "savegame.json");

            Assert.That(SaveRootResolver.ResolvePath(persistent, demo), Is.EqualTo(expected));
            Assert.That(SaveRootResolver.ResolvePath(persistent, demo, null), Is.EqualTo(expected));
        }

        [TestCase("", false)]
        [TestCase("", true)]
        [TestCase("relative/../legacy", false)]
        [TestCase("relative/../legacy", true)]
        [TestCase("legacy/", false)]
        [TestCase("legacy/", true)]
        public void DefaultInputIsNotNormalizedOrReinterpreted(string persistent, bool demo)
        {
            string expected = demo
                ? Path.Combine(persistent, "demo", "savegame.json")
                : Path.Combine(persistent, "savegame.json");
            Assert.That(SaveRootResolver.ResolvePath(persistent, demo), Is.EqualTo(expected));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ExplicitRootReplacesOnlyTheDirectory(bool demo)
        {
            string root = Path.Combine(TestRoot, "friend-a");
            string expected = demo
                ? Path.Combine(root, "demo", "savegame.json")
                : Path.Combine(root, "savegame.json");

            Assert.That(SaveRootResolver.ResolvePath("unused-default", demo, root), Is.EqualTo(expected));
            Assert.That(SaveRootResolver.ResolvePath("another-default", demo, root), Is.EqualTo(expected));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ExplicitRootNormalizesDotSegmentsWithoutUsingTheWorkingDirectory(bool demo)
        {
            string root = Path.Combine(TestRoot, "unused", "..", "friend-a", ".");
            string expectedRoot = Path.Combine(TestRoot, "friend-a");
            string expected = demo
                ? Path.Combine(expectedRoot, "demo", "savegame.json")
                : Path.Combine(expectedRoot, "savegame.json");
            Assert.That(SaveRootResolver.ResolvePath("unused-default", demo, root), Is.EqualTo(expected));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DirectoryNamesWithSpacesAndUnicodeArePreserved(bool demo)
        {
            string root = Path.Combine(TestRoot, "friend build", "été");
            string expected = demo
                ? Path.Combine(root, "demo", "savegame.json")
                : Path.Combine(root, "savegame.json");
            Assert.That(SaveRootResolver.ResolvePath("unused-default", demo,
                root + Path.DirectorySeparatorChar), Is.EqualTo(expected));
        }

        [TestCase("")]
        [TestCase(" ")]
        [TestCase("\t")]
        [TestCase(".")]
        [TestCase("..")]
        [TestCase("friend-a")]
        [TestCase("../friend-a")]
        public void InvalidExplicitRootNeverFallsBackToDefault(string root)
        {
            foreach (bool demo in new[] { false, true })
            {
                var error = Assert.Throws<ArgumentException>(() =>
                    SaveRootResolver.ResolvePath(TestRoot, demo, root));
                Assert.That(error.ParamName, Is.EqualTo("saveRoot"));
            }
        }

        static IEnumerable<string> PartiallyQualifiedRoots()
        {
            if (Path.DirectorySeparatorChar == '\\')
            {
                yield return @"Q:friend-a";
                yield return @"\friend-a";
                yield return "/friend-a";
            }
            else yield return "~/friend-a";
        }

        [TestCaseSource(nameof(PartiallyQualifiedRoots))]
        public void HostPartialRootsCannotResolveAgainstAnImplicitDriveOrHome(string root)
        {
            Assert.Throws<ArgumentException>(() => SaveRootResolver.ResolvePath(TestRoot, false, root));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void InvalidAbsolutePathDoesNotFallBack(bool demo)
        {
            Assert.Throws<ArgumentException>(() => SaveRootResolver.ResolvePath(TestRoot, demo,
                TestRoot + Path.DirectorySeparatorChar + "bad\0root"));
        }

        [Test]
        public void TwoBuildsAndLegacyHaveDisjointSaveTempAndKeptPathsInBothModes()
        {
            var allPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string persistent = Path.Combine(TestRoot, "legacy");
            foreach (string root in new[] { null, Path.Combine(TestRoot, "friend-a"),
                Path.Combine(TestRoot, "friend-b") })
            foreach (bool demo in new[] { false, true })
            {
                string directory = root ?? persistent;
                if (demo) directory = Path.Combine(directory, "demo");
                string path = SaveRootResolver.ResolvePath(persistent, demo, root);
                Assert.That(Path.GetDirectoryName(path), Is.EqualTo(directory));
                Assert.That(allPaths.Add(path), Is.True, "Save overlaps another build or mode.");
                Assert.That(allPaths.Add(path + ".tmp"), Is.True, "Temp overlaps another build or mode.");
                for (int n = 1; n <= SaveStore.KeptGameCount; n++)
                {
                    string kept = SaveStore.KeptPath(path, n);
                    Assert.That(Path.GetDirectoryName(kept), Is.EqualTo(directory));
                    Assert.That(allPaths.Add(kept), Is.True, "Kept copy overlaps another build or mode.");
                }
            }
            Assert.That(allPaths.Count, Is.EqualTo(6 * (2 + SaveStore.KeptGameCount)));
        }

        [Test]
        public void DemoSuffixIsAppliedEvenWhenTheSuppliedRootIsNamedDemo()
        {
            string root = Path.Combine(TestRoot, "demo");
            string expected = Path.Combine(root, "demo", "savegame.json");
            Assert.That(SaveRootResolver.ResolvePath(root, true), Is.EqualTo(expected));
            Assert.That(SaveRootResolver.ResolvePath("unused-default", true, root), Is.EqualTo(expected));
        }

        [Test]
        public void ReusingARootIsNotAnIsolationGuarantee()
        {
            string root = Path.Combine(TestRoot, "friend-a");
            string path = SaveRootResolver.ResolvePath(TestRoot, false, root);
            Assert.That(SaveRootResolver.ResolvePath(TestRoot, false, root), Is.EqualTo(path));
            Assert.That(SaveRootResolver.ResolvePath(TestRoot, false, Path.Combine(root, ".")),
                Is.EqualTo(path), "The startup adapter must detect aliases before opening any save.");
        }
    }
}
