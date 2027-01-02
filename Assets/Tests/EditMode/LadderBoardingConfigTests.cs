using System.IO;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Boats;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The ladder-boarding tunables on the shipped GameConfig</b>, pinned two ways.
    ///
    /// <para><b>Why the raw-YAML test exists.</b> Unity serializes a struct field by writing the keys it
    /// finds; a key ABSENT from the asset deserializes to <b>0</b> silently, and nothing fails. A
    /// <c>ClimbLoopSeconds</c> of 0 would make every climb instantaneous and a <c>RungMetres</c> of 0
    /// would make it infinite — both with a green suite and a shipped asset that merely looks short. So
    /// the asset's TEXT is asserted to carry every key by name, not just its loaded values.</para>
    ///
    /// <para><b>And the guard-rail test</b> follows the RodFight/DisplacedWater precedent: exact pins on
    /// the CODE defaults, bounds only on the owner's tuned asset. His tuning is his; what this defends is
    /// that the tuning is still a boarding rule and not a division by zero.</para>
    /// </summary>
    public class LadderBoardingConfigTests
    {
        private const string ConfigAssetPath = "Assets/_Project/Data/Config/GameConfig.asset";

        /// <summary>Every field of <see cref="LadderBoardingSettings"/>, by the name Unity writes into the
        /// asset. Derived by reflection so ADDING a field to the struct and forgetting to add it to the
        /// asset fails here rather than shipping as a silent zero.</summary>
        private static string[] FieldNames()
        {
            var fields = typeof(LadderBoardingSettings).GetFields(
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            var names = new string[fields.Length];
            for (int i = 0; i < fields.Length; i++) names[i] = fields[i].Name;
            return names;
        }

        private static string ConfigText()
        {
            string path = Path.Combine(Application.dataPath, "..", ConfigAssetPath);
            Assert.IsTrue(File.Exists(path), "the shared GameConfig asset is missing at " + path);
            return File.ReadAllText(path);
        }

        /// <summary>The block the settings serialize into, so a key belonging to a NEIGHBOURING block
        /// cannot satisfy the search by accident.</summary>
        private static string LadderBlock()
        {
            string text = ConfigText();
            Match block = Regex.Match(text, @"^  LadderBoarding:\r?\n((?:    .*\r?\n)+)",
                                      RegexOptions.Multiline);
            Assert.IsTrue(block.Success,
                "the shipped GameConfig has NO LadderBoarding block at all — every tunable is reading 0, " +
                "which means no gap ever needs a ladder and any climb that started would never end");
            return block.Groups[1].Value;
        }

        [Test]
        public void TheShippedAsset_CarriesEveryLadderKeyByName()
        {
            string block = LadderBlock();
            foreach (string name in FieldNames())
                StringAssert.Contains(name + ":", block,
                    $"'{name}' is missing from the GameConfig asset's LadderBoarding block. Unity " +
                    "deserializes an absent key to 0 WITHOUT failing — write the key with its default.");
        }

        /// <summary>And the values must be the code defaults: this feature has not been owner-tuned yet,
        /// so any difference is a hand-edit or a half-written block rather than a decision.</summary>
        [Test]
        public void TheShippedAsset_MatchesTheCodeDefaults()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigAssetPath);
            Assert.IsNotNull(config, "the shared GameConfig asset must exist at " + ConfigAssetPath);

            var shipped = config.LadderBoarding;
            var code = LadderBoardingSettings.Default;

            Assert.AreEqual(code.BoardClampMetres, shipped.BoardClampMetres, 1e-4f);
            Assert.AreEqual(code.LadderReachMetres, shipped.LadderReachMetres, 1e-4f);
            Assert.AreEqual(code.RungMetres, shipped.RungMetres, 1e-4f);
            Assert.AreEqual(code.StandoffMetres, shipped.StandoffMetres, 1e-4f);
            Assert.AreEqual(code.ClimbLoopSeconds, shipped.ClimbLoopSeconds, 1e-4f);
            Assert.AreEqual(code.TransitionSeconds, shipped.TransitionSeconds, 1e-4f);
            Assert.AreEqual(code.WashboardStepSeconds, shipped.WashboardStepSeconds);
            Assert.AreEqual(code.WashboardGripSeconds, shipped.WashboardGripSeconds);
        }

        /// <summary>The guard-rail: whatever the owner tunes it to, it must still describe a climb that
        /// happens and ends.</summary>
        [Test]
        public void TheShippedAsset_StaysInsideWhatAClimbCanMean()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigAssetPath);
            Assert.IsNotNull(config);
            var s = config.LadderBoarding;

            Assert.Greater(s.RungMetres, 0f,
                "a ladder with no rung spacing gives an infinitely long climb (gap ÷ 0)");
            Assert.Greater(s.ClimbLoopSeconds, 0f,
                "a zero loop length makes every climb instantaneous — the exact silent-zero this suite " +
                "exists to catch");
            Assert.GreaterOrEqual(s.BoardClampMetres, 0f);
            Assert.GreaterOrEqual(s.LadderReachMetres, 0f);
            Assert.GreaterOrEqual(s.TransitionSeconds, 0f);
        }

        /// <summary>
        /// <b>The kit disagrees with itself about this number, and that must not be forgotten quietly.</b>
        ///
        /// <para><c>characterIsoRig6.js</c> cites <b>1.2 m</b> as where its <c>board</c> clip gives way to
        /// a ladder, measured on the deck-to-WATER drop. <c>wharfIsoRig.js</c> IMPLEMENTS a stricter
        /// <b>0.55 m</b>, on <c>drop − freeboard</c> — the deck-to-GUNWALE gap, which is the quantity
        /// <see cref="LadderBoardingSettings.BoardClampMetres"/> actually compares. We ship 1.2 (see that
        /// field's tooltip for the argument). This test scrapes BOTH rigs so the day either number moves,
        /// the choice is re-made deliberately instead of drifting.</para>
        /// </summary>
        [Test]
        public void BothRigsStillStateTheThresholdsThisChoiceWasMadeBetween()
        {
            string character = File.ReadAllText(
                Path.Combine(Application.dataPath, "..", "docs/art/rigs/characterIsoRig6.js"));
            StringAssert.Contains("drop > 1.2 m", character,
                "characterIsoRig6.js no longer cites 1.2 m as its board/ladder boundary — the shipped " +
                "BoardClampMetres default was chosen from that line, so re-make the choice");

            string wharf = File.ReadAllText(Path.Combine(
                Application.dataPath, "..", "docs/art/rigs/iso-rig-pack/wharf-kit-iso/wharfIsoRig.js"));
            StringAssert.Contains("drop - bt.freeboard > 0.55", wharf,
                "wharfIsoRig.js no longer implements needsLadder as a 0.55 m gunwale gap — that is the " +
                "stricter rule the owner can dial BoardClampMetres to, and it must stay documented");

            Assert.AreEqual(1.2f, LadderBoardingSettings.Default.BoardClampMetres, 1e-4f,
                "we ship the character rig's generous 1.2 m so a step aboard survives the top of the " +
                "tide; 0.55 is the one-number swap to the wharf rig's stricter rule");
        }

        [Test]
        public void BothSidesOfEveryWashboardHull_UseTheirOwnHeightPlane()
        {
            int covered = 0;
            var pier = new Pier();
            foreach (string guid in AssetDatabase.FindAssets("t:BoatHullDef", new[] { "Assets/_Project/Data/Boats" }))
            {
                var hull = AssetDatabase.LoadAssetAtPath<BoatHullDef>(AssetDatabase.GUIDToAssetPath(guid));
                var visual = hull.Visual;
                if (visual == null || visual.Deck == null || !visual.Deck.HasWashboards())
                {
                    Debug.Log($"[no-washboard] {hull.Id}");
                    continue;
                }
                foreach (int side in new[] { -1, 1 })
                {
                    Assert.IsTrue(WashboardCrossing.TryCreate(visual, Vector2.right * (hull.LengthMeters * side),
                        0f, pier, out var path), hull.Id);
                    Assert.AreEqual(side, Mathf.Sign(path.Cap.x), hull.Id);
                    var board = System.Array.Find(visual.Deck.Areas, a => a.Kind == DeckAreaKind.Washboard &&
                        (DeckAreaMath.Contains(a, path.Cap) || NearEdge(a, path.Cap)));
                    Assert.IsNotNull(board, hull.Id);
                    Assert.AreEqual(DeckAreaMath.HeightAt(board.HeightPlane, path.Cap), path.Cap.z, .0001f, hull.Id);
                }
                covered++;
                Debug.Log($"[washboard-hull] {hull.Id}");
            }
            Assert.Positive(covered);
        }

        private static bool NearEdge(DeckArea area, Vector2 point)
        {
            DeckAreaMath.ClosestPointOnOutline(area, point, out float distance);
            return distance < 1e-6f;
        }

        private sealed class Pier : IBoardingLadder
        {
            public string Id => "test.pier";
            public Vector2 WorldPosition => Vector2.up * 6;
            public float TopElevationMeters => 3.4f;
            public float FaceHeadingDegrees => 180;
            public float RungMetres => LadderBoardingMath.RigRungMetres;
            public float StandoffMetres => LadderBoardingMath.RigStandoffMetres;
        }

        [TestCase(-2.2f)]
        [TestCase(0f)]
        [TestCase(2.2f)]
        public void Fundy_VisitsThePortCapBetweenSoleAndRungsBothWays(float water)
        {
            var visual = AssetDatabase.LoadAssetAtPath<BoatHullDef>(
                "Assets/_Project/Data/Boats/LobsterStandardOpenFundy.asset").Visual;
            var ladder = new Pier();
            Assert.IsTrue(WashboardCrossing.TryCreate(visual, new Vector2(-1.5f, 0f), water, ladder, out var path));
            var side = System.Array.Find(visual.Deck.Areas, a => a.Id == "washboard_port");
            Assert.IsTrue(DeckAreaMath.Contains(side, path.Cap));
            float height = DeckAreaMath.HeightAt(side.HeightPlane, path.Cap);
            Assert.AreEqual(height, path.Cap.z, .0001f);
            float gap = Mathf.Max(0, ladder.TopElevationMeters - water - height + visual.HullMesh.RestingDraftMeters);
            Assert.AreEqual(gap / ladder.RungMetres, path.Loops * 2, .0001f);
            Assert.AreEqual(water == 2.2f, path.ClimbSeconds == 0);
            foreach (bool descending in new[] { false, true })
                CheckOrder(path, height, gap, ladder, descending);
        }

        [Test]
        public void ABoatDrawnCloseUnderTheWharf_TheClimbStartsAtHerNearRail_NotAcrossHerDeck()
        {
            var visual = AssetDatabase.LoadAssetAtPath<BoatHullDef>(
                "Assets/_Project/Data/Boats/LobsterStandardOpenFundy.asset").Visual;
            var ladder = new Pier();
            var station = new Vector2(-1.5f, 0f);
            Assert.IsTrue(WashboardCrossing.TryCreate(visual, station, -2.2f, ladder, out var before));
            var rig = new GameObject("Test port rail");
            try
            {
                rig.transform.rotation = Quaternion.Euler(-90, 0, 0);
                Vector2 Lowest(WashboardCrossing path)
                {
                    path.Sample(path.StepSeconds + path.GripSeconds + path.TransferSeconds + .001f, rig.transform,
                                ladder.WorldPosition, false, out Vector2 feet, out _, out _);
                    return feet;
                }
                // Put her rail two metres above where the height alone starts the climb.
                float rail = Lowest(before).y + 2f;
                rig.transform.position = new Vector3(0f, rail - before.Cap.z, 0f);
                Assert.IsTrue(WashboardCrossing.TryCreate(visual, station, -2.2f, ladder, out var path, 0f, rig.transform));
                Assert.Less(Lowest(before).y, rail - 1.9f);
                Assert.AreEqual(rail, Lowest(path).y, .01f);
                Assert.Less(path.Loops, before.Loops, "fewer rungs for the shorter way");
                foreach (bool down in new[] { false, true })
                    for (int i = 0; i <= 1000; i++)
                    {
                        var stage = path.Sample(i * path.Duration / 1000, rig.transform, ladder.WorldPosition, down,
                                                out var feet, out _, out float progress);
                        if (stage != WashboardCrossing.Stage.Step) Assert.GreaterOrEqual(feet.y, rail - .001f, $"{stage} {i}");
                        Assert.That(progress, Is.InRange(0f, 1f));
                    }
                rig.transform.position = new Vector3(0f, -20f, 0f);
                Assert.IsTrue(WashboardCrossing.TryCreate(visual, station, -2.2f, ladder, out var far, 0f, rig.transform));
                Assert.AreEqual(before.Loops, far.Loops, "a boat lying as low as the height says climbs the whole way");
            }
            finally { Object.DestroyImmediate(rig); }
        }

        private static void CheckOrder(WashboardCrossing path, float height, float gap, Pier ladder, bool descending)
        {
            var rig = new GameObject("Test port rail");
            try
            {
                rig.transform.rotation = Quaternion.Euler(-90, 0, 0);
                var stages = new List<WashboardCrossing.Stage>();
                for (int i = 0; i <= 1000; i++)
                {
                    var stage = path.Sample(i * path.Duration / 1000, rig.transform, ladder.WorldPosition, descending,
                        out var feet, out var clip, out _);
                    if (stages.Count == 0 || stages[stages.Count - 1] != stage) stages.Add(stage);
                    if (stage == WashboardCrossing.Stage.Grip) Assert.AreEqual(height, feet.y, .0001f);
                    if (gap == 0) Assert.AreEqual(descending ? CharacterClip.BoardDown : CharacterClip.Board, clip);
                    if (stage == WashboardCrossing.Stage.Rungs)
                        Assert.AreEqual(descending ? CharacterClip.LadderDown : CharacterClip.LadderUp, clip);
                    if (i == (descending ? 1000 : 0)) Assert.AreEqual(path.Sole.z, feet.y, .0001f);
                }
                var expected = new List<WashboardCrossing.Stage>
                    { WashboardCrossing.Stage.Step, WashboardCrossing.Stage.Grip, WashboardCrossing.Stage.Transfer };
                if (gap > 0)
                {
                    expected.Add(WashboardCrossing.Stage.Rungs);
                    expected.Add(WashboardCrossing.Stage.Wharf);
                }
                if (descending) expected.Reverse();
                CollectionAssert.AreEqual(expected, stages);
            }
            finally { Object.DestroyImmediate(rig); }
        }
    }
}
