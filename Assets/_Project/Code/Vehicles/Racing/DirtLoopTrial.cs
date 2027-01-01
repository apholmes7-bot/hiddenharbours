using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HiddenHarbours.Vehicles
{
    /// <summary>A flagged loop put up in the world. Ride one of its machines to the start and press the usual key: 3, 2, 1, go,
    /// then the gates in order. The riding is the game's own; this only holds the machine through the countdown, watches
    /// where it goes and keeps the time. Nothing is saved.</summary>
    // Before whoever reads the interact key, so that a press at the start starts the run and does not get the rider off.
    [DefaultExecutionOrder(-200)]
    public sealed class DirtLoopTrial : MonoBehaviour, ILoopRunReadout
    {
        private readonly Dictionary<string, float> _best = new Dictionary<string, float>();
        private DirtLoopDef _loop;
        private GateRun _run;
        private SpriteRenderer[] _stakes, _flags;
        private Sprite _patch;
        private IDriveSeat _seat;
        private VehicleController _machine;
        private LoopPostedTime[] _posted;
        private Vector2 _was;
        private float _toGo;
        private bool _holding;
        private int _lit = -1;
        private DirtTrack _track;
        private TrackMoundView _mounds;
        private TrackWalls _walls;
        private float _sinceFinish;

        public DirtLoopDef Loop => _loop;
        public LoopRunStage Stage { get; private set; }
        public GateRun Run => _run;
        public LoopPostedTime[] Posted => _posted;
        public DirtTrack Track => _track;
        /// <summary>The edges; null when this loop never puts any up.</summary>
        public TrackWalls Walls => _walls;
        public bool WallsUp => _walls != null && _walls.Up;
        public Vector2 RiderPosition => _machine != null ? (Vector2)_machine.transform.position : Vector2.zero;

        /// <summary>Put the loop up. <paramref name="riding"/> is the seat already taken, if any.</summary>
        public static DirtLoopTrial PutUp(DirtLoopDef loop, IDriveSeat riding = null)
        {
            var trial = new GameObject("DirtLoop_" + loop.name).AddComponent<DirtLoopTrial>();
            trial._loop = loop;
            trial._run = new GateRun(loop);
            trial._track = new DirtTrack(loop);
            trial._mounds = TrackMoundView.PutUp(loop, trial._track, trial.transform);
            if (loop.Walls.Stand) trial._walls = TrackWalls.PutUp(loop, trial._track, trial.transform);
            trial.PlantStakes();
            if (riding != null) trial.Mount(riding);
            return trial;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ActiveVehicleChanged>(OnVehicle);
            EventBus.Subscribe<ControlModeChanged>(OnMode);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ActiveVehicleChanged>(OnVehicle);
            EventBus.Unsubscribe<ControlModeChanged>(OnMode);
            LetGo();
            Clear();
        }

        private void OnDestroy() { if (_patch != null) Destroy(_patch); }

        private void OnVehicle(ActiveVehicleChanged e) => Mount(e.Seat);
        private void OnMode(ControlModeChanged e) { if (e.Mode != ControlMode.Driving) Mount(null); }

        private void Mount(IDriveSeat seat)
        {
            if (seat != null && seat == _seat) return;
            LetGo();
            Clear();
            Stage = LoopRunStage.Waiting;
            _seat = seat;
            _machine = seat != null && seat.IsAlive ? seat.Root.GetComponentInParent<VehicleController>() : null;
            _posted = seat != null ? _loop.TimesFor(seat.VehicleId) : null;
            if (_posted == null) _machine = null;       // not one of its machines
            Light();
        }

        private void Update()
        {
            if (_machine == null) return;
            Keyboard keys = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool go = (keys != null && keys.eKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            bool again = (keys != null && keys.backspaceKey.wasPressedThisFrame) || (pad != null && pad.selectButton.wasPressedThisFrame);
            if (Stage == LoopRunStage.Waiting) { if (go) TryStart(); }
            else if (again) Again();
            // Finished and rolled back round to the start: the same key as the first time.
            else if (go && Stage == LoopRunStage.Finished) TryStart();
        }

        private bool Here => (RiderPosition - _loop.StartPlace).magnitude <= _loop.StartRadiusMetres;
        private bool FacingAway => Vector2.Angle(_machine.transform.up, _loop.StartForward) > _loop.StartFacingDegrees;
        private bool Ready => Here && !FacingAway && !_machine.IsTowing
            && Mathf.Abs(_machine.SpeedMetersPerSecond) <= _loop.StartSpeedMetresPerSecond;

        /// <summary>Count the rider down, if they stand at the start as they should. False, and nothing changes, if not.</summary>
        public bool TryStart()
        {
            if (_machine == null || InteractionGate.IsBlocked || !Ready) return false;
            _run.Restart();
            _toGo = _loop.CountdownSeconds;
            Stage = LoopRunStage.Countdown;
            InteractionGate.IsBlocked = _holding = true;
            if (_walls != null) { _walls.Raise(); _machine.TrackEdges = _walls; }
            Light();
            return true;
        }

        /// <summary>Back to the start and off again, from anywhere on the loop.</summary>
        public bool Again()
        {
            if (_machine == null || _machine.IsTowing || Stage == LoopRunStage.Waiting) return false;
            LetGo();
            _machine.StandAt(_loop.StartPlace, _loop.StartForward);
            return TryStart();
        }

        private void LetGo()
        {
            if (!_holding) return;
            _holding = false;
            InteractionGate.IsBlocked = false;
        }

        /// <summary>The edges come down and let the machine go wherever it likes.</summary>
        private void Clear()
        {
            if (_walls == null) return;
            _walls.Lower();
            if (_machine != null) _machine.TrackEdges = null;
        }

        private void LateUpdate() { if (_mounds != null) _mounds.Follow(_machine); }

        private void FixedUpdate() => Step(Time.fixedDeltaTime);

        internal void Step(float seconds)
        {
            if (_machine == null) return;
            Vector2 at = RiderPosition;
            if (Stage == LoopRunStage.Countdown)
            {
                _toGo -= seconds;
                if (_toGo <= 0f) { _toGo = 0f; Stage = LoopRunStage.Riding; LetGo(); }
            }
            else if (Stage == LoopRunStage.Riding)
            {
                _run.Step(_was, at, seconds);
                if (_run.Finished) Finish();
                Light();
            }
            else if (Stage == LoopRunStage.Finished && WallsUp)
            {
                _sinceFinish += seconds;
                if (_sinceFinish >= _loop.Walls.StayAfterSeconds) Clear();
            }
            _was = at;
        }

        private void Finish()
        {
            Stage = LoopRunStage.Finished;
            _sinceFinish = 0f;
            string on = _seat.VehicleId;
            if (!_best.TryGetValue(on, out float best) || _run.TotalSeconds < best) _best[on] = _run.TotalSeconds;
        }

        public bool TryRead(out LoopRunView view)
        {
            view = default;
            if (_machine == null) return false;
            float toStart = (RiderPosition - _loop.StartPlace).magnitude;
            if (Stage == LoopRunStage.Waiting && toStart > _loop.ShowWithinMetres) return false;
            bool waiting = Stage == LoopRunStage.Waiting;
            int next = Mathf.Min(_run.Next, _run.Count - 1);
            view.Stage = Stage;
            view.SecondsToGo = _toGo;
            view.ElapsedSeconds = _run.ElapsedSeconds;
            view.MissedSeconds = _run.MissedSeconds;
            view.MissedGates = _run.Missed;
            view.JustMissed = _run.JustMissed;
            view.NextGate = next + 1;
            view.Gates = _run.Count;
            view.NextPosition = waiting ? _loop.StartPlace : _loop.Gates[next].Middle;
            view.NextMetres = waiting ? toStart : (view.NextPosition - RiderPosition).magnitude;
            view.Ready = waiting && Ready;
            view.EdgesShowTheWay = WallsUp;
            view.WrongWay = waiting && Here && FacingAway;
            _best.TryGetValue(_seat.VehicleId, out view.BestSeconds);
            return true;
        }

        // ---- the stakes: marks on the ground, nothing to bump into ----------------------------------

        private void PlantStakes()
        {
            _stakes = new SpriteRenderer[_loop.Gates.Length * 2];
            _flags = new SpriteRenderer[_stakes.Length];
            Texture2D white = Texture2D.whiteTexture;
            _patch = Sprite.Create(white, new Rect(0f, 0f, white.width, white.height), new Vector2(0f, 1f), white.width);
            for (int i = 0; i < _loop.Gates.Length; i++)
            {
                RaceLine line = _loop.Gates[i].Line;
                _stakes[i * 2] = Plant(line.A);
                _stakes[i * 2 + 1] = Plant(line.B);
                for (int side = i * 2; side <= i * 2 + 1; side++) _flags[side] = Hoist(_stakes[side]);
            }
            foreach (Vector2 at in _loop.Markers) Plant(at).color = _loop.OtherTint;
            Light();
        }

        private SpriteRenderer Plant(Vector2 at)
        {
            var stake = new GameObject("Stake").AddComponent<SpriteRenderer>();
            stake.transform.SetParent(transform, false);
            stake.transform.position = at;
            stake.sprite = _loop.Stake;
            if (_loop.StakeMaterial != null) stake.sharedMaterial = _loop.StakeMaterial;
            stake.sortingOrder = Mathf.Clamp(Mathf.RoundToInt(SortingBands.DecorBase - at.y * SortingBands.OrdersPerMetre),
                SortingBands.DecorFloor, SortingBands.DecorCeiling);
            return stake;
        }

        private SpriteRenderer Hoist(SpriteRenderer stake)
        {
            var flag = new GameObject("Flag").AddComponent<SpriteRenderer>();
            flag.transform.SetParent(stake.transform, false);
            flag.transform.localPosition = new Vector3(0f, _loop.FlagTopMetres, 0f);
            flag.transform.localScale = new Vector3(_loop.FlagSizeMetres.x, _loop.FlagSizeMetres.y, 1f);
            flag.sprite = _patch;
            flag.sharedMaterial = stake.sharedMaterial;
            flag.sortingOrder = stake.sortingOrder;
            return flag;
        }

        // The next gate's two stakes are the bright ones.
        private void Light()
        {
            int next = Stage == LoopRunStage.Riding || Stage == LoopRunStage.Countdown ? _run.Next : _run.Count - 1;
            if (next == _lit) return;
            _lit = next;
            for (int i = 0; i < _stakes.Length; i++)
            {
                bool isNext = i / 2 == next;
                _stakes[i].color = isNext ? _loop.NextTint : _loop.OtherTint;
                _flags[i].color = isNext ? _loop.NextFlag : _loop.OtherFlag;
            }
        }
    }
}
