using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// A bowl or the coins of a cafe while somebody carries them. In the player's hands it rides as every carried thing
    /// does; outside the room he can set it on the ground and take it up again, and nothing of it is saved. The room it
    /// belongs to (<see cref="CafeServing"/>) makes it, changes it and takes it back.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CafeCarried : MonoBehaviour, ICarriable, IHandLoad, IHandsNeeded, IInteractable, IHandAct
    {
        private CafeServing _home;
        private SpriteRenderer _picture;
        private Transform _ground;
        private bool _inHand;

        public CafeThing Thing { get; private set; }
        public int Coins { get; private set; }
        public SpriteRenderer Picture => _picture;
        public bool InHand => _inHand;
        public bool LiesOutside => !_inHand && _ground != null;

        internal static CafeCarried Create(CafeServing home, CafeThing thing, int coins, Vector3 at)
        {
            var go = new GameObject("CafeCarried");
            go.SetActive(false);
            go.transform.position = at;
            var c = go.AddComponent<CafeCarried>();
            c._home = home;
            c._picture = go.AddComponent<SpriteRenderer>();
            c.Become(thing, coins);
            go.SetActive(true);
            return c;
        }

        internal void Become(CafeThing thing, int coins)
        {
            Thing = thing;
            Coins = coins;
            _picture.sprite = _home.PictureOf(thing);
        }

        private void OnEnable() => Interactables.Register(this);
        private void OnDisable() => Interactables.Unregister(this);

        private void OnDestroy() { if (_ground != null) Destroy(_ground.gameObject); }

        public string DefId => Thing == CafeThing.Coins ? "cafe.coins" : "cafe.bowl";
        public HandLoad HandLoad => HandLoad.Container;
        public int HandsNeeded => Thing == CafeThing.Coins ? 1 : 2;
        public bool IsCarriable => true;
        public Transform Transform => this != null ? transform : null;
        public int BakedFacings => 1;
        public void ShowFacing(int facingIndex) { }

        public void RideSortingBand(int sortingLayerId, int sortingOrder)
        {
            _picture.sortingLayerID = sortingLayerId;
            _picture.sortingOrder = sortingOrder;
        }

        public void OnLifted(ICarrier carrier) => _inHand = true;

        public void OnPlaced() => _inHand = false;

        // ---- outside the room ----------------------------------------------------------------------

        public string Id => "cafe.carried";
        public string VerbLabel => _home.MayEat(this) ? _home.Words.Eat : _inHand ? _home.Words.SetDown : _home.Words.PickUp;
        public Vector2 WorldPosition => transform.position;
        public float ReachMeters => _home.Serving.ReachMetres;
        public int Priority => _inHand ? InteractPriority.LastResort : InteractPriority.Portable;
        public InteractContext Contexts => InteractContext.OnFoot;
        public bool RequiresFacing => false;
        public bool IsAvailable => _inHand ? _home.MayEat(this) || (!_home.PlayerInside && !_home.PlayerEats) : LiesOutside;

        bool IHandAct.TryHandReach(in InteractActor actor, int action, out HandReach reach)
        {
            reach = default;
            if (_home.MayEat(this)) return _home.TryEatingReach(this, out reach);
            reach = _inHand ? new HandReach(HandMove.Put, HandPlace.Ground, GroundFor(actor), this)
                            : new HandReach(HandMove.Take, HandPlace.Ground, transform.position, this);
            return true;
        }

        private Vector2 GroundFor(in InteractActor actor)
        {
            Vector2 way = actor.Facing.sqrMagnitude > 0.01f ? actor.Facing.normalized : Vector2.down;
            return actor.Position + way * _home.Serving.SetDownAheadMetres;
        }

        public void Interact(in InteractActor actor)
        {
            if (_home.MayEat(this)) { _home.PlayerEatsIt(); return; }
            if (HandActs.HandsOf(actor) is not IGivingHands hands) return;
            if (!_inHand) { hands.TryTake(this); return; }
            if (_ground == null) _ground = new GameObject("CafeCarriedGround").transform;
            _ground.position = GroundFor(actor);
            if (hands.TryGive(this, _ground)) _picture.sortingOrder = CafeFurnitureSet.OrderAt(transform.position.y);
        }
    }
}
