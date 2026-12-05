using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Economy
{
    /// <summary>
    /// <b>The NPC fleet's landings as a price factor</b> (plan slice S7). Pure: the same landings, day,
    /// category, demand and settings give the same factor, so the price is a recomputed function of
    /// <c>(worldSeed, day)</c> and the player's own sales, never a saved number (rule 5).
    ///
    /// <para>The pressure on day d is the landings of the <see cref="NpcLandingMarketSettings.CarryDays"/>
    /// days before it, yesterday at full weight and each older day weighted by
    /// <see cref="NpcLandingMarketSettings.CarryFraction"/> once more. Day d's own landings never count on
    /// day d: the boats sell in the afternoon and the market answers on the next day's settle.</para>
    /// </summary>
    public static class NpcLandingPressure
    {
        /// <summary>The carried landing pressure (animals) of <paramref name="category"/> at
        /// <paramref name="port"/> on <paramref name="dayIndex"/>. <paramref name="scratch"/> is reused and
        /// cleared, so a caller that keeps one allocates nothing per call.</summary>
        public static float Pressure(INpcFleetLandings landings, string port, FishCategory category, int dayIndex,
                                     in NpcLandingMarketSettings settings, List<NpcFleetLanding> scratch)
        {
            if (landings == null || string.IsNullOrEmpty(port) || scratch == null) return 0f;
            int days = Mathf.Clamp(settings.CarryDays, 1, 14);
            float carry = Mathf.Clamp01(settings.CarryFraction);
            float weight = 1f;
            float pressure = 0f;
            for (int k = 1; k <= days; k++)
            {
                int day = dayIndex - k;
                if (day < 0) break;   // nothing was landed before the game began
                scratch.Clear();
                landings.LandingsOn(day, scratch);
                int units = 0;
                for (int i = 0; i < scratch.Count; i++)
                {
                    NpcFleetLanding l = scratch[i];
                    if (l.Category == category && l.Count > 0 && string.Equals(l.Port, port))
                        units += l.Count;
                }
                pressure += units * weight;
                weight *= carry;
            }
            scratch.Clear();
            return pressure;
        }

        /// <summary>The multiplier the landing pressure puts on a price: <c>(1 + k·B/D) / (1 + k·P/D)</c>,
        /// clamped to <c>[1 - MaxPriceDip, 1 + MaxPriceLift]</c>. Exactly 1 with no pressure and no baseline.</summary>
        public static float PriceFactor(float pressure, float baseline, float demand, in NpcLandingMarketSettings settings)
        {
            if (!settings.Enabled) return 1f;
            float k = Mathf.Max(0f, settings.SupplyPerLandedUnit);
            float d = Mathf.Max(MarketMath.MinDemand, demand);
            float p = Mathf.Max(0f, pressure);
            float b = Mathf.Max(0f, baseline);
            if (p == b) return 1f;   // bit-exact neutral: an ordinary day leaves the old price untouched
            float raw = (1f + k * b / d) / (1f + k * p / d);
            float min = 1f - Mathf.Clamp(settings.MaxPriceDip, 0f, 0.9f);
            float max = 1f + Mathf.Clamp01(settings.MaxPriceLift);
            return Mathf.Clamp(raw, min, max);
        }

        /// <summary>Both steps at once: the factor <paramref name="category"/> fetches at
        /// <paramref name="port"/> on <paramref name="dayIndex"/>.</summary>
        public static float FactorOn(INpcFleetLandings landings, string port, FishCategory category, int dayIndex,
                                     float demand, in NpcLandingMarketSettings settings, List<NpcFleetLanding> scratch)
        {
            if (!settings.Enabled) return 1f;
            float pressure = Pressure(landings, port, category, dayIndex, in settings, scratch);
            return PriceFactor(pressure, settings.BaselineFor(category), demand, in settings);
        }
    }
}
