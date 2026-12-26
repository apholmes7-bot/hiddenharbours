using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// <b>A boat's lamps light the boat around them</b> (owner, 2026-12-15). The data half: the shipped glow
    /// look exists in Resources, gives every navigation lamp and the searchlight a short reach and a strength
    /// (and the cabin none: its windows are its own glow), cuts the light into flat bands, and the C# lamp cap
    /// is the shader's array size, so no lamp handed over is one the overlay cannot read.
    /// </summary>
    public class BoatLampGlowTests
    {
        [Test]
        public void TheGlowLook_IsShipped_AndLightsEveryLampThatBurnsOutside()
        {
            var look = Resources.Load<BoatLampGlowLook>(BoatLampGlowLook.ResourcePath);
            Assert.IsNotNull(look, "Resources/BoatLampGlowLook.asset is missing");
            Assert.IsTrue(look.Enabled);
            foreach (HullLampKind k in new[] { HullLampKind.PortSidelight, HullLampKind.StarboardSidelight,
                                               HullLampKind.SternLight, HullLampKind.Masthead, HullLampKind.AnchorLight,
                                               HullLampKind.RangeLight, HullLampKind.Spotlight })
            {
                BoatLampGlowLook.Glow g = look.For(k);
                Assert.Greater(g.ReachMetres, 0f, $"{k} lights nothing around it");
                Assert.LessOrEqual(g.ReachMetres, 4f, $"{k}: a glow on her, not a pool across the harbour");
                Assert.Greater(g.Strength, 0f, $"{k} has no strength");
            }
            Assert.AreEqual(0f, look.For(HullLampKind.CabinGlow).Strength, "the cabin's glow is its windows");
            Assert.GreaterOrEqual(look.Bands, 2, "flat stepped bands, more than one");
            Assert.Greater(look.LensRadiusMetres, 0f, "a lit lens must read as self-lit");
        }

        [Test]
        public void TheLampCap_IsTheOverlayShadersArraySize()
        {
            string path = Path.Combine(Application.dataPath, "_Project/Art/Shaders/HiddenHarboursIsoFacetOverlay.shader");
            Match m = Regex.Match(File.ReadAllText(path), @"#define\s+HH_BOAT_GLOW_MAX\s+(\d+)");
            Assert.IsTrue(m.Success, "the overlay shader no longer declares HH_BOAT_GLOW_MAX");
            Assert.AreEqual(BoatLampGlowSystem.MaxLamps, int.Parse(m.Groups[1].Value));
        }

        [Test]
        public void TheWhiteLamps_ThrowAWarmSpill_TheSidelightsTheirOwnColour()
        {
            var look = Resources.Load<BoatLampGlowLook>(BoatLampGlowLook.ResourcePath);
            Assert.IsNotNull(look);
            Color spill = look.SpillColor;
            Assert.Greater(spill.r, spill.g, "a warm spill: more red than green");
            Assert.Greater(spill.g, spill.b, "a warm spill: more green than blue");
            foreach (HullLampKind k in new[] { HullLampKind.SternLight, HullLampKind.Masthead,
                                               HullLampKind.AnchorLight, HullLampKind.Spotlight })
                Assert.AreEqual(spill, look.SpillFor(k, Color.white), $"{k} throws the warm spill");
            Assert.AreEqual(Color.red, look.SpillFor(HullLampKind.PortSidelight, Color.red));
            Assert.AreEqual(Color.green, look.SpillFor(HullLampKind.StarboardSidelight, Color.green));
        }

        [Test]
        public void TheOutermostBand_IsBarelyAboveTheDark()
        {
            var look = Resources.Load<BoatLampGlowLook>(BoatLampGlowLook.ResourcePath);
            Assert.IsNotNull(look);
            Assert.That(look.Bands, Is.InRange(3, 4), "three or four flat bands");
            float outermost = Mathf.Pow(1f / look.Bands, look.BandCurve);
            Assert.LessOrEqual(outermost, 0.15f, "the faintest band must sit just above the dark, so no disc edge shows");
            Assert.Greater(look.DeckLightAftStretch, 1f, "a deck light's pool is longer aft than wide");
            Assert.Less(look.SearchlightConeDegrees, 180f, "the searchlight lights only ahead of its lens");
        }

        [Test]
        public void TheOverlay_AddsTheLight_ItDoesNotMultiplyIt()
        {
            string path = Path.Combine(Application.dataPath, "_Project/Art/Shaders/HiddenHarboursIsoFacetOverlay.shader");
            string text = File.ReadAllText(path);
            StringAssert.Contains("c.rgb += HHBoatGlowAdd(", text, "the lamps' light is added in the lamp's colour");
            StringAssert.DoesNotContain("HHBoatGlowFactor", text, "the old multiply came out olive on a blue-grey deck");
            StringAssert.Contains("_HHBoatGlowAim[HH_BOAT_GLOW_MAX]", text);
        }

        // A sidelight 1.6 m up her bow, outboard to +x, in the pool frame (x across, y along, z height).
        static readonly Vector3 SideLens = new Vector3(1.2f, 4f, 1.6f);

        static Vector4 ScreenedSidelight(BoatLampGlowLook look, out Vector4 lamp)
        {
            Vector3 axis = BoatLampGlowLook.ScreenAxis(HullLampKind.StarboardSidelight, SideLens, Vector3.zero);
            lamp = new Vector4(SideLens.x, SideLens.y, SideLens.z, look.For(HullLampKind.StarboardSidelight).ReachMetres);
            return new Vector4(axis.x, axis.y, axis.z, Mathf.Cos(look.ScreenHalfAngleDegrees * Mathf.Deg2Rad));
        }

        [Test]
        public void ASidelightsWash_ColoursOnlyTheHullRightRoundItsFitting()
        {
            var look = Resources.Load<BoatLampGlowLook>(BoatLampGlowLook.ResourcePath);
            Assert.IsNotNull(look);
            BoatLampGlowLook.Glow side = look.For(HullLampKind.PortSidelight);
            Assert.LessOrEqual(side.ReachMetres, 1.0f + 1e-4f, "a wash about a metre round the fitting, not a coat of paint");
            Assert.LessOrEqual(side.Strength, 0.5f + 1e-4f, "a wash, not paint");
            Vector4 aim = ScreenedSidelight(look, out Vector4 lamp);
            Assert.AreEqual(1f, aim.x, 1e-5f, "a starboard sidelight is screened outboard");

            // Her topsides just below the fitting it is bolted to (the lens stands a little proud of her): washed.
            Vector3 topsides = SideLens + new Vector3(-0.05f, 0.2f, -0.45f);
            Assert.Greater(BoatLampGlowSystem.LevelAt(topsides, new Vector3(1f, 0f, 0f), lamp, aim, look), 0f,
                           "the hull right round the fitting takes the wash");
            // The house side 0.6 m inboard and a little aft, facing outboard toward the lamp: none.
            Vector3 house = SideLens + new Vector3(-0.6f, -0.4f, 0.3f);
            Assert.AreEqual(0f, BoatLampGlowSystem.LevelAt(house, new Vector3(1f, 0f, 0f), lamp, aim, look),
                            "the house inboard of the screen takes none");
            // The other side's fitting, across her foredeck, facing this way: none (no green on the port lamp).
            Vector3 across = SideLens + new Vector3(-0.9f, 0.2f, 0f);
            Assert.AreEqual(0f, BoatLampGlowSystem.LevelAt(across, new Vector3(1f, 0f, 0f), lamp, aim, look),
                            "the far fitting across the deck takes none");
            // Her topsides further off than the reach: none.
            Vector3 far = SideLens + new Vector3(0.2f, -1.1f, -0.4f);
            Assert.AreEqual(0f, BoatLampGlowSystem.LevelAt(far, new Vector3(1f, 0f, 0f), lamp, aim, look),
                            "nothing past the wash's reach");
        }

        [Test]
        public void AWindowsLight_LeavesTheGlass_AndTheWallItIsSetInTakesNone()
        {
            var look = Resources.Load<BoatLampGlowLook>(BoatLampGlowLook.ResourcePath);
            Assert.IsNotNull(look);
            Assert.IsTrue(look.ThrowsWindowLight, "the shipped glow throws a lit cabin's window light onto her deck");
            Assert.Less(look.WindowSpillHalfAngleDegrees, 90f, "only out of the glass");
            var glass = new Vector3(1f, 0f, 2f);
            var lamp = new Vector4(glass.x, glass.y, glass.z, look.WindowSpill.ReachMetres);
            var aim = new Vector4(1f, 0f, 0f, Mathf.Cos(look.WindowSpillHalfAngleDegrees * Mathf.Deg2Rad));
            Vector3 sideDeck = glass + new Vector3(0.35f, 0f, -0.55f);
            Assert.Greater(BoatLampGlowSystem.LevelAt(sideDeck, Vector3.forward, lamp, aim, look), 0f,
                           "the side deck under the window takes its light");
            Vector3 wall = glass + new Vector3(0f, 0.5f, -0.3f);
            Assert.AreEqual(0f, BoatLampGlowSystem.LevelAt(wall, new Vector3(1f, 0f, 0f), lamp, aim, look),
                            "the wall the window is set in takes none");
        }

        [Test]
        public void AFigureOnALitDeck_IsLitByTheDeckAtItsFeet()
        {
            var look = Resources.Load<BoatLampGlowLook>(BoatLampGlowLook.ResourcePath);
            Assert.IsNotNull(look);
            Assert.Greater(look.FigureMostLight, 0.5f, "somebody under a deck light is plainly lit");
            Assert.LessOrEqual(look.FigureMostLight, 1f, "and never past their own colours by day, where a white shirt burns out");

            // Held under the most, whole: the colour of the light does not turn as it is dimmed.
            var strong = new Vector3(40f, 30f, 20f);
            Vector3 held = BoatLampGlowSystem.FigureLight(strong, 0.05f, 1f);
            Assert.AreEqual(1f, held.x * 0.05f, 1e-4f);
            Assert.AreEqual(strong.y / strong.x, held.y / held.x, 1e-4f);
            var weak = new Vector3(4f, 3f, 2f);
            Assert.AreEqual(weak, BoatLampGlowSystem.FigureLight(weak, 0.05f, 1f), "a faint light is left as it is");
            string path = Path.Combine(Application.dataPath, "_Project/Art/Shaders/HiddenHarboursIsoFacetOverlay.shader");
            string text = File.ReadAllText(path);
            StringAssert.Contains("c.rgb += c.rgb * HHFigureGlow(i.worldXY, c.a);", text, "a figure is its own paint times one light");
            StringAssert.Contains("#define HH_DECK_FIGURE_MAX " + BoatLampGlowSystem.MaxFigures, text);
        }

        [Test]
        public void AnOffshoreHardtopsDeckLight_ReachesHerWorkingDeck()
        {
            var look = Resources.Load<BoatLampGlowLook>(BoatLampGlowLook.ResourcePath);
            BoatLampFittingSet set = BoatLampFittingSet.Current;
            Assert.IsNotNull(look);
            Assert.IsNotNull(set);
            float shared = look.ForWork(BoatLampFittingSet.WorkLightKind.DeckLight, out _).ReachMetres;
            foreach (string id in new[] { "hullmesh.lobster_offshore_hardtop_fundy_iso",
                                          "hullmesh.lobster_offshore_hardtop_newfoundland_iso",
                                          "hullmesh.lobster_offshore_hardtop_northumberland_iso" })
                Assert.Greater(set.WorkReachFor(id, BoatLampFittingSet.WorkLightKind.DeckLight), shared,
                               $"{id}: her deck light hangs higher over a longer deck and must reach further");
        }

        /// <summary>The dory's lantern shows whoever has her: from the middle thwart it lights the rower and the hand on
        /// her tiller two metres off, each measured at the chest (as flat deck he would sit in the dark), and it is
        /// weaker than a working boat's flood.</summary>
        [Test]
        public void TheDorysLantern_LightsHerPeopleFromTheSide_AndIsWeakerThanAFlood()
        {
            var look = Resources.Load<BoatLampGlowLook>(BoatLampGlowLook.ResourcePath);
            BoatLampFittingSet set = BoatLampFittingSet.Current;
            const string Dory = "hullmesh.dory_iso";
            BoatLampFittingSet.WorkLight w = System.Array.Find(set.WorkLights, x => x.HullId == Dory);
            float reach = set.WorkReachFor(Dory, w.Kind), strength = set.WorkStrengthFor(Dory, w.Kind);
            Assert.Greater(strength, 0f, "her own strength");
            Assert.Less(strength, look.ForWork(BoatLampFittingSet.WorkLightKind.PoleFlood, out _).Strength, "a lantern is not a flood");
            var lamp = new Vector4(w.LensMetres.x, w.LensMetres.y, w.LensMetres.z, reach);
            var round = new Vector4(0f, 0f, 0f, -2f);
            foreach (Vector3 feet in new[] { new Vector3(0f, -0.76f, 0.13f), new Vector3(-0.1f, -1.54f, 0.13f) })
            {
                float side = BoatLampGlowSystem.BesideLevelAt(feet, lamp, round, look);
                Assert.Greater(side, 0.4f, $"somebody at {feet} sits in the dark");
                Assert.Greater(side, BoatLampGlowSystem.LevelAt(feet, Vector3.forward, lamp, round, look), "no better than the boards at his feet");
            }
        }

        /// <summary>The canoe's lantern stands on her forward seat and reaches whoever has the paddle at her stern.</summary>
        [Test]
        public void TheCanoesLantern_ReachesWhoeverPaddlesHer()
        {
            var look = Resources.Load<BoatLampGlowLook>(BoatLampGlowLook.ResourcePath);
            BoatLampFittingSet set = BoatLampFittingSet.Current;
            const string Canoe = "hullmesh.canoe_iso";
            BoatLampFittingSet.WorkLight w = System.Array.Find(set.WorkLights, x => x.HullId == Canoe);
            var feet = new Vector3(0f, -1.5f, 0.25f);   // her helm station (CanoeIso deck def)
            var round = new Vector4(0f, 0f, 0f, -2f);
            float Side(float reach) => BoatLampGlowSystem.BesideLevelAt(feet,
                new Vector4(w.LensMetres.x, w.LensMetres.y, w.LensMetres.z, reach), round, look);
            Assert.Greater(Side(set.WorkReachFor(Canoe, w.Kind)), 0f, "the paddler sits in the dark");
            Assert.AreEqual(0f, Side(look.ForWork(w.Kind, out _).ReachMetres), "the look's own reach falls short: her row is what lights him");
        }

        [Test]
        public void APoleFlood_LightsTheDeckUnderIt_FromOverHerCrewsHeads()
        {
            var look = Resources.Load<BoatLampGlowLook>(BoatLampGlowLook.ResourcePath);
            BoatLampFittingSet set = BoatLampFittingSet.Current;
            Assert.IsNotNull(look);
            Assert.IsNotNull(set);
            BoatLampGlowLook.Glow g = look.ForWork(BoatLampFittingSet.WorkLightKind.PoleFlood, out Color c);
            Assert.Greater(g.Strength, 0f, "a pole flood that lights nothing");
            // Its head stands over her crew: its glow must still reach the deck it is stepped on, and beyond it.
            Assert.Greater(g.ReachMetres, set.PoleFloodHeadMetres, "the pole flood's glow stops short of the deck under it");
            Assert.Greater(c.r, c.b, "a work flood is warm, not cold");
            Assert.GreaterOrEqual(look.PoleFloodAftStretch, 1f);
        }
    }
}
