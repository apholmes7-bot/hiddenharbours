using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>A line to be crossed: a start, a finish or a gate, on the water or ashore. Legal travel crosses from
    /// the right of A->B to its left, between the endpoints.</summary>
    [Serializable]
    public struct RaceLine
    {
        public Vector2 A;
        public Vector2 B;
        public RaceLine(Vector2 a, Vector2 b) { A = a; B = b; }
        public Vector2 Midpoint => (A + B) * 0.5f;
        public Vector2 Forward => new Vector2(-(B - A).y, (B - A).x).normalized;

        /// <summary>The gate of this width whose middle is here and which is ridden through this way.</summary>
        public static RaceLine Across(Vector2 middle, Vector2 forward, float widthMetres)
        {
            Vector2 half = new Vector2(forward.y, -forward.x).normalized * (widthMetres * 0.5f);
            return new RaceLine(middle - half, middle + half);
        }

        /// <summary>Negative to the right of A->B, positive to its left.</summary>
        public float Side(Vector2 point) => (B.x - A.x) * (point.y - A.y) - (B.y - A.y) * (point.x - A.x);

        /// <summary>Half-open crossing the legal way, anywhere along the endless line: landing ON it waits for evidence of
        /// travel beyond it, so a sampled point is credited exactly once. <paramref name="along"/> is 0 at A and 1 at B.</summary>
        public bool Passes(Vector2 from, Vector2 to, out float fraction, out float along)
        {
            fraction = 0f; along = 0f;
            float a = Side(from), b = Side(to);
            if (a > 0f || b <= 0f) return false;
            fraction = a / (a - b);
            Vector2 point = Vector2.LerpUnclamped(from, to, fraction);
            along = Vector2.Dot(point - A, B - A) / (B - A).sqrMagnitude;
            return true;
        }

        /// <summary>The same, between the endpoints.</summary>
        public bool Crosses(Vector2 from, Vector2 to, out float fraction) =>
            Passes(from, to, out fraction, out float along) && along >= 0f && along <= 1f;
    }
}
