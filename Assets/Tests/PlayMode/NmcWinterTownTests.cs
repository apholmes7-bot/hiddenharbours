#if UNITY_EDITOR
using System.Collections;
using System.IO;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Tests.Support;
using HiddenHarbours.Vehicles;
using UnityEditor;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    public sealed class SurveyPower : MonoBehaviour, IRoadLightSwitch
    {
        public bool RunningLights => true;
    }

    public class NmcWinterTownTests
    {
        static readonly int Width = System.Environment.GetEnvironmentVariable("HH_OUTSKIRTS") == "1" ? 704 : 960, Height = Width * 9 / 16;
        WharfNightStage stage;
        RenderTexture target;
        System.Func<string, byte[]> original;
        static readonly (string name, float x, float y, float height)[] Views =
        {
            ("street", -248, 244, 19), ("corner", -195, 243, 17),
            ("wharf", 161, 90, 21), ("road", 5, 93, 21),
            ("water", 132, 87, 27), ("square", -208, 250, 24),
            ("sheds", 151, 102, 18)
        };

        [Test]
        public void PoweredMeshesPublishBothEndsOfTheirLightingRig()
        {
            int powered = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:VehicleMeshDef", new[] { "Assets/_Project/Data/Vehicles/Meshes" }))
            {
                var def = AssetDatabase.LoadAssetAtPath<VehicleMeshDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (def.name.StartsWith("trailer", System.StringComparison.OrdinalIgnoreCase)) continue;
                Assert.IsNotEmpty(def.HeadLenses, def.name);
                Assert.IsNotEmpty(def.TailLenses, def.name);
                foreach (var head in def.HeadLenses)
                {
                    Assert.Greater(head.z, 0, def.name);
                    foreach (var tail in def.TailLenses)
                    {
                        Assert.Greater(head.y, tail.y, def.name);
                        Assert.Greater(tail.z, 0, def.name);
                    }
                }
                powered++;
            }
            Assert.GreaterOrEqual(powered, 53);
        }

        [Test]
        public void CoverAndCalendarGateTheParadeAndWindowsRepeat()
        {
            Assert.False(NmcTownSeason.Visible("parade", Season.HardWinter, true, false, true));
            Assert.False(NmcTownSeason.Visible("parade", Season.HardWinter, true, true, false));
            Assert.True(NmcTownSeason.Visible("parade", Season.HardWinter, true, true, true));
            Assert.False(NmcTownSeason.Visible("winter", Season.HardWinter, false, true, true));
            Assert.False(NmcTownSeason.Visible("summer", Season.HighSummer, true, false, false));
            int dark = 0;
            for (int i = 0; i < 12; i++)
            {
                var range = new Vector2(.68f, .94f);
                float gain = NmcTownSeason.GlassGain(12345, i, 3, range);
                Assert.AreEqual(gain, NmcTownSeason.GlassGain(12345, i, 3, range));
                if (gain == 0) dark++;
            }
            Assert.AreEqual(4, dark);
        }

        [Test]
        public void SurveyFramesAreDistinct()
        {
            var names = new System.Collections.Generic.HashSet<string>();
            foreach (var view in Views) Assert.IsTrue(names.Add(view.name));
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (stage == null) yield break;
            RoadFloorStreamer.ReadBytes = original;
            if (stage.Camera) stage.Camera.targetTexture = null;
            if (target) target.Release();
            yield return stage.TearDown();
            stage = null;
        }

        [UnityTest]
        public IEnumerator PoolAndLaundryFollowTheSeasonWithoutReloading()
        {
            Assert.AreNotEqual(Path.GetFullPath(SaveStore.DefaultPath), Path.GetFullPath(SaveStore.ActivePath));
            original = RoadFloorStreamer.ReadBytes;
            stage = new WharfNightStage("NineMileCreek", "pool", Height);
            yield return stage.Load();
            var view = GameObject.Find("NmcOutskirts").GetComponent<NmcOutskirtsView>();
            var pool = System.Array.Find(view.Faces, f => f.Closed);
            Assert.NotNull(pool);
            Assert.AreEqual(8, System.Array.FindAll(view.Faces, f => f.Roof && f.Roof.name.StartsWith("roof_")).Length);
            var water = pool.Surface.transform.Find("Decal " + pool.Water[0].name).GetComponent<SpriteRenderer>();
            var clock = GameServices.Clock;
            clock.TimeScale = 0;
            double noon = PlateCalendar.SecondsAt(GameServices.Config, Season.HighSummer, 16, 12);
            IEnumerator Seek(double at)
            {
                clock.SeekTo(at);
                FoliageSnowBridge.PublishFromClock();
                for (int i = 0; i < 5; i++) yield return null;
            }
            var ripples = new System.Collections.Generic.HashSet<Sprite>();
            for (int i = 0; i < 4; i++)
            {
                yield return Seek(noon + (i + .25) * pool.RippleSeconds);
                Assert.IsTrue(water.enabled);
                ripples.Add(water.sprite);
            }
            Assert.AreEqual(4, ripples.Count);
            yield return Seek(PlateCalendar.SecondsAt(GameServices.Config, Season.HardWinter, 16, 12));
            Assert.AreSame(pool.Closed, pool.Surface.sprite);
            Assert.IsFalse(pool.Surface.transform.Find("lamp_0").gameObject.activeSelf);
            Assert.IsFalse(water.enabled);
            Assert.IsFalse(view.Bare[0].activeSelf);
            Assert.IsTrue(view.Winter[0].activeSelf);
            yield return Seek(noon);
            Assert.AreNotSame(pool.Closed, pool.Surface.sprite);
            Assert.IsTrue(pool.Surface.transform.Find("lamp_0").gameObject.activeSelf);
            Assert.IsTrue(view.Bare[0].activeSelf);
            Assert.IsFalse(view.Winter[0].activeSelf);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Survey()
        {
            string path = System.Environment.GetEnvironmentVariable("HH_NMC_WINTER");
            if (string.IsNullOrEmpty(path)) Assert.Ignore("Opt in with HH_NMC_WINTER output directory.");
            WharfNightStage.RequireAGraphicsDevice();
            Assert.AreNotEqual(Path.GetFullPath(SaveStore.DefaultPath), Path.GetFullPath(SaveStore.ActivePath));
            Directory.CreateDirectory(path);
            original = RoadFloorStreamer.ReadBytes;
            stage = new WharfNightStage("NineMileCreek", "winter-town", Height);
            // The repository may have just the manifest. Use the unmodified road-kit bake.
            string roads = System.Environment.GetEnvironmentVariable("HH_NMC_ROADS");
            if (!string.IsNullOrEmpty(roads))
                RoadFloorStreamer.ReadBytes = file =>
                {
                    string copy = Path.Combine(roads, Path.GetFileName(file));
                    return file.EndsWith(".png") && File.Exists(copy) ? File.ReadAllBytes(copy) : original(file);
                };
            yield return stage.Load();
            ShellFlow.ContinueGame();
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();
            yield return stage.FrameOn(new Vector2(-244,242));
            Camera cam = stage.Camera;
            cam.GetComponent<CameraFollow>().enabled = false;
            foreach (var lens in cam.GetComponents<Behaviour>())
                if (lens.GetType().Name == "PixelPerfectCamera") lens.enabled = false;
            target = stage.Track(new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGBHalf));
            target.Create();
            cam.targetTexture = target;
            cam.aspect = (float)Width / Height;
            var photo = stage.Track(new Texture2D(Width, Height, TextureFormat.RGB24, false));
            var raw = stage.Track(new Texture2D(Width, Height, TextureFormat.RGBAHalf, false, true));
            // Identical fixed print exposure on both sides. No extra lights or weather.
            bool outskirts = System.Environment.GetEnvironmentVariable("HH_OUTSKIRTS") == "1";
            var places = outskirts ? new (string name, float x, float y, float height)[] {
                ("station", -154, 122, 51), ("store", -155, 138, 17), ("pumps", -155, 111, 26),
                ("plant", -262, -41, 41), ("hall", -157, 64, 22), ("boat", -144, 239, 19),
                ("fishing", -301, 126, 24), ("pool", -37, -78, 16), ("camp", -6, -58, 24),
                ("anglers", 12, -94, 17), ("market-board", 91, 130, 12.375f),
                ("market", 91, 130, 16), ("teal", -206, 118, 16),
                ("water", 132, 87, 27), ("square", -208, 250, 24)
            } : Views;
            if (outskirts)
            {
                var textures = new System.Collections.Generic.HashSet<Texture>();
                long bytes = 0;
                foreach (var r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
                    if (r.sprite && textures.Add(r.sprite.texture))
                        bytes += (long)r.sprite.texture.width * r.sprite.texture.height * 4;
                Debug.Log($"Survey sheets {textures.Count} RGBA {bytes}");
            }
            var ramp = new byte[65536];
            var clock = GameServices.Clock;
            Time.timeScale = 1;
            clock.IsPaused = clock.IsHeld = false;
            string baseline = System.Environment.GetEnvironmentVariable("HH_NMC_TERRAIN_BASELINE");
            Shader reference = null;
            var mismatches = new System.Collections.Generic.List<string>();
            if (!string.IsNullOrEmpty(baseline))
            {
                string source = File.ReadAllText(baseline)
                    .Replace("HiddenHarbours/TerrainSplat", "Hidden/SurveyReference")
                    .Replace("\"Include/", "\"Assets/_Project/Art/Shaders/Include/");
                reference = stage.Track(ShaderUtil.CreateShaderAsset(source));
                Assert.IsFalse(ShaderUtil.ShaderHasError(reference));
            }
            foreach (var period in new[] { ("summer", Season.HighSummer, 12f), ("dusk", Season.TheTurn, 18f),
                ("night", Season.HardWinter, 22f), ("parade", Season.HardWinter, outskirts ? 12f : 20f),
                ("festive", Season.HardWinter, 22f) })
            {
                float gain = outskirts && period.Item1 == "parade" ? 1 : period.Item2 == Season.HardWinter ? 10 : period.Item1 == "dusk" ? 3 : 1;
                for (int i = 0; i < 32768; i++)
                {
                    float v = Mathf.HalfToFloat((ushort)i);
                    ramp[i] = (byte)Mathf.RoundToInt(255 * Mathf.LinearToGammaSpace(Mathf.Clamp01(v * gain / (1 + (gain - 1) * v))));
                }
                clock.TimeScale = 1;
                clock.SeekTo(PlateCalendar.SecondsAt(GameServices.Config, period.Item2, period.Item1 == "night" ? 21 : 16, period.Item3));
                FoliageSnowBridge.PublishFromClock();
                for (int i = 0; i < 8; i++) yield return null;
                clock.TimeScale = 0;
                Debug.Log($"Survey {period.Item1} {clock.HourOfDay} snow {Shader.GetGlobalFloat(FoliageSnowBridge.CoverageProperty)}");
                if (period.Item1 == "night")
                    foreach (var mount in Object.FindObjectsByType<UnityEngine.Rendering.SortingGroup>())
                        if (mount.name.StartsWith("Midwinter "))
                            Debug.Log("Survey mount " + mount.transform.parent.name);
                foreach (var view in places)
                {
                    if (outskirts)
                    {
                        bool paradeView = view.name == "square" || view.name == "water";
                        if (paradeView && period.Item1 != "night" && period.Item1 != "festive") continue;
                        if (!paradeView && period.Item1 == "night" && view.name != "store" && view.name != "pool") continue;
                        if (period.Item1 == "dusk" && view.name != "plant" && view.name != "hall") continue;
                        if (period.Item1 == "festive" && !paradeView && view.name != "hall" && view.name != "pumps" && view.name != "boat" && view.name != "plant" && view.name != "fishing" && view.name != "store") continue;
                        if (period.Item1 == "parade" && view.name != "plant" && view.name != "pool" && view.name != "fishing" && view.name != "hall" && view.name != "station") continue;
                        if (period.Item1 == "summer" && view.name == "store") continue;
                    }
                    if (view.name == "road" && period.Item1 != "night") continue;
                    cam.orthographicSize = view.height / 2;
                    cam.transform.position = new Vector3(view.x, view.y, cam.transform.position.z);
                    for (int i = 0; i < 36; i++) yield return null;
                    if (outskirts ? period.Item1 == "summer" && (view.name == "station" || view.name == "plant") : period.Item1 == "night" && (view.name == "street" || view.name == "wharf"))
                    {
                        var watch = System.Diagnostics.Stopwatch.StartNew();
                        for (int i = 0; i < 120; i++) yield return null;
                        Debug.Log($"Survey ms {view.name} {watch.Elapsed.TotalMilliseconds / 120:F3}");
                    }
                    Save(view.name + "-" + period.Item1);
                    if (outskirts && view.name == "plant" && period.Item1 == "summer")
                    {
                        // Isolate the projected shadow fix from the new court surfaces.
                        var layer = GameObject.Find("NmcOutskirts");
                        if (layer)
                        {
                            layer.SetActive(false);
                            for (int i = 0; i < 5; i++) yield return null;
                            Save("plant-bare");
                            layer.SetActive(true);
                        }
                    }
                    if (period.Item2 == Season.HighSummer && reference && view.name != "bluff" && view.name != "sandstone")
                    {
                        // Compare actual terrain pixels with the base revision at the same
                        // instant. Exclude moving actors, particles and animated water.
                        var ground = GameObject.Find("TerrainSplatQuad").GetComponent<MeshRenderer>();
                        var current = ground.sharedMaterial;
                        var previous = stage.Track(new Material(current) { shader = reference });
                        int mask = cam.cullingMask, layer = ground.gameObject.layer;
                        Time.timeScale = 0;
                        try
                        {
                            // Render the whole view twice within the same settled frame.
                            // Water, actors and birds see the same simulation and shader time.
                            cam.Render();
                            byte[] full = Grab();
                            ground.sharedMaterial = previous;
                            cam.Render();
                            byte[] control = Grab();
                            if (!System.Linq.Enumerable.SequenceEqual(full, control)) mismatches.Add(view.name);
                            else Debug.Log("Full summer bytes match " + view.name);
                            ground.sharedMaterial = current;
                            ground.gameObject.layer = 31;
                            cam.cullingMask = 1 << 31;
                            for (int i = 0; i < 4; i++) yield return null;
                            byte[] actual = Grab();
                            ground.sharedMaterial = previous;
                            for (int i = 0; i < 4; i++) yield return null;
                            byte[] expected = Grab();
                            Assert.Greater(expected.Length, 20000, "Blank terrain image");
                            Assert.IsTrue(System.Linq.Enumerable.SequenceEqual(expected, actual), view.name + " summer terrain differs from baseline");
                            Debug.Log("Summer bytes match " + view.name);
                        }
                        finally
                        {
                            ground.sharedMaterial = current;
                            ground.gameObject.layer = layer;
                            cam.cullingMask = mask;
                            Time.timeScale = 1;
                        }
                    }
                }
            }

            Assert.IsEmpty(mismatches, "Full summer frames differ with the original terrain shader");

            void Save(string file) => File.WriteAllBytes(Path.Combine(path, file + ".png"), Grab());

            byte[] Grab()
            {
                var prev = RenderTexture.active;
                RenderTexture.active = target;
                raw.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
                RenderTexture.active = prev;
                var src = raw.GetRawTextureData<ushort>();
                var dst = photo.GetRawTextureData<byte>();
                for (int i = 0, j = 0; i < src.Length; i += 4)
                {
                    dst[j++] = ramp[src[i]];
                    dst[j++] = ramp[src[i + 1]];
                    dst[j++] = ramp[src[i + 2]];
                }
                return photo.EncodeToPNG();
            }
        }
    }
}
#endif

