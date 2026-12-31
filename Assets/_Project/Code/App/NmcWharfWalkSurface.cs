using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.App
{
    /// <summary>The delivered wharf's convex fixed decks and sloping slipway panels.</summary>
    [DisallowMultipleComponent]
    public sealed class NmcWharfWalkSurface : MonoBehaviour, IStandableSurface, IStandableOutline, IReflectedUnderside, IStruckDeck
    {
        [SerializeField] string _id = "";
        [SerializeField] Vector2[] _polygon = System.Array.Empty<Vector2>();
        [SerializeField] Vector2 _slopeFrom, _slopeTo;
        [SerializeField] float _fromElevation, _toElevation;
        [Tooltip("What the calm water shows of this deck's underside where its reflected face draws no art (a pier " +
                 "on piles). None: the gaps stay open water. A solid wall needs none. Presentation only.")]
        [SerializeField] UndersideDef _underside;
        [SerializeField] bool _drawAtPlanHeight;
        public string Id => _id;

        public void ConfigureAtGrade(string id, Vector2[] polygon, Vector2 from, Vector2 to,
            float fromElevation, float toElevation)
        {
            _id = id;
            _polygon = polygon;
            _slopeFrom = from;
            _slopeTo = to;
            _fromElevation = fromElevation;
            _toElevation = toElevation;
            _drawAtPlanHeight = true;
        }
        public UndersideDef Underside => _underside;
        /// <summary>Name the underside piece (the wharf builder; presentation only).</summary>
        public void SetUnderside(UndersideDef underside) => _underside = underside;
        void OnEnable() => StandableSurfaces.Register(this);
        void OnDisable() => StandableSurfaces.Unregister(this);

        // ---- where a sea breaks on it (IStruckDeck, presentation only) ---------------------------------

        public Rect Extent
        {
            get
            {
                if (_polygon == null || _polygon.Length == 0) return default;
                Vector2 low = _polygon[0], high = _polygon[0];
                for (int i = 1; i < _polygon.Length; i++) { low = Vector2.Min(low, _polygon[i]); high = Vector2.Max(high, _polygon[i]); }
                return new Rect(low, high - low);
            }
        }

        public bool OnPiles => false;   // cribs, poured quays and rubble arms: the sea cannot run under

        /// <summary>A slanted wharf is drawn where it lies. The kit's own pieces are drawn round their middle, lifted
        /// by their height and squashed as the camera squashes them, so their front edge is drawn well up the wall.</summary>
        public float DrawnEdgeY(Vector2 edge)
        {
            if (_drawAtPlanHeight) return edge.y;
            float middle = Extent.center.y;
            return middle + StandableOutline.Lift(ElevationAt(edge)) + (edge.y - middle) * IsoGround.GroundDepthScale;
        }

        /// <summary>The row <c>TidalFaceWaterline</c> cuts the drawn wall at.</summary>
        public float DrawnWaterY(Vector2 edge, float level) => edge.y + TidalRide.ScreenRise(level, ElevationAt(edge));

        float ElevationAt(Vector2 at)
        {
            Vector2 axis = _slopeTo - _slopeFrom;
            float along = axis.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(at - _slopeFrom, axis) / axis.sqrMagnitude) : 0f;
            return Mathf.Lerp(_fromElevation, _toElevation, along);
        }

        /// <summary>The calm mirror's outline: the kit draws each corner its own deck height up the screen.</summary>
        public int GetDrawnOutline(Vector2[] drawn, float[] deckElevation)
        {
            if (_polygon == null || _polygon.Length < 3 || drawn == null || deckElevation == null) return 0;
            int n = Mathf.Min(_polygon.Length, Mathf.Min(drawn.Length, deckElevation.Length));
            for (int i = 0; i < n; i++)
            {
                float e = ElevationAt(_polygon[i]);
                drawn[i] = _drawAtPlanHeight ? _polygon[i] : new Vector2(_polygon[i].x, _polygon[i].y + StandableOutline.Lift(e));
                deckElevation[i] = e;
            }
            return n;
        }

        /// <inheritdoc/>
        public float DrawnLiftAt(Vector2 plan) => _drawAtPlanHeight ? 0f : StandableOutline.Lift(ElevationAt(plan));

        public bool TryGetDeckElevation(Vector2 at, out float elevation)
        {
            elevation = ElevationAt(at);
            if (_polygon == null || _polygon.Length < 3) return false;
            int sign = 0;
            for (int i = 0; i < _polygon.Length; i++)
            {
                Vector2 edge = _polygon[(i + 1) % _polygon.Length] - _polygon[i], delta = at - _polygon[i];
                float cross = edge.x * delta.y - edge.y * delta.x;
                if (Mathf.Abs(cross) <= 1e-5f) continue;
                int next = cross > 0 ? 1 : -1;
                if (sign != 0 && sign != next) return false;
                sign = next;
            }
            return true;
        }
    }
}
