using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Art;

namespace HiddenHarbours.Player
{
    /// <summary>What a loose fish asks of whoever holds it (or last did): the acts its short list offers.</summary>
    internal interface IFishCarrier : IHandsCarrier
    {
        /// <summary>Where the carrier stands.</summary>
        Vector2 Feet { get; }

        /// <summary>The "Eat" act on what is held, or null when it is nothing that can be eaten.</summary>
        IInteractable FoodChoice { get; }

        /// <summary>The container on the carrier with room for this fish, or null.</summary>
        IHold RoomOnHimFor(in CatchItem item);

        /// <summary>Is there water near enough to put a fish back into?</summary>
        bool WaterWithinReach();

        /// <summary>Into the water it goes, kept nowhere.</summary>
        bool LetCatchGo(CarriableCatch fish);

        CarryRefusal LiftFish(CarriableCatch fish);

        CarryRefusal SetFishDown(CarriableCatch fish);

        bool TryReachForFish(CarriableCatch fish, bool onDeck, out HandReach reach);

        /// <summary>Is interact down right now, on whichever device it is bound to?</summary>
        bool ActKeyDown { get; }

        /// <summary>The one list a held press opens, kept so that opening it makes nothing.</summary>
        InteractChoiceList FishActs { get; }

        /// <summary>Say once that holding the key offers more.</summary>
        void TellOfFishActs();
    }

    /// <summary>
    /// What the common key does with a loose fish. In his hand, with a container near or on him that has room, a
    /// tap puts it in and a hold opens a short list: that container, eat it (if it can be eaten), set it down,
    /// let it go (with water in reach), or set down what is in the other hand. With nothing to take it the press
    /// opens the list at once, so it never lands on the grass or in the sea by a tap. On the ground it can be
    /// picked up. A dug shellfish still goes straight in the bucket on the press while there is room for it.
    /// </summary>
    public sealed partial class CarriableCatch : IInteractable, IMultiActionInteractable, IHandsNeeded, IHandDeed
    {
        [Tooltip("How close (m) he must be to pick it up off the ground.")]
        [SerializeField, Min(0f)] private float _reachMeters = 1.6f;

        private const float HeldReachMeters = 4f;

        // It is drawn hanging from his hand; a quarter turn lays it on its side.
        internal const float LyingDegrees = 90f;

        private enum Act { None, Stow, Eat, SetDown, LetGo, OtherHand, Keep }

        private IFishCarrier _hands;   // told by OnLifted, never looked up
        private YSortSprite _ySort;
        private bool _onGround;
        private string _setDownLabel, _letGoLabel, _pickUpLabel;

        /// <summary>Its row in the save while it lies on the ground; null otherwise.</summary>
        internal string LooseId { get; set; }

        private void NameActs()
        {
            _setDownLabel = $"Set the {_item.DisplayName} down";
            _letGoLabel = $"Let the {_item.DisplayName} go";
            _pickUpLabel = $"Pick up the {_item.DisplayName}";
        }

        private void InHand(IFishCarrier hands)
        {
            if (hands != null) _hands = hands;
            _onGround = false;
            _inHandSeconds = 0f;
            if (_ySort != null) _ySort.enabled = false;
            transform.localRotation = Quaternion.identity;
            ShowKeylines(true);
        }

        // On the ground it sorts by where it lies, as every other thing does.
        private void OnTheGround()
        {
            _onGround = true;
            ShowKeylines(false);
            transform.rotation = Quaternion.Euler(0f, 0f, LyingDegrees);
            if (_ySort == null) _ySort = gameObject.AddComponent<YSortSprite>();
            _ySort.enabled = false;
            _ySort.enabled = true;
        }

        private void ShowKeylines(bool on)
        {
            if (_group != null) _group.enabled = on;
            for (int i = 0; i < _keylines.Length; i++) if (_keylines[i] != null) _keylines[i].gameObject.SetActive(on);
        }

        private void OnEnable() => Interactables.Register(this);

        private void OnDisable() => Interactables.Unregister(this);

        // ---- IInteractable --------------------------------------------------------------------------

        public string Id => LooseId ?? "catch.in_hand";

        private bool HasCarrier => _hands is Object o ? o != null : _hands != null;

        public Vector2 WorldPosition => !_onGround && HasCarrier ? _hands.Feet : (Vector2)transform.position;

        public float ReachMeters => _onGround ? _reachMeters : HeldReachMeters;

        public InteractContext Contexts => InteractContext.OnFoot;

        public bool RequiresFacing => false;

        // Both hands to lift a long one off the ground; once it is in his arms the pose is the fish's own.
        public int HandsNeeded => _onGround && HandSlots.NeedsBothHands(CatchSize.LengthMeters(_item),
                                                                        GameServices.MaxOneHandFishLengthMeters) ? 2 : 1;

