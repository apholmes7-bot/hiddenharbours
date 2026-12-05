using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Art;
using SortingBands = HiddenHarbours.Core.SortingBands;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// Guards the night colour slice (owner, 2026-12-05: "i want the cool neon colours, and more colours to our
    /// nighttime lighting"): the lamp palette is complete and changes nothing unless data names a type, the lit sign
    /// schedule is a pure function of game time, the demonstration sign's glow sits exactly on its day picture, and a
    /// kit's sidecar reads into a sign record. Headless: no scene, no GPU.
    /// </summary>
    public class NightColourTests
    {
        const string PalettePath = "Assets/_Project/Resources/LampPalette.asset";
        const string DemoSignPath = "Assets/Tests/Support/Art/LitSign_test_neon_demo.asset";

        static LampPalette Shipped() => AssetDatabase.LoadAssetAtPath<LampPalette>(PalettePath);

        [TearDown]
        public void ResetPalette() => LampPalette.Current = null;

        // ---- the palette ---------------------------------------------------------------------------------------

        [Test]
        public void ThePalette_HasEveryKindOnce_WithAColourAReachAndAStrength()
        {
            LampPalette p = Shipped();
            Assert.That(p, Is.Not.Null, PalettePath);
            LampType[] kinds = ((LampType[])Enum.GetValues(typeof(LampType))).Where(t => t != LampType.Unset).ToArray();
            Assert.That(kinds.Length, Is.EqualTo(7), "seven kinds of lamp, as ruled");
            foreach (LampType t in kinds)
            {
                Assert.That(p.Kinds.Count(k => k.Type == t), Is.EqualTo(1), t + " has one row");
                Assert.That(p.TryKind(t, out LampPalette.Kind k), Is.True);
                Assert.That(k.Colour.a, Is.EqualTo(1f), t + " colour opaque");
                float peak = Mathf.Max(k.Colour.r, k.Colour.g, k.Colour.b);
                if (t == LampType.Neon || t == LampType.Navigation)
                    Assert.That(peak, Is.EqualTo(1f).Within(1e-4f), t + " colour full-bright in its peak channel");
                else
                    Assert.That(peak, Is.InRange(0.8f, 1f), t + " a lamp is bright, at most a little under full in its peak channel");
                Assert.That(k.DefaultReachMetres, Is.GreaterThan(0f), t + " reach");
                Assert.That(k.DefaultStrength, Is.GreaterThan(0f), t + " strength");
            }
            Assert.That(p.Kinds.Any(k => k.Type == LampType.Unset), Is.False, "Unset never has a colour");
        }

        [Test]
        public void ThePalette_ReadsSodiumOrange_HalideBlue_FluorescentGreen()
        {
            LampPalette p = Shipped();
            p.TryKind(LampType.HighPressureSodium, out var hps);
            p.TryKind(LampType.MetalHalide, out var mh);
            p.TryKind(LampType.Fluorescent, out var fl);
            p.TryKind(LampType.Incandescent, out var inc);
            Assert.That(hps.Colour.r > hps.Colour.g && hps.Colour.g > hps.Colour.b, Is.True, "sodium is orange");
            Assert.That(mh.Colour.b > mh.Colour.g && mh.Colour.g > mh.Colour.r, Is.True, "halide is blue-white");
            Assert.That(fl.Colour.g > fl.Colour.b && fl.Colour.g > fl.Colour.r, Is.True, "fluorescent is green-white");
            Assert.That(inc.Colour.b, Is.LessThan(mh.Colour.b), "incandescent is warmer than halide");
        }

        static float Saturation(Color c)
        {
            float max = Mathf.Max(c.r, c.g, c.b), min = Mathf.Min(c.r, c.g, c.b);
            return max > 0f ? (max - min) / max : 0f;
        }

        [Test]
        public void TheLampKinds_ReadWarmToCool_AndOnlyTheSaturatedOnesAreNeonAndSignals()
        {
            LampPalette p = Shipped();
            LampType[] warmToCool = { LampType.HighPressureSodium, LampType.Incandescent, LampType.Fluorescent, LampType.Led, LampType.MetalHalide };
            float last = -1f;
            foreach (LampType t in warmToCool)
            {
                Assert.That(p.TryKind(t, out var k), Is.True, t.ToString());
                float coolness = k.Colour.b / k.Colour.r;
                Assert.That(coolness, Is.GreaterThan(last), t + " is cooler than the kind before it (sodium, incandescent, fluorescent, LED, halide)");
                last = coolness;
            }
            p.TryKind(LampType.HighPressureSodium, out var hps);
            p.TryKind(LampType.Incandescent, out var inc);
            p.TryKind(LampType.Fluorescent, out var fl);
            p.TryKind(LampType.Led, out var led);
            p.TryKind(LampType.MetalHalide, out var mh);
            p.TryKind(LampType.Neon, out var neon);
            Assert.That(Saturation(hps.Colour), Is.GreaterThanOrEqualTo(0.6f), "sodium is a deep orange");
            Assert.That(Saturation(inc.Colour), Is.InRange(0.2f, 0.65f), "incandescent is a warm yellow, not an amber gel");
            Assert.That(Saturation(fl.Colour), Is.LessThanOrEqualTo(0.15f), "fluorescent is a PALE green-white, not a green flood");
            Assert.That(Saturation(led.Colour), Is.LessThanOrEqualTo(0.05f), "LED is a neutral white");
            Assert.That(Saturation(mh.Colour), Is.InRange(0.08f, 0.3f), "halide is a blue-white, cooler than LED but no blue gel");
            Assert.That(Saturation(neon.Colour), Is.GreaterThanOrEqualTo(0.6f), "neon is the saturated one");
            Assert.That(fl.Colour.g, Is.EqualTo(Mathf.Max(fl.Colour.r, fl.Colour.g, fl.Colour.b)), "fluorescent leans green");
            Assert.That(Mathf.Max(fl.Colour.r, fl.Colour.g, fl.Colour.b), Is.LessThan(Mathf.Max(led.Colour.r, led.Colour.g, led.Colour.b)),
                "fluorescent burns a little under the floods, never brighter than the lamp it replaced reads");
        }

        [Test]
        public void ALampsHead_FollowsItsKind_TheMomentThePaletteRecoloursIt_AndAnUntypedOneIsLeftAlone()
        {
            var go = new GameObject("lamp_test_head");
            var lantern = new GameObject("lanternPost_test");
            try
            {
                LampPalette p = Shipped();
                var light = go.AddComponent<SceneLight>();
                light.Color = new Color(1f, 0.496f, 0f, 1f);   // the amber the creek's lamps were authored in
                light.PushLookNow();
                Assert.That(light.DrawnColour, Is.EqualTo(light.Color));
                p.ApplyTo(light, LampType.Fluorescent);
                p.TryKind(LampType.Fluorescent, out var fl);
                Assert.That(light.Color, Is.EqualTo(fl.Colour), "the pool's colour");
                Assert.That(light.DrawnColour, Is.EqualTo(fl.Colour),
                    "the glass and the bloom take the kind's colour at once, not the old amber until a later tick");

                var oil = lantern.AddComponent<SceneLight>();
                var amber = new Color(1f, 0.6f, 0.2f, 1f);
                oil.Color = amber;
                oil.PushLookNow();
                Assert.That(p.ApplyTo(oil, LampType.Unset), Is.EqualTo(LampType.Unset));
                Assert.That(oil.DrawnColour, Is.EqualTo(amber), "an oil lantern (no kind, no rule) keeps its own head");
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(lantern); }
        }

        [Test]
        public void TheRules_ApplyOnlyWhenAsked_SoAnEditModeRestampWritesNoRuleColourIntoAScene()
        {
            var parent = new GameObject("structure.test_comfort");
            var go = new GameObject("lamp_0");
            go.transform.SetParent(parent.transform, false);
            LampPalette p = LampPalette.Create(
                new[] { new LampPalette.Kind { Type = LampType.Led, Colour = new Color(0.98f, 0.98f, 1f, 1f), DefaultReachMetres = 5f, DefaultStrength = 1f } },
                null,
                new[] { new LampPalette.Rule { IdPrefix = "lamp_", Type = LampType.Led, Why = "test" } });
            try
            {
                var light = go.AddComponent<SceneLight>();
                var authored = new Color(1f, 0.496f, 0f, 1f);
                light.Color = authored;
                Assert.That(p.ApplyTo(light, LampType.Unset, useRules: false), Is.EqualTo(LampType.Unset));
                Assert.That(light.Color, Is.EqualTo(authored), "no rule without asking");
                Assert.That(p.ApplyTo(light, LampType.Led, useRules: false), Is.EqualTo(LampType.Led), "a named type still applies");
                light.Color = authored;
                Assert.That(p.ApplyTo(light, LampType.Unset), Is.EqualTo(LampType.Led), "in play the rule applies");
            }
            finally { Object.DestroyImmediate(parent); Object.DestroyImmediate(p); }
        }

        [Test]
        public void ThePalette_HasEverySignStyle_AndEveryStyleAndRuleNamesAKindItHolds()
        {
            LampPalette p = Shipped();
            foreach (LitSignStyle s in Enum.GetValues(typeof(LitSignStyle)))
            {
                Assert.That(p.TrySignStyle(s, out var look), Is.True, s.ToString());
                Assert.That(p.TryKind(look.CastType, out _), Is.True, s + " casts a kind the palette holds");
                Assert.That(look.GlowBrightness, Is.InRange(0.01f, 1f), s + " glow brightness");
            }
            foreach (LampPalette.Rule r in p.Rules)
            {
                Assert.That(p.TryKind(r.Type, out _), Is.True, $"rule {r.ParentContains}/{r.IdPrefix} names a kind with a colour");
                Assert.That(string.IsNullOrEmpty(r.Why), Is.False, "every rule says why");
                Assert.That(r.Scene, Is.EqualTo("NineMileCreek"), "this slice types the creek's lamps only");
            }
        }

        [Test]
        public void TheCreekRules_TypeTheLampsTheDataMakesObvious_AndNothingElse()
        {
            LampPalette p = Shipped();
            Assert.That(p.TypeFor("NineMileCreek", "NmcWharfLamps", "lamp_prop.nmc_light_lot"), Is.EqualTo(LampType.HighPressureSodium));
            Assert.That(p.TypeFor("NineMileCreek", "NmcWharfLamps", "lamp_prop.nmc_light_lot_e"), Is.EqualTo(LampType.HighPressureSodium));
            Assert.That(p.TypeFor("NineMileCreek", "NmcWharfLamps", "lamp_prop.nmc_light_quay_w"), Is.EqualTo(LampType.MetalHalide));
            Assert.That(p.TypeFor("NineMileCreek", "NmcWharfLamps", "lamp_prop.nmc_light_ramp"), Is.EqualTo(LampType.MetalHalide));
            Assert.That(p.TypeFor("NineMileCreek", "structure.nmc_camp_tennis", "lamp_0"), Is.EqualTo(LampType.Led));
            Assert.That(p.TypeFor("NineMileCreek", "structure.nmc_camp_comfort_a", "lamp_1"), Is.EqualTo(LampType.Fluorescent));
            Assert.That(p.TypeFor("NineMileCreek", "camper.nmc_camp_a3", "lamp_0"), Is.EqualTo(LampType.Incandescent));
            Assert.That(p.TypeFor("NineMileCreek", "prop.nmc_waterfront_2_lamp", "lamp_0"), Is.EqualTo(LampType.Incandescent));
            // Untouched: the wharf's oil lanterns, every window spill, the fires, and anything in another scene.
            Assert.That(p.TypeFor("NineMileCreek", "NmcWharfLamps", "lanternPost_3"), Is.EqualTo(LampType.Unset));
            Assert.That(p.TypeFor("NineMileCreek", "camper.nmc_camp_a3", "windowGlow_0"), Is.EqualTo(LampType.Unset));
            Assert.That(p.TypeFor("NineMileCreek", "prop.nmc_camp_fire_b2", "lamp_0"), Is.EqualTo(LampType.Unset));
            Assert.That(p.TypeFor("StPeters", "NmcWharfLamps", "lamp_prop.nmc_light_lot"), Is.EqualTo(LampType.Unset));
        }

        [Test]
        public void ALightThatNamesNoType_KeepsItsColour_AndANamedTypeTakesThePalettes()
        {
            var go = new GameObject("lamp_test_untyped");
            try
            {
                var light = go.AddComponent<SceneLight>();
                var authored = new Color(0.3f, 0.6f, 0.9f, 1f);
                light.Color = authored;
                LampPalette p = Shipped();
                Assert.That(p.ApplyTo(light, LampType.Unset), Is.EqualTo(LampType.Unset));
                Assert.That(light.Color, Is.EqualTo(authored), "no type, no rule: unchanged");
                Assert.That(LampPalette.Empty().ApplyTo(light, LampType.HighPressureSodium), Is.EqualTo(LampType.Unset));
                Assert.That(light.Color, Is.EqualTo(authored), "an empty palette changes nothing even for a named type");
                p.ApplyTo(light, LampType.MetalHalide);
                p.TryKind(LampType.MetalHalide, out var mh);
                Assert.That(light.Color, Is.EqualTo(mh.Colour));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void APreconfiguredLight_DefaultsToUnset_AndKeepsItsPresetColour()
        {
            var go = new GameObject("windowGlow_test");
            try
            {
                var light = go.AddComponent<SceneLight>();
                var pre = go.AddComponent<PreconfiguredLight>();
                Assert.That(pre.LampType, Is.EqualTo(LampType.Unset));
                LampPalette.Current = LampPalette.Empty();
                pre.Preset = LightPresets.Kind.Lightpost;
                Color before = light.Color;
                LampPalette.Current = null;   // the shipped palette
                pre.Preset = LightPresets.Kind.Lightpost;
                Assert.That(light.Color, Is.EqualTo(before), "Unset, no rule: the same colour as with no palette at all");
                pre.LampType = LampType.Fluorescent;
                Shipped().TryKind(LampType.Fluorescent, out var fl);
                Assert.That(light.Color, Is.EqualTo(fl.Colour));
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---- the schedule --------------------------------------------------------------------------------------

        [Test]
        public void OpeningHours_WrapMidnight_AndEqualHoursMeanAllDay()
        {
            Assert.That(LitSignSchedule.OpenAt(10f, 8f, 22f), Is.True);
            Assert.That(LitSignSchedule.OpenAt(22f, 8f, 22f), Is.False, "close is exclusive");
            Assert.That(LitSignSchedule.OpenAt(7.99f, 8f, 22f), Is.False);
            Assert.That(LitSignSchedule.OpenAt(1f, 18f, 2f), Is.True, "past midnight");
            Assert.That(LitSignSchedule.OpenAt(3f, 18f, 2f), Is.False);
            Assert.That(LitSignSchedule.OpenAt(25f, 0f, 2f), Is.True, "hours wrap at 24");
            Assert.That(LitSignSchedule.OpenAt(13f, 6f, 6f), Is.True, "open == close is all day");
        }

        [Test]
        public void TheSchedule_IsAPureFunctionOfTheHourAndTheSkysVerdict()
        {
            for (float h = 0f; h < 24f; h += 0.25f)
            {
                bool night = h >= 20f || h < 6f;
                Assert.That(LitSignSchedule.IsLit(LitSignScheduleKind.Always, h, night, 8f, 22f), Is.True);
                Assert.That(LitSignSchedule.IsLit(LitSignScheduleKind.Night, h, night, 8f, 22f), Is.EqualTo(night));
                Assert.That(LitSignSchedule.IsLit(LitSignScheduleKind.OpeningHours, h, night, 8f, 22f),
                    Is.EqualTo(night && h >= 8f && h < 22f), "open hours, and only once it is dark: " + h);
                Assert.That(LitSignSchedule.IsLit(LitSignScheduleKind.OpeningHours, h, night, 8f, 22f),
                    Is.EqualTo(LitSignSchedule.IsLit(LitSignScheduleKind.OpeningHours, h, night, 8f, 22f)), "same in, same out");
            }
        }

        [Test]
        public void AGlow_IsPinnedAfterTheGroundPools_AndBeforeTheLampsGlows()
        {
            Assert.That(LitSignSchedule.GlowDepthOffset, Is.LessThan(LampPoolSystem.PoolDepthOffset),
                "nearer the camera than the pools, so a pool never multiplies a neon colour to white");
            Assert.That(LitSignSchedule.GlowDepthOffset, Is.GreaterThan(SceneLight.DefaultCameraDepthOffset),
                "farther than the lamps' glows, which still add over it");
            Assert.That(ScriptableObject.CreateInstance<LitSignDef>().GlowSortingOrder, Is.EqualTo(SceneLight.MaxSortingOrder));
            Assert.That(StringLights.WireDepthOffset, Is.LessThan(LampPoolSystem.PoolDepthOffset),
                "a string's wire draws after the pools, so no pool lifts its dark tone");
            Assert.That(StringLights.WireDepthOffset, Is.GreaterThan(LitSignSchedule.GlowDepthOffset),
                "and behind the bulbs, which hang in front of it");
        }

        // ---- the demonstration sign ----------------------------------------------------------------------------

        [Test]
        public void TheDemoSign_HasAStableId_AndItsGlowSitsExactlyOnItsDayPicture()
        {
            var def = AssetDatabase.LoadAssetAtPath<LitSignDef>(DemoSignPath);
            Assert.That(def, Is.Not.Null, DemoSignPath);
            Assert.That(def.Id, Is.EqualTo("sign.test_neon_demo"));
            Assert.That(def.DaySprite, Is.Not.Null);
            Assert.That(def.GlowSprite, Is.Not.Null);
            Assert.That(LitSignSidecar.GlowMatchesDay(def.DaySprite, def.GlowSprite), Is.True,
                $"glow rect {def.GlowSprite.rect} pivot {def.GlowSprite.pivot} vs day {def.DaySprite.rect} {def.DaySprite.pivot}");
            Assert.That(def.DominantColours.Length, Is.GreaterThan(0));
            Assert.That(def.GlowMaterial, Is.Not.Null, "the glow draws unlit, so light falling on it never shifts its colour");
            Assert.That(def.GlowMaterial.shader.name, Does.Contain("Unlit"));
            Assert.That(def.ResolvedStrength(Shipped()), Is.GreaterThan(0f));
            Assert.That(def.ResolvedRadius(Shipped()), Is.GreaterThan(0f));
        }

        [Test]
        public void TheDemoGlow_IsFlat_OnlyItsTubeColoursAndClear_NoHaloNoDots()
        {
            var def = AssetDatabase.LoadAssetAtPath<LitSignDef>(DemoSignPath);
            string path = AssetDatabase.GetAssetPath(def.GlowSprite);
            byte[] bytes = File.ReadAllBytes(path);
            Assume.That(bytes.Length > 8 && bytes[0] == 0x89, "the glow PNG is checked out (not an LFS pointer)");
            var tex = new Texture2D(2, 2);
            try
            {
                Assert.That(tex.LoadImage(bytes), Is.True);
                var allowed = def.DominantColours.Select(c => (Color32)c).ToArray();
                int lit = 0;
                foreach (Color32 c in tex.GetPixels32())
                {
                    if (c.a == 0) continue;
                    Assert.That(c.a, Is.EqualTo(255), "no soft edge or halo: a pixel is either a tube or clear");
                    Assert.That(allowed.Any(a => a.r == c.r && a.g == c.g && a.b == c.b), Is.True, $"flat tube colour only, found {c}");
                    lit++;
                }
                Assert.That(lit, Is.GreaterThan(40), "the letters and frame burn");
            }
            finally { Object.DestroyImmediate(tex); }
        }

        // ---- the sidecar ---------------------------------------------------------------------------------------

        const string ExampleSidecar = @"{
  ""version"": 1,
  ""litSigns"": [ {
    ""id"": ""sign.example_coffee_board"", ""style"": ""neon"",
    ""daySprite"": ""coffeeBoard.png"", ""glowSprite"": ""coffeeBoard_glow.png"",
    ""colours"": [""#ff3048"", ""#40e8ff""], ""castColour"": ""#40e8ff"",
    ""radiusM"": 0.7, ""strength"": 0.2, ""castOffsetM"": [0, 0.4], ""castHeightM"": 2.2,
    ""schedule"": ""openingHours"", ""open"": 6, ""close"": 23 } ],
  ""lamps"": [ { ""id"": ""lamp.example_canopy"", ""type"": ""metalHalide"", ""atM"": [1.5, 2.0] } ],
  ""stringLights"": [ { ""id"": ""lights.example_patio"", ""fromM"": [0, 0, 2.4], ""toM"": [6, 0, 2.4], ""sagM"": 0.3, ""bulbs"": 12, ""colours"": [""#ff4040"", ""#40ff60"", ""#4080ff"", ""#ffd040""] } ]
}";

        [Test]
        public void ASidecar_ReadsIntoASignRecord()
        {
            LitSignSidecar.File f = LitSignSidecar.Parse(ExampleSidecar);
            Assert.That(f.litSigns.Length, Is.EqualTo(1));
            Assert.That(LitSignSidecar.LampTypeOf(f.lamps[0].type, f.lamps[0].id), Is.EqualTo(LampType.MetalHalide));
            Assert.That(f.stringLights[0].bulbs, Is.EqualTo(12));
            Assert.That(f.stringLights[0].colours.Length, Is.EqualTo(4));

            var day = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0f), 32f);
            var glow = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0f), 32f);
            var def = ScriptableObject.CreateInstance<LitSignDef>();
            try
            {
                LitSignSidecar.Fill(def, f.litSigns[0], n => n == "coffeeBoard.png" ? day : n == "coffeeBoard_glow.png" ? glow : null);
                Assert.That(def.Id, Is.EqualTo("sign.example_coffee_board"));
                Assert.That(def.Style, Is.EqualTo(LitSignStyle.Neon));
                Assert.That(def.Schedule, Is.EqualTo(LitSignScheduleKind.OpeningHours));
                Assert.That(def.OpenHour, Is.EqualTo(6f));
                Assert.That(def.CloseHour, Is.EqualTo(23f));
                Assert.That(def.RadiusMetres, Is.EqualTo(0.7f));
                Assert.That(def.CastOffset, Is.EqualTo(new Vector2(0f, 0.4f)));
                Assert.That((Color32)def.CastColour, Is.EqualTo(new Color32(0x40, 0xe8, 0xff, 255)));
                Assert.That(def.DominantColours.Length, Is.EqualTo(2));
                Assert.That(LitSignSidecar.GlowMatchesDay(def.DaySprite, def.GlowSprite), Is.True);
            }
            finally { Object.DestroyImmediate(def); Object.DestroyImmediate(day); Object.DestroyImmediate(glow); }
        }

        [Test]
        public void ASidecar_RefusesAWordItDoesNotKnow_NeverGuesses()
        {
            Assert.Throws<FormatException>(() => LitSignSidecar.StyleOf("hologram", "sign.x"));
            Assert.Throws<FormatException>(() => LitSignSidecar.ScheduleOf("sometimes", "sign.x"));
            Assert.Throws<FormatException>(() => LitSignSidecar.LampTypeOf("mercury", "lamp.x"));
            Assert.Throws<FormatException>(() => LitSignSidecar.ColourOf("red", "sign.x"));
            Assert.That(LitSignSidecar.StyleOf("backlitBox", "s"), Is.EqualTo(LitSignStyle.BacklitBox));
            Assert.That(LitSignSidecar.StyleOf("lampLitBoard", "s"), Is.EqualTo(LitSignStyle.LampLitBoard));
            var def = ScriptableObject.CreateInstance<LitSignDef>();
            try
            {
                Assert.Throws<FormatException>(() => LitSignSidecar.Fill(def, new LitSignSidecar.Sign { id = "coffee" }, _ => null),
                    "an id must be sign.snake_case");
            }
            finally { Object.DestroyImmediate(def); }
        }

        [Test]
        public void AStringOfLights_HangsEvenlyEndToEnd_DroopsAtTheMiddle_AndRepeatsItsColours()
        {
            var def = ScriptableObject.CreateInstance<StringLightsDef>();
            try
            {
                LitSignSidecar.File f = LitSignSidecar.Parse(ExampleSidecar);
                def.Fill(f.stringLights[0]);
                Assert.That(def.Id, Is.EqualTo("lights.example_patio"));
                Assert.That(def.Bulbs, Is.EqualTo(12));
                Assert.That(def.BulbAt(0), Is.EqualTo(new Vector3(0f, 0f, 2.4f)), "first bulb at one end");
                Assert.That(def.BulbAt(11), Is.EqualTo(new Vector3(6f, 0f, 2.4f)), "last bulb at the other");
                float lowest = Enumerable.Range(0, 12).Min(i => def.BulbAt(i).z);
                Assert.That(lowest, Is.EqualTo(2.4f - 0.3f).Within(0.02f), "droops by its sag at the middle");
                Assert.That(def.BulbColour(4), Is.EqualTo(def.BulbColour(0)), "four colours repeat");
                Assert.That(def.BulbColour(1), Is.Not.EqualTo(def.BulbColour(0)));
                Assert.That(def.BulbOnScreen(0).y, Is.GreaterThan(def.BulbAt(0).y), "height lifts a bulb up the screen");
                Color avg = def.AverageColour();
                Assert.That(Mathf.Max(avg.r, avg.g, avg.b), Is.EqualTo(1f).Within(1e-4f));
                Assert.Throws<FormatException>(() => def.Fill(new LitSignSidecar.StringOfLights { id = "patio" }));
            }
            finally { Object.DestroyImmediate(def); }
        }

        static StringLightsDef PatioString(float sag)
        {
            var def = ScriptableObject.CreateInstance<StringLightsDef>();
            def.From = new Vector3(0f, 0f, 2.4f);
            def.To = new Vector3(6f, 0f, 2.4f);
            def.SagMetres = sag;
            def.Bulbs = 12;
            return def;
        }

        [Test]
        public void AStringsWire_IsOnePixelUnbroken_TheSameEveryTime_AndSagsByItsData()
        {
            StringLightsDef flat = PatioString(0f), patio = PatioString(0.3f), deep = PatioString(0.6f);
            try
            {
                Vector2Int[] a = patio.WirePixels(), b = patio.WirePixels();
                Assert.That(a, Is.EqualTo(b), "pure: the same pixels every time");
                Assert.That(a.Select(p => p.x).Min(), Is.EqualTo(0));
                Assert.That(a.Select(p => p.x).Max(), Is.EqualTo(6 * 32), "end to end at 32 pixels a metre");
                for (int i = 1; i < a.Length; i++)
                {
                    Vector2Int d = a[i] - a[i - 1];
                    Assert.That(Mathf.Abs(d.x) <= 1 && Mathf.Abs(d.y) <= 1, Is.True, $"unbroken at {a[i - 1]} -> {a[i]}");
                }
                Assert.That(a.Distinct().Count(), Is.EqualTo(a.Length), "no pixel drawn twice");
                for (int x = 0; x <= 192; x++)
                    Assert.That(a.Count(p => p.x == x), Is.InRange(1, 3), "one pixel wide (a step may stack two or three)");

                int endY = Mathf.RoundToInt(2.4f * HiddenHarbours.Core.IsoGround.HeightScale * 32f);
                Assert.That(flat.WirePixels().All(p => p.y == endY), Is.True, "no sag, a level wire");
                int dropPatio = endY - a.Min(p => p.y), dropDeep = endY - deep.WirePixels().Min(p => p.y);
                Assert.That(dropPatio, Is.EqualTo(Mathf.RoundToInt(0.3f * HiddenHarbours.Core.IsoGround.HeightScale * 32f)).Within(1),
                    "droops by its sag (a height, lifted by the ground's height scale)");
                Assert.That(dropDeep, Is.GreaterThan(dropPatio), "more sag in the data, more droop on screen");
            }
            finally { Object.DestroyImmediate(flat); Object.DestroyImmediate(patio); Object.DestroyImmediate(deep); }
        }

        [Test]
        public void AStringsBulbs_AreWholePixelBlocksHangingJustUnderTheWire_SizedByData()
        {
            StringLightsDef def = PatioString(0.3f);
            try
            {
                Assert.That(def.BulbPixels, Is.EqualTo(2), "default bulb two art pixels wide");
                Assert.That(def.BulbHeightPixels, Is.EqualTo(2), "and two tall");
                var wire = new System.Collections.Generic.HashSet<Vector2Int>(def.WirePixels());
                for (int i = 0; i < def.Bulbs; i++)
                {
                    RectInt r = def.BulbRect(i);
                    Assert.That(r, Is.EqualTo(def.BulbRect(i)), "pure");
                    Assert.That(r.width, Is.EqualTo(2));
                    Assert.That(r.height, Is.EqualTo(2));
                    Vector2Int hang = def.WirePixelAt(def.BulbT(i));
                    Assert.That(wire.Contains(hang), Is.True, $"bulb {i} hangs from a pixel of the wire");
                    Assert.That(r.yMax, Is.EqualTo(hang.y), $"bulb {i}'s top row is just under the wire");
                    Assert.That(hang.x, Is.InRange(r.xMin, r.xMax - 1), $"bulb {i} is centred under its hanging point");
                }
                def.BulbHeightPixels = 3;
                Assert.That(def.BulbRect(5).height, Is.EqualTo(3), "a 2x3 bulb by data");

                Assert.That(def.WireColour.a, Is.EqualTo(1f));
                Assert.That(Mathf.Max(def.WireColour.r, def.WireColour.g, def.WireColour.b), Is.LessThan(0.2f), "the wire is a dark tone");
                Assert.That(def.CastStrength, Is.InRange(0.05f, 0.4f), "one soft pool, low strength");
                Color pool = def.ResolvedCastColour();
                Assert.That(pool.r >= pool.g && pool.g >= pool.b && pool.b > 0.5f, Is.True, $"a soft warm white, {pool}");
                def.CastColour = new Color(0f, 0f, 0f, 0f);
                Assert.That(def.ResolvedCastColour(), Is.EqualTo(def.AverageColour()), "alpha 0 = the bulbs' average");
            }
            finally { Object.DestroyImmediate(def); }
        }

        [Test]
        public void TheDemoSign_CastsASmallClearlyColouredWashBesideIt()
        {
            var def = AssetDatabase.LoadAssetAtPath<LitSignDef>(DemoSignPath);
            LampPalette p = Shipped();
            Assert.That(def.ResolvedRadius(p), Is.InRange(0.4f, 0.8f), "about the board's own width, fading out within about 0.6 m");
            Assert.That(def.ResolvedStrength(p), Is.InRange(0.1f, 0.3f), "a faint tint, not a spotlight: the eye goes to the letters");
            Color cast = def.ResolvedCastColour(p);
            Assert.That(cast.b, Is.GreaterThanOrEqualTo(cast.g), "blue at least as strong as green, so over warm planks it reads cyan, not mint");
            Assert.That(Saturation(def.ResolvedCastColour(p)), Is.GreaterThanOrEqualTo(0.6f), "clearly coloured");
            Assert.That(def.CastOffset.y, Is.LessThan(0f), "below the board, so it washes the wall and the ground, not a halo round the letters");
            Assert.That(def.WallFacing.sqrMagnitude, Is.GreaterThan(0f), "wall-mounted: nothing falls back onto the letters");
        }

        [Test]
        public void SignStyles_GiveDifferentCasts_WhenTheRecordLeavesTheCastToTheStyle()
        {
            LampPalette p = Shipped();
            var def = ScriptableObject.CreateInstance<LitSignDef>();
            try
            {
                def.Style = LitSignStyle.BacklitBox;
                Color box = def.ResolvedCastColour(p);
                def.Style = LitSignStyle.LampLitBoard;
                Color board = def.ResolvedCastColour(p);
                Assert.That(box, Is.Not.EqualTo(board), "a backlit box and a lamp-lit board light differently");
                Assert.That(board.b, Is.LessThan(box.b), "the lamp-lit board's cast is the warmer");
                def.RadiusMetres = 0f;
                Assert.That(def.ResolvedRadius(p), Is.GreaterThan(0f), "no radius in the record: the cast type's default");
            }
            finally { Object.DestroyImmediate(def); }
        }

        [Test]
        public void ANewSign_CastsAFaintSmallWashOfItsOwnTubeColour_NotASpotlight()
        {
            LampPalette p = Shipped();
            var def = ScriptableObject.CreateInstance<LitSignDef>();
            try
            {
                Assert.That(def.Strength, Is.EqualTo(LitSignDef.DefaultStrength));
                Assert.That(def.RadiusMetres, Is.EqualTo(LitSignDef.DefaultRadiusMetres));
                Assert.That(def.ResolvedStrength(p), Is.InRange(0.1f, 0.3f), "low strength by default");
                Assert.That(def.ResolvedRadius(p), Is.InRange(0.4f, 0.8f), "about a board's width by default");
                def.DominantColours = new[] { new Color(1f, 0.19f, 0.33f, 1f), new Color(0.25f, 0.9f, 1f, 1f) };
                Assert.That(def.ResolvedCastColour(p), Is.EqualTo(def.DominantColours[0]), "a neon sign casts its first tube colour");

                // A sidecar that leaves the cast out keeps those defaults; it never arrives as a lamp-sized pool.
                LitSignSidecar.File f = LitSignSidecar.Parse(ExampleSidecar);
                f.litSigns[0].radiusM = 0f;
                f.litSigns[0].strength = 0f;
                f.litSigns[0].castColour = null;
                var day = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0f), 32f);
                var other = ScriptableObject.CreateInstance<LitSignDef>();
                try
                {
                    LitSignSidecar.Fill(other, f.litSigns[0], _ => day);
                    Assert.That(other.Strength, Is.EqualTo(LitSignDef.DefaultStrength));
                    Assert.That(other.RadiusMetres, Is.EqualTo(LitSignDef.DefaultRadiusMetres));
                    Assert.That((Color32)other.ResolvedCastColour(p), Is.EqualTo(new Color32(0xff, 0x30, 0x48, 255)), "the first tube colour");
                }
                finally { Object.DestroyImmediate(other); Object.DestroyImmediate(day); }
            }
            finally { Object.DestroyImmediate(def); }
        }

        [Test]
        public void ASignsStyle_FollowsItsBuildingsEra_ARusticPlaceNeverGetsNeonOrABacklitBox()
        {
            Assert.That(LitSignEraRules.Allows(LitSignEra.Rustic, LitSignStyle.LampLitBoard), Is.True);
            Assert.That(LitSignEraRules.Allows(LitSignEra.Rustic, LitSignStyle.Neon), Is.False);
            Assert.That(LitSignEraRules.Allows(LitSignEra.Rustic, LitSignStyle.BacklitBox), Is.False);
            Assert.That(LitSignEraRules.Allows(LitSignEra.Mid, LitSignStyle.Neon), Is.False);
            Assert.That(LitSignEraRules.Allows(LitSignEra.Mid, LitSignStyle.BacklitBox), Is.True);
            Assert.That(LitSignEraRules.Allows(LitSignEra.Contemporary, LitSignStyle.Neon), Is.True);
            Assert.That(LitSignSidecar.EraOf("rustic", "s"), Is.EqualTo(LitSignEra.Rustic));
            Assert.Throws<FormatException>(() => LitSignSidecar.EraOf("victorian", "sign.x"));

            LitSignSidecar.File f = LitSignSidecar.Parse(ExampleSidecar);
            f.litSigns[0].era = "rustic";
            var def = ScriptableObject.CreateInstance<LitSignDef>();
            try
            {
                Assert.Throws<FormatException>(() => LitSignSidecar.Fill(def, f.litSigns[0], _ => null), "a rustic neon sign is refused");
            }
            finally { Object.DestroyImmediate(def); }

            // Every lit sign in the project, the test fixture included.
            string[] guids = AssetDatabase.FindAssets("t:LitSignDef", new[] { "Assets" });
            Assert.That(guids.Length, Is.GreaterThan(0));
            foreach (string g in guids)
            {
                var sign = AssetDatabase.LoadAssetAtPath<LitSignDef>(AssetDatabase.GUIDToAssetPath(g));
                Assert.That(sign.StyleSuitsEra, Is.True, $"{sign.Id}: a {sign.Era} sign may not be {sign.Style}");
            }
        }

        [Test]
        public void TheDemoNeon_IsATestFixtureOnly_NeverInTheGamesData()
        {
            var inData = AssetDatabase.FindAssets("t:LitSignDef", new[] { "Assets/_Project" })
                .Select(g => AssetDatabase.LoadAssetAtPath<LitSignDef>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(s => s != null && (s.Id == "sign.test_neon_demo" || s.Id == "sign.leblancs_store_neon"));
            Assert.That(inData, Is.Empty, "the neon demonstration is a test fixture; LeBlanc's keeps its lamp-lit board");
            var demo = AssetDatabase.LoadAssetAtPath<LitSignDef>(DemoSignPath);
            Assert.That(demo.Era, Is.EqualTo(LitSignEra.Contemporary));
            Assert.That(demo.StyleSuitsEra, Is.True);
        }

        [Test]
        public void AStringsWire_ByDay_SortsWithTheDecorAtItsOwnGroundLine_AndTakesTheTopOrderOnlyAtNight()
        {
            StringLightsDef def = PatioString(0.3f);
            try
            {
                int here = def.DayWireSortingOrder(10f), nearer = def.DayWireSortingOrder(8f);
                Assert.That(here, Is.InRange(SortingBands.DecorFloor, SortingBands.DecorCeiling), "in the decor band by day");
                Assert.That(here, Is.LessThan(SceneLight.MaxSortingOrder));
                Assert.That(nearer, Is.GreaterThan(here), "a string nearer the camera draws over one farther up");
                Assert.That(here, Is.EqualTo(YSortSprite.OrderFor(10f, SortingBands.DecorBase, SortingBands.OrdersPerMetre,
                    SortingBands.DecorFloor, SortingBands.DecorCeiling)), "sorted by the ground line under its middle");
                def.WireDaySortingOrder = 1234;
                Assert.That(def.DayWireSortingOrder(10f), Is.EqualTo(1234), "a record may set its own day order");
                Assert.That(def.WireSortingOrder, Is.EqualTo(SceneLight.MaxSortingOrder), "the night order stays the top one");
            }
            finally { Object.DestroyImmediate(def); }
        }
    }
}
