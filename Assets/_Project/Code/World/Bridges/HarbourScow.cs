using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// The placed scow (<see cref="HarbourScowDef"/>). Her deck is ground while it lasts under the feet
    /// (<see cref="IStandableSurface"/>); each physics step she moves to where the clock puts her and takes the walker on
    /// her deck along by the same step. Aboard, he is held in from her sides and her outer end; the end that meets a landing
    /// opens only while she lies there, and while she is away the landing's own end holds him ashore.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-10)]   // she moves before the walker takes this tick's step
    public sealed class HarbourScow : MonoBehaviour, IStandableSurface, IWalkMovementConstraint
    {
        [SerializeField] private HarbourScowDef _def;
        [SerializeField, Tooltip("Where her pivot lies at each landing, in the region's metres.")] private Vector2 _south, _north;

        private readonly WalkerHold _hold = new();
        private Rigidbody2D _body;
        private IsoCharacterSprite _hand;
        private bool _aboard;

        public HarbourScowDef Def => _def;
        public string Id => _def != null ? _def.Id : name;
        public Vector2 South => _south;
        public Vector2 North => _north;
        public float Heading { get; private set; }

        public void Configure(HarbourScowDef def, Vector2 south, Vector2 north) { _def = def; _south = south; _north = north; }

        private void OnEnable() { StandableSurfaces.Register(this); Move(carry: false); }
        private void OnDisable() { StandableSurfaces.Unregister(this); _hold.Release(); }
        private void FixedUpdate() => Move(carry: true);

        /// <summary>Where the clock puts her pivot, and which way she points.</summary>
        public Vector2 PlaceAt(double seconds, out bool northbound)
            => Vector2.Lerp(_south, _north, _def.ShareAt(seconds, Vector2.Distance(_south, _north), out northbound));

        private void Move(bool carry)
        {
            if (_def == null) return;
            Vector2 was = transform.position;
            float headed = Heading;
            double seconds = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0d;
            Vector2 now = PlaceAt(seconds, out _);
            Heading = _def.HeadingAt(seconds, Vector2.Distance(_south, _north)) % 360f;
            _body = _hold.Find();
            // He keeps his place on the planks: his stand in her frame before the step, put back after it, however far she
            // went in it (a slow frame, a clock put forward). Only one who was already aboard goes along, so nobody she
            // happens to appear under is taken off by her first step.
            Vector2 stand = default;
            bool stood = carry && _aboard && _body != null && OnDeck(was, headed, _body.position, out stand);
            if (stood && (now != was || headed != Heading)) _body.position = FromDeck(now, Heading, stand);
            transform.SetPositionAndRotation(new Vector3(now.x, now.y, transform.position.z), Quaternion.Euler(0f, 0f, -Heading));
            _aboard = carry && _body != null && OnDeck(now, Heading, _body.position, out _);
            _hold.Set(this, _aboard || (carry && _body != null && (AtEndOf(_south, -1f) || AtEndOf(_north, 1f))));
            if (_hand == null) _hand = GetComponentInChildren<IsoCharacterSprite>(true);
            if (_hand != null) _hand.HoldHeading(Heading);
        }

        private const float RailMetres = 0.3f, TouchMetres = 0.02f, LandingReachMetres = 3f;

        private bool LiesAt(Vector2 landing) => ((Vector2)transform.position - landing).sqrMagnitude <= TouchMetres * TouchMetres;

        // The last metres of a landing she has left. ashore: which way the land lies from her place there, +1 north or -1 south.
        private bool AtEndOf(Vector2 landing, float ashore)
        {
            Vector2 off = _body.position - landing;
            float past = off.y * ashore - _def.DeckSize.y * 0.5f;
            return !LiesAt(landing) && Mathf.Abs(off.x) <= _def.DeckSize.x * 0.5f && past >= -RailMetres && past <= LandingReachMetres;
        }

        /// <inheritdoc/>
        public Vector2 ConstrainWalk(Vector2 destination)
        {
            if (_def == null || _body == null) return destination;
            if (_aboard)
            {
                Vector2 pivot = transform.position;
                OnDeck(pivot, Heading, _body.position, out Vector2 from);
                OnDeck(pivot, Heading, destination, out Vector2 to);
                float side = _def.DeckSize.x * 0.5f - RailMetres, end = _def.DeckSize.y * 0.5f / IsoGround.GroundDepthScale - RailMetres;
                // She lies at a landing bow in, so the end that opens there is always her bow.
                bool open = LiesAt(_south) || LiesAt(_north);
                return FromDeck(pivot, Heading, new Vector2(WalkerHold.Keep(from.x, to.x, -side, side),
                    WalkerHold.Keep(from.y, to.y, -end, open ? float.PositiveInfinity : end)));
            }
            float edge = _def.DeckSize.y * 0.5f;
            if (AtEndOf(_south, -1f)) destination.y = WalkerHold.Keep(_body.position.y, destination.y, float.NegativeInfinity, _south.y - edge);
            else if (AtEndOf(_north, 1f)) destination.y = WalkerHold.Keep(_body.position.y, destination.y, _north.y + edge, float.PositiveInfinity);
            return destination;
        }

        // The ground is drawn foreshortened north to south, so her planks are turned in true metres and flattened after.
        private static Vector2 Turn(Vector2 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        private bool OnDeck(Vector2 pivot, float heading, Vector2 world, out Vector2 stand)
        {
            Vector2 off = world - pivot;
            stand = Turn(new Vector2(off.x, off.y / IsoGround.GroundDepthScale), heading);
            return Mathf.Abs(stand.x) <= _def.DeckSize.x * 0.5f && Mathf.Abs(stand.y) <= _def.DeckSize.y * 0.5f / IsoGround.GroundDepthScale;
        }

        private static Vector2 FromDeck(Vector2 pivot, float heading, Vector2 stand)
        {
            Vector2 v = Turn(stand, -heading);
            return pivot + new Vector2(v.x, v.y * IsoGround.GroundDepthScale);
        }

        public bool TryGetDeckElevation(Vector2 worldPos, out float deckElevation)
        {
            deckElevation = 0f;
            if (_def == null || !OnDeck(transform.position, Heading, worldPos, out _)) return false;
            deckElevation = FloatingPlatform.WaterLevelNow() + _def.Freeboard;
            return true;
        }
    }
}
