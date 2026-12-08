using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>One line of goods on a load</b>: an island good (<see cref="IslandGoodDef"/>, the economy's own
    /// goods table) and how many of its units. A value; the load that holds it owns it.
    /// </summary>
    [Serializable]
    public struct GoodsLine
    {
        public IslandGoodDef Good;
        [Min(0f)] public float Units;

        public GoodsLine(IslandGoodDef good, float units)
        {
            Good = good;
            Units = units;
        }

        /// <summary>The good's stable id, or empty when there is none.</summary>
        public string GoodId => Good != null ? Good.Id : "";
    }

    /// <summary>
    /// <b>Goods carried on something</b> (a pallet now): read-only, by line. Implemented beside
    /// <see cref="ILiftable"/>; a reader asks <c>load as IGoodsLoad</c> without naming the class (rule 4).
    /// FLAG lead-architect: new Core contract (goods on a load).
    /// </summary>
    public interface IGoodsLoad
    {
        int LineCount { get; }
        GoodsLine LineAt(int index);
    }

    /// <summary>
    /// <b>Goods arithmetic</b> off the island goods table. A good's per-unit mass and volume are its daily
    /// figures over its daily units (packaging included, as the table records them), so no second table of
    /// weights exists.
    /// </summary>
    public static class GoodsLoadMath
    {
        /// <summary>Kilograms per unit of <paramref name="good"/>, packaging included; 0 when unknown.</summary>
        public static float KgPerUnit(IslandGoodDef good)
            => good != null && good.DailyUnits > 0f ? good.DailyMassKg / good.DailyUnits : 0f;

        /// <summary>Litres per unit of <paramref name="good"/>; 0 when unknown.</summary>
        public static float LitresPerUnit(IslandGoodDef good)
            => good != null && good.DailyUnits > 0f ? good.DailyVolumeLitres / good.DailyUnits : 0f;

        /// <summary>Total mass and volume of a load's goods.</summary>
        public static MassVolume Total(IGoodsLoad load)
        {
            double kg = 0d, litres = 0d;
            if (load == null) return new MassVolume(0d, 0d);
            for (int i = 0; i < load.LineCount; i++)
            {
                GoodsLine line = load.LineAt(i);
                kg += (double)line.Units * KgPerUnit(line.Good);
                litres += (double)line.Units * LitresPerUnit(line.Good);
            }
            return new MassVolume(kg, litres);
        }

        /// <summary>Units of the good with id <paramref name="goodId"/> on one load.</summary>
        public static float UnitsOf(IGoodsLoad load, string goodId)
        {
            float units = 0f;
            if (load == null || string.IsNullOrEmpty(goodId)) return units;
            for (int i = 0; i < load.LineCount; i++)
            {
                GoodsLine line = load.LineAt(i);
                if (string.Equals(line.GoodId, goodId, StringComparison.Ordinal)) units += line.Units;
            }
            return units;
        }

        /// <summary>
        /// Units of <paramref name="goodId"/> on every load standing on the GROUND whose centre lies inside
        /// the rectangle (a spot on a wharf or at a store door). Loads still on forks are in transit and
        /// count at neither end.
        /// </summary>
        public static float UnitsInArea(IReadOnlyList<ILiftable> loads, Vector2 centre, float heading,
                                        Vector2 halfExtents, string goodId)
        {
            float units = 0f;
            if (loads == null) return units;
            for (int i = 0; i < loads.Count; i++)
            {
                ILiftable l = loads[i];
                if (l == null || !l.IsAlive || l.Support != LoadSupportKind.Ground) continue;
                if (!ForkMath.Contains(centre, heading, halfExtents, l.Position)) continue;
                units += UnitsOf(l as IGoodsLoad, goodId);
            }
            return units;
        }
    }
}
