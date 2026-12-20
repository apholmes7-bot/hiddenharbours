using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class KeyedCharacterTests
    {
        const string Folder = "Assets/_Project/Data/Characters/";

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
