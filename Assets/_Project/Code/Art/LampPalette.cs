using System;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>The colour of each kind of lamp</b> (owner, 2026-12-05: more colours in the night lighting). One asset,
    /// <c>Resources/LampPalette</c>, owner-tunable: a row per <see cref="LampType"/> (colour, default reach, default
    /// strength), a row per <see cref="LitSignStyle"/> (how a lit sign of that style glows and what light it casts),
    /// and placement rules that give EXISTING lamps a type by their place in the scene, so no scene is edited.
    ///
    /// <para><b>Nothing changes unless data names a type.</b> A light whose placement names no type and that no rule
    /// matches keeps exactly the look its preset or scene gave it. A typed light takes only its COLOUR from here; its
    /// reach and strength stay its own. The default reach and strength are for new things that have none of their
    /// own (a lit sign's cast light with zero radius, a string of bulbs).</para>
    ///
    /// <para>Matching follows <see cref="LampMounts"/>: one scan when a light is stamped (on enable), never per frame.
    /// Determinism (rule 5): authored constants; nothing here is saved or randomised. No asset on disk = no change
    /// to any light.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Lighting/Lamp Palette", fileName = "LampPalette")]
    public sealed class LampPalette : ScriptableObject
    {
        /// <summary>Where the asset is loaded from.</summary>
        public const string ResourcePath = "LampPalette";

        /// <summary>One kind of lamp's look.</summary>
        [Serializable]
        public struct Kind
        {
            public LampType Type;
            [Tooltip("The colour the lamp burns (its glow, its pool on the ground).")]
            public Color Colour;
            [Tooltip("How far a new light of this kind reaches on the ground, metres, when its own record gives none.")]
            [Min(0f)] public float DefaultReachMetres;
            [Tooltip("How strong a new light of this kind is when its own record gives no strength.")]
            [Min(0f)] public float DefaultStrength;
        }

        /// <summary>How a lit sign of one style glows and lights its surroundings.</summary>
        [Serializable]
        public struct SignStyle
        {
            public LitSignStyle Style;
            [Tooltip("How bright the glow picture is drawn, 0..1 (1 = the glow sprite's own flat colours).")]
            [Range(0f, 1f)] public float GlowBrightness;
            [Tooltip("The kind of lamp whose colour the cast light takes when the sign's record gives no cast colour.")]
            public LampType CastType;
            [Tooltip("The cast light's strength as a share of the record's, 0..2.")]
            [Range(0f, 2f)] public float CastStrengthScale;
        }

        /// <summary>A placement rule: lights matching it are of <see cref="Type"/>.</summary>
        [Serializable]
        public struct Rule
        {
            [Tooltip("The scene the light is in (exact). Empty = any scene.")]
            public string Scene;
            [Tooltip("The light's parent object name contains this. Empty = any parent.")]
            public string ParentContains;
            [Tooltip("The light's own object name starts with this. Empty = any name.")]
            public string IdPrefix;
            public LampType Type;
            [Tooltip("Why this light is this kind (for the owner reading the asset).")]
            public string Why;
        }

        [Header("Village fittings")]
        public Color VillageGlass = new Color(1f, .88f, .64f);
        public Color VillageHearth = new Color(1f, .795f, .48f);

        [SerializeField] private Kind[] _kinds = Array.Empty<Kind>();
        [SerializeField] private SignStyle[] _signStyles = Array.Empty<SignStyle>();
        [Tooltip("Placement rules, first match wins.")]
        [SerializeField] private Rule[] _rules = Array.Empty<Rule>();

        private static LampPalette s_Current;

        /// <summary>The palette in force: the shipped asset, else an empty one (no light changes).
        /// Settable so a test or a plate can substitute its own.</summary>
        public static LampPalette Current
        {
            get
            {
                if (s_Current == null) s_Current = Resources.Load<LampPalette>(ResourcePath);
                if (s_Current == null) s_Current = Empty();
                return s_Current;
            }
            set => s_Current = value;
        }

        /// <summary>A palette that changes nothing.</summary>
        public static LampPalette Empty()
        {
            var p = CreateInstance<LampPalette>();
            p.name = "LampPalette (none)";
            return p;
        }

        /// <summary>The kinds, as authored. Tests.</summary>
        public Kind[] Kinds => _kinds;
        /// <summary>The sign styles, as authored. Tests.</summary>
        public SignStyle[] SignStyles => _signStyles;
        /// <summary>The placement rules, as authored. Tests.</summary>
        public Rule[] Rules => _rules;

        /// <summary>Test seam: build a palette from rows.</summary>
        public static LampPalette Create(Kind[] kinds, SignStyle[] styles, Rule[] rules)
        {
            var p = CreateInstance<LampPalette>();
            p._kinds = kinds ?? Array.Empty<Kind>();
            p._signStyles = styles ?? Array.Empty<SignStyle>();
            p._rules = rules ?? Array.Empty<Rule>();
            return p;
        }

        /// <summary>The look of <paramref name="type"/>; false for <see cref="LampType.Unset"/> or a missing row.</summary>
        public bool TryKind(LampType type, out Kind kind)
        {
            kind = default;
            if (type == LampType.Unset || _kinds == null) return false;
            for (int i = 0; i < _kinds.Length; i++)
                if (_kinds[i].Type == type) { kind = _kinds[i]; return true; }
            return false;
        }

        /// <summary>The look of a lit sign style; false when the palette has no row for it.</summary>
        public bool TrySignStyle(LitSignStyle style, out SignStyle look)
        {
            look = default;
            if (_signStyles == null) return false;
            for (int i = 0; i < _signStyles.Length; i++)
                if (_signStyles[i].Style == style) { look = _signStyles[i]; return true; }
            return false;
        }

        /// <summary>The type the rules give a light at this place; <see cref="LampType.Unset"/> when none matches.
        /// Pure over its strings.</summary>
        public LampType TypeFor(string scene, string parentName, string name)
        {
            if (_rules == null) return LampType.Unset;
            for (int i = 0; i < _rules.Length; i++)
            {
                Rule r = _rules[i];
                if (!string.IsNullOrEmpty(r.Scene) && !string.Equals(r.Scene, scene, StringComparison.Ordinal)) continue;
                if (!string.IsNullOrEmpty(r.ParentContains) &&
                    (parentName == null || parentName.IndexOf(r.ParentContains, StringComparison.Ordinal) < 0)) continue;
                if (!string.IsNullOrEmpty(r.IdPrefix) &&
                    (name == null || !name.StartsWith(r.IdPrefix, StringComparison.Ordinal))) continue;
                return r.Type;
            }
            return LampType.Unset;
        }

        /// <summary>The type in force for a light: the one its own record names, else the rules' for its place.</summary>
        public LampType Resolve(LampType declared, string scene, string parentName, string name) =>
            declared != LampType.Unset ? declared : TypeFor(scene, parentName, name);

        /// <summary>
        /// Recolour <paramref name="light"/> by its type: the one its record names, else the one its place matches.
        /// Only the colour changes, and it changes the WHOLE lamp: its pool on the ground, its own glass and its
        /// bloom (pushed at once, not at the next throttled tick, so the head never keeps the old colour over a
        /// pool of the new one). Unset and unmatched = untouched. Returns the type applied. Called on enable.
        /// <paramref name="useRules"/> false = only a type the light's own record names (an edit-mode re-stamp,
        /// which must not write a rule's colour into a scene).
        /// </summary>
        public LampType ApplyTo(SceneLight light, LampType declared, bool useRules = true)
        {
            if (light == null) return LampType.Unset;
            LampType type = declared;
            if (type == LampType.Unset && useRules && _rules != null && _rules.Length > 0)
            {
                Transform t = light.transform;
                type = TypeFor(light.gameObject.scene.name, t.parent != null ? t.parent.name : null, t.name);
            }
            if (TryKind(type, out Kind kind))
            {
                light.Color = kind.Colour;
                light.PushLookNow();
            }
            else type = LampType.Unset;
            return type;
        }
    }
}
