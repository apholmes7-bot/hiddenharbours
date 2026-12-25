using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// The WAVE-FIELD bridge (ADR 0018, Arc B1): publishes the ONE shared deterministic wave field to
    /// the water shader as packed SHADER GLOBALS, so the whitecaps and the swell brightness ride the
    /// SAME advancing crests the hull rocks on (<c>BoatWaveMotion</c>, B2). One wave truth, two
    /// consumers, by construction.
    ///
    /// <para>WaveMemory evaluates past wind on fixed world-time grids. WaveFieldAnimator bakes
    /// travel at the clock into PhaseOffset; every consumer samples that payload at time zero.
    /// SharedWaveField publishes the same payload to riders and seakeeping.</para>
    ///
    /// <para><b>What it publishes</b> (via <see cref="Shader.SetGlobalVector(int, Vector4)"/>, outside
    /// any per-material CBUFFER, like <c>_SunDir</c>/<c>_WindWorld</c>/<c>_MoonDir</c>):
    /// <list type="bullet">
    /// <item><c>_WaveTrain0..7</c> — per train: xy = unit travel direction, z = wave number
    ///   <c>k = 2π/λ</c> (precomputed here so the shader never divides by a wavelength), w = amplitude
    ///   (metres). Slots at or beyond the live count are zero.</item>
    /// <item><c>_WavePhases</c> (trains 0–3) and <c>_WavePhases2</c> (trains 4–7) — the animator-baked
    ///   phase (radians, wrapped to [0, 2π) in C# DOUBLE before the float cast). The shader evaluates
    ///   <c>θ = k·(dir·worldPos) + φᵢ</c> — <b>NO time uniform at all</b>: the advancing time lives in
    ///   the phase the animator evaluates, so the unbounded game time never touches float trig on
    ///   the GPU, and the shader NEVER re-derives the phase speed (dispersion lives in C# only —
    ///   ADR 0018 §(4)).</item>
    /// <item><c>_WaveFieldParams</c> — x = live train count (0 = nothing published → the shader's
    ///   legacy noise-swell look holds), y = crest sharpening p, z = total amplitude (metres; the
    ///   crest-factor normalizer), <b>w = the dominant (spectral-peak) slot index</b> — formerly
    ///   <c>reserved</c>, published as 0, which is what the flat weighting still publishes.</item>
    /// </list>
    /// The whole payload travels as ONE <see cref="PackedWaveField"/>; see that type for why the
    /// width lives in a single value rather than in every signature that reads the sea.
    /// Per-frame cost: one animator tick + six <c>SetGlobalVector</c> calls, no allocation (rule 7).</para>
    ///
    /// <para><b>Self-installing</b> (mirrors <see cref="GrassWindBridge"/>/<see cref="MoonCycle"/>): a
    /// <see cref="RuntimeInitializeOnLoadMethod"/> spawns one hidden <c>[DontDestroyOnLoad]</c> host
    /// before the first scene, so every scene's water reads the field with no wiring. The host SURVIVES
    /// scene changes, so it calls <see cref="WaveFieldAnimator.Reset"/> on every scene load — a region
    /// teleport evaluates the destination wind history at the current clock.</para>
    ///
    /// <para><b>Cycle-off / edit-mode convention.</b> When there is no sim (<c>GameServices.Environment</c>
    /// or <c>Clock</c> null — EditMode, pre-boot, a bare art scene), the bridge publishes an EMPTY field
    /// (count 0, all zeros) so the shader's wave path is silent and the legacy tuned look holds — the
    /// same "unset" convention as <c>_DayNightTint</c>/<c>_MoonDir</c>. <see cref="OnDisable"/> also
    /// publishes the empty field so a stopped play session can't leave stale trains on the editor's
    /// globals.</para>
    ///
    /// <para><b>Seam discipline (rule 4) &amp; determinism (rule 5).</b> Reads the sim ONLY through the
    /// Core <see cref="GameServices.Environment"/>/<see cref="GameServices.Clock"/> accessors and never
    /// writes it. Nothing is saved; the field has no frame history. Core's IWaveWindSource
    /// supplies the past weather without coupling Art to the Environment module.
    /// Visual-only: the sim never touches this bridge.</para>
    ///
    /// <para><b>Tuning (rule 6) — ONE settings instance (ADR 0018 §(5)).</b> The derivation constants
    /// and wind windows come from <c>GameConfig.WaveField</c> through
    /// <see cref="GameServices"/>, which is the same instance <c>BoatWaveMotion</c>, the seakeeping
    /// forces, the wake, the buoys, the trap haul and the drift weed read. The hull therefore rocks on
    /// the waves the player sees because there is only one set of numbers — not because two copies
    /// were kept in step by hand.</para>
    ///
    /// <para>⚠️ This host is created at runtime with <c>HideAndDontSave</c>, so it has no inspector.
    /// Its old serialized copy was the one the owner could NEVER reach: a tuned config would have
    /// moved the hull, the wake and the buoys while the drawn sea stayed at <c>Default</c>.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WaveFieldBridge : MonoBehaviour
    {
        /// <summary>One id per slot, indexed by slot — so publishing and reading back are both a loop
        /// over <see cref="PackedWaveField.MaxTrains"/> and neither can drift from the other when the
        /// seam widens again.</summary>
        private static readonly int[] IdWaveTrain =
        {
            Shader.PropertyToID("_WaveTrain0"), Shader.PropertyToID("_WaveTrain1"),
            Shader.PropertyToID("_WaveTrain2"), Shader.PropertyToID("_WaveTrain3"),
            Shader.PropertyToID("_WaveTrain4"), Shader.PropertyToID("_WaveTrain5"),
            Shader.PropertyToID("_WaveTrain6"), Shader.PropertyToID("_WaveTrain7"),
        };

        private static readonly int IdWavePhases      = Shader.PropertyToID("_WavePhases");
        private static readonly int IdWavePhases2     = Shader.PropertyToID("_WavePhases2");
        private static readonly int IdWaveFieldParams = Shader.PropertyToID("_WaveFieldParams");

        /// <summary>The WIND-FETCH model's tunables as the shader receives them (ADR 0027 #1):
        /// x = strength (<b>0 = OFF</b>, the shipped passthrough — the shader skips the whole march),
        /// y = march step (metres), z = lee floor, w = response exponent. A second vector carries the
        /// rest.
        ///
        /// <para><b>These are PUSHES, not mood floats.</b> They come from <c>GameConfig.WaveFetch</c>
        /// through <c>GameServices</c> — the same instance the hull consumers read — so they must
        /// never enter <c>WaterSurface.MoodFloatNames</c>. Anything in that list is eased from the
        /// eight preset materials, which would double-drive the model and, worse, would drive the
        /// DRAWN sea from a source the hull cannot see: the exact seen ≠ felt split this item is
        /// built to avoid. Same discipline as <c>_Chop</c>/<c>_Roughness</c>/<c>_SeaFramingHeight</c>.</para></summary>
        private static readonly int IdWaveFetchParams  = Shader.PropertyToID("_WaveFetchParams");

        /// <summary>x = shore band (metres), y = posterize bands (&lt; 2 = smooth), zw = the UPWIND
        /// unit direction the march runs along (−wind). The direction is published rather than
        /// re-derived in HLSL from <c>_WindDir</c> so the shader and the C# twin march the identical
        /// line — <c>_WindDir</c> is a per-material push on a different cadence, and two normalizations
        /// of a drifting wind is one more place for the two seas to disagree.</summary>
        private static readonly int IdWaveFetchParams2 = Shader.PropertyToID("_WaveFetchParams2");

        /// <summary>The shore fringe's lee (<see cref="WaveFetch.FringeLee"/>): x = the roughness its foam
        /// keeps in a dead lee, y = the sea state its swash keeps there, z = the fetch factor at and above
        /// which it reads as open water. Look only: no hull reads it.</summary>
        private static readonly int IdWaveFetchFringe = Shader.PropertyToID("_WaveFetchFringe");

        /// <summary>xyz = the BREAK depth (metres) at fetch envelope 1, at the midpoint and at the lee
        /// floor; w = the lee floor itself. Water shallower than the depth read off this triple is
        /// breaking (ADR 0040). Solved on the tick by <c>BreakerMath.ContourFor</c> — inverting the
        /// criterion once here is what lets the shader answer "is it breaking?" with one smoothstep
        /// instead of shoaling the wave sixteen times per pixel.</summary>
        private static readonly int IdBreakerDepths = Shader.PropertyToID("_BreakerDepths");

        /// <summary>xyz = the gate's OUTER depth at the same three envelopes (where the surf begins to
        /// come in); w = 1 when this sea breaks anywhere at all, 0 on glass or with the model dialled
        /// off — the shader's cheapest possible skip.</summary>
        private static readonly int IdBreakerOuter = Shader.PropertyToID("_BreakerOuter");

        /// <summary>x = whitewater march step (metres), y = whitewater decay tau (seconds),
        /// z = gravity, w = the dominant train's DEEP-WATER wave height H0 (metres, before fetch) —
        /// the numerator of the Iribarren steepness the breaker TYPE reads.</summary>
        private static readonly int IdBreakerParams = Shader.PropertyToID("_BreakerParams");

        /// <summary>x = the dominant train's deep-water wavelength L0 (m), y = the breaker index gamma,
        /// zw = the plunging band's lower and upper Iribarren limits. Together with H0 in
        /// <c>_BreakerParams.w</c> this is everything the shader needs to work out, per pixel, whether
        /// the seabed here has earned a lip and a barrel — <c>xi = tanB / sqrt(H0/L0)</c> against
        /// Battjes' thresholds.</summary>
        private static readonly int IdBreakerAnatomy = Shader.PropertyToID("_BreakerAnatomy");
        /// <summary>(pulse sharpness, set strength, run-up coefficient, run-up cap) — the bore's dials,
        /// ADR 0040 revision 3. Read by the water shader's <c>SurfBore*</c> twins.</summary>
        private static readonly int IdBreakerBore = Shader.PropertyToID("_BreakerBore");
        /// <summary>(refraction, jitter degrees, jitter metres, 0) — the bore clock's refraction
        /// (BreakerMath.BoreClockPoint / BorePhaseJitterDegrees). Read by the water shader's and the foam
        /// buffer's <c>SurfBoreClock*</c> twins. All-zero = the offshore heading, as before.</summary>
        private static readonly int IdBreakerRefract = Shader.PropertyToID("_BreakerRefract");
        /// <summary>(lee soften metres, edge fade depth metres, 0, 0): how the drawn wash fades into a lee
        /// (BreakerSettings.BoreLeeSoftenMeters / BoreEdgeFadeDepthMeters, BreakerMath.BoreLeeLattice /
        /// BoreEdgeLeeFade01). All-zero = unpublished = the previous hard lee edge.</summary>
        private static readonly int IdBoreLeeFade = Shader.PropertyToID("_BoreLeeFade");
        /// <summary>(steady edge slope m/m, wet film metres, 0, 0): the drawn edge on flat beds
        /// (BreakerSettings.SwashSteadyEdgeSlope / EdgeWetFilmMeters, BreakerMath.SwashDesyncKeep01 /
        /// EdgeWetFilm01). All-zero = unpublished = the previous edge.</summary>
        private static readonly int IdShoreThinEdge = Shader.PropertyToID("_ShoreThinEdge");
        /// <summary>(lip film share, lip resting age, lip backwash age, lip width vary): the wash's white lip
        /// (BreakerSettings.WashLipFilmShare / WashLipAgeFloor / WashLipBackwashAge / WashLipWidthVary,
        /// BreakerMath.WashLipInsetMeters / WashLipAge01 / WashLipWidthMeters). All-zero = the solid line at
        /// the drawn edge.</summary>
        private static readonly int IdShoreWashLip = Shader.PropertyToID("_ShoreWashLip");

        private const double TwoPi = Math.PI * 2.0;

        // The derivation constants come from GameConfig.WaveField via GameServices (ADR 0018 §(5)).
        // ⚠️ This host is created at runtime with HideAndDontSave, so it has no inspector and nothing
        // could ever have been wired on it — its serialized copy was permanently stuck at Default
        // while a tuned GameConfig sat unread. That is the sharpest edge of the old eight-copies
        // design: the WATER's settings were the one copy the owner could not reach.

        private readonly WaveFieldAnimator _animator = new WaveFieldAnimator();
        private bool _hasLastTime;
        private double _lastTimeSeconds;

        /// <summary>
        /// Spawn the single self-installing host before the first scene. Guarded against double-install
        /// (domain reloads / additive scene loads), like the project's other self-installing services.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (_installed) return;
            _installed = true;
            var host = new GameObject("WaveFieldBridge") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<WaveFieldBridge>();
        }

        private static bool _installed;

        private void OnEnable()
        {
            _hasLastTime = false;          // fresh dt baseline — never ease across a disabled gap
            _animator.Reset();             // snap to the live weather on wake, don't chase a stale sea
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            // Leave the globals SILENT (count 0 -> the shader's legacy look) rather than frozen on the
            // last live trains — a stopped play session must not haunt the editor's scene view. The
            // Core seam is RELEASED rather than left silent: an empty published field would tell every
            // rider "the sea is glass", which is a claim; releasing it says "ask someone else", and the
            // riders fall back to their own animators exactly as they did before the seam existed.
            PublishEmpty();
            SharedWaveField.Clear(this);
            _animator.Reset();
            _hasLastTime = false;
        }

        /// <summary>The host is [DontDestroyOnLoad] and outlives every scene: snap the eased sea to the
        /// live weather on each scene load (a region teleport must not ease across the travel gap).</summary>
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _animator.Reset();
            _hasLastTime = false;
        }

        private void Update()
        {
            var env = GameServices.Environment;
            var clock = GameServices.Clock;
            if (env == null || clock == null)
            {
                // No sim (EditMode / pre-boot / bare demo): publish the EMPTY field so the wave path is
                // silent and the legacy tuned look holds (the _DayNightTint/_MoonDir "unset" convention),
                // and RELEASE the Core seam — with no environment a rider reads a flat sea anyway, and
                // a host that cannot derive a sea must not be the one telling everyone what it is.
                PublishEmpty();
                SharedWaveField.Clear(this);
                _animator.Reset();
                _hasLastTime = false;
                return;
            }

            // Flow advances while the hour is held; the pause menu still stops both readings.
            double time = clock.FlowSeconds;
            float dt = _hasLastTime ? Mathf.Max(0f, (float)(time - _lastTimeSeconds)) : Time.deltaTime;
            _lastTimeSeconds = time;
            _hasLastTime = true;

            // Derive once, bake at the clock, then share the identical field with both readers.
            // An authored local storm (Core's LocalWeather) is laid over the wind here, once, so the
            // sea the player sees and the sea the hull rides stay one field.
            EnvironmentSample sample = LocalWeather.Shade(env.Sample());
            WaveFieldSettings field = GameServices.WaveField;
            WaveFieldAnimatorSettings smoothing = GameServices.WaveFieldAnimator;
            WaveTrains trains = env is IWaveWindSource history
                ? _animator.Tick(clock.TotalSeconds, time, LocalWeather.Shade(history), in field)
                : _animator.Tick(dt, clock.TotalSeconds, time, sample.WindVector, sample.SeaState01, in field, in smoothing);
            PublishGlobals(Pack(in trains));
            SharedWaveField.Publish(this, in trains);

            // The FETCH model (ADR 0027 #1) travels alongside the trains, from the SAME GameConfig the
            // hull consumers read — that shared instance is the whole reason the lee the player sees is
            // the lee the boat feels.
            PublishFetchGlobals(GameServices.WaveFetch, GameServices.FetchWindAt(env, time, in field));
            PublishSwellGlobals(GameServices.SwellClimate, env.WeatherSeeds, time, GameServices.SecondsPerDay, GameServices.SwellShelter);

            // BREAKING (ADR 0040) rides alongside both: it consumes the SAME eased trains that were
            // just published and the SAME fetch settings, so the surf line the player sees stands on
            // the sea the hull is riding. One field, three readers.
            PublishBreakerGlobals(trains.Dominant, GameServices.WaveFetch, GameServices.Breakers,
                GameServices.SwellClimate != null && trains.DominantIndex >= SwellMath.FirstSlot);
        }

        /// <summary>
        /// Push a packed field to the shader globals. Allocation-free (rule 7): 8 + 2 + 1
        /// <c>SetGlobalVector</c> calls on the throttled presentation tick.
        ///
        /// <para><b>Public because it is the ONLY place the uniform names live.</b> The rendering
        /// acceptance suites and the shore-seam proof harness each publish a field of their own to
        /// drive the real shader, and each used to spell the six <c>SetGlobalVector</c> calls out by
        /// hand. Three hand-written copies of a seam is three places to forget when the seam widens
        /// — and forgetting is silent: the extra slots simply keep whatever the last publisher left
        /// in them, so a test would go on passing against a field that is not the one that ships.</para>
        /// </summary>
        public static void PublishGlobals(in PackedWaveField field)
        {
            for (int i = 0; i < PackedWaveField.MaxTrains; i++)
                Shader.SetGlobalVector(IdWaveTrain[i], field.Train(i));
            Shader.SetGlobalVector(IdWavePhases, field.PhasesLow);
            Shader.SetGlobalVector(IdWavePhases2, field.PhasesHigh);
            Shader.SetGlobalVector(IdWaveFieldParams, field.Params);
        }

        private void PublishEmpty()
        {
            PublishGlobals(PackedWaveField.Empty);
            PublishFetchOff();
            PublishBreakersOff();
        }

        /// <summary>
        /// Push the wind-fetch model to the shader globals (ADR 0027 #1). The upwind direction is
        /// derived HERE — once, from the same wind vector the trains came from — so the shader never
        /// normalizes a drifting wind on its own cadence.
        ///
        /// <para>Public for the same reason <see cref="PublishGlobals"/> is: this is the only place
        /// the fetch uniform names live, and the rendering acceptance suites drive the real shader
        /// with fields of their own.</para>
        ///
        /// <para>A dead-calm wind publishes the upwind direction as <b>zero</b>, which the shader
        /// reads as "no march" and answers with envelope 1 — matching
        /// <see cref="WaveFetch.Fetch01"/>'s <see cref="WaveFetch.CalmWindSpeed"/> branch exactly.</para>
        /// </summary>
        public static void PublishFetchGlobals(in WaveFetchSettings settings, Vector2 windVector)
        {
            Shader.SetGlobalVector("_WaveSwell", Vector4.zero);
            Shader.SetGlobalVector("_WaveFetchGrowth", WaveFetch.GrowthShape(in settings));
            Shader.SetGlobalFloat("_WaveFetchGrowthPower", WaveFetch.GrowthPower(in settings));
            Shader.SetGlobalFloat("_WaveFetchFullStrength", WaveFetch.FullStrength(in settings));
            Vector2 upwind = WaveFetch.Upwind(windVector);

            Shader.SetGlobalVector(IdWaveFetchParams, new Vector4(
                Mathf.Clamp01(settings.Strength),
                Mathf.Max(WaveFetch.MinStepMeters, settings.StepMeters),
                Mathf.Clamp01(settings.LeeFloor),
                Mathf.Max(0.01f, settings.Exponent)));
            Shader.SetGlobalVector(IdWaveFetchParams2, new Vector4(
                Mathf.Max(WaveFetch.MinGateBand, settings.ShoreBandMeters),
                settings.Bands,
                upwind.x, upwind.y));
            Shader.SetGlobalVector(IdWaveFetchFringe, WaveFetch.FringeLee(in settings));
        }

        /// <summary>The fetch model SILENT — strength 0, the exact passthrough — so a stopped play
        /// session or a bare art scene can never leave a stale lee painted on the editor's globals
        /// (the <c>_DayNightTint</c>/<c>_MoonDir</c> "unset" convention).</summary>
        public static void PublishFetchOff()
        {
            PublishFetchGlobals(default(WaveFetchSettings), Vector2.zero);
            PublishSwellGlobals(null, 0, 0.0, 1f);
        }

        public static void PublishSwellGlobals(SwellClimateDef climate, WeatherSeeds seed, double time, float secondsPerDay,
                                              SwellShelterSettings shelter = default)
        {
            PublishSwellShelterGlobals(in shelter);
            if (climate == null)
            {
                Shader.SetGlobalVector("_WaveSwell", Vector4.zero);
                Shader.SetGlobalFloat("_WaveSwellBand", 0f);
                return;
            }
            var data = climate.Climate;
            Vector2 upstream = WaveFetch.Upwind(SwellMath.Direction(in data, seed, time, secondsPerDay));
            Shader.SetGlobalVector("_WaveSwell", new Vector4(1f, upstream.x, upstream.y, SwellMath.ShelterStep(in data)));
            Shader.SetGlobalFloat("_WaveSwellBand", SwellMath.ShelterBand(in data));
        }

        public static void PublishSwellShelterGlobals(in SwellShelterSettings shelter)
        {
            Shader.SetGlobalVector("_WaveSwellHarbour", shelter.Harbour);
            Shader.SetGlobalVector("_WaveSwellCove", shelter.Cove);
            Shader.SetGlobalFloat("_WaveSwellFeather", Mathf.Max(0f, shelter.FeatherMeters));
            Shader.SetGlobalVector("_WaveSwellHarbourShelter", shelter.HarbourShelterVector);
        }

        /// <summary>
        /// Push the BREAKING-WAVE contour to the shader globals (ADR 0040). The inversion happens
        /// <b>here</b>, once per tick, for the reason <see cref="BreakerContour"/> spells out: the
        /// forward criterion costs a tanh, two pows, a sinh and a sqrt, and the whitewater march needs
        /// it sixteen times per pixel.
        ///
        /// <para>Public for the same reason <see cref="PublishGlobals"/> and
        /// <see cref="PublishFetchGlobals"/> are: this is the only place these uniform names live, and
        /// the rendering acceptance suites drive the real shader with fields of their own.</para>
        ///
        /// <para>The <b>lee floor</b> handed to the solve is the fetch model's own minimum envelope for
        /// the dominant train (<c>WaveFetch.TrainEnvelope01(0, dominant.Wavelength, …)</c>), so with the
        /// fetch dial down it is exactly 1 and the contour collapses to a single anchor — the
        /// interpolation becomes a no-op rather than a second thing to reason about.</para>
        /// </summary>
        public static void PublishBreakerGlobals(in WaveTrain dominant, in WaveFetchSettings fetch,
                                                 in BreakerSettings breakers, bool swellDominant = false)
        {
            float leeEnvelope = swellDominant ? 0f : WaveFetch.TrainEnvelope01(0f, dominant.Wavelength, in fetch);
            BreakerContour contour = BreakerMath.ContourFor(in dominant, leeEnvelope, in breakers);

            Shader.SetGlobalVector(IdBreakerDepths, new Vector4(
                contour.BreakDepths.x, contour.BreakDepths.y, contour.BreakDepths.z, contour.LeeEnvelope));
            Shader.SetGlobalVector(IdBreakerOuter, new Vector4(
                contour.OuterDepths.x, contour.OuterDepths.y, contour.OuterDepths.z, contour.Breaks ? 1f : 0f));
            Shader.SetGlobalVector(IdBreakerParams, new Vector4(
                Mathf.Max(BreakerMath.MinStepMeters, breakers.WhitewaterStepMeters),
                Mathf.Max(BreakerMath.MinDecaySeconds, breakers.WhitewaterDecaySeconds),
                Mathf.Max(0f, GameServices.WaveField.Gravity),
                2f * Mathf.Max(0f, dominant.Amplitude)));                 // H0, before fetch

            // The breaker-TYPE inputs. The shader reads the bed slope itself (it already derives the
            // shore direction from the same gradient), so only the wave-side terms and the thresholds
            // travel — which keeps the classification's constants in ONE place, GameConfig, exactly like
            // gamma and the decay.
            Shader.SetGlobalVector(IdBreakerAnatomy, new Vector4(
                Mathf.Max(WaveTrain.MinWavelengthMeters, dominant.Wavelength),
                Mathf.Max(0f, breakers.BreakerIndex),
                Mathf.Max(0f, breakers.SpillingLimit),
                Mathf.Max(0f, breakers.PlungingLimit)));

            // The BORE's dials (ADR 0040 revision 3): the pulse sharpness, how much the set decides a
            // bore's size, Hunt's run-up coefficient and the drawn-edge ceiling. Physics constants from
            // GameConfig like γ and the decay — the LOOK's own dials (beat, run-up and front-relief
            // strengths) live on the material. A stale asset publishes zeros here and the shader's bore
            // reads the steady state, exactly as the C# does.
            Shader.SetGlobalVector(IdBreakerBore, new Vector4(
                Mathf.Max(0f, breakers.BorePulseSharpness),
                Mathf.Clamp01(breakers.BoreSetStrength),
                Mathf.Max(0f, breakers.RunUpCoefficient),
                Mathf.Max(0f, breakers.RunUpCapMeters)));

            // The bore clock's REFRACTION: the crest turned to the shore before it runs in, and its small
            // static alongshore offset. Physics constants from GameConfig, so the hull's shove (BreakerMath.
            // SurfAt) and the drawn wash ride the same clock. w = how far seaward the drawn wash reads the
            // fetch envelope (BreakerSettings.BoreFetchProbeMeters; 0 = at the pixel).
            Shader.SetGlobalVector(IdBreakerRefract, new Vector4(
                Mathf.Clamp01(breakers.BoreRefraction),
                Mathf.Max(0f, breakers.BorePhaseJitterDegrees),
                Mathf.Max(0f, breakers.BorePhaseJitterMeters),
                Mathf.Max(0f, breakers.BoreFetchProbeMeters)));

            // The wash's LEE EDGE: the envelope read across the land's shadow over x metres, and the run-up's
            // share of the drawn edge growing over y metres of break depth, so the wash fades into a lee; the bore keeps
            // its own hard read only where the two lee reads step by more than z.
            Shader.SetGlobalVector(IdBoreLeeFade, new Vector4(
                Mathf.Max(0f, breakers.BoreLeeSoftenMeters),
                Mathf.Max(0f, breakers.BoreEdgeFadeDepthMeters),
                Mathf.Max(0f, breakers.BoreHardReadStep), 0f));

            // The drawn edge on FLAT beds: the swash's along-shore offset fades out below x m/m of slope, and
            // the water thins to a film over the last y metres of level inside the edge; the wash lip reads z of
            // its age younger where it lies past that film on a shore no bore runs up.
            Shader.SetGlobalVector(IdShoreThinEdge, new Vector4(
                Mathf.Max(0f, breakers.SwashSteadyEdgeSlope),
                Mathf.Max(0f, breakers.EdgeWetFilmMeters),
                Mathf.Clamp01(breakers.WashLipStillFresh), 0f));

            // The wash's LIP: where it sits in the film, its resting and backwash age in the one foam sheet,
            // and how much its width follows the sheet's lace.
            Shader.SetGlobalVector(IdShoreWashLip, new Vector4(
                Mathf.Clamp01(breakers.WashLipFilmShare),
                Mathf.Clamp01(breakers.WashLipAgeFloor),
                Mathf.Clamp01(breakers.WashLipBackwashAge),
                Mathf.Clamp01(breakers.WashLipWidthVary)));
        }

        /// <summary>The breaker model SILENT — nothing breaks anywhere — so a stopped play session or a
        /// bare art scene can never leave stale surf painted on the editor's globals (the
        /// <c>_DayNightTint</c>/<c>_MoonDir</c> "unset" convention, and exactly what
        /// <see cref="PublishFetchOff"/> does for the lee).</summary>
        public static void PublishBreakersOff()
            => PublishBreakerGlobals(default(WaveTrain), default(WaveFetchSettings), default(BreakerSettings));

        // ==== PURE packing (testable headless; no Unity scene needed) =====================================

        /// <summary>
        /// Pack a <see cref="WaveTrains"/> field into the six global vectors the shader twin reads —
        /// THE packing contract (see the class doc for the layout). Pure and deterministic (rule 5):
        /// same trains → the same vectors, forever. Slots at or beyond the live count pack as zero
        /// (their contents are undefined and must not be read). The trains are expected in the
        /// animator's output frame — accumulated phase baked into <see cref="WaveTrain.PhaseOffset"/>,
        /// sampled at t = 0 — so the published phase IS the (wrapped) phase offset; raw
        /// <see cref="WaveMath.TrainsFrom"/> trains pack correctly too (their offsets are the t = 0
        /// hash phases).
        /// </summary>
        public static PackedWaveField Pack(in WaveTrains trains)
        {
            int count = trains.Count;
            return new PackedWaveField(
                PackTrain(in trains, 0, count), PackTrain(in trains, 1, count),
                PackTrain(in trains, 2, count), PackTrain(in trains, 3, count),
                PackTrain(in trains, 4, count), PackTrain(in trains, 5, count),
                PackTrain(in trains, 6, count), PackTrain(in trains, 7, count),
                new Vector4(PhaseAt(in trains, 0, count), PhaseAt(in trains, 1, count),
                            PhaseAt(in trains, 2, count), PhaseAt(in trains, 3, count)),
                new Vector4(PhaseAt(in trains, 4, count), PhaseAt(in trains, 5, count),
                            PhaseAt(in trains, 6, count), PhaseAt(in trains, 7, count)),
                // .w carries the spectral-peak slot. It is 0 under the flat weighting — the same
                // bytes the old `reserved` 0f published, which is the P2 PR-A passthrough contract.
                new Vector4(count, trains.CrestSharpening, trains.TotalAmplitude,
                            trains.DominantIndex));
        }

        /// <summary>xy = direction, z = wave number k = 2π/λ, w = amplitude; zero for a dead slot.</summary>
        private static Vector4 PackTrain(in WaveTrains trains, int index, int count)
        {
            if (index >= count) return Vector4.zero;
            WaveTrain train = trains[index];
            float wavelength = Mathf.Max(WaveTrain.MinWavelengthMeters, train.Wavelength);
            float waveNumber = (2f * Mathf.PI) / wavelength;   // the same float expression WaveMath.Sample uses
            return new Vector4(train.Direction.x, train.Direction.y, waveNumber, train.Amplitude);
        }

        /// <summary>The train's phase at the packed field's t = 0 frame: its (animator-baked) phase
        /// offset, wrapped to [0, 2π) in DOUBLE before the float cast — the WaveMath.Sample wrap
        /// discipline, so a large offset never reaches float trig unwrapped.</summary>
        private static float PhaseAt(in WaveTrains trains, int index, int count)
        {
            if (index >= count) return 0f;
            double phase = trains[index].PhaseOffset;
            phase -= Math.Floor(phase / TwoPi) * TwoPi;
            return (float)phase;
        }

        /// <summary>
        /// Read the six published wave-field globals back — the packed field exactly as the water
        /// shader will sample it this frame (empty/zero when no bridge is live: the "unset"
        /// convention, under which <see cref="ShaderTwinSample"/> returns height 0). The watertight
        /// hull clamp (<c>DisplacedWaterMath.WatertightZHeaveMeters</c>) reads the sea through this,
        /// so hull and water can never disagree about the field — the ONE-SEA rule, closed at the
        /// globals. Allocation-free (rule 7).
        /// </summary>
        /// <summary>
        /// The published field back as <see cref="WaveTrains"/>, for C# readers of the DRAWN sea (ADR 0040
        /// rev 3: the lip spray's <see cref="BreakerMath.SurfAt"/> probe). The packed trains carry the
        /// animator's travel in their phases, so a sample of this field at t = 0 is what the shader is
        /// drawing this frame — which the pure-sim <see cref="WaveMath.TrainsFrom"/> path is not. The
        /// wavelength is rebuilt from the packed wave number and the celerity from the field's gravity;
        /// <c>SurfSprayTests</c> pins the round trip.
        /// </summary>
        public static WaveTrains UnpackTrains(in PackedWaveField field, float gravity)
        {
            int count = Mathf.Clamp(field.Count, 0, PackedWaveField.MaxTrains);
            WaveTrain[] scratch = s_UnpackScratch;
            for (int i = 0; i < PackedWaveField.MaxTrains; i++)
            {
                if (i >= count) { scratch[i] = default; continue; }
                Vector4 t = field.Train(i);
                float k = Mathf.Max(t.z, 1e-6f);
                scratch[i] = new WaveTrain(new Vector2(t.x, t.y), 2f * Mathf.PI / k, Mathf.Max(0f, t.w),
                                           field.Phase(i), gravity);
            }
            return WaveTrains.From(scratch, count, field.CrestSharpening, field.DominantIndex);
        }

        private static readonly WaveTrain[] s_UnpackScratch = new WaveTrain[PackedWaveField.MaxTrains];

        public static PackedWaveField ReadPublishedField()
        {
            return new PackedWaveField(
                Shader.GetGlobalVector(IdWaveTrain[0]), Shader.GetGlobalVector(IdWaveTrain[1]),
                Shader.GetGlobalVector(IdWaveTrain[2]), Shader.GetGlobalVector(IdWaveTrain[3]),
                Shader.GetGlobalVector(IdWaveTrain[4]), Shader.GetGlobalVector(IdWaveTrain[5]),
                Shader.GetGlobalVector(IdWaveTrain[6]), Shader.GetGlobalVector(IdWaveTrain[7]),
                Shader.GetGlobalVector(IdWavePhases),
                Shader.GetGlobalVector(IdWavePhases2),
                Shader.GetGlobalVector(IdWaveFieldParams));
        }

        // ==== The C# MIRROR of the shader twin (parity documentation, pinned by tests) ====================

        /// <summary>
        /// A line-by-line C# transcription of the shader's <c>WaveFieldSample()</c> (which is itself the
        /// HLSL twin of <see cref="WaveMath.Sample"/> reading the packed globals), at the twin's
        /// reference frequency scale 1. Exists so the WHOLE pipeline — derive → animate →
        /// <see cref="Pack"/> → reconstruct on the "GPU side" — is pinned HEADLESS against
        /// <see cref="WaveMath.Sample"/> (<c>WaveFieldBridgeTests</c>); an HLSL review diffs the shader
        /// against THIS method. The only deliberate deviations from <see cref="WaveMath.Sample"/>:
        /// θ = k·(dir·pos) + φ with the pre-wrapped published phase (float-safe — the unbounded time
        /// lives in φ, accumulated in double by the animator), and the pow bases are floored at 1e-6
        /// (HLSL's <c>pow(0, 0)</c> is NaN on some GPUs; the deviation lives where cos θ ≈ 0, so it is
        /// invisible). Also the RUNTIME sampler behind the watertight hull clamp
        /// (<c>DisplacedWaterMath.WatertightZHeaveMeters</c>): the clamp must bound the lift the
        /// SHADER draws, so it evaluates the shader's own transcription over the published globals
        /// — never the sim-side <see cref="WaveMath.Sample"/> path directly. Pure and
        /// allocation-free (rule 7).
        /// </summary>
        public static WaveSample ShaderTwinSample(Vector2 worldPos, in PackedWaveField field)
            => ShaderTwinSample(worldPos, in field, 1f);

        /// <summary>
        /// The same transcription at an explicit FREQUENCY SCALE — the shader's <c>freqScale</c>
        /// argument, which multiplies every train's wave number (<c>float k = trains[i].z * fs</c>).
        ///
        /// <para>⚠️ <b>Why this overload has to exist.</b> The displaced vertex stage does NOT sample
        /// at scale 1: it passes <c>_OceanSwellScale / 0.025</c>, a knob that was pure col.rgb
        /// dressing until ADR 0023 made the same sampling line move real vertices. The owner's
        /// material carries 0.07, so the DRAWN sea runs at 2.8 while this twin — the sampler behind
        /// the watertight hull clamp — evaluated at 1 and guarded a sea that was not on screen. A
        /// clamp that scans the wrong wavelengths finds its worst case in the wrong place and lets
        /// the real crests board the boat, on every hull, worse the rougher it gets (owner playtest
        /// 2026-07-25). The scale reaches the clamp through
        /// <c>WaterIsoDepthFrame.FreqScale</c>, republished live each tick.</para>
        ///
        /// <para>The scale-1 overload above is kept exactly as it was: <c>WaveFieldBridgeTests</c>
        /// pins it against <see cref="WaveMath.Sample"/>, which is the SIM field and genuinely has
        /// no visual scale — that parity proof must not move.</para>
        /// </summary>
        public static WaveSample ShaderTwinSample(Vector2 worldPos, in PackedWaveField field,
                                                  float freqScale)
            => ShaderTwinSample(worldPos, in field, freqScale, 1f);

        /// <summary>
        /// The same transcription through the <b>wind-fetch envelope</b> (ADR 0027 #1) — the shader's
        /// <c>FetchEnvelope01()</c> result, applied where the shader applies it: after the train loop,
        /// scaling height and slope, BEFORE the crest factor (so a lee loses its whitecaps).
        ///
        /// <para><b>⚠️ freqScale and the envelope are different axes and must stay so.</b> freqScale
        /// multiplies every train's wave NUMBER — it is the displaced vertex stage's
        /// <c>_OceanSwellScale/0.025</c> knob, and getting it wrong here is what let the real crests
        /// board every hull (see the overload above). The fetch envelope multiplies AMPLITUDE and
        /// touches no wavelength at all. Neither is a substitute for the other, and the fetch model
        /// deliberately never scales frequency (<see cref="WaveFetch"/>).</para>
        ///
        /// <para><b>Why the watertight clamp stays valid.</b> The envelope is ≤ 1, so this sampler
        /// can only ever report a SMALLER lift than the unfetched field the clamp was calibrated
        /// against. Passing 1 (the default overload) is the exact passthrough.</para>
        /// </summary>
        public static WaveSample ShaderTwinSample(Vector2 worldPos, in PackedWaveField field,
                                                  float freqScale, float fetchEnvelope01)
            => ShaderTwinSample(worldPos, in field, freqScale, (WaveFetchSample)fetchEnvelope01);

        /// <summary>Spectral payload applies the per-wavelength factor inside the shader's train sum.</summary>
        public static WaveSample ShaderTwinSample(Vector2 worldPos, in PackedWaveField field,
                                                  float freqScale, WaveFetchSample fetchEnvelope01)
        {
            float height = 0f;
            float slopeX = 0f;
            float slopeY = 0f;
            int count = field.Count;
            float sharpening = field.CrestSharpening;
            float totalAmplitude = field.TotalAmplitude;

            for (int i = 0; i < PackedWaveField.MaxTrains; i++)   // the shader's FIXED loop bound
            {
                Vector4 train = field.Train(i);
                float phi = field.Phase(i);
                float amplitude = train.w;
                if (fetchEnvelope01.Spectral && train.z > 0f)
                    amplitude *= fetchEnvelope01.ForTrain(i, (2f * Mathf.PI) / train.z);
                if (i >= count || amplitude <= 0f) continue;  // the shader masks on (i < count && amp > 0)

                // `float k = trains[i].z * fs` — the shader scales the published wave number, and
                // every downstream term (theta AND the analytic slope) then reads the SCALED k.
                float waveNumber = train.z * Mathf.Max(freqScale, 1e-3f);
                float theta = waveNumber * (train.x * worldPos.x + train.y * worldPos.y) + phi;
                float sin = Mathf.Sin(theta);
                float cos = Mathf.Cos(theta);

                float s = (sin + 1f) * 0.5f;
                float shaped = Mathf.Pow(Mathf.Max(s, 1e-6f), sharpening);
                height += amplitude * (2f * shaped - 1f);

                float slopeMagnitude = amplitude * sharpening
                                     * Mathf.Pow(Mathf.Max(s, 1e-6f), sharpening - 1f)
                                     * cos * waveNumber;
                slopeX += slopeMagnitude * train.x;
                slopeY += slopeMagnitude * train.y;
            }

            // The fetch envelope, exactly where the HLSL twin applies it: height and slope scale,
            // totalAmplitude deliberately does not (so the crest factor — and the whitecaps with it —
            // collapse in a lee). WaveMath.Sample carries the identical block.
            float fetch = fetchEnvelope01.Uniform;
            if (fetch < 1f)
            {
                height *= fetch;
                slopeX *= fetch;
                slopeY *= fetch;
            }

            float crestFactor = 0f;
            if (totalAmplitude > 1e-6f)
                crestFactor = Mathf.Pow(Mathf.Clamp01(height / totalAmplitude), sharpening);

            return new WaveSample(height, new Vector2(slopeX, slopeY), crestFactor);
        }
    }
}
