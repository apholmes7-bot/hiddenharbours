#if UNITY_EDITOR
using System.Collections;
using System.Globalization;
using System.IO;
using HiddenHarbours.Core;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    public partial class WharfBuildingPass2PlatePlayTests
    {
        // Opt-in stations file beside the output folder. Each row gives region, name,
        // hour, tide, X, Y, view height, pixel width and height, and optional probe.
        [UnityTest, Timeout(1200000)] public IEnumerator ShoreSurveyIsland() => ShoreSurvey(StPeters);
        [UnityTest, Timeout(1200000)] public IEnumerator ShoreSurveyCreek() => ShoreSurvey("NineMileCreek");

        IEnumerator ShoreSurvey(string region)
        {
            string folder = System.Environment.GetEnvironmentVariable("HH_SHORE_SURVEY");
            if (string.IsNullOrEmpty(folder) || !File.Exists(folder + ".txt"))
                Assert.Ignore("Set HH_SHORE_SURVEY to a plate folder with an adjacent .txt station list.");
            Directory.CreateDirectory(folder);
            RequireAGraphicsDevice();
            if (region == StPeters)
            {
                yield return LoadRegion(region);
                EnsureTheFollow();
            }
            else
            {
                _introOnEntry = GameServices.OpeningCinematicRunning;
                _loadedAny = true;
                LogAssert.ignoreFailingMessages = true;
                yield return HiddenHarbours.Tests.Support.SceneSettle.Load(region, UnityEngine.SceneManagement.LoadSceneMode.Single);
                for (int i = 0; i < 12; i++) yield return null;
                _cam = Camera.main;
                Assert.NotNull(_cam);
                _follow = _cam.GetComponent<CameraFollow>();
                Assert.NotNull(_follow);
            }
            HoldTheMood();
            var held = GameServices.Environment;
            float hour = -1, tide = float.NaN;
            int count = 0;
            try
            {
                foreach (string line in File.ReadAllLines(folder + ".txt"))
                {
                    string[] row = line.Split(' ');
                    if (row[0] != region) continue;
                    float Number(int i) => float.Parse(row[i], CultureInfo.InvariantCulture);
                    if (hour != Number(2))
                    {
                        GameServices.Environment = held;
                        hour = Number(2);
                        yield return PinTheHour(hour, ClearRunSeconds);
                        tide = float.NaN;
                    }
                    if (tide != Number(3))
                    {
                        tide = Number(3);
                        yield return LandingPropsTide(held, tide);
                    }
                    _follow.enabled = false;
                    foreach (var c in _cam.GetComponents<Behaviour>())
                        if (c.GetType().Name == "PixelPerfectCamera") c.enabled = false;
                    int w = int.Parse(row[7]), h = int.Parse(row[8]);
                    if (_rt == null || _w != w || _h != h)
                    {
                        _cam.targetTexture = null;
                        if (_rt != null) { _rt.Release(); Object.DestroyImmediate(_rt); }
                        _w = w;
                        _h = h;
                        _rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGBHalf);
                        _rt.Create();
                    }
                    _cam.targetTexture = _rt;
                    _cam.transform.position = new Vector3(Number(4), Number(5), _cam.transform.position.z);
                    _cam.orthographicSize = Number(6) / 2;
                    _cam.aspect = (float)w / h;
                    yield return ShadersReady();
                    for (int i = 0; i < 3; i++) yield return null;

                    void Save(string suffix)
                    {
                        var image = new Texture2D(w, h, TextureFormat.RGBA32, false);
                        try
                        {
                            image.LoadRawTextureData(Capture());
                            image.Apply();
                            File.WriteAllBytes(Path.Combine(folder, row[1] + suffix + ".png"), image.EncodeToPNG());
                        }
                        finally { Object.DestroyImmediate(image); }
                    }
                    Save("");
                    count++;
                    if (row.Length > 9 && row[9] == "probe")
                    {
                        var block = new MaterialPropertyBlock();
                        foreach (var r in Resources.FindObjectsOfTypeAll<MeshRenderer>())
                        {
                            if (r.name != "TerrainSplatQuad" || !r.gameObject.scene.isLoaded) continue;
                            r.GetPropertyBlock(block);
                            if (block.GetFloat("_ShoreLoaded") < .5f) continue;
                            var steps = block.GetVector("_ShoreSteps0123");
                            try
                            {
                                foreach (int k in new[] { 2, 3 })
                                {
                                    var changed = steps;
                                    changed[k] = -1;
                                    block.SetVector("_ShoreSteps0123", changed);
                                    r.SetPropertyBlock(block);
                                    Save(k == 2 ? "-no-wrack" : "-no-weed");
                                }
                            }
                            finally
                            {
                                block.SetVector("_ShoreSteps0123", steps);
                                r.SetPropertyBlock(block);
                            }
                        }
                        Assert.IsTrue(File.Exists(Path.Combine(folder, row[1] + "-no-weed.png")));
                    }
                    if (row.Length > 9 && row[9] == "time")
                    {
                        for (int i = 0; i < 24; i++) yield return null;
                        var frames = new double[120];
                        double last = Time.realtimeSinceStartupAsDouble;
                        for (int i = 0; i < frames.Length; i++)
                        {
                            yield return null;
                            double now = Time.realtimeSinceStartupAsDouble;
                            frames[i] = (now - last) * 1000;
                            last = now;
                        }
                        File.WriteAllLines(Path.Combine(folder, "ms.txt"),
                            System.Array.ConvertAll(frames, x => x.ToString(CultureInfo.InvariantCulture)));
                    }
                }
                Assert.Positive(count);
            }
            finally
            {
                GameServices.Environment = held;
                LandingPropsReleaseCamera();
            }
        }
    }
}
#endif

