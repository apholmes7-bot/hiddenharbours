using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>One category's ordinary daily landing at the port: landings below it lift the price.</summary>
    [Serializable]
    public struct NpcLandingBaseline
    {
        public FishCategory Category;
        [Tooltip("Animals of this category the fleet lands on an ordinary day. A day below this lifts the " +
                 "price a little (up to Max Price Lift); a day above it dips it.")]
        [Min(0f)] public float UnitsPerDay;

        public NpcLandingBaseline(FishCategory category, float unitsPerDay)
        {
            Category = category;
            UnitsPerDay = unitsPerDay;
        }
    }

    /// <summary>
    /// <b>How the NPC fleet's landings move the Nine Mile Creek market</b> (plan slice S7), one block on
    /// <see cref="GameConfig"/> the owner tunes. The market reads the fleet's recent landings per category,
    /// turns them into a price factor and multiplies it into what the buyer pays. The factor is recomputed
    /// from <c>(worldSeed, day)</c>, never saved.
    ///
    /// <para>The factor is <c>(1 + k·B/D) / (1 + k·P/D)</c>, where P is the carried landing pressure (the
    /// last <see cref="CarryDays"/> days' landings, each older day weighted by <see cref="CarryFraction"/>
    /// again), B the category's baseline, D the category's demand and k <see cref="SupplyPerLandedUnit"/>.
    /// It is clamped to <c>[1 - MaxPriceDip, 1 + MaxPriceLift]</c>. With no landings and no baseline it is
    /// exactly 1, so the price is bit-for-bit the old one.</para>
    ///
    /// <para>Only yesterday and earlier count: a day's landings reach the counter in the afternoon, and the
    /// market moves on the next day's settle (the day tick). Nothing is anticipated.</para>
    /// </summary>
    [Serializable]
    public struct NpcLandingMarketSettings
    {
        [Tooltip("Do the NPC fleet's landings move the Nine Mile Creek market at all? OFF = the old prices.")]
        public bool Enabled;

        [Tooltip("The port, as a region scene name, whose landings move the Nine Mile Creek market.")]
        public string NineMileCreekPort;

        [Tooltip("Elasticity: how much one landed animal weighs against the market's demand, as supply. " +
                 "Higher = a big landing day dips the price harder (still never past Max Price Dip).")]
        [Min(0f)] public float SupplyPerLandedUnit;

        [Tooltip("The cap on the dip: the most the fleet's landings can take off a price (0.25 = a quarter " +
                 "at most). The player's own glut and the market floor still apply on top.")]
        [Range(0f, 0.9f)] public float MaxPriceDip;

        [Tooltip("The cap on the lift: the most a thin landing week can add to a price, against a category " +
                 "baseline. Nothing lifts while no baseline is listed.")]
        [Range(0f, 1f)] public float MaxPriceLift;

        [Tooltip("How many past days of landings still weigh on the price (1 = yesterday only).")]
        [Range(1, 14)] public int CarryDays;

        [Tooltip("How much of a day's landing pressure is still felt one day later (0..1).")]
        [Range(0f, 1f)] public float CarryFraction;

        [Tooltip("Per-category ordinary landings. Empty = the fleet only ever dips prices, never lifts them.")]
        public NpcLandingBaseline[] Baselines;

        /// <summary>The shipped starting numbers (the owner tunes them).</summary>
        public static NpcLandingMarketSettings Default => new NpcLandingMarketSettings
        {
            Enabled = true,
            NineMileCreekPort = "NineMileCreek",
            SupplyPerLandedUnit = 0.02f,   // 50 lobster landed against demand 1 halves the raw factor
            MaxPriceDip = 0.25f,           // the fleet never takes more than a quarter off
            MaxPriceLift = 0.15f,
            CarryDays = 3,
            CarryFraction = 0.5f,
            Baselines = Array.Empty<NpcLandingBaseline>(),
        };

        /// <summary>The category's baseline, 0 when none is listed.</summary>
        public float BaselineFor(FishCategory category)
        {
            if (Baselines == null) return 0f;
            for (int i = 0; i < Baselines.Length; i++)
                if (Baselines[i].Category == category) return Mathf.Max(0f, Baselines[i].UnitsPerDay);
            return 0f;
        }
    }
}
