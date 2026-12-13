using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>One frame of wall time, true under a fixed-rate capture.</b> The world clock and the visual movers
    /// that must ignore <c>Time.timeScale</c> (a hit-stop is a feel dip, not a slower world) read
    /// <c>Time.unscaledDeltaTime</c>. That is the REAL seconds the frame took, so when a recording steps the
    /// game at a fixed rate (<c>Time.captureFramerate</c>) and each frame takes far longer than its share of
    /// the video, every such mover races: a gull crossed the frame about 16 times too fast in a 60 fps capture
    /// that rendered at about 4 frames a second. Under a capture the frame's honest length is
    /// <c>Time.captureDeltaTime</c>; outside one it is the unscaled delta, unchanged.
    /// </summary>
    public static class WallFrame
    {
        /// <summary>This frame's wall seconds: the capture step while a fixed-rate capture runs, else the
        /// unscaled delta. Never scaled by <c>Time.timeScale</c>.</summary>
        public static float DeltaSeconds => Pick(Time.captureDeltaTime, Time.unscaledDeltaTime);

        /// <summary>The rule, pure: a positive capture step wins, else the unscaled delta.</summary>
        public static float Pick(float captureDeltaSeconds, float unscaledDeltaSeconds)
            => captureDeltaSeconds > 0f ? captureDeltaSeconds : unscaledDeltaSeconds;
    }
}
