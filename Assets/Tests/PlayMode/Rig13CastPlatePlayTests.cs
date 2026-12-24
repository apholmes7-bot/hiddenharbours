using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    public partial class WharfBuildingPass2PlatePlayTests
    {
#if UNITY_EDITOR
        [UnityTest] public IEnumerator StPeters_Rig13CastAndWeather()
        {
            RequireAGraphicsDevice();
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            HoldTheMood();
            const string root = "Assets/_Project/Data/Characters";
            string folder = Path.GetFullPath("Evidence~/character-rig-13-cast");
            Directory.CreateDirectory(folder);
            var old = GameServices.Environment;
            var tyres = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                .Where(x => x.name == "Fitting_tyre" && x.gameObject.scene.name == StPeters)
                .OrderBy(x => x.transform.position.x).ToArray();
            Assert.GreaterOrEqual(tyres.Length, 2);
            Vector3 mid = (tyres[0].transform.position + tyres[^1].transform.position) * .5f;
            mid.y += HiddenHarbours.App.Editor.StPetersLandingLayout.StandingInset;
            var people = AssetDatabase.FindAssets("t:CharacterVisualDef", new[] { root })
                .Select(g => AssetDatabase.LoadAssetAtPath<CharacterVisualDef>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(v => v.Skin && v.WinterOutfit && v.Skin.SourceRigRevision == "13.0")
                .OrderBy(v => v.Skin.Preset, System.StringComparer.Ordinal).ToArray();
            Assert.AreEqual(41, people.Length);
            var prepare = typeof(IsoCharacterFigureRenderer).GetMethod("PrepareOutfits",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var figures = new List<IsoCharacterFigureRenderer>();
            void Clear()
            {
                foreach (var figure in figures)
                {
                    figure.LeaveAshore();
                    figure.gameObject.SetActive(false);
                }
                figures.Clear();
            }
            void Add(CharacterVisualDef v, bool previous, int index, int count, WeatherOutfit season)
            {
                string key = v.Skin.Preset;
                var skin = v.Skin;
                if (previous)
                {
                    skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>($"{root}/SkinNext/{key}_rig12.asset");
                    if (!skin) skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>($"{root}/Skin/{key}.asset");
                    if (!skin)
                    {
                        string stem = v.name.Substring(0, v.name.Length - 3);
                        var build = AssetDatabase.LoadAssetAtPath<CharacterBuildDef>($"{root}/Builds/{stem}Build.asset");
                        if (!build) build = AssetDatabase.LoadAssetAtPath<CharacterBuildDef>($"{root}/VillagerBuilds/{stem}Build.asset");
                        skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>($"{root}/Skin/{build.Preset}.asset");
                    }
                }
                var go = new GameObject("Cast " + key); _spawned.Add(go);
                go.transform.position = mid + Vector3.right * ((index - (count - 1) * .5f) * .91f);
                var sprite = go.AddComponent<SpriteRenderer>();
                sprite.sortingOrder = tyres[0].sortingOrder + 1;
                var body = go.AddComponent<IsoCharacterFigureRenderer>();
                body.Configure(skin);
                Assert.IsTrue(body.EnterAshore(sprite), skin.Id);
                if (season != WeatherOutfit.Ordinary)
                {
                    prepare.Invoke(body, new object[] { v });
                    body.Dress(season);
                    Assert.IsNotNull(body.Attire);
                }
                body.SetAshoreYaw(180);
                Assert.IsTrue(body.SetPose("idle", 0));
                figures.Add(body);
            }
            IEnumerator Save(string name, float height)
            {
                LandingPropsCamera(mid + Vector3.up * .8f, height);
                yield return null; yield return null; yield return null;
                var image = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
                image.LoadRawTextureData(Capture()); image.Apply();
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
                Object.DestroyImmediate(image);
            }
            try
            {
                yield return LandingPropsTide(old, 1f);
                yield return PinTheHour(12f, ClearRunSeconds);
                yield return ShadersReady();
                if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-castActivities") >= 0)
                {
                    var moments = new[] { ("basil", "idle", "lookSea"), ("hubert", "barWipe", "warmHands"),
                        ("marguerite_leblanc", "place", "turnSign"), ("lucie_landry", "idle", "idleBounce"),
                        ("dougie_macneil", "idle", "idleCap") };
                    for (int i = 0; i < moments.Length; i++)
                    {
                        var m = moments[i];
                        var visual = people.Single(v => v.Skin.Preset == m.Item1);
                        for (int side = 0; side < 2; side++)
                        {
                            Add(visual, side == 0, 2*i+side, moments.Length*2, WeatherOutfit.Ordinary);
                            figures[^1].SetAshoreYaw(135);
                        }
                    }
                    for (int k = 1; k <= 3; k++)
                    {
                        for (int i = 0; i < figures.Count; i++)
                        {
                            var m = moments[i/2];
                            string state = i%2 == 0 ? m.Item2 : m.Item3;
                            var skin = people.Single(v => v.Skin.Preset == m.Item1).Skin;
                            Assert.IsTrue(skin.TryGetClip(state, out var clip), state);
                            Assert.IsTrue(figures[i].SetPose(state, k * clip.FrameCount / 4), state);
                        }
                        yield return Save("work-" + k, 5.6f);
                    }
                    yield break;
                }
                File.WriteAllLines(Path.Combine(folder, "order.txt"), people.Select(v => v.Skin.Preset));
                for (int i = 0; i < people.Length; i += 6)
                {
                    int n = System.Math.Min(6, people.Length - i);
                    for (int j = 0; j < n; ++j)
                    {
                        Add(people[i + j], true, 2*j, 2*n, WeatherOutfit.Ordinary);
                        Add(people[i + j], false, 2*j+1, 2*n, WeatherOutfit.Ordinary);
                    }
                    yield return Save($"cast-{i:D2}", 6.5f);
                    Clear();
                }
                string[] creek = { "hector_bernard", "wendell_arsenault", "claudette_boudreau", "lionel_cormier",
                    "bernadette_pitre", "leo_arsenault", "yvette_doiron", "marie_gallant", "celeste_bernard",
                    "alma_boudreau", "ross_macdonald", "dan_peters" };
                foreach (var season in new[] { WeatherOutfit.Winter, WeatherOutfit.Rain })
                {
                    for (int i = 0; i < creek.Length; i++)
                        Add(people.Single(v => v.Skin.Preset == creek[i]), false, i, creek.Length, season);
                    yield return Save($"creek-{season}", 6.5f);
                    Clear();
                }
                foreach (bool previous in new[] { true, false })
                {
                    const int count = 22;
                    for (int i = 0; i < count; i++) Add(people[i], previous, i, count, WeatherOutfit.Ordinary);
                    yield return Save(previous ? "wharf-before" : "wharf-after", 14f);
                    var frames = new float[60];
                    for (int i = -8; i < frames.Length; i++)
                    {
                        for (int j = 0; j < figures.Count; j++) figures[j].SetPose("walk", (i+j+8)%8);
                        yield return null;
                        if (i >= 0) frames[i] = Time.unscaledDeltaTime * 1000f;
                    }
                    System.Array.Sort(frames);
                    Debug.Log($"[cast-cost] previous={previous} count={count} medianMs={frames[30]} p95Ms={frames[56]}");
                    Clear();
                }
            }
            finally { Clear(); GameServices.Environment = old; LandingPropsReleaseCamera(); }
        }
#endif
    }
}
