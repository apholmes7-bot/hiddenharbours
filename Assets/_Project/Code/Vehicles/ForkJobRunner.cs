using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>What one step of a fork job does. Append-only: authored steps store the number.</summary>
    public enum ForkJobStepKind
    {
        /// <summary>Stop, then lower the forks all the way (setting down any load where there is room).</summary>
        Lower = 0,
        /// <summary>Stop, then raise the forks to <see cref="ForkJobStep.Meters"/> (taking up a load the
        /// forks are in the pockets of).</summary>
        Raise = 1,
        /// <summary>Drive along <see cref="ForkJobStep.Route"/> (following its centre line) to its end.</summary>
        Drive = 2,
        /// <summary>Creep along <see cref="ForkJobStep.Route"/> until the forks are in a load's pockets to
        /// <see cref="ForkJobStep.Meters"/> of its depth (a fraction, 0..1), then stop.</summary>
        Insert = 3,
        /// <summary>Back straight up <see cref="ForkJobStep.Meters"/>.</summary>
        Reverse = 4,
    }

    /// <summary>One step of a fork job, as authored data.</summary>
    [Serializable]
    public struct ForkJobStep
    {
        public ForkJobStepKind Kind;
        [Tooltip("World points for Drive and Insert.")]
        public Vector2[] Route;
        [Tooltip("Raise: target fork height (m). Insert: how much of the load's depth to drive in (0..1). " +
                 "Reverse: distance (m).")]
        public float Meters;

        public ForkJobStep(ForkJobStepKind kind, Vector2[] route, float meters)
        {
            Kind = kind;
            Route = route;
            Meters = meters;
        }
    }

    /// <summary>
    /// ⭐ <b>An NPC at the levers</b> — drives a machine with forks through a list of authored steps (drive
    /// to the pallet, creep in, raise, back out, drive to the drop, lower, back out) with the SAME controller,
    /// the same fork rules and the same refusals the player gets. It claims the drive seat for the whole job
    /// (<see cref="DriveSeats"/>), so the player cannot take the wheel from under it.
    ///
    /// <para><b>A live job, not a clock-posed trip.</b> <see cref="ScheduledTrip"/> poses its machine from the
    /// clock and moves nothing that lasts; a fork job moves a real load, so it runs on the physics like the
    /// player does. It is deterministic for the same start and the same steps, and nothing is saved: a job
    /// is something the world starts (a routine hour, a fixture), not state. <see cref="Failed"/> holds the
    /// refusal that stopped it, if one did.</para>
    /// </summary>
    [RequireComponent(typeof(ForkCarrier))]
    [DisallowMultipleComponent]
    public sealed class ForkJobRunner : MonoBehaviour
    {
        [SerializeField] private ForkJobStep[] _steps = Array.Empty<ForkJobStep>();
        [Tooltip("Start the job when enabled. Off: a caller starts it with Begin().")]
        [SerializeField] private bool _beginOnEnable;

        private ForkCarrier _forks;
        private VehicleController _controller;
        private IDriveSeat _seat;
        private RouteDriver _route;
        private int _index = -1;
        private bool _stepStarted;
        private float _reverseFrom;

        /// <summary>Which step is running (−1 before the job starts; the step count when it is done).</summary>
        public int StepIndex => _index;

        public bool Running { get; private set; }
        public bool Done => _steps.Length > 0 && _index >= _steps.Length;

        /// <summary>True when a refusal stopped the job; <see cref="FailedReason"/> says which.</summary>
        public bool Failed { get; private set; }
        public ForkRefusal FailedReason { get; private set; }

        public void Configure(ForkJobStep[] steps) => _steps = steps ?? Array.Empty<ForkJobStep>();

        private void Awake()
        {
            _forks = GetComponent<ForkCarrier>();
            _controller = GetComponent<VehicleController>();
        }

        private void OnEnable()
        {
            if (_beginOnEnable) Begin();
        }

        private void OnDisable() => Finish();

        /// <summary>Take the seat and start at the first step. False when somebody else holds the seat.</summary>
        public bool Begin()
        {
            if (_steps.Length == 0) return false;
            if (_forks == null) _forks = GetComponent<ForkCarrier>();
            if (_controller == null) _controller = GetComponent<VehicleController>();
            _seat = GetComponent<VehicleDoor>();
            if (_seat != null)
            {
                if (!DriveSeats.TryClaim(_seat, this)) return false;
                _seat.TakeControls();
            }
            Failed = false;
            FailedReason = ForkRefusal.None;
            _index = 0;
            Running = true;
            _stepStarted = false;
            return true;
        }

        private void FixedUpdate() => Tick();

        /// <summary>One tick of the job: decide this frame's demand and lever. Callable by tests.</summary>
        public void Tick()
        {
            if (!Running || _controller == null || _forks == null) return;
            // Only a job that started without a door may drive the controller directly.
            if (_index >= _steps.Length ||
                (_seat != null && (!_seat.IsAlive || !ReferenceEquals(DriveSeats.DriverOf(_seat), this))))
            {
                Finish();
                return;
            }
            ForkJobStep step = _steps[_index];
            if (!_stepStarted) StartStep(step);

            float throttle = 0f, steer = 0f, lift = 0f;
            bool brake = false, finished = false;
            ForkImplementDef implement = _forks.Implement;
            float engage = implement != null ? implement.MaxEngageSpeedMetersPerSecond : 0f;
            bool stopped = Mathf.Abs(_controller.SpeedMetersPerSecond) <= engage;

            switch (step.Kind)
            {
                case ForkJobStepKind.Lower:
                    brake = true;
                    if (stopped) lift = -1f;
                    if (_forks.LastRefusal == ForkRefusal.NoRoom && _forks.Load != null) Fail(ForkRefusal.NoRoom);
                    finished = implement != null && _forks.Load == null
                               && _forks.LiftMeters <= implement.MinLiftMeters + 1e-4f;
                    break;

                case ForkJobStepKind.Raise:
                    brake = true;
                    if (stopped) lift = 1f;
                    if (IsPickupRefusal(_forks.LastRefusal)) Fail(_forks.LastRefusal);
                    finished = _forks.LiftMeters >= step.Meters - 1e-4f;
                    break;

                case ForkJobStepKind.Drive:
                {
                    DriveDemand d = _route.Read();
                    throttle = d.Throttle;
                    steer = d.Steer;
                    finished = _route.Arrived;
                    break;
                }

                case ForkJobStepKind.Insert:
                {
                    DriveDemand d = _route.Read();
                    VehicleDef def = _controller.Vehicle;
                    float creep = def != null ? def.RouteFollow.Sane().TurnThrottle : 0f;
                    throttle = Mathf.Min(d.Throttle, creep);
                    steer = d.Steer;
                    float want = implement != null ? Mathf.Max(step.Meters, implement.MinInsertionFraction) : step.Meters;
                    if (_forks.TryGetEngaged(out ILiftable _, out ForkEngagement e)
                        && e.InsertionMeters >= want * e.DepthAlongForksMeters - 1e-3f)
                    {
                        throttle = 0f;
                        brake = true;
                        finished = stopped;
                    }
                    else if (_route.Arrived)
                    {
                        Fail(ForkRefusal.NotUnder);
                    }
                    break;
                }

                case ForkJobStepKind.Reverse:
                {
                    VehicleDef def = _controller.Vehicle;
                    float creep = def != null ? def.RouteFollow.Sane().TurnThrottle : 0f;
                    float gone = _reverseFrom - _controller.OdometerMeters;
                    if (gone >= step.Meters)
                    {
                        brake = true;
                        finished = stopped;
                    }
                    else throttle = -creep;
                    break;
                }
            }

            Apply(throttle, steer, brake, lift);
            if (Failed)
            {
                Finish();
                return;
            }
            if (finished)
            {
                _index++;
                _stepStarted = false;
                if (_index >= _steps.Length) Finish();
            }
        }

        private void StartStep(in ForkJobStep step)
        {
            _stepStarted = true;
            _forks.ClearLastRefusal();
            if (step.Kind == ForkJobStepKind.Drive || step.Kind == ForkJobStepKind.Insert)
            {
                if (_route == null) _route = new RouteDriver(transform, _controller.Vehicle);
                _route.Follow(step.Route, followCentreLine: true);
            }
            if (step.Kind == ForkJobStepKind.Reverse) _reverseFrom = _controller.OdometerMeters;
        }

        private void Apply(float throttle, float steer, bool brake, float lift)
        {
            if (_seat != null && _seat.IsAlive) _seat.SetDriveInput(throttle, steer, brake);
            else
            {
                _controller.Throttle = throttle;
                _controller.SteerDemand = steer;
                _controller.Brake = brake;
            }
            _forks.LiftDemand = lift;
        }

        private void Fail(ForkRefusal reason)
        {
            if (Failed) return;
            Failed = true;
            FailedReason = reason;
        }

        private void Finish()
        {
            // OnDisable can interrupt a step. Re-enabling must not resume it without Begin.
            if (!Running) return;
            Running = false;
            if (_forks != null) _forks.LiftDemand = 0f;
            if (_seat != null && _seat.IsAlive)
            {
                var driver = DriveSeats.DriverOf(_seat);
                if (driver == null || ReferenceEquals(driver, this))
                {
                    _seat.ReleaseControls();
                    DriveSeats.Release(_seat);
                }
            }
            _route?.Release();
        }

        private static bool IsPickupRefusal(ForkRefusal r) =>
            r == ForkRefusal.TooHeavy || r == ForkRefusal.TooFast || r == ForkRefusal.TooHighForLoad;
    }
}
