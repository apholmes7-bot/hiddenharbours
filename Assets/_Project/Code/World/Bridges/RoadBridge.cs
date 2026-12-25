using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// A placed road bridge (<see cref="RoadBridgeDef"/>), its middle at this transform. Walkers and wheels stand on the drawn deck;
    /// boats pass below the middle span, which carries no wall: there the walker's own step is kept on the deck, boat below or not.
    /// The side spans are walled along both parapets, so neither a hull nor a walker goes through them.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-10)]   // the restraint is on before the walker takes this tick's step
    public sealed class RoadBridge : MonoBehaviour, IRoadDeck, IWalkMovementConstraint, IHullSortingInput
    {
        [SerializeField] private RoadBridgeDef _def;
        [SerializeField] private string _placeId;

        // A walker's feet are this far below his body, with this much round them: he stops where the walls beside the span stop him.
        private const float FeetBelowBody = 0.7f, FeetRadius = 0.35f, EdgeMetres = 0.1f, OverlapMetres = 1f;

        private readonly WalkerHold _hold = new();
        private Rigidbody2D _body;

        public RoadBridgeDef Def => _def;
        public string Id => string.IsNullOrEmpty(_placeId) && _def != null ? _def.Id : _placeId;

        public void Configure(RoadBridgeDef def, string placeId) { _def = def; _placeId = placeId; }

        private void OnEnable() { StandableSurfaces.Register(this); HullSorting.AddOverhead(this); }
        private void OnDisable() { StandableSurfaces.Unregister(this); HullSorting.RemoveOverhead(this); _hold.Release(); }

        private void FixedUpdate()
        {
            if (_def == null) return;
            _body = _hold.Find();
            _hold.Set(this, _body != null && OnOpenSpan(_body.position - (Vector2)transform.position));
        }

        /// <summary>A hull from the near parapet's line on the water to the deck's drawn far edge lies under the span or behind it. South of
        /// that line she lies in front, mast and all.</summary>
        public bool TryOrderAt(Vector2 waterlinePivot, out int order)
        {
            order = 0;
            if (_def == null) return false;
            Vector2 from = waterlinePivot - (Vector2)transform.position;
            if (Mathf.Abs(from.x) > _def.HalfLength || from.y < -_def.HalfWidth || from.y > _def.DeckSortsAt) return false;
            order = HullSorting.OrderAt(transform.position.y + _def.DeckSortsAt);
            return true;
        }

        private bool OnOpenSpan(Vector2 fromMiddle) => Mathf.Abs(fromMiddle.x) <= _def.OpenSpanHalf + OverlapMetres && _def.Covers(fromMiddle);

        /// <inheritdoc/>
        public Vector2 ConstrainWalk(Vector2 destination)
        {
            if (_def == null || _body == null) return destination;
            Vector2 middle = transform.position, from = _body.position - middle, to = destination - middle;
            float rise = _def.RiseAt(to.x);
            float across = WalkerHold.Keep(from.y - _def.RiseAt(from.x), to.y - rise,
                -_def.HalfWidth + FeetBelowBody + FeetRadius, _def.HalfWidth + _def.StandingReach - EdgeMetres);
            return middle + new Vector2(to.x, rise + across);
        }

        public bool TryGetDeckElevation(Vector2 worldPos, out float deckElevation)
        {
            deckElevation = 0f;
            if (_def == null) return false;
            Vector2 from = worldPos - (Vector2)transform.position;
            if (!_def.Covers(from)) return false;
            deckElevation = _def.ElevationAt(from.x);
            return true;
        }
    }
}
