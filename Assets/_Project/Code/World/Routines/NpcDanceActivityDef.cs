using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>Which side of a waltzing couple she dances.</summary>
    public enum DanceRole
    {
        Lead = 0,
        Follow = 1,
    }

    /// <summary>
    /// <b>One dancer's spot on the tavern floor</b>, as data: half of a couple's side-by-side waltz balance (the kit's
    /// <c>danceLead</c> and <c>danceFollow</c>: facing the same way, inside hands joined, the follow to the lead's
    /// right). Both halves of a couple carry the same <see cref="CoupleId"/>, face the same way and step on the
    /// band's phase, so they start together on the downbeat.
    ///
    /// <para><b>The couple travels.</b> While the band plays, the pair goes round the floor on the band's circuit
    /// (<see cref="TavernBandDef.Circuit"/>), starting from and ending on this spot, which is the circuit's place at
    /// <see cref="LapStart01"/> (held by a content test). <see cref="TryTravelAt"/> is a pure function of the hour
    /// clock and her own window at the spot.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/NPC Dance Spot", fileName = "DanceSpot")]
    public sealed class NpcDanceActivityDef : NpcBeatLoopActivityDef
    {
        [Tooltip("Lead (the left of the pair) or follow (to the lead's right).")]
        public DanceRole Role;

        [Tooltip("The couple this spot is half of: the lead and the follow share it (couple.snake_case).")]
        public string CoupleId = "";

        [Tooltip("Where on the band's circuit this couple starts and ends the evening, as a share of a lap (0 the " +
                 "oval's east end facing north, 0.5 its west end facing the room). Both halves share it; the spot is " +
                 "the circuit's place there.")]
        [Range(0f, 1f)] public float LapStart01;

        /// <summary>
        /// Where she dances now, in metres from her station, and which way she faces: on the circuit while the band
        /// plays, eased from her spot after she arrives and the music starts and back onto it before she leaves and
        /// the music stops. False (her spot and facing) outside the band's hours, with no circuit, or not yet eased
        /// off the spot. Pure.
        /// </summary>
        public bool TryTravelAt(float hourOfDay, float secondsPerGameHour, float hoursSinceArrival,
                                float hoursUntilDeparture, float depthScale, out Vector2 offsetFromStation,
                                out float headingDegrees)
        {
            offsetFromStation = OffsetFromStation;
            headingDegrees = Mathf.Repeat(FacingDegrees, 360f);
            if (Band == null || !Band.Circuit.IsSet || !(secondsPerGameHour > 0f) || !Band.PlaysAt(hourOfDay))
                return false;
            TavernDanceCircuit c = Band.Circuit;
            double lap = DanceCircuitMath.LapSeconds(in c, Band, secondsPerGameHour);
            if (!(lap > 0d)) return false;
            double since = RoutineSchedule.ElapsedHours(hourOfDay, Band.PlaysFromHour) * (double)secondsPerGameHour;
            double evening = DanceCircuitMath.EveningSeconds(Band, secondsPerGameHour);
            float w = DanceCircuitMath.Ease(since, c.EaseSeconds)
                      * DanceCircuitMath.Ease(evening - since, c.EaseSeconds)
                      * DanceCircuitMath.Ease(hoursSinceArrival * (double)secondsPerGameHour, c.EaseSeconds)
                      * DanceCircuitMath.Ease(hoursUntilDeparture * (double)secondsPerGameHour, c.EaseSeconds);
            if (!(w > 0f)) return false;
            DanceCircuitMath.PartnerAt(in c, LapStart01 + since / lap, Role, depthScale, out Vector2 on, out float h);
            offsetFromStation = Vector2.Lerp(OffsetFromStation, on, w);
            headingDegrees = Mathf.Repeat(Mathf.LerpAngle(FacingDegrees, h, w), 360f);
            return true;
        }
    }
}
