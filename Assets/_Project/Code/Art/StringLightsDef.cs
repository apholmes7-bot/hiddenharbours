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
        [Tooltip("How wide one bulb is drawn, in art pixels (native size, never scaled).")]
        [Min(1)] public int BulbPixels = 2;
        [Tooltip("How tall one bulb is drawn, in art pixels. It hangs from the wire, its top row just under it.")]
        [Min(1)] public int BulbHeightPixels = 2;
        [Tooltip("The material the bulbs and the wire are drawn with. An UNLIT sprite material keeps each bulb its " +
                 "own colour whatever light falls on it. Empty = the renderer's default.")]
        public Material BulbMaterial;

        [Tooltip("The wire the bulbs hang on: one art pixel wide, one flat dark tone (no dots, no dither). " +
                 "Alpha 0 = no wire.")]
        public Color WireColour = new Color(0.11f, 0.09f, 0.08f, 1f);
        [Tooltip("Draw order of the wire AT NIGHT: the bulbs' order; its depth (StringLights.WireDepthOffset) puts it " +
                 "after the ground pools, so a pool never lifts its dark tone, and behind the bulbs.")]
        public int WireSortingOrder = SceneLight.MaxSortingOrder;
        [Tooltip("Draw order of the wire BY DAY. 0 = sorted with the world's decor by the ground line under the " +
                 "middle of the wire (a thin overhead prop: whatever stands nearer the camera draws over it).")]
        public int WireDaySortingOrder;

        /// <summary>The wire's daytime draw order for a string whose pivot stands at <paramref name="pivotWorldY"/>:
        /// the record's own, else the decor band's order for the ground line under the wire's middle. Pure.</summary>
        public int DayWireSortingOrder(float pivotWorldY)
        {
            if (WireDaySortingOrder != 0) return WireDaySortingOrder;
            float groundY = pivotWorldY + (From.y + To.y) * 0.5f;
            return YSortSprite.OrderFor(groundY, SortingBands.DecorBase, SortingBands.OrdersPerMetre,
                SortingBands.DecorFloor, SortingBands.DecorCeiling);
        }

        public LitSignScheduleKind Schedule = LitSignScheduleKind.Night;
        [Range(0f, 24f)] public float OpenHour = 17f;
        [Range(0f, 24f)] public float CloseHour = 1f;

        [Tooltip("The one soft light the whole string casts on the ground under its middle: its strength (0 = none). " +
                 "One pool per string, not one per bulb: the ground-pool budget is a handful of lamps near the " +
                 "camera, and a dozen bulb pools would take every slot from the real lamps.")]
        [Min(0f)] public float CastStrength = 0.3f;
        [Tooltip("The colour of the string's one pool: a soft warm white. Alpha 0 = the bulbs' average colour.")]
        public Color CastColour = new Color(1f, 0.88f, 0.68f, 1f);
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

        /// <summary>Where along the wire (0..1) bulb <paramref name="i"/> hangs. Pure.</summary>
        public float BulbT(int i) => Bulbs <= 1 ? 0.5f : i / (float)(Bulbs - 1);

        /// <summary>The wire at <paramref name="t"/> (0..1) on the screen plane, in whole art pixels from the
        /// pivot: the straight line between the ends, drooped by the sag parabola, height lifted by the ground's
        /// height scale. Pure.</summary>
        public Vector2Int WirePixelAt(float t)
        {
            Vector3 p = Vector3.Lerp(From, To, t);
            p.z -= SagMetres * 4f * t * (1f - t);
            const float ppm = RoadFloorMaps.PixelsPerMetre;
            return new Vector2Int(Mathf.RoundToInt(p.x * ppm), Mathf.RoundToInt((p.y + p.z * IsoGround.HeightScale) * ppm));
        }

        /// <summary>
        /// The wire, as the art pixels it covers (from the pivot, screen plane): one pixel wide and unbroken, end
        /// to end, the same pixels every time (pure; built once by <see cref="StringLights"/> when it wakes).
        /// </summary>
        public Vector2Int[] WirePixels()
        {
            Vector2Int a = WirePixelAt(0f), b = WirePixelAt(1f);
            int steps = Mathf.Max(1, Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y)));
            var list = new System.Collections.Generic.List<Vector2Int>(steps + 8);
            Vector2Int prev = a;
            list.Add(a);
            for (int k = 1; k <= steps; k++)
            {
                Vector2Int p = WirePixelAt(k / (float)steps);
                if (p == prev) continue;
                // Close a vertical gap where the droop is steeper than one pixel a step, so the wire never breaks.
                int dir = Math.Sign(p.y - prev.y);
                for (int y = prev.y + dir; dir != 0 && y != p.y; y += dir)
                {
                    var fill = new Vector2Int(prev.x, y);
                    if (!list.Contains(fill)) list.Add(fill);
                }
                if (!list.Contains(p)) list.Add(p);
                prev = p;
            }
            return list.ToArray();
        }

        /// <summary>Bulb <paramref name="i"/> as whole art pixels from the pivot (screen plane): <see cref="BulbPixels"/>
        /// wide and <see cref="BulbHeightPixels"/> tall, centred on the wire under its hanging point, its top row
        /// just below the wire. Pure.</summary>
        public RectInt BulbRect(int i)
        {
            Vector2Int at = WirePixelAt(BulbT(i));
            int w = Mathf.Max(1, BulbPixels), h = Mathf.Max(1, BulbHeightPixels);
            return new RectInt(at.x - w / 2, at.y - h, w, h);
        }

        /// <summary>The colour of the string's one pool: <see cref="CastColour"/>, else the bulbs' average.</summary>
        public Color ResolvedCastColour() =>
            CastColour.a > 0f ? new Color(CastColour.r, CastColour.g, CastColour.b, 1f) : AverageColour();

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