        private IHold RoomOnHim => HasCarrier ? _hands.RoomOnHimFor(in _item) : null;

        private bool Dug => _item.Category == FishCategory.Shellfish || _item.Category == FishCategory.Tidepool;

        /// <summary>It is on its way somewhere by a step that goes on by itself (the captain's lesson: onto the ice).
        /// Until it is there no press takes it, sets it down or puts it in his own bucket.</summary>
        public bool SpokenFor { get; set; }

        public bool IsAvailable => !SpokenFor && _hasItem && HasCarrier && (_onGround || !Dug || RoomOnHim == null);

        public int Priority => _onGround ? CarryRung.Loose(_hands, this)
            : (RoomOnHim != null ? InteractPriority.CatchInHand : InteractPriority.Held + 1);

        public string VerbLabel => _onGround ? _pickUpLabel : Label(ActAt(0));

        public void Interact(in InteractActor actor)
        {
            if (!_onGround && RoomOnHim is IInteractable container && TakesPress(container, actor)) return;
            Do(_onGround ? Act.None : ActAt(0), actor);
        }

        // ---- a tap or a hold ------------------------------------------------------------------------

        internal const string HoldForMoreLine = "Hold " + KeyNames.Interact + " for other choices.";

        /// <summary>The same with a gamepad in hand.</summary>
        internal const string PadHoldForMoreLine = "Hold " + KeyNames.PadConfirm + " for other choices.";

        [Tooltip("How long (s) it has been in his hand before he is told, once, that holding the key offers more.")]
        [SerializeField, Min(0f)] private float _tellAfterSeconds = 1f;

        private IInteractable _container;   // what the press now down (or the list it opened) is about
        private InteractActor _presser;
        private float _pressSeconds, _inHandSeconds;
        private bool _pressed, _listing, _acting;

        /// <summary>
        /// The key went down on a container that would take this fish. True: the fish answers it, on the
        /// release (in it goes) or once held long enough (the list). False: the container acts at once, as it
        /// does for a dug shellfish, aboard a boat, or when the key is not (or no longer) down.
        /// </summary>
        internal bool TakesPress(IInteractable container, in InteractActor actor)
        {
            if (!WouldTakePress(actor)) return false;
            _container = container;
            _presser = actor;
            _pressSeconds = 0f;
            _pressed = true;
            return true;
        }

        /// <summary>Whether a press on a container he stands to is the fish's to answer, tap or hold.</summary>
        internal bool WouldTakePress(in InteractActor actor)
        {
            if (_acting || _onGround || !_hasItem || Dug || !HasCarrier || actor.Context != InteractContext.OnFoot) return false;
            GameConfig config = GameServices.Config;
            return (config != null ? config.InteractChooserEnabled : GameConfig.DefaultInteractChooserEnabled) && _hands.ActKeyDown;
        }

        private void Update() => TickPress(Time.deltaTime);

        // ---- seen going there -----------------------------------------------------------------------

        bool IHandAct.TryHandReach(in InteractActor actor, int action, out HandReach reach)
        {
            reach = default;
            if (!_hasItem || !HasCarrier) return false;
            bool onDeck = actor.Context == InteractContext.OnDeck;
            if (_onGround) return _hands.TryReachForFish(this, onDeck, out reach);
            switch (ActAt(Mathf.Max(0, action)))
            {
                case Act.Stow:
                    if (Into == null || (action < 0 && WouldTakePress(actor))) return false;
                    reach = CarryHands.FishInto(actor, this, Into);
                    return true;
                case Act.SetDown: return _hands.TryReachForFish(this, onDeck, out reach);
                case Act.OtherHand:
                    return HeldPair.OtherSetDown(_hands, this) is IHandAct other && other.TryHandReach(actor, -1, out reach);
                default: return false;
            }
        }

        // What he chose at the press, whatever the list would read by the time he is there.
        HandDeed IHandDeed.DeedFor(int action)
        {
            if (_onGround) return null;
            Act act = ActAt(Mathf.Max(0, action));
            IInteractable into = Into;
            return (in InteractActor now) =>
            {
                if (this == null || !_hasItem || _onGround || !HasCarrier) return;
                if (act == Act.Stow && !StillBy(into, now)) return;
                _container = into;
                Do(act, now);
            };
        }

        // The bucket he reached for is still there to put it in.
        private bool StillBy(IInteractable into, in InteractActor now)
        {
            if (into == null || into is Object o && o == null) return false;
            return into is ICarriable c && CarriedItem.IsHeld(_hands, c)
                   || Vector2.Distance(now.Position, into.WorldPosition) <= into.ReachMeters + StowSlackMeters;
        }

