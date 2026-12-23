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
        const int Width = 1920, Height = 1080;
        WharfNightStage stage;
        RenderTexture target;
        System.Func<string, byte[]> original;
        static readonly (string name, float x, float y, float height)[] Views =
        {
            ("street", -244, 242, 19), ("plaza", -223, 115, 30),
            ("wharf", 161, 90, 21), ("road", 5, 93, 21),
            ("restaurant", 166, 135, 18), ("shore", 35, 9, 17),
            ("square", -208, 250, 23), ("bluff", 38, -26, 13),
            ("sandstone", 38, -46, 8), ("shed", 160.3f, 103, 13)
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
            foreach (var period in new[] { ("summer", Season.HighSummer, 13f), ("winter", Season.HardWinter, 13f),
                ("dusk", Season.HardWinter, 16.5f), ("night", Season.HardWinter, 22f) })
            {
                float gain = period.Item1 == "night" ? 14 : period.Item1 == "dusk" ? 3 : 1;
                for (int i = 0; i < 32768; i++)
                {
                    float v = Mathf.HalfToFloat((ushort)i);
                    ramp[i] = (byte)Mathf.RoundToInt(255 * Mathf.LinearToGammaSpace(Mathf.Clamp01(v * gain / (1 + (gain - 1) * v))));
                }
                clock.TimeScale = 1;
                clock.SeekTo(PlateCalendar.SecondsAt(GameServices.Config, period.Item2, 16, period.Item3));
                FoliageSnowBridge.PublishFromClock();
                for (int i = 0; i < 8; i++) yield return null;
                clock.TimeScale = 0;
                Debug.Log($"Survey {period.Item1} {clock.HourOfDay} snow {Shader.GetGlobalFloat(FoliageSnowBridge.CoverageProperty)}");
                if (period.Item1 == "night")
                    foreach (var mount in Object.FindObjectsByType<UnityEngine.Rendering.SortingGroup>())
                        if (mount.name.StartsWith("Midwinter "))
                            Debug.Log("Survey mount " + mount.transform.parent.name);
                foreach (var view in Views)
                {
                    cam.orthographicSize = view.height / 2;
                    cam.transform.position = new Vector3(view.x, view.y, cam.transform.position.z);
                    for (int i = 0; i < 36; i++) yield return null;
                    if (period.Item1 == "night" && (view.name == "street" || view.name == "wharf"))
                    {
                        var watch = System.Diagnostics.Stopwatch.StartNew();
                        for (int i = 0; i < 120; i++) yield return null;
                        Debug.Log($"Survey ms {view.name} {watch.Elapsed.TotalMilliseconds / 120:F3}");
                    }
                    Save(view.name + "-" + period.Item1);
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

            // An isolated lamp comparison, only after all unstaged views and timings.
            foreach (string id in new[] { "Sedan4Door", "banks_pickup" })
            {
                var def = AssetDatabase.LoadAssetAtPath<VehicleDef>("Assets/_Project/Data/Vehicles/" + id + ".asset");
                var car = stage.Track(new GameObject(id));
                car.transform.SetPositionAndRotation(new Vector3(id == "Sedan4Door" ? 1 : 10, 92), Quaternion.Euler(0,0,-90));
                car.AddComponent<SurveyPower>();
                VehicleSkinner.Apply(car, def);
            }
            cam.orthographicSize = 6;
            cam.transform.position = new Vector3(7, 92, cam.transform.position.z);
            for (int i = 0; i < 16; i++) yield return null;
            Save("lamps-night");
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
