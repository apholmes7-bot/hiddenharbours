using System;
using System.Globalization;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>Reads a kit's night-lighting sidecar</b>: the lit signs, typed lamps and strings of bulbs an art kit ships
    /// beside its pictures. Shape and one example: <c>docs/art/lit-sign-sidecar.md</c>. Pure parse (JsonUtility);
    /// the editor resolves sprite file names to sprites and writes one <see cref="LitSignDef"/> per sign.
    ///
    /// <para>Words in the file are lower camel case (<c>neon</c>, <c>backlitBox</c>, <c>lampLitBoard</c>;
    /// <c>always</c>, <c>night</c>, <c>openingHours</c>; <c>sodium</c>, <c>metalHalide</c>, <c>led</c>,
    /// <c>fluorescent</c>, <c>incandescent</c>, <c>neon</c>, <c>navigation</c>). Colours are <c>#rrggbb</c>.
    /// An unknown word is refused with the record's id, never guessed.</para>
    /// </summary>
    public static class LitSignSidecar
    {
        /// <summary>The whole file.</summary>
        [Serializable]
        public sealed class File
        {
            public int version = 1;
            public Sign[] litSigns = Array.Empty<Sign>();
            public Lamp[] lamps = Array.Empty<Lamp>();
            public StringOfLights[] stringLights = Array.Empty<StringOfLights>();
        }

        /// <summary>One lit sign, as the kit writes it.</summary>
        [Serializable]
        public sealed class Sign
        {
            public string id;
            public string style = "neon";
            public string era = "contemporary";
            public string daySprite;
            public string glowSprite;
            public string[] colours = Array.Empty<string>();
            public string castColour;
            public float radiusM;
            public float strength;
            public float[] castOffsetM = Array.Empty<float>();
            public float castHeightM;
            public string schedule = "night";
            public float open = 8f;
            public float close = 22f;
        }

        /// <summary>One lamp the kit draws a fitting for, and what kind it is.</summary>
        [Serializable]
        public sealed class Lamp
        {
            public string id;
            public string type;
            public float[] atM = Array.Empty<float>();
        }

        /// <summary>A string of bulbs between two points, in metres (x, y on the ground, z height).</summary>
        [Serializable]
        public sealed class StringOfLights
        {
            public string id;
            public float[] fromM = Array.Empty<float>();
            public float[] toM = Array.Empty<float>();
            public float sagM;
            public int bulbs;
            public string[] colours = Array.Empty<string>();
        }

        /// <summary>Parse a sidecar's text. Throws <see cref="FormatException"/> on a file it cannot read.</summary>
        public static File Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new FormatException("night-lighting sidecar: empty");
            File f = JsonUtility.FromJson<File>(json) ?? throw new FormatException("night-lighting sidecar: not JSON");
            f.litSigns ??= Array.Empty<Sign>();
            f.lamps ??= Array.Empty<Lamp>();
            f.stringLights ??= Array.Empty<StringOfLights>();
            return f;
        }

        /// <summary>The style word as a <see cref="LitSignStyle"/>.</summary>
        public static LitSignStyle StyleOf(string word, string id)
        {
            switch (word)
            {
                case null: case "": case "neon": return LitSignStyle.Neon;
                case "backlitBox": return LitSignStyle.BacklitBox;
                case "lampLitBoard": return LitSignStyle.LampLitBoard;
                default: throw new FormatException($"{id}: style '{word}' is not neon, backlitBox or lampLitBoard");
            }
        }

        /// <summary>The era word as a <see cref="LitSignEra"/>.</summary>
        public static LitSignEra EraOf(string word, string id)
        {
            switch (word)
            {
                case null: case "": case "contemporary": return LitSignEra.Contemporary;
                case "mid": return LitSignEra.Mid;
                case "rustic": return LitSignEra.Rustic;
                default: throw new FormatException($"{id}: era '{word}' is not rustic, mid or contemporary");
            }
        }

        /// <summary>The schedule word as a <see cref="LitSignScheduleKind"/>.</summary>
        public static LitSignScheduleKind ScheduleOf(string word, string id)
        {
            switch (word)
            {
                case null: case "": case "night": return LitSignScheduleKind.Night;
                case "always": return LitSignScheduleKind.Always;
                case "openingHours": return LitSignScheduleKind.OpeningHours;
                default: throw new FormatException($"{id}: schedule '{word}' is not always, night or openingHours");
            }
        }

        /// <summary>The lamp type word as a <see cref="LampType"/>.</summary>
        public static LampType LampTypeOf(string word, string id)
        {
            switch (word)
            {
                case null: case "": return LampType.Unset;
                case "sodium": return LampType.HighPressureSodium;
                case "metalHalide": return LampType.MetalHalide;
                case "led": return LampType.Led;
                case "fluorescent": return LampType.Fluorescent;
                case "incandescent": return LampType.Incandescent;
                case "neon": return LampType.Neon;
                case "navigation": return LampType.Navigation;
                default: throw new FormatException($"{id}: lamp type '{word}' is not one of the seven kinds");
            }
        }

        /// <summary>A <c>#rrggbb</c> colour. Throws on anything else.</summary>
        public static Color ColourOf(string hex, string id)
        {
            if (hex == null || hex.Length != 7 || hex[0] != '#' ||
                !int.TryParse(hex.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int v))
                throw new FormatException($"{id}: colour '{hex}' is not #rrggbb");
            return new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);
        }

        /// <summary>
        /// Fill <paramref name="def"/> from one sign record. <paramref name="sprite"/> resolves the kit's file names
        /// (the editor's asset lookup); a name it cannot resolve is refused. Sizes are checked by the caller's test
        /// (<see cref="GlowMatchesDay"/>).
        /// </summary>
        public static void Fill(LitSignDef def, Sign s, Func<string, Sprite> sprite)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            if (s == null || string.IsNullOrEmpty(s.id) || !s.id.StartsWith("sign.", StringComparison.Ordinal))
                throw new FormatException($"lit sign id '{s?.id}' must start with 'sign.'");
            def.Id = s.id;
            def.Style = StyleOf(s.style, s.id);
            def.Era = EraOf(s.era, s.id);
            if (!def.StyleSuitsEra)
                throw new FormatException($"{s.id}: a {s.era} sign may not be {s.style} (rustic = lampLitBoard only, mid = no neon)");
            def.DaySprite = sprite(s.daySprite) ?? throw new FormatException($"{s.id}: no sprite '{s.daySprite}'");
            def.GlowSprite = sprite(s.glowSprite) ?? throw new FormatException($"{s.id}: no sprite '{s.glowSprite}'");
            var colours = new Color[s.colours?.Length ?? 0];
            for (int i = 0; i < colours.Length; i++) colours[i] = ColourOf(s.colours[i], s.id);
            def.DominantColours = colours;
            def.CastColour = string.IsNullOrEmpty(s.castColour) ? new Color(0f, 0f, 0f, 0f) : ColourOf(s.castColour, s.id);
            // Left out = the Def's own small, faint defaults, never the palette's lamp-sized pool.
            if (s.radiusM > 0f) def.RadiusMetres = s.radiusM;
            if (s.strength > 0f) def.Strength = s.strength;
            if (s.castOffsetM != null && s.castOffsetM.Length >= 2) def.CastOffset = new Vector2(s.castOffsetM[0], s.castOffsetM[1]);
            if (s.castHeightM > 0f) def.CastHeightMetres = s.castHeightM;
            def.Schedule = ScheduleOf(s.schedule, s.id);
            def.OpenHour = s.open;
            def.CloseHour = s.close;
        }

        /// <summary>Does the glow picture sit exactly on the day picture: same rect size and same pivot?</summary>
        public static bool GlowMatchesDay(Sprite day, Sprite glow)
        {
            if (day == null || glow == null) return false;
            return day.rect.size == glow.rect.size && day.pivot == glow.pivot &&
                   Mathf.Approximately(day.pixelsPerUnit, glow.pixelsPerUnit);
        }
    }
}
