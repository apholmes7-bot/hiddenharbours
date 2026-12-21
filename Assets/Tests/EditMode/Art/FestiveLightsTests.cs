using System.Collections.Generic;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.Art.EditMode
{
    public sealed class FestiveLightsTests
    {
        const string Path = "Assets/_Project/Data/Config/GameConfig.asset";

        [Test]
        public void TreeUsesTheSameFootOrderAsAPassingWalker()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(Path);
            var layout = JsonUtility.FromJson<FestiveLights.Layout>(config.FestiveLayout.text);
            var tree = System.Array.Find(layout.pieces, p => p.host == "tavern" && p.slot == "tree");
            Assert.NotNull(tree);
            float foot = tree.footY / (float)layout.ppu;
            Assert.That(foot, Is.LessThan(-1.8f), "south of the dance floor");
            Assert.That(tree.footX / (float)layout.ppu, Is.LessThan(-1f), "west of the door");
            int Walker(float y) => YSortSprite.OrderFor(y, SortingBands.DecorBase,
                SortingBands.OrdersPerMetre, SortingBands.DecorFloor, SortingBands.DecorCeiling);
            Assert.Greater(Walker(foot - .4f), FestiveLights.FootOrder(foot));
            Assert.Less(Walker(foot + .4f), FestiveLights.FootOrder(foot));
        }

        [Test]
        public void HouseholdsRetireAtDifferentHoursAndStayDarkAfterMidnight()
        {
            Assert.IsTrue(FestiveLights.InEvening(21.5f, 22.75f));
            Assert.IsFalse(FestiveLights.InEvening(22.75f, 22.75f));
            Assert.IsTrue(FestiveLights.InEvening(22.75f, 24f));
            Assert.IsFalse(FestiveLights.InEvening(0f, 24f));
            Assert.IsFalse(FestiveLights.InEvening(5f, 24f));
        }

        [Test]
        public void BothHooksFollowThePosedHullThroughEveryHeading()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(Path);
            var layout = JsonUtility.FromJson<FestiveLights.Layout>(config.FestiveLayout.text);
            var line = new GameObject("Festive line");
            try
            {
                foreach (var p in layout.pieces)
                {
                    if (p.slot != "boat") continue;
                    Assert.AreNotEqual(p.from, p.to);
                    for (int i = 0; i < 32; i++)
                    {
                        var pose = IsoFacetMath.RigToWorld(i / 4d, IsoGround.CameraElevationDegrees, i % 7 - 3, 2);
                        Vector3 a = pose.MultiplyPoint3x4(p.mast), b = pose.MultiplyPoint3x4(p.rail);
                        a.z = b.z = 0;
                        FestiveLights.AttachLine(line.transform, a, b, p.from / layout.ppu, p.to / layout.ppu);
                        Assert.Less(Vector3.Distance(a, line.transform.TransformPoint(p.from / layout.ppu)), .001f);
                        Assert.Less(Vector3.Distance(b, line.transform.TransformPoint(p.to / layout.ppu)), .001f);
                    }
                }
            }
            finally { Object.DestroyImmediate(line); }
        }

        [Test]
        public void ReflectedLineMeetsBothMirroredHooksAndReversesTheSag()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(Path);
            Assert.GreaterOrEqual(config.FestiveMaterial.FindPass("HHFestiveLine"), 0);
            var mast = new Vector2(12, 7);
            var rail = new Vector2(16, 4);
            var reflectedMast = new Vector2(12, -5);
            var reflectedRail = new Vector2(16, -1);
            FestiveLights.MirrorRows(mast, rail, reflectedMast, reflectedRail, out var x, out var y);
            Vector2 Image(Vector2 p) => new Vector2(x.x*p.x + x.y*p.y + x.z, y.x*p.x + y.y*p.y + y.z);
            Assert.Less(Vector2.Distance(Image(mast), reflectedMast), .0001f);
            Assert.Less(Vector2.Distance(Image(rail), reflectedRail), .0001f);
            Assert.Less(x.x*y.y - x.y*y.x, 0);
        }

        [Test]
        public void AtlasAndMountsAreComplete()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(Path);
            Assert.IsTrue(config.FestiveMaterial.HasProperty("_EmitGateThreshold"));
            var layout = JsonUtility.FromJson<FestiveLights.Layout>(config.FestiveLayout.text);
            Assert.AreEqual("StPeters", layout.region);
            Assert.AreEqual(32, layout.ppu);
            Assert.That(layout.strength, Is.InRange(0.01f, 3f));
            var atlas = config.FestiveAtlas;
            Assert.AreEqual(FilterMode.Point, atlas.filterMode);
            Assert.AreEqual(1, atlas.mipmapCount);
            var ids = new HashSet<string>();
            var cells = new List<RectInt>();
            foreach (var p in layout.pieces)
            {
                string id = p.host + "/" + p.slot;
                Assert.IsTrue(ids.Add(id), id);
                Assert.IsNotEmpty(p.host);
                Assert.That(p.until, Is.InRange(22f, 24f), id);
                Assert.That(p.gain, Is.InRange(.01f, 2f), id);
                Assert.Greater(p.w, 0);
                Assert.Greater(p.h, 0);
                var cell = new RectInt(p.x, p.y, p.lit ? p.w * 2 + 2 : p.w, p.h);
                Assert.That(cell.x, Is.InRange(0, atlas.width - cell.width), id);
                Assert.That(cell.y, Is.InRange(0, atlas.height - cell.height), id);
                foreach (var other in cells) Assert.IsFalse(other.Overlaps(cell), id);
                cells.Add(cell);
            }
            CollectionAssert.IsSubsetOf(new[] { "tavern/shell", "tavern/green", "generalStore/shell",
                "Moored_owner.landry_monique/boat", "whiteFarmhouse/shell" }, ids);
        }
    }
}
