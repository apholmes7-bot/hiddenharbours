using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>A race's edges, inner and outer, all the way round. They go up piece by piece from the start and come down the
    /// same way. No collider on any of them: people and animals walk through, and only the racing machine is turned back.</summary>
    public sealed class TrackWalls : MonoBehaviour, ITrackEdges
    {
        private const int Headings = 32;            // drawn directions in half a turn
        private const float InnerShare = 0.85f;     // the inside of a hairpin never reaches the middle of its own bend
        private const float EvenStepMetres = 0.5f; // the edge is evened out in steps of this
        private const int EvenReach = 4;            // steps either way: in a hairpin it draws in and out no faster than a machine is turned
        private const float ViewRoomMetres = 3f;

        private struct Piece
        {
            public Vector2 At;
            public float FromStart;
            public SpriteRenderer Drawn;
        }

        private readonly List<Piece> _pieces = new List<Piece>();
        private readonly Dictionary<int, Sprite> _pictures = new Dictionary<int, Sprite>();
        private DirtLoopDef _loop;
        private DirtTrack _track;
        private float[] _left, _right;      // off the middle, evened out
        private float _spread;      // metres from the start the work has reached
        private bool _up;

        public TrackEdgeFeel Feel => _loop.Walls.Feel;
        public int Count => _pieces.Count;
        /// <summary>Told to stand. The last pieces follow within a second or two.</summary>
        public bool Up => _up;
        /// <summary>Every piece stands.</summary>
        public bool AllUp => _up && _spread >= Whole;
        public bool AllDown => !_up && _spread <= 0f;
        private float Whole => _track.LengthMetres * 0.5f + _loop.Walls.RaiseSeconds * _loop.Walls.SpreadMetresPerSecond;

        public static TrackWalls PutUp(DirtLoopDef loop, DirtTrack track, Transform under)
        {
            var walls = new GameObject("TrackWalls").AddComponent<TrackWalls>();
            walls.transform.SetParent(under, false);
            walls._loop = loop;
            walls._track = track;
            walls._left = walls.Even(1f);
            walls._right = walls.Even(-1f);
            walls.Lay(1f);
            walls.Lay(-1f);
            return walls;
        }

        public void Raise() => _up = true;
        public void Lower() => _up = false;
        /// <summary>All of them at once, while nobody is looking.</summary>
        public void RaiseNow() { _up = true; _spread = Whole + 1f; }
        public void LowerNow() { _up = false; _spread = -1f; Show(0f, null); }

        /// <summary>How far off the middle the edge stands on one side; +1 is the rider's left.</summary>
        public float EdgeAt(in DirtTrack.Place place, float side)
        {
            float[] edge = side > 0f ? _left : _right;
            float step = place.Along / _track.LengthMetres * edge.Length;
            int i = (int)step;
            return Mathf.Lerp(edge[i % edge.Length], edge[(i + 1) % edge.Length], step - i);
        }

        /// <summary>The narrowest within reach, then the mean of those: never further out than the bend leaves room for.</summary>
        private float[] Even(float side)
        {
            int n = Mathf.RoundToInt(_track.LengthMetres / EvenStepMetres);
            var least = new float[n]; var even = new float[n];
            for (int i = 0; i < n; i++)
            {
                DirtTrack.Place place = _track.At(i * _track.LengthMetres / n);
                float off = place.HalfWidth + _loop.Walls.OffMetres;
                least[i] = place.Bend * side > 0f ? Mathf.Min(off, InnerShare / Mathf.Abs(place.Bend)) : off;
            }
            for (int i = 0; i < n; i++)
            {
                float sum = 0f;
                for (int k = -EvenReach; k <= EvenReach; k++)
                {
                    float narrow = float.PositiveInfinity;
                    for (int m = -EvenReach; m <= EvenReach; m++) narrow = Mathf.Min(narrow, least[(i + k + m + 2 * n) % n]);
                    sum += narrow;
                }
                even[i] = sum / (2 * EvenReach + 1);
            }
            return even;
        }

        private bool InGap(float along, float side)
            => side > 0f == _loop.Walls.GapOnTheLeft && Mathf.Abs(_track.Ahead(_loop.Walls.GapAtMetres, along)) < _loop.Walls.GapMetres * 0.5f;

        public bool Touches(Vector2 from, Vector2 to, float room, out Vector2 back, out Vector2 way, out float deep)
        {
            back = way = default;
            deep = 0f;
            DirtTrack.Place now = _track.Near(from), next = _track.Near(to);
            float side = next.Across >= 0f ? 1f : -1f;
            if (InGap(next.Along, side)) return false;
            float edge = EdgeAt(in next, side), off = Mathf.Abs(next.Across);
            // Outside only when clear of it: where the edge draws in, one running along it stays on her own side.
            bool inside = Mathf.Abs(now.Across) < edge + room;
            if (inside ? off <= edge - room : off >= edge + room) return false;
            deep = inside ? off - (edge - room) : edge + room - off;
            way = (EdgePoint(next.Along + SlopeReach, side) - EdgePoint(next.Along - SlopeReach, side)).normalized;
            back = new Vector2(-way.y, way.x) * (inside ? -side : side);
            return true;
        }

        private const float SlopeReach = 0.5f;      // metres either way the edge's own direction is read over

        private Vector2 EdgePoint(float along, float side)
        {
            DirtTrack.Place place = _track.At(along);
            return place.Middle + place.Left * (side * EdgeAt(in place, side));
        }

        private void Lay(float side)
        {
            TrackWallLook look = _loop.Walls;
            float along = 0f;
            int turn = 0;
            while (along < _track.LengthMetres)
            {
                DirtTrack.Place place = _track.At(along);
                bool bale = Mathf.Abs(place.Bend) * look.BalesBelowRadiusMetres > 1f;
                float length = bale ? look.BaleMetres.x : look.BoardMetres;
                // Metres of track to one length of edge: shorter outside a bend, longer inside it.
                float share = 1f - side * place.Bend * EdgeAt(in place, side);
                float next = along + length / Mathf.Max(share, 0.2f);
                DirtTrack.Place end = _track.At(next);
                Vector2 a = place.Middle + place.Left * (side * EdgeAt(in place, side)), b = end.Middle + end.Left * (side * EdgeAt(in end, side));
                float middle = (along + next) * 0.5f;
                along = next;
                if (InGap(middle, side) || (b - a).sqrMagnitude < 1e-4f) continue;
                float degrees = Vector2.SignedAngle(Vector2.right, b - a);
                Add((a + b) * 0.5f, degrees, bale, turn++, middle);
            }
        }

        private void Add(Vector2 at, float degrees, bool bale, int turn, float along)
        {
            var piece = new GameObject(bale ? "Bale" : "Board").AddComponent<SpriteRenderer>();
            piece.transform.SetParent(transform, false);
            piece.transform.position = at;
            piece.sprite = Picture(degrees, bale, turn);
            if (_loop.StakeMaterial != null) piece.sharedMaterial = _loop.StakeMaterial;
            piece.sortingOrder = Mathf.Clamp(Mathf.RoundToInt(SortingBands.DecorBase - at.y * SortingBands.OrdersPerMetre),
                SortingBands.DecorFloor, SortingBands.DecorCeiling);
            piece.enabled = false;
            _pieces.Add(new Piece { At = at, FromStart = Mathf.Abs(_track.Ahead(0f, along)), Drawn = piece });
        }

        private Sprite Picture(float degrees, bool bale, int turn)
        {
            TrackWallLook look = _loop.Walls;
            int heading = Mathf.RoundToInt(Mathf.Repeat(degrees, 180f) / 180f * Headings) % Headings;
            int paint = bale || look.Boards == null || look.Boards.Length == 0 ? 0 : turn % look.Boards.Length;
            int key = heading + Headings * (bale ? 0 : 1 + paint);
            if (_pictures.TryGetValue(key, out Sprite made)) return made;
            float drawn = heading * 180f / Headings;
            made = bale
                ? TrackPictures.Bale(drawn, look.BaleMetres.x, look.BaleMetres.y, look.BaleMetres.z, look.BaleTop, look.BaleSide)
                : TrackPictures.Board(drawn, look.BoardMetres, look.BoardHeights.x, look.BoardHeights.y, look.BoardHeights.z,
                    look.Boards != null && look.Boards.Length > 0 ? look.Boards[paint] : Color.white, look.Stake);
            _pictures[key] = made;
            return made;
        }

        private void OnDestroy() { foreach (Sprite made in _pictures.Values) TrackPictures.Drop(made); }

        private void LateUpdate() => Show(Time.deltaTime, Camera.main);

        public void Show(float seconds, Camera view)
        {
            if (_up ? _spread >= Whole + 1f : _spread < 0f) seconds = 0f;       // done: only what is in view still changes
            _spread += (_up ? seconds : -seconds) * _loop.Walls.SpreadMetresPerSecond;
            Rect seen = default;
            if (view != null)
            {
                Vector2 half = new Vector2(view.orthographicSize * view.aspect, view.orthographicSize) + Vector2.one * ViewRoomMetres;
                seen = new Rect((Vector2)view.transform.position - half, half * 2f);
            }
            float raise = _loop.Walls.RaiseSeconds * _loop.Walls.SpreadMetresPerSecond;
            for (int i = 0; i < _pieces.Count; i++)
            {
                Piece piece = _pieces[i];
                float up = (_spread - piece.FromStart) / raise;
                bool drawn = up > 0f && (view == null || seen.Contains(piece.At));
                if (piece.Drawn.enabled != drawn) piece.Drawn.enabled = drawn;
                if (drawn) piece.Drawn.transform.localScale = new Vector3(1f, Mathf.SmoothStep(0f, 1f, up), 1f);
            }
        }
    }
}
