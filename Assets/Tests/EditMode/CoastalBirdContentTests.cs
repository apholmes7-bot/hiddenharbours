using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class CoastalBirdContentTests : IBirdWorld
    {
        const string Data = "Assets/_Project/Data/";
        CoastalBirdLibrary _library;
        RegionDef _region;
        GameConfig _config;
        TideProfile _tide;
        PaintedHeightMap _map;

        [SetUp]
        public void SetUp()
        {
            _library = Resources.Load<CoastalBirdLibrary>("CoastalBirdLibrary");
            _region = AssetDatabase.LoadAssetAtPath<RegionDef>(Data+"Regions/StPeters.asset");
            _config = AssetDatabase.LoadAssetAtPath<GameConfig>(Data+"Config/GameConfig.asset");
            _map = AssetDatabase.LoadAssetAtPath<PaintedHeightMap>(Data+"Terrain/StPetersSeabed.asset");
            _tide = new TideProfile { MeanLevel = _region.TideMeanLevel, Amplitude = _region.TideAmplitude,
                PhaseHours = _region.TidePhaseHours };
        }

        public int Day(double t) => (int)Math.Floor(t/_config.SecondsPerDay) + _config.StartDayOfYear;
        public int Season(double t) => (int)GameCalendar.AtSeconds(t,_config).Season;
        public double Tide(double t) => TideModel.Height(t,_tide,_config);
        public double Storm(double t) => .1;
        public double Fog(double t) => 0;

        [Test]
        public void LibraryOwnsEachIdOnce()
        {
            CollectionAssert.AreEquivalent(new[] { "bird.great_blue_heron", "bird.american_crow",
                "bird.common_eider", "bird.bald_eagle" }, _library.Species.Select(s => s.Id));
            foreach (var species in _library.Species)
            {
                Assert.AreEqual(species.Id,species.Profile.species);
                Assert.IsNotEmpty(species.Profile.clips);
            }
            Assert.AreEqual(4,_library.Places.Length);
            CollectionAssert.AllItemsAreUnique(_library.Places.Select(p => p.Id).ToArray());
            foreach (var place in _library.Places)
            {
                Assert.AreEqual(_region.Id,place.RegionId);
                Assert.AreEqual(place.Id,place.Site.id);
                CollectionAssert.Contains(_library.Species,place.Species);
            }
        }

        static Vector2 XY(BirdPoint p) => new((float)p.x,(float)p.y);
        static IEnumerable<Vector2> Spots(BirdPlaceDef place)
        {
            yield return place.Centre;
            var s = place.Site;
            if (s.bank != null) foreach (var p in s.bank) yield return XY(p);
            if (s.perches != null) foreach (var p in s.perches) yield return XY(p);
            if (s.pans != null) foreach (var oval in s.pans)
            {
                var v = oval.values;
                for (int i = 0; i < 32; i++)
                {
                    double a = i*Math.PI/16;
                    yield return new Vector2((float)(v[0]+v[2]*Math.Cos(a)),(float)(v[1]+v[3]*Math.Sin(a)));
                }
            }
            foreach (var area in new[] { s.bed,s.water })
            {
                if (area == null || area.Length == 0) continue;
                for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                    yield return new Vector2((float)(area[0]+area[2]*i),(float)(area[1]+area[3]*j));
            }
        }

        [Test]
        public void PlacesClearDoorsHolesAndVisiblePaths()
        {
            var paths = Directory.GetFiles(Data+"Terrain/StPetersPlan","Path_*.asset")
                .Select(f => AssetDatabase.LoadAssetAtPath<PathDef>(f.Replace('\\','/')))
                .Where(p => p.Weight > 0).ToArray();
            var scene = EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/StPeters.unity");
            try
            {
                var roots = scene.GetRootGameObjects();
                var holes = roots.SelectMany(r => r.GetComponentsInChildren<ClamSpot>(true)).Select(h => h.Position).ToArray();
                var doors = roots.SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true))
                    .Where(m => m && (m is KnockDoor || m is TavernDoor || m is DoorLeaf || m is HiddenHarbours.Economy.HomeDoor))
                    .Select(m => (Vector2)m.transform.position).ToArray();
                Assert.IsNotEmpty(holes);
                Assert.IsNotEmpty(doors);
                var bounds = new Rect(_region.WorldCenter - _region.WorldSizeMeters*.5f,_region.WorldSizeMeters);
                foreach (var place in _library.Places)
                foreach (var p in Spots(place))
                {
                    Assert.IsTrue(bounds.Contains(p),place.Id);
                    Assert.GreaterOrEqual(holes.Min(h => Vector2.Distance(p,h)),5,place.Id);
                    Assert.GreaterOrEqual(doors.Min(h => Vector2.Distance(p,h)),8,place.Id);
                    foreach (var path in paths)
                    {
                        var line = path.Points.Length > 0 ? path.Points : path.JoinPoints;
                        for (int i = 1; i < line.Length; i++)
                        {
                            Vector2 a = line[i-1], v = line[i]-a;
                            float u = v.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(p-a,v)/v.sqrMagnitude) : 0;
                            if (Vector2.Distance(p,a+v*u) < 3) Assert.Fail($"{place.Id} at {p} near {path.Id}");
                        }
                    }
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [TestCase(0), TestCase(1), TestCase(2), TestCase(3)]
        public void FirstMonthRespectsGroundAndWater(int index)
        {
            var place = _library.Places[index];
            var sp = place.Species.Profile;
            var sites = _library.Places.Where(p => p.Species == place.Species).Select(p => p.Site).ToArray();
            var slots = Enumerable.Range(0,place.Site.cap).Select(i => new BirdHabits(1,sp,sites,place.Site,i,this)).ToArray();
            var ground = _map.Field;
            var still = _map.StillWater;
            int checkedCount = 0;
            for (int t = 0; t < 28*_config.SecondsPerDay; t++)
            {
                float tide = (float)Tide(t);
                foreach (var slot in slots)
                {
                    var pose = slot.Schedule(t);
                    if (!pose.Here || pose.Hidden || pose.Wing || pose.Surface == "air" || pose.State == "land") continue;
                    if (!place.ResolveFooting(ref pose,tide,_map,still)) Assert.Fail($"No dry refuge at {t}");
                    Vector2 p = XY(pose.Point);
                    float bed = ground.ElevationAt(p);
                    float depth = Mathf.Max(tide,still.StillLevelAt(p))-bed;
                    bool safe = sp.habit switch {
                        "raft" => bed < -2.2f,
                        "forager" => depth <= .05f,
                        _ when pose.Surface == "wading" => depth >= .04f && depth <= (pose.State == "stalk" ? .25f : .22f),
                        _ => depth <= 0
                    };
                    if (!safe) Assert.Fail($"{place.Id} at {t}, {pose.State} {p}, depth {depth}, bed {bed}");
                    checkedCount++;
                }
            }
            Assert.Greater(checkedCount,0);
        }
    }
}
