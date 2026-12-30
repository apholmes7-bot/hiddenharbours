#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    public sealed class RicePointPlatePlayTests : RicePointSceneFixture
    {
        [Serializable] sealed class SourceViews { public SourceView[] keyscenes; }
        [Serializable] sealed class SourceView { public string id; public float[] box; }
        const int Width = 1920, Height = 1080;
        Camera _camera;
        RenderTexture _target;
        bool _shaderSettingCaptured, _asyncShaders;

        [UnityTest, Timeout(300000)]
        public IEnumerator Strand_Marsh_Gut_Ledges_AtThreeShippedTides()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("Plates need a graphics device.");
            _asyncShaders = ShaderUtil.allowAsyncCompilation;
            _shaderSettingCaptured = true;
            ShaderUtil.allowAsyncCompilation = false;
            yield return LoadDirect();
            _camera = Camera.main;
            Assert.That(_camera, Is.Not.Null);
            foreach (var component in _camera.GetComponents<Behaviour>())
                if (component is CameraFollow || component.GetType().Name == "PixelPerfectCamera") component.enabled = false;
            _target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            _target.Create();
            _camera.targetTexture = _target;
            _camera.aspect = (float)Width / Height;
            var views = JsonUtility.FromJson<SourceViews>(Plan.Source.text).keyscenes;
            string folder = Path.Combine(Evidence, "captured-plates");
            Directory.CreateDirectory(folder);
            var manifest = new StringBuilder("view,tide,day_index,hour,water_m,path,utc\n");
            var hours = new[] { 2 + 6 / 60d + 16 / 3600d, 5 + 12 / 60d + 37 / 3600d, 8 + 18 / 60d + 44 / 3600d };
            var tideNames = new[] { "spring-high", "mean-ebb", "spring-low" };
            var subjects = new[] { "strand_crossing", "cove_marsh", "gut", "point_ledges" };
            for (int tide = 0; tide < hours.Length; ++tide)
            {
                SetHour(hours[tide]);
                Assert.That(GameServices.Clock.DayIndex, Is.Zero);
                double water = GameServices.Environment.WaterLevelAt(GameServices.Clock.TotalSeconds);
                double expected = tide == 0 ? 2.1995 : tide == 1 ? 0 : -2.1927;
                Assert.That(water, Is.EqualTo(expected).Within(.02), "Shipped tide differs from the plate contract.");
                yield return new WaitForSecondsRealtime(2);
                foreach (string subject in subjects)
                {
                    var box = views.Single(v => v.id == "keyscene.rpt_" + subject).box;
                    Vector3 centre = new Vector3((box[0] + box[1]) / 2, (box[2] + box[3]) / 2, -10);
                    _camera.transform.position = centre;
                    _camera.orthographicSize = Mathf.Max((box[3] - box[2]) / 2,
                        (box[1] - box[0]) / (2 * _camera.aspect)) * 1.05f;
                    for (int frame = 0; frame < 30; ++frame) yield return null;
                    Assert.That(Vector3.Distance(_camera.transform.position, centre), Is.LessThan(.001f));
                    string name = subject + "-" + tideNames[tide] + ".png";
                    Capture(Path.Combine(folder, name));
                    manifest.AppendLine(FormattableString.Invariant(
                        $"{subject},{tideNames[tide]},0,{hours[tide]:F8},{water:F6},{name},{DateTime.UtcNow:O}"));
                }
            }
            File.WriteAllText(Path.Combine(folder, "plates.csv"), manifest.ToString());
            Debug.Log("[rice-point] PLATES OK: 12 saved in " + folder);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator WorkingCoast()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("Plates need a graphics device.");
            _asyncShaders = ShaderUtil.allowAsyncCompilation;
            _shaderSettingCaptured = true;
            ShaderUtil.allowAsyncCompilation = false;
            yield return LoadDirect();
            _camera = Camera.main;
            foreach (var component in _camera.GetComponents<Behaviour>())
                if (component is CameraFollow || component.GetType().Name == "PixelPerfectCamera") component.enabled = false;
            _target = new RenderTexture(800, 450, 24, RenderTextureFormat.ARGB32);
            _target.Create();
            _camera.targetTexture = _target;
            _camera.aspect = 16f / 9;
            string folder = Path.Combine(Evidence, "working-coast");
            Directory.CreateDirectory(folder);
            var views = new (string name, float x, float y, float size)[] {
                ("wharf", -64, -114, 10), ("approach", -80, -88, 10),
                ("works", -121, -66, 13), ("landing", -109, -80, 10),
                ("strand", 300, -60, 8), ("cove-house", 140, -43, 8),
                ("brook", 78, 43, 9), ("marsh", -40, -1, 8), ("boarded", -92, -56, 9),
                ("point", -171, -77, 9), ("wreck", -120, -123, 13), ("cove-head", -15, -22, 24),
                ("ice-house", -61, -107, 12), ("weigh-shed", -96, -68, 9),
                ("wharf-head", -62, -109, 16), ("wreck-beach", -121, -126, 8)
            };
            var stats = new StringBuilder("view,ms,textureBytes\n");
            foreach (var (light, hour) in new[] { ("noon",12d), ("dusk",19d), ("night",23d),
                       ("snow",12d), ("high",14.53d), ("low",8.312d) })
            {
                SetHour(hour);
                HiddenHarbours.Art.FoliageSnowBridge.OverrideCoverage(light == "snow" ? 1f : 0f);
                foreach (var view in views)
                {
                    if ((light == "high" || light == "low") &&
                        view.name != "wharf" && view.name != "wreck" && view.name != "wharf-head") continue;
                    _camera.transform.position = new Vector3(view.x, view.y, -10);
                    _camera.orthographicSize = view.size;
                    for (int f = 0; f < 5; f++) yield return null;
                    double start = Time.realtimeSinceStartupAsDouble;
                    for (int f = 0; f < 10; f++) yield return null;
                    double ms = (Time.realtimeSinceStartupAsDouble - start) * 100;
                    string id = view.name + "-" + light;
                    stats.AppendLine(FormattableString.Invariant($"{id},{ms:F2},{Texture.currentTextureMemory}"));
                    Capture(Path.Combine(folder, id + ".png"));
                }
            }
            File.WriteAllText(Path.Combine(folder, "frames.csv"), stats.ToString());
        }

        void Capture(string path)
        {
            RenderTexture previous = RenderTexture.active;
            Texture2D pixels = null;
            try
            {
                _camera.Render();
                RenderTexture.active = _target;
                pixels = new Texture2D(_target.width, _target.height, TextureFormat.RGB24, false);
                pixels.ReadPixels(new Rect(0, 0, _target.width, _target.height), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                if (pixels != null) UnityEngine.Object.DestroyImmediate(pixels);
            }
        }

        [TearDown]
        public void ReleasePlateResources()
        {
            HiddenHarbours.Art.FoliageSnowBridge.ClearOverride();
            if (_camera != null) _camera.targetTexture = null;
            if (_target != null) { _target.Release(); UnityEngine.Object.DestroyImmediate(_target); }
            if (_shaderSettingCaptured) ShaderUtil.allowAsyncCompilation = _asyncShaders;
            _shaderSettingCaptured = false;
        }
    }
}
#endif
