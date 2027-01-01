using HiddenHarbours.Art;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>A bag of one of his supplies, in both his arms or standing where he set it down.</b> It stays one of his
    /// supplies until it is emptied, so there is nothing to save: after a load it is back in the locker.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CarriableSupplyBag : MonoBehaviour, ISupplyBag, IHandLoad, IHandsNeeded, IInteractable, IHandAct, IDeckSetDownItem
    {
        private SupplyBagDef _def;
        private SpriteRenderer _renderer, _falls;
        private YSortSprite _ySort;
        private ICarrier _carrier;   // whoever has it
        private string _id;
        private int _facing;
        private float _tips = -1f;   // seconds into the tipping, or not yet

        public static CarriableSupplyBag Create(SupplyBagDef def, Vector3 at)
        {
            var go = new GameObject("SupplyBag(" + def.Id + ")");
            go.SetActive(false);
            go.transform.position = at;
            var bag = go.AddComponent<CarriableSupplyBag>();
            bag._def = def;
            bag._renderer = go.AddComponent<SpriteRenderer>();
            bag._ySort = go.AddComponent<YSortSprite>();
            var falls = new GameObject("Falls");
            falls.transform.SetParent(go.transform, false);
            bag._falls = falls.AddComponent<SpriteRenderer>();
            bag.Show();
            go.SetActive(true);
            return bag;
        }

        private void OnEnable()
        {
            SupplyBags.Out.Add(this);
            Interactables.Register(this);
            EventBus.Subscribe<GameLoaded>(OnGameLoaded);
        }

        private void OnDisable()
        {
            SupplyBags.Out.Remove(this);
            Interactables.Unregister(this);
            EventBus.Unsubscribe<GameLoaded>(OnGameLoaded);
        }

        // Another game, or this one from its last save: the bag is among the supplies that game has.
        private void OnGameLoaded(GameLoaded _) => Gone();

        private void Update()
        {
            if (_tips >= 0f)
            {
                _tips += Time.deltaTime;
                if (_tips >= _def.TipSeconds) Gone(); else Show();
            }
            // Used up some other way (packed in a cooler), or the game it was in is over.
            else if (SupplyLocker.Owned(GameServices.Save?.Current, _def.SupplyId) < SupplyBags.CountOut(_def.SupplyId)) Gone();
        }

        private void Gone()
        {
            if (Holder is CarryHands hands) hands.LetGoOfSupplyBag(this);
            _carrier = null;
            gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject);
        }

        private void Show()
        {
            _renderer.sprite = _def.PictureAt(_tips, _facing);
            _falls.sprite = _tips >= 0f ? _def.FallingAt(_tips, _facing) : null;
        }

        // ---- ISupplyBag ---------------------------------------------------------------------------------
        public SupplyBagDef Def => _def;
        public bool IsFullInHands => IsCarried && _tips < 0f;
        public void Empty()
        {
            if (_tips >= 0f) return;
            _tips = 0f;
            Show();
        }

        private ICarrier Holder => _carrier is Object o && o == null ? null : _carrier;
        private bool IsCarried => Holder is CarryHands hands && hands.Slots.SideOf(this) != CarryHandSide.None;

        // ---- ICarriable ---------------------------------------------------------------------------------
        public string DefId => _def != null ? _def.Id : "";
        public bool IsCarriable => _tips < 0f;
        public Transform Transform => transform;
        public int BakedFacings => _def != null ? _def.Ways : 1;
        public HandLoad HandLoad => HandLoad.Container;
        public int HandsNeeded => 2;

        public void ShowFacing(int facingIndex)
        {
            if (_facing == facingIndex) return;
            _facing = facingIndex;
            Show();
        }

        public void RideSortingBand(int sortingLayerId, int sortingOrder)
        {
            _renderer.sortingLayerID = _falls.sortingLayerID = sortingLayerId;
            _renderer.sortingOrder = sortingOrder;
            _falls.sortingOrder = sortingOrder + 1;
        }

        public void OnLifted(ICarrier carrier)
        {
            _carrier = carrier;
            _deck = null;
            _ySort.enabled = false;
        }

        public void OnPlaced()
        {
            _carrier = null;
            _deck = null;
            _ySort.enabled = true;
        }

        // ---- on a boat's deck ---------------------------------------------------------------------------
        private IDeckSetDown _deck;
        public SpriteRenderer DeckRenderer => _renderer;
        public void OnSetDownOnDeck(IDeckSetDown deck)
        {
            _carrier = null;
            _deck = deck;
            _ySort.enabled = false;
        }
        public void ShowDeckHeading(float compassDegrees) => ShowFacing(CarryMath.BakedFacingIndex(compassDegrees, BakedFacings));

        // ---- up, and down -------------------------------------------------------------------------------
        public string Id => _id ??= $"{DefId}#{GetEntityId()}";
        public string VerbLabel => IsCarried ? _def.SetDownLabel : _def.PickUpLabel;
        public Vector2 WorldPosition => DeckSetDownItems.WorldPosition(_deck, this, transform);
        public float ReachMeters => _def.PickUpReachMeters;
        public int Priority => IsCarried ? InteractPriority.LastResort : InteractPriority.Portable;
        public InteractContext Contexts => InteractContext.OnFoot | InteractContext.OnDeck;
        public bool RequiresFacing => false;
        public bool IsAvailable => _tips < 0f;

        bool IHandAct.TryHandReach(in InteractActor actor, int action, out HandReach reach)
        {
            reach = default;
            CarryHands hands = HandsOf(actor);
            return hands != null && hands.TryReachFor(this, actor.Context == InteractContext.OnDeck, out reach);
        }

        public void Interact(in InteractActor actor)
        {
            CarryHands hands = HandsOf(actor);
            if (hands == null) return;
            CarryRefusal refusal = IsCarried ? hands.TryPlace(this, actor.Context == InteractContext.OnDeck) : hands.TryPickUp(this);
            string why = CarryMath.Message(refusal);
            if (refusal != CarryRefusal.None && why != null) EventBus.Publish(new DevNotice(why));
        }

        private CarryHands HandsOf(in InteractActor actor) => IsCarried ? (CarryHands)Holder : HandActs.HandsOf(actor) as CarryHands;
    }
}
