using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.UI
{
    /// <summary>
    /// <b>What the creator says and knows about a colour</b>: its name in plain words, whether a hair colour is
    /// greying, and how far apart two colours stand. The ramps and their keys stay the rig's
    /// (<see cref="CharacterRampsDef"/>); nothing here changes what is offered, saved or painted.
    /// </summary>
    public static class CharacterCreatorColours
    {
        public const string Hair = "hair";
        public const string Age = "age";
        public const string Youth = "youth";
        public const string Elder = "elder";

        // The rig names a greyed hair colour by its own key and a step: blond_g1, blond_g2.
        private const string GreyingStep = "_g1";
        private const string MostlyGreyStep = "_g2";
        private static readonly string[] Steps = { GreyingStep, MostlyGreyStep };

        // Rig keys that are not a word a player would use for the colour. Every other key reads as it stands.
        private static readonly Dictionary<string, string> Words = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "char", "Charcoal" }, { "oil", "Oilskin yellow" }, { "salt", "Salt and pepper" }, { "bark", "Bark brown" },
            { "drab", "Drab green" }, { "jet", "Jet black" }, { "ash", "Ash brown" },
        };

        private static readonly string[] GreyHair = { "salt", "grey", "white" };

        /// <summary>The colour in plain words. <paramref name="label"/> is the ramp's own label, used where it already
        /// reads as one; a key's step or underscore is never shown.</summary>
        public static string Name(string key, string label)
        {
            if (string.IsNullOrEmpty(key)) return label ?? "";
            string root = Root(key, out string step);
            string word = Words.TryGetValue(root, out string plain) ? plain
                : step.Length == 0 && !string.IsNullOrEmpty(label) && label.IndexOf('_') < 0 ? label
                : PlainName.FromId(root);
            return step == GreyingStep ? word + CharacterCreatorStrings.Greying
                : step == MostlyGreyStep ? word + CharacterCreatorStrings.MostlyGrey : word;
        }

        /// <summary>True for hair that is grey, white or on its way there.</summary>
        public static bool IsGreying(string hairKey)
        {
            if (string.IsNullOrEmpty(hairKey)) return false;
            string root = Root(hairKey, out string step);
            return step.Length > 0 || Array.IndexOf(GreyHair, root) >= 0;
        }

        /// <summary>The chance that a random person of <paramref name="age"/> has greying hair.</summary>
        public static float GreyingChance(string age) => age == Youth ? 0f
            : age == Elder ? GameServices.CreatorGreyHairChanceElder : GameServices.CreatorGreyHairChanceAdult;

        /// <summary>The colour field <paramref name="field"/> is drawn against and must stand out from, or null.</summary>
        public static string SeenAgainst(string field)
        {
            switch (field)
            {
                case Hair: return "skin";
                case "shirt": return "outfit";
                case "apronCol": return "shirt";
                case "hatCol": return Hair;
                default: return null;
            }
        }

        /// <summary>The shade that stands for a ramp: the middle one, which a swatch shows.</summary>
        public static Color32 Swatch(CharacterRamp ramp) => ramp.Shades[ramp.Shades.Length / 2];

        /// <summary>How far apart two ramps' swatches are, 0 (the same) to 1 (black and white). A ramp that is missing
        /// counts as far apart, so it never narrows a choice.</summary>
        public static float Contrast(CharacterRamp a, CharacterRamp b)
        {
            if (a == null || b == null || !a.IsUsable || !b.IsUsable) return 1f;
            Color32 p = Swatch(a), q = Swatch(b);
            double red = p.r - q.r, green = p.g - q.g, blue = p.b - q.b;
            return (float)(Math.Sqrt(red * red + green * green + blue * blue) / (byte.MaxValue * Math.Sqrt(3d)));
        }

        private static string Root(string key, out string step)
        {
            foreach (string end in Steps)
                if (key.Length > end.Length && key.EndsWith(end, StringComparison.Ordinal))
                { step = end; return key.Substring(0, key.Length - end.Length); }
            step = "";
            return key;
        }
    }
}
