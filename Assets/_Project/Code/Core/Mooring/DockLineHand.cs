using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>What one press at a cleat would do to her lines.</summary>
    public enum DockLinePress { Nothing = 0, Throw = 1, LetGo = 2 }

    /// <summary>The offer a cleat makes to the hand beside it: the press, and the line it is about.</summary>
    public readonly struct DockLineOffer
    {
        public readonly DockLinePress Press;
        public readonly DockLine Line;
        public DockLineOffer(DockLinePress press, DockLine line) { Press = press; Line = line; }
        public static DockLineOffer None => default;
    }

    /// <summary>
    /// <b>One press, one line.</b> The player's side of the docking lines: standing at a cleat with a line of hers
    /// on it, the press lets that line go; at a bare one it throws a line to the cleat the skippers would pick
    /// (<see cref="DockLinePlan"/>). Arithmetic only: who stands where, and the figure doing it, belong to callers.
    /// </summary>
    public static class DockLineHand
    {
        private static readonly IMooringCleat[] Only = new IMooringCleat[1];

        /// <summary>Aboard, beside the fitting <paramref name="fitting"/>.</summary>
        public static DockLineOffer AtHerFitting(int fitting, IReadOnlyList<Vector2> fittings, Vector2 place,
            float headingDegrees, IReadOnlyList<IMooringCleat> ashore, IReadOnlyList<DockLine> on,
            in DockLineSettings settings)
        {
            if (fittings == null || fitting < 0 || fitting >= fittings.Count) return DockLineOffer.None;
            for (int i = 0; i < on.Count; i++)
                if (on[i].Fitting == fitting) return new DockLineOffer(DockLinePress.LetGo, on[i]);

            DockLineKind kind = KindOf(fitting, fittings);
            IMooringCleat best = null;
            float least = float.PositiveInfinity;
            for (int side = -1; side <= 1; side += 2)
            {
                if (!DockLinePlan.OnSide(fittings[fitting], side)) continue;
                IMooringCleat to = DockLinePlan.Best(kind, fittings, fitting, place, headingDegrees, side, ashore,
                                                     settings, on);
                if (to == null) continue;
                float length = Vector2.Distance(DockLinePlan.ToLocal(to.WorldPosition, place, headingDegrees), fittings[fitting]);
                if (length >= least) continue;
                least = length;
                best = to;
            }
            return best == null ? DockLineOffer.None
                                : new DockLineOffer(DockLinePress.Throw, new DockLine(kind, fitting, best));
        }

        /// <summary>On the dock, beside <paramref name="cleat"/>: the fitting of hers nearest it that has no line.</summary>
        public static DockLineOffer AtTheDock(IMooringCleat cleat, IReadOnlyList<Vector2> fittings, Vector2 place,
            float headingDegrees, IReadOnlyList<DockLine> on, in DockLineSettings settings)
        {
            if (cleat == null || fittings == null) return DockLineOffer.None;
            for (int i = 0; i < on.Count; i++)
                if (ReferenceEquals(on[i].Ashore, cleat)) return new DockLineOffer(DockLinePress.LetGo, on[i]);

            Only[0] = cleat;
            Vector2 at = DockLinePlan.ToLocal(cleat.WorldPosition, place, headingDegrees);
            int best = -1;
            float least = float.PositiveInfinity;
            for (int i = 0; i < fittings.Count; i++)
            {
                if (HasALine(i, on)) continue;
                float side = at.x >= fittings[i].x ? 1f : -1f;
                if (!DockLinePlan.OnSide(fittings[i], side)) continue;
                float length = Vector2.Distance(at, fittings[i]);
                if (length >= least) continue;
                if (DockLinePlan.Best(KindOf(i, fittings), fittings, i, place, headingDegrees, side, Only, settings, on) == null)
                    continue;
                least = length;
                best = i;
            }
            return best < 0 ? DockLineOffer.None
                            : new DockLineOffer(DockLinePress.Throw, new DockLine(KindOf(best, fittings), best, cleat));
        }

        /// <summary>Forward half or after half: which of her lines a fitting is for.</summary>
        public static DockLineKind KindOf(int fitting, IReadOnlyList<Vector2> fittings)
        {
            float low = float.PositiveInfinity, high = float.NegativeInfinity;
            for (int i = 0; i < fittings.Count; i++)
            {
                low = Mathf.Min(low, fittings[i].y);
                high = Mathf.Max(high, fittings[i].y);
            }
            return fittings[fitting].y >= (low + high) * 0.5f ? DockLineKind.Bow : DockLineKind.Stern;
        }

        private static bool HasALine(int fitting, IReadOnlyList<DockLine> on)
        {
            for (int i = 0; i < on.Count; i++) if (on[i].Fitting == fitting) return true;
            return false;
        }
    }
}
