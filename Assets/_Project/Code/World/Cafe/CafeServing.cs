using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>Where one stands for a deed that has one place in the room, and where the thing itself is.</summary>
    [Serializable]
    public struct CafePost
    {
        [Tooltip("Metres east and north of the building's middle.")]
        public Vector2 Stand;
        public float HeadingDegrees;
        [Tooltip("The thing the hand goes to, metres east and north.")]
        public Vector2 At;
        [Tooltip("How high it stands over the floor.")]
        public float UpMetres;
    }

    /// <summary>A movement of somebody at the cafe: its clip, how long it takes and when the hand meets the thing.</summary>
    [Serializable]
    public struct CafeClip
    {
        public string State;
        [Min(0f)] public float Seconds, ContactSeconds;

        public CafeClip(string state, float seconds, float contact = 0f)
        {
            State = state;
            Seconds = seconds;
            ContactSeconds = contact;
        }
    }

    /// <summary>What a press says. Read from the cafe's data, never from code.</summary>
    [Serializable]
    public sealed class CafeWords
    {
        public string TakeBowl, PutBowlBack, Fill, PourBack, Serve, TakeCoins, PutInTill, Clear, Wash, SetDown, PickUp, Eat;

        public string For(CafeDeed deed)
        {
            switch (deed)
            {
                case CafeDeed.TakeBowl: return TakeBowl;
                case CafeDeed.PutBowlBack: return PutBowlBack;
                case CafeDeed.Fill: return Fill;
                case CafeDeed.PourBack: return PourBack;
                case CafeDeed.Serve: return Serve;
                case CafeDeed.TakeCoins: return TakeCoins;
                case CafeDeed.PutInTill: return PutInTill;
                case CafeDeed.Clear: return Clear;
                case CafeDeed.Wash: return Wash;
                case CafeDeed.TakeMeal: return TakeBowl;
                case CafeDeed.Eat: return Eat;
                default: return null;
            }
        }
    }

    /// <summary>What a guest says when the player sets his bowl before him.</summary>
    [Serializable]
    public struct CafeGuestLine
    {
        public string NpcId;
        [TextArea(1, 2)] public string Text;
    }

    /// <summary>What is said over the serving. Authored in the cafe's data, never in code.</summary>
    [Serializable]
    public sealed class CafeLines
    {
        [TextArea(1, 2)]
        [Tooltip("The keeper, as she goes for the first bowl with the player in the room before this hour.")]
        public string WatchMe;
        [Range(0f, 24f)] public float WatchMeBeforeHour = 9f;
        [TextArea(1, 2)]
        [Tooltip("The keeper, when the player has served the first bowl; the guest speaks first.")]
        public string FirstServed;
        [Min(0f)] public float KeeperAnswersAfterSeconds = 3.5f;
        [TextArea(1, 2)]
        [Tooltip("The keeper, when she has served somebody the player left waiting. Once a day.")]
        public string ServedForHim;
        [TextArea(1, 2)]
        [Tooltip("The keeper, as she sets his own bowl on the counter.")]
        public string HisMeal;
        public CafeGuestLine[] Guests = Array.Empty<CafeGuestLine>();

        public string Of(string npcId)
        {
            foreach (CafeGuestLine g in Guests) if (g.NpcId == npcId) return g.Text;
            return null;
        }
    }

    /// <summary>
    /// <b>The serving of a cafe, in its room.</b> It tells <see cref="CafeService"/> who sits and for how long (read off
    /// the villagers' own days), moves the keeper from job to job (<see cref="CafeKeeper"/>), draws every bowl and coin
    /// where it is, and offers the player the same deeds the keeper does (<see cref="CafeSpot"/>). The keeper serves
    /// everybody unless the player lends a hand, so the first guest of the morning is always shown by her.
    /// Presentation and play only: nothing is saved, and a new day, or coming back from elsewhere, begins it afresh.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(50)]   // LateUpdate: after the figures stand where they stand this frame
    public sealed class CafeServing : MonoBehaviour
    {
        [Serializable]
        public sealed class Rules
        {
            [Tooltip("Off: nobody is served here.")]
            public bool On;
            [Header("The morning's stock")]
            [Min(1)] public int Bowls = 4;
            [Min(0)] public int SoupBowls = 40;
            [Tooltip("What a bowl of chowder costs.")]
            [Min(0)] public int ChowderPrice = 6;

            [Header("Guests, real seconds")]
            [Tooltip("From the spoon taken up to the spoon laid down.")]
            [Min(0.1f)] public float EatSeconds = 10.82f;
            [Tooltip("How much of that time has gone when the bowl looks half empty, and empty.")]
            [Range(0f, 1f)] public float HalfEatenAt01 = 0.45f, EatenAt01 = 0.85f;
            [Tooltip("Whoever still eats lays the spoon down this long before he must go.")]
            [Min(0f)] public float PayBeforeLeavingSeconds = 4.5f;
            [Tooltip("What a guest does, in order; he rests once in so many spoonfuls.")]
            public CafeClip SpoonUp = new CafeClip("spoonUp", 0.9f), Eat = new CafeClip("eatSeated", 2.2f),
                            Rest = new CafeClip("soupRest", 2.42f), SpoonDown = new CafeClip("spoonDown", 0.9f),
                            Pay = new CafeClip("coinsSeated", 1.62f, 0.99f);
            [Min(1)] public int SpoonfulsToARest = 2;

            [Header("The keeper, real seconds")]
            [Min(0.1f)] public float KeeperWalkMetresPerSecond = 1.3f;
            [Tooltip("A guest sits this long before she goes for his bowl.")]
            [Min(0f)] public float ServesAfterSeconds = 1.5f;
            [Tooltip("With the player helping: she only steps in when a guest has this long left.")]
            [Min(0f)] public float StepsInBeforeLeavingSeconds = 17f;
            [Tooltip("Coins and eaten bowls lie this long before she sees to them; longer with help about.")]
            [Min(0f)] public float ClearsSeconds = 3f;
            [Min(0f)] public float ClearsForHelpSeconds = 30f;
            [Tooltip("The player counts as helping for this long after his last deed here.")]
            [Min(0f)] public float HelpLastsSeconds = 45f;
            [Tooltip("She begins no job when her day moves her on sooner than this.")]
            [Min(0f)] public float BeginsNoLaterSeconds = 25f;

            [Header("Her hands: the movements are in the table of hand movements (HandActs), by these names")]
            public string TakeWay = "bowl.take", LiftWay = "bowl.lift", SetWay = "bowl.set", SetUpWay = "bowl.set_up",
                          LadleWay = "bowl.ladle", WashWay = "bowl.wash", EatWay = "bowl.eat";
            public CafeClip CoinsTake = new CafeClip("coinsTake", 1.62f, 0.63f), CoinsGive = new CafeClip("coinsGive", 1.62f, 0.99f);
            [Tooltip("A thing she takes up or puts down goes between its place and her hand in this time.")]
            [Min(0f)] public float HandOverSeconds = 0.18f;
            public string WalkState = "walk", CarryWalkState = "twoHandWalk", CarryIdleState = "twoHandIdle";
            [Tooltip("How far under her palms a bowl's foot hangs.")]
            [Min(0f)] public float BowlUnderPalmsMetres = 0.045f;
            [Tooltip("Where a carried bowl is from her feet when no figure is drawn: ahead, and up.")]
            public Vector2 CarriedAheadUp = new Vector2(0.34f, 1.05f);

            [Header("The player")]
            [Min(0.1f)] public float ReachMetres = 1.25f;
            [Min(0.1f)] public float SetDownAheadMetres = 0.45f;
            [Tooltip("What he carried out of the room comes home once he is this far from it.")]
            [Min(1f)] public float ComesHomeMetres = 16f;

            [Header("The player's own bowl, once he has served somebody")]
            [Tooltip("The food it is (a FoodDef's item).")]
            public string MealItem = "food.chowder";
            [Tooltip("From this hour: the end of the breakfasts.")]
            [Range(0f, 24f)] public float MealFromHour = 8.75f;
            [Tooltip("He empties it in his hands in this time.")]
            [Min(0.1f)] public float MealSeconds = 3.63f;

            [Header("Where things are, metres east and north of the building's middle")]
            public Vector2 KeeperHome = new Vector2(0.75f, 1.55f);
            [Tooltip("The way she walks: one line through the room, over free floor.")]
            public Vector2[] Lane = Array.Empty<Vector2>();
            [Tooltip("The aisle the front tables are served from lies this far north.")]
            public float AisleNorth = -2f;
            public CafePost Stack, Pot, Till, Sink, Counter;
            [Min(0f)] public float BowlFromSeat = 0.42f;
            [Min(0f)] public float StandFromBowl = 0.62f;
            [Tooltip("Where a guest lays his coins and his spoon lies, from the bowl: to his right, and ahead.")]
            public Vector2 CoinsFromBowl = new Vector2(0.2f, -0.02f), SpoonFromBowl = new Vector2(0.2f, -0.06f);
            [Min(0f)] public float TableUpMetres = 0.75f;
            [Tooltip("From where one stands to wash to the sink's middle.")]
            [Min(0f)] public float SinkAheadMetres = 0.8f;
            [Tooltip("One bowl on another, how much higher.")]
            [Min(0f)] public float StackStepMetres = 0.075f;

            [Header("Pictures")]
            public Sprite CleanBowl, FullBowl, HalfBowl, EatenBowl, Coins, Spoon;
            [Tooltip("One clean bowl, two in each other, and so on.")]
            public Sprite[] Stacks = Array.Empty<Sprite>();
            [Tooltip("The big pot as it stands, while somebody has its ladle; the sink with room for the clean bowls.")]
            public Sprite PotLadleOut, SinkClear;

            public string WayNameOf(CafeDeed deed)
            {
                switch (deed)
                {
                    case CafeDeed.TakeBowl: return TakeWay;
                    case CafeDeed.Fill: return LadleWay;
                    case CafeDeed.Serve: return SetWay;
                    case CafeDeed.Clear: case CafeDeed.TakeMeal: return LiftWay;
                    case CafeDeed.Wash: return WashWay;
                    case CafeDeed.PutBowlBack: case CafeDeed.PourBack: case CafeDeed.SetMeal: return SetUpWay;
                    default: return null;
                }
            }

            public HandActDef.Row WayOf(CafeDeed deed)
            {
                if (deed == CafeDeed.TakeCoins || deed == CafeDeed.PutInTill)
                {
                    CafeClip c = deed == CafeDeed.TakeCoins ? CoinsTake : CoinsGive;
                    return new HandActDef.Row { ClipRight = c.State, ContactSeconds = c.ContactSeconds, LengthSeconds = c.Seconds };
                }
                HandActDef.Shipped.TryWay(WayNameOf(deed), out HandActDef.Row row);
                return row;
            }

            public bool ShowsItself(CafeDeed deed) => HandActDef.Shipped.TryWay(WayNameOf(deed), out HandActDef.Row row) && row.ClipShowsIt;

            public CafePost PostFor(CafeDeed deed)
            {
                switch (deed)
                {
                    case CafeDeed.TakeBowl: case CafeDeed.PutBowlBack: return Stack;
                    case CafeDeed.Fill: case CafeDeed.PourBack: return Pot;
                    case CafeDeed.PutInTill: return Till;
                    case CafeDeed.SetMeal: case CafeDeed.TakeMeal: return Counter;
                    default: return Sink;
                }
            }
        }

        [Serializable]
        public struct Stations
        {
            [Tooltip("The station of each chair, table by table in the order of the cafe's tables.")]
            public string[] Seats;
            [Tooltip("The keeper's station while she serves.")]
            public string Keeper;
        }

        private CafeHouse _house;
        private CafeDef _def;
        private BuildingInterior _room;
        private CafeKeeper _keeper;
        private NpcFigureStand _keeperStand;
        private KeeperErrand _errand;
        private GuestErrand[] _guestErrands;
        private NpcFigureStand[] _guests;
        private float[] _leavesIn;
        private bool[] _seen;
        private CafeCarried _players;
        private HeldFoodInteraction _mealInHand;
        private readonly List<CafeSpot> _spots = new List<CafeSpot>();
        private SpriteRenderer[] _bowls, _coins, _spoons, _tables;
        private SpriteRenderer _stack, _hers, _sink, _pot, _meal, _counter;
        private Sprite _potAsItWas;
        private CarriedByHand _herHands;
        private float[] _slid;
        private Vector2[] _slidFrom;
        private double _last = double.NaN;
        private int _day = int.MinValue;
        private float _helpFor;
        private bool _keeperAway;
        private CafeThing _herShown;
        private bool _herClipShowed;
        private float _eats = -1f, _answersIn = -1f;
        private bool _saidForHim;
        private CafeNotes _notes;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() { Served.Clear(); }

        public CafeService Service { get; private set; }
        public CafeKeeper Keeper => _keeper;
        public Rules Serving => _def.Serving;
        public CafeWords Words => _def.Words;
        public IReadOnlyList<CafeSpot> Spots => _spots;
        public CafeCarried PlayersThing => _players;
        public bool PlayerInside => _room != null && _room.IsInside;
        public bool Helped => _helpFor > 0f;
        /// <summary>The player is emptying his bowl.</summary>
        public bool PlayerEats => _eats >= 0f;
        /// <summary>The picture of what the keeper carries (for plates and tests).</summary>
        public SpriteRenderer KeepersPicture => _hers;

        private static readonly List<CafeServing> Served = new List<CafeServing>();

        /// <summary>Does the press belong to the serving, though somebody to talk to is right there? With something of the
        /// room in his hands it does, and at the table he served himself and the counter where his own bowl stands.
        /// Otherwise a press before a guest talks to him, as anywhere.</summary>
        internal static bool TakesThePress(in InteractActor actor)
        {
            for (int i = 0; i < Served.Count; i++) if (Served[i].PlayerInside && Served[i].HasWorkAt(actor)) return true;
            return false;
        }

        private bool HasWorkAt(in InteractActor actor)
        {
            bool carries = PlayersHeld != CafeThing.None;
            if (carries && MayEat(_players)) return true;
            for (int i = 0; i < _spots.Count; i++)
            {
                CafeSpot s = _spots[i];
                bool his = carries || s.Which == CafeSpot.Kind.Counter || (s.Which == CafeSpot.Kind.Seat && Service.PlayerServed(s.Seat));
                if (his && InteractResolver.Qualifies(s, actor, actor.Facing, -1f, out _)) return true;
            }
            return false;
        }

        /// <summary>The serving of a house that serves, or null.</summary>
        internal static CafeServing For(CafeHouse house)
        {
            if (house.Def == null || !house.Def.Serving.On) return null;
            if (!house.TryGetComponent(out CafeServing s)) s = house.gameObject.AddComponent<CafeServing>();
            s.Begin(house);
            return s;
        }

        private void Begin(CafeHouse house)
        {
            if (_house == house) return;
            _house = house;
            _def = house.Def;
            _room = house.GetComponent<BuildingInterior>();
            int seats = _def.SeatCount;
            _guests = new NpcFigureStand[seats];
            _guestErrands = new GuestErrand[seats];
            _leavesIn = new float[seats];
            _seen = new bool[seats];
            _errand = new KeeperErrand(this);
            Transform things = house.transform.Find(CafeHouse.PropsChildName);
            if (things == null) things = house.transform;
            var all = new GameObject("Serving").transform;
            all.SetParent(things, false);
            _stack = Pictures(all, "Clean bowls", 1)[0];
            _spoons = Pictures(all, "Spoon", seats);
            _slid = new float[seats];
            _slidFrom = new Vector2[seats];
            _bowls = Pictures(all, "Bowl", seats);
            _coins = Pictures(all, "Coins", seats);
            _meal = Pictures(all, "The player's bowl", 1)[0];
            _counter = NearestPicture(things, _house.FloorPoint(new Vector2(Serving.Counter.At.x, Serving.Counter.At.y), 0f), 0.75f);
            _tables = new SpriteRenderer[seats];
            for (int i = 0, t = 0; t < _def.Tables.Length; t++)
                for (int s = 0; s < _def.Tables[t].Seats.Length; s++) _tables[i++] = NearestPicture(things, _house.FloorPoint(_def.Tables[t].Position, 0f));
            if (_counter != null) _meal.transform.SetParent(_counter.transform, true);   // the counter is sorted as one, with what stands on it
            _sink = NearestPicture(things, _house.FloorPoint(new Vector2(Serving.Sink.Stand.x, Serving.Sink.Stand.y + Serving.SinkAheadMetres), 0f));
            if (_sink != null && Serving.SinkClear != null) _sink.sprite = Serving.SinkClear;
            _pot = NearestPicture(things, _house.FloorPoint(Serving.Pot.At, 0f));
            if (_pot != null) _potAsItWas = _pot.sprite;
            _hers = new GameObject("Keeper's hands").AddComponent<SpriteRenderer>();
            _hers.transform.SetParent(house.transform, false);
            _hers.enabled = false;
            _spots.Add(new CafeSpot(this, CafeSpot.Kind.Bowls));
            _spots.Add(new CafeSpot(this, CafeSpot.Kind.Pot));
            _spots.Add(new CafeSpot(this, CafeSpot.Kind.Till));
            _spots.Add(new CafeSpot(this, CafeSpot.Kind.Sink));
            _spots.Add(new CafeSpot(this, CafeSpot.Kind.Counter));
            for (int i = 0; i < seats; i++) { _spots.Add(new CafeSpot(this, CafeSpot.Kind.Seat, i)); _guestErrands[i] = new GuestErrand(this, i); }
            Afresh();
            if (isActiveAndEnabled) Offer(true);
        }

        private SpriteRenderer[] Pictures(Transform under, string name, int count)
        {
            var all = new SpriteRenderer[count];
            for (int i = 0; i < count; i++)
            {
                all[i] = new GameObject(name + " " + (i + 1)).AddComponent<SpriteRenderer>();
                all[i].transform.SetParent(under, false);
                all[i].enabled = false;
            }
            return all;
        }

        private static SpriteRenderer NearestPicture(Transform among, Vector2 at, float near = 0.25f)
        {
            SpriteRenderer best = null;
            foreach (Transform t in among)
            {
                float d = ((Vector2)t.position - at).sqrMagnitude;
                if (d < near * near && t.TryGetComponent(out SpriteRenderer sr)) { best = sr; near = Mathf.Sqrt(d); }
            }
            return best;
        }

        private void OnEnable() { if (_house != null) Offer(true); }

        private void OnDisable()
        {
            Offer(false);
            Release();
            _last = double.NaN;
        }

        private void OnDestroy() { if (_players != null) Destroy(_players.gameObject); }

        private void Offer(bool on)
        {
            Served.Remove(this);
            if (on) Served.Add(this);
            foreach (CafeSpot s in _spots) { Interactables.Unregister(s); if (on) Interactables.Register(s); }
        }

        /// <summary>A new morning, or nobody has looked for a while.</summary>
        private void Afresh()
        {
            Release();
            Service = new CafeService(Serving, _def.SeatCount);
            _notes ??= new CafeNotes(_def.Id);
            _notes.TakeUp(Service, _day);
            _keeper = new CafeKeeper(Serving, Service, _def.Tables);
            _helpFor = 0f;
            _answersIn = -1f;
            _saidForHim = false;
            if (PlayerEats && _players != null) _players.Become(CafeThing.EatenBowl, 0);
            _eats = -1f;
            if (_players != null)
            {
                if (_players.LiesOutside) { Destroy(_players.gameObject); _players = null; }
                else if (_players.Thing != CafeThing.Coins)   // still in his hands: one fewer on the stack
                {
                    CafeThing gone = CafeThing.None; int none = 0;
                    Service.Do(CafeDeed.TakeBowl, ref gone, ref none);
                }
            }
        }

        private void Release()
        {
            if (_keeperStand != null) _keeperStand.Errand = null;
            _keeperStand = null;
            if (_guests == null) return;
            for (int i = 0; i < _guests.Length; i++)
            {
                if (_guests[i] != null) _guests[i].Errand = null;
                _guests[i] = null;
                _seen[i] = false;
            }
        }

        // ---- the room as it goes -------------------------------------------------------------------------

        private void Update()
        {
            IGameClock clock = GameServices.Clock;
            if (_house == null || clock == null) return;
            double now = clock.TotalSeconds;
            float passed = double.IsNaN(_last) ? 0f : (float)(now - _last);
            // Time was set, slept through or not watched: what happened in it is not played back.
            bool fresh = double.IsNaN(_last) || passed < 0f || passed > 5f || clock.DayIndex != _day;
            _last = now;
            _day = clock.DayIndex;
            if (fresh) { Afresh(); passed = 0f; }
            Tick(passed, fresh);
            _notes.Keep(Service, _day);
        }

        private void Tick(float seconds, bool fresh)
        {
            _helpFor = Mathf.Max(0f, _helpFor - seconds);
            FindPeople(fresh);
            Service.Step(seconds);
            BringHome();
            EatOn(seconds);
            Service.MealTime = PlayerInside && GameServices.Clock.HourOfDay >= Serving.MealFromHour;
            if (_keeperStand == null) { if (!_keeper.AtRest) _keeper.EmptyHands(); return; }
            if (!_keeperStand.IsFreeAtStation) { _keeperAway = true; return; }   // somebody talks to her: the soup waits
            if (_keeperAway) { _keeperAway = false; _keeper.StandAt(Serving.KeeperHome); }
            bool brings = _players != null && !_players.LiesOutside && PlayerInside && _players.Thing == CafeThing.FullBowl;
            if (_answersIn >= 0f && (_answersIn -= seconds) < 0f) Say(_keeperStand, _def.Lines.FirstServed);
            bool mealSet = Service.MealSet;
            CafeDeed before = _keeper.Deed;
            int serves = _keeper.Deed == CafeDeed.Serve && _keeper.Held == CafeThing.FullBowl ? _keeper.Seat : -1;
            _keeper.Step(seconds, Helped, brings, _house.IsOpen && _keeperStand.SecondsLeftAtStation > Serving.BeginsNoLaterSeconds, _leavesIn);
            if (serves >= 0 && _keeper.Held == CafeThing.None)
            {
                HersIsSetDown(serves);
                if (Helped && PlayerInside && !_saidForHim) { _saidForHim = true; Say(_keeperStand, _def.Lines.ServedForHim); }
            }
            if (!mealSet && Service.MealSet) Say(_keeperStand, _def.Lines.HisMeal);
            if (before != CafeDeed.TakeBowl && _keeper.Deed == CafeDeed.TakeBowl && !Service.MealDue) ShowsHim();
        }

        private void FindPeople(bool fresh)
        {
            for (int i = 0; i < _seen.Length; i++) _seen[i] = false;
            NpcFigureStand keeper = null;
            IReadOnlyList<NpcFigureStand> all = NpcFigureStand.Active;
            for (int n = 0; n < all.Count; n++)
            {
                NpcFigureStand who = all[n];
                string at = who.StationNow;
                if (at == null || who.gameObject.scene != gameObject.scene) continue;
                if (at == _def.ServingStations.Keeper) { keeper = who; continue; }
                int seat = Array.IndexOf(_def.ServingStations.Seats, at);
                if (seat < 0 || !who.IsSettledInSeat) continue;
                _seen[seat] = true;
                float left = (float)who.SecondsLeftAtStation;
                _leavesIn[seat] = left;
                if (_guests[seat] != who)
                {
                    _guests[seat] = who;
                    who.Errand = _guestErrands[seat];
                    if (fresh && who.SecondsAtStation > Serving.StepsInBeforeLeavingSeconds) Service.SitServed(seat);
                    else Service.Sit(seat);
                }
                Service.LeavesIn(seat, left);
            }
            for (int i = 0; i < _seen.Length; i++)
            {
                if (_seen[i] || _guests[i] == null) continue;
                _guests[i].Errand = null;
                _guests[i] = null;
                Service.Rise(i);
            }
            if (keeper == _keeperStand) return;
            if (_keeperStand != null) _keeperStand.Errand = null;
            _keeperStand = keeper;
            _herHands = null;
            _keeper.StandAt(Serving.KeeperHome);
            if (keeper != null) keeper.Errand = _errand;
        }

        private void BringHome()
        {
            if (_players == null || !_players.LiesOutside || PlayerInside) return;
            InteractActor him = InteractActorProbe.Current;
            if (!InteractActorProbe.Has || (him.Position - (Vector2)_players.transform.position).sqrMagnitude < Serving.ComesHomeMetres * Serving.ComesHomeMetres) return;
            Service.BringHome(_players.Thing, _players.Coins);
            Destroy(_players.gameObject);
            _players = null;
        }

        // ---- what is said --------------------------------------------------------------------------------------

        private void ShowsHim()
        {
            if (_notes.Lesson > 0 || !PlayerInside || GameServices.Clock.HourOfDay >= _def.Lines.WatchMeBeforeHour) return;
            _notes.Reached(1);
            Say(_keeperStand, _def.Lines.WatchMe);
        }

        private void HeIsServed(int seat)
        {
            NpcFigureStand guest = _guests[seat];
            NpcDef npc = NpcOf(guest);
            if (npc != null) Say(guest, _def.Lines.Of(npc.Id));
            if (_notes.Lesson > 1) return;
            _notes.Reached(2);
            _answersIn = _def.Lines.KeeperAnswersAfterSeconds;
        }

        private static NpcDef NpcOf(NpcFigureStand who) =>
            who != null && who.TryGetComponent(out VillagerRoutine v) && v.Routine != null ? v.Routine.Npc : null;

        private static void Say(NpcFigureStand who, string line)
        {
            NpcDef npc = NpcOf(who);
            if (npc == null || string.IsNullOrWhiteSpace(line)) return;
            Vector3 head = who.TryGetComponent(out Interactable talk) ? talk.BubbleAnchorOffset
                                                                      : new Vector3(0f, Interactable.DefaultBubbleHeightMetres, 0f);
            EventBus.Publish(new AmbientSpeechRequested(AmbientSpeechId.Next(), who.transform, head, npc.Id, npc.DisplayName, line,
                                                        npc.Voice != null ? npc.Voice.Id : null, AmbientSpeechKind.NpcToNpc));
        }

        // ---- his own bowl ---------------------------------------------------------------------------------------

        internal bool MayEat(CafeCarried thing) =>
            thing != null && thing == _players && !PlayerEats && PlayerInside
            && PlayersHeld == CafeThing.FullBowl && Service.Can(CafeDeed.Eat, CafeThing.FullBowl);

        private HeldFoodInteraction Meal =>
            _mealInHand ??= new HeldFoodInteraction(Serving.MealItem, "cafe.meal", () => _players.WorldPosition);

        // From the first spoonful on it is being eaten, and he may walk off with the rest of it.
        internal bool TryEatingReach(CafeCarried his, out HandReach reach)
        {
            reach = new HandReach(HandMove.Put, HandPlace.OtherHand, his.transform.position, his).By(Serving.EatWay);
            return Meal.CanEatServed;
        }

        internal void PlayerEatsIt()
        {
            if (!MayEat(_players) || !Meal.CanEatServed) return;
            CafeThing held = CafeThing.FullBowl; int none = 0;
            Service.Do(CafeDeed.Eat, ref held, ref none, -1, true);
            _eats = 0f;
        }

        // The bowl empties in his hands, and he is fed when it is empty.
        private void EatOn(float seconds)
        {
            if (!PlayerEats) return;
            if (_players == null) { _eats = -1f; return; }
            _eats += seconds;
            float gone = _eats / Serving.MealSeconds;
            CafeThing looks = gone < Serving.HalfEatenAt01 ? CafeThing.FullBowl : gone < 1f ? CafeThing.HalfBowl : CafeThing.EatenBowl;
            if (_players.Thing != looks) _players.Become(looks, 0);
            if (gone < 1f) return;
            _eats = -1f;
            Meal.TryEatServed(EatingPosture.Standing);
        }

        // ---- the player's own deeds ------------------------------------------------------------------------

        /// <summary>What of this cafe's is in a player's hands: the thing itself knows that it was lifted.</summary>
        internal CafeThing PlayersHeld => _players != null && _players.InHand ? _players.Thing : CafeThing.None;

        /// <summary>What of this cafe's these hands hold.</summary>
        public CafeThing HeldBy(ICarrier hands) =>
            _players != null && hands != null && CarriedItem.IsHeld(hands, _players) ? _players.Thing : CafeThing.None;

        /// <summary>True when the hands have something else in them that leaves no room for what the deed takes.</summary>
        internal bool HandsBusy(ICarrier hands, CafeDeed deed)
        {
            if (HeldBy(hands) != CafeThing.None) return false;
            if (hands is not IHandsCarrier two || two.Slots == null) return hands != null && hands.IsCarrying;
            return two.Slots.CanTake(HandLoad.Container, deed != CafeDeed.TakeCoins) != HandSlotRefusal.None;
        }

        internal bool PlayerDoes(CafeDeed deed, int seat, ICarrier hands, CafeSpot at)
        {
            if (deed == CafeDeed.None || hands is not IGivingHands giving) return false;
            if (HandsBusy(hands, deed))
            {
                EventBus.Publish(new InnerVoiceCue(InnerVoiceCues.ShelfHandsFull));
                return false;
            }
            CafeThing held = HeldBy(hands);
            int coins = held == CafeThing.None ? 0 : _players.Coins;
            Vector3 place = PlaceOf(at.Which, seat);
            if (!Service.Can(deed, held, seat)) return false;
            if (held == CafeThing.None)
            {
                // Into his hands first: a deed that cannot be finished is not begun.
                CafeThing next = deed == CafeDeed.TakeCoins ? CafeThing.Coins : deed == CafeDeed.Clear ? CafeThing.EatenBowl
                               : deed == CafeDeed.TakeMeal ? CafeThing.FullBowl : CafeThing.CleanBowl;
                CafeCarried thing = CafeCarried.Create(this, next, deed == CafeDeed.TakeCoins ? Service.CoinsAt(seat) : 0, place);
                if (!giving.TryTake(thing)) { Destroy(thing.gameObject); return false; }
                _players = thing;
                Service.Do(deed, ref held, ref coins, seat, true);
            }
            else
            {
                Service.Do(deed, ref held, ref coins, seat, true);
                if (held != CafeThing.None) _players.Become(held, coins);
                else
                {
                    giving.TryGive(_players, transform);
                    Destroy(_players.gameObject);
                    _players = null;
                }
            }
            _helpFor = Serving.HelpLastsSeconds;
            if (deed == CafeDeed.Serve) HeIsServed(seat);
            Draw();
            return true;
        }

        // ---- pictures --------------------------------------------------------------------------------------

        internal Sprite PictureOf(CafeThing thing)
        {
            switch (thing)
            {
                case CafeThing.CleanBowl: return Serving.CleanBowl;
                case CafeThing.FullBowl: return Serving.FullBowl;
                case CafeThing.HalfBowl: return Serving.HalfBowl;
                case CafeThing.EatenBowl: return Serving.EatenBowl;
                case CafeThing.Coins: return Serving.Coins;
                default: return null;
            }
        }

        /// <summary>On the floor under the place a hand goes to: what he walks up to and turns to.</summary>
        internal Vector2 SpotWorld(CafeSpot.Kind kind, int seat)
        {
            switch (kind)
            {
                case CafeSpot.Kind.Bowls: return _house.FloorPoint(Serving.Stack.At, 0f);
                case CafeSpot.Kind.Pot: return _house.FloorPoint(Serving.Pot.At, 0f);
                case CafeSpot.Kind.Till: return _house.FloorPoint(Serving.Till.At, 0f);
                case CafeSpot.Kind.Sink: return _house.FloorPoint(Serving.Sink.At, 0f);
                case CafeSpot.Kind.Counter: return _house.FloorPoint(Serving.Counter.At, 0f);
                default: return _house.FloorPoint(CafePlaces.Bowl(Serving, _def.Tables, seat), 0f);
            }
        }

        /// <summary>A deed done from one spot and facing one way; at a table he stands wherever he came to.</summary>
        internal bool TryStandFor(CafeDeed deed, out Vector2 feet, out float facing)
        {
            bool fixedSpot = deed == CafeDeed.TakeBowl || deed == CafeDeed.PutBowlBack || deed == CafeDeed.Fill || deed == CafeDeed.PourBack || deed == CafeDeed.Wash;
            CafePost post = fixedSpot ? Serving.PostFor(deed) : default;
            feet = fixedSpot ? (Vector2)_house.FloorPoint(post.Stand, 0f) : default;
            facing = post.HeadingDegrees;
            return fixedSpot;
        }

        internal Vector3 PlaceOf(CafeSpot.Kind kind, int seat)
        {
            switch (kind)
            {
                case CafeSpot.Kind.Bowls: return On(Serving.Stack, Mathf.Max(0, Service.CleanBowls - 1) * Serving.StackStepMetres);
                case CafeSpot.Kind.Pot: return On(Serving.Pot, 0f);
                case CafeSpot.Kind.Till: return On(Serving.Till, 0f);
                case CafeSpot.Kind.Sink: return On(Serving.Sink, 0f);
                case CafeSpot.Kind.Counter: return On(Serving.Counter, 0f);
                default: return _house.FloorPoint(CafePlaces.Bowl(Serving, _def.Tables, seat), Serving.TableUpMetres);
            }
        }

        private Vector3 On(in CafePost post, float more) => _house.FloorPoint(post.At, post.UpMetres + more);

        private void LateUpdate()
        {
            if (_house == null) return;
            Draw();
            DrawHers();
        }

        private void Draw()
        {
            int sink = _sink != null ? _sink.sortingOrder : 0;
            int clean = Mathf.Min(Service.CleanBowls, Serving.Stacks.Length);
            Put(_stack, clean > 0 ? Serving.Stacks[clean - 1] : null, On(Serving.Stack, 0f), sink + 1);
            for (int i = 0; i < _bowls.Length; i++)
            {
                int table = _tables[i] != null ? _tables[i].sortingOrder : 0;
                CafePlaces.Find(_def.Tables, i, out _, out CafeSeat chair);
                Vector2 at = CafePlaces.Bowl(Serving, _def.Tables, i);
                Vector3 stands = _house.FloorPoint(at, Serving.TableUpMetres);
                if (_slid[i] > 0f)
                {
                    stands = Vector3.Lerp(stands, _slidFrom[i], _slid[i] / Mathf.Max(0.001f, Serving.HandOverSeconds));
                    _slid[i] -= Time.deltaTime;
                }
                CafeGuest guest = Service.GuestAt(i);
                Put(_bowls[i], PictureOf(Service.BowlShownAt(i)), Over(stands, 2), table);
                Put(_coins[i], Service.CoinsAt(i) > 0 ? Serving.Coins : null, Over(OnTable(at, chair, Serving.CoinsFromBowl), 1), table);
                Put(_spoons[i], guest != CafeGuest.Eating ? Serving.Spoon : null, Over(OnTable(at, chair, Serving.SpoonFromBowl), 1), table);
            }
            Put(_meal, Service.MealOnCounter ? Serving.FullBowl : null, On(Serving.Counter, 0f), (_counter != null ? _counter.sortingOrder : 0) + 3);
            if (_pot == null || Serving.PotLadleOut == null) return;
            bool out_ = (_keeper.Reaching && _keeper.Deed == CafeDeed.Fill) || PlayersWay(out _) == Serving.LadleWay;
            Sprite pot = out_ ? Serving.PotLadleOut : _potAsItWas;
            if (_pot.sprite != pot) _pot.sprite = pot;
        }

        // What lies on a table has the table's own order, and is that little nearer: whoever stands before the table, one
        // order on, stands before all of it.
        private static Vector3 Over(Vector3 at, int layer) => new Vector3(at.x, at.y, at.z - layer * 0.002f);

        private Vector3 OnTable(Vector2 bowl, in CafeSeat chair, Vector2 from)
        {
            Vector2 ahead = SeatSorting.Ahead(chair.HeadingDegrees), right = new Vector2(ahead.y, -ahead.x);
            return _house.FloorPoint(bowl + right * from.x + ahead * from.y, Serving.TableUpMetres);
        }

        // What his hands are at, and whether the movement shows the bowl itself.
        private string PlayersWay(out bool clipShowsIt)
        {
            clipShowsIt = false;
            if (!PlayerInside || !InteractActorProbe.Has) return null;
            InteractActor him = InteractActorProbe.Current;
            IHandFigure figure = HandActs.FigureOf(him);
            return figure != null && figure.TryWay(out string way, out clipShowsIt) ? way : null;
        }

        private static void Put(SpriteRenderer r, Sprite sprite, Vector3 at, int order)
        {
            if (r.enabled != (sprite != null)) r.enabled = sprite != null;
            if (sprite == null) return;
            if (r.sprite != sprite) r.sprite = sprite;
            r.transform.position = at;
            if (r.sortingOrder != order) r.sortingOrder = order;
        }

        private void DrawHers()
        {
            if (_players != null)
            {
                PlayersWay(out bool his);
                bool seen = !his;
                if (_players.Picture.enabled != seen) _players.Picture.enabled = seen;
            }
            SpriteRenderer body = _keeperStand != null ? _keeperStand.GetComponent<SpriteRenderer>() : null;
            CafeThing held = _keeper.Held;
            bool clipShows = _keeper.Reaching && _keeper.Way.ClipShowsIt;
            // Coins go into her pocket: between the table and the till nobody sees them.
            bool carries = held != CafeThing.None && held != CafeThing.Coins && _keeperStand != null;
            if (!carries || clipShows)
            {
                if (_hers.enabled) _hers.enabled = false;
                _herHands?.Away(0);
                _herShown = CafeThing.None;
                _herClipShowed = clipShows;
                return;
            }
            if (!_hers.enabled) _hers.enabled = true;
            Sprite picture = PictureOf(held);
            if (_hers.sprite != picture) _hers.sprite = picture;
            if (body != null) _hers.sortingLayerID = body.sortingLayerID;
            Vector2 ahead = SeatSorting.Ahead(_keeper.Heading);
            Vector3 hand = _keeperStand.transform.position
                         + new Vector3(ahead.x * Serving.CarriedAheadUp.x, ahead.y * Serving.CarriedAheadUp.x * IsoGround.GroundDepthScale
                                       + Serving.CarriedAheadUp.y * IsoGround.HeightScale, 0f);
            _herHands ??= CarriedByHand.For(_keeperStand, body, Serving.HandOverSeconds, 1f);
            if (_herShown == CafeThing.None && !_herClipShowed && _herHands != null)
            {
                _hers.transform.position = HerPlace();   // it comes from where it stood
                _herHands.Stand(0, _hers);
            }
            _herShown = held;
            _herClipShowed = false;
            _hers.transform.position = hand;
            _herHands?.Carry(0, _hers, true, false, Serving.BowlUnderPalmsMetres * IsoGround.HeightScale, _keeper.Heading);
        }

        private void HersIsSetDown(int seat)
        {
            _slidFrom[seat] = _hers.transform.position;
            _slid[seat] = Serving.HandOverSeconds;
        }

        private Vector3 HerPlace()
        {
            if (_keeper.Seat >= 0) return PlaceOf(CafeSpot.Kind.Seat, _keeper.Seat);
            CafeDeed deed = _keeper.Deed;
            return On(Serving.PostFor(deed == CafeDeed.None ? CafeDeed.TakeBowl : deed), 0f);
        }

        // ---- what the figures are told -----------------------------------------------------------------------

        private sealed class KeeperErrand : IFigureErrand
        {
            private readonly CafeServing _s;
            public KeeperErrand(CafeServing s) => _s = s;

            public bool TryFeet(out Vector2 world, out float headingDegrees)
            {
                CafeKeeper k = _s._keeper;
                world = _s._house.FloorPoint(k.Feet, 0f);
                headingDegrees = k.Heading;
                return !k.AtRest;
            }

            public bool TryClip(out string stateKey, out float scrub01)
            {
                CafeKeeper k = _s._keeper;
                Rules r = _s.Serving;
                scrub01 = float.NaN;
                if (k.Reaching)
                {
                    stateKey = k.Way.ClipRight;
                    scrub01 = k.Reach01;
                    return !string.IsNullOrEmpty(stateKey);
                }
                bool both = k.Held != CafeThing.None && k.Held != CafeThing.Coins;
                stateKey = k.Walking ? both ? r.CarryWalkState : r.WalkState : both ? r.CarryIdleState : null;
                return stateKey != null;
            }
        }

        private sealed class GuestErrand : IFigureErrand
        {
            private readonly CafeServing _s;
            private readonly int _seat;
            public GuestErrand(CafeServing s, int seat) { _s = s; _seat = seat; }

            public bool TryFeet(out Vector2 world, out float headingDegrees) { world = default; headingDegrees = 0f; return false; }

            public bool TryClip(out string stateKey, out float scrub01)
            {
                CafeService s = _s.Service;
                return CafeMeal.TryClip(_s.Serving, s.GuestAt(_seat), s.SecondsAt(_seat), out stateKey, out scrub01);
            }
        }
    }

    /// <summary>A bowl of soup, second by second: the spoon up, so many spoonfuls and a rest, the spoon down, the coins.</summary>
    public static class CafeMeal
    {
        public static bool TryClip(CafeServing.Rules r, CafeGuest guest, float seconds, out string state, out float scrub01)
        {
            CafeClip now = default;
            float into = seconds;
            if (guest == CafeGuest.Paying) now = r.Pay;
            else if (guest == CafeGuest.Eating)
            {
                float down = r.EatSeconds - r.SpoonDown.Seconds;
                if (seconds < r.SpoonUp.Seconds) now = r.SpoonUp;
                else if (seconds >= down) { now = r.SpoonDown; into = seconds - down; }
                else
                {
                    float spoonfuls = r.SpoonfulsToARest * r.Eat.Seconds;
                    into = Mathf.Repeat(seconds - r.SpoonUp.Seconds, spoonfuls + r.Rest.Seconds);
                    if (into < spoonfuls) { now = r.Eat; into = Mathf.Repeat(into, r.Eat.Seconds); }
                    else { now = r.Rest; into -= spoonfuls; }
                }
            }
            state = now.State;
            scrub01 = now.Seconds > 0f ? Mathf.Clamp01(into / now.Seconds) : 0f;
            return !string.IsNullOrEmpty(state);
        }
    }
}
