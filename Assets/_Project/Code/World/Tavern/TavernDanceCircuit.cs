using System;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>The way a couple travels round the dance floor while the band plays</b>, as data on the band
    /// (<see cref="TavernBandDef.Circuit"/>): an oval round the floor's middle, danced counter-clockwise (the line of
    /// dance) with the lead on the inside, the couple facing the way they go and turning with the oval. The oval is
    /// tall and narrow on purpose: going up and down the floor the two stand side by side across the picture, and only
    /// through the short turns at its ends is one partly behind the other (<see cref="TurnPace"/> hurries those).
    /// What is drawn is <see cref="DanceCircuitMath"/>'s pure function of the hour clock (rule 5); nothing is saved.
    /// </summary>
    [Serializable]
    public struct TavernDanceCircuit
    {
        [Tooltip("The oval's middle, in metres from the band's anchor station (x east, y north at the ground's depth " +
                 "scale, as DanceFloor).")]
        public Vector2 CentreFromStation;

        [Tooltip("The oval's half-width (x, across) and half-depth (y, up and down the floor), in ground metres (y " +
                 "before the depth scale). The couple's middle runs on it.")]
        public Vector2 RadiiMetres;

        [Tooltip("How far apart the partners stand, middle to middle, in metres. The kit's couple clips join the " +
                 "inside hands at 0.56 m; a little more keeps two figures apart at the cost of the hands meeting " +
                 "a few centimetres short.")]
        [Min(0f)] public float HoldGapMetres;

        [Tooltip("How long one lap is meant to take, in the band's cycles (two bars each). The evening is cut into a " +
                 "whole number of laps of about this length, so the couple ends where it began.")]
        [Min(1)] public int LoopsPerLap;

        [Tooltip("How much faster the couple goes through the turns at the oval's ends (travelling across the " +
                 "picture, one partner partly behind the other) than up and down its sides. 1 is an even pace.")]
        [Min(1f)] public float TurnPace;

        [Tooltip("Seconds a dancer takes to ease from her spot onto the circuit after she arrives (and after the " +
                 "music starts), and back to it before she leaves (and before the music stops).")]
        [Min(0f)] public float EaseSeconds;

        [Tooltip("Ground metres kept between a dancer's feet point and the dance floor's edge: her body's half " +
                 "width. Held by a content test over a whole lap.")]
        [Min(0f)] public float ClearanceMetres;

        [Tooltip("Fraction of the mean pace added on the strong step and taken back on the two light ones.")]
        [Range(0f, 1f)] public float DownbeatDrive;
        [Tooltip("Highest point of the rise, in art pixels.")]
        [Min(0f)] public float RisePixels;
        [Tooltip("How far the follower's gesture trails the lead, in beats.")]
        [Range(0f, 0.25f)] public float FollowBeats;
        [Tooltip("Maximum inward sway of the couple together, in ground metres.")]
        [Min(0f)] public float SwayMetres;

        /// <summary>True when the circuit is authored: a band without one leaves its dancers on their spots.</summary>
        public bool IsSet => RadiiMetres.x > 0f && RadiiMetres.y > 0f && LoopsPerLap > 0;
    }
}
