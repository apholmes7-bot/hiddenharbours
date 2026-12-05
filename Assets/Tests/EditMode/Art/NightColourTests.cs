using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Art;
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
        const string DemoSignPath = "Assets/_Project/Data/Art/LitSigns/LitSign_leblancs_store_neon.asset";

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
                Assert.That(Mathf.Max(k.Colour.r, k.Colour.g, k.Colour.b), Is.EqualTo(1f).Within(1e-4f), t + " colour full-bright in its peak channel");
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
        }

        // ---- the demonstration sign ----------------------------------------------------------------------------

        [Test]
        public void TheDemoSign_HasAStableId_AndItsGlowSitsExactlyOnItsDayPicture()
        {
            var def = AssetDatabase.LoadAssetAtPath<LitSignDef>(DemoSignPath);
            Assert.That(def, Is.Not.Null, DemoSignPath);
            Assert.That(def.Id, Is.EqualTo("sign.leblancs_store_neon"));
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
    ""radiusM"": 2.5, ""strength"": 0.8, ""castOffsetM"": [0, 0.4], ""castHeightM"": 2.2,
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
                Assert.That(def.RadiusMetres, Is.EqualTo(2.5f));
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
                Assert.That(def.ResolvedRadius(p), Is.GreaterThan(0f), "no radius in the record: the cast type's default");
            }
            finally { Object.DestroyImmediate(def); }
        }
    }
}
