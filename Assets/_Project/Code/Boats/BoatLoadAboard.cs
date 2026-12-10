using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>The boat's load ledger</b> — the one place a hull's load aboard is summed and turned into
    /// what it does to her (<see cref="BoatLoadMath"/>). Implements the Core <see cref="ILoadAboard"/>
    /// seam so any module can put weight aboard without Boats knowing what it is.
    ///
    /// <para><b>Nothing here is saved.</b> The load is re-summed from the live sources every tick, and
    /// every source is state some other system already owns (the hold's catch, the tank's litres, the
    /// pot on the deck). A reload restores those, and the load follows.</para>
    ///
    /// <para><b>Sources.</b> Every <see cref="ILoadAboardSource"/> on this boat or its children is
    /// picked up on the first resolve after a hull is set (the hold's catch is one), and any module may
    /// add or remove its own at run time. Fuel is read from the boat's <see cref="IFuelVessel"/> when
    /// the policy gives fuel a weight (GameConfig.BoatLoad.FuelKgPerLitre; shipped at 0, so fuel is not
    /// counted: every powered hull starts brim-full and would otherwise never be unladen). A source that
    /// is a disabled component counts nothing until it is enabled again.</para>
    ///
    /// <para><b>Who reads it.</b> <see cref="BoatController"/> resolves it at the top of every physics
    /// tick and applies the factors; <see cref="MeshHullDriver"/> eases the drawn sink and trim after
    /// it. Its own FixedUpdate keeps the effect current while the helm is left (moored, unloading at
    /// a wharf), so the picture follows the catch coming off. Allocation-free per tick.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BoatLoadAboard : MonoBehaviour, ILoadAboard
    {
        // Snap the eased picture to rest below this (metres / degrees): an exponential never lands on 0.
        private const float DrawnRestEpsilon = 1e-5f;

        private readonly List<ILoadAboardSource> _sources = new List<ILoadAboardSource>();
        private readonly List<ILoadAboardSource> _discovered = new List<ILoadAboardSource>();
        private bool _discoveryDone;
        private IFuelVessel _fuel;

        private BoatHullDef _hull;
        private float _halfBeamMeters;
        private float _loadKg;
        private BoatLoadEffect _effect = BoatLoadEffect.Neutral;

        private float _drawnSinkMeters, _drawnTrimDegrees;
        private double _drawnLastSeconds;
        private bool _drawnHasTime;

        /// <summary>Everything aboard as of the last resolve, kg (the hull's own mass excluded).</summary>
        public float LoadKg => _loadKg;

        /// <summary>What that load does to her, as of the last resolve.</summary>
        public BoatLoadEffect Effect => _effect;

        /// <summary>The sink and trim as last drawn (eased), for tests and debug reads.</summary>
        public float DrawnSinkMeters => _drawnSinkMeters;
        public float DrawnTrimDegrees => _drawnTrimDegrees;

        /// <summary>The hull the effect is resolved for. Set by <see cref="BoatController"/> whenever its
        /// hull is set (its <c>Awake</c> and every <c>SetHull</c>, so a boat moored, parked or swapped
        /// before her first helm tick is already resolved for her own hull); a new hull looks for its
        /// sources again. A different hull's picture starts at rest; setting the hull it already has
        /// (the controller's first helm tick re-states it) keeps the eased picture where it is.</summary>
        public void SetHull(BoatHullDef hull)
        {
            if (!ReferenceEquals(hull, _hull)) _drawnHasTime = false;
            _hull = hull;
            _halfBeamMeters = hull != null ? HullPresence.HalfBeamOf(hull) : 0f;
            _discoveryDone = false;
        }

        /// <summary>The hull the effect is resolved for (null until one is set).</summary>
        public BoatHullDef Hull => _hull;

        private static PotStackDef _potStack;
        private static bool _potStackLooked;

        /// <summary>One lobster pot's mass aboard, kg: <see cref="PotStackDef.PotMassKg"/> on the pot stack
        /// asset, the one trap mass in data. Read once (the asset is loaded whether or not its meshes are
        /// baked); 0 if it is not in the build.</summary>
        public static float OnePotMassKg
        {
            get
            {
                if (!_potStackLooked)
                {
                    _potStackLooked = true;
                    _potStack = Resources.Load<PotStackDef>(PotStackDef.ResourcePath);
                }
                return _potStack != null ? Mathf.Max(0f, _potStack.PotMassKg) : 0f;
            }
        }

        /// <inheritdoc />
        public float PotMassKg => OnePotMassKg;

        public void AddSource(ILoadAboardSource source)
        {
            if (source == null || _sources.Contains(source)) return;
            _sources.Add(source);
        }

        public void RemoveSource(ILoadAboardSource source)
        {
            if (source == null) return;
            _sources.Remove(source);
        }

        private void Start()
        {
            // The drawer may have been configured before this ledger was mounted; tell it we are here.
            var driver = GetComponent<MeshHullDriver>();
            if (driver != null) driver.BindLoad(this);
        }

        private void FixedUpdate() => Resolve();

        /// <summary>
        /// Re-sum the load and resolve its effect for this tick. Idempotent within a tick; the
        /// controller calls it at the top of its step so the force pass reads this tick's load.
        /// </summary>
        public BoatLoadEffect Resolve()
        {
            EnsureDiscovered();
            BoatLoadSettings settings = GameServices.BoatLoad;

            float kg = 0f;
            for (int i = _sources.Count - 1; i >= 0; i--)
            {
                ILoadAboardSource source = _sources[i];
                // A destroyed component still compares non-null as an interface: ask Unity.
                if (source == null || (source is Object unityObject && unityObject == null))
                {
                    _sources.RemoveAt(i);
                    continue;
                }
                // A disabled component (or one on an inactive object) carries nothing aboard; it is kept,
                // so enabling it again counts it without a second registration. (Not isActiveAndEnabled:
                // that reads false for every behaviour outside play mode, which would empty an EditMode rig.)
                if (source is Behaviour behaviour && !(behaviour.enabled && behaviour.gameObject.activeInHierarchy))
                    continue;
                float v = source.LoadAboardKg;
                if (v > 0f) kg += v;
            }
            if (settings.FuelKgPerLitre > 0f && _fuel != null && !(_fuel is Object fo && fo == null))
                kg += Mathf.Max(0f, _fuel.Litres) * settings.FuelKgPerLitre;

            _loadKg = kg;
            _effect = BoatLoadMath.Resolve(_hull, kg, _halfBeamMeters, in settings, GameServices.HullWeight);
            return _effect;
        }

        /// <summary>
        /// Ease the drawn sink and trim toward this tick's effect over the game clock (the
        /// <see cref="MeshHullDriver"/> trim precedent: a paused clock holds, a first call snaps).
        /// Picture only: nothing in the simulation reads the result. Exactly 0 for a hull that has
        /// never carried a load. With no game clock wired (an unwired rig) there is nothing to ease
        /// over, so the picture is the effect at once; no engine clock is read.
        /// </summary>
        public void StepDrawn(out float sinkMeters, out float trimDegrees)
        {
            float targetSink = _effect.SinkMeters, targetTrim = _effect.TrimDegrees;
            IGameClock clock = GameServices.Clock;
            if (clock == null)
            {
                _drawnHasTime = false;
                _drawnSinkMeters = sinkMeters = targetSink;
                _drawnTrimDegrees = trimDegrees = targetTrim;
                return;
            }
            double now = clock.TotalSeconds;
            if (!_drawnHasTime)
            {
                _drawnHasTime = true;
                _drawnLastSeconds = now;
                _drawnSinkMeters = targetSink;
                _drawnTrimDegrees = targetTrim;
            }
            else
            {
                float dt = (float)(now - _drawnLastSeconds);
                _drawnLastSeconds = now;
                float tau = GameServices.BoatLoad.DraftResponseSeconds;
                _drawnSinkMeters = SettleToRest(HullTrimMath.Step(_drawnSinkMeters, targetSink, dt, tau), targetSink);
                _drawnTrimDegrees = SettleToRest(HullTrimMath.Step(_drawnTrimDegrees, targetTrim, dt, tau), targetTrim);
            }
            sinkMeters = _drawnSinkMeters;
            trimDegrees = _drawnTrimDegrees;
        }

        private static float SettleToRest(float value, float target)
            => Mathf.Abs(value - target) < DrawnRestEpsilon ? target : value;

        private void EnsureDiscovered()
        {
            if (_discoveryDone) return;
            _discoveryDone = true;
            _discovered.Clear();
            // Inactive objects are skipped here and a disabled component is skipped by Resolve, so a source
            // switched off counts nothing however it was found.
            GetComponentsInChildren(false, _discovered);
            for (int i = 0; i < _discovered.Count; i++) AddSource(_discovered[i]);
            _discovered.Clear();
            _fuel = GetComponent<IFuelVessel>();
        }
    }
}
