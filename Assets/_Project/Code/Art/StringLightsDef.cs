using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>A string of coloured bulbs</b> between two points (owner, 2026-12-05: coloured patio and string lights at
    /// the campground and on patios). One string per file, stable id <c>lights.snake_case</c>. The bulbs are drawn by
    /// the game (<see cref="StringLights"/>), never painted into the art: the record gives the two end points, how far
    /// the wire droops, how many bulbs, and the colours they repeat in order.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Lighting/String Lights", fileName = "StringLights")]
    public sealed class StringLightsDef : ScriptableObject
    {
        [Tooltip("Stable id, lights.snake_case. Append-only.")]
        public string Id = "lights.example";

        [Tooltip("One end, metres from the object's pivot: x, y on the ground, z height.")]
        public Vector3 From;
        [Tooltip("The other end, metres: x, y on the ground, z height.")]
        public Vector3 To;
        [Tooltip("How far the wire droops at its middle, metres.")]
        [Min(0f)] public float SagMetres = 0.3f;
        [Tooltip("How many bulbs hang on it, end to end.")]
        [Min(1)] public int Bulbs = 10;
        [Tooltip("The colours the bulbs take, repeated in order along the string.")]
        public Color[] Colours = { new Color(1f, 0.25f, 0.25f, 1f), new Color(0.3f, 1f, 0.4f, 1f), new Color(0.3f, 0.5f, 1f, 1f), new Color(1f, 0.82f, 0.25f, 1f) };
        [Tooltip("How big one bulb is drawn, in art pixels (square).")]
        [Min(1)] public int BulbPixels = 2;
        [Tooltip("The material the bulbs are drawn with. An UNLIT sprite material keeps each bulb its own colour " +
                 "whatever light falls on it. Empty = the renderer's default.")]
        public Material BulbMaterial;

        public LitSignScheduleKind Schedule = LitSignScheduleKind.Night;
        [Range(0f, 24f)] public float OpenHour = 17f;
        [Range(0f, 24f)] public float CloseHour = 1f;

        [Tooltip("The one light the whole string casts on the ground under its middle: its strength (0 = none). " +
                 "Its colour is the bulbs' average; its reach is the palette's incandescent default unless set.")]
        [Min(0f)] public float CastStrength = 0.4f;
        [Tooltip("The cast light's reach, metres. 0 = the palette's incandescent default.")]
        [Min(0f)] public float CastReachMetres;

        [Tooltip("Draw order of the bulbs: over the day/night darkness, as a lit sign's glow.")]
        public int GlowSortingOrder = SceneLight.MaxSortingOrder;

        /// <summary>Where bulb <paramref name="i"/> hangs, metres (x, y on the ground, z height): evenly along the
        /// line, drooping by a parabola that is <see cref="SagMetres"/> deep at the middle. Pure.</summary>
        public Vector3 BulbAt(int i)
        {
            float t = Bulbs <= 1 ? 0.5f : i / (float)(Bulbs - 1);
            Vector3 p = Vector3.Lerp(From, To, t);
            p.z -= SagMetres * 4f * t * (1f - t);
            return p;
        }

        /// <summary>Bulb <paramref name="i"/> on the screen plane, metres from the pivot: its height lifts it up the
        /// screen by the ground's own height scale (<see cref="IsoGround.HeightScale"/>). Pure.</summary>
        public Vector2 BulbOnScreen(int i)
        {
            Vector3 p = BulbAt(i);
            return new Vector2(p.x, p.y + p.z * IsoGround.HeightScale);
        }

        /// <summary>Bulb <paramref name="i"/>'s colour: the list repeated in order. White with no list.</summary>
        public Color BulbColour(int i) =>
            Colours == null || Colours.Length == 0 ? Color.white : Colours[((i % Colours.Length) + Colours.Length) % Colours.Length];

        /// <summary>The average of the bulbs' colours, peak channel one: the colour of the string's cast light.</summary>
        public Color AverageColour()
        {
            if (Colours == null || Colours.Length == 0) return Color.white;
            Color sum = Color.black;
            for (int i = 0; i < Colours.Length; i++) sum += Colours[i];
            float peak = Mathf.Max(sum.r, Mathf.Max(sum.g, sum.b));
            return peak > 0f ? new Color(sum.r / peak, sum.g / peak, sum.b / peak, 1f) : Color.white;
        }

        /// <summary>Is it lit at this hour, given the sky's night verdict? Pure.</summary>
        public bool IsLit(float hour, bool isNight) => LitSignSchedule.IsLit(Schedule, hour, isNight, OpenHour, CloseHour);

        /// <summary>Fill from a sidecar record. Throws on a bad id or colour.</summary>
        public void Fill(LitSignSidecar.StringOfLights s)
        {
            if (s == null || string.IsNullOrEmpty(s.id) || !s.id.StartsWith("lights.", StringComparison.Ordinal))
                throw new FormatException($"string lights id '{s?.id}' must start with 'lights.'");
            Id = s.id;
            From = V3(s.fromM); To = V3(s.toM);
            SagMetres = Mathf.Max(0f, s.sagM);
            Bulbs = Mathf.Max(1, s.bulbs);
            var c = new Color[s.colours?.Length ?? 0];
            for (int i = 0; i < c.Length; i++) c[i] = LitSignSidecar.ColourOf(s.colours[i], s.id);
            if (c.Length > 0) Colours = c;
        }

        static Vector3 V3(float[] a) => a == null ? Vector3.zero
            : new Vector3(a.Length > 0 ? a[0] : 0f, a.Length > 1 ? a[1] : 0f, a.Length > 2 ? a[2] : 0f);
    }
}
