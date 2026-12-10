using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>A pot in his hands</b>: one of the player's own traps, lifted off a stack and carried in both hands to
    /// another (<see cref="PotStackHands"/>). Its whole state is the ledger's (<see cref="PlayerPotStacks"/>): this
    /// is only the picture in his arms, made when he takes a pot and gone when he stacks it. Not an
    /// <c>ISavedCarriable</c>: with no save step a pot in hand at a save is not written (see the stacks' save list).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CarriableTrap : MonoBehaviour, ICarriable, IHandLoad, IHandsNeeded
    {
        [SerializeField] private SpriteRenderer _renderer;
        private string _trapDefId = "";

        public string TrapDefId => _trapDefId;
        public SpriteRenderer Renderer => _renderer;

        public static CarriableTrap Create(string trapDefId, Sprite sprite, Transform parent)
        {
            var go = new GameObject("CarriedPot(" + (trapDefId ?? "") + ")");
            if (parent != null) go.transform.SetParent(parent, worldPositionStays: false);
            var trap = go.AddComponent<CarriableTrap>();
            trap._trapDefId = trapDefId ?? "";
            trap._renderer = go.AddComponent<SpriteRenderer>();
            trap._renderer.sprite = sprite;
            return trap;
        }

        // ---- ICarriable ---------------------------------------------------------------------------------
        public string DefId => _trapDefId;
        public bool IsCarriable => true;
        public Transform Transform => transform;
        public int BakedFacings => 1;
        public void ShowFacing(int facingIndex) { }

        public void RideSortingBand(int sortingLayerId, int sortingOrder)
        {
            if (_renderer == null) return;
            _renderer.sortingLayerID = sortingLayerId;
            _renderer.sortingOrder = sortingOrder;
        }

        public void OnLifted(ICarrier carrier) { }
        public void OnPlaced() { }

        // ---- hands --------------------------------------------------------------------------------------
        /// <summary>A pot is a container-sized load: it shares a hand with nothing.</summary>
        public HandLoad HandLoad => HiddenHarbours.Core.HandLoad.Container;

        /// <summary>Carried in both arms (owner ruling: two hands).</summary>
        public int HandsNeeded => 2;
    }
}
