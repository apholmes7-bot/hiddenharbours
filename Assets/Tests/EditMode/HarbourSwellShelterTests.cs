using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// A harbour shelters the swell (director, 2026-12-20): inside its authored bounds only
    /// <see cref="SwellShelterSettings.HarbourSwellShare"/> of the swell arrives, rising to the open sea over
    /// the harbour's own feather. The water shaders and every hull read the same number, and so does the
    /// canned rock. Locked here: open water is untouched bit for bit, the berths get exactly their share,
    /// and a boat crossing the mouth meets a ramp, never a step.
    /// </summary>
    public class HarbourSwellShelterTests
    {
        const string RegionsFolder = "Assets/_Project/Data/Regions";
        const string StPetersPath = RegionsFolder + "/StPeters.asset";
        const string NineMileCreekPath = RegionsFolder + "/NineMileCreek.asset";
        const string MoniquePath = "Assets/_Project/Data/Traps/StpLandryMoniquePotDay.asset";
        const string NmcDaysFolder = "Assets/_Project/Data/Traps";

        /// <summary>Where the player lies alongside at St Peters (abreast of his ladder on the extension, the
        /// builder's own dock zone) and where the island dory launches from the slip: both inside the harbour.</summary>
        static Vector2[] PlayerBerths => new[] { (Vector2)StPetersBuilder.DockZonePos, new Vector2(234.35f, 7.502202f) };

        static RegionDef Region(string path)
        {
            var region = AssetDatabase.LoadAssetAtPath<RegionDef>(path);
            Assert.IsNotNull(region, path);
            return region;
        }

        static IEnumerable<RegionDef> AllRegions()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:RegionDef", new[] { RegionsFolder }))
            {
                var region = AssetDatabase.LoadAssetAtPath<RegionDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (region != null) yield return region;
            }
        }

        /// <summary>The glass-basin rule exactly as it shipped before the harbour kept a share.</summary>
        static float Legacy(Vector2 p, in SwellShelterSettings s)
            => SwellShelterSettings.BasinTransmission(p, s.Harbour, s.FeatherMeters)
             * SwellShelterSettings.BasinTransmission(p, s.Cove, s.FeatherMeters);

        static float OutsideBy(Vector2 p, Vector4 bounds)
            => Mathf.Max(Mathf.Abs(p.x - bounds.x) - bounds.z, Mathf.Abs(p.y - bounds.y) - bounds.w);

        static bool Authored(Vector4 bounds) => bounds.z > 0f && bounds.w > 0f;

        [Test]
        public void OpenWater_IsUnchanged_BitForBit()
        {
            // A region with no basins, and a glass basin with no share: the old numbers exactly, everywhere.
            var glass = new SwellShelterSettings
            {
                Harbour = new Vector4(10f, -5f, 25f, 16f), Cove = new Vector4(-80f, 40f, 12f, 9f), FeatherMeters = 8f,
            };
            for (float x = -160f; x <= 160f; x += 1.37f)
                for (float y = -120f; y <= 120f; y += 1.37f)
                {
                    var p = new Vector2(x, y);
                    Assert.AreEqual(1f, default(SwellShelterSettings).TransmissionAt(p), $"no basins at {p}");
                    Assert.AreEqual(1f, default(SwellShelterSettings).HarbourTransmissionAt(p), $"no harbour at {p}");
                    Assert.AreEqual(Legacy(p, glass), glass.TransmissionAt(p), $"a glass basin with no share at {p}");
                }

            // Every region as authored: past its harbour's and cove's feathers the swell is the open sea's, exactly 1.
            int regions = 0, open = 0;
            foreach (RegionDef region in AllRegions())
            {
                regions++;
                SwellShelterSettings s = region.SwellShelter;
                for (float x = -400f; x <= 400f; x += 2.5f)
                    for (float y = -300f; y <= 300f; y += 2.5f)
                    {
                        var p = new Vector2(x, y);
                        bool pastHarbour = !Authored(s.Harbour) || OutsideBy(p, s.Harbour) >= s.HarbourFeather;
                        bool pastCove = !Authored(s.Cove) || OutsideBy(p, s.Cove) >= s.FeatherMeters;
                        if (!pastHarbour || !pastCove) continue;
                        open++;
                        Assert.AreEqual(1f, s.TransmissionAt(p), $"{region.Id}: open water at {p} must get all the swell");
                        Assert.AreEqual(1f, s.HarbourTransmissionAt(p), $"{region.Id}: open water at {p} must keep all its rock");
                    }
            }
            Assert.That(regions, Is.GreaterThanOrEqualTo(5), "the region assets were not found");
            Assert.That(open, Is.GreaterThan(10000), "too few open-water points sampled");
        }

        [Test]
        public void TheBerths_GetTheirHarboursShare_AndOnlyThat()
        {
            SwellShelterSettings stp = Region(StPetersPath).SwellShelter;
            Assert.That(stp.HarbourSwellShare, Is.InRange(0.15f, 0.4f), "St Peters keeps a share of the swell, not glass and not open");
            Assert.That(stp.HarbourFeather, Is.GreaterThanOrEqualTo(30f), "St Peters' mouth ramps over a boat's crossing, not a step");

            var monique = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(MoniquePath);
            Assert.IsNotNull(monique, MoniquePath);
            var inside = new List<Vector2>(PlayerBerths) { monique.BerthPosition, monique.MooringPosition };
            foreach (Vector2 p in inside)
            {
                Assert.AreEqual(stp.HarbourSwellShare, stp.HarbourTransmissionAt(p), 1e-6f, $"St Peters at {p}");
                Assert.AreEqual(stp.HarbourSwellShare, stp.TransmissionAt(p), 1e-6f, $"St Peters at {p}: the cove must not reach here");
            }

            SwellShelterSettings nmc = Region(NineMileCreekPath).SwellShelter;
            // Nine Mile Creek's creek harbour stays glass: its berths already lie in the land's swell shadow, and
            // its glass basin is locked by WaveSwellHullTests. Its boats lie level there, as they did.
            Assert.AreEqual(0f, nmc.HarbourSwellShare, "Nine Mile Creek's creek harbour stays glass");
            int nmcBerths = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:NpcPotDayDef", new[] { NmcDaysFolder }))
            {
                var day = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (day == null || !day.name.StartsWith("Nmc")) continue;
                nmcBerths++;
                Assert.AreEqual(nmc.HarbourSwellShare, nmc.HarbourTransmissionAt(day.BerthPosition), 1e-6f, $"{day.name} berth");
            }
            Assert.That(nmcBerths, Is.GreaterThanOrEqualTo(3), "the Nine Mile Creek pot days were not found");
        }

        [Test]
        public void CrossingTheMouth_IsARamp_NeverAStep()
        {
            SwellShelterSettings stp = Region(StPetersPath).SwellShelter;
            var monique = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(MoniquePath);
            Assert.IsNotNull(monique, MoniquePath);

            // Her run home reversed (berth out to sea), and straight out east and south from the player's berths.
            var routes = new List<Vector2[]>();
            var home = new List<Vector2> { monique.BerthPosition };
            for (int i = monique.PassageHome.Length - 1; i >= 0; i--) home.Add(monique.PassageHome[i]);
            home.Add(monique.PassageHome[0] + new Vector2(60f, -60f));
            routes.Add(home.ToArray());
            foreach (Vector2 b in PlayerBerths)
            {
                routes.Add(new[] { b, b + new Vector2(140f, 0f) });
                routes.Add(new[] { b, b + new Vector2(0f, -140f) });
                routes.Add(new[] { b, b + new Vector2(110f, -110f) });
            }

            // A smoothstep over the feather rises at most 1.5 / feather per metre, scaled by what is left to rise.
            float steepest = 1.5f * (1f - stp.HarbourSwellShare) / stp.HarbourFeather;
            const float Step = 0.05f;
            foreach (Vector2[] route in routes)
            {
                float first = stp.TransmissionAt(route[0]);
                float was = first, worst = 0f;
                for (int leg = 1; leg < route.Length; leg++)
                {
                    Vector2 a = route[leg - 1], b = route[leg];
                    int n = Mathf.CeilToInt(Vector2.Distance(a, b) / Step);
                    for (int k = 1; k <= n; k++)
                    {
                        Vector2 p = Vector2.Lerp(a, b, k / (float)n);
                        float t = stp.TransmissionAt(p);
                        float rise = Mathf.Abs(t - was) / (Vector2.Distance(a, b) / n);
                        worst = Mathf.Max(worst, rise);
                        was = t;
                    }
                }
                Assert.AreEqual(stp.HarbourSwellShare, first, 1e-6f, $"route from {route[0]} starts in the harbour");
                Assert.AreEqual(1f, was, $"route from {route[0]} ends in the open sea's full swell");
                Assert.That(worst, Is.LessThanOrEqualTo(steepest * 1.02f + 1e-4f),
                    $"route from {route[0]}: the swell rises {worst:0.0000}/m somewhere, steeper than the ramp's {steepest:0.0000}/m");
            }
        }

        [Test]
        public void TheHarbourVector_TheWaterReads_IsTheSameShareAndFeather()
        {
            SwellShelterSettings stp = Region(StPetersPath).SwellShelter;
            Vector4 v = stp.HarbourShelterVector;
            Assert.AreEqual(stp.HarbourSwellShare, v.x);
            Assert.AreEqual(stp.HarbourFeather, v.y);
            Assert.AreEqual(new Vector4(0f, 0f, 0f, 0f), new SwellShelterSettings().HarbourShelterVector,
                "an unauthored region publishes the glass-basin passthrough");

            // The shader's twin of HarbourTransmissionAt, spelled in C# from its source, agrees with Core.
            string water = System.IO.File.ReadAllText("Assets/_Project/Art/Shaders/HiddenHarboursWater.shader");
            StringAssert.Contains("float SwellHarbourTransmission(float2 p)", water);
            StringAssert.Contains("return (share <= 0.0 || open >= 1.0) ? open : share + (1.0 - share) * open;", water);
            StringAssert.Contains("float transmission = SwellHarbourTransmission(worldXY)", water);
        }
    }
}
