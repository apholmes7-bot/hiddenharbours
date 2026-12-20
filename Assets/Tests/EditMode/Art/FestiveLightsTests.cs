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
