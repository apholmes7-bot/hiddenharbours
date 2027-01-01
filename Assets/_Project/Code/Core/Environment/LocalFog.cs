using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// An authored bank of fog as the PICTURE and the SOUND need it: where it lies round a region, and how far he can
    /// see in it. Like <see cref="LocalSquall"/> it is never the weather, never saved, and the sim is not read for it.
    /// The bank lies outside up to four straight edges; where two meet its inside corner is rounded, so it is never a
    /// drawn line or a drawn box.
    /// </summary>
    public readonly struct LocalFog
    {
        public const int MaxEdges = 4;
        /// <summary>How far round a corner is taken, metres.</summary>
        public const float CornerMetres = 60f;

        /// <summary>The unit way inshore (x, y) and how far along it the region's edge stands (z), one each.</summary>
        public readonly Vector3 E0, E1, E2, E3;
        public readonly int Edges;
        /// <summary>Metres inside the edge where the bank begins, and how soft its near side is.</summary>
        public readonly float BankMetres, FeatherMetres;
        /// <summary>How much of the bank is left (1 = whole, 0 = lifted).</summary>
        public readonly float Strength01;
        /// <summary>Where he is, and how far round himself he can see, metres.</summary>
        public readonly Vector2 Eyes;
        public readonly float SeeMetres;
        /// <summary>1 = nothing at all can be seen, not his own boat.</summary>
        public readonly float Blind01;
        /// <summary>How far the fog has closed on him (0 clear .. 1 blind): what the ear goes by.</summary>
        public readonly float Close01;
        public readonly Color Tint;
        /// <summary>Where no wisp of it ever lies, whatever the edges say (no size = none).</summary>
        public readonly Rect Clear;

        public LocalFog(Vector3 e0, Vector3 e1, Vector3 e2, Vector3 e3, int edges, float bankMetres, float featherMetres,
                        float strength01, Vector2 eyes, float seeMetres, float blind01, float close01, Color tint, Rect clear = default)
        {
            E0 = e0; E1 = e1; E2 = e2; E3 = e3;
            Edges = Mathf.Clamp(edges, 0, MaxEdges);
            BankMetres = bankMetres;
            FeatherMetres = Mathf.Max(0.01f, featherMetres);
            Strength01 = Mathf.Clamp01(strength01);
            Eyes = eyes;
            SeeMetres = Mathf.Max(0f, seeMetres);
            Blind01 = Mathf.Clamp01(blind01);
            Close01 = Mathf.Clamp01(close01);
            Tint = tint;
            Clear = clear;
        }

        public bool Showing => Edges > 0 && Strength01 > 0f;

        public Vector3 Edge(int i) => i == 0 ? E0 : i == 1 ? E1 : i == 2 ? E2 : E3;

        /// <summary>Metres from <paramref name="at"/> out to the region's edge, the corners rounded. Past it, negative.</summary>
        public float Inside(Vector2 at)
        {
            float d = float.MaxValue;
            for (int i = 0; i < Edges; i++)
            {
                Vector3 e = Edge(i);
                float one = e.x * at.x + e.y * at.y - e.z;
                d = i == 0 ? one : Nearer(d, one);
            }
            return d;
        }

        /// <summary>Whether any wisp of the bank itself can lie at <paramref name="at"/>, its ragged side reaching
        /// <paramref name="ragged"/> metres in past where it begins. What closes round his own boat is not counted.</summary>
        public bool MayLieAt(Vector2 at, float ragged) => Showing && !Clear.Contains(at) && Inside(at) < BankMetres + ragged;

        /// <summary>The way inshore from <paramref name="at"/>, a unit vector: square off a side, slantwise at a corner.</summary>
        public Vector2 Inshore(Vector2 at)
        {
            const float Step = 0.5f;
            var way = new Vector2(Inside(at + new Vector2(Step, 0f)) - Inside(at - new Vector2(Step, 0f)),
                                  Inside(at + new Vector2(0f, Step)) - Inside(at - new Vector2(0f, Step)));
            return way.sqrMagnitude > 1e-8f ? way.normalized : Vector2.up;
        }

        /// <summary>The lesser of two distances, the corner between them rounded off.</summary>
        public static float Nearer(float a, float b)
        {
            float h = Mathf.Max(CornerMetres - Mathf.Abs(a - b), 0f) / CornerMetres;
            return Mathf.Min(a, b) - h * h * CornerMetres * 0.25f;
        }
    }
}