        private const float StowSlackMeters = 0.1f;   // he shifts a hand's breadth as he bends

        /// <summary>One frame of the press (public so a test can drive it).</summary>
        public void TickPress(float seconds)
        {
            if (_onGround || !_hasItem || !HasCarrier) { _pressed = false; _container = null; return; }
            if (_container is Object gone && gone == null) { _pressed = false; _container = null; }
            if (!_pressed)
            {
                if (_container != null && !InteractChooser.IsOpen) _container = null;
                if (_inHandSeconds <= _tellAfterSeconds && (_inHandSeconds += seconds) > _tellAfterSeconds
                    && !Dug && RoomOnHim != null) _hands.TellOfFishActs();
                return;
            }
            if (InteractionGate.IsBlocked || ControlIntentGates.WorldStopped) { _pressed = false; return; }
            if (!_hands.ActKeyDown)
            {
                _pressed = false;
                IInteractable into = Into;
                if (into == null) return;
                HandActs.Do(_presser, CarryHands.FishInto(_presser, this, into),
                            (in InteractActor now) =>
                            {
                                if (this == null || !_hasItem || _onGround || !HasCarrier || !StillBy(into, now)) return;
                                _container = into;
                                Do(Act.Stow, now);
                            });
                return;
            }
            _pressSeconds += seconds;
            GameConfig config = GameServices.Config;
            if (_pressSeconds < (config != null ? config.InteractHoldSeconds : GameConfig.DefaultInteractHoldSeconds)) return;
            _pressed = false;
            _listing = true;
            _hands.FishActs.BuildActionsOf(this, config != null ? config.InteractChooserMaxRows
                                                                : GameConfig.DefaultInteractChooserMaxRows);
            _listing = false;
            InteractChooser.Open(_hands.FishActs, _presser, 360f);
        }

        // ---- the short list -------------------------------------------------------------------------

        public int ActionCount
        {
            get
            {
                if (_onGround || (!_listing && Into != null)) return 1;   // one press, one act: the hold lists the rest
                int n = 0;
                while (ActAt(n) != Act.None) n++;
                return n;
            }
        }

        public string ActionLabel(int index) => _onGround ? _pickUpLabel : Label(ActAt(index));

        public bool ActionAvailable(int index) => true;

        public void Interact(in InteractActor actor, int index) => Do(_onGround ? Act.None : ActAt(index), actor);

        private Act ActAt(int index)
        {
            int row = 0;
            if (Into != null && row++ == index) return Act.Stow;
            if (_hands.FoodChoice != null && _hands.FoodChoice.IsAvailable && row++ == index) return Act.Eat;
            if (row++ == index) return Act.SetDown;
            if (_hands.WaterWithinReach() && row++ == index) return Act.LetGo;
            if (HeldPair.OtherSetDown(_hands, this) != null && row++ == index) return Act.OtherHand;
            // Nothing else to choose: still a list, so that one press never leaves it on the ground.
            return row == 1 && index == 1 ? Act.Keep : Act.None;
        }

        private IInteractable Into => _container ?? RoomOnHim as IInteractable;

        private string Label(Act act)
        {
            switch (act)
            {
                case Act.Stow: return Into != null ? Into.VerbLabel : "Put it in the bucket";
                case Act.Keep: return "Keep hold of it";
                case Act.Eat: return _hands.FoodChoice.VerbLabel;
                case Act.LetGo: return _letGoLabel;
                case Act.OtherHand: return HeldPair.OtherSetDown(_hands, this).VerbLabel;
                default: return _setDownLabel;
            }
        }

        private void Do(Act act, in InteractActor actor)
        {
            if (!_hasItem || !HasCarrier) return;
            _acting = true;   // what it hands the press on to must not hand it back
            try { Carry(act, actor); }
            finally { _acting = false; }
        }

        private void Carry(Act act, in InteractActor actor)
        {
            switch (act)
            {
                case Act.Keep: return;
                case Act.Stow: Into?.Interact(actor); return;
                case Act.Eat: _hands.FoodChoice.Interact(actor); return;
                case Act.OtherHand: HeldPair.OtherSetDown(_hands, this).Interact(actor); return;
                case Act.LetGo:
                    if (_hands.LetCatchGo(this)) EventBus.Publish(new DevNotice($"You let the {_item.DisplayName} go."));
                    return;
            }
            CarryRefusal refusal = _onGround ? _hands.LiftFish(this) : _hands.SetFishDown(this);
            EventBus.Publish(new DevNotice(refusal != CarryRefusal.None ? CarryMath.Message(refusal)
                : _onGround ? CarryMath.SetDownLine(_item.DisplayName, false) : $"You pick up the {_item.DisplayName}."));
        }
    }
}
