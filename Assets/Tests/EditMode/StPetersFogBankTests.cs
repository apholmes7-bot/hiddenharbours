using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.Fishing;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>What the first week needs lies clear of the fog bank round St Peters: nobody is sent into it.</summary>
    public class StPetersFogBankTests
    {
        const string Region = StPetersLayerRefresh.StPetersRegionId;
        const string ScenePath = "Assets/_Project/Scenes/StPeters.unity";
        const float PotRoomMetres = 15f;
        const int PotsForTheWeek = 12;

        const float RoundingRoomMetres = 15f, FoggyHours = 3f, FogBelow = 0.65f;

        FogBankDef _bank;
        LocalFog _fog;
        float _ragged;
        readonly List<Object> _made = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            _bank = Resources.LoadAll<FogBankDef>(CampaignBarrierDirector.ResourcesFolder).Single(f => f.RegionId == Region);
            Vector3[] e = Resources.LoadAll<CampaignBarrierDef>(CampaignBarrierDirector.ResourcesFolder).Where(w => w.RegionId == Region)
                .Select(w => new Vector3(w.PushDirection.x, w.PushDirection.y, Vector2.Dot(w.EdgePoint, w.PushDirection))).ToArray();
            Assert.AreEqual(4, e.Length);
            _fog = new LocalFog(e[0], e[1], e[2], e[3], 4, _bank.BankMetres, _bank.FeatherMetres, 1f, Vector2.zero, _bank.SeeFromMetres, 0f, 0f, Color.white, _bank.KeptClear);
            Vector4 lumps = Resources.Load<Material>("Weather/FogBank").GetVector("_FogLumps");
            _ragged = 0.5f * (lumps.z + lumps.w);   // as far in as its lumps can reach
            TestContext.WriteLine($"the last wisp lies {_bank.BankMetres + _ragged:0} m in, the view closes from {_bank.CloseFromMetres:0} m in");
            Assert.LessOrEqual(_bank.BankMetres + _ragged, _bank.CloseFromMetres, "the picture's edge lies within the view's");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            LocalWeather.Clear();
            GameServices.Reset();
        }

        /// <summary>No wisp over it, and no boat there closed in.</summary>
        bool ClearForABoat(Vector2 p) => !_fog.MayLieAt(p, _ragged) && _fog.Inside(p) > _bank.CloseFromMetres;

        [Test]
        public void MoniquesWholeDay_AndEveryPotOfHers_LieClearOfTheBank()
        {
            var day = Resources.Load<NpcPotDayLibrary>(NpcPotDayLibrary.ResourcesPath).Days.Single(d => d.RegionSceneName == "StPeters");
            float least = float.MaxValue;
            Vector2 where = default;
            void See(Vector2 p) { float i = _fog.Inside(p); if (i < least) { least = i; where = p; } }
            foreach (int seed in new[] { 0, 1, 4242 })
                for (int n = 0; n < 8; n++)
                    foreach (var d in new[] { NpcPotDay.Build(day, seed, n, GameConfig.DefaultSecondsPerDay),
                                              NpcPotDay.BuildSettingDay(day, seed, n, GameConfig.DefaultSecondsPerDay) })
                    {
                        for (double t = d.ActiveFromSeconds; t <= d.ActiveUntilSeconds; t += 1.0) See(d.PoseAt(t).Position);
                        for (int i = 0; i < day.PotCount; i++) See(NpcPotDay.PotPosition(day, seed, n, i));
                    }
            TestContext.WriteLine($"Monique's day: least {least:0.0} m inside, at {where}; the view starts to close at {_bank.CloseFromMetres}");
            Assert.Greater(least, _bank.CloseFromMetres);
        }

        [Test]
        public void ThereIsPotGroundEnough_ClearOfTheBank_AtTheSpringLow()
        {
            var map = StPetersTerrainPlan.LoadSeabed();
            var trap = AssetDatabase.LoadAssetAtPath<TrapDef>("Assets/_Project/Data/Traps/LobsterTrap.asset");
            float low = StPetersBuilder.TideMean - StPetersBuilder.TideAmplitude;
            var pots = new List<Vector2>();
            int clear = 0, all = 0;
            for (float y = -259.5f; y < 260f; y += 1f)
            for (float x = -379.5f; x < 380f; x += 1f)
            {
                var p = new Vector2(x, y);
                if (!TrapPlacement.IsDeepEnough(low - map.Field.ElevationAt(p), trap.MinSoakDepthMeters)) continue;
                all++;
                if (_fog.Inside(p) <= _bank.CloseFromMetres) continue;
                clear++;
                if (pots.All(q => (q - p).sqrMagnitude >= PotRoomMetres * PotRoomMetres)) pots.Add(p);
            }
            TestContext.WriteLine($"pot ground: {clear} m2 clear of the bank of {all} m2 in all, {pots.Count} pots {PotRoomMetres} m apart");
            Assert.GreaterOrEqual(pots.Count, PotsForTheWeek);
        }

        [Test]
        public void EverythingHeCanUse_LiesClearOfTheBank()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var beyond = new List<string>();
                int looked = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (MonoBehaviour b in root.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        if (!(b is IInteractable || b is BoatController)) continue;
                        looked++;
                        float inside = _fog.Inside(b.transform.position);
                        if (_fog.MayLieAt(b.transform.position, _ragged)) beyond.Add($"{b.GetType().Name} {b.name} at {(Vector2)b.transform.position}, {inside:0} m in");
                    }
                TestContext.WriteLine($"{looked} things to use; past the start of the bank: {beyond.Count}");
                Assert.Greater(looked, 20);
                Assert.IsEmpty(beyond, string.Join("\n", beyond));
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        // As built (HarbourTrial, HarbourFigureEight, HarbourWeave) and as planned for Wednesdays and Sundays.
        static readonly Vector2[] RaceMarks =
        {
            new Vector2(-246f, -128f), new Vector2(-100f, -30f), new Vector2(-177.82f, -70.15f), new Vector2(-190.5f, -97.34f),
            new Vector2(-152.62f, -91.83f), new Vector2(-203.38f, -68.17f), new Vector2(-185.07f, -66.77f), new Vector2(-197.75f, -93.96f),
            new Vector2(-156.25f, -90.14f), new Vector2(-199.75f, -69.86f), new Vector2(232f, -41.5f), new Vector2(238f, -107.5f),
            new Vector2(-232f, -61.5f), new Vector2(-128f, -51.5f), new Vector2(-172f, -117.5f),
        };

        [Test]
        public void EveryRaceMark_WithRoomToRoundIt_LiesClearOfTheBank()
        {
            float least = RaceMarks.Min(m => _fog.Inside(m));
            TestContext.WriteLine($"race marks: least {least:0} m in");
            foreach (Vector2 m in RaceMarks)
                for (int a = 0; a < 360; a += 15)
                    Assert.IsTrue(ClearForABoat(m + RoundingRoomMetres * new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad))), $"{m}");
        }

        [Test]
        public void TheLobsterGround_IsMostlyClear()
        {
            var map = StPetersTerrainPlan.LoadSeabed();
            var trap = AssetDatabase.LoadAssetAtPath<TrapDef>("Assets/_Project/Data/Traps/LobsterTrap.asset");
            float low = StPetersBuilder.TideMean - StPetersBuilder.TideAmplitude;
            Rect ground = StPetersLobsterGroundTests.LobsterGround;
            int all = 0, clear = 0;
            for (float y = ground.yMin + 0.5f; y < ground.yMax; y += 1f)
            for (float x = ground.xMin + 0.5f; x < ground.xMax; x += 1f)
            {
                var p = new Vector2(x, y);
                if (!TrapPlacement.IsDeepEnough(low - map.Field.ElevationAt(p), trap.MinSoakDepthMeters)) continue;
                all++;
                if (ClearForABoat(p)) clear++;
            }
            TestContext.WriteLine($"lobster ground: {clear} of {all} m2 clear");
            Assert.Greater(clear, 0.6f * all);
        }

        /// <summary>The widest he can have the picture on foot, from any ground that ever dries: the bank is not in it.</summary>
        [Test]
        public void FromNoGroundOnTheIsland_IsTheBankInThePicture()
        {
            var map = StPetersTerrainPlan.LoadSeabed();
            GameConfig config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            float tall = config.PlayerZoom.FarthestWorldHeightMeters * 0.5f, wide = tall * 16f / 9f;
            float low = StPetersBuilder.TideMean - StPetersBuilder.TideAmplitude;
            float least = float.MaxValue;
            int seen = 0;
            Vector2 where = default;
            for (float y = -259.5f; y < 260f; y += 1f)
            for (float x = -379.5f; x < 380f; x += 1f)
            {
                var p = new Vector2(x, y);
                if (map.Field.ElevationAt(p) <= low) continue;
                if (!_bank.KeptClear.Contains(p)) least = Mathf.Min(least, _fog.Inside(p));
                for (int k = 0; k < 9; k++)
                {
                    if (!_fog.MayLieAt(p + new Vector2((k % 3 - 1) * wide, (k / 3 - 1) * tall), _ragged)) continue;
                    seen++; where = p;
                    break;
                }
            }
            TestContext.WriteLine($"dry ground off the bar's end lies {least:0} m in or more; {seen} m2 have the bank in the picture, last {where}");
            Assert.AreEqual(0, seen);
        }

        EnvironmentService TheIsland(int seed, out NeighbourTalkFakes.Clock clock)
        {
            GameServices.Clock = clock = new NeighbourTalkFakes.Clock { Config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset") };
            var go = new GameObject("the island's weather");
            go.SetActive(false);
            _made.Add(go);
            var world = go.AddComponent<EnvironmentService>();
            var so = new SerializedObject(world);
            so.FindProperty("_config").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            so.FindProperty("_windProfileAsset").objectReferenceValue = AssetDatabase.LoadAssetAtPath<WindProfileDef>("Assets/_Project/Data/Wind/Wind_StPeters.asset");
            so.ApplyModifiedPropertiesWithoutUndo();
            world.StandIn(Region);
            GameServices.Save = new NeighbourTalkFakes.Save { Data = { WorldSeed = seed } };
            GameServices.Environment = world;
            return world;
        }

        /// <summary>The bank round the island leaves its weather as it is, hour by hour: the first week and the month after.</summary>
        [Test]
        public void WithTheBankStanding_TheWeatherInsideIsTheGamesOwn([Values(12345, 42, 900001)] int seed)
        {
            EnvironmentService world = TheIsland(seed, out NeighbourTalkFakes.Clock clock);
            for (int h = 0; h < 35 * 24; h++)
            {
                clock.Day = h / 24;
                clock.Hour = h % 24;
                EnvironmentSample bare = world.Sample();
                LocalWeather.SetFog(in _fog);
                Assert.AreEqual(bare, LocalWeather.Shade(in bare), $"hour {h}");
                Assert.AreEqual(bare, LocalWeather.ShadeSurface(in bare), $"hour {h}, the water");
                Assert.AreEqual(0.4f, LocalWeather.Precipitation(0.4f), "the rain");
                LocalWeather.Clear();
            }
        }

        /// <summary>A day the game means to be foggy still is, over the whole island. These are the first week's.</summary>
        [Test]
        public void AFoggyDay_IsStillFoggy_AndTheFirstWeeksAreTheAuthoredOnes([Values(12345, 42, 900001)] int seed)
        {
            EnvironmentService world = TheIsland(seed, out NeighbourTalkFakes.Clock clock);
            LocalWeather.SetFog(in _fog);
            var foggy = new List<int>();
            int later = 0;
            for (int day = 1; day <= 35; day++)
            {
                float hours = 0f;
                string when = "";
                for (int q = 0; q < 96; q++)
                {
                    clock.Day = day - 1;
                    clock.Hour = q * 0.25f;
                    EnvironmentSample bare = world.Sample();
                    if (LocalWeather.Shade(in bare).Visibility >= FogBelow) continue;
                    hours += 0.25f;
                    when += $" {q * 0.25f:0.00}";
                }
                if (day <= 7) TestContext.WriteLine($"day {day}: {hours:0.0} h{when}");
                if (hours < FoggyHours) continue;
                if (day <= 7) foggy.Add(day); else later++;
            }
            TestContext.WriteLine($"days 8 to 35: {later} foggy");
            CollectionAssert.AreEqual(new[] { 5 }, foggy);
            Assert.That(later, Is.InRange(3, 5));
        }
    }
}
