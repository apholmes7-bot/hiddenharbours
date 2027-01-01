using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Environment
{
    /// <summary>
    /// Pure, deterministic weather from (seed, time): wind vector, sea state and fog. Uses
    /// hash-based value noise so it is smooth and fully reproducible — no UnityEngine.Random,
    /// nothing saved. See design/time-tides-weather.md and tech-architecture.md §1.
    ///
    /// <para>VS-05 — the wind is a smooth FIELD: a region's <b>prevailing</b> wind (a gentle SW'ly
    /// over Coddle Cove) that wanders on a slow channel, with faster <b>gusts</b> layered on top,
    /// and - since the owner's 2026-09-09 ruling - a much slower, skewed WEATHER-SYSTEM channel on
    /// <see cref="WindProfile"/> (not GameConfig), mirroring how <see cref="TideProfile"/> carries
    /// per-region tide character. Same <c>(totalSeconds, seed, profile)</c> → identical wind.</para>
    /// </summary>
    public static class WeatherModel
    {
        /// <summary>
        /// Full weather sample for a region. <paramref name="wind"/> selects the prevailing-wind
        /// character; the thick air reads <see cref="GameConfig.BaseFogBias"/> /
        /// <see cref="GameConfig.WeatherChangeHours"/> (unchanged).
        /// </summary>
        public static void Sample(double totalSeconds, WeatherSeeds seed, GameConfig cfg, WindProfile wind,
                                  out Vector2 windVector, out SeaState sea, out float visibility)
        {
            double secondsPerHour = cfg.SecondsPerDay / 24.0;

            windVector = SampleWind(totalSeconds, seed, secondsPerHour, wind);
            sea = SeaFromWind(windVector.magnitude);

            visibility = View(totalSeconds, in seed, cfg, AirClarity(totalSeconds, in seed, cfg));
        }

        /// <summary>The thick air that cloud, rain and thunder are made of, 1 clear .. 0 thick: an independent slow
        /// channel, biasable from config. It is not how far he can see (<see cref="View"/>).</summary>
        public static float AirClarity(double totalSeconds, in WeatherSeeds seed, GameConfig cfg)
        {
            double hours = totalSeconds / (cfg.SecondsPerDay / 24.0);
            float thickN = Channel(hours, Mathf.Max(0.1f, cfg.WeatherChangeHours), 911.0f, in seed) * 0.5f + 0.5f; // 0..1
            return 1f - Mathf.Clamp01(cfg.BaseFogBias + seed.SeasonAt(hours).Fog + (thickN - 0.5f));
        }

        /// <summary>How far he can see, 0..1: clear but for a foggy day's fog (<see cref="FogDaySettings"/>) and the haze
        /// of thick air.</summary>
        public static float View(double totalSeconds, in WeatherSeeds seed, GameConfig cfg, float airClarity)
        {
            double hours = totalSeconds / (cfg.SecondsPerDay / 24.0);
            return cfg.FogDays.View01(cfg.FogDays.Fog01(hours, in seed, cfg.DaysPerSeason, cfg.StartDayOfYear), airClarity);
        }

        /// <summary>
        /// Backwards-compatible overload using the greybox <see cref="WindProfile.CoddleCove"/>
        /// (the only region in M1). Callers that want a specific region pass a profile.
        /// </summary>
        public static void Sample(double totalSeconds, WeatherSeeds seed, GameConfig cfg,
                                  out Vector2 windVector, out SeaState sea, out float visibility)
            => Sample(totalSeconds, seed, cfg, WindProfile.CoddleCove, out windVector, out sea, out visibility);

        /// <summary>
        /// The deterministic wind field (VS-05): prevailing direction + a slow wander, plus a faster
        /// gust octave (with a small veer), plus the world's weather-system channel. Pure and engine-light (no
        /// GameConfig, no state) so it is trivially EditMode-testable and cheap at the 4 Hz tick.
        /// Smooth in time (value noise with a smoothstep fade — C1, so it never pops).
        /// </summary>
        /// <param name="totalSeconds">Master clock value (in-game seconds).</param>
        /// <param name="seed">The world's weather seeds, or one plain seed — the only entropy source (no hidden RNG).</param>
        /// <param name="secondsPerHour">In-game seconds per in-game hour (<c>GameConfig.SecondsPerHour</c>).</param>
        /// <param name="p">Region wind character. A default/unset profile heals to Coddle Cove.</param>
        public static Vector2 SampleWind(double totalSeconds, WeatherSeeds seed, double secondsPerHour, WindProfile p)
        {
            float strength = Blow(totalSeconds / System.Math.Max(1e-6, secondsPerHour), in seed, ref p, out float dirRad);
            return new Vector2(Mathf.Cos(dirRad), Mathf.Sin(dirRad)) * strength;
        }

        /// <summary>The strength alone (m/s) of <see cref="SampleWind"/>, at an in-game hour from the start of the
        /// game: the one read a look over whole seasons needs (<see cref="SeedWeather"/>).</summary>
        public static float WindStrength(double hours, in WeatherSeeds seed, in WindProfile law)
        {
            WindProfile p = law;
            return Blow(hours, in seed, ref p, out _);
        }

        private static float Blow(double hours, in WeatherSeeds seed, ref WindProfile p, out float dirRad)
        {
            if (p.CalmMaxStrength <= 0f) p = WindProfile.CoddleCove;   // heal a default/unset profile

            // Slow channel: the prevailing wander + the strength swell.
            float slowHours = Mathf.Max(0.01f, p.ChangeHours);
            float dirN = Channel(hours, slowHours, 17.0f, in seed);      // [-1, 1]
            float strN = Channel(hours, slowHours, 137.0f, in seed);     // [-1, 1]

            // Fast channel: the gusts (and a small direction veer that rides with them).
            float gustN = Channel(hours, Mathf.Max(0.01f, p.GustChangeHours), 523.0f, in seed);    // [-1, 1]

            // 🔴 WEATHER-SYSTEM channel (owner ruling 2026-09-09: every rung reachable). A gale is
            // not a big gust; it is a depression walking through, so it gets its own channel: much
            // slower than the other two, and SKEWED by SystemShape so it rests at zero most of the
            // time and occasionally builds for hours. That is what puts Gale and Storm on the map
            // without making the average day rough.
            float systemFactor = WeatherSystemFactor(hours, in seed);

            dirRad = p.PrevailingDirectionDeg * Mathf.Deg2Rad
                         + dirN  * p.DirectionWanderDeg * Mathf.Deg2Rad
                         + gustN * p.GustVeerDeg        * Mathf.Deg2Rad;

            SeasonWeather season = seed.SeasonAt(hours);
            float strength = (p.MeanStrength
                           + strN  * p.StrengthVariability
                           + gustN * p.GustStrength) * season.Wind
                           + systemFactor * Mathf.Max(0f, p.SystemStrength) * season.Storm;
            // The ceiling is a RAIL, not the tuning (see WindProfile.CalmMaxStrength): the law's own
            // amplitudes are what decide the weather. Through M1 this clamp never once bound.
            strength = Mathf.Clamp(strength, 0f,
                                   p.CalmMaxStrength > 0f ? p.CalmMaxStrength : float.MaxValue);
            return strength;
        }

        /// <summary>
        /// 🔴 <b>The world's weather-system channel, in [0, 1]</b> — how far through a passing
        /// depression the world is right now. A region multiplies this by its own
        /// <see cref="WindProfile.SystemStrength"/> and adds it to the wind; nothing else about it is
        /// local.
        ///
        /// <para>⚠️ <b>Deliberately WORLD-level.</b> One noise stream per world seed, one shape,
        /// shared by every region — so at the same <c>(seed, gameTime)</c> two regions differ only
        /// by their scale. A per-region stream would let Nine Mile Creek blow a gale while St Peters,
        /// ten kilometres away on the same island, lay glass.</para>
        ///
        /// <para><b>Skewed on purpose.</b> The raw noise is symmetric in [-1, 1]; taking only its
        /// positive half and raising it to <see cref="SystemShape"/> leaves the channel at or near
        /// zero for most of a week and building for hours when a system does come through. A
        /// symmetric channel would have made the average day rough, which is not what P5 asks for.
        /// Pure in <c>(seed, hours)</c>: no accumulator, no state, nothing saved (rule 5).</para>
        /// </summary>
        public static float WeatherSystemFactor(double hours, in WeatherSeeds seed)
        {
            float n = Channel(hours, SystemChangeHours, 313.0f, in seed);   // [-1, 1], the world's own stream
            return Mathf.Pow(Mathf.Max(0f, n), SystemShape);      // [0, 1], resting at 0
        }

        /// <summary>In-game hours a weather system takes to build and pass — the third channel's
        /// timescale. Slow against the 6 h strength swell and the 0.4 h gusts, so a blow is an event
        /// with a shape rather than a flicker. World-level: NOT per region.</summary>
        public const float SystemChangeHours = 16f;

        /// <summary>How SKEWED the system channel is. 1 would make weather systems as common as their
        /// absence; higher leaves the channel resting at zero and makes a real blow an occasional
        /// event. World-level: NOT per region, so every region agrees about what day it is.</summary>
        public const float SystemShape = 2.4f;

        // The wind-strength (m/s) band edges of the canon sea-state scale (rough Beaufort-ish).
        // SeaBandEdges[k] is where the enum flips from state k-1 to state k; the LAST edge is where
        // Storm begins. Shared by BOTH SeaFromWind (the stepped enum, gameplay gates + the HUD readout)
        // and SeaState01 (the continuous presentation axis) so the two can never drift apart.
        private static readonly float[] SeaBandEdges = { 0f, 0.5f, 2f, 4f, 6f, 8f, 11f, 14f };

        /// <summary>Map wind strength (m/s) to the canon sea-state scale (rough Beaufort-ish).
        /// STEPPED by design — gameplay gates (e.g. <c>MaxSafeSeaState</c>) and the HUD readout want
        /// discrete bands. Presentation consumers (chop, palette, dim, mist, wake) must use the
        /// continuous <see cref="SeaState01"/> instead so the look never pops at a band edge.</summary>
        public static SeaState SeaFromWind(float strength)
        {
            for (int k = 1; k < SeaBandEdges.Length; k++)
                if (strength < SeaBandEdges[k]) return (SeaState)(k - 1);
            return SeaState.Storm;
        }

        /// <summary>
        /// The CONTINUOUS sea-state axis (0..1): the piecewise-linear inverse of the
        /// <see cref="SeaFromWind"/> thresholds. Monotonic in wind strength, clamped to [0, 1], and it
        /// equals the enum's normalised value (<c>(int)state / 7</c>) EXACTLY at every band edge — so
        /// converting a consumer from <c>(int)SeaFromWind(w)/7</c> to this is a pure de-quantization:
        /// identical output at the enum's flip points, smooth in between, no re-tune. Above the Storm
        /// edge it saturates at 1. A pure function of the wind strength (itself deterministic from
        /// (worldSeed, gameTime) — rule 5): no smoothing state, nothing saved; the enum's threshold
        /// chatter in a dithering wind becomes a small smooth wiggle here instead of a 1/7 jump.
        /// </summary>
        public static float SeaState01(float strength)
        {
            int top = SeaBandEdges.Length - 1;                      // 7 — the Storm edge index
            if (strength <= 0f) return 0f;
            if (strength >= SeaBandEdges[top]) return 1f;
            for (int k = 1; k <= top; k++)
            {
                if (strength < SeaBandEdges[k])
                {
                    float t = (strength - SeaBandEdges[k - 1]) / (SeaBandEdges[k] - SeaBandEdges[k - 1]);
                    return (k - 1 + t) / top;
                }
            }
            return 1f;   // unreachable (the >= top edge case returned above); keeps the compiler happy
        }

        /// <summary>
        /// The exact piecewise-linear INVERSE of <see cref="SeaState01"/>: the wind strength (m/s) that
        /// produces a given continuous sea-state. Because both directions walk the same
        /// <c>SeaBandEdges</c> table, <c>SeaState01(WindStrengthFor(s)) == s</c> for any s in [0, 1]
        /// (and the round trip is exact at every band edge). Added for the ADR 0027 P0 dev sea-state
        /// override — the owner must be able to view the sea in a STORM, which the M1 calm-band clamp
        /// (<see cref="WindProfile.CalmMaxStrength"/>) never produces naturally. Pure and stateless:
        /// no RNG, no save impact (CLAUDE.md rule 5).
        /// </summary>
        /// <param name="seaState01">Target continuous sea-state (0 = glass .. 1 = the Storm edge).</param>
        /// <returns>Wind strength in m/s; 0 at or below 0, the Storm edge (<c>SeaBandEdges</c> top) at or above 1.</returns>
        public static float WindStrengthFor(float seaState01)
        {
            int top = SeaBandEdges.Length - 1;                      // 7 — the Storm edge index
            if (seaState01 <= 0f) return 0f;
            if (seaState01 >= 1f) return SeaBandEdges[top];
            float pos = seaState01 * top;                           // 0..7 — fractional band position
            int k = Mathf.Min(Mathf.FloorToInt(pos), top - 1);      // band k .. k+1
            float t = pos - k;
            return Mathf.Lerp(SeaBandEdges[k], SeaBandEdges[k + 1], t);
        }

        /// <summary>One noise channel of the weather at an in-game hour: a point every
        /// <paramref name="changeHours"/>, shifted along the noise by <paramref name="offset"/>, each point the seed's whose
        /// weather it belongs to (<see cref="WeatherSeeds.At"/>). With one plain seed it is that seed's noise.</summary>
        internal static float Channel(double hours, float changeHours, float offset, in WeatherSeeds seeds)
        {
            float x = (float)(hours / changeHours) + offset;
            if (seeds.AllOwn) return Noise(x, seeds.Own);
            float authoredTo = (float)(seeds.AuthoredHours / changeHours) + offset;
            int xi = Mathf.FloorToInt(x);
            float xf = x - xi;
            return Mathf.Lerp(Hash(xi, seeds.At(xi, authoredTo)), Hash(xi + 1, seeds.At(xi + 1, authoredTo)),
                              xf * xf * (3f - 2f * xf));
        }

        // --- deterministic 1D value noise in [-1, 1] ---
        // Internal so sibling Environment sims (the tidal-current wander, CurrentModel) reuse the
        // EXACT same hash/value-noise — one deterministic noise source for the whole module, no new
        // RNG, no UnityEngine.Random (CLAUDE.md rule 5).
        internal static float Noise(float x, int seed)
        {
            int xi = Mathf.FloorToInt(x);
            float xf = x - xi;
            float a = Hash(xi, seed);
            float b = Hash(xi + 1, seed);
            float u = xf * xf * (3f - 2f * xf);   // smoothstep
            return Mathf.Lerp(a, b, u);
        }

        private static float Hash(int n, int seed)
        {
            unchecked
            {
                n = (n * 73856093) ^ (seed * 19349663) ^ 0x5f3759df;
                n = (n << 13) ^ n;
                int m = (n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff;
                return 1f - m / 1073741824.0f;    // [-1, 1]
            }
        }
    }
}
