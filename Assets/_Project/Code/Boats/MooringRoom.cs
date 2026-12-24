using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>What stands close about a boat lying at her berth</b>, and how much of a throw it leaves her: the wall
    /// or pier beside her, the ground, the boat ahead or outside. She may move along what is close to her and off
    /// it, and swing as far as that gives her room for; neither end of her ever comes nearer to it than she lies.
    ///
    /// <para>Whatever place she has is the measure: only the change from it is judged, so where a berth or its
    /// picture puts her is not this class's business. Reads the ground, the decks and the hulls on the water;
    /// writes nothing. No allocation after it is made.</para>
    /// </summary>
    public sealed class MooringRoom
    {
        private const int MostSides = 12;
        private const float SampleMetres = 0.75f, OutStepMetres = 0.25f;
        private const float DryAboveWaterMetres = 0.1f;
        private const float SlackMetres = 1e-3f;

        private readonly Vector2[] _away = new Vector2[MostSides];
        private HullFootprint _lies;

        /// <summary>How many sides something stands close on.</summary>
        public int Sides { get; private set; }

        /// <summary>Look about her once: call when she comes to lie, and now and then while she does.</summary>
        public void Look(in HullFootprint lies, float reach, IHullPresence herself, float waterLevel)
        {
            _lies = lies;
            Sides = 0;
            LookOut(lies.BowDirection, lies.HalfLength, lies.StarboardDirection, lies.HalfBeam, reach, waterLevel);
            LookOut(-lies.BowDirection, lies.HalfLength, lies.StarboardDirection, lies.HalfBeam, reach, waterLevel);
            LookOut(lies.StarboardDirection, lies.HalfBeam, lies.BowDirection, lies.HalfLength, reach, waterLevel);
            LookOut(-lies.StarboardDirection, lies.HalfBeam, lies.BowDirection, lies.HalfLength, reach, waterLevel);

            var hulls = HullPresences.Active;
            for (int i = 0; i < hulls.Count; i++)
            {
                IHullPresence other = hulls[i];
                if (other == null || ReferenceEquals(other, herself)) continue;
                HullFootprint o = other.Footprint;
                Vector2 apart = lies.Center - o.Center;
                if (apart.magnitude > lies.HalfLength + o.HalfLength + 2f * reach) continue;   // she may be thrown too
                Vector2 best = Vector2.zero;
                float widest = float.NegativeInfinity;
                for (int k = 0; k < 4; k++)
                {
                    Vector2 axis = k == 0 ? lies.BowDirection : k == 1 ? lies.StarboardDirection
                                 : k == 2 ? o.BowDirection : o.StarboardDirection;
                    float along = Vector2.Dot(apart, axis);
                    float gap = Mathf.Abs(along) - HalfWidth(lies, axis) - HalfWidth(o, axis);
                    if (gap <= widest) continue;
                    widest = gap;
                    best = along >= 0f ? axis : -axis;
                }
                if (widest < 2f * reach) KeepOff(best);
            }
        }

        /// <summary>Something close that no ground or deck shows (a wall drawn away from its place): she never
        /// comes nearer to it. <paramref name="away"/> points from it to her.</summary>
        public void KeepOff(Vector2 away)
        {
            if (Sides < MostSides && away.sqrMagnitude > 1e-6f) _away[Sides++] = away.normalized;
        }

        /// <summary>Cut a throw and a swing (degrees, clockwise) down to what there is room for.</summary>
        public void Fit(ref Vector2 shift, ref float yaw)
        {
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < Sides; i++)
                {
                    float into = Vector2.Dot(shift, _away[i]);
                    if (into < 0f) shift -= _away[i] * into;
                }
            if (!Clear(shift, 0f)) shift = Vector2.zero;   // hemmed in at a sharp corner
            if (Clear(shift, yaw)) return;
            float good = 0f, bad = 1f;
            for (int i = 0; i < 9; i++)
            {
                float mid = 0.5f * (good + bad);
                if (Clear(shift, yaw * mid)) good = mid; else bad = mid;
            }
            yaw *= good;
        }

        private bool Clear(Vector2 shift, float yaw)
        {
            float r = yaw * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            Vector2 b = _lies.BowDirection;
            var bow = new Vector2(b.x * c + b.y * s, b.y * c - b.x * s);
            var beam = new Vector2(bow.y, -bow.x);
            for (int i = 0; i < Sides; i++)
            {
                Vector2 n = _away[i];
                float swung = _lies.HalfLength * Mathf.Abs(Vector2.Dot(n, bow)) + _lies.HalfBeam * Mathf.Abs(Vector2.Dot(n, beam));
                if (Vector2.Dot(shift, n) + HalfWidth(_lies, n) - swung < -SlackMetres) return false;
            }
            return true;
        }

        /// <summary>Does anything stand dry within reach of one of her four sides?</summary>
        private void LookOut(Vector2 outward, float toTheSide, Vector2 along, float half, float reach, float waterLevel)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(2f * half / SampleMetres));
            for (int i = 0; i <= n; i++)
                for (float d = 0f; d <= reach; d += OutStepMetres)
                {
                    Vector2 p = _lies.Center + outward * (toTheSide + d) + along * Mathf.Lerp(-half, half, i / (float)n);
                    if (!Dry(p, waterLevel)) continue;
                    KeepOff(-outward);
                    return;
                }
        }

        private static bool Dry(Vector2 p, float waterLevel)
        {
            ITidalTerrain ground = GameServices.TidalTerrain;
            if (ground != null && ground.ElevationAt(p) > waterLevel + DryAboveWaterMetres) return true;
            return StandableSurfaces.TryGetDeckElevationNow(p, out float deck) && deck > waterLevel + DryAboveWaterMetres;
        }

        private static float HalfWidth(in HullFootprint h, Vector2 axis) =>
            h.HalfLength * Mathf.Abs(Vector2.Dot(axis, h.BowDirection)) + h.HalfBeam * Mathf.Abs(Vector2.Dot(axis, h.StarboardDirection));
    }
}