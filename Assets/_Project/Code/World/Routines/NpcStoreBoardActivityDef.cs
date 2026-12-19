using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>Turning a store's board</b> (2026-12-19: the OPEN/CLOSED board is turned by a person, not by the clock), as
    /// data: where the keeper stands beside her board, the reach she plays there, and the moment in that reach the
    /// board turns. A routine block names it in <see cref="RoutineEntry.Doing"/>; the store's front
    /// (<see cref="StoreFront"/>) reads today's plan for the moment she gets there, and her figure plays the reach as
    /// it happens (<see cref="NpcFigureStand"/>). Both work from the same numbers here, so the board turns at the
    /// frame of the reach that touches it.
    ///
    /// <para>Pure function of her plan and the clock (rule 5): nothing ticks and nothing is saved. On a day her plan
    /// has no such block (a day off, a day away) the front keeps its clock hours.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/NPC Store Board Activity", fileName = "StoreBoardActivity")]
    public sealed class NpcStoreBoardActivityDef : NpcActivityDef
    {
        [Tooltip("The store front whose board this turns (its StoreFrontDef Id, storefront.snake_case).")]
        public string StoreFrontId;

        [Tooltip("On: she turns the board to OPEN (the morning). Off: to CLOSED (closing time).")]
        public bool TurnsToOpen;

        [Tooltip("Where she stands beside the board, in metres from the station her block names (the counter). " +
                 "Outdoors, on the ground in front of the board's turning side.")]
        public Vector2 OffsetFromStation;

        [Tooltip("The way she faces while she stands there (degrees, 0 = north/up the screen, 90 = east): at the board.")]
        [Range(0f, 360f)] public float FacingDegrees = 90f;

        [Tooltip("The clip her skin plays for the turn, already drawn on her rig (no new frames): 'place', both hands " +
                 "forward to about the height of the board's top and back. Her rig's 'reach' is not drawn on the mesh " +
                 "skins the villagers wear, so it is not used.")]
        public string ReachState = "place";

        [Tooltip("How long the reach clip runs, in real seconds: the same as her skin's own length for it (a content " +
                 "test holds the two together), so the board and the hand agree.")]
        [Min(0.05f)] public float ReachSeconds = 0.88f;

        [Tooltip("Real seconds she stands at the board after she gets there before she reaches: long enough to read as " +
                 "stopping, not walking into it.")]
        [Min(0f)] public float ReachDelaySeconds = 0.4f;

        [Tooltip("How far through the reach (0 to 1) her hands are at the board: the frame the board turns on ('place' " +
                 "has them furthest out at half way, the end of its setting down).")]
        [Range(0f, 1f)] public float TurnAtScrub01 = 0.5f;

        /// <summary>She turns a board out of doors only.</summary>
        public override bool ValidAt(bool stationIndoors, out string why)
        {
            why = stationIndoors ? "a store's board stands outside its door; this station is indoors" : null;
            return !stationIndoors;
        }

        /// <summary>Her place beside the board: the station's position plus <see cref="OffsetFromStation"/>, facing it.</summary>
        public override bool TryPlaceAt(in RoutineStationEntry station, out Vector2 position, out float headingDegrees)
        {
            position = station.Position + OffsetFromStation;
            headingDegrees = FacingDegrees;
            return true;
        }

        /// <summary>Real seconds after she arrives that the board turns. Pure.</summary>
        public float TurnSecondsAfterArrival => ReachDelaySeconds + TurnAtScrub01 * ReachSeconds;

        /// <summary>True while she is reaching for the board, <paramref name="secondsSinceArrival"/> real seconds after
        /// she got there, with how far through the reach she is. Pure; allocation-free.</summary>
        public bool TryReachAt(double secondsSinceArrival, out float scrub01)
        {
            double into = secondsSinceArrival - ReachDelaySeconds;
            if (double.IsNaN(into) || into < 0d || into >= ReachSeconds) { scrub01 = float.NaN; return false; }
            scrub01 = Mathf.Clamp01((float)(into / ReachSeconds));
            return true;
        }

        /// <summary>The hour of the day the board turns, given the hour she gets there. Pure.</summary>
        public float TurnHour(float arrivalHour, float secondsPerGameHour) =>
            secondsPerGameHour > 0f
                ? Mathf.Repeat(arrivalHour + TurnSecondsAfterArrival / secondsPerGameHour, RoutineSchedule.HoursPerDay)
                : arrivalHour;
    }
}
