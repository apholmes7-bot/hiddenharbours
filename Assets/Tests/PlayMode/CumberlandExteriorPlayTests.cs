#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    public sealed class CumberlandExteriorPlayTests : CumberlandSceneFixture
    {
        static readonly (string name, float x, float y, float size)[] Views =
        {
            ("fork", -188, -119, 12), ("north-farm", -272, 147, 13), ("south-farm", -285, -163, 19),
            ("village", -115, -78, 11), ("church", -98, -28, 12), ("route-91", -180, -231, 13),
            ("marina-ashore", 194, -114, 11), ("marina", 232, -143, 22), ("boat-shed", 248, -115, 13),
            ("inn", 225, -56, 20), ("cottages", 310, -78, 19),
            ("clubhouse", 234, 61, 14), ("course", -119, 118, 10), ("north-beach", 29, -244, 12)
        };

        static Texture2D[] Pictures() => Resources.FindObjectsOfTypeAll<Texture2D>()
            .Where(t => t.name.StartsWith("Cmb", StringComparison.Ordinal)).ToArray();

        [UnityTest]
        public IEnumerator RegionOwnsInn()
        {
            yield return Resources.UnloadUnusedAssets();
            int Inn()
            {
                // The Resources snow mask is also named CmbResort_Lodge.
                var paths = Pictures().Where(t => t.name.StartsWith("CmbResort_Lodge", StringComparison.Ordinal))
                    .Select(t => AssetDatabase.GetAssetPath(t)).ToArray();
                Debug.Log("[Cumberland] Lodge textures " + string.Join(", ", paths));
                return paths.Count(path => path.Contains("/Sprites/Cumberland/Resort/"));
            }
            Assert.That(Inn(), Is.Zero, "before arrival");
            yield return LoadDirect();
            LeaveForAStandIn();
            var standIn = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            for (int visit = 0; visit < 2; visit++)
            {
                if (visit > 0) yield return LoadDestination();
                Assert.That(Inn(), Is.EqualTo(2), "day and glass on visit " + visit);
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(standIn);
                yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(RegionScene);
                yield return null;
                Assert.That(Inn(), Is.Zero, "after departure " + visit);
            }
        }

        [UnityTest]
        public IEnumerator CanteenAndFootstepsFollowTheLoadedRegion()
        {
            yield return LoadDirect();
            var shop = UnityEngine.Object.FindAnyObjectByType<SeasonalCanteen>();
            var zones = UnityEngine.Object.FindAnyObjectByType<CumberlandGroundZones>();
            var steps = zones.Ways.Single(w => w.Id == "path.cmb_marina_steps").Line;
            Assert.That(GroundZoneSources.TryGetZoneNow((steps[0] + steps[1]) / 2, out string zone), Is.True);
            Assert.That(zone, Is.EqualTo("path"));
            Assert.That(GroundZoneSources.TryGetZoneNow(new Vector2(-250, 120), out _), Is.True);
            for (int season = 0; season < 4; ++season)
            {
                SetHour(12 + season * 24 * GameServices.Config.DaysPerSeason);
                yield return null;
                yield return null;
                bool open = GameServices.Clock.Season == Season.HighSummer;
                Assert.That(shop.transform.Find("HighSummer").gameObject.activeInHierarchy, Is.EqualTo(open));
                Assert.That(shop.transform.Find("Shut").gameObject.activeInHierarchy, Is.EqualTo(!open));
                Assert.That(shop.GetComponentsInChildren<NightGlass>().Length, Is.EqualTo(open ? 1 : 0));
            }
        }

        [UnityTest]
        public IEnumerator WalkAllWays()
        {
            yield return LoadDirect();
            var ways = UnityEngine.Object.FindAnyObjectByType<CumberlandGroundZones>().Ways;
            var body = Walk.GetComponent<Rigidbody2D>();
            // Centre the footprint, not the torso. Two through roads continue past ClosedEdges.
            var feet = Walk.GetComponent<CircleCollider2D>();
            Vector2 limitAt = Plan.WorldSize * .5f - Vector2.one * (feet.radius + Physics2D.defaultContactOffset);
            Vector2 Target(Vector2 at) => Vector2.Max(-limitAt, Vector2.Min(limitAt, at)) - feet.offset;
            // Run the player's own controller and the scene's physics at the normal fixed
            // step, without spending a real half hour waiting between input samples.
            Action Tick(string name) => (Action)Delegate.CreateDelegate(typeof(Action), Walk, name);
            var read = Tick("Update");
            var move = Tick("FixedUpdate");
            var original = Physics2D.simulationMode;
            var blocked = new System.Collections.Generic.List<string>();
            try
            {
                Physics2D.simulationMode = SimulationMode2D.Script;
                foreach (var way in ways)
                {
                    body.position = Target(way.Line[0]);
                    Walk.transform.position = body.position;
                    Physics2D.SyncTransforms();
                    for (int i = 1; i < way.Line.Length; ++i)
                    {
                        Vector2 end = Target(way.Line[i]);
                        int limit = 300 + Mathf.CeilToInt(Vector2.Distance(body.position, end) / Time.fixedDeltaTime);
                        while ((end - body.position).sqrMagnitude > .01f && --limit > 0)
                        {
                            WalkInput.Walk((end - body.position).normalized);
                            read();
                            move();
                            Physics2D.Simulate(Time.fixedDeltaTime);
                        }
                        if (limit > 0) continue;
                        blocked.Add(way.Id + " at " + body.position + " heading to " + end);
                        break;
                    }
                    WalkInput.Release();
                    yield return null;
                }
            }
            finally
            {
                WalkInput.Release();
                Physics2D.simulationMode = original;
            }
            Assert.That(ways.Length, Is.EqualTo(28));
            Assert.That(blocked, Is.Empty, string.Join("\n", blocked));
        }

        [UnityTest]
        public IEnumerator CameraTour()
        {
            string folder = System.Environment.GetEnvironmentVariable("CMB_OUT");
            if (string.IsNullOrEmpty(folder) || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("Opt-in game-camera tour requires CMB_OUT and graphics.");
            folder = Path.Combine(folder, System.Environment.GetEnvironmentVariable("CMB_RUN") ?? "tour");
            Directory.CreateDirectory(folder);
            bool asyncShaders = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            yield return LoadDirect();
            Camera camera = Camera.main;
            foreach (var component in camera.GetComponents<Behaviour>())
                if (component is CameraFollow || component.GetType().Name == "PixelPerfectCamera") component.enabled = false;
            const int width = 640, height = 360;
            var target = new RenderTexture(width, height, 24);
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            var old = RenderTexture.active;
            try
            {
                target.Create();
                camera.targetTexture = target;
                camera.aspect = (float)width / height;
                var timing = new double[60];
                foreach (var light in new[] { ("noon", 12), ("dusk", 18), ("night", 23), ("snow", 70 * 24 + 12) })
                {
                    SetHour(light.Item2);
                    if (light.Item1 == "snow") FoliageSnowBridge.OverrideCoverage(1);
                    for (int i = 0; i < 3; ++i) yield return null;
                    foreach (var v in Views)
                    {
                        camera.transform.position = new Vector3(v.x, v.y, -10);
                        camera.orthographicSize = v.size;
                        for (int i = 0; i < 3; ++i) yield return null;
                        if (light.Item1 == "noon" && v.name == "inn")
                        {
                            for (int i = 0; i < timing.Length; ++i)
                            {
                                double start = Time.realtimeSinceStartupAsDouble;
                                yield return null;
                                timing[i] = 1000 * (Time.realtimeSinceStartupAsDouble - start);
                            }
                            Array.Sort(timing);
                            var pics = Pictures();
                            File.WriteAllLines(Path.Combine(folder, "textures.txt"), pics.Select(t =>
                                $"{Profiler.GetRuntimeMemorySizeLong(t)} {AssetDatabase.GetAssetPath(t)}"));
                            File.WriteAllText(Path.Combine(folder, "performance.txt"),
                                $"60 frames in editor, median {timing[30]:F2} ms p95 {timing[56]:F2} ms; {pics.Length} Cmb textures, {pics.Sum(t => Profiler.GetRuntimeMemorySizeLong(t))} bytes");
                        }
                        camera.Render();
                        RenderTexture.active = target;
                        pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                        pixels.Apply();
                        RenderTexture.active = old;
                        File.WriteAllBytes(Path.Combine(folder, v.name + "-" + light.Item1 + ".png"), pixels.EncodeToPNG());
                    }
                }
            }
            finally
            {
                FoliageSnowBridge.ClearOverride();
                RenderTexture.active = old;
                camera.targetTexture = null;
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
                UnityEngine.Object.DestroyImmediate(pixels);
                ShaderUtil.allowAsyncCompilation = asyncShaders;
            }
        }
    }
}
#endif
