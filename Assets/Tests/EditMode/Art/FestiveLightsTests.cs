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
        public void RegionalLayoutKeepsTheOriginalIslandCellsAndIsolatesTownMounts()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(Path);
            var catalog = JsonUtility.FromJson<FestiveLights.Catalog>(config.FestiveLayout.text);
            Assert.IsNull(catalog.ForScene("unknown"));
            var island = catalog.ForScene("StPeters");
            Assert.AreEqual(32, island.ppu);
            Assert.AreEqual(1.25f, island.strength);
            Assert.AreEqual("0,906,385,118|0,714,275,190|554,884,19,20|0,493,293,219|0,392,225,99|" +
                "454,461,29,30|516,461,29,30|578,374,38,117|658,403,139,88|0,310,44,62|92,358,75,14|" +
                "246,337,379,35|0,293,158,15|320,258,133,50|590,245,22,63|638,245,22,63|686,245,22,63",
                string.Join("|", System.Array.ConvertAll(island.pieces, p => $"{p.x},{p.y},{p.w},{p.h}")));
            var town = catalog.ForScene("NineMileCreek");
            Assert.AreEqual(13, System.Array.FindAll(town.pieces, p => p.host.Contains("_lamp_")).Length);
            foreach (var p in town.pieces)
            {
                Assert.That(p.x, Is.GreaterThanOrEqualTo(0));
                Assert.That(p.y, Is.GreaterThanOrEqualTo(0));
                Assert.LessOrEqual(p.y + p.h, config.FestiveAtlas.height);
                Assert.LessOrEqual(p.x + p.w + (p.lit ? p.w + 2 : 0), config.FestiveAtlas.width);
            }
        }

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
        public void EveryBulbAndPaneCastsAColumnAcrossItsWaterline()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(Path);
            var layout = JsonUtility.FromJson<FestiveLights.Layout>(config.FestiveLayout.text);
            var line = System.Array.Find(layout.pieces, p => p.slot == "boat");
            Assert.AreEqual(9, line.bulbs.Length);
            using var lights = new HullMeshReflection.Emission();
            foreach (var bulb in line.bulbs)
            {
                Assert.Positive(bulb.rgb);
                lights.Streak(new Vector3(bulb.x, bulb.y) / layout.ppu, 0, 0, bulb.Tint.linear);
            }
            lights.Streak(Vector3.up, 0, 1, Color.yellow);
            var positions = lights.Upload().vertices;
            Assert.AreEqual(10, lights.Count);
            for (int i = 0; i < lights.Count; ++i)
            {
                int v = 4 * i;
                float x = i == 9 ? 0 : line.bulbs[i].x / layout.ppu;
                Assert.AreEqual(x, (positions[v].x + positions[v + 1].x) * .5f, .0001f);
                Assert.Less(positions[v].y, 0);
                Assert.Greater(positions[v + 2].y, 0);
            }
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
