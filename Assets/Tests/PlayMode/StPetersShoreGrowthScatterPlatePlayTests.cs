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
        /// fixed cameras, so runs before and after a change give pictures at the same framing. Two cliff-foot stretches
        /// at the game's normal camera (14 m tall, one texel a screen pixel) and a 3x zoom of the tide line, on a falling
        /// tide, a rising tide (-0.6 m), a tide past mean (+0.8 m) and low water. Each frame is taken three times: with
        /// the growth, with its root hidden (the scene without the layer) and with only its barnacles hidden.
        /// <c>HH_PLATE_TAG</c> names the run. Evidence only: it needs a GPU.
        /// </summary>
        [UnityTest] public IEnumerator StPeters_ShoreGrowthScatter_AtFixedCameras()
        {
            RequireAGraphicsDevice(); yield return LoadRegion(StPeters); EnsureTheFollow(); HoldTheMood();
            string tag = System.Environment.GetEnvironmentVariable("HH_PLATE_TAG");
            if (string.IsNullOrEmpty(tag)) tag = "now";
            string folder = Path.GetFullPath("Evidence~/shore-growth-scatter/barnacle-rework/plates"); Directory.CreateDirectory(folder);
            string numbers = Path.Combine(folder, tag + "-numbers.txt"); File.WriteAllText(numbers, "");
            var held = GameServices.Environment;

            var sites = StPetersLayerRefresh.PlanShoreGrowth(StPetersLayerRefresh.LoadShoreGrowthInputs());
            Assert.Greater(sites.Count, 0);
            var root = GameObject.Find(StPetersLayerRefresh.ShoreGrowthRootName);
            File.AppendAllText(numbers, $"tag={tag} scene holds {StPetersLayerRefresh.ShoreGrowthRootName}: " +
                                        $"{(root != null ? root.transform.childCount + " pieces" : "no")}; plan {sites.Count}\n");

            // Fixed cameras, so plates taken before and after a change to the plan frame the same ground: the south-west
            // stretch (A), the east cliff foot (B) and the tide line inside B (Z, a 3x zoom). They are where the first
            // applied plan was densest.
            const float normal = CameraFollowHeight;
            Vector2 a = new Vector2(-31.75f, -48.34375f), b = new Vector2(80.09375f, -78.796875f), z = new Vector2(83.625f, -78.96875f);
            const float falling = -1.2f;   // a falling tide: barnacles bared, rockweed at the water's edge, mussels under
            const float rising = -0.6f;    // a rising tide: the weed under, the upper barnacles still bared
            const float highish = 0.8f;    // a tide past mean: the toe's growth under

            var shots = new[]
            {
                new { Name = "B-normal-falling", Centre = b, Height = normal,      Level = falling },
                new { Name = "Z-3x-falling",     Centre = z, Height = normal / 3f, Level = falling },
                new { Name = "A-normal-falling", Centre = a, Height = normal,      Level = falling },
                new { Name = "B-normal-rising",  Centre = b, Height = normal,      Level = rising },
                new { Name = "Z-3x-rising",      Centre = z, Height = normal / 3f, Level = rising },
                new { Name = "B-normal-highish", Centre = b, Height = normal,      Level = highish },
                new { Name = "Z-3x-highish",     Centre = z, Height = normal / 3f, Level = highish },
                new { Name = "B-normal-low",     Centre = b, Height = normal,      Level = StPetersShorePlants.LowWaterElevation },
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
                // The same frame with the growth root hidden: the scene as it stands without the layer.
                if (root != null)
                {
                    root.SetActive(false); yield return null;
                    Save("bare-" + shot.Name);
                    root.SetActive(true); yield return null;
                    // And with only the barnacles hidden: the layer as it would stand without them.
                    var barnacles = root.transform.Cast<Transform>().Where(c => c.name.Contains("_barnacle_")).ToList();
                    foreach (var c in barnacles) c.gameObject.SetActive(false);
                    yield return null;
                    Save("nobarnacles-" + shot.Name);
                    foreach (var c in barnacles) c.gameObject.SetActive(true);
                    yield return null;
                }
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
