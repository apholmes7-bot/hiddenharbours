using System;
using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>A load whose reckoning is somebody else's</b> (<see cref="ILoadHands"/>): an armful of brushwood, a crate of
    /// potatoes, a clipboard. Taken up and set down by the hand like everything else he carries, and it lies where he left it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CarriableLoad : MonoBehaviour, ILooseLoad, ICarriable, IHandLoad, IHandsNeeded, IInteractable, IHandAct
    {
        private SpriteRenderer _renderer;
        private YSortSprite _ySort;
        private CarryHands _hands;
        private int _facing;

        public LoadLook Look { get; private set; }
        public Func<bool> StandsBack { get; set; }

        /// <summary>Under his arm, out of sight, while both hands work.</summary>
        internal bool Tucked { get => !_renderer.enabled; set => _renderer.enabled = !value; }
        public event Action<ILooseLoad> Lifted, Placed;

        public static CarriableLoad Create(LoadLook look, CarryHands hands)
        {
            var go = new GameObject("Load(" + look.Id + ")");
            go.SetActive(false);   // a candidate only once it is whole
            var load = go.AddComponent<CarriableLoad>();
            load.Look = look;
            load._hands = hands;
            load._renderer = go.AddComponent<SpriteRenderer>();
            load._ySort = go.AddComponent<YSortSprite>();
            load._ySort.enabled = false;
            load.ShowFacing(0);
            go.SetActive(true);
            return load;
        }

        public bool IsCarried => _hands != null && _hands.Slots.SideOf(this) != CarryHandSide.None;

        public void Spend()
        {
            if (this == null) return;
            if (IsCarried) _hands.TryStowInto(this, _hands.transform);
            gameObject.SetActive(false);   // gone at once; Destroy waits for the end of the frame
            Destroy(gameObject);
        }

        private void OnEnable() => Interactables.Register(this);
        private void OnDisable() => Interactables.Unregister(this);

        // ---- in the hands ----

        public string DefId => Look.Id;
        public bool IsCarriable => true;
        public Transform Transform => transform;
        public HandLoad HandLoad => HiddenHarbours.Core.HandLoad.Container;
        public int HandsNeeded => Look.Hands;
        public int BakedFacings => Look.Cells.Length;

        public void ShowFacing(int facingIndex)
        {
            _facing = Look.Cells.Length == 0 ? -1 : Mathf.Clamp(facingIndex, 0, Look.Cells.Length - 1);
            Sprite cell = _facing < 0 ? null : Look.Cells[_facing];
            if (!ReferenceEquals(_renderer.sprite, cell)) _renderer.sprite = cell;
        }

        public void RideSortingBand(int sortingLayerId, int sortingOrder)
        {
            _renderer.sortingLayerID = sortingLayerId;
            _renderer.sortingOrder = sortingOrder;
        }

        public void OnLifted(ICarrier carrier)
        {
            if (carrier is CarryHands hands) _hands = hands;
            _ySort.enabled = false;
            Lifted?.Invoke(this);
        }

        public void OnPlaced()
        {
            _ySort.enabled = true;
            if (gameObject.activeSelf && !IsCarried) Placed?.Invoke(this);
        }

        // ---- the press ----

        public string Id => "load." + Look.Id;
        public string VerbLabel => IsCarried ? Look.PutLabel : Look.TakeLabel;
        public Vector2 WorldPosition => transform.position;
        public float ReachMeters => Look.ReachMeters;
        public int Priority => IsCarried ? InteractPriority.Held : InteractPriority.Portable;
        public InteractContext Contexts => InteractContext.OnFoot;
        public bool RequiresFacing => false;
        public bool IsAvailable => !IsCarried || StandsBack == null || !StandsBack();

        bool IHandAct.TryHandReach(in InteractActor actor, int action, out HandReach reach)
        {
            reach = default;
            if (!IsCarried && HandActs.HandsOf(actor) is CarryHands hands) _hands = hands;
            return _hands != null && _hands.TryReachFor(this, false, out reach);
        }

        public void Interact(in InteractActor actor)
        {
            if (_hands == null) return;
            CarryRefusal no = IsCarried ? _hands.TryPlaceAhead(this) : _hands.TryPickUp(this);
            if (no != CarryRefusal.None && CarryMath.Message(no) is { } why) EventBus.Publish(new DevNotice(why));
        }
    }
}
