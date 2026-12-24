using HiddenHarbours.Core;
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

        // A travelling couple shares a drawn origin. Keep each partner's own
        // ground anchor for interaction and depth sorting. One quarter per clip.
        [HideInInspector] public Vector2[] WaltzMiddle = System.Array.Empty<Vector2>();
        [HideInInspector] public Vector2[] WaltzPartner = System.Array.Empty<Vector2>();
        [HideInInspector] public int WaltzBeats;

        public bool TravelsInHold => WaltzBeats > 0 && WaltzMiddle != null && WaltzMiddle.Length > 0
            && WaltzPartner != null && WaltzMiddle.Length == WaltzPartner.Length;

        static Vector2 Turn(Vector2 p, int quarter) => (quarter & 3) switch
        {
            1 => new Vector2(-p.y, p.x),
            2 => -p,
            3 => new Vector2(p.y, -p.x),
            _ => p
        };

        public void WaltzAt(double seconds, out Vector2 anchor, out Vector2 drawStep, out float heading, out float scrub)
        {
            WaltzLoop(seconds * Band.BeatsPerLoop / (Band.LoopSeconds * WaltzBeats),
                out anchor, out drawStep, out heading, out scrub);
        }

        // Presentation only. One full turn spans four clips, so keep the completed
        // quarters as well as the beat within this clip when the listener arrives late.
        public void WaltzPresentation(IMusicClock music, double since, float ease, float depthScale,
            out Vector2 offset, out Vector2 step, out float heading, out float scrub)
        {
            double loops = music != null && music.Playing && music.VenueId == Band.VenueId
                ? music.BeatsSinceStart / WaltzBeats
                : since * Band.BeatsPerLoop / (Band.LoopSeconds * WaltzBeats);
            WaltzLoop(loops, out var anchor, out step, out heading, out scrub);
            var on = Band.Circuit.CentreFromStation + new Vector2(anchor.x, anchor.y * depthScale);
            offset = Vector2.Lerp(OffsetFromStation, on, ease);
            step *= ease;
            heading = Mathf.Repeat(Mathf.LerpAngle(FacingDegrees, heading, ease), 360f);
        }

        void WaltzLoop(double loops, out Vector2 anchor, out Vector2 drawStep, out float heading, out float scrub)
        {
            int lap = (int)System.Math.Floor(loops);
            int quarter = Mathf.RoundToInt(LapStart01 * 4f) + lap;
            int n = WaltzMiddle.Length;
            double sample = (loops - lap) * n;
            int frame = System.Math.Min((int)sample, n - 1);
            int next = (frame + 1) % n;
            Vector2 middle = Turn(WaltzMiddle[frame], quarter);
            Vector2 a = middle + Turn(WaltzPartner[frame], quarter);
            Vector2 b = Turn(WaltzMiddle[next] + WaltzPartner[next], next == 0 ? quarter + 1 : quarter);
            anchor = Vector2.Lerp(a, b, (float)(sample - frame));
            drawStep = middle - anchor;
            heading = Mathf.Repeat(-90f * quarter, 360f);
            scrub = TavernClipSchedule.BeatLoopScrub((frame + 0.5) / n, n);
        }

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
            Vector2 on;
            float h;
            if (TravelsInHold)
            {
                WaltzAt(since, out Vector2 anchor, out _, out h, out _);
                on = c.CentreFromStation + new Vector2(anchor.x, anchor.y * depthScale);
            }
            else DanceCircuitMath.PartnerAt(in c, LapStart01 + since / lap, Role, depthScale, out on, out h);
            offsetFromStation = Vector2.Lerp(OffsetFromStation, on, w);
            headingDegrees = Mathf.Repeat(Mathf.LerpAngle(FacingDegrees, h, w), 360f);
            return true;
        }
    }
}
