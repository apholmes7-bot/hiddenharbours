using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>
    /// ⭐ <b>A machine's forks at work</b> — raise, lower, take a load, carry it, set it down. Sits on the
    /// machine's physics root beside <see cref="VehicleController"/> and reads everything it needs off her
    /// <see cref="VehicleDef"/>: the implement (<see cref="VehicleDef.Forks"/>) and where the fork heel is on
    /// her body (<see cref="VehicleDef.ForkMountLocal"/>). A machine whose def names no forks is inert here.
    ///
    /// <para><b>The rules are <see cref="ForkMath"/>'s</b>; this component only applies them each physics
    /// tick. Forks low, drive in square under a load, raise: when the blade tops reach the load's deck the
    /// pick-up is checked (in the pockets, slow enough, light enough at this load centre) and the load
    /// comes onto the forks where it stands, with no snap. Carried, it rides the machine and her handling
    /// is narrowed by the implement's loaded and raised fractions. Lowered back to the pocket height, the
    /// room check runs and the load goes back on the ground. Every refusal leaves the load exactly where it
    /// was supported and is published once per press (<see cref="ForkRefused"/>, and a plain
    /// <see cref="DevNotice"/>).</para>
    ///
    /// <para><b>Who works the lever</b> does not matter: the player's seat hands the lever through
    /// <see cref="IImplementSeat"/> (<see cref="VehicleDoor"/>), an NPC's job runner writes
    /// <see cref="LiftDemand"/> directly. Nothing is saved: where a load stands is session state.</para>
    /// </summary>
    [RequireComponent(typeof(VehicleController))]
    [DisallowMultipleComponent]
    public sealed class ForkCarrier : MonoBehaviour
    {
        private VehicleController _controller;
        private Rigidbody2D _rb;
        private float _lift = -1f;
        private ILiftable _load;
        private Vector2 _loadLocal;
        private float _loadLocalHeading;
        private float _loadCentre;
        private int _pressSign;
        private bool _refusedThisPress;

        /// <summary>The lever, −1 (lower) … +1 (raise); 0 holds. Written by the seat or a job runner.</summary>
        public float LiftDemand { get; set; }

        /// <summary>Height of the fork tops above the ground, metres.</summary>
        public float LiftMeters
        {
            get
            {
                EnsureLift();
                return _lift;
            }
        }

        /// <summary>The load on the forks, or null.</summary>
        public ILiftable Load => _load != null && _load.IsAlive ? _load : null;

        /// <summary>The most recent refusal (<see cref="ForkRefusal.None"/> until one happens).</summary>
        public ForkRefusal LastRefusal { get; private set; }

        /// <summary>Forget the most recent refusal (a job runner starting a new step).</summary>
        public void ClearLastRefusal() => LastRefusal = ForkRefusal.None;

        /// <summary>The implement on this machine, or null.</summary>
        public ForkImplementDef Implement => Def != null ? Def.Forks : null;

        /// <summary>True when the machine's def names usable forks.</summary>
        public bool HasForks => Implement != null && Implement.IsUsable();

        private VehicleDef Def
        {
            get
            {
                if (_controller == null) _controller = GetComponent<VehicleController>();
                return _controller != null ? _controller.Vehicle : null;
            }
        }

        private void Awake()
        {
            _controller = GetComponent<VehicleController>();
            _rb = GetComponent<Rigidbody2D>();
        }

        private void FixedUpdate() => Step(Time.fixedDeltaTime);

        private void LateUpdate() => PoseLoad();

        private void OnDisable()
        {
            LiftDemand = 0f;
            if (_controller != null) _controller.ClearImplementHandling();
        }

        /// <summary>One tick of the forks — the FixedUpdate body, callable directly by tests.</summary>
        public void Step(float deltaTime)
        {
            if (!HasForks || deltaTime <= 0f) return;
            EnsureLift();
            if (_load != null && !_load.IsAlive) _load = null;

            ForkImplementDef forks = Implement;
            ForkSpec spec = forks.Spec;
            float demand = Mathf.Clamp(LiftDemand, -1f, 1f);
            int sign = demand > 0f ? 1 : demand < 0f ? -1 : 0;
            if (sign != _pressSign)
            {
                _pressSign = sign;
                _refusedThisPress = false;
            }

            if (sign > 0) Raise(spec, demand, deltaTime);
            else if (sign < 0) Lower(spec, demand, deltaTime);

            PushHandling(forks);
            PoseLoad();
        }

        private void Raise(in ForkSpec spec, float demand, float deltaTime)
        {
            float next = ForkMath.StepLift(_lift, demand, spec, deltaTime);
            if (_load != null)
            {
                if (!ForkMath.CanHoldAt(spec, next, _loadCentre, _load.GrossMassKg))
                {
                    Refuse(ForkRefusal.TooHighForLoad, _load);
                    return;   // the forks hold where they are
                }
                _lift = next;
                return;
            }

            Scan(spec, out ILiftable best, out ForkEngagement bestEng, out ILiftable near);
            if (best == null)
            {
                // Empty forks rise freely; a load close by but missed is explained once, while the forks
                // are still low enough that the player plainly meant to take it.
                if (near != null && _lift <= near.Shape.PocketTopMeters + 1e-5f)
                    Refuse(ForkRefusal.NotUnder, near);
                _lift = next;
                return;
            }

            LiftableShape bestShape = best.Shape;
            if (_lift > bestShape.PocketTopMeters + 1e-5f)
            {
                Refuse(ForkRefusal.ForksTooHigh, best);
                _lift = next;   // the blades are above it already: rising takes them further away
                return;
            }

            if (next < bestShape.PocketTopMeters)
            {
                _lift = next;   // still rising inside the pockets; the deck is not reached yet
                return;
            }

            float speed = _controller != null ? _controller.SpeedMetersPerSecond : 0f;
            ForkRefusal refusal = ForkMath.CheckPickup(spec, bestEng, _lift, speed, best.GrossMassKg, bestShape);
            if (refusal != ForkRefusal.None)
            {
                _lift = Mathf.Min(next, bestShape.PocketTopMeters);   // stalled against the deck
                Refuse(refusal, best);
                return;
            }

            _load = best;
            _loadLocal = bestEng.LocalCentre;
            _loadLocalHeading = bestEng.LocalHeadingDegrees;
            _loadCentre = bestEng.LoadCentreMeters;
            _load.SetSupport(LoadSupportKind.Forks);
            _lift = next;
            EventBus.Publish(new LoadLifted(_load.LiftableId, Def.Id));
        }

        /// <summary>The load the forks are in the pockets of right now (in plan), if any — what an NPC's
        /// job runner reads to know it has driven in far enough.</summary>
        public bool TryGetEngaged(out ILiftable load, out ForkEngagement engagement)
        {
            load = null;
            engagement = default;
            if (!HasForks) return false;
            Scan(Implement.Spec, out load, out engagement, out _);
            return load != null;
        }

        /// <summary>Every load on the ground against the forks: the best one in plan (most nearly centred,
        /// ties to the lower ordinal id) and the nearest one missed.</summary>
        private void Scan(in ForkSpec spec, out ILiftable best, out ForkEngagement bestEng, out ILiftable near)
        {
            ReadPose(out Vector2 pos, out float heading);
            Vector2 heel = Def.ForkMountLocal;
            best = null;
            bestEng = default;
            near = null;
            float nearDist = float.PositiveInfinity;
            Vector2 bladeMid = ForkMath.ToWorld(pos, heading, heel + new Vector2(0f, spec.ForkLengthMeters * 0.5f));

            IReadOnlyList<ILiftable> all = Liftables.All;
            for (int i = 0; i < all.Count; i++)
            {
                ILiftable l = all[i];
                if (l == null || !l.IsAlive || l.Support != LoadSupportKind.Ground) continue;
                LiftableShape shape = l.Shape;
                ForkEngagement e = ForkMath.Engagement(spec, heel, pos, heading, l.Position, l.HeadingDegrees, shape);
                if (e.InPlan)
                {
                    float lat = Mathf.Abs(e.LateralMeters), bestLat = Mathf.Abs(bestEng.LateralMeters);
                    if (best == null || lat < bestLat
                        || (lat == bestLat && string.CompareOrdinal(l.LiftableId, best.LiftableId) < 0))
                    {
                        best = l;
                        bestEng = e;
                    }
                    continue;
                }
                float d = Vector2.Distance(bladeMid, l.Position);
                if (d <= spec.NearbyMeters && d < nearDist)
                {
                    near = l;
                    nearDist = d;
                }
            }
        }

        private void Lower(in ForkSpec spec, float demand, float deltaTime)
        {
            float next = ForkMath.StepLift(_lift, demand, spec, deltaTime);
            if (_load == null)
            {
                _lift = next;
                return;
            }

            float pocketTop = _load.Shape.PocketTopMeters;
            if (next > pocketTop)
            {
                _lift = next;
                return;
            }

            float speed = _controller != null ? _controller.SpeedMetersPerSecond : 0f;
            if (Mathf.Abs(speed) > spec.MaxEngageSpeedMetersPerSecond)
            {
                _lift = pocketTop;   // held just clear of the ground until she stops
                Refuse(ForkRefusal.TooFast, _load);
                return;
            }

            ReadPose(out Vector2 pos, out float heading);
            Vector2 at = ForkMath.ToWorld(pos, heading, _loadLocal);
            float loadHeading = heading + _loadLocalHeading;
            LiftableShape shape = _load.Shape;
            if (!ForkMath.HasRoom(spec, _load, at, loadHeading, shape, Liftables.All))
            {
                _lift = pocketTop;   // held just clear of the ground
                Refuse(ForkRefusal.NoRoom, _load);
                return;
            }

            ILiftable set = _load;
            _load = null;
            set.SetPose(at, loadHeading, 0f);
            set.SetSupport(LoadSupportKind.Ground);
            _lift = next;
            EventBus.Publish(new LoadSetDown(set.LiftableId, Def.Id, at));
        }

        private void PushHandling(ForkImplementDef forks)
        {
            if (_controller == null) return;
            bool loaded = _load != null;
            bool raised = _lift > forks.TravelHeightMeters;
            if (!loaded && !raised)
            {
                _controller.ClearImplementHandling();
                return;
            }
            float speed = (loaded ? forks.LoadedSpeedFraction : 1f) * (raised ? forks.RaisedSpeedFraction : 1f);
            float accel = loaded ? forks.LoadedAccelerationFraction : 1f;
            float braking = loaded ? forks.LoadedBrakingFraction : 1f;
            float steer = raised ? forks.RaisedSteerFraction : 1f;
            _controller.SetImplementHandling(new TowingLoad(speed, accel, braking, 1f), steer);
        }

        /// <summary>Put a carried load where the forks hold it.</summary>
        private void PoseLoad()
        {
            if (_load == null || !_load.IsAlive) return;
            ReadPose(out Vector2 pos, out float heading);
            _load.SetPose(ForkMath.ToWorld(pos, heading, _loadLocal), heading + _loadLocalHeading,
                          Mathf.Max(0f, _lift - _load.Shape.PocketTopMeters));
        }

        private void ReadPose(out Vector2 pos, out float heading)
        {
            if (_rb == null) _rb = GetComponent<Rigidbody2D>();
            if (_rb != null && Application.isPlaying)
            {
                pos = _rb.position;
                heading = _rb.rotation;
                return;
            }
            pos = transform.position;
            heading = transform.eulerAngles.z;
        }

        private void EnsureLift()
        {
            if (_lift >= 0f) return;
            ForkImplementDef forks = Implement;
            _lift = forks != null ? forks.MinLiftMeters : 0f;
        }

        private void Refuse(ForkRefusal reason, ILiftable about)
        {
            LastRefusal = reason;
            if (_refusedThisPress) return;
            _refusedThisPress = true;
            string vehicleId = Def != null ? Def.Id : "";
            EventBus.Publish(new ForkRefused(vehicleId, about != null ? about.LiftableId : "", reason));
            EventBus.Publish(new DevNotice(ForkRefusalWords.For(reason)));
        }
    }
}
