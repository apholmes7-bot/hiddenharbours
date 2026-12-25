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
        private const int MostSides = 16;
        private const float SampleMetres = 0.75f, OutStepMetres = 0.25f, CornerStepMetres = 0.1f;
        private const float DryAboveWaterMetres = 0.1f;
        private const float SlackMetres = 1e-3f;

        private readonly Vector2[] _away = new Vector2[MostSides], _reach = new Vector2[MostSides];
        private HullFootprint _lies;

        /// <summary>How many sides something stands close on.</summary>
        public int Sides { get; private set; }

        /// <summary>Look about her once: call when she comes to lie, and now and then while she does.</summary>
        public void Look(in HullFootprint lies, float reach, IHullPresence herself, float waterLevel)
        {
            _lies = lies;
            Sides = 0;
            Vector2 bow = lies.BowDirection, beam = lies.StarboardDirection;
            bool ahead = LookOut(bow, lies.HalfLength, beam, lies.HalfBeam, reach, waterLevel);
            bool astern = LookOut(-bow, lies.HalfLength, beam, lies.HalfBeam, reach, waterLevel);
            bool starboard = LookOut(beam, lies.HalfBeam, bow, lies.HalfLength, reach, waterLevel);
            bool port = LookOut(-beam, lies.HalfBeam, bow, lies.HalfLength, reach, waterLevel);
            // Off a corner of her there is only something to hit if neither side beside it holds her already.
            if (!ahead && !starboard) LookOffTheCorner(lies.Corner(0), bow, beam, reach, waterLevel);
            if (!astern && !starboard) LookOffTheCorner(lies.Corner(1), -bow, beam, reach, waterLevel);
            if (!astern && !port) LookOffTheCorner(lies.Corner(2), -bow, -beam, reach, waterLevel);
            if (!ahead && !port) LookOffTheCorner(lies.Corner(3), bow, -beam, reach, waterLevel);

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
        /// comes nearer to it. <paramref name="away"/> points from it to her. Against a drawn wall her ends reach
        /// as they are drawn, their depth squashed by <paramref name="depthScale"/>: on a slant the end nearest the
        /// wall on the plan is not the one nearest it in the picture.</summary>
        public void KeepOff(Vector2 away, float depthScale = 1f)
        {
            if (Sides >= MostSides || away.sqrMagnitude <= 1e-6f) return;
            Vector2 n = away.normalized;
            _away[Sides] = n;
            _reach[Sides++] = new Vector2(n.x, n.y * depthScale);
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
                Vector2 n = _reach[i];
                float swung = _lies.HalfLength * Mathf.Abs(Vector2.Dot(n, bow)) + _lies.HalfBeam * Mathf.Abs(Vector2.Dot(n, beam));
                if (Vector2.Dot(shift, _away[i]) + HalfWidth(_lies, n) - swung < -SlackMetres) return false;
            }
            return true;
        }

        /// <summary>Does anything stand dry within reach of one of her four sides?</summary>
        private bool LookOut(Vector2 outward, float toTheSide, Vector2 along, float half, float reach, float waterLevel)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(2f * half / SampleMetres));
            for (int i = 0; i <= n; i++)
                for (float d = 0f; d <= reach; d += OutStepMetres)
                {
                    Vector2 p = _lies.Center + outward * (toTheSide + d) + along * Mathf.Lerp(-half, half, i / (float)n);
                    if (!Dry(p, waterLevel)) continue;
                    KeepOff(-outward);
                    return true;
                }
            return false;
        }

        /// <summary>The nearest dry thing out past one corner, a post off her quarter: she comes no nearer to it on
        /// the slant either.</summary>
        private void LookOffTheCorner(Vector2 corner, Vector2 endways, Vector2 sideways, float reach, float waterLevel)
        {
            float nearest = reach * reach;
            Vector2 off = Vector2.zero;
            for (float a = 0f; a <= reach; a += CornerStepMetres)
                for (float b = 0f; b <= reach; b += CornerStepMetres)
                {
                    Vector2 d = endways * a + sideways * b;
                    float far = d.sqrMagnitude;
                    if (far > nearest || (far == nearest && off != Vector2.zero) || !Dry(corner + d, waterLevel)) continue;
                    nearest = far;
                    off = -d;
                }
            KeepOff(off);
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