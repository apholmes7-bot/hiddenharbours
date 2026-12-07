using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    public partial class WharfBuildingPass2PlatePlayTests
    {
#if UNITY_EDITOR
        /// <summary>
        /// The cliff foot at low, falling, mean and high water, at fixed cameras, so the line where the sea meets the
        /// rock can be checked against the tide. Three St Peters stretches: the south cliff foot the shore-growth plates
        /// framed (B), the south-west one (A), and the toe where the ground in front of the wall stands highest above
        /// the wall's own toe height. Each at the game's normal camera and a 3x crop on the nearest toe. A numbers file
        /// lists, for every toe station in view, the wall's toe height against the ground the sea actually reads there.
        /// <c>HH_PLATE_TAG</c> names the run (before / after). Evidence only: it needs a GPU.
        /// </summary>
        [UnityTest] public IEnumerator StPeters_CliffFootWaterline_AtFourTides()
        {
            RequireAGraphicsDevice(); yield return LoadRegion(StPeters); EnsureTheFollow(); HoldTheMood();
            var stretches = new List<KeyValuePair<string, Vector2>>
            {
                new KeyValuePair<string, Vector2>("B-south", new Vector2(80.09375f, -78.796875f)),
                new KeyValuePair<string, Vector2>("A-southwest", new Vector2(-31.75f, -48.34375f)),
            };
            yield return CliffFootWaterlinePlates("stp", stretches, StPetersShoreTides);
        }

        /// <summary>The same check at Nine Mile Creek: the two toes where the ground in front stands highest.</summary>
        [UnityTest] public IEnumerator NineMileCreek_CliffFootWaterline_AtFourTides()
        {
            RequireAGraphicsDevice();
            // The creek does not settle a persistent play camera of its own when loaded alone (LoadRegion asserts
            // one), so it is loaded the way the day-hours sheets load it: the scene, then the services it took down
            // put back, and the region's own follow camera borrowed. The shell stays at the title: nothing saves.
            var clockBefore = GameServices.Clock; var configBefore = GameServices.Config;
            var envBefore = GameServices.Environment; var walletBefore = GameServices.Wallet;
            LogAssert.ignoreFailingMessages = true;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load("NineMileCreek", UnityEngine.SceneManagement.LoadSceneMode.Single);
            for (int i = 0; i < 30; i++) yield return null;
            if (GameServices.Clock == null) GameServices.Clock = clockBefore;
            if (GameServices.Config == null) GameServices.Config = configBefore;
            if (GameServices.Environment == null) GameServices.Environment = envBefore;
            if (GameServices.Wallet == null) GameServices.Wallet = walletBefore;
            _follow = Object.FindAnyObjectByType<HiddenHarbours.App.CameraFollow>();
            if (_follow == null) Assert.Ignore("SKIPPED: Nine Mile Creek has no CameraFollow to shoot through.");
            _cam = _follow.GetComponent<Camera>();
            HoldTheMood();
            yield return CliffFootWaterlinePlates("nmc", new List<KeyValuePair<string, Vector2>>(), StPetersShoreTides);
        }

        static readonly float[] StPetersShoreTides = { -2.2f, -1.2f, 0f, 2.2f };

        IEnumerator CliffFootWaterlinePlates(string region, List<KeyValuePair<string, Vector2>> stretches, float[] tides)
        {
            string tag = System.Environment.GetEnvironmentVariable("HH_PLATE_TAG");
            if (string.IsNullOrEmpty(tag)) tag = "now";
            string folder = Path.GetFullPath("Evidence~/cliff-foot-waterline/plates"); Directory.CreateDirectory(folder);
            string numbers = Path.Combine(folder, $"{tag}-{region}-numbers.txt"); File.WriteAllText(numbers, "");
            var held = GameServices.Environment;
            var terrain = GameServices.TidalTerrain;
            Assert.IsNotNull(terrain, "no tidal terrain published");

            // Every toe station in the region: plan toe, drawn toe, the wall's toe height, the ground the sea reads.
            var stations = new List<(string wall, Vector2 plan, Vector2 drawn, float toe, float ground)>();
            foreach (var w in Object.FindObjectsByType<CliffWallSurface>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var plan = w.ToePlan; var toes = w.ToeElevations; var drawn = w.DrawnToe();
                for (int i = 0; i < plan.Count && i < toes.Count && i < drawn.Length; i++)
                    stations.Add((w.name, plan[i], drawn[i], toes[i], terrain.ElevationAt(plan[i])));
            }
            File.AppendAllText(numbers, $"tag={tag} region={region} walls stations={stations.Count}\n");
            Assert.Greater(stations.Count, 0, "no cliff wall stations in the region");

            // Add the toes where the ground in front stands highest above the wall's toe (away from the named ones).
            foreach (var s in stations.OrderByDescending(s => s.ground - s.toe))
            {
                if (stretches.Count >= (region == "stp" ? 3 : 2)) break;
                if (stretches.Any(o => Vector2.Distance(o.Value, s.drawn) < 30f)) continue;
                stretches.Add(new KeyValuePair<string, Vector2>($"{(char)('C' + stretches.Count - 2 + (region == "stp" ? 0 : 2))}-highground", s.drawn));
            }

            void Save(string name)
            {
                var image = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
                try { image.LoadRawTextureData(Capture()); image.Apply(); File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG()); }
                finally { Object.DestroyImmediate(image); }
            }

            const float normal = CameraFollowHeight;
            yield return PinTheHour(12f, ClearRunSeconds);
            foreach (var stretch in stretches)
            {
                Vector2 c = stretch.Value;
                var inView = stations.Where(s => Mathf.Abs(s.drawn.x - c.x) < normal * 0.89f && Mathf.Abs(s.drawn.y - c.y) < normal * 0.5f).ToList();
                var nearest = inView.Count > 0 ? inView.OrderBy(s => Vector2.Distance(s.drawn, c)).First().drawn : c;
                File.AppendAllText(numbers, $"{stretch.Key} centre={c:R} crop3x={nearest:R} toe stations in view={inView.Count}\n");
                foreach (var s in inView.OrderBy(s => s.drawn.x))
                    File.AppendAllText(numbers, $"  {s.wall} plan={s.plan:R} drawn={s.drawn:R} wallToe={s.toe:F2} groundAtToe={s.ground:F2} gap={s.ground - s.toe:F2} groundAtDrawnToe={terrain.ElevationAt(s.drawn):F2}\n");
                foreach (float tide in tides)
                {
                    yield return LandingPropsTide(held, tide);
                    string t = tide < 0 ? $"m{-tide:F1}" : $"p{tide:F1}";
                    yield return ShadersReady(); LandingPropsCamera(c, normal); yield return null;
                    Save($"{tag}-{region}-{stretch.Key}-1x-tide{t}");
                    yield return ShadersReady(); LandingPropsCamera(nearest, normal / 3f); yield return null;
                    Save($"{tag}-{region}-{stretch.Key}-3x-tide{t}");
                    int dry = inView.Count(s => s.ground > tide); int dryDrawn = inView.Count(s => terrain.ElevationAt(s.drawn) > tide);
                    int faceUnder = inView.Count(s => s.toe < tide);
                    File.AppendAllText(numbers, $"  tide={tide:F1} stations whose ground is dry={dry} of {inView.Count}; " +
                                                $"whose wall toe height is under the sea={faceUnder}; whose ground in front of the drawn toe is dry={dryDrawn}\n");
                }
            }
            GameServices.Environment = held; LandingPropsReleaseCamera();
        }

        /// <summary>The game's normal camera: <c>CameraFollow.DefaultWorldHeightMeters</c> (14 m, one texel a pixel at 448 px).</summary>
        const float CameraFollowHeight = HiddenHarbours.App.CameraFollow.DefaultWorldHeightMeters;
#endif
    }
}
