using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// Somebody or something plants give way to: it remembers the way it came and says where it stands. It is
    /// fitted at run time only (<see cref="GrassFootstep"/>, <see cref="MoverSortingService"/>,
    /// <see cref="IsoFacetVehiclePresentationService"/>), so no scene or prefab carries it, and
    /// <see cref="PlantGiveRunner"/> does the work. Nothing here is saved.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlantMover : MonoBehaviour
    {
        const float StoodStill = 0.15f, Jumped = 3f, Closest = 0.25f, Furthest = 2f;
        internal const float Never = -1e6f;

        internal static readonly List<PlantMover> Active = new List<PlantMover>();

        SpriteRenderer _sprite;
        SortingGroup _group;
        VehicleMeshDef _machine;
        float _size = 1f, _speed, _share = 1f;
        bool _begun;
        Vector2 _last;

        // The way it came, newest first at _head: place, when passed, how hard, heading.
        readonly Vector2[] _at = new Vector2[PlantGiveMath.WayPoints];
        readonly float[] _passed = new float[PlantGiveMath.WayPoints], _trod = new float[PlantGiveMath.WayPoints];
        readonly float[] _throw = new float[PlantGiveMath.WayPoints], _heading = new float[PlantGiveMath.WayPoints];
        int _head, _count;

        public PlantBody Body { get; private set; }
        public bool IsMachine => _machine != null;
        /// <summary>The player's own figure, whoever else is about.</summary>
        public bool IsPlayer { get; private set; }
        public float Speed => _speed;
        public float WayRadius { get; private set; }
        internal int Order => _group != null ? _group.sortingOrder : _sprite != null ? _sprite.sortingOrder : 0;
        internal bool Shown
        {
            get
            {
                if (_sprite == null && _group == null)
                {
                    if (_machine != null) _group = GetComponent<SortingGroup>();
                    else _sprite = GetComponent<SpriteRenderer>();
                }
                return _group != null || (_sprite != null && _sprite.enabled && _sprite.sprite != null);
            }
        }
        /// <summary>Sitting on a machine: the machine is what the plants meet.</summary>
        internal bool Riding { get; set; }
        internal float Rank { get; set; }
        /// <summary>How far this one's own collider hangs from its drawn feet; nothing for a machine.</summary>
        internal Vector2 SolidShift
        {
            get
            {
                if (IsMachine || !TryGetComponent(out CircleCollider2D feet)) return Vector2.zero;
                return Vector2.Scale(feet.offset, transform.lossyScale);
            }
        }

        public static PlantMover Fit(GameObject host, bool player = false)
        {
            if (host == null || !Application.isPlaying) return null;
            if (!host.TryGetComponent(out PlantMover mover)) mover = host.AddComponent<PlantMover>();
            mover.IsPlayer |= player;
            return mover;
        }

        internal static void FitMachine(GameObject host, VehicleMeshDef def)
        {
            if (host == null || def == null || !def.HasCollider) return;
            var mover = Fit(host);
            if (mover != null) mover._machine = def;
        }

        internal static void Remove(GameObject host)
        {
            if (host != null && host.TryGetComponent(out PlantMover mover)) Destroy(mover);
        }

        void OnEnable() { Active.Add(this); Forget(); }
        void OnDisable() => Active.Remove(this);

        /// <summary>Start afresh, as after being out of sight or set down somewhere else.</summary>
        internal void Forget() { _begun = false; _count = 0; _head = 0; _speed = 0f; WayRadius = 0f; }

        internal void Track(float now, float dt, PlantGiveDef give)
        {
            Place(give);
            Vector2 at = Body.Foot;
            if (_begun && (at - _last).sqrMagnitude > Jumped * Jumped) Forget();
            Vector2 step = _begun ? at - _last : Vector2.zero;
            _last = at;
            step.y /= IsoGround.GroundDepthScale;
            float speed = dt > 1e-5f ? step.magnitude / dt : _speed;
            _speed = _begun ? Mathf.Lerp(_speed, speed, 1f - Mathf.Exp(-dt / 0.08f)) : 0f;

            float weight = _machine != null ? give.MachineWeight : give.PersonWeight * Mathf.Min(_size, 1.2f);
            float force = PlantGiveMath.Throw(_speed, weight, give.FullSpeed, give.SpeedCurve);
            float heading = _count > 0 ? _heading[_head] : 0f;
            if (step.sqrMagnitude > 1e-7f) heading = Mathf.Atan2(step.y, step.x);

            // The points spread out with speed, so the pressed line behind a quick machine still fits in them.
            float press = _machine != null ? give.MachinePressSeconds : give.PersonPressSeconds;
            float gap = Mathf.Clamp(_speed * press / (PlantGiveMath.WayPoints - 1), Closest, Furthest);
            if (!_begun) { _begun = true; _count = 1; _passed[_head] = Never; }
            else if (_count == 1 || (at - _at[Older(_head)]).sqrMagnitude > gap * gap)
            {
                float passed = _passed[_head];
                _head = (_head + 1) % PlantGiveMath.WayPoints;
                _count = Mathf.Min(_count + 1, PlantGiveMath.WayPoints);
                _passed[_head] = passed;
            }
            _at[_head] = at; _trod[_head] = now; _heading[_head] = heading;
            if (_speed > StoodStill) { _passed[_head] = now; _throw[_head] = force; }

            _share = _machine != null ? 1f : give.PersonPressShare;
            float radius = 0f;
            for (int i = 0; i < _count; i++) radius = Mathf.Max(radius, Vector2.Distance(at, _at[Back(i)]));
            WayRadius = radius;
        }

        int Older(int i) => (i + PlantGiveMath.WayPoints - 1) % PlantGiveMath.WayPoints;
        int Back(int i) => (_head + PlantGiveMath.WayPoints - i) % PlantGiveMath.WayPoints;

        /// <summary>Copy the way into the shared arrays, newest first; the oldest point fills the rest.</summary>
        internal void WriteWay(Vector4[] way, Vector4[] trod, int first)
        {
            for (int i = 0; i < PlantGiveMath.WayPoints; i++)
            {
                int k = Back(Mathf.Min(i, Mathf.Max(0, _count - 1)));
                way[first + i] = new Vector4(_at[k].x, _at[k].y, _passed[k], _throw[k]);
                trod[first + i] = new Vector4(_heading[k], _trod[k], _share, 0f);
            }
        }

        /// <summary>The ground on which a plant's root may stand and still be moved, parted or drawn against this one:
        /// round it, and along its way for as long as anything there is not settled.</summary>
        internal void Stirred(List<Rect> boxes, float now, PlantGiveDef give, float margin)
        {
            float squash = IsoGround.GroundDepthScale;
            PlantBody b = Body;
            float half = Mathf.Max(b.HalfPicture, b.HalfLength + 0.2f) + PlantGiveMath.SiteHalfWidth + margin;
            float near = Mathf.Max(b.Near, b.HalfLength * squash) + PlantGiveMath.SiteDepth + margin;
            // The player shows through tall growth nearer the viewer too.
            if (IsPlayer || Rank < 0f) near = Mathf.Max(near, TallestAhead);
            boxes.Add(Rect.MinMaxRect(b.Foot.x - half, b.Foot.y - near, b.Foot.x + half, Mathf.Max(b.SortY, b.Foot.y) + PlantGiveMath.SiteRung + margin));
            float swings = give.LongestSwing, pressed = (_machine != null ? give.MachinePressSeconds : give.PersonPressSeconds) * give.LongestPress;
            for (int i = 0; i + 1 < Mathf.Max(_count, 2); i++)
            {
                int k = Back(i), old = Back(Mathf.Min(i + 1, Mathf.Max(0, _count - 1)));
                if (now - _passed[k] > swings && now - _trod[k] > pressed) break; // newest first: the rest is older
                float reach = b.HalfWidth + give.Reach + give.ReachAtSpeed * Mathf.Max(_throw[k], _throw[old]) + margin;
                Vector2 low = Vector2.Min(_at[k], _at[old]), high = Vector2.Max(_at[k], _at[old]);
                float side = reach + PlantGiveMath.SiteHalfWidth, deep = reach * squash;
                boxes.Add(Rect.MinMaxRect(low.x - side, low.y - deep - PlantGiveMath.SiteDepth * 0.5f, high.x + side, high.y + deep));
            }
        }
        const float TallestAhead = 3.6f;

        void Place(PlantGiveDef give)
        {
            float squash = IsoGround.GroundDepthScale;
            Vector2 at = transform.position;
            float sortY = (SortingBands.DecorBase - Order) / SortingBands.OrdersPerMetre;
            if (_machine == null)
            {
                if (_sprite != null && _sprite.sprite != null)
                    _size = Mathf.Clamp(_sprite.sprite.bounds.size.y * Mathf.Abs(transform.lossyScale.y) / (give.PersonHeight * PlantGiveMath.HeightUp), 0.2f, 1.2f);
                float size = Mathf.Min(_size, 1f);
                Body = new PlantBody
                {
                    Foot = at, SortY = sortY, Nose = Vector2.up, HalfWidth = give.FootHalfWidth * size,
                    HalfPicture = 0.5f * size, Near = give.FootHalfWidth * size * squash,
                    Cover = give.CoversPersonTo * size * PlantGiveMath.HeightUp,
                };
                return;
            }
            Transform root = transform.parent != null ? transform.parent : transform;
            Vector2 nose = ((Vector2)root.up).normalized, right = new Vector2(nose.y, -nose.x);
            Vector3 min = _machine.ColliderMinMeters, max = _machine.ColliderMaxMeters;
            Vector2 middle = right * ((min.x + max.x) * 0.5f) + nose * ((min.y + max.y) * 0.5f);
            float halfWidth = (max.x - min.x) * 0.5f, halfLength = (max.y - min.y) * 0.5f;
            float near = (Mathf.Abs(right.y) * halfWidth + Mathf.Abs(nose.y) * halfLength) * squash;
            Body = new PlantBody
            {
                Foot = at + new Vector2(middle.x, middle.y * squash), SortY = sortY, Nose = nose,
                HalfWidth = halfWidth, HalfLength = halfLength,
                HalfPicture = Mathf.Abs(right.x) * halfWidth + Mathf.Abs(nose.x) * halfLength + 0.2f, Near = near,
                Cover = give.CoversMachineTo * PlantGiveMath.HeightUp - near,
            };
        }
    }
}
