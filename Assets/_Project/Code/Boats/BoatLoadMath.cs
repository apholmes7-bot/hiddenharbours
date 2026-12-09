using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// What the load aboard does to a hull this tick: the factors the helm applies and the offsets the
    /// drawer shows. <see cref="Neutral"/> (nothing aboard, or the policy off) is factors of exactly 1
    /// and offsets of exactly 0, so an empty hull is today's hull bit for bit.
    /// </summary>
    public readonly struct BoatLoadEffect
    {
        /// <summary>The load this effect was resolved for, kg.</summary>
        public readonly float LoadKg;
        /// <summary>Multiplies her drive (engine, oar or sail thrust): her top speed and her push.</summary>
        public readonly float SpeedFactor;
        /// <summary>Multiplies her body's mass and divides its damping: same top speed, longer to reach
        /// it and to lose it, slower into and out of a turn.</summary>
        public readonly float InertiaFactor;
        /// <summary>Multiplies her helm's turning torque (rudder or oar yaw).</summary>
        public readonly float TurnFactor;
        /// <summary>How much deeper she sits, metres, added to her drawn waterline.</summary>
        public readonly float SinkMeters;
        /// <summary>Stern-down trim, degrees, drawn as bow-up pitch.</summary>
        public readonly float TrimDegrees;

        public BoatLoadEffect(float loadKg, float speedFactor, float inertiaFactor, float turnFactor,
                              float sinkMeters, float trimDegrees)
        {
            LoadKg = loadKg;
            SpeedFactor = speedFactor;
            InertiaFactor = inertiaFactor;
            TurnFactor = turnFactor;
            SinkMeters = sinkMeters;
            TrimDegrees = trimDegrees;
        }

        /// <summary>Nothing aboard: every factor exactly 1, every offset exactly 0.</summary>
        public static BoatLoadEffect Neutral => new BoatLoadEffect(0f, 1f, 1f, 1f, 0f, 0f);

        /// <summary>True when this effect changes nothing.</summary>
        public bool IsNeutral => SpeedFactor == 1f && InertiaFactor == 1f && TurnFactor == 1f &&
                                 SinkMeters == 0f && TrimDegrees == 0f;
    }

    /// <summary>
    /// <b>A laden boat is a heavier boat</b> — the pure maths of how the load aboard changes a hull
    /// (design: <c>boats-and-navigation.md</c> §3.5.1; policy:
    /// <see cref="BoatLoadSettings"/>). Allocation-free, no state, no randomness: the same hull and
    /// load give the same effect on every machine (rule 5).
    ///
    /// <para><b>Every function returns its identity for zero load</b> (1 for a factor, 0 for an
    /// offset) by an explicit early return rather than by arithmetic that happens to land there, so
    /// "an empty boat is today's boat" holds exactly in floating point.</para>
    ///
    /// <para><b>Which mass is "her own".</b> <see cref="BoatHullDef.MassKg"/>, the light body mass the
    /// helm already runs on. It is well under a real displacement (see <c>HullWeightSettings</c>), so a
    /// load reads as a larger share of a small boat than of a big one — which is the ladder the game
    /// wants: a dory notices a bucket of fish, a dragger does not.</para>
    /// </summary>
    public static class BoatLoadMath
    {
        /// <summary>
        /// Top-speed factor from power to weight. With power <paramref name="drivePower"/> and a
        /// reference power-to-weight <paramref name="referencePowerPerKg"/> (h), the raw factor is
        /// <c>(P + h·m0) / (P + h·m1)</c>: near 1 for a hull with power to spare, near <c>m0/m1</c> for
        /// one with little. No power figure (a sail) is the plain ratio <c>m0/m1</c>. The raw slowdown
        /// is scaled by <paramref name="strength"/> and floored at <paramref name="minFactor"/>.
        /// Exactly 1 for no load, no hull mass, or zero strength.
        /// </summary>
        public static float SpeedFactor(float drivePower, float hullKg, float loadKg,
                                        float referencePowerPerKg, float strength, float minFactor)
        {
            if (!(loadKg > 0f) || !(hullKg > 0f)) return 1f;
            float s = Mathf.Clamp01(strength);
            if (s <= 0f) return 1f;
            float laden = hullKg + loadKg;
            float p = Mathf.Max(0f, drivePower);
            float h = Mathf.Max(0f, referencePowerPerKg);
            float raw = p > 0f ? (p + h * hullKg) / (p + h * laden) : hullKg / laden;
            float f = 1f - s * (1f - raw);
            return Mathf.Clamp(f, Mathf.Clamp01(minFactor), 1f);
        }

        /// <summary>
        /// Inertia factor: <c>1 + share · load / hull</c>, capped at <paramref name="maxFactor"/>.
        /// Exactly 1 for no load or no hull mass.
        /// </summary>
        public static float InertiaFactor(float hullKg, float loadKg, float share, float maxFactor)
        {
            if (!(loadKg > 0f) || !(hullKg > 0f)) return 1f;
            float f = 1f + Mathf.Max(0f, share) * (loadKg / hullKg);
            return Mathf.Min(f, Mathf.Max(1f, maxFactor));
        }

        /// <summary>
        /// Helm factor: <c>1 − strength · load / (hull + load)</c>, floored at <paramref name="minFactor"/>.
        /// Exactly 1 for no load or no hull mass.
        /// </summary>
        public static float TurnFactor(float hullKg, float loadKg, float strength, float minFactor)
        {
            if (!(loadKg > 0f) || !(hullKg > 0f)) return 1f;
            float f = 1f - Mathf.Clamp01(strength) * (loadKg / (hullKg + loadKg));
            return Mathf.Clamp(f, Mathf.Clamp01(minFactor), 1f);
        }

        /// <summary>
        /// How much deeper the load sinks her (m). The raw figure is Archimedes over her waterplane,
        /// <c>raw = strength · load / (ρ · L · B · C_wp)</c>; the drawn figure eases it into a ceiling
        /// of <paramref name="maxFractionOfDraught"/> of her draught, <c>cap · (1 − e^(−raw / cap))</c>.
        ///
        /// <para><b>Why a curve and not a clamp.</b> A light load reads at the full exaggeration (the
        /// slope at zero is exactly <c>strength</c>), so a first few pots show; a heavy one bends toward
        /// the ceiling, so a deck far past what a small hull should carry deepens her a little more
        /// and never puts her under. A plain clamp either let the light loads vanish or let a small
        /// hull hit her limit at a fraction of a deck and stop answering.</para>
        ///
        /// Exactly 0 for no load or a hull with no waterplane; never above the ceiling; rises with
        /// every kilo.
        /// </summary>
        public static float SinkMeters(float loadKg, float lengthMeters, float halfBeamMeters,
                                       float waterplaneCoefficient, float waterDensity, float strength,
                                       float draughtMeters, float maxFractionOfDraught)
        {
            if (!(loadKg > 0f)) return 0f;
            float area = Mathf.Max(0f, lengthMeters) * 2f * Mathf.Max(0f, halfBeamMeters) *
                         Mathf.Clamp01(waterplaneCoefficient);
            float rho = Mathf.Max(0f, waterDensity);
            float s = Mathf.Max(0f, strength);
            if (!(area > 0f) || !(rho > 0f) || !(s > 0f)) return 0f;
            float raw = s * loadKg / (rho * area);
            float cap = Mathf.Clamp01(maxFractionOfDraught) * Mathf.Max(0f, draughtMeters);
            if (!(cap > 0f)) return 0f;
            return cap * (1f - Mathf.Exp(-raw / cap));
        }

        /// <summary>Stern-down trim (degrees) for a load sink: <c>sink · degreesPerMetre</c>, capped.
        /// Exactly 0 for no sink.</summary>
        public static float TrimDegrees(float sinkMeters, float degreesPerMetre, float maxDegrees)
        {
            if (!(sinkMeters > 0f)) return 0f;
            return Mathf.Min(sinkMeters * Mathf.Max(0f, degreesPerMetre), Mathf.Max(0f, maxDegrees));
        }

        /// <summary>
        /// The drive power, reference and strength that apply to <paramref name="hull"/>, chosen the way
        /// <see cref="BoatController"/> chooses her drive: a sail plan sails (no power figure), an
        /// engine helm motors (<see cref="BoatHullDef.EnginePower"/>, which an engine upgrade raises),
        /// anything else rows (both oars, <c>2 × OarPower</c>).
        /// </summary>
        public static void DriveFor(BoatHullDef hull, in BoatLoadSettings settings,
                                    out float drivePower, out float referencePowerPerKg, out float strength)
        {
            if (hull != null && hull.HasSailPlan)
            {
                drivePower = 0f;
                referencePowerPerKg = 0f;
                strength = settings.SailSpeedStrength;
            }
            else if (hull != null && BoatController.UsesEngineHelm(hull.Propulsion))
            {
                drivePower = hull.EnginePower;
                referencePowerPerKg = settings.EngineReferencePowerPerKg;
                strength = settings.EngineSpeedStrength;
            }
            else
            {
                drivePower = hull != null ? 2f * hull.OarPower : 0f;
                referencePowerPerKg = settings.OarReferencePowerPerKg;
                strength = settings.OarSpeedStrength;
            }
        }

        /// <summary>
        /// Everything the load does to <paramref name="hull"/>. <see cref="BoatLoadEffect.Neutral"/> for
        /// no hull, no load, or the policy off. <paramref name="halfBeamMeters"/> is her half beam from
        /// the one derivation (<see cref="HullPresence.HalfBeamOf"/>); the waterplane coefficient and
        /// water density come from the hull-weight policy so there is one figure for each.
        /// </summary>
        public static BoatLoadEffect Resolve(BoatHullDef hull, float loadKg, float halfBeamMeters,
                                             in BoatLoadSettings settings, in HullWeightSettings weight)
        {
            if (hull == null || !settings.Enabled || !(loadKg > 0f)) return BoatLoadEffect.Neutral;
            float hullKg = hull.MassKg;

            DriveFor(hull, in settings, out float power, out float reference, out float strength);
            float speed = SpeedFactor(power, hullKg, loadKg, reference, strength, settings.MinSpeedFactor);
            float inertia = InertiaFactor(hullKg, loadKg, settings.InertiaShare, settings.MaxInertiaFactor);
            float turn = TurnFactor(hullKg, loadKg, settings.TurnStrength, settings.MinTurnFactor);
            float sink = SinkMeters(loadKg, hull.LengthMeters, halfBeamMeters, weight.WaterplaneCoefficient,
                                    weight.WaterDensityKgPerCubicMeter, settings.DraftStrength,
                                    hull.DraughtMeters, settings.MaxSinkFractionOfDraught);
            float trim = TrimDegrees(sink, settings.SternTrimDegreesPerMetreSink, settings.MaxSternTrimDegrees);
            return new BoatLoadEffect(loadKg, speed, inertia, turn, sink, trim);
        }
    }
}
