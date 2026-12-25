#if UNITY_EDITOR
using System.Collections;
using System.IO;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    // Saturday's gale at eleven at night beside Friday's calm at the same hour, from the play camera, and the pier
    // at nine and at eleven for a film. Local evidence only, as the older pictures of the blow.
    public partial class WharfBuildingPass2PlatePlayTests
    {
        // The film: two looks, as it blows up and at its height, both at the speed it is played.
        // Most of it while one can see.
        static readonly (float Hour, float Seconds)[] GaleCuts = { (21f, 16f), (23f, 6f) };

        static readonly (string Name, float Hours)[] GaleTimes =
        {
            // Hours after TUESDAY's midnight, which is where PinTheHour counts from.
            ("calm_friday_2300", 3 * 24 + 23f), ("saturday_2100", 4 * 24 + 21f), ("calm_friday_2100", 3 * 24 + 21f), ("gale_saturday_2300", 4 * 24 + 23f),
        };

        // The smoke thins out in the dark, so it is looked at while there is light on it.
        static readonly (string Name, float Hours)[] SmokeTimes =
        {
            ("calm_friday_2030", 3 * 24 + 20.5f), ("saturday_2030", 4 * 24 + 20.5f), ("saturday_2100", 4 * 24 + 21f),
        };

        [UnityTest, Timeout(3600000)]
        public IEnumerator StPeters_SaturdaysGale_BesideACalmEvening()
        {
            RequireAGraphicsDevice();
            string dir = System.Environment.GetEnvironmentVariable(WindPlatesVariable);
            if (string.IsNullOrEmpty(dir)) Assert.Ignore($"SKIPPED: set {WindPlatesVariable} to a folder to shoot the gale.");
            Directory.CreateDirectory(dir);
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            _look = "gale";
            float tall = CameraFollow.WorldHeightAtZoom(PlateHeightPx, 2, 32);
            var spray = Resources.FindObjectsOfTypeAll<GaleSpray>()[0];
            var stations = new System.Collections.Generic.List<(string Name, Vector2 At)>(BlowStations());
            stations[0] = ("pier", OnTheHalfMetre(stations[0].At + new Vector2(2f, 0f)));
            // The tree that stands nearest a lamp, so its crown can be seen at night.
            float nearest = float.MaxValue; Vector2 tree = default;
            foreach (var trunk in Object.FindObjectsByType<TreeTrunkAnchor>(FindObjectsInactive.Exclude))
                foreach (var lamp in LampShadowSystem.LiveLights)
                {
                    float away = Vector2.Distance(trunk.transform.position, lamp.WorldOrigin);
                    if (lamp.Indoor || away >= nearest) continue;
                    nearest = away; tree = trunk.transform.position;
                }
            if (nearest < 60f) stations.Add(("trees", OnTheHalfMetre(tree + new Vector2(0f, 2f))));
            Debug.Log($"[GalePlates] the tree nearest a lamp stands at {tree}, {nearest:0.0} m from it");
            try
            {
                foreach (var time in GaleTimes)
                    foreach (var station in stations)
                    {
                        yield return PinTheHour(time.Hours, 6f);
                        yield return FrameOn(station.At, tall);
                        yield return ShadersReady();
                        yield return RunFor(3.4f);
                        // From the moment a puff strikes, where one does, then the air behind it.
                        for (float t = Time.time; Time.time < t + 6f && LampShadowSystem.LiveLights.Count > 0 && GameServices.GaleLook.Strength01(GameServices.Environment.Sample().WindVector.magnitude) > 0f && spray.Alive < 60;) yield return null;
                        if (spray.Alive > 0) yield return RunFor(0.18f);
                        for (int k = 0; k < 3; k++)
                        {
                            WriteWindFrame(Path.Combine(dir, $"{station.Name}_{time.Name}_{k}.png"));
                            yield return RunFor(k == 0 ? 0.2f : 0.7f);
                        }
                        Debug.Log($"[GalePlates] {station.Name} {time.Name}: {GameServices.Environment.Sample().WindVector:0.0} m/s, places {spray.PlaceCount}, lamps {spray.LampCount}");
                        GameServices.Clock.TimeScale = 0f;
                    }

                string film = Path.Combine(dir, "film");
                Directory.CreateDirectory(film);
                int frame = 0;
                foreach (var cut in GaleCuts)
                {
                    Time.captureFramerate = 0;
                    yield return PinTheHour(4 * 24 + cut.Hour, 6f);
                    yield return FrameOn(stations[0].At, tall);
                    yield return RunFor(3f);
                    Time.captureFramerate = FilmFramesPerSecond;
                    for (int f = 0; f < FilmFramesPerSecond * cut.Seconds; f++)
                    {
                        yield return null;
                        WriteWindFrame(Path.Combine(film, $"{frame++:00000}.png"));
                    }
                }
                Time.captureFramerate = 0;
                Debug.Log("[GalePlates] PLATES_COMPLETE " + dir);
            }
            finally
            {
                Time.captureFramerate = 0;
                Time.timeScale = 1f;
            }
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator StPeters_ChimneySmoke_InTheGale()
        {
            RequireAGraphicsDevice();
            string dir = System.Environment.GetEnvironmentVariable(WindPlatesVariable);
            if (string.IsNullOrEmpty(dir)) Assert.Ignore($"SKIPPED: set {WindPlatesVariable} to a folder to shoot the gale.");
            Directory.CreateDirectory(dir);
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            _look = "gale";
            float tall = CameraFollow.WorldHeightAtZoom(PlateHeightPx, 2, 32);
            try
            {
                foreach (var time in SmokeTimes)
                {
                    int n = 0;
                    foreach (var smoke in Object.FindObjectsByType<ChimneySmoke>(FindObjectsInactive.Exclude))
                    {
                        // Two chimneys are enough, and the same two every time.
                        if (smoke.name != "nurses_ell" && smoke.name != "teachers_cape") continue;
                        yield return PinTheHour(time.Hours, 6f);
                        yield return FrameOn(OnTheHalfMetre(smoke.transform.position), tall);
                        yield return RunFor(4f);
                        Vector2 sum = Vector2.zero; float most = 0f; int puffs = 0;
                        foreach (var r in smoke.GetComponentsInChildren<SpriteRenderer>())
                            if (r.name == "puff") { sum += (Vector2)r.transform.position; puffs++; most = Mathf.Max(most, r.color.a); }
                        Debug.Log($"[GalePlates] smoke {n} {time.Name}: {smoke.transform.root.name}/{smoke.name}, {puffs} puffs, thickest {most:0.00}, {GameServices.Environment.Sample().WindVector.magnitude:0.0} m/s");
                        if (puffs > 0)
                        {
                            yield return FrameOn(OnTheHalfMetre(sum / puffs + new Vector2(0f, -1f)), tall);
                            yield return ShadersReady();
                            yield return RunFor(2f);
                            WriteWindFrame(Path.Combine(dir, $"smoke_{smoke.name}_{time.Name}.png"));
                        }
                        GameServices.Clock.TimeScale = 0f;
                        n++;
                    }
                    Assert.AreEqual(2, n);

                    // The steam off the chowder pot, with the player inside the tavern so its roof is away.
                    Transform pot = System.Array.Find(Object.FindObjectsByType<ChimneySmoke>(FindObjectsInactive.Include), s => s.name == "chowder pot").transform;
                    Vector2 inside = (Vector2)GameObject.Find("tavern").transform.position + new Vector2(2.2f, -2.3f);
                    Transform player = GameServices.PlayerTransform;
                    Vector3 stood = player.position;
                    void Stand(Vector2 where)
                    {
                        if (player.TryGetComponent(out Rigidbody2D body)) body.position = where;
                        player.position = new Vector3(where.x, where.y, stood.z);
                    }
                    Stand(inside);
                    yield return PinTheHour(time.Hours, 6f);
                    yield return FrameOn(OnTheHalfMetre(pot.position), tall);
                    yield return ShadersReady();
                    yield return RunFor(3f);
                    WriteWindFrame(Path.Combine(dir, $"smoke_chowder_pot_{time.Name}.png"));
                    GameServices.Clock.TimeScale = 0f;
                    Stand(stood);
                }
            }
            finally { Time.timeScale = 1f; }
        }

        static IEnumerator RunFor(float seconds)
        {
            Time.timeScale = 1f;
            GameServices.Clock.TimeScale = 1f;
            GameServices.Clock.IsPaused = false;
            float until = Time.time + seconds;
            while (Time.time < until) yield return null;
        }
    }
}
#endif