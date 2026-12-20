using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class KeyedCharacterTests
    {
        const string Folder = "Assets/_Project/Data/Characters/";

        [Test]
        public void PackedKeysSurviveUnitySerializationWithEveryComponentIntact()
        {
            var original = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(Folder + "Skin/fisher.asset");
            Assert.IsTrue(original.TryGetClip("idle", out var plain));
            Assert.IsTrue(original.TryGetClip("ladderUp", out var ascent));
            Assert.IsTrue(ascent.KeysWellFormed(original.BoneCount));
            var packed = plain;
            packed.PackKeys();
            var source = ScriptableObject.CreateInstance<CharacterSkinDef>();
            source.Bones = original.Bones;
            source.Clips = new[] { plain, packed, ascent };
            CharacterSkinDef copy = null;
            try
            {
                copy = Object.Instantiate(source);
                CollectionAssert.AreEqual(plain.Keys, copy.Clips[0].Keys);
                CollectionAssert.AreEqual(plain.Keys, copy.Clips[1].Keys);
                CollectionAssert.AreEqual(ascent.Keys, copy.Clips[2].Keys);
            }
            finally
            {
                Object.DestroyImmediate(copy);
                Object.DestroyImmediate(source);
            }
        }

        [TestCase(-5, 270, 4)]
        [TestCase(5, 90, 12)]
        [TestCase(0, 180, 0)]
        [TestCase(0, 0, 8)]
        public void SwayIsLockedToTheHull(float roll, float phase, int frame)
        {
            var stance = new DeckStancePose(new DeckStanceSettings(), roll, 5, phase, 0, 0.6f);
            Assert.AreEqual("deckSway", stance.State);
            Assert.AreEqual(frame, stance.Frame(16));
            Assert.AreEqual(Mathf.Abs(roll) * 0.6f / 5, stance.Weight(frame, 16), 0.0001f);
        }

        [TestCase(0, "deckCalm")]
        [TestCase(2, "deckSway")]
        [TestCase(10, "deckSwayStrong")]
        [TestCase(14, "deckBrace")]
        public void PeakChoosesStanceEvenAtTheLevelCrossing(float peak, string state)
        {
            var bands = new DeckStanceSettings();
            Assert.AreEqual(state, new DeckStancePose(bands, 0, peak, 0, 0, 1).State);
            var astern = new DeckStancePose(bands, peak, peak, 90, 180, 1);
            if (peak > 0) Assert.AreEqual(4, astern.Frame(16));
            var side = new DeckStancePose(bands, peak, peak, 90, 90, 1);
            Assert.AreEqual(0, side.Lean, 0.0001f);
            var steady = new DeckStancePose(bands, peak, peak, 90, 0, 0);
            Assert.AreEqual(0, steady.Lean);
        }

        [TestCase(0, -1)]
        [TestCase(45, -1)]
        [TestCase(90, 1)]
        [TestCase(135, 1)]
        [TestCase(180, 1)]
        [TestCase(225, 1)]
        [TestCase(270, 1)]
        [TestCase(315, -1)]
        public void CrateDrawsAcrossTheTorsoOnlyWhenFacingTheCamera(float heading, int order)
        {
            float depth = -Mathf.Cos(heading * Mathf.Deg2Rad) * 0.35f;
            Assert.AreEqual(order, HiddenHarbours.App.SkipperCrate.Order(depth, 0.03f, heading));
        }

        [Test]
        public void LoadsFollowTheSkinClockAndHaveACompleteBasis()
        {
            var anchors = AssetDatabase.LoadAssetAtPath<CarryAnchorTableDef>(Folder + "FisherCarryAnchors.asset");
            var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(Folder + "SkinNext/yvette_doiron_rig12.asset");
            Assert.AreEqual(7, anchors.Loads.Length);
            foreach (var track in anchors.Loads)
            {
                Assert.IsTrue(skin.DrawsAsMesh(track.State), track.State);
                Assert.IsTrue(skin.TryGetClip(track.State, out var clip));
                Assert.AreEqual(clip.FrameCount, track.Frames.Length);
                if (track.State.EndsWith("Walk")) Assert.Greater(track.Travel, 0);
                foreach (var f in track.Frames)
                {
                    Assert.That(Vector3.Dot(Vector3.Cross(f.Across, f.Forward), f.Up), Is.EqualTo(1).Within(0.001));
                    Assert.Greater(Vector3.Distance(f.Left, f.Right), 0);
                }
            }
            var idle = anchors.LoadFor("carryCrateIdle").Frames[0];
            var lift = anchors.LoadFor("crateLift").Frames;
            var set = anchors.LoadFor("crateSetDown").Frames;
            Assert.IsTrue(lift[0].Ground && set[set.Length - 1].Ground);
            Assert.IsFalse(idle.Ground);
            Assert.AreEqual(idle.Centre, lift[lift.Length - 1].Centre);
            Assert.AreEqual(idle.Centre, set[0].Centre);
        }
    }
}
