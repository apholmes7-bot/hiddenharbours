using System.Collections;
using System.IO;
using System.Linq;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using HiddenHarbours.App.Editor;
using HiddenHarbours.World;
#endif

namespace HiddenHarbours.Tests.PlayMode
{
    public partial class WharfBuildingPass2PlatePlayTests
    {
#if UNITY_EDITOR
        /// <summary>
        /// The cliff-foot growth scatter AS THE SCENE HOLDS IT: St Peters is loaded from its file and photographed at
        /// fixed cameras, so the same run before and after the step is applied gives a before and an after at the same
        /// framing. Two cliff-foot stretches at the game's normal camera (14 m tall, one texel a screen pixel) at low and
        /// high water, and one 3x zoom of the tide line on a falling tide. The cameras come from the plan (the densest
        /// window, and the fullest on the east side), which does not read the scene, so they do not move between the two
        /// runs. <c>HH_PLATE_TAG</c> names the run (before / after). Evidence only: it needs a GPU.
        /// </summary>
        [UnityTest] public IEnumerator StPeters_ShoreGrowthScatter_AtFixedCameras()
        {
            RequireAGraphicsDevice(); yield return LoadRegion(StPeters); EnsureTheFollow(); HoldTheMood();
            string tag = System.Environment.GetEnvironmentVariable("HH_PLATE_TAG");
            if (string.IsNullOrEmpty(tag)) tag = "now";
            string folder = Path.GetFullPath("Evidence~/shore-growth-scatter/plates"); Directory.CreateDirectory(folder);
            string numbers = Path.Combine(folder, tag + "-numbers.txt"); File.WriteAllText(numbers, "");
            var held = GameServices.Environment;

            var sites = StPetersLayerRefresh.PlanShoreGrowth(StPetersLayerRefresh.LoadShoreGrowthInputs());
            Assert.Greater(sites.Count, 0);
            var root = GameObject.Find(StPetersLayerRefresh.ShoreGrowthRootName);
            File.AppendAllText(numbers, $"tag={tag} scene holds {StPetersLayerRefresh.ShoreGrowthRootName}: " +
                                        $"{(root != null ? root.transform.childCount + " pieces" : "no")}; plan {sites.Count}\n");

            const float normal = CameraFollowHeight, halfW = 12f, halfH = 7f;
            Vector2 Densest(System.Collections.Generic.List<StPetersShoreGrowth.Site> pool) => pool.Select(s => s.At)
                .OrderByDescending(c => sites.Count(o => Mathf.Abs(o.At.x - c.x) < halfW && Mathf.Abs(o.At.y - c.y) < halfH))
                .First();
            var east = sites.Where(s => s.At.x > StPetersBuilder.IslandCenter.x).ToList();
            Vector2 a = Densest(sites), b = Densest(east.Count > 0 ? east : sites);
            // The tide line: the barnacle piece with the most growth around it in a 3x frame, where the zonation turns
            // (lowest index wins a tie).
            var barnacles = sites.Where(s => s.Kind == "barnacle").ToList();
            Vector2 z = barnacles.Count > 0
                ? barnacles.Select(s => s.At).OrderByDescending(c => sites.Count(o => Mathf.Abs(o.At.x - c.x) < 2.3f && Mathf.Abs(o.At.y - c.y) < 1.3f)).First()
                : a;
            const float falling = -1.2f;   // a falling tide: barnacles bared, rockweed at the water's edge, mussels under

            var shots = new[]
            {
                new { Name = "A-normal-low",  Centre = a, Height = normal,      Level = StPetersShorePlants.LowWaterElevation },
                new { Name = "A-normal-high", Centre = a, Height = normal,      Level = StPetersShorePlants.HighWaterElevation },
                new { Name = "B-normal-low",  Centre = b, Height = normal,      Level = StPetersShorePlants.LowWaterElevation },
                new { Name = "B-normal-high", Centre = b, Height = normal,      Level = StPetersShorePlants.HighWaterElevation },
                new { Name = "Z-3x-falling",  Centre = z, Height = normal / 3f, Level = falling },
            };

            void Save(string name)
            {
                var image = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
                try { image.LoadRawTextureData(Capture()); image.Apply(); File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG()); }
                finally { Object.DestroyImmediate(image); }
            }

            yield return PinTheHour(12f, ClearRunSeconds);
            foreach (var shot in shots)
            {
                yield return LandingPropsTide(held, shot.Level);
                yield return ShadersReady(); LandingPropsCamera(shot.Centre, shot.Height); yield return null;
                Save(tag + "-" + shot.Name);
                var inView = sites.Where(s => Mathf.Abs(s.At.x - shot.Centre.x) < shot.Height * 0.89f + 1f &&
                                              Mathf.Abs(s.At.y - shot.Centre.y) < shot.Height * 0.5f + 1f).ToList();
                File.AppendAllText(numbers, $"{tag}-{shot.Name} centre={shot.Centre:R} height={shot.Height:R} tide={shot.Level:R} " +
                                            $"planned in view={inView.Count} under water={inView.Count(s => s.Elevation < shot.Level)} " +
                                            $"by kind: {string.Join(", ", inView.GroupBy(s => s.Kind).OrderBy(g => g.Key).Select(g => g.Key + " " + g.Count()))}\n");
            }
            GameServices.Environment = held; LandingPropsReleaseCamera();
        }

        /// <summary>The game's normal camera: <c>CameraFollow.DefaultWorldHeightMeters</c> (14 m, one texel a pixel at 448 px).</summary>
        const float CameraFollowHeight = HiddenHarbours.App.CameraFollow.DefaultWorldHeightMeters;
#endif
    }
}
