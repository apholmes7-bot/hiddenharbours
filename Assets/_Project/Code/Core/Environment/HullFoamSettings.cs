using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// The whole hull makes foam (the owner, 2026-11-02: "i would like the whole hull body to be responsive
    /// to making wake/foam, right now it just comes from stern from moving forward and looks off when going
    /// in reverse"). These are the owner's dials for where a hull churns the water besides her trail: the
    /// end she is driving into the water, and the side she is pushing through it. Presentation only: read
    /// by the foam injector, never by the boat.
    /// </summary>
    [Serializable]
    public struct HullFoamSettings
    {
        [Tooltip("Speed astern, m/s through the water, past which her trail is shed from the bow (the end " +
                 "that now trails), and speed ahead past which it returns to the transom. The gap between " +
                 "the two stops the trail swapping ends while she sits still. Zero uses 0.15.")]
        [Range(0f, 2f)] public float TrailFlipSpeed;

        [Tooltip("Weight of the foam the LEADING end throws (the bow ahead, the transom astern). " +
                 "0 = none, as the game shipped before.")]
        [Range(0f, 2f)] public float LeadWeight;
        [Tooltip("Speed along her length, m/s, at which the leading end's foam saturates. Zero uses 3.")]
        [Range(0f, 12f)] public float LeadSpeedKnee;
        [Tooltip("How far out across her the leading end's foam reaches each side, in half-beams: the bow " +
                 "wave runs aft along her waterline until it is this wide; the transom's bar spans this " +
                 "each side. Zero uses 0.8.")]
        [Range(0f, 2f)] public float LeadSpanHalfBeams;
        [Tooltip("Thickness of the leading end's foam, in half-beams. Zero uses 0.35.")]
        [Range(0f, 1f)] public float LeadRadiusHalfBeams;

        [Tooltip("Weight of the foam along the side she is pushing through the water (sliding, or the " +
                 "outside of a turn). 0 = none, as the game shipped before.")]
        [Range(0f, 2f)] public float SideWeight;
        [Tooltip("Speed sideways through the water, m/s, at which the side's foam saturates. Zero uses 1.2.")]
        [Range(0f, 6f)] public float SideSpeedKnee;
        [Tooltip("Thickness of the side's foam, in half-beams. Zero uses 0.3.")]
        [Range(0f, 1f)] public float SideRadiusHalfBeams;
        [Tooltip("How far toward each end the side's foam reaches, as a share of the half-length. Zero uses 0.7.")]
        [Range(0f, 1f)] public float SideReach;

        [Tooltip("The foam parts round her WATERLINE, which narrows to her stem: the share of her length, " +
                 "from the stem aft, over which it narrows. A wider share is a finer bow. Zero uses 0.35.")]
        [Range(0f, 1f)] public float ContactBowTaper;
        [Tooltip("Half her waterline's width right at the stem, in half-beams (the foam parts round a " +
                 "point there, not a square end). Zero uses 0.12.")]
        [Range(0f, 1f)] public float ContactStemHalfBeams;

        [Tooltip("THE SEA'S FOAM PARTS ROUND HER: how far beyond her waterline the wind's foam streaks are " +
                 "kept clear of her, metres, so a lane breaks round a floating hull instead of running under " +
                 "her. Drawn only. 0 = no clear band (the soft edge below still fades the foam at her side).")]
        [Range(0f, 1f)] public float LaneClearMeters;
        [Tooltip("How far the foam takes to come back beyond that clear band, metres: the soft edge of the " +
                 "parting. 0 with a 0 clear band turns the parting off.")]
        [Range(0f, 1f)] public float LaneClearSoftMeters;

        [Tooltip("Sea state 0..1 at which the sheltered clear band starts and finishes shrinking (smoothstep). Equal values disable the change.")]
        public Vector2 LaneClearSea;
        [Range(0f, 1f)] public float RoughClearShare;

        [Tooltip("Through-water speeds in m/s: still, readable harbour bow, fade starts, normal fast wake.")]
        public Vector4 BowRippleSpeed;

        public float BowRipple(float forwardMps)
        {
            Vector4 v = BowRippleSpeed;
            if (forwardMps <= v.x || forwardMps >= v.w) return 0f;
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(v.x, v.y, forwardMps))
                 * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(v.z, v.w, forwardMps));
        }

        public float RoughContact(float sea01)
        {
            if (LaneClearSea.y <= LaneClearSea.x) return 0f;
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LaneClearSea.x, LaneClearSea.y, sea01));
        }

        public static HullFoamSettings Default => new HullFoamSettings
        {
            TrailFlipSpeed = 0.15f,
            LeadWeight = 0.6f, LeadSpeedKnee = 3f, LeadSpanHalfBeams = 0.8f, LeadRadiusHalfBeams = 0.35f,
            SideWeight = 0.8f, SideSpeedKnee = 1.2f, SideRadiusHalfBeams = 0.3f, SideReach = 0.7f,
            ContactBowTaper = 0.35f, ContactStemHalfBeams = 0.12f,
            LaneClearMeters = 0.08f, LaneClearSoftMeters = 0.06f,
            LaneClearSea = new Vector2(0.4f, 0.55f), RoughClearShare = 0.1f,
            BowRippleSpeed = new Vector4(0.12f, 0.55f, 1.25f, 2f),
        };
    }
}
