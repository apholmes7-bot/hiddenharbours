#if UNITY_EDITOR
using System;
using System.IO;
using System.Globalization;
using System.Text.RegularExpressions;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class NmcTownArtTests
    {
        const string Rig = "docs/art/rigs/nine-mile-creek-1/";
        const string Folder = "Assets/_Project/Art/Sprites/NmcTown/";
#pragma warning disable CS0649
        [Serializable] class Lamp { public float[] atM; public float reachM; public string colour; }
        [Serializable] class Picture
        {
            public string name, kind;
            public int w, h;
            public float[] pivotPx, footprintM;
            public Lamp[] lamps;
        }
        [Serializable] class Manifest { public Picture[] pictures; }
        [Serializable] class Piece { public string role, picture; public float[] foot; public int dir; }
        [Serializable] class Plan { public Piece[] pieces; public Corridor[] crowds; }
        [Serializable] class Corridor { public string id; public float[] box, centre; public float radius; }
        [Serializable] class Clearance { public Corridor[] zones; }
#pragma warning restore CS0649
        static Picture[] Pictures => JsonUtility.FromJson<Manifest>(File.ReadAllText(Rig + "manifest.json")).pictures;

        [Test]
        public void NewFootprintsLeaveDoorsRoutesLaddersAndBerthsClear()
        {
            var zones = JsonUtility.FromJson<Clearance>(File.ReadAllText(Rig + "plan/clearance.json")).zones;
            Assert.AreEqual(288, zones.Length);
            var crowds = new[] { "MainStreet", "Wharf" }.SelectMany(side =>
                JsonUtility.FromJson<Plan>(File.ReadAllText(Rig + "plan/nmc" + side + ".plan.json")).crowds).ToArray();
            Assert.AreEqual(3, crowds.Length);
            var plan = NmcTownLayer.Furniture().ToArray();
            Assert.AreEqual(34, plan.Count(p => p.picture?.StartsWith("nm_Stack") == true));
            Assert.AreEqual(77, plan.Count(p => p.role == "deck"));
            Assert.False(plan.Any(p => p.blocks && (p.flat || p.role == "deck")));
            Assert.AreEqual(5, plan.Count(p => p.role == "side" && p.blocks));
            var scene = File.ReadAllText(NineMileCreekLayerRefresh.ScenePath);
            var route = Regex.Match(scene, @"HiddenHarbours\.Vehicles\.ScheduledTrip[\s\S]*?_outbound:([\s\S]*?)_return:([\s\S]*?)_originPost:");
            float Read(Group g) => float.Parse(g.Value, CultureInfo.InvariantCulture);
            Vector2[] ReadRoad(int group) => Regex.Matches(route.Groups[group].Value, @"\{x: ([-.\d]+), y: ([-.\d]+)\}").Cast<Match>()
                .Select(m => new Vector2(Read(m.Groups[1]), Read(m.Groups[2]))).ToArray();
            var roads = new[] { ReadRoad(1), ReadRoad(2) };
            foreach (var road in roads) Assert.GreaterOrEqual(road.Length, 15);
            foreach (var p in plan.Where(p => p.blocks))
            {
                var rect = new Rect(p.At - p.Size / 2, p.Size);
                // Spectators sit on the watch seats. Keep the rest of the gathering space free.
                bool parade = p.role != "watch" && (p.season == "always" || p.season == "winter" || p.season == "parade");
                foreach (var zone in parade ? zones.Concat(crowds) : zones)
                {
                    var b = zone.box;
                    bool cut = zone.radius > 0 ?
                        Vector2.Distance(new Vector2(zone.centre[0], zone.centre[1]), new Vector2(
                            Mathf.Clamp(zone.centre[0], rect.xMin, rect.xMax), Mathf.Clamp(zone.centre[1], rect.yMin, rect.yMax))) < zone.radius :
                        rect.Overlaps(Rect.MinMaxRect(b[0]+.01f,b[2]+.01f,b[1]-.01f,b[3]-.01f));
                    if (cut) Assert.Fail(p.id + " obstructs " + zone.id);
                }
                // Sweep the buyer's lane in both directions, allowing a half-width of 1.1 metres.
                var bounds = new Bounds(rect.center, new Vector3(rect.width + 2.2f, rect.height + 2.2f, 1));
                foreach (var road in roads)
                for (int i = 1; i < road.Length; i++)
                {
                    var delta = road[i] - road[i-1];
                    if (bounds.IntersectRay(new Ray(road[i-1], delta), out float distance) && distance <= delta.magnitude)
                        Assert.Fail(p.id + " cuts the fish truck route");
                }
            }
        }

        [Test]
        public void AppliedTownIsStableAndNoRetiredStackSurvives()
        {
            var text = File.ReadAllText(NineMileCreekLayerRefresh.ScenePath);
            Assert.IsTrue(text == NmcTownLayer.Build(text), "Reapply the named town step.");
            var wharf = NmcTownLayer.Wharf;
            var names = Regex.Matches(text, @"(?m)^  m_Name: (.+?)\r?$").Cast<Match>()
                .Select(m => m.Groups[1].Value).ToLookup(n => n);
            var old = wharf.pieces.Where(p => p.role == "traps").SelectMany(p => p.replaces).Concat(wharf.removed).ToArray();
            Assert.AreEqual(64, old.Distinct().Count());
            foreach (string id in old) Assert.False(names.Contains(id), id);
            foreach (var p in NmcTownLayer.Furniture()) Assert.AreEqual(1, names[p.id].Count(), p.id);
        }

        [Test]
        public void WinterTrimHasOneOwnerOnEachWalkInShopAndLampPost()
        {
            var trim = NmcTownLayer.ShopTrim().ToArray();
            var furniture = NmcTownLayer.Furniture().ToArray();
            foreach (var shop in NmcMainStreetShops.All)
            {
                var winter = trim.Single(p => p.id == shop.RecordId + ".midwinter");
                Assert.AreEqual("parade", winter.season);
                Assert.NotNull(NmcTownLayer.Load(winter.picture + "_night"));
                Assert.False(furniture.Any(p => p.id == winter.id));
            }
            Assert.False(furniture.Any(p => p.picture == "nm_PostGarland"));
        }

        [Test]
        public void WholeKitKeepsItsPixelGridAndGroundPoints()
        {
            var pictures = Pictures;
            Assert.AreEqual(374, pictures.Select(p => p.name).Distinct().Count());
            foreach (var p in pictures)
            {
                string path = Folder + p.name + ".png";
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.IsNotNull(sprite, path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, path);
                Assert.AreEqual(FilterMode.Point, importer.filterMode, path);
                Assert.IsFalse(importer.mipmapEnabled, path);
                Assert.AreEqual(32, sprite.pixelsPerUnit, path);
                Assert.AreEqual(new Vector2(p.w, p.h), sprite.rect.size, path);
                Assert.Less(Vector2.Distance(sprite.pivot, new Vector2(p.pivotPx[0], p.h - p.pivotPx[1])), .001f, path);
            }
        }

        [Test]
        public void BuildingPairsMatchThePlanAndHaveValidLampSockets()
        {
            var all = Pictures.ToDictionary(p => p.name);
            var buildings = new[] { "MainStreet", "Wharf" }.SelectMany(side =>
                JsonUtility.FromJson<Plan>(File.ReadAllText(Rig + "plan/nmc" + side + ".plan.json")).pieces)
                .Where(p => p.role == "building").ToArray();
            Assert.AreEqual(26, buildings.Length);
            foreach (var b in buildings)
            {
                Assert.AreEqual(4, b.dir);
                var p = all[b.picture];
                CollectionAssert.AreEqual(b.foot, p.footprintM, p.name);
                var night = all[p.name + "_night"];
                Assert.AreEqual((p.w, p.h), (night.w, night.h), p.name);
                CollectionAssert.AreEqual(p.pivotPx, night.pivotPx);
                Assert.AreEqual(p.name == "nmTown_east_row", p.lamps.Length == 0, p.name);
            }
            foreach (var p in all.Values)
                foreach (var l in p.lamps ?? Array.Empty<Lamp>())
                {
                    Assert.AreEqual(3, l.atM.Length, p.name);
                    Assert.Greater(l.atM[2], 0, p.name);
                    Assert.Greater(l.reachM, 0, p.name);
                    Assert.True(ColorUtility.TryParseHtmlString(l.colour, out _), p.name);
                }
        }
    }
}
#endif
