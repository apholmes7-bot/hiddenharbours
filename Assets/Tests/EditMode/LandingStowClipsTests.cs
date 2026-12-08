using System.Collections.Generic;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The stow after the show-catch beat, one clip per facing</b> (rig 10.3's stow add-on,
    /// <c>carryStow_&lt;facing&gt;</c>): the landing names the eight in data, picks the one for the facing he stands
    /// at once back round, and every skin carries and draws them. Frame 0 is the turn clip's (<c>walkCarry</c>)
    /// frame 0, where the step back ends, so the stow starts with no pop; the last frame is <c>hold</c>'s first.
    /// Presentation only: what is stowed, when the catch counts and the save are untouched.
    /// </summary>
    public class LandingStowClipsTests
    {
        private const string SkinFolder = "Assets/_Project/Data/Characters/Skin";
        private const string AnglerActivityPath = "Assets/_Project/Data/NPCs/Activities/WharfRodActivity.asset";
        private const string TurnClip = "walkCarry";
        private const string HoldClip = "hold";

        /// <summary>The add-on's own "ends" gate (rig10-stow/tools/check.cjs: frame 0 = walkCarry frame 0 to
        /// 0.000001 m, skinned vertex for vertex), here bone for bone on the baked skin.</summary>
        private const float KitTolerance = 1e-6f;

        private static readonly string[] Facings = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        private static string StowFor(string facing) => "carryStow_" + facing;

        private static ShowCatchScript Script(string[] byFacing) => new ShowCatchScript
        {
            Enabled = true, TurnDegrees = 180f, TurnSteps = 4, TurnSeconds = 1.2f, StepPivot01 = 0.45f,
            WalkStepsPerCycle = 2, TurnClipKey = TurnClip, ClipKey = "showCatch", RaiseSeconds = 0.5f,
            RaiseFromScrub01 = 0f, RaiseScrub01 = 0.654f, ShowSeconds = 1.6f, LiftScrub01 = 0.99f, LiftSeconds = 0.45f,
            StowClipKey = "stowCatch", StowSeconds = 1.2f, StowScrub01 = 1f, StowClipKeysByFacing = byFacing,
        };

        private static string[] Eight()
        {
            var keys = new string[Facings.Length];
            for (int i = 0; i < Facings.Length; i++) keys[i] = StowFor(Facings[i]);
            return keys;
        }

        // ---- which clip, by facing ---------------------------------------------------------------------

        [TestCase(0f, "N")] [TestCase(45f, "NE")] [TestCase(90f, "E")] [TestCase(135f, "SE")]
        [TestCase(180f, "S")] [TestCase(225f, "SW")] [TestCase(270f, "W")] [TestCase(315f, "NW")]
        [TestCase(22f, "N")] [TestCase(23f, "NE")] [TestCase(-30f, "NW")] [TestCase(359f, "N")] [TestCase(200f, "S")]
        public void TheStow_IsTheClipForTheFacingHeStandsAt(float heading, string facing)
        {
            ShowCatchScript s = Script(Eight());
            Assert.IsTrue(s.IsValid(out string why), why);
            Assert.AreEqual(StowFor(facing), s.StowClipFor(heading));
        }

        [Test]
        public void NoFacingList_OrAnUnknownHeading_IsTheOneStowClip_AndAnEmptyEntryIsRefused()
        {
            Assert.AreEqual("stowCatch", Script(null).StowClipFor(90f));
            Assert.AreEqual("stowCatch", Script(new string[0]).StowClipFor(90f));
            Assert.AreEqual("stowCatch", Script(Eight()).StowClipFor(float.NaN));
            string[] gap = Eight();
            gap[3] = "";
            Assert.IsFalse(Script(gap).IsValid(out _), "a facing with no stow clip");
        }

        [Test]
        public void TheBeat_StowsOnTheFacingsClip_ThroughTheStowAndAfterIt_AndTheOneClipWithoutAHeading()
        {
            ShowCatchScript s = Script(Eight());
            float stowAt = 2f * s.TurnSeconds + 2f * s.RaiseSeconds + s.ShowSeconds;
            for (int i = 0; i < Facings.Length; i++)
            {
                float heading = 45f * i;
                Assert.IsTrue(ShowCatchBeat.Evaluate(in s, stowAt + 0.1f, heading, out ShowCatchPose stow));
                Assert.AreEqual(ShowCatchStage.Stow, stow.Stage);
                Assert.AreEqual(StowFor(Facings[i]), stow.StateKey);
                Assert.IsTrue(ShowCatchBeat.Evaluate(in s, s.SecondsNeeded + 1f, heading, out ShowCatchPose done));
                Assert.AreEqual(ShowCatchStage.Done, done.Stage);
                Assert.AreEqual(StowFor(Facings[i]), done.StateKey, "it holds the facing's last frame");
                Assert.AreEqual(1f, done.Scrub01, 1e-6f);
                Assert.IsTrue(ShowCatchBeat.Evaluate(in s, stowAt - 0.1f, heading, out ShowCatchPose turning));
                Assert.AreEqual(TurnClip, turning.StateKey, "before the stow he is still stepping back");
            }
            Assert.IsTrue(ShowCatchBeat.Evaluate(in s, stowAt + 0.1f, out ShowCatchPose unknown));
            Assert.AreEqual("stowCatch", unknown.StateKey, "a caller with no heading keeps the one clip");
        }

        // ---- the shipped data -------------------------------------------------------------------------

        [Test]
        public void TheWharfAnglersLanding_StowsOnTheFacingsCarryStow_PlayedToItsLastFrame()
        {
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(AnglerActivityPath));
            ShowCatchScript s = FromAsset(so, "Script.ShowCatch.");
            Assert.IsTrue(s.Enabled, "the wharf angler's showcase beat is on");
            Assert.IsTrue(s.IsValid(out string why), why);
            CollectionAssert.AreEqual(Eight(), s.StowClipKeysByFacing);
            Assert.AreEqual(TurnClip, s.TurnClipKey, "the stow starts where the step back on the turn clip ends");
            Assert.AreEqual(1f, s.StowScrub01, 1e-6f, "the stow runs to its last frame, hold's first");
            Assert.Greater(s.StowSeconds, 0f, "the angler puts his fish away");
            float lift = so.FindProperty("Script.LandLiftSeconds").floatValue;
            float land = so.FindProperty("Script.LandSeconds").floatValue;
            Assert.That(lift + s.SecondsNeeded, Is.LessThanOrEqualTo(land), "the beat still fits the landing");

            float stowAt = 2f * s.TurnSeconds + 2f * s.RaiseSeconds + s.ShowSeconds + 0.5f * s.StowSeconds;
            for (int i = 0; i < Facings.Length; i++)
            {
                Assert.IsTrue(ShowCatchBeat.Evaluate(in s, stowAt, 45f * i, out ShowCatchPose pose));
                Assert.AreEqual(ShowCatchStage.Stow, pose.Stage);
                Assert.AreEqual(StowFor(Facings[i]), pose.StateKey, "his station's facing picks the stow");
            }
        }

        [Test]
        public void ThePlayersLanding_KeepsNoStow_ButNamesTheSameEight_ForTheDayItHasOne()
        {
            // The player's beat ends as he steps back round (no stow: he carries the fish on at his side, by an
            // earlier ruling that PlayerRodLookTests guards); his script is the angler's, field for field, so it
            // names the same stows, and his skin must carry them for the beat to play at all.
            var look = Resources.Load<PlayerRodLookDef>(PlayerRodLookDef.ResourcesPath);
            Assert.IsNotNull(look);
            ShowCatchScript s = look.ShowCatch;
            Assert.IsTrue(look.IsValid(out string why), why);
            CollectionAssert.AreEqual(Eight(), s.StowClipKeysByFacing);
            Assert.AreEqual(0f, s.StowSeconds, "no stow for the player");
            float home = look.LandLiftSeconds + 2f * s.TurnSeconds + 2f * s.RaiseSeconds + s.ShowSeconds + 0.1f;
            for (int i = 0; i < Facings.Length; i++)
            {
                PlayerLandingPose pose = PlayerLandingBeat.Evaluate(look, home, 45f * i);
                Assert.AreEqual(ShowCatchStage.Done, pose.Stage, "back round, the beat is over at once");
                Assert.IsFalse(pose.Running, "and the carry has him");
            }
        }

        private static ShowCatchScript FromAsset(SerializedObject so, string at)
        {
            SerializedProperty keys = so.FindProperty(at + "StowClipKeysByFacing");
            Assert.IsNotNull(keys, at + "StowClipKeysByFacing");
            var byFacing = new string[keys.arraySize];
            for (int i = 0; i < byFacing.Length; i++) byFacing[i] = keys.GetArrayElementAtIndex(i).stringValue;
            return new ShowCatchScript
            {
                Enabled = so.FindProperty(at + "Enabled").boolValue,
                TurnDegrees = so.FindProperty(at + "TurnDegrees").floatValue,
                TurnSteps = so.FindProperty(at + "TurnSteps").intValue,
                TurnSeconds = so.FindProperty(at + "TurnSeconds").floatValue,
                StepPivot01 = so.FindProperty(at + "StepPivot01").floatValue,
                WalkStepsPerCycle = so.FindProperty(at + "WalkStepsPerCycle").intValue,
                TurnClipKey = so.FindProperty(at + "TurnClipKey").stringValue,
                ClipKey = so.FindProperty(at + "ClipKey").stringValue,
                RaiseSeconds = so.FindProperty(at + "RaiseSeconds").floatValue,
                RaiseFromScrub01 = so.FindProperty(at + "RaiseFromScrub01").floatValue,
                RaiseScrub01 = so.FindProperty(at + "RaiseScrub01").floatValue,
                ShowSeconds = so.FindProperty(at + "ShowSeconds").floatValue,
                LiftScrub01 = so.FindProperty(at + "LiftScrub01").floatValue,
                LiftSeconds = so.FindProperty(at + "LiftSeconds").floatValue,
                StowClipKey = so.FindProperty(at + "StowClipKey").stringValue,
                StowSeconds = so.FindProperty(at + "StowSeconds").floatValue,
                StowScrub01 = so.FindProperty(at + "StowScrub01").floatValue,
                StowClipKeysByFacing = byFacing,
            };
        }
        // ---- the skins --------------------------------------------------------------------------------

        private static IEnumerable<(string path, CharacterSkinDef skin)> Skins()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:CharacterSkinDef", new[] { SkinFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(path);
                if (skin != null && skin.MeshStates != null && skin.MeshStates.Length > 0) yield return (path, skin);
            }
        }

        [Test]
        public void EverySkin_CarriesAndDrawsTheEightStows_AsTwelveFrameOneShots()
        {
            int skins = 0;
            foreach ((string path, CharacterSkinDef skin) in Skins())
            {
                skins++;
                foreach (string facing in Facings)
                {
                    string key = StowFor(facing);
                    Assert.IsTrue(skin.TryGetClip(key, out var clip), $"{path}: {key}");
                    Assert.IsTrue(skin.DrawsAsMesh(key), $"{path}: {key} switched on");
                    Assert.IsTrue(clip.KeysWellFormed(skin.BoneCount), $"{path}: {key}");
                    Assert.AreEqual(12, clip.FrameCount, $"{path}: {key}");
                    Assert.AreEqual(10f, clip.FramesPerSecond, 1e-4f, $"{path}: {key} at 100 ms a frame");
                    Assert.IsFalse(clip.Loop, $"{path}: {key} is a one-shot");
                }
                Assert.IsFalse(skin.TryGetClip("landStow_N", out _), $"{path}: the beat-off stow is not baked");
                Assert.IsFalse(skin.TryGetClip("land_N", out _), $"{path}: the beat-off landings are not baked");
            }
            Assert.AreEqual(37, skins, "harness: the thirty-seven mesh skins (ten presets, Basil, Hubert, twenty-five villagers)");
        }

        [Test]
        public void EveryStow_StartsOnTheTurnClipsFirstFrame_AndEndsOnHoldsFirst_NoPop()
        {
            var go = new GameObject("LandingStowFigure");
            _made.Add(go);
            var figure = go.AddComponent<IsoCharacterFigureRenderer>();
            foreach ((string path, CharacterSkinDef skin) in Skins())
            {
                figure.Configure(skin);
                Vector3[] from = Pose(figure, skin, TurnClip, 0, path);
                Vector3[] hold = Pose(figure, skin, HoldClip, 0, path);
                foreach (string facing in Facings)
                {
                    string key = StowFor(facing);
                    Assert.IsTrue(skin.TryGetClip(key, out var clip));
                    Vector3[] first = Pose(figure, skin, key, 0, path);
                    Vector3[] last = Pose(figure, skin, key, clip.FrameCount - 1, path);
                    for (int b = 0; b < skin.BoneCount; b++)
                    {
                        Assert.Less(Vector3.Distance(first[b], from[b]), KitTolerance,
                                    $"{path}: {key} f0 bone {b} is not {TurnClip} f0: a pop where the step back ends");
                        Assert.Less(Vector3.Distance(last[b], hold[b]), KitTolerance,
                                    $"{path}: {key} last frame bone {b} is not {HoldClip} f0");
                    }
                }
            }
        }

        private static Vector3[] Pose(IsoCharacterFigureRenderer figure, CharacterSkinDef skin, string key, int frame, string path)
        {
            Assert.IsTrue(figure.SetPose(key, frame), $"{path}: {key} f{frame}");
            var points = new Vector3[skin.BoneCount];
            for (int b = 0; b < points.Length; b++)
                Assert.IsTrue(figure.TryBonePoint(b, out points[b]), $"{path}: {key} f{frame} bone {b}");
            return points;
        }
    }
}
