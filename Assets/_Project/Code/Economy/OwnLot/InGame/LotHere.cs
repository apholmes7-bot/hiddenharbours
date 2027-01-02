using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using UnityEngine;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>
    /// <b>One lot as it lies in the game.</b> The rules are <see cref="OwnLot.Lot"/>'s; the clock, the weather, the purse and
    /// the player's hands are the game's. What he carries off the lot is one thing in his hands like any other
    /// (<see cref="ILooseLoad"/>), and the lot follows whether it is in his arms or lies somewhere.
    /// </summary>
    public sealed partial class LotHere : MonoBehaviour, ILotPurse
    {
        private const string Me = InteractActor.LocalPlayerKey;

        private sealed class Armful
        {
            public LotGoods Goods;
            public int Count;
            public LotPieceDef From;
            public ILooseLoad Load;
            public PlacedLoadDto Row;   // what the save said of it besides
        }

        private readonly Dictionary<int, bool> _damp = new Dictionary<int, bool>();
        private readonly List<Armful> _lying = new List<Armful>();
        private readonly Dictionary<LotPieceDef, LoadLook> _looksOfThings = new Dictionary<LotPieceDef, LoadLook>();
        private readonly Dictionary<LotGoods, LoadLook> _looksOfGoods = new Dictionary<LotGoods, LoadLook>();
        private Armful _held;
        private FloorFrame _frame;
        private float _sinceRun;

        public LotPlaceDef Place { get; private set; }
        public Lot Lot { get; private set; }
        public FloorFrame Frame => _frame;
        public ILooseLoad HeldLoad => _held?.Load;
        public int LoadsLyingAbout => _lying.Count;

        internal static LotHere Open(LotPlaceDef place, Transform under)
        {
            var go = new GameObject(place.Id);
            go.SetActive(false);
            go.transform.SetParent(under, false);
            var here = go.AddComponent<LotHere>();
            here.Begin(place);
            go.SetActive(true);
            return here;
        }

        private void Begin(LotPlaceDef place)
        {
            using IDisposable whole = OneFile();   // what a thing without room gives back, and the rows that say so
            EventBus.Subscribe<SaveSnapshotting>(OnSnapshot);
            Place = place;
            _frame = new FloorFrame(0, IsoGround.GroundDepthScale, place.Corner.x, place.Corner.y);
            ReadSave();
            Lot.Floor.Enter(Me, new FloorCell(place.Lot.Doorstep.x, place.Lot.Doorstep.y));
            Lot.RunTo(Now);
            OpenView();
            MakeRoomForMachines();
            MakeRoomForPlayers();
            Lot.Floor.Taken = StoodOn;
        }

        private void OnEnable()
        {
            Vector2 far = ToWorld(Lot.Def.Cols, Lot.Def.Rows);
            GroundClearings.Set(this, Rect.MinMaxRect(Place.Corner.x, far.y, far.x, Place.Corner.y));
            Interactables.Register(_touch ??= new LotTouch(this));
            Interactables.Register(_nail ??= new LotNail(this));
            _sinceRun = float.PositiveInfinity;
        }

        private void OnDisable()
        {
            Interactables.Unregister(_touch);
            Interactables.Unregister(_nail);
            GroundClearings.Clear(this);
            PutBoardAway();
            LetGoOfPushed();
            _again = false;
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<SaveSnapshotting>(OnSnapshot);
            if (_held != null) { Forget(_held); _held.Load.Spend(); }
            foreach (Armful it in _lying) { Forget(it); it.Load.Spend(); }
            CloseView();
        }

        // ---- the game's clock, purse and weather ----

        private static long Now
        {
            get
            {
                IGameClock clock = GameServices.Clock;
                return clock == null ? 0L : clock.DayIndex * LotNight.Day + (long)(clock.HourOfDay * LotNight.Hour);
            }
        }

        int ILotPurse.Coins => GameServices.Wallet?.Money ?? 0;
        void ILotPurse.Earn(int coins) { if (coins > 0) GameServices.Wallet?.Add(coins); }
        void ILotPurse.Spend(int coins) { if (coins > 0) GameServices.Wallet?.TrySpend(coins); }

        // A night that is past never changes, so each is looked at once.
        private bool Damp(int night)
        {
            if (!(GameServices.Environment is IVisibilitySource)) return false;
            if (_dampSeed != GameServices.Environment.WorldSeed) { _damp.Clear(); _dampSeed = GameServices.Environment.WorldSeed; }
            if (_damp.TryGetValue(night, out bool damp)) return damp;
            float until = 24f + Place.NightTo;
            for (float hour = Place.NightFrom; hour <= until && !damp; hour += Place.LookEveryHours)
                damp = DampAt((night + hour / 24.0) * GameServices.SecondsPerDay);
            return _damp[night] = damp;
        }

        private bool DampAt(double seconds)
        {
            seconds = Math.Max(0.0, seconds);
            float view = ((IVisibilitySource)GameServices.Environment).VisibilityAt(seconds);
            if (view < Place.FogBelow) return true;
            return GameServices.Environment is IWaveWindSource wind
                && Gate(Place.RainSeaFrom, Place.RainSeaFull, wind.WaveWindAt(seconds).SeaState01) * (1f - Gate(Place.RainViewFull, Place.RainViewNone, view)) >= Place.RainFrom;
        }

        private static float Gate(float from, float full, float at)
        {
            float t = Mathf.InverseLerp(from, full, at);
            return t * t * (3f - 2f * t);
        }

        // ---- squares and metres ----

        internal Vector2 ToWorld(float across, float down)
        {
            _frame.ToWorld(across, down, out float x, out float y);
            return new Vector2(x, y);
        }

        internal Vector2 ToFloor(Vector2 world)
        {
            _frame.ToFloor(world.x, world.y, out float across, out float down);
            return new Vector2(across, down);
        }

        private static FloorCell CellAt(Vector2 floor) => new FloorCell(Mathf.FloorToInt(floor.x), Mathf.FloorToInt(floor.y));

        /// <summary>The ground a thing stands on, in squares.</summary>
        internal static Rect Ground(FactoryPiece piece)
        {
            FloorCell a = piece.At, z = piece.Square(piece.Spec.Length - 1, piece.Spec.Depth - 1);
            return Rect.MinMaxRect(Mathf.Min(a.Col, z.Col), Mathf.Min(a.Row, z.Row), Mathf.Max(a.Col, z.Col) + 1, Mathf.Max(a.Row, z.Row) + 1);
        }

        private static Vector2 Nearest(Rect ground, Vector2 to)
            => new Vector2(Mathf.Clamp(to.x, ground.xMin, ground.xMax), Mathf.Clamp(to.y, ground.yMin, ground.yMax));

        /// <summary>He may work here: it is his home's ground.</summary>
        public bool IsHis => HomeDeeds.IsOwned(Place.Home);

        private static InteractActor Actor => InteractActorProbe.Current;

        // ---- each frame ----

        private void Update()
        {
            InteractActor actor = Actor;
            IHandFigure hand = HandActs.FigureOf(actor);
            bool working = WorkActs.IsBusy(actor), busy = working || hand != null && hand.IsReaching;
            if (!working) LetGoOfPushed();
            if (!busy)
            {
                LayOutLoads(actor);
                _sinceRun += Time.deltaTime;
                if (_sinceRun >= 0.25f) { _sinceRun = 0f; Lot.RunTo(Now); CountBoughtBoards(); }
                WhereHeIs(actor);
                if (_again) GoOnByHand(actor, hand);
                LookAt(actor);
            }
            Draw(Time.deltaTime);
        }

        private void WhereHeIs(in InteractActor actor)
        {
            FloorCell at = CellAt(ToFloor(actor.Position));
            Lot.Floor.Walked(Me, new FloorCell(Mathf.Clamp(at.Col, 0, Lot.Def.Cols - 1), Mathf.Clamp(at.Row, 0, Lot.Def.Rows - 1)));
        }

        // ---- what he carries ----

        /// <summary>The hands of whoever acts here.</summary>
        private ILoadHands Hands => HandActs.HandsOf(Actor) as ILoadHands;

        private LoadLook LookOf(LotGoods goods, LotPieceDef from)
        {
            bool own = from != null && from.Picture.Has("carried");
            if (own ? _looksOfThings.TryGetValue(from, out LoadLook look) : _looksOfGoods.TryGetValue(goods, out look)) return look;
            string name = LotPictures.NameOf(goods);
            look = new LoadLook
            {
                Id = goods.ToString().ToLowerInvariant(),
                Cells = own ? from.Picture.Find("carried").Cells : Place.Art.LoadOf(goods).Cells,
                Hands = 2, TakeLabel = LotPictures.Joined(TakeWords, name), PutLabel = LotPictures.Joined(PutWords, name),
            };
            if (own) _looksOfThings[from] = look; else _looksOfGoods[goods] = look;
            return look;
        }

        /// <summary>His arms and the lot's reckoning are brought together after every act.</summary>
        private void Settle(Vector2 from)
        {
            if (_held != null && Lot.Carrying == LotGoods.None)
            {
                Armful spent = _held;
                _held = null;
                Forget(spent);
                spent.Load.Spend();
            }
            if (_held != null || Lot.Carrying == LotGoods.None) return;
            var it = new Armful { Goods = Lot.Carrying, Count = Lot.CarryCount, From = Lot.CarriedDef, Row = Lot.CarriedRow };
            it.Load = Hands?.TakeLoad(LookOf(it.Goods, it.From), from);
            if (it.Load == null) return;
            Listen(it);
            if (it.Load.IsCarried) { _held = it; return; }
            // His hands would not have it: it waits at the door, not under his feet.
            Lot.LayDown();
            _lying.Add(it);
            it.Load.Transform.position = ToWorld(Lot.Def.Doorstep.x + 0.5f, Lot.Def.Doorstep.y + 0.5f);
            it.Load.Transform.SetParent(transform, true);
        }

        private void Forget(Armful it) { it.Load.Lifted -= OnLifted; it.Load.Placed -= OnPlaced; }

        // The load is not set down while the lot has a better place for it in front of him.
        private bool StandsBack() => _act == LotAct.PutIn || _act == LotAct.Gather;

        private void OnPlaced(ILooseLoad load)
        {
            if (_held == null || !ReferenceEquals(_held.Load, load)) return;
            Armful it = _held;
            _held = null;
            it.Count = Lot.CarryCount;
            Lot.LayDown();
            _lying.Add(it);
            // Put down in another region it would be out of sight for good: it is brought home.
            if (!gameObject.activeInHierarchy) load.Transform.position = ToWorld(Lot.Def.Doorstep.x + 0.5f, Lot.Def.Doorstep.y + 0.5f);
            load.Transform.SetParent(transform, true);   // it lies here for as long as the lot does, and is out of sight with it
        }

        private void OnLifted(ILooseLoad load)
        {
            for (int i = 0; i < _lying.Count; i++)
            {
                if (!ReferenceEquals(_lying[i].Load, load)) continue;
                _held = _lying[i];
                _lying.RemoveAt(i);
                Lot.TakeUp(_held.Goods, _held.Count, _held.From, _held.Row);
                return;
            }
        }

        private static void Say(string words) { if (!string.IsNullOrEmpty(words)) EventBus.Publish(new DevNotice(words)); }
    }
}
