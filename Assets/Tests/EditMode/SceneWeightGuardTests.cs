using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>THE TRIPWIRE THIS EPISODE EARNED.</b> On 2026-08-09 a rebuilt <c>StPeters.unity</c> came back at
    /// <b>114 MB</b> against main's 15.8 MB — ~27,000 grass tufts serialized as GameObjects, four objects
    /// and about 3.1 KB of YAML each. Nothing in the repo noticed. What noticed was <b>GitHub's 100 MB file
    /// limit</b>, at push time, after the work was done; rule 7 had condemned it long before that and had no
    /// way to say so.
    ///
    /// <para>So this walks every committed scene and weighs it — on disk in bytes, and in serialized
    /// objects — against ceilings with real headroom over what the project legitimately carries today. It is
    /// deliberately a DUMB test: it parses no scene, loads no asset, needs no graphics device, and runs in
    /// milliseconds, because a guard that is expensive is a guard somebody turns off.</para>
    ///
    /// <para><b>⚠ It is a ceiling, not a target.</b> A scene creeping toward these numbers is not "fine
    /// because the test is green" — it is the same failure a year earlier. The numbers below are quoted from
    /// what main actually carries so a reader can see the headroom rather than trust an adjective.</para>
    ///
    /// <para><b>⚠ And it is proved on a FIXTURE, not on the owner's file.</b> The 114 MB scene is not in the
    /// repo and must never be — so the last test here synthesizes a scene of exactly that shape in a temp
    /// directory and requires the guard to reject it. A tripwire nobody has seen trip is a tripwire nobody
    /// knows is connected.</para>
    /// </summary>
    public class SceneWeightGuardTests
    {
        // =====================================================================================
        // the ceilings — quoted against what main carries, 2026-08-09
        // =====================================================================================

        /// <summary>
        /// Most bytes a committed scene may weigh. <b>32 MiB.</b>
        ///
        /// <para>Main's heaviest legitimate scene is <c>StPeters.unity</c> at <b>15,818,001 bytes</b>
        /// (15.1 MiB) — an island of trees, shrubs, shore plants, flowers and the village. This is a shade
        /// over 2× that, so the scene the project already has can roughly double before anyone is stopped,
        /// and it is about a third of GitHub's 100 MB hard limit — which means a scene that trips this fails
        /// in CI, at review, rather than at <c>git push</c> with the work already done.</para>
        /// </summary>
        public const long MaxSceneBytes = 32L * 1024 * 1024;

        /// <summary>
        /// Most SERIALIZED OBJECTS a committed scene may hold — every <c>--- !u!</c> document, so
        /// GameObjects, Transforms, renderers and components alike. <b>50,000.</b>
        ///
        /// <para>Main's heaviest is <c>StPeters.unity</c> at <b>20,193</b>. The owner's 114 MB rebuild was
        /// roughly 128,000. This sits at ~2.5× today's worst and well under half of the failure, which is
        /// where a ceiling belongs: high enough that legitimate growth does not trip it, low enough that the
        /// failure cannot sneak under it.</para>
        /// </summary>
        public const int MaxSceneObjects = 50_000;

        /// <summary>
        /// Most GameObjects a committed scene may hold. <b>12,000.</b>
        ///
        /// <para>Main's heaviest is <b>4,766</b>. Carried alongside the object count because it is the
        /// number a human recognises — "how many things are in this level" — and because a decor explosion
        /// shows up here first and most legibly.</para>
        /// </summary>
        public const int MaxSceneGameObjects = 12_000;

        // =====================================================================================
        // the measurement (pure — this is what the fixture proves)
        // =====================================================================================

        public struct Weight
        {
            public string Path;
            public long Bytes;
            public int Objects;
            public int GameObjects;
            public int GrassChunks;

            public override string ToString() =>
                $"{Path}: {Bytes / 1024f / 1024f:F2} MiB, {Objects:N0} objects, " +
                $"{GameObjects:N0} GameObjects";
        }

        /// <summary>
        /// Weigh one scene from its TEXT. Counting document markers rather than loading the scene is the
        /// point: it needs no editor, no graphics device and no import, so the guard costs nothing and
        /// cannot itself be the reason somebody deletes it.
        ///
        /// <para>Unity's Force-Text serialization (CLAUDE.md rule 9) writes one <c>--- !u!&lt;class&gt;
        /// &amp;&lt;id&gt;</c> line per serialized object, and class 1 is <c>GameObject</c>. That is the
        /// whole parser.</para>
        /// </summary>
        public static Weight Measure(string path, string text, long bytes)
        {
            var w = new Weight { Path = path, Bytes = bytes };
            if (string.IsNullOrEmpty(text)) return w;

            int at = 0;
            while (true)
            {
                at = text.IndexOf("--- !u!", at, System.StringComparison.Ordinal);
                if (at < 0) break;
                // Only count a marker that begins a line — the string can legitimately appear inside a
                // serialized string field, and a guard that miscounts is a guard nobody trusts.
                if (at == 0 || text[at - 1] == '\n')
                {
                    w.Objects++;
                    if (string.CompareOrdinal(text, at + 7, "1 &", 0, 3) == 0) w.GameObjects++;
                }
                at += 7;
            }

            // Belt and braces on the new path: GrassField's chunks carry HideFlags.DontSave, so they
            // CANNOT be written to a scene. If one ever appears, that guarantee has been broken and the
            // 114 MB failure has a road back.
            at = 0;
            while (true)
            {
                at = text.IndexOf("m_Name: GrassChunk_", at, System.StringComparison.Ordinal);
                if (at < 0) break;
                w.GrassChunks++;
                at += 19;
            }
            return w;
        }

        /// <summary>Weigh a scene file on disk.</summary>
        public static Weight MeasureFile(string path) =>
            Measure(path, File.ReadAllText(path), new FileInfo(path).Length);

        /// <summary>Why this scene fails, or null if it passes. One sentence per breach, each naming the
        /// number and the ceiling, because "scene too big" sends the reader back to the source.</summary>
        public static string Breach(in Weight w)
        {
            var sb = new StringBuilder();
            if (w.Bytes > MaxSceneBytes)
                sb.Append($"{w.Bytes / 1024f / 1024f:F1} MiB exceeds the {MaxSceneBytes / 1024 / 1024} MiB " +
                          "ceiling. ");
            if (w.Objects > MaxSceneObjects)
                sb.Append($"{w.Objects:N0} serialized objects exceeds the {MaxSceneObjects:N0} ceiling. ");
            if (w.GameObjects > MaxSceneGameObjects)
                sb.Append($"{w.GameObjects:N0} GameObjects exceeds the {MaxSceneGameObjects:N0} ceiling. ");
            if (w.GrassChunks > 0)
                sb.Append($"{w.GrassChunks:N0} GrassChunk objects were SAVED into the scene — those carry " +
                          "HideFlags.DontSave and cannot be serialized, so that guarantee is broken. ");
            return sb.Length == 0 ? null : sb.ToString().TrimEnd();
        }

        static List<string> CommittedScenes()
        {
            var scenes = new List<string>(
                Directory.GetFiles("Assets", "*.unity", SearchOption.AllDirectories));
            scenes.Sort(System.StringComparer.Ordinal);
            return scenes;
        }

        // =====================================================================================
        // the guard
        // =====================================================================================

        [Test]
        public void StPetersPlantField_RetiresTheMeasuredRootsWithoutSavingItsChunks()
        {
            var weight = MeasureFile("Assets/_Project/Scenes/StPeters.unity");
            const long MeasuredStPetersSceneBytes = 6_047_452;   // 2026-12-26: the drawn coast (+235,922 over the
            // lamps' scene): the walls round the light's head, the banks' root, and the growth at the new cliff feet
            // 5,811,530 on 2026-12-26: the night lamps along the paths, the
            // wharf and the doors (+53,280 over main's 5,758,250), measured on the applied scene file
            // 5,699,804 on 2026-12-20: the households batch (nine villagers, 23 places,
            // four junctions, four outfit colourings) together with the wharf extension, the moved berths, the re-dressed
            // entrance marks and the dory at the new head
            // 5,654,796 on 2026-12-19: the households alone (+58,478 over main's 5,596,318)
            // 5,647,367 on 2026-12-19: the wharf extension alone (about +50.8 KB on the banked file)
            // 5,569,740 on 2026-12-15: Basil's house, two yard props, his home row and junction (+8,841)
            // About half a percent: room for the small edits of a merge, too little for another batch to slip in unmeasured.
            const long SharedSceneHeadroomBytes = 30L * 1024;
            const long MinimumPopulatedSceneBytes = 4_500_000;
            // 5,259,646 after PR 5p's plant retirement; 4,792,419 after K0 retired the 186 atlas deck tiles, 467,309 bytes;
            // 4,806,598 with the baked landing deck; 4,875,756 after the cottage fit-out gave Ginny's cottage real
            // rooms (main had reached 4,859,249, the rooms add about 16.5 KB). The plant retirement's saving of
            // about 467 KB is still intact, and that saving is what this guard protects. 4,875,743 measured after
            // merging main's harbour gable (main 4,859,236; the gable's edit trims 13 bytes, the cottage's rooms stay).
            // 4,876,302 measured after the ground fix's painted tidal terrain joined main's cottage rooms (+559 bytes).
            // 4,877,372 after each placed fixture recorded the wall it backs onto (nine wall records), chairs were
            // turned to face their tables (their colliders turned with them) and Ginny's table and chairs moved to
            // the kitchen (1,629 bytes).
            // 4,877,931 measured with the ground fix and the facing fix together (559 + 1,629 bytes over 4,875,743).
            // 4,971,995 measured with the north-east light station (three buildings, the lantern's lamps), the two keepers,
            // the cottage above the Whelps with its door lamp, and the seven Whelps rocks, two pictures each (about 94 KB
            // of placed content in all). The plant retirement's saving is untouched: the scene is still about 288 KB
            // under the 5,259,646 it weighed before.
            // 4,973,856 measured after the pier lanterns took their wharf record and the entrance's inner pair wore
            // the harbour-marker look (454 bytes over main's 4,973,402).
            // 4,975,819 measured with Basil's slip dory placed on top of that (one prefab instance and its root,
            // 58 lines, plus main's drift since).
            // 5,072,784 measured with the harbour stack, the Gap footbridge and the keepers' station dressing, the
            // store sign, the wharf ladder, the slip dory and the trolley stage, hand winch and net shed landing all
            // in the one scene (about 97 KB of placed content over the line above).
            // 5,403,980 measured with the light station's yard pieces (the fog bell, the clothesline, the brow and
            // garden picket fences and the plank walk: 110 pictures, 108 of them the runs' bays, posts and planks,
            // 401 documents, 331,196 bytes) and the east cardinal off the north-east bar (one prefab instance).
            // 5,267,851 after the yard's second pass: the plank walk and the garden walk baked into six strips (66 planks
            // drawn as six pictures), run parts no longer carrying a sorter, the garden beds and the fog bell's shadow
            // added; the yard pieces now weigh 195,067 bytes in 220 documents (181 fewer documents, 136,129 fewer bytes).
            // 5,269,839 with the Gap footbridge turned square to its brook (rails and walls on its axis) and the
            // lantern's glass panes (1,988 bytes over the line above).
            // 5,271,236 with the seals' haul-out host on the Whelps (1,397 bytes).
            // 5,279,496 with the pier's four fender strings hung in place of its two lip tyres (four strings of four
            // documents in, two tyres of three out: 8,260 bytes).
            // 5,279,634 with the lantern glass's spill on the gallery deck (one span and its four settings, 138 bytes).
            // 5,279,716 after the pier named the underside its calm-water reflection shows (one 82-byte line).
            // 5,280,177 measured on the merged scene file with the pier lanterns' wharf record and the inner pair's
            // harbour-marker look on top of that (454 bytes over main's 5,279,723).
            // 5,599,052 measured with the cliff-foot shore growth scattered along the cliff toes (114 decals, three
            // documents each under one root: 344 documents, 292,427 bytes over main's 5,306,625, which had drifted
            // 26 KB over the line above). Re-measured from the applied scene file, not raised to fit.
            // 5,573,492 after the barnacles were kept to bare rock and drawn as low crust strips (104 decals, 314
            // documents under the root): 25,560 bytes lighter, re-measured from the applied scene file.
            // 5,547,928 with the barnacles not planted (their band's weight 0; 94 decals, 284 documents under the
            // root): 25,564 bytes lighter again, re-measured from the applied scene file.
            // 5,544,453 after merging main (main's scene 5,303,150, 3,475 bytes lighter than the 5,306,625 above) and
            // re-applying the same 94 decals to it: 241,303 bytes of growth, re-measured from the applied scene file.
            // 5,518,876 after the growth was kept out from under the drawn cliff faces (84 decals, 254 documents under
            // the root; 215,726 bytes of growth over main's 5,303,150), re-measured from the applied scene file.
            // 5,522,390 with the keel-up dory placed in the Whelps cottage yard by the KeelUpDory step on top of the
            // shore growth (her prefab instance, its stripped transform, her root and its transform: 95 lines, 3,514
            // bytes over main's 5,518,876), re-measured from the applied scene file.
            // 5,530,142 with the landing's two tyre fenders hung at the rub band (two objects of four documents under
            // the pier's fittings) and its coiled line in its own picture: 6,678 bytes over main's 5,523,464,
            // re-measured from the applied scene file.
            // 5,560,899 with the tavern street's nine pieces placed by the TavernStreet step (nine prefab
            // instances and their stripped transforms, the root and its transform: 24,715 bytes over 5,536,184),
            // re-measured from the applied scene file.
            // Main's data/water edits move this shared file by tens of bytes per merge. Allow 64 KiB
            // above the measured retirement. The 4.5 MB floor rejects a truncated scene; names prove
            // retirement. It sits about 1,019 KB below the measured weight.
            Assert.LessOrEqual(weight.Bytes, MeasuredStPetersSceneBytes + SharedSceneHeadroomBytes,
                "the named plant retirement must retain its saving with shared-scene headroom");
            Assert.Greater(weight.Bytes, MinimumPopulatedSceneBytes, "the remaining scene must stay populated");
            string text = File.ReadAllText("Assets/_Project/Scenes/StPeters.unity");
            StringAssert.DoesNotContain("  m_Name: Deck_0_0\n", text, "the atlas deck tiles are retired");
            Assert.AreEqual(0, System.Text.RegularExpressions.Regex.Matches(text,
                @"^  m_Name: Deck_\d+_\d+$", System.Text.RegularExpressions.RegexOptions.Multiline).Count,
                "the atlas deck tiles are retired");
            StringAssert.Contains("  m_Name: WharfPass2Deck\n", text, "the baked landing deck is placed");
            foreach (string retired in new[] { "IslandGrass", "IslandShrubs", "IslandFlowers" })
                StringAssert.DoesNotContain("  m_Name: " + retired + "\n", text, "the retired root " + retired);
            StringAssert.Contains("  m_Name: ShorePlants\n", text, "the wet shore root stays placed");
            int keptShorePlants = System.Text.RegularExpressions.Regex.Matches(text,
                @"^  m_Script: \{fileID: 11500000, guid: 06e7444939cab3b76d2723aa8c09e04f, type: 3\}$",
                System.Text.RegularExpressions.RegexOptions.Multiline).Count;
            Assert.AreEqual(30, keptShorePlants, "PR 5p keeps thirty placed wet shore plants");
            Assert.IsFalse(text.Contains("  m_Name: PlantChunk\n"), "runtime chunks must never be serialized");
        }

        [Test]
        public void EveryCommittedScene_StaysUnderTheWeightCeilings()
        {
            var scenes = CommittedScenes();
            Assert.Greater(scenes.Count, 0,
                "No .unity file was found under Assets/. This guard would then be guarding nothing — " +
                "treat it as a failure, not a pass.");

            var report = new StringBuilder();
            var breaches = new StringBuilder();
            long heaviest = 0;
            int mostObjects = 0;

            foreach (string path in scenes)
            {
                var w = MeasureFile(path);
                report.AppendLine("  " + w);
                heaviest = System.Math.Max(heaviest, w.Bytes);
                mostObjects = System.Math.Max(mostObjects, w.Objects);

                string breach = Breach(w);
                if (breach != null) breaches.AppendLine($"  {path} — {breach}");
            }

            Debug.Log($"[SceneWeightGuard] {scenes.Count} committed scene(s); heaviest " +
                      $"{heaviest / 1024f / 1024f:F2} MiB, most objects {mostObjects:N0}. Ceilings: " +
                      $"{MaxSceneBytes / 1024 / 1024} MiB, {MaxSceneObjects:N0} objects, " +
                      $"{MaxSceneGameObjects:N0} GameObjects.\n{report}");

            Assert.IsEmpty(breaches.ToString(),
                "A committed scene is too heavy:\n" + breaches +
                "\nThis is the guard that the 114 MB StPeters.unity of 2026-08-09 did not have. The cause " +
                "then was ~27,000 grass tufts saved as GameObjects; the fix was to store the FIELD and " +
                "derive the tufts at load (see GrassField). If a pass is emitting an object per scattered " +
                "thing, that is the bug — do not raise these ceilings to make this green.");
        }

        [Test]
        public void TheHeaviestCommittedScene_StillHasRealHeadroom()
        {
            // A ceiling nothing is near is a ceiling nobody has checked. This states the headroom as a
            // number so a reviewer can see the guard is calibrated rather than aspirational — and it fails
            // if a scene creeps up on the limit while still technically passing above.
            long heaviest = 0;
            string worst = "(none)";
            foreach (string path in CommittedScenes())
            {
                long bytes = new FileInfo(path).Length;
                if (bytes > heaviest) { heaviest = bytes; worst = path; }
            }

            Assert.Less(heaviest, MaxSceneBytes * 3 / 4,
                $"The heaviest committed scene ({worst}, {heaviest / 1024f / 1024f:F1} MiB) is within a " +
                $"quarter of the {MaxSceneBytes / 1024 / 1024} MiB ceiling. Either something is being " +
                "serialized that should be derived, or the ceiling needs a deliberate, argued raise — not " +
                "a quiet one.");
        }

        // =====================================================================================
        // the fixture — proving the tripwire is connected
        // =====================================================================================

        /// <summary>
        /// Write a synthetic scene of the shape that broke: N decor objects, each a GameObject +
        /// Transform + SpriteRenderer + one MonoBehaviour, padded toward the byte weight those objects
        /// really carried.
        ///
        /// <para>Streamed rather than built in memory: the shape being reproduced is tens of thousands of
        /// objects, and a test that allocates a hundred-megabyte string to prove a point is a test somebody
        /// deletes.</para>
        /// </summary>
        static void WriteSyntheticDecorScene(TextWriter w, int decorObjects, int bytesPerObject)
        {
            w.WriteLine("%YAML 1.1");
            w.WriteLine("%TAG !u! tag:unity3d.com,2011:");
            string padding = new string('x', Mathf.Max(0, bytesPerObject / 4 - 64));

            for (int i = 0; i < decorObjects; i++)
            {
                int id = 1000 + i * 4;
                w.WriteLine($"--- !u!1 &{id}");
                w.WriteLine("GameObject:");
                w.WriteLine("  m_Name: GrassTuft_MeadowShortA");
                w.WriteLine($"  m_Padding: {padding}");
                w.WriteLine($"--- !u!4 &{id + 1}");
                w.WriteLine("Transform:");
                w.WriteLine($"  m_Padding: {padding}");
                w.WriteLine($"--- !u!212 &{id + 2}");
                w.WriteLine("SpriteRenderer:");
                w.WriteLine($"  m_Padding: {padding}");
                w.WriteLine($"--- !u!114 &{id + 3}");
                w.WriteLine("MonoBehaviour:");
                w.WriteLine($"  m_Padding: {padding}");
            }
        }

        static string SyntheticDecorScene(int decorObjects, int bytesPerObject)
        {
            var sb = new StringBuilder(decorObjects * bytesPerObject + 1024);
            using (var w = new StringWriter(sb)) WriteSyntheticDecorScene(w, decorObjects, bytesPerObject);
            return sb.ToString();
        }

        [Test]
        public void TheGuard_RejectsASceneShapedLikeTheOneThatBroke()
        {
            // ~27,000 tufts at four objects each — the OBJECT SHAPE of the 114 MB StPeters.unity,
            // synthesized so the guard can be seen to trip WITHOUT that file ever entering the repo.
            //
            // ⚠ Padded to a little past the size ceiling rather than all the way to 114 MB. The shape is
            // the real one and all three ceilings are genuinely breached; writing 114 MB of temp file to
            // demonstrate a comparison would be a slow test with no extra evidence in it.
            const int Tufts = 27_000;

            string path = Path.Combine(Path.GetTempPath(),
                                       "hh_scene_weight_fixture_" + System.Guid.NewGuid().ToString("N") + ".unity");
            try
            {
                using (var file = new StreamWriter(path))
                    WriteSyntheticDecorScene(file, Tufts, bytesPerObject: 1600);

                var w = MeasureFile(path);

                Assert.AreEqual(Tufts, w.GameObjects, "the fixture did not synthesize the GameObjects it claims");
                Assert.AreEqual(Tufts * 4, w.Objects, "the fixture did not synthesize four objects per tuft");

                string breach = Breach(w);
                Assert.IsNotNull(breach,
                    $"THE TRIPWIRE IS NOT CONNECTED. A synthetic scene of {Tufts:N0} tufts " +
                    $"({w.Bytes / 1024f / 1024f:F1} MiB, {w.Objects:N0} objects) passed the guard. That is " +
                    "the exact shape of the 114 MB StPeters.unity this test exists to catch.");

                Assert.IsTrue(w.Bytes > MaxSceneBytes, "the fixture should breach the byte ceiling");
                Assert.IsTrue(w.Objects > MaxSceneObjects, "the fixture should breach the object ceiling");
                Assert.IsTrue(w.GameObjects > MaxSceneGameObjects,
                    "the fixture should breach the GameObject ceiling");

                Debug.Log($"[SceneWeightGuard] fixture rejected as expected — {breach}");
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Test]
        public void TheGuard_PassesASceneOfLegitimateSize()
        {
            // The other half of a working tripwire: it must not fire on the project's real content. A
            // guard that fails on everything gets deleted, not fixed.
            string text = SyntheticDecorScene(1_000, bytesPerObject: 3100);
            var w = Measure("(fixture)", text, text.Length);

            Assert.IsNull(Breach(w),
                $"The guard rejected a modest 1,000-object scene ({w.Bytes / 1024f / 1024f:F1} MiB, " +
                $"{w.Objects:N0} objects). The ceilings are cut too tight to survive normal authoring.");
        }

        [Test]
        public void TheGuard_CountsOnlyDocumentMarkersAtTheStartOfALine()
        {
            // A serialized string field can legitimately contain "--- !u!". Miscounting it would make the
            // guard fire on innocent scenes, and a guard that cries wolf is a guard that gets disabled.
            const string text =
                "%YAML 1.1\n" +
                "--- !u!1 &1\n" +
                "GameObject:\n" +
                "  m_Note: this string mentions --- !u!1 &999 and must not be counted\n" +
                "--- !u!4 &2\n" +
                "Transform:\n";

            var w = Measure("(fixture)", text, text.Length);
            Assert.AreEqual(2, w.Objects, "the guard counted a document marker embedded in a string field");
            Assert.AreEqual(1, w.GameObjects, "the guard miscounted GameObjects");
        }

        [Test]
        public void TheGuard_CatchesSavedGrassChunks_EvenUnderTheSizeCeilings()
        {
            // GrassField's chunks carry HideFlags.DontSave, so this cannot happen. If it ever does, the
            // structural guarantee has broken and the failure would otherwise stay invisible until the
            // scene got big enough to trip a size ceiling.
            const string text =
                "%YAML 1.1\n" +
                "--- !u!1 &1\n" +
                "GameObject:\n" +
                "  m_Name: GrassChunk_c3_r17\n";

            var w = Measure("(fixture)", text, text.Length);
            Assert.AreEqual(1, w.GrassChunks);
            StringAssert.Contains("HideFlags.DontSave", Breach(w));
        }
    }
}
