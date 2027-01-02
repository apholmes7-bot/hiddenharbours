using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>What a line is for. The order is the order they are put on.</summary>
    public enum DockLineKind { Bow = 0, Stern = 1, Spring = 2 }

    /// <summary>One line of a <see cref="DockLinePlan"/>: which of her fittings goes to which cleat ashore.</summary>
    public readonly struct DockLine
    {
        public readonly DockLineKind Kind;
        /// <summary>Index into the fittings the plan was asked about.</summary>
        public readonly int Fitting;
        public readonly IMooringCleat Ashore;

        public DockLine(DockLineKind kind, int fitting, IMooringCleat ashore)
        {
            Kind = kind;
            Fitting = fitting;
            Ashore = ashore;
        }
    }

    /// <summary>
    /// <b>Which of a boat's own cleats goes to which cleat on the dock.</b> Bow and stern, and a spring on the
    /// biggest. Pure: her fittings in her own metres (+x starboard, +y bow), where she lies and the cleats ashore
    /// go in, the lines come out, in the order they are put on.
    /// <list type="bullet">
    ///   <item>A line starts at a fitting on the side she is tied by, or on her middle line; never from across her.</item>
    ///   <item>It goes out over that side only, so it never crosses her.</item>
    ///   <item>The bow line leads ahead and the stern line astern where the dock allows it, and no two of her
    ///   lines cross each other.</item>
    ///   <item>A hull with one fitting gets one line. No cleat in reach is no line.</item>
    /// </list>
    /// </summary>
    public static class DockLinePlan
    {
        // Within this of her middle line a fitting serves both sides: a samson post, the one stern cleat of a dory.
        private const float MiddleMetres = 0.5f;

        /// <param name="fittings">Her cleats in hull-local plan metres.</param>
        /// <param name="shoreSide">+1 when the dock is to starboard, -1 to port.</param>
        public static void Choose(IReadOnlyList<Vector2> fittings, float lengthMetres, Vector2 place,
                                  float headingDegrees, float shoreSide, IReadOnlyList<IMooringCleat> ashore,
                                  in DockLineSettings settings, List<DockLine> into)
        {
            into.Clear();
            if (fittings == null || ashore == null || fittings.Count == 0) return;
            float side = shoreSide >= 0f ? 1f : -1f;
            DockLineSettings s = settings;

            int bow = End(fittings, side, +1f, -1);
            int stern = End(fittings, side, -1f, bow);
            // One usable fitting, or two at the same end of her, is one line's worth.
            if (bow >= 0 && stern >= 0 && fittings[bow].y - fittings[stern].y < lengthMetres * 0.25f) stern = -1;

            Add(DockLineKind.Bow, bow);
            Add(DockLineKind.Stern, stern);
            if (lengthMetres >= s.SpringFromLengthMetres && into.Count == 2)
                Add(DockLineKind.Spring, Middle(fittings, side, bow, stern));
            return;

            void Add(DockLineKind kind, int fitting)
            {
                if (fitting < 0) return;
                IMooringCleat to = Best(kind, fittings, fitting, place, headingDegrees, side, ashore, s, into);
                if (to != null) into.Add(new DockLine(kind, fitting, to));
            }
        }

        /// <summary>Compass plan: where a hull-local point is in the world with no picture's tilt in it.</summary>
        public static Vector2 ToWorld(Vector2 local, Vector2 place, float headingDegrees)
        {
            float r = headingDegrees * Mathf.Deg2Rad, s = Mathf.Sin(r), c = Mathf.Cos(r);
            return place + new Vector2(local.x * c + local.y * s, -local.x * s + local.y * c);
        }

        /// <summary>The other way: a world point in her own plan metres.</summary>
        public static Vector2 ToLocal(Vector2 world, Vector2 place, float headingDegrees)
        {
            float r = headingDegrees * Mathf.Deg2Rad, s = Mathf.Sin(r), c = Mathf.Cos(r);
            Vector2 d = world - place;
            return new Vector2(d.x * c - d.y * s, d.x * s + d.y * c);
        }

        internal static bool OnSide(Vector2 fitting, float side) => fitting.x * side >= -MiddleMetres;

        private static int End(IReadOnlyList<Vector2> fittings, float side, float end, int not)
        {
            int best = -1;
            for (int i = 0; i < fittings.Count; i++)
            {
                if (i == not || !OnSide(fittings[i], side)) continue;
                if (best < 0) { best = i; continue; }
                float further = (fittings[i].y - fittings[best].y) * end;
                // Level with each other, the one nearer the dock.
                if (further > 0.05f || (further > -0.05f && fittings[i].x * side > fittings[best].x * side)) best = i;
            }
            return best;
        }

        private static int Middle(IReadOnlyList<Vector2> fittings, float side, int bow, int stern)
        {
            float mid = (fittings[bow].y + fittings[stern].y) * 0.5f;
            int best = -1;
            for (int i = 0; i < fittings.Count; i++)
            {
                if (i == bow || i == stern || !OnSide(fittings[i], side)) continue;
                if (best < 0 || Mathf.Abs(fittings[i].y - mid) < Mathf.Abs(fittings[best].y - mid)) best = i;
            }
            // No fitting between them: the spring shares the stern's.
            return best >= 0 ? best : stern;
        }

        internal static IMooringCleat Best(DockLineKind kind, IReadOnlyList<Vector2> fittings, int fitting,
                                          Vector2 place, float heading, float side,
                                          IReadOnlyList<IMooringCleat> ashore, in DockLineSettings s,
                                          IReadOnlyList<DockLine> laid)
        {
            Vector2 from = fittings[fitting];
            // Bow ahead, stern astern, a spring ahead from further aft.
            float lead = kind == DockLineKind.Stern ? -1f : 1f;
            IMooringCleat best = null;
            float least = float.PositiveInfinity;
            for (int i = 0; i < ashore.Count; i++)
            {
                IMooringCleat c = ashore[i];
                if (c == null || c.Side != CleatSide.Shore) continue;
                Vector2 to = ToLocal(c.WorldPosition, place, heading);
                if ((to.x - from.x) * side <= 0f) continue;              // it would lead back over her
                float length = Vector2.Distance(from, to);
                if (length > s.ReachMetres) continue;

                float cost = length + Mathf.Max(0f, -(to.y - from.y) * lead) * s.WrongWayCost;
                bool crosses = false;
                for (int k = 0; k < laid.Count; k++)
                {
                    if (ReferenceEquals(laid[k].Ashore, c)) cost += s.SharedCleatCost;
                    else if (kind != DockLineKind.Spring &&
                             Cross(from, to, fittings[laid[k].Fitting],
                                   ToLocal(laid[k].Ashore.WorldPosition, place, heading))) crosses = true;
                }
                if (crosses || cost >= least) continue;
                least = cost;
                best = c;
            }
            return best;
        }

        private static bool Cross(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            static float Turn(Vector2 o, Vector2 p, Vector2 q) => (p.x - o.x) * (q.y - o.y) - (p.y - o.y) * (q.x - o.x);
            return Turn(a, b, c) * Turn(a, b, d) < 0f && Turn(c, d, a) * Turn(c, d, b) < 0f;
        }
    }
}
