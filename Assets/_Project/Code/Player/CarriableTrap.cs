using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>A pot in his hands</b>: one of the player's own traps, lifted off a stack and carried in both hands to
    /// another (<see cref="PotStackHands"/>). Its whole state is the ledger's (<see cref="PlayerPotStacks"/>): this
    /// is only the picture in his arms, made when he takes a pot and gone when he stacks or sets it. Not an
    /// <c>ISavedCarriable</c>: no held pot is ever saved; at a save the stacks write it back on the stack it came
    /// from (<see cref="PotStacksState.SaveRows"/>).
    ///
    /// <para><b>Drawn with the trap's mesh</b> when the app supplies one (<see cref="AttachMesh"/>): two pictures of
    /// the one pot, its length across his chest when he faces the camera or away, and along his body when he faces
    /// east or west, so the pot turns with him. The hands pose it between both hands with the existing two-hand
    /// carry (<see cref="IHandsNeeded"/> = 2). With no mesh it falls back to the trap's flat sprite.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CarriableTrap : MonoBehaviour, ICarriable, IHandLoad, IHandsNeeded
    {
        [SerializeField] private SpriteRenderer _renderer;
        private string _trapDefId = "";
        private GameObject _across, _along;
        private IHullMeshRenderer _acrossRenderer, _alongRenderer;
        private readonly List<Object> _made = new List<Object>();
        private int _facing = -1;
        private float _chestLift;

        public string TrapDefId => _trapDefId;
        public SpriteRenderer Renderer => _renderer;

        /// <summary>True when the pot is drawn with its mesh (else the flat sprite).</summary>
        public bool HasMesh => _across != null && _along != null;

        /// <summary>True when the picture shown now has the pot's length across his chest (facing north or south).</summary>
        public bool ShowsAcross => _across != null && _across.activeSelf;

        /// <summary>The facing index the carrier last showed it (0 = N, clockwise), or -1.</summary>
        public int LastFacing => _facing;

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

        /// <summary>
        /// Draw the pot with its mesh: <paramref name="across"/> has its length east-west, <paramref name="along"/>
        /// north-south, each standing on its own pivot (the pot's foot). Both become children of this pot; the
        /// objects in <paramref name="made"/> (meshes, defs) are destroyed with it. The flat sprite is hidden.
        /// </summary>
        public void AttachMesh(GameObject across, IHullMeshRenderer acrossRenderer, GameObject along,
                               IHullMeshRenderer alongRenderer, IEnumerable<Object> made, float chestLiftMeters = 0f)
        {
            if (across == null || along == null) return;
            _across = across;
            _along = along;
            _acrossRenderer = acrossRenderer;
            _alongRenderer = alongRenderer;
            _chestLift = Mathf.Max(0f, chestLiftMeters);
            foreach (GameObject g in new[] { across, along })
            {
                g.transform.SetParent(transform, worldPositionStays: false);
                g.transform.localPosition = Vector3.zero;
            }
            if (made != null)
                foreach (Object o in made)
                    if (o != null && !(o is GameObject)) _made.Add(o);
            if (_renderer != null) _renderer.enabled = false;
            _facing = -1;
            ShowFacing(2);
        }

        private void OnDestroy()
        {
            foreach (Object o in _made) if (o != null) Destroy(o);
            _made.Clear();
        }

        // ---- ICarriable ---------------------------------------------------------------------------------
        public string DefId => _trapDefId;
        public bool IsCarriable => true;
        public Transform Transform => transform;

        /// <summary>Four facings (0 = N, clockwise) when drawn with its mesh; the sprite has one.</summary>
        public int BakedFacings => HasMesh ? 4 : 1;

        public void ShowFacing(int facingIndex)
        {
            if (!HasMesh) return;
            LiftToChest();
            if (facingIndex == _facing) return;
            _facing = facingIndex;
            bool across = (facingIndex & 1) == 0;   // north or south: across his chest
            _across.SetActive(across);
            _along.SetActive(!across);
        }

        /// <summary>His hands have it, or its place has: it is drawn from its own foot, with no lift, at the depth
        /// (world z) of that foot in the figure's own frame.</summary>
        internal void StandOnItsFoot(float depth)
        {
            if (!HasMesh) return;
            _across.transform.localPosition = _along.transform.localPosition = Vector3.zero;
            if (_acrossRenderer != null) _acrossRenderer.HeldDepth = depth;
            if (_alongRenderer != null) _alongRenderer.HeldDepth = depth;
        }

        /// <summary>
        /// Raise the pot to his chest. The hands pose a held thing at their own pin: between his hands when the mesh
        /// figure draws him (already chest high, no lift), else at the held offset by his feet; the pot's foot is
        /// lifted to the chest lift above his feet whichever it is. Called with every pose; no allocation.
        /// </summary>
        private void LiftToChest()
        {
            if (_acrossRenderer != null) _acrossRenderer.HeldDepth = null;
            if (_alongRenderer != null) _alongRenderer.HeldDepth = null;
            float above = transform.parent != null ? transform.localPosition.y : 0f;
            float lift = Mathf.Max(0f, _chestLift - Mathf.Max(0f, above));
            var p = new Vector3(0f, lift, 0f);
            if (_across.transform.localPosition != p) _across.transform.localPosition = p;
            if (_along.transform.localPosition != p) _along.transform.localPosition = p;
        }

        public void RideSortingBand(int sortingLayerId, int sortingOrder)
        {
            if (_renderer != null)
            {
                _renderer.sortingLayerID = sortingLayerId;
                _renderer.sortingOrder = sortingOrder;
            }
            _acrossRenderer?.SetSorting(sortingLayerId, sortingOrder);
            _alongRenderer?.SetSorting(sortingLayerId, sortingOrder);
        }

        public void OnLifted(ICarrier carrier) { }
        public void OnPlaced() { }

        // ---- hands --------------------------------------------------------------------------------------
        /// <summary>A pot is a container-sized load: it shares a hand with nothing.</summary>
        public HandLoad HandLoad => HiddenHarbours.Core.HandLoad.Container;

        /// <summary>Carried in both arms (two hands).</summary>
        public int HandsNeeded => 2;
    }
}
