#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The island's wind in the running scene.</b> The loaded <c>StPeters.unity</c> blows the first week the way
    /// it was set out, a dory caught out in Saturday's gale can still be rowed home, boats on their lines stay on
    /// them, and the wind stays at the island. What listens to the wind is written to the log at four strengths.
    ///
    /// <para>Nothing here renders, so it runs without a graphics device. The scene boots to the title and the
    /// fixture never leaves it, so no save is written.</para>
    /// </summary>
    public partial class StPetersIslandWindPlayTests
    {
        private const string SceneName = "StPeters";
        private const string Island = "region.st_peters";
        private const string DoryPath = "Assets/_Project/Data/Boats/Dory.asset";

        private const float LegSeconds = 15f;
        private const int Adrift = -1;

        /// <summary>Hours after Monday's midnight at which the week blows nothing, about 6, about 8 and its most.
        /// The exact minute is searched for around each.</summary>
        private static readonly (float Want, double From, double To)[] Strengths =
        {
            (0f, 4 * 24 + 0, 4 * 24 + 4), (6f, 5 * 24 + 19, 5 * 24 + 20), (8f, 5 * 24 + 20, 5 * 24 + 21), (15.5f, 5 * 24 + 23, 6 * 24 + 1),
        };

        private readonly HashSet<GameObject> _residentBefore = new HashSet<GameObject>();

        private static Scene PersistentScene()
        {
            var probe = new GameObject("__ddolProbe");
            Object.DontDestroyOnLoad(probe);
            Scene s = probe.scene;
            Object.DestroyImmediate(probe);
            return s;
        }

        private static List<GameObject> PersistentRoots()
        {
            Scene s = PersistentScene();
            return s.IsValid() ? s.GetRootGameObjects().ToList() : new List<GameObject>();
        }

        [UnitySetUp]
        public IEnumerator SetUpRegion()
        {
            _residentBefore.Clear();
            foreach (GameObject go in PersistentRoots()) _residentBefore.Add(go);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDownRegion()
        {
            LogAssert.ignoreFailingMessages = false;
            Time.timeScale = 1f;
            GameServices.PendingArrivalKey = null;
            var clean = SceneManager.CreateScene("IslandWindCleanup");
            SceneManager.SetActiveScene(clean);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s != clean && s.name == SceneName)
                    yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(s);
            }
            foreach (GameObject go in PersistentRoots())
                if (go != null && !_residentBefore.Contains(go)) Object.DestroyImmediate(go);
            GameServices.Reset();
            yield return null;
        }

        private static IEnumerator LoadTheIsland()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load(SceneName, LoadSceneMode.Single);
            for (int i = 0; i < 8; i++) yield return null;
            Assert.IsInstanceOf<EnvironmentService>(GameServices.Environment, "the island's own service answers");
            Assert.AreEqual(Island, GameServices.CurrentRegionId);
        }

        private static double SecondsAt(double hours) => hours * GameServices.Config.SecondsPerHour;
        private static float WindAt(double hours) =>
            ((IWaveWindSource)GameServices.Environment).WaveWindAt(SecondsAt(hours)).Wind.magnitude;

        /// <summary>The minute in a span whose wind is nearest a strength.</summary>
        private static double HourOf(float want, double from, double to)
        {
            double best = from;
            for (double h = from; h <= to; h += 1.0 / 60.0)
                if (Mathf.Abs(WindAt(h) - want) < Mathf.Abs(WindAt(best) - want)) best = h;
            return best;
        }

        [UnityTest]
        public IEnumerator TheLoadedIsland_BlowsTheWeek_AndTheWindStaysThere()
        {
            yield return LoadTheIsland();
            float[] strongest = { 9.6f, 4.9f, 4.2f, 6.2f, 3.5f, 15.5f, 15.5f };
            var log = new StringBuilder("[IslandWind] the week in the loaded scene\n");
            for (int day = 0; day < 7; day++)
            {
                float most = 0f; double at = 0; int six = 0, eight = 0;
                for (int hour = 0; hour < 24; hour++)
                {
                    float puff = 0f;
                    for (int minute = 0; minute < 60; minute++)
                    {
                        double h = day * 24 + hour + minute / 60.0;
                        float w = WindAt(h);
                        puff = Mathf.Max(puff, w);
                        if (w > most) { most = w; at = h; }
                    }
                    if (puff >= 8f) eight++; else if (puff >= 6f) six++;
                }
                log.AppendLine($"  day {day + 1}: strongest {most:0.00} at {at % 24:0.00} h; hours over 8: {eight}, between 6 and 8: {six}");
                Assert.AreEqual(strongest[day], most, 0.1f, $"day {day + 1}");
            }
            IGameClock clock = GameServices.Clock;
            clock.SeekTo(SecondsAt(HourOf(15.5f, 5 * 24 + 23, 6 * 24 + 1)));
            clock.TimeScale = 0f;
            float here = GameServices.Environment.Sample().WindVector.magnitude;
            log.AppendLine($"  live sample at the top of the blow: {here:0.0} m/s, sea {GameServices.Environment.Sample().SeaState}");
            Assert.Greater(here, 15f);
            // The hop itself: the island's anchor goes off and another region's comes on, as travel switches them.
            RegionAnchor island = RegionAnchor.Live.Single();
            island.enabled = false;
            var other = new GameObject("OtherRegionAnchor");
            other.SetActive(false);
            var anchor = other.AddComponent<RegionAnchor>();
            typeof(RegionAnchor).GetField("_regionId", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(anchor, "region.nine_mile_creek");
            other.SetActive(true);
            float there = GameServices.Environment.Sample().WindVector.magnitude;
            other.SetActive(false);
            island.enabled = true;
            Assert.AreEqual(here, GameServices.Environment.Sample().WindVector.magnitude, 1e-4f, "home again, the blow is still on");
            Object.Destroy(other);
            log.AppendLine($"  the same service carried to Nine Mile Creek at that minute: {there:0.0} m/s");
            Assert.LessOrEqual(there, 5.7f + 1e-3f, "another region keeps the wind it had");
            Debug.Log(log.ToString());
        }

        /// <summary>One dory, in the lee of the pier and out in open water, rowed into the wind, before it and across it, at
        /// four strengths of the week. The hull is the player's own, on the player's own physics.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator ADoryCaughtOut_CanBeRowedHome_InSaturdaysGale()
        {
            yield return LoadTheIsland();
            var hull = AssetDatabase.LoadAssetAtPath<BoatHullDef>(DoryPath);
            var pier = HiddenHarbours.App.Editor.StPetersWharf.WholeFootprint();
            var players = Object.FindObjectsByType<BoatController>(FindObjectsInactive.Include).First(b => b.Hull != null && b.Hull.Id == hull.Id);
            var log = new StringBuilder("[IslandWind] a dory rowed\n");
            foreach ((string place, Vector2 start) in new[] { ("60 m off the pier's end", new Vector2(pier.xMax + 60f, pier.center.y)),
                                                              ("outside the south bay", new Vector2(20f, -125f)) })
            {
                float calm = 0f;
                log.AppendLine($" {place}, {start}, water {BoatCrossing.DepthAt(GameServices.TidalTerrain, GameServices.Environment, GameServices.Clock.TotalSeconds, start):0.0} m");
                foreach (var s in Strengths)
                {
                    double hour = HourOf(s.Want, s.From, s.To);
                    float worst = float.MaxValue;
                    foreach (int heading in new[] { 0, 180, 90, Adrift })
                    {
                        GameServices.Clock.SeekTo(SecondsAt(hour));
                        yield return null;
                        EnvironmentSample env = GameServices.Environment.Sample();
                        // At a dead calm "into it" is simply home, to the west.
                        Vector2 home = env.WindVector.magnitude > 0.5f ? -env.WindVector.normalized : Vector2.left;
                        Vector2 way = Quaternion.Euler(0f, 0f, heading == Adrift ? 180 : heading) * home;
                        var go = new GameObject("WindDory");
                        go.transform.position = start;
                        go.transform.rotation = Quaternion.FromToRotation(Vector3.up, way);
                        var body = go.AddComponent<Rigidbody2D>();
                        body.gravityScale = 0f;
                        var boat = go.AddComponent<BoatController>();
                        EditorUtility.CopySerialized(players, boat);   // the player's own boat, every dial
                        boat.enabled = heading != Adrift;   // the helm left, as when he fishes
                        boat.Stop();
                        boat.SetHull(hull);
                        Physics2D.SyncTransforms();
                        Time.timeScale = 3f;
                        float began = Time.time; float spun = 0f;
                        while (Time.time - began < LegSeconds)
                        {
                            float off = Vector2.SignedAngle(go.transform.up, way);   // + = she must come to port
                            spun = Mathf.Max(spun, Mathf.Abs(off));
                            float ease = Mathf.Clamp(off / 20f, -1f, 1f);
                            if (heading == Adrift) boat.TickUnmannedDrift();
                            else boat.SetOarInput(Mathf.Clamp01(1f - ease), Mathf.Clamp01(1f + ease), false);
                            yield return new WaitForFixedUpdate();
                        }
                        Time.timeScale = 1f;
                        float made = Vector2.Dot((Vector2)go.transform.position - start, way) / LegSeconds;
                        Vector2 went = (Vector2)go.transform.position - start;
                        log.AppendLine($"  {env.WindVector.magnitude:0.0} m/s ({env.SeaState}), {(heading == 0 ? "into it" : heading == 180 ? "before it" : heading == 90 ? "across it" : "lying to her own drift, down the wind")}: made good {made:0.00} m/s, " +
                            $"100 m in {(made > 0 ? 100f / made : float.PositiveInfinity):0} s, most off her course {spun:0} deg, set aside {Mathf.Abs(Vector2.Dot(went, new Vector2(-way.y, way.x))):0} m in {LegSeconds:0} s, aground {boat.IsAground}");
                        if (heading != Adrift) worst = Mathf.Min(worst, made);
                        Object.Destroy(go);
                        yield return null;
                    }
                    if (s.Want == 0f) calm = worst;
                    else if (s.Want > 10f) { Debug.Log(log.ToString()); Assert.Greater(worst, calm * 0.4f, "he is slowed in the gale, never stopped"); }
                }
            }
        }

        /// <summary>The listeners at four strengths, for a person to read; and every boat on a line stays put.</summary>
        [UnityTest]
        public IEnumerator BoatsOnTheirLines_StayOnThem_AndTheListenersAreRead()
        {
            yield return LoadTheIsland();
            var log = new StringBuilder("[IslandWind] what listens\n");
            var failures = new List<string>();
            foreach (var s in Strengths)
            {
                double hour = HourOf(s.Want, s.From, s.To);
                GameServices.Clock.SeekTo(SecondsAt(hour));
                GameServices.Clock.TimeScale = 1f;
                for (int i = 0; i < 6; i++) yield return null;
                var boats = Object.FindObjectsByType<BoatController>(FindObjectsInactive.Exclude)
                    .Select(b => (b, at: (Vector2)b.transform.position, most: 0f)).ToArray();
                float until = Time.time + 12f;
                while (Time.time < until)
                {
                    yield return null;
                    for (int i = 0; i < boats.Length; i++)
                        if (boats[i].b != null)
                            boats[i].most = Mathf.Max(boats[i].most, Vector2.Distance(boats[i].at, boats[i].b.transform.position));
                }
                EnvironmentSample e = GameServices.Environment.Sample();
                double h = GameServices.Clock.TotalSeconds / GameServices.Config.SecondsPerHour;
                var gulls = Object.FindAnyObjectByType<GullFlock>();
                var seals = Object.FindAnyObjectByType<SealHaulout>();
                int hauled = 0;
                if (seals != null) for (int i = 0; i < seals.SpotCount; i++) if (seals.PlaceOf(i) == SealPlace.Hauled) hauled++;
                var vane = Object.FindAnyObjectByType<SetPieceWindVane>();
                Vector4 shown = Shader.GetGlobalVector("_WindWorld");
                var field = GameServices.WaveField;
                WaveTrains trains = WaveMath.TrainsFrom(e.WindVector, e.SeaState01, in field);
                var heard = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude)
                    .Where(a => a.isPlaying && a.volume > 0.005f).OrderByDescending(a => a.volume)
                    .Select(a => $"{a.name} {a.volume:0.00}").Take(12);
                log.AppendLine($"== day {(int)(h / 24) + 1} {h % 24:00.00} h: {e.WindVector.magnitude:0.0} m/s, {e.SeaState} ({e.SeaState01:0.00}), clear air {e.Visibility:0.00}, tide {e.TideHeight:0.0}");
                log.AppendLine($"  wave envelope {trains.TotalAmplitude:0.00} m; wind the grass, trees, smoke and mist read {new Vector2(shown.x, shown.y).magnitude:0.0}; " +
                    $"gulls near {(gulls != null ? gulls.NearCount : -1)}; seals up {hauled} of {(seals != null ? seals.SpotCount : 0)}; vane {(vane != null ? vane.ShownHeading : -1)}");
                log.AppendLine("  sounds: " + string.Join(", ", heard));
                foreach (var b in boats.Where(b => b.b != null))
                {
                    log.AppendLine($"  boat {b.b.name} ({(b.b.Hull != null ? b.b.Hull.Id : "no hull")}, {(b.b.enabled ? "live" : "lying")}) moved {b.most:0.00} m");
                    if (!b.b.enabled && b.most > 1f) failures.Add($"{b.b.name} left her berth by {b.most:0.0} m at {e.WindVector.magnitude:0.0} m/s");
                }
            }
            Debug.Log(log.ToString());
            Assert.IsEmpty(failures);
        }
    }
}
#endif
