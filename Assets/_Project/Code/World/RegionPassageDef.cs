using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>An off-stage way between two regions</b>: a lift, a boat run, a road nobody walks on screen. The
    /// counterpart of <see cref="RegionCrossingDef"/> for travel that is not drawn: a routine block that changes
    /// region over a passage leaves at its departure hour, is in neither region for
    /// <see cref="TravelMinutes"/> game minutes, and then steps ashore at the far end's
    /// <see cref="StationA"/>/<see cref="StationB"/> and walks to its station from there.
    ///
    /// <para><b>The travel rule, all of it data.</b> Leaving region X for region Y at hour <c>d</c>: in X up to
    /// <c>d</c> (at X's landing by then, when X names one), in transit for <see cref="TravelMinutes"/>, in Y from
    /// <c>d + TravelMinutes</c>, at Y's landing. Nothing is saved; where somebody is stays a pure function of the
    /// routine, the world seed and the clock (rule 5). See <see cref="RoutineLegs"/>.</para>
    ///
    /// <para><b>A landing left empty</b> means travellers come and go from wherever the routine already has them
    /// in that region, which must then be a place out of sight (their home). A region a routine VISITS must name
    /// a landing, or the visitor would appear at the visited station in view (RegionVisitContentTests).</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Region Passage", fileName = "RegionPassage")]
    public class RegionPassageDef : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id, append-only (passage.snake_case, e.g. passage.nine_mile_creek_st_peters_evening).")]
        public string Id = "passage.example";

        [Tooltip("One line on how they get over, for the owner reading the asset. Authoring note only.")]
        public string Why = "";

        [Header("Ends (either way round)")]
        [Tooltip("One region it joins (region.snake_case).")]
        public string RegionA = "";

        [Tooltip("Where, in RegionA's station table, a traveller by this passage steps ashore and sets off from. " +
                 "EMPTY: they come and go from wherever they are in RegionA, which must be out of sight.")]
        public string StationA = "";

        [Tooltip("The other region it joins (region.snake_case).")]
        public string RegionB = "";

        [Tooltip("Where, in RegionB's station table, a traveller by this passage steps ashore and sets off from. " +
                 "EMPTY: they come and go from wherever they are in RegionB, which must be out of sight.")]
        public string StationB = "";

        [Header("Feel (rule 6)")]
        [Tooltip("Game minutes in transit, each way: the time they are in neither region.")]
        [Min(0f)] public float TravelMinutes = 20f;

        [Header("Stepping ashore (presentation only)")]
        [Tooltip("ON: a traveller who steps ashore at a landing the player's camera is looking at is not drawn " +
                 "there out of nothing. They are kept out of sight until their walk takes them out of the view, or " +
                 "through a door, and are drawn from then on. Where they ARE is unchanged; only the drawing waits.")]
        public bool ArriveOutOfSight = true;

        [Tooltip("How far outside the camera's view, in metres, a traveller's feet must be before they are " +
                 "drawn, so a head or a shoulder is not drawn at the screen's edge.")]
        [Min(0f)] public float OutOfSightMarginMetres = 2f;

        /// <summary>The time in transit, in game hours.</summary>
        public double TravelHours => Mathf.Max(0f, TravelMinutes) / 60d;

        /// <summary>True when this passage joins <paramref name="from"/> and <paramref name="to"/>, either way
        /// round. <paramref name="reversed"/> is true when the trip runs from B to A.</summary>
        public bool Joins(string from, string to, out bool reversed)
        {
            reversed = false;
            if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to) || from == to) return false;
            if (from == RegionA && to == RegionB) return true;
            if (from == RegionB && to == RegionA) { reversed = true; return true; }
            return false;
        }

        /// <summary>The landing in <paramref name="regionId"/>: the station travellers step ashore at and set off
        /// from there, or empty (they come and go out of sight, from wherever they are).</summary>
        public string LandingIn(string regionId)
        {
            if (regionId == RegionA) return StationA ?? string.Empty;
            if (regionId == RegionB) return StationB ?? string.Empty;
            return string.Empty;
        }

        /// <summary>True when one end of this passage is <paramref name="regionId"/>.</summary>
        public bool Touches(string regionId) =>
            !string.IsNullOrEmpty(regionId) && (regionId == RegionA || regionId == RegionB);
    }
}
