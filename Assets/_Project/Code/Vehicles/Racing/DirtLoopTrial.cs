using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HiddenHarbours.Vehicles
{
    /// <summary>A flagged loop put up in the world. Ride one of its machines to the start and press the usual key: 3, 2, 1, go,
    /// then the gates in order. The riding is the game's own; this only holds the machine through the countdown, watches
    /// where it goes and keeps the time. The edges are put out on the first run of a visit, in a moment of dark, and are back
    /// on their stack once the rider is well away.</summary>
    // Before whoever reads the interact key, so that a press at the start starts the run and does not get the rider off.
    [DefaultExecutionOrder(-200)]
    public sealed class DirtLoopTrial : MonoBehaviour, ILoopRunReadout
    {
        private const float FullCircle = 360f, LookEverySeconds = 0.5f, SecondsPerGameMinute = 1f / (24f * 60f);
        private readonly InteractChoiceList _rows = new InteractChoiceList();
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
        private TrackStack _stack;
        private IReadOnlyList<Vector2> _lanterns = System.Array.Empty<Vector2>();
        private RaceOrGetOff _question;
        private LoopBook _book;
        private LoopBook.Entry _entry;
        private float _inTheDark, _sinceLook;

        public DirtLoopDef Loop => _loop;
        public LoopRunWords Words => _loop.Words;
        public string Machine => _seat != null && _loop.TryBoard(_seat.VehicleId, out DirtLoopDef.Board board) ? board.Called : "";
        public LoopBook Book => _book;
        public float MissedGateSeconds => _loop.MissedGateSeconds;
        public LoopRunStage Stage { get; private set; }
        public GateRun Run => _run;
        public LoopPostedTime[] Posted => _posted;
        public DirtTrack Track => _track;
        /// <summary>The edges; null when this loop never puts any up.</summary>
        public TrackWalls Walls => _walls;
        public bool WallsUp => _walls != null && _walls.Up;
        public IReadOnlyList<Vector2> LanternPlaces => _lanterns;
        /// <summary>They come and go with the bales.</summary>
        public bool LanternsOut => _loop.Lanterns.Out && WallsUp;
        public Vector2 RiderPosition => _machine != null ? (Vector2)_machine.transform.position : Vector2.zero;

        /// <summary>Put the loop up. <paramref name="riding"/> is the seat already taken, if any.</summary>
        public static DirtLoopTrial PutUp(DirtLoopDef loop, IDriveSeat riding = null, ILoopNumbers numbers = null)
        {
            var trial = new GameObject("DirtLoop_" + loop.name).AddComponent<DirtLoopTrial>();
            trial._loop = loop;
            trial._book = new LoopBook(loop, numbers ?? LoopBook.KeptNumbers());
            trial._question = new RaceOrGetOff(trial);
            trial._run = new GateRun(loop);
            trial._track = new DirtTrack(loop);
            trial._mounds = TrackMoundView.PutUp(loop, trial._track, trial.transform);
            if (loop.Walls.Stand) trial._walls = TrackWalls.PutUp(loop, trial._track, trial.transform);
            trial.PlantStakes();
            if (trial._walls != null) trial._lanterns = TrackLanternPlaces.Of(loop, trial._track, trial._walls);
            if (trial._walls != null) trial._stack = TrackStack.PutUp(loop, trial.transform);
            if (riding != null) trial.Mount(riding);
            EventBus.Publish(new LoopRunPutUp(trial));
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
            PutAway();
            Mount(null);
        }

        private void OnDestroy() { if (_patch != null) Destroy(_patch); }

        private void OnVehicle(ActiveVehicleChanged e) => Mount(e.Seat);
        private void OnMode(ControlModeChanged e) { if (e.Mode != ControlMode.Driving) Mount(null); }

        private void Mount(IDriveSeat seat)
        {
            if (seat != null && seat == _seat && _machine != null) return;
            LetGo();
            if (_machine != null) _machine.TrackEdges = null;
            Stage = LoopRunStage.Waiting;
            _seat = seat;
            _machine = seat != null && seat.IsAlive ? seat.Root.GetComponentInParent<VehicleController>() : null;
            _posted = seat != null ? _loop.TimesFor(seat.VehicleId) : null;
            if (_posted == null) _machine = null;       // not one of its machines
            if (_machine == null) return;
            if (WallsUp) _machine.TrackEdges = _walls;
            if (!_loop.TryBoard(seat.VehicleId, out DirtLoopDef.Board board)) return;
            if (_machine.Jump == null) _machine.Jump = board.Jump;
            if (_machine.Slide == null) _machine.Slide = board.Slide;
            Light();
        }

        private void Update()
        {
            if (_machine == null) return;
            Keyboard keys = Keyboard.current;
            bool go = (keys != null && keys.eKey.wasPressedThisFrame) || PadInput.Pressed(PadAct.Interact);
            bool again = (keys != null && keys.backspaceKey.wasPressedThisFrame) || PadInput.Pressed(PadAct.RaceAgain);
            if (again && !InteractionGate.IsBlocked && Stage != LoopRunStage.Waiting) Again();
            else if (go && (Stage == LoopRunStage.Waiting || Stage == LoopRunStage.Finished)) Ask();
        }

        /// <summary>At the start the one key could mean two things, so the small list asks which: race, or get off.</summary>
        public bool Ask()
        {
            if (_machine == null || !Ready || InteractionGate.IsBlocked) return false;
            _rows.BuildActionsOf(_question, _question.ActionCount);
            return InteractChooser.OpenUnregistered(_rows, new InteractActor(RiderPosition, Vector2.zero, InteractContext.Driving), FullCircle);
        }

        private sealed class RaceOrGetOff : IInteractable, IMultiActionInteractable
        {
            private const int Race = 0, GetOff = 1;
            private readonly DirtLoopTrial _trial;
            public RaceOrGetOff(DirtLoopTrial trial) => _trial = trial;

            public string Id => _trial._loop.Id;
            public string VerbLabel => ActionLabel(Race);
            public Vector2 WorldPosition => _trial.RiderPosition;
            public float ReachMeters => _trial._loop.StartRadiusMetres;
            public int Priority => InteractPriority.Fixture;
            public InteractContext Contexts => InteractContext.Driving;
            public bool RequiresFacing => false;
            public bool IsAvailable => _trial != null && _trial._machine != null;
            public int ActionCount => 2;
            public string ActionLabel(int index) => index == Race ? _trial._loop.Words.RaceRow : _trial._loop.Words.GetOffRow;
            public bool ActionAvailable(int index) => index == Race || index == GetOff;
            public void Interact(in InteractActor actor) => Interact(actor, Race);
            public void Interact(in InteractActor actor, int index)
            {
                if (index == Race) _trial.TryStart();
                else EventBus.Publish(new DriveSeatLeaveRequested());
            }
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
            _entry = default;
            _toGo = _loop.CountdownSeconds;
            InteractionGate.IsBlocked = _holding = true;
            bool putOut = _walls != null && !_walls.Up;
            _inTheDark = 0f;
            Stage = putOut ? LoopRunStage.SettingUp : LoopRunStage.Countdown;
            Light();
            return true;
        }

        /// <summary>The dark moment: the edges stand, the rider is at the start, and the time it took has passed.</summary>
        private void StepDark(float seconds)
        {
            Vector3 dark = _loop.DarkSeconds;
            float was = _inTheDark;
            _inTheDark += seconds;
            if (was < dark.x && _inTheDark >= dark.x)
            {
                _walls.RaiseNow();
                _machine.TrackEdges = _walls;
                _stack.Show(covered: false);
                _machine.StandAt(_loop.StartPlace, _loop.StartForward);
                IGameClock clock = GameServices.Clock;
                if (clock != null)
                    clock.FastForwardTo(clock.TotalSeconds + _loop.RollOutGameMinutes * SecondsPerGameMinute * GameServices.SecondsPerDay);
            }
            if (_inTheDark >= dark.x + dark.y + dark.z) Stage = LoopRunStage.Countdown;
        }

        private float Dark
        {
            get
            {
                if (Stage != LoopRunStage.SettingUp) return 0f;
                Vector3 dark = _loop.DarkSeconds;
                float clearing = _inTheDark - dark.x - dark.y;
                return clearing > 0f ? 1f - clearing / Mathf.Max(dark.z, 1e-3f) : Mathf.Clamp01(_inTheDark / Mathf.Max(dark.x, 1e-3f));
            }
        }

        /// <summary>Back to the start and off again, from anywhere on the loop.</summary>
        public bool Again()
        {
            if (_machine == null || _machine.IsTowing || Stage == LoopRunStage.Waiting || Stage == LoopRunStage.SettingUp) return false;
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

        /// <summary>The edges go back on the stack.</summary>
        private void PutAway()
        {
            if (_machine != null) _machine.TrackEdges = null;
            if (_walls == null || !_walls.Up) return;
            _walls.LowerNow();
            _stack.Show(covered: true);
            if (Stage != LoopRunStage.Waiting) Stage = LoopRunStage.Waiting;
        }

        // Only once whoever put them out is well away from every piece: a race left that far behind is given up.
        private void LookWhetherAnybodyIsHere(float seconds)
        {
            if (!WallsUp || Stage == LoopRunStage.Countdown || Stage == LoopRunStage.SettingUp) return;
            _sinceLook += seconds;
            if (_sinceLook < LookEverySeconds) return;
            _sinceLook = 0f;
            if (_machine == null && !InteractActorProbe.Has) return;
            Vector2 at = _machine != null ? RiderPosition : InteractActorProbe.Current.Position;
            if ((at - _track.Near(at).Middle).magnitude > _loop.PutAwayMetres) PutAway();
        }

        private void LateUpdate() { if (_mounds != null) _mounds.Follow(_machine); }

        private void FixedUpdate() => Step(Time.fixedDeltaTime);

        internal void Step(float seconds)
        {
            LookWhetherAnybodyIsHere(seconds);
            if (_machine == null) return;
            Vector2 at = RiderPosition;
            if (Stage == LoopRunStage.SettingUp) StepDark(seconds);
            else if (Stage == LoopRunStage.Countdown)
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
            _was = at;
        }

        private void Finish()
        {
            Stage = LoopRunStage.Finished;
            _entry = _book.Finish(_seat.VehicleId, _run.TotalSeconds, _posted, GameServices.Save, GameServices.Wallet,
                GameServices.Clock != null ? GameServices.Clock.DayIndex : 0);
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
            view.BestSeconds = _book.Best(_seat.VehicleId);
            view.NewBest = _entry.NewBest;
            view.Coins = _entry.Coins;
            view.Dark = Dark;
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
