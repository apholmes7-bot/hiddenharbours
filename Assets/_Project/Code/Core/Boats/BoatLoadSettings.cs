using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>A laden boat is a heavier boat</b> — every dial of how the load aboard changes a hull's
    /// handling and how low she sits, world-wide and tunable in the config (rule 6). The consuming maths is
    /// Boats-side (<c>BoatLoadMath</c>); this block lives in Core beside <see cref="HullWeightSettings"/>
    /// for the same reason that one does: it is policy on the <c>GameConfig</c> and Core cannot
    /// reference Boats.
    ///
    /// <para><b>Zero load is today's boat, exactly.</b> Every effect is a factor of exactly 1 (or an
    /// offset of exactly 0) when nothing is aboard, so an empty hull handles and floats bit for bit
    /// as she did before load existed. <see cref="Enabled"/> off does the same for a laden one.</para>
    ///
    /// <para><b>Cozy by construction.</b> Every effect has a floor (or a ceiling) the load can never
    /// pass: a boat is never slowed below <see cref="MinSpeedFactor"/> of her empty speed, never turns
    /// worse than <see cref="MinTurnFactor"/>, never carries more than <see cref="MaxInertiaFactor"/>
    /// of her empty inertia, and never sinks deeper than <see cref="MaxSinkFractionOfDraught"/> of her
    /// own draught. Overloading slows and deepens her; it never stops her.</para>
    /// </summary>
    [Serializable]
    public struct BoatLoadSettings
    {
        [Tooltip("Master switch. OFF = load is still counted but changes nothing: every hull handles " +
                 "and floats exactly as an empty one.")]
        public bool Enabled;

        [Header("Speed: power to weight (top speed and acceleration)")]
        [Tooltip("Engine hulls: the power-to-weight (design power units per kg) at which added weight " +
                 "costs HALF what it would on an underpowered hull. Speed factor = (P + h·m0) / (P + h·m1) " +
                 "before strength: a hull with plenty of power for her size barely notices a load; a hull " +
                 "with little power feels every kilo. Raise to make power matter less; lower to make a " +
                 "bigger motor shrug off load more. The shipped fleet sits at 0.5 to 2.7 per kg.")]
        [Min(0f)] public float EngineReferencePowerPerKg;

        [Tooltip("How much of that power-to-weight slowdown engine hulls feel (0 = none, 1 = all of it).")]
        [Range(0f, 1f)] public float EngineSpeedStrength;

        [Tooltip("Rowed hulls: the same reference, with both oars' pull as the power (2 × OarPower).")]
        [Min(0f)] public float OarReferencePowerPerKg;

        [Tooltip("How much of the slowdown a rowed hull feels. Gentler than an engine by default: a " +
                 "rower digs in harder with weight aboard.")]
        [Range(0f, 1f)] public float OarSpeedStrength;

        [Tooltip("Sailing hulls (no power figure): the slowdown is the plain weight ratio m0 / m1, " +
                 "scaled by this. Gentle by default: a laden boat stands up to her sail better.")]
        [Range(0f, 1f)] public float SailSpeedStrength;

        [Tooltip("The slowest a load may ever make her, as a share of her empty speed. The cozy floor.")]
        [Range(0.1f, 1f)] public float MinSpeedFactor;

        [Header("Momentum: slower to gather way, slower to lose it, slower to answer the helm")]
        [Tooltip("How much of the load becomes inertia. Inertia factor = 1 + this × load / hull mass. " +
                 "Her top speed is NOT changed by this (that is the speed block's job); she just takes " +
                 "longer to reach it, coasts further when the throttle comes off, and swings into and out " +
                 "of a turn more slowly.")]
        [Min(0f)] public float InertiaShare;

        [Tooltip("The most inertia a load may ever give her, as a multiple of her empty inertia.")]
        [Min(1f)] public float MaxInertiaFactor;

        [Tooltip("How much a load costs her helm's turning authority (0 = none). Turn factor = " +
                 "1 − this × load / (hull + load).")]
        [Range(0f, 1f)] public float TurnStrength;

        [Tooltip("The least turning authority a load may ever leave her, as a share of her empty helm.")]
        [Range(0.1f, 1f)] public float MinTurnFactor;

        [Header("Draft: she sits lower in the water")]
        [Tooltip("Scale on the Archimedes sink (load ÷ (water density × waterplane area), the " +
                 "waterplane taken from GameConfig.HullWeight's coefficient). 1 = the physical figure; " +
                 "above 1 exaggerates it so a few centimetres read on screen. This is the slope for a " +
                 "LIGHT load; a heavy one bends toward the ceiling below (sink = ceiling × (1 − e^(−raw ÷ " +
                 "ceiling))). Raise to make the first pots show more; the ceiling still holds.")]
        [Min(0f)] public float DraftStrength;

        [Tooltip("The ceiling a load's sink bends toward and never reaches, as a share of her own " +
                 "BoatHullDef.DraughtMeters. Keeps the drawn hull inside what her art can show above the " +
                 "water: a small hull's ceiling is small, so no deck can put her under.")]
        [Range(0f, 1f)] public float MaxSinkFractionOfDraught;

        [Tooltip("The flat sea (no displaced water) hides her outside below the drawn sink. This is how " +
                 "far below her deck line (HullMeshDef.WatertightDeckHeightMeters, her cockpit sole) that " +
                 "line always stays, in metres, so the sole is never opened to show the sea through it. " +
                 "The displaced sea keeps her deck dry its own way and does not read this.")]
        [Min(0f)] public float FlatSeaDeckClearanceMeters;

        [Tooltip("How many drawn frames she must have been afloat on the flat sea before the flat sea " +
                 "draws her load (lowered and cut). Covers a region's first frames, before its displaced " +
                 "sea has come up, and a hull just refloated: neither flashes a cut. 0 = at once.")]
        [Min(0)] public int FlatSeaSettleFrames;

        [Tooltip("Stern-down trim per metre of load sink (degrees, drawn as bow-up pitch). A deck load " +
                 "rides aft on a working boat. 0 = she sinks level.")]
        [Min(0f)] public float SternTrimDegreesPerMetreSink;

        [Tooltip("The most stern-down trim a load may give her (degrees).")]
        [Min(0f)] public float MaxSternTrimDegrees;

        [Tooltip("How long the DRAWN sink and trim take to follow a change in load (seconds, one " +
                 "exponential lag) — a pot set down settles her, it does not snap her. Picture only.")]
        [Min(0f)] public float DraftResponseSeconds;

        [Header("What weighs (assumptions until each item carries its own mass)")]
        [Tooltip("ASSUMPTION. What one trap weighs when its TrapDef does not say (TrapDef.MassKg = 0), " +
                 "in kg. 32 kg is a wire lobster trap with ballast; a full deck of 25 to 125 traps is " +
                 "0.8 to 4 t.")]
        [Min(0f)] public float DefaultTrapMassKg;

        [Tooltip("What a litre of fuel in her tank weighs as load, kg. SHIPPED AT 0 (fuel not counted): " +
                 "every powered hull starts brim-full, so any weight here makes no powered boat ever " +
                 "unladen (drawn lower and trimmed from the first frame, and her deck riders and range " +
                 "with her). The real figures, if it is turned on: petrol about 0.74, diesel about 0.84.")]
        [Min(0f)] public float FuelKgPerLitre;

        /// <summary>
        /// The shipped tuning: modest by default, clearly felt at a full deck of traps. On a standard
        /// lobster boat (6.8 t, 7300 power) 125 traps (4 t) cost about 17% of top speed, make her
        /// about 30% slower to gather and lose way, and take about 11% off her helm; an inshore boat
        /// (2.5 t, 2590 power) under the same deck runs at about 67% speed, 80% helm and 1.8× inertia.
        /// </summary>
        public static BoatLoadSettings Default => new BoatLoadSettings
        {
            Enabled = true,
            EngineReferencePowerPerKg = 1f,
            EngineSpeedStrength = 0.75f,
            OarReferencePowerPerKg = 1.5f,
            OarSpeedStrength = 0.6f,
            SailSpeedStrength = 0.5f,
            MinSpeedFactor = 0.6f,
            InertiaShare = 0.5f,
            MaxInertiaFactor = 2f,
            TurnStrength = 0.3f,
            MinTurnFactor = 0.7f,
            DraftStrength = 9f,
            MaxSinkFractionOfDraught = 0.45f,
            FlatSeaDeckClearanceMeters = 0.05f,
            FlatSeaSettleFrames = 30,
            SternTrimDegreesPerMetreSink = 10f,
            MaxSternTrimDegrees = 2f,
            DraftResponseSeconds = 1.5f,
            DefaultTrapMassKg = 32f,
            FuelKgPerLitre = 0f,
        };
    }
}
