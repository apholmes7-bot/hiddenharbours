using System.Collections;
using System.IO;
using System.Linq;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    public partial class WharfBuildingPass2PlatePlayTests
    {
#if UNITY_EDITOR
        static string LandingFittingsPlacedPlates => Path.GetFullPath("Evidence~/stp-finish/plates");

        void LandingFittingsPlacedSave(string name)
        {
            Directory.CreateDirectory(LandingFittingsPlacedPlates);
            var texture = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
            try { texture.LoadRawTextureData(Capture()); texture.Apply(); File.WriteAllBytes(Path.Combine(LandingFittingsPlacedPlates, name + ".png"), texture.EncodeToPNG()); }
            finally { Object.DestroyImmediate(texture); }
        }

        /// <summary>The landing's coiled line and its two tyres as the scene now stands them: high water and low water by
        /// day, and one night, each wide on the landing's east half and close on each piece; then the tavern's front at
        /// night as this tree draws it. Plates for a person to judge; the asserts only prove the pieces are there.</summary>
        [UnityTest]
        public IEnumerator StPeters_LandingFittings_Placed_AtHighLowAndNight_AndTheTavernFrontAtNight()
        {
            RequireAGraphicsDevice(); yield return LoadRegion(StPeters); EnsureTheFollow(); HoldTheMood();
            var held = GameServices.Environment;
            Directory.CreateDirectory(LandingFittingsPlacedPlates);
            string numbers = Path.Combine(LandingFittingsPlacedPlates, "numbers.txt"); File.WriteAllText(numbers, "");
            string[] ids = { "prop.stp_landing_tyre_west", "prop.stp_landing_tyre_east", "prop.stp_landing_rope" };
            var pieces = ids.Select(id => GameObject.Find(id)).ToArray();
            for (int i = 0; i < ids.Length; i++)
            {
                Assert.IsNotNull(pieces[i], ids[i]);
                var r = pieces[i].GetComponent<SpriteRenderer>();
                File.AppendAllText(numbers, $"{ids[i]} pos={pieces[i].transform.position:R} sprite={r.sprite.name} order={r.sortingOrder} bounds={r.bounds}\n");
            }
            try
            {
                foreach (var state in new[]
                {
                    new { Id = "day-high-water", Hour = 14 + 31f / 60, Tide = 2.18f },
                    new { Id = "day-low-water", Hour = 12f, Tide = -2.15f },
                    new { Id = "night-mid-tide", Hour = 22.5f, Tide = 0.6f },
                })
                {
                    yield return PinTheHour(state.Hour, ClearRunSeconds); yield return LandingPropsTide(held, state.Tide); yield return ShadersReady();
                    // Wide: the landing's east half, from the west tyre past the head, down to spring low's water.
                    LandingPropsCamera(new Vector2(206f, 1.2f), 11f); yield return null; LandingFittingsPlacedSave("landing-" + state.Id + "-wide");
                    for (int i = 0; i < ids.Length; i++)
                    {
                        Vector3 at = pieces[i].transform.position;
                        LandingPropsCamera(new Vector2(at.x, at.y - (i < 2 ? 0.6f : 0f)), 4f); yield return null;
                        LandingFittingsPlacedSave("landing-" + state.Id + "-" + ids[i].Replace("prop.stp_landing_", ""));
                    }
                    File.AppendAllText(numbers, $"{state.Id} hour={GameServices.Clock.HourOfDay:R} tide={state.Tide:R} sea={Shader.GetGlobalVector("_HHSeaLevelWorld").x:R}\n");
                }

                // The tavern's front at 21:00, as this tree lights it.
                var lamps = Object.FindObjectsByType<HiddenHarbours.World.TavernLamps>(FindObjectsSortMode.None);
                Assert.AreEqual(1, lamps.Length, "one tavern in St Peters");
                Bounds shell = lamps[0].Shell != null ? lamps[0].Shell.bounds : new Bounds(lamps[0].transform.position, Vector3.one * 10);
                yield return PinTheHour(21f, ClearRunSeconds); yield return LandingPropsTide(held, 0f); yield return ShadersReady();
                for (int n = 0; n < 10; n++) yield return null;
                LandingPropsCamera(new Vector2(shell.center.x, shell.center.y - 1f), Mathf.Max(shell.size.y + 4f, (shell.size.x + 4f) / (24.89f / 14))); yield return null;
                LandingFittingsPlacedSave("tavern-front-2100");
                File.AppendAllText(numbers, $"tavern shell={shell} lit={lamps[0].Lit} flatLit={lamps[0].FlatLit} hour={GameServices.Clock.HourOfDay:R}\n");
                Assert.IsTrue(lamps[0].Lit, "the tavern's lamps are lit at 21:00");
            }
            finally { GameServices.Environment = held; LandingPropsReleaseCamera(); }
        }
#endif
    }
}
