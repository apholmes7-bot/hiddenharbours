#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace HiddenHarbours.Tests.PlayMode
{
    // What Saturday's gale looks like in the loaded scene, and that an ordinary evening has none of it.
    public partial class StPetersIslandWindPlayTests
    {
        private static bool Allocates(TestDelegate what) =>
            new UnityEngine.TestTools.Constraints.AllocatingGCMemoryConstraint().ApplyTo(what).IsSuccess;

        private static void LookAtThePier()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("GaleCamera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 8f;
            }
            foreach (var follow in cam.GetComponents<MonoBehaviour>()) follow.enabled = false;
            var pier = HiddenHarbours.App.Editor.StPetersWharf.WholeFootprint();
            cam.transform.position = new Vector3(pier.xMax - 1f, pier.center.y, cam.transform.position.z);
        }

        /// <summary>A scene on its way out can lose the weather before the clock: the fleet that is out, the boats at their
        /// lines, the spray and the smoke wait for it, and nothing throws. An exception in any of them fails this.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator TheClockUp_AndTheWeatherGone_TheFleetWaits()
        {
            yield return LoadTheIsland();
            LookAtThePier();
            GameServices.Clock.SeekTo(SecondsAt(5 * 24 + 10.0));
            GameServices.Clock.TimeScale = 1f;
            GameServices.Clock.IsPaused = false;
            var fleet = Object.FindAnyObjectByType<AmbientFleetPresenter>();
            Assert.IsNotNull(fleet);
            var out1 = new System.Collections.Generic.List<RadarContact>();
            for (float until = Time.time + 20f; Time.time < until && out1.Count == 0;)
            {
                yield return null;
                fleet.RadarContactsInto(Vector2.zero, 5000f, out1);
            }
            Assert.IsNotEmpty(out1, "control: the fleet is out");
            IEnvironmentService weather = GameServices.Environment;
            try
            {
                GameServices.Environment = null;
                Assert.IsNotNull(GameServices.Clock);
                for (float until = Time.time + 1.5f; Time.time < until;) yield return null;
                Assert.IsNull(GameServices.Environment, "control: it is still gone");
            }
            finally { GameServices.Environment = weather; }
            for (int i = 0; i < 5; i++) yield return null;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheGale_ThrowsBoatsAtTheirLines_AndSpraysTheLamps_AndACalmEveningHasNoneOfIt()
        {
            yield return LoadTheIsland();
            LookAtThePier();
            GaleSpray spray = Resources.FindObjectsOfTypeAll<GaleSpray>().FirstOrDefault();
            Assert.IsNotNull(spray, "the blown wet installs itself");
            var log = new StringBuilder("[IslandWind] the look\n");
            const double Saturday = 5 * 24 + 23.0;
            // A game of its own: after the written week, its winter's gale on some dark evening, with the tide in.
            var weather = (EnvironmentService)GameServices.Environment;
            typeof(EnvironmentService).GetField("_worldSeed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(weather, weather.FairSeed(777));
            double winter = 0; float hardest = 0f;
            for (int day = 56; day < 84; day++)
                for (double h = day * 24 + 20; h < day * 24 + 24; h += 0.1)
                    if (GameServices.Environment.WaterLevelAt(SecondsAt(h)) > 0f && WindAt(h) > hardest) { hardest = WindAt(h); winter = h; }
            Assert.Greater(GameServices.GaleLook.Strength01(hardest), 0.4f, $"control: the winter's evenings blow no more than {hardest:0.0} m/s");
            Component sound = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude).First(m => m.GetType().Name == "AudioDirector");
            var warning = sound.GetType().GetField("_tell01", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var warnsAt = sound.GetType().Assembly.GetTypes().First(t => t.Name == "AudioDirectorLogic").GetMethod("WindTell01");
            foreach ((double hour, bool gale) in new[] { (4 * 24 + 23.0, false), (Saturday, true), (3 * 24 + 21.0, false), (winter, true) })
            {
                GameServices.Clock.SeekTo(SecondsAt(hour));
                GameServices.Clock.TimeScale = 1f;
                GameServices.Clock.IsPaused = false;   // the scene waits at its title, on a held clock
                for (int i = 0; i < 6; i++) yield return null;
                float settle = Time.time + 4f;
                while (Time.time < settle) yield return null;

                var tugs = Object.FindObjectsByType<MooredTug>(FindObjectsInactive.Exclude);
                var most = new float[tugs.Length]; var yaw = new float[tugs.Length];
                var at = tugs.Select(t => (Vector2)t.transform.position).ToArray();
                var bodies = new float[tugs.Length];
                int alive = 0, lamps = 0; float dim = 0f, bright = 1f;
                float until = Time.time + 12f;
                while (Time.time < until)
                {
                    yield return null;
                    for (int i = 0; i < tugs.Length; i++)
                    {
                        most[i] = Mathf.Max(most[i], tugs[i].Offset.magnitude);
                        yaw[i] = Mathf.Max(yaw[i], Mathf.Abs(tugs[i].YawDegrees));
                        bodies[i] = Mathf.Max(bodies[i], Vector2.Distance(at[i], tugs[i].transform.position));
                        var line = tugs[i].GetComponent<BoatMooring>();
                        if (line != null && line.HasLineOut && tugs[i].GetComponent<MooredBoat>() == null)
                            Assert.GreaterOrEqual(Vector2.Dot(tugs[i].Offset, (Vector2)tugs[i].transform.position - line.TiePoint), -1e-3f,
                                tugs[i].name + " is thrown at what she is tied to");
                    }
                    alive = Mathf.Max(alive, spray.Alive);
                    lamps = Mathf.Max(lamps, spray.LampCount);
                    for (int i = 0; i < spray.LampCount; i++)
                    {
                        dim = Mathf.Max(dim, spray.LampAt(i).PassingSpray);
                        bright = Mathf.Min(bright, spray.LampAt(i).PassingSpray);
                    }
                }
                float wind = GameServices.Environment.Sample().WindVector.magnitude;
                float shown = Shader.GetGlobalVector("_WindWorld").z;
                log.AppendLine($"== hour {hour % 24:0.0} of day {(int)(hour / 24) + 1}: {wind:0.0} m/s, gale {shown:0.00}; most streaks {alive}, lamps by the water {lamps}, light taken {bright:0.00} to {dim:0.00}");
                for (int i = 0; i < tugs.Length; i++)
                    log.AppendLine($"  {tugs[i].name} at {at[i]}: picture thrown {most[i]:0.00} m, head {yaw[i]:0.0} deg; she herself moved {bodies[i]:0.00} m; " +
                        $"{(tugs[i].GetComponent<MooredBoat>() != null ? "neighbour's" : tugs[i].GetComponent<BoatMooring>() != null ? "line " + tugs[i].GetComponent<BoatMooring>().State : "no line")}");
                Debug.Log(log.ToString());
                if (gale)
                {
                    Assert.AreEqual(hour == Saturday ? 1f : GameServices.GaleLook.Strength01(wind), shown, hour == Saturday ? 1e-3f : 0.03f);
                    // The same law of the wind alone, Saturday or winter; it is read a little behind the live puff.
                    Assert.AreEqual((float)warnsAt.Invoke(null, new object[] { wind }), (float)warning.GetValue(sound), 0.1f, "the rising wind is not heard as it blows");
                    Assert.Greater((float)warning.GetValue(sound), 0.5f);
                    Assert.Greater(most.Max(), 0.12f * shown, "no boat stirs at her line");
                    Assert.Greater(alive, 8, "no spray flies");
                    Assert.LessOrEqual(alive, GameServices.Config.GaleLook.StreakCount);
                    Assert.Greater(lamps, 0, "no lamp stands by the water");
                    Assert.Greater(dim - bright, 0.15f * shown, "their light holds steady");
                    for (int i = 0; i < tugs.Length; i++) Assert.LessOrEqual(most[i], GameServices.Config.GaleLook.BoatSurgeMetres + 1e-3f);
                    IEnvironmentService sea = GameServices.Environment;
                    ITidalTerrain ground = GameServices.TidalTerrain;
                    double now = GameServices.Clock.TotalSeconds;
                    Vector2 pierEnd = Camera.main.transform.position;
                    spray.Tick(1f / 60f);
                    Debug.Log($"[IslandWind] allocates: the sample {Allocates(() => sea.Sample())}, the level {Allocates(() => sea.WaterLevelAt(now))}, " +
                              $"the ground {Allocates(() => ground.ElevationAt(pierEnd))}, the camera {Allocates(() => AmbientGlobals.ResolveCamera())}, " +
                              $"the config {Allocates(() => { var _ = GameServices.GaleLook; })}, the spray {Allocates(() => spray.Tick(1f / 60f))}");
                    Assert.That(() => spray.Tick(1f / 60f), Is.Not.AllocatingGCMemory(), "the spray allocates");
                    foreach (MooredTug t in tugs)
                        Assert.That(() => t.Tick(1f / 60f), Is.Not.AllocatingGCMemory(), "the tug allocates");
                }
                else
                {
                    Assert.AreEqual(0f, shown, "the plants are told of a gale on a fair evening");
                    Assert.AreEqual(0f, most.Concat(yaw).DefaultIfEmpty(0f).Max(), "a boat is thrown on a fair evening");
                    Assert.AreEqual(0, alive);
                    Assert.IsTrue(LampShadowSystem.LiveLights.All(l => l == null || l.PassingSpray == 0f), "a lamp is left dimmed");
                }
            }
        }
    }
}
#endif