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
    }

    /// <summary>
    /// What the common key does with a loose fish. In his hand it offers a short list: put it in the bucket,
    /// eat it (if it can be eaten), set it down, let it go (with water in reach), or set down what is in the
    /// other hand. On the ground it can be picked up. A dug shellfish still goes straight in the bucket while
    /// there is room for it, so digging keeps its two presses.
    /// </summary>
    public sealed partial class CarriableCatch : IInteractable, IMultiActionInteractable, IHandsNeeded
    {
        [Tooltip("How close (m) he must be to pick it up off the ground.")]
        [SerializeField, Min(0f)] private float _reachMeters = 1.6f;

        private const float HeldReachMeters = 4f;

        // It is drawn hanging from his hand; a quarter turn lays it on its side.
        private const float LyingDegrees = 90f;

        private enum Act { None, Stow, Eat, SetDown, LetGo, OtherHand }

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

        public bool IsAvailable => _hasItem && HasCarrier && (_onGround || !Dug || RoomOnHim == null);

        public int Priority => _onGround ? CarryRung.Loose(_hands, this)
            : (RoomOnHim != null ? InteractPriority.CatchInHand : InteractPriority.Held + 1);

        public string VerbLabel => _onGround ? _pickUpLabel : Label(ActAt(0));

        public void Interact(in InteractActor actor) => Do(_onGround ? Act.None : ActAt(0), actor);

        // ---- the short list -------------------------------------------------------------------------

        public int ActionCount
        {
            get
            {
                if (_onGround) return 1;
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
            if (RoomOnHim != null && index-- == 0) return Act.Stow;
            if (_hands.FoodChoice != null && _hands.FoodChoice.IsAvailable && index-- == 0) return Act.Eat;
            if (index-- == 0) return Act.SetDown;
            if (index >= 0 && _hands.WaterWithinReach() && index-- == 0) return Act.LetGo;
            if (index == 0 && HeldPair.OtherSetDown(_hands, this) != null) return Act.OtherHand;
            return Act.None;
        }

        private string Label(Act act)
        {
            switch (act)
            {
                case Act.Stow: return RoomOnHim is IInteractable pail ? pail.VerbLabel : "Put it in the bucket";
                case Act.Eat: return _hands.FoodChoice.VerbLabel;
                case Act.LetGo: return _letGoLabel;
                case Act.OtherHand: return HeldPair.OtherSetDown(_hands, this).VerbLabel;
                default: return _setDownLabel;
            }
        }

        private void Do(Act act, in InteractActor actor)
        {
            if (!_hasItem || !HasCarrier) return;
            switch (act)
            {
                case Act.Stow: if (RoomOnHim is IInteractable pail) pail.Interact(actor); return;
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
