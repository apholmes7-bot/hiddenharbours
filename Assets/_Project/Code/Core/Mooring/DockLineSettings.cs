using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// The owner's knobs for a boat's <b>dock lines</b>: bow, stern and (on the biggest) a spring, each from a
    /// fitting of her own to a fitting ashore. How a single line behaves is <see cref="MooringLineSettings"/>.
    /// </summary>
    [Serializable]
    public struct DockLineSettings
    {
        [Header("Which cleats")]
        [Tooltip("How far (m, in plan) from her own fitting a cleat ashore may be for a line to go to it.")]
        [Min(0f)] public float ReachMetres;
        [Tooltip("Boats at least this long (m) get a third line, a spring, as well as bow and stern.")]
        [Min(0f)] public float SpringFromLengthMetres;
        [Tooltip("What each metre of leading the wrong way counts for, against a metre of line: a bow line leads " +
                 "ahead and a stern line astern when there is a cleat there. 0 = simply the nearest cleat.")]
        [Min(0f)] public float WrongWayCost;
        [Tooltip("What sharing a cleat with another of her lines counts for, in metres of line.")]
        [Min(0f)] public float SharedCleatCost;

        [Header("How she lies on two lines")]
        [Tooltip("How far (m) she may still move about on two lines or more. One line alone lets her swing.")]
        [Min(0f)] public float PlayMetres;
        [Tooltip("How fast (m/s) she is hauled in to where she is to lie once the second line is fast.")]
        [Min(0.01f)] public float HaulMetresPerSecond;
        [Tooltip("How far (m) off her berth her lines can still haul her in from.")]
        [Min(0f)] public float HaulFromMetres;
        [Tooltip("How long (s) she lies at rest short of her berth before her skipper leaves the wheel and hauls her in.")]
        [Min(0f)] public float LiesShortSeconds;
        [Tooltip("How fast (degrees per second) two lines straighten her along the dock.")]
        [Min(0f)] public float StraightenDegreesPerSecond;
        [Tooltip("Line given beyond the straight distance (m) when a line first goes on, before it is eased for the tide.")]
        [Min(0f)] public float FirstSlackMetres;

        [Header("Somebody working the lines aboard")]
        [Tooltip("How fast (m/s) a skipper walks his deck and washboard to the next cleat.")]
        [Min(0.1f)] public float WalkMetresPerSecond;
        [Tooltip("How long (s) the step up from the sole to the washboard takes, or down.")]
        [Min(0.05f)] public float ClimbSeconds;
        [Tooltip("How near (m) the fitting the thrower stands.")]
        [Min(0f)] public float StandOffMetres;
        [Tooltip("How long (s) the throw takes.")]
        [Min(0.1f)] public float ThrowSeconds;
        [Tooltip("The part of the throw (0 to 1) at which the line leaves the hand.")]
        [Range(0f, 1f)] public float ReleaseAt01;
        [Tooltip("How long (s) the line is in the air.")]
        [Min(0.05f)] public float FlightSeconds;
        [Tooltip("How high (m) the line rises on its way.")]
        [Min(0f)] public float FlightRiseMetres;
        [Tooltip("A boat put back after a load lies at a berth, and has her lines on, when a cleat ashore is within this far (m) of one of hers.")]
        [Min(0f)] public float BerthedWithinMetres;
        [Tooltip("How near (m) a cleat the player stands to work the line on it.")]
        [Min(0f)] public float HandReachMetres;
        [Tooltip("Under way with her lines still on, at half throttle or more, they slip off after this long (s), so that nobody is left tied up. 0 = they never do.")]
        [Min(0f)] public float PullFreeSeconds;
        [Tooltip("How long (s) taking up the line and turning it on the cleat takes.")]
        [Min(0f)] public float MakeFastSeconds;

        public static DockLineSettings Default => new DockLineSettings
        {
            ReachMetres = 9f,
            SpringFromLengthMetres = 15f,
            WrongWayCost = 0.5f,
            SharedCleatCost = 6f,
            PlayMetres = 0.2f,
            HaulMetresPerSecond = 0.3f,
            HaulFromMetres = 3f,
            LiesShortSeconds = 1f,
            StraightenDegreesPerSecond = 3f,
            FirstSlackMetres = 0.3f,
            WalkMetresPerSecond = 2.4f,
            ClimbSeconds = 0.7f,
            StandOffMetres = 0.45f,
            ThrowSeconds = 0.8f,
            ReleaseAt01 = 0.6f,
            FlightSeconds = 0.5f,
            FlightRiseMetres = 0.9f,
            MakeFastSeconds = 0.7f,
            BerthedWithinMetres = 4f,
            HandReachMetres = 1.3f,
            PullFreeSeconds = 4f,
        };

        /// <summary>The reference values when this block was never written (every number zero).</summary>
        public DockLineSettings OrDefault()
            => ReachMetres > 0f && WalkMetresPerSecond > 0f && ThrowSeconds > 0f ? this : Default;
    }
}
