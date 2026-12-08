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
using UnityEditor;
#endif

namespace HiddenHarbours.Tests.PlayMode
{
    public partial class WharfBuildingPass2PlatePlayTests
    {
#if UNITY_EDITOR
        /// <summary>
        /// The cliff-foot growth as the dry run plans it, stood IN MEMORY over a stretch of St Peters' cliff foot (the
        /// scene file is never written) and photographed at noon at low water, mean level and high water, with a plate
        /// of the same stretch bare for comparison. Art proof only: no placement or production consumer changes.
        /// </summary>
        [UnityTest] public IEnumerator StPeters_ShoreGrowth_CliffFootAtLowMeanAndHighWater()
        {
            RequireAGraphicsDevice(); yield return LoadRegion(StPeters); EnsureTheFollow(); HoldTheMood();
            string folder = Path.GetFullPath("Evidence~/shore-growth/plates"); Directory.CreateDirectory(folder);
            string numbers = Path.Combine(folder, "numbers.txt"); File.WriteAllText(numbers, "");
            var held = GameServices.Environment;

            var inputs = StPetersLayerRefresh.LoadShoreGrowthInputs();
            var sites = StPetersLayerRefresh.PlanShoreGrowth(inputs);
            Assert.Greater(sites.Count, 0);
            var defs = inputs.Pieces.ToDictionary(d => d.Id);
            const float viewHeight = 8f, halfW = 7f, halfH = 4f;
            // Two stretches: the window holding the most planned pieces anywhere, and the fullest window on the island's
            // east side, where most of the pieces lie (lowest index wins a tie).
            Vector2 Densest(System.Collections.Generic.List<StPetersShoreGrowth.Site> pool) => pool.Select(s => s.At)
                .OrderByDescending(c => sites.Count(o => Mathf.Abs(o.At.x - c.x) < halfW && Mathf.Abs(o.At.y - c.y) < halfH))
                .First();
            var east = sites.Where(s => s.At.x > StPetersBuilder.IslandCenter.x).ToList();
            var stretches = new[] { new { Name = "densest", Centre = Densest(sites) },
                                    new { Name = "east", Centre = Densest(east.Count > 0 ? east : sites) } };

            void Save(string name)
            {
                var image = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
                try { image.LoadRawTextureData(Capture()); image.Apply(); File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG()); }
                finally { Object.DestroyImmediate(image); }
            }

            yield return PinTheHour(12f, ClearRunSeconds);
            foreach (var stretch in stretches)
            {
                var centre = stretch.Centre;
                var inView = sites.Where(s => Mathf.Abs(s.At.x - centre.x) < halfW + 1 && Mathf.Abs(s.At.y - centre.y) < halfH + 1).ToList();
                File.AppendAllText(numbers, $"{stretch.Name} centre={centre:R} viewHeight={viewHeight} pieces in view={inView.Count} of {sites.Count} planned\n");
                var stood = new GameObject("ShoreGrowthPlate_InMemory");   // destroyed in the finally below
                stood.SetActive(false);
                foreach (var s in inView)
                {
                    var go = new GameObject(s.Name); go.transform.SetParent(stood.transform, false);
                    go.transform.position = new Vector3(s.At.x, s.At.y, 0f);
                    var r = go.AddComponent<SpriteRenderer>();
                    r.sprite = defs[s.PieceId].Sprite; r.flipX = s.FlipX; r.sortingOrder = SortingBands.UnderHulls;
                    File.AppendAllText(numbers, $"  {s.Name} at={s.At:R} ground={s.Elevation:R} piece={s.PieceId} mirrored={s.FlipX}\n");
                }
                try
                {
                    foreach (var tide in new[] { new { Name = "low", Level = StPetersShorePlants.LowWaterElevation },
                                                 new { Name = "mean", Level = 0f },
                                                 new { Name = "high", Level = StPetersShorePlants.HighWaterElevation } })
                    {
                        yield return LandingPropsTide(held, tide.Level);
                        foreach (bool withGrowth in tide.Name == "low" ? new[] { false, true } : new[] { true })
                        {
                            stood.SetActive(withGrowth);
                            yield return ShadersReady(); LandingPropsCamera(centre, viewHeight); yield return null;
                            string name = $"{stretch.Name}-noon-{tide.Name}-{(withGrowth ? "growth" : "bare")}";
                            Save(name);
                            int wet = inView.Count(s => s.Elevation < tide.Level);
                            File.AppendAllText(numbers, $"{name} hour={GameServices.Clock.HourOfDay:R} tide={tide.Level:R} pieces under water={wet} of {inView.Count}\n");
                        }
                    }
                }
                finally
                {
                    Object.DestroyImmediate(stood);
                }
            }
            GameServices.Environment = held; LandingPropsReleaseCamera();
        }
#endif
    }
}
