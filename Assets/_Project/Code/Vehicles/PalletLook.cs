using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>
    /// <b>Which picture a pallet wears</b> (pure, allocation-free, deterministic). Read off the pallet kind's
    /// data (<see cref="PalletDef.BareFrames"/>, <see cref="PalletDef.LoadLooks"/>,
    /// <see cref="PalletDef.WrappedLoadLook"/>) and the goods on it:
    /// <list type="bullet">
    ///   <item>no goods (no line with units above zero): the bare pallet;</item>
    ///   <item>every good covered by the same look: that look;</item>
    ///   <item>goods of two looks, or any good no look covers: the wrapped fallback;</item>
    ///   <item>full or half: the goods' fill of the pallet's carrier capacity (the fuller of weight and
    ///   volume) against the look's <see cref="PalletLoadLookDef.FullFromFill"/>.</item>
    /// </list>
    /// The answer does not depend on the order of the goods lines.
    /// </summary>
    public static class PalletLook
    {
        /// <summary>
        /// The facing index for a heading, counterclockwise degrees from north, among
        /// <paramref name="facings"/> evenly spaced facings (index 0 = north, counting counterclockwise).
        /// </summary>
        public static int FacingIndex(float headingDegrees, int facings)
        {
            if (facings <= 0) return 0;
            float step = 360f / facings;
            int i = Mathf.RoundToInt(Mathf.Repeat(headingDegrees, 360f) / step) % facings;
            return i < 0 ? i + facings : i;
        }

        /// <summary>True when the load carries no line with units above zero.</summary>
        public static bool IsEmpty(IGoodsLoad load)
        {
            if (load == null) return true;
            for (int i = 0; i < load.LineCount; i++)
                if (load.LineAt(i).Units > 0f) return false;
            return true;
        }

        /// <summary>
        /// The look a pallet of <paramref name="kind"/> wears for <paramref name="load"/>, or null for the bare
        /// pallet (an empty load). Falls back to <see cref="PalletDef.WrappedLoadLook"/>.
        /// </summary>
        public static PalletLoadLookDef LookFor(PalletDef kind, IGoodsLoad load)
        {
            if (kind == null || IsEmpty(load)) return null;
            PalletLoadLookDef chosen = null;
            for (int i = 0; i < load.LineCount; i++)
            {
                GoodsLine line = load.LineAt(i);
                if (line.Units <= 0f) continue;
                PalletLoadLookDef look = LookShowing(kind, line.GoodId);
                if (look == null) return kind.WrappedLoadLook;
                if (chosen == null) chosen = look;
                else if (!ReferenceEquals(chosen, look)) return kind.WrappedLoadLook;
            }
            return chosen ?? kind.WrappedLoadLook;
        }

        /// <summary>The first of the kind's looks that shows <paramref name="goodId"/>, or null.</summary>
        public static PalletLoadLookDef LookShowing(PalletDef kind, string goodId)
        {
            if (kind == null || kind.LoadLooks == null) return null;
            for (int i = 0; i < kind.LoadLooks.Length; i++)
            {
                PalletLoadLookDef look = kind.LoadLooks[i];
                if (look != null && look.Shows(goodId)) return look;
            }
            return null;
        }

        /// <summary>
        /// How full the load is, 0..: the fuller of its weight over the carrier's weight capacity and its
        /// volume over the carrier's volume capacity. 0 with no carrier or no capacity.
        /// </summary>
        public static float Fill(CarrierDef carrier, IGoodsLoad load)
        {
            if (carrier == null) return 0f;
            MassVolume total = GoodsLoadMath.Total(load);
            double byKg = carrier.CapacityKg > 0f ? total.MassKg / carrier.CapacityKg : 0d;
            double byLitres = carrier.CapacityLitres > 0f ? total.VolumeLitres / carrier.CapacityLitres : 0d;
            return (float)Math.Max(byKg, byLitres);
        }

        /// <summary>The picture a pallet of <paramref name="kind"/> carrying <paramref name="load"/> wears at
        /// <paramref name="headingDegrees"/>, or null when the data holds none.</summary>
        public static Sprite PictureFor(PalletDef kind, IGoodsLoad load, float headingDegrees)
        {
            if (kind == null) return null;
            PalletLoadLookDef look = LookFor(kind, load);
            Sprite[] frames = look == null
                ? kind.BareFrames
                : look.FramesFor(Fill(kind.Carrier, load) >= look.FullFromFill);
            if (frames == null || frames.Length == 0) return null;
            return frames[FacingIndex(headingDegrees, frames.Length)];
        }

        /// <summary>
        /// The sorting order of a pallet standing (or carried) over <paramref name="groundY"/>: the decor band's
        /// own Y-sort (ADR 0032, the rule every <c>YSortSprite</c> follows), so a person walks in front of and
        /// behind it by where it stands. A raised pallet keeps the order of the ground under it.
        /// </summary>
        public static int OrderAt(float groundY)
        {
            int order = Mathf.RoundToInt(SortingBands.DecorBase - groundY * SortingBands.OrdersPerMetre);
            return Mathf.Clamp(order, SortingBands.DecorFloor, SortingBands.DecorCeiling);
        }
    }
}
