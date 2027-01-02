using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>The dressing a villager's acted work brings with it</b> (Junior's clam bucket): one picture per prop of the day's
    /// <see cref="NpcChoreographyActivityDef"/> blocks, on the ground where the work set it down, in her hands while she
    /// carries it (to the work and away from it), filling as the work fills it, and nowhere outside that. Added to a
    /// villager by her routine the first day her plan names such a prop; a villager whose work brings none never gets one.
    ///
    /// <para>Pure function of her plan and the clock (rule 5), read every frame (a few compares per prop); nothing is
    /// saved. Presentation only: the clams are dressing, not goods.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(10)]   // after her routine has written today's place
    public sealed class NpcChoreographyProps : MonoBehaviour
    {
        private VillagerRoutine _routine;
        private SpriteRenderer _carrierSprite;
        private RoutinePlan _plan;
        private readonly List<string> _ids = new List<string>();
        private readonly List<Vector2> _solids = new List<Vector2>();
        private readonly List<SpriteRenderer> _pictures = new List<SpriteRenderer>();
        private Material _material;
        private CarriedByHand _hands;
        private SpriteRenderer _small;   // what she has in her hand for a moment (a clam)

        /// <summary>The pictures, one per prop of today (for tests and plates).</summary>
        public IReadOnlyList<SpriteRenderer> Pictures => _pictures;

        /// <summary>The small thing in her hand (for tests and plates), or null before the first.</summary>
        public SpriteRenderer Small => _small;

        /// <summary>Her hands as drawn (for tests and plates), or null while she has none.</summary>
        public CarriedByHand Hands => _hands;

        private void Awake()
        {
            _routine = GetComponent<VillagerRoutine>();
            _carrierSprite = GetComponent<SpriteRenderer>();
            _material = _carrierSprite != null ? _carrierSprite.sharedMaterial : null;
        }

        private void OnDisable()
        {
            for (int i = 0; i < _pictures.Count; i++)
                if (_pictures[i] != null) _pictures[i].gameObject.SetActive(false);
            if (_small != null) _small.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_small != null) Destroy(_small.gameObject);
            for (int i = 0; i < _pictures.Count; i++)
                if (_pictures[i] != null) Destroy(_pictures[i].gameObject);
            _pictures.Clear();
        }

        private void LateUpdate()
        {
            IGameClock clock = GameServices.Clock;
            if (_routine == null || clock == null) return;
            RoutinePlan plan = _routine.Today;
            if (plan != _plan) Rebuild(plan);
            if (_ids.Count == 0) return;
            float secondsPerGameHour = GameServices.SecondsPerDay / RoutineSchedule.HoursPerDay;
            RoutinePose pose = _routine.Pose;
            bool seen = _routine.IsLiving && _carrierSprite != null && _carrierSprite.enabled;
            for (int i = 0; i < _ids.Count; i++)
            {
                SpriteRenderer picture = _pictures[i];
                if (picture == null) continue;
                ChoreoPieceWhere where = PropAt(plan, _ids[i], clock.HourOfDay, secondsPerGameHour, in pose,
                                                out int fills, out Vector2 home, out ChoreoProp prop);
                bool show = where == ChoreoPieceWhere.AtHome || (where == ChoreoPieceWhere.InHands && seen);
                if (picture.gameObject.activeSelf != show) picture.gameObject.SetActive(show);
                if (!show) { _hands?.Away(i); continue; }
                Sprite[] sprites = prop.SpritesByFill;
                if (sprites != null && sprites.Length > 0)
                {
                    int step = Mathf.Clamp(fills / Mathf.Max(1, prop.FillsPerPicture), 0, sprites.Length - 1);
                    if (picture.sprite != sprites[step]) picture.sprite = sprites[step];
                }
                if (where == ChoreoPieceWhere.InHands)
                {
                    CarriedDressing.Place(picture, transform, _carrierSprite, pose.HeadingDegrees, prop.CarriedOffset);
                    _hands?.Carry(i, picture, prop.BothHands, false, prop.GripAboveFootMetres, pose.HeadingDegrees);
                }
                else
                {
                    CarriedDressing.Stand(picture, home);
                    picture.transform.position += Vector3.up * prop.RestsAboveGroundMetres;
                    _hands?.Stand(i, picture);
                }
            }
            ShowSmall(plan, in pose, clock.HourOfDay, secondsPerGameHour, seen);
        }

        // The clam between the hole and the bucket: in the hand that has no shovel, and nowhere else.
        private void ShowSmall(RoutinePlan plan, in RoutinePose pose, float hour, float secondsPerGameHour, bool seen)
        {
            Sprite what = null;
            bool right = false;
            if (seen && _hands != null && !pose.Walking && plan.DoingAt(pose.BlockIndex) is NpcChoreographyActivityDef work)
            {
                NpcChoreographyActivityDef.Window(plan, pose.BlockIndex, hour, secondsPerGameHour, out double since, out double window);
                if (work.TrySampleAt(since, window, plan.WalkSpeedMetresPerSecond, 0d, out NpcChoreographyActivityDef.Sample now))
                {
                    what = now.Shown;
                    right = now.ShownInRight;
                }
            }
            if (_small == null)
            {
                if (what == null) return;
                _small = Picture("in hand");
            }
            if (what == null && seen && _small.gameObject.activeSelf && Below(_small.transform.position) is { } into)
            {
                // Let go over the bucket: it is seen to drop in.
                _small.transform.position = into;
                if (!_hands.Stand(SmallSlot, _small)) return;
            }
            if (_small.gameObject.activeSelf != (what != null)) _small.gameObject.SetActive(what != null);
            if (what == null) { _hands.Away(SmallSlot); return; }
            if (_small.sprite != what) _small.sprite = what;
            _small.transform.position = transform.position;
            _hands.Carry(SmallSlot, _small, false, !right, 0f, pose.HeadingDegrees);
        }

        // The mouth of the nearest of his own things that stands there.
        private Vector3? Below(Vector3 hand)
        {
            Vector3? nearest = null;
            for (int i = 0; i < _ids.Count; i++)
            {
                if (_pictures[i] == null || !_pictures[i].gameObject.activeSelf) continue;
                Vector3 mouth = _pictures[i].bounds.center;
                mouth.z = hand.z;
                if (nearest is not { } n || (mouth - hand).sqrMagnitude < (n - hand).sqrMagnitude) nearest = mouth;
            }
            return nearest;
        }

        private const int SmallSlot = 15;   // past any day's props

        private SpriteRenderer Picture(string called)
        {
            var go = new GameObject(called);
            // Beside her in the scene (not under her: a bucket left on the sand stays when she walks off).
            go.transform.SetParent(transform.parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            if (_material != null) sr.sharedMaterial = _material;
            if (_carrierSprite != null) sr.sortingLayerID = _carrierSprite.sortingLayerID;
            go.SetActive(false);
            return sr;
        }

        private static void MakeSolid(SpriteRenderer picture, Vector2 size)
        {
            bool has = picture.TryGetComponent(out BoxCollider2D box);
            bool wanted = size.x > 0f && size.y > 0f;
            if (!has && !wanted) return;
            if (!has) box = picture.gameObject.AddComponent<BoxCollider2D>();
            box.enabled = wanted;
            box.offset = Vector2.zero;
            if (wanted) box.size = size;
        }

        private void Rebuild(RoutinePlan plan)
        {
            _plan = plan;
            _ids.Clear();
            _solids.Clear();
            if (plan == null) { Hide(); return; }
            for (int b = 0; b < plan.BlockCount; b++)
            {
                if (!(plan.DoingAt(b) is NpcChoreographyActivityDef acted) || acted.Props == null) continue;
                for (int p = 0; p < acted.Props.Length; p++)
                {
                    string id = acted.Props[p].Id;
                    if (string.IsNullOrEmpty(id) || _ids.Contains(id)) continue;
                    _ids.Add(id);
                    _solids.Add(acted.Props[p].SolidMetres);
                    _hands ??= CarriedByHand.For(this, _carrierSprite, acted.HandOverSeconds, acted.HandOverReachMetres);
                }
            }
            while (_pictures.Count < _ids.Count) _pictures.Add(Picture("prop"));
            for (int i = 0; i < _pictures.Count; i++)
            {
                if (_pictures[i] == null) continue;
                MakeSolid(_pictures[i], i < _solids.Count ? _solids[i] : Vector2.zero);
                _pictures[i].gameObject.name = i < _ids.Count ? $"{name}.{_ids[i]}" : "prop (unused)";
                if (i >= _ids.Count) _pictures[i].gameObject.SetActive(false);
            }
        }

        private void Hide()
        {
            for (int i = 0; i < _pictures.Count; i++)
                if (_pictures[i] != null) _pictures[i].gameObject.SetActive(false);
        }

        /// <summary>True when the plan names a prop in any block (so a routine knows to add this component).</summary>
        public static bool PlanHasProps(RoutinePlan plan)
        {
            if (plan == null) return false;
            for (int b = 0; b < plan.BlockCount; b++)
                if (plan.DoingAt(b) is NpcChoreographyActivityDef acted && acted.Props != null && acted.Props.Length > 0)
                    return true;
            return false;
        }

        /// <summary>
        /// True when on the walk of block <paramref name="block"/> she carries a prop (the day's work has it in her hands
        /// when she sets off): to the work that sets it down, or away from the work that took it up. The work that names
        /// it and the prop. Pure; allocation-free.
        /// </summary>
        public static bool CarriedOnLeg(RoutinePlan plan, int block, out NpcChoreographyActivityDef acted, out string prop)
        {
            acted = null;
            prop = null;
            if (plan == null || block < 0 || block >= plan.BlockCount) return false;
            float secondsPerGameHour = GameServices.SecondsPerDay / RoutineSchedule.HoursPerDay;
            for (int b = 0; b < plan.BlockCount; b++)
            {
                if (!(plan.DoingAt(b) is NpcChoreographyActivityDef work) || work.Props == null) continue;
                for (int p = 0; p < work.Props.Length; p++)
                {
                    string id = work.Props[p].Id;
                    if (!Track(plan, id, block, secondsPerGameHour, out ChoreoPieceWhere where, out _, out _, out _,
                               out NpcChoreographyActivityDef owner)) continue;
                    if (where == ChoreoPieceWhere.InHands)
                    {
                        acted = owner;
                        prop = id;
                        return true;
                    }
                    // Brought from home: the work of this block sets it down first, so she walks there with it.
                    if (ArrivesWith(plan, block, id, out NpcChoreographyActivityDef bringer))
                    {
                        acted = bringer;
                        prop = id;
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>True when block <paramref name="block"/>'s work names prop <paramref name="id"/> and its first act on
        /// it is setting it down (she brings it with her, as Raymond brings his own bucket from the farmhouse). Pure.</summary>
        public static bool ArrivesWith(RoutinePlan plan, int block, string id, out NpcChoreographyActivityDef work)
        {
            work = null;
            if (plan == null || block < 0 || block >= plan.BlockCount) return false;
            if (!(plan.DoingAt(block) is NpcChoreographyActivityDef acted) || !acted.TryProp(id, out _)) return false;
            if (!acted.ArrivesCarrying(id)) return false;
            work = acted;
            return true;
        }

        /// <summary>The station block <paramref name="block"/> names, from her placed stop (the end of its walk) less the
        /// activity's start place. Pure.</summary>
        public static Vector2 StationOf(RoutinePlan plan, int block, NpcChoreographyActivityDef acted)
        {
            int count = plan.RouteCount[block];
            Vector2 stop = count > 0 ? plan.Waypoints[plan.RouteStart[block] + count - 1] : Vector2.zero;
            return stop - (acted != null ? acted.StartAt : Vector2.zero);
        }

        /// <summary>
        /// Where prop <paramref name="id"/> is when the day of <paramref name="plan"/> reaches the start of block
        /// <paramref name="block"/> (every earlier block's work played whole): in her hands, or on the ground at
        /// <paramref name="home"/>, with its fill. The night's place is where the day's last work set it down, and a day
        /// starts with it empty there. False when no block of the plan names the prop. Also the last work that had it.
        /// Pure; allocation-free.
        /// </summary>
        public static bool Track(RoutinePlan plan, string id, int block, float secondsPerGameHour,
                                 out ChoreoPieceWhere where, out Vector2 home, out int fills, out ChoreoProp prop,
                                 out NpcChoreographyActivityDef owner)
        {
            where = ChoreoPieceWhere.Untold;
            home = default;
            fills = 0;
            prop = default;
            owner = null;
            if (plan == null || string.IsNullOrEmpty(id)) return false;
            bool any = false;
            // The night's place: the last set-down of the day; or, when the day's last work with it ends with it in
            // her hands (Raymond carries his own bucket home), put away at home, out of sight.
            for (int b = 0; b < plan.BlockCount; b++)
            {
                if (!(plan.DoingAt(b) is NpcChoreographyActivityDef work) || !work.TryProp(id, out ChoreoProp found)) continue;
                if (!any) { prop = found; any = true; }
                if (found.Stays)
                {
                    where = ChoreoPieceWhere.AtHome;
                    home = StationOf(plan, b, work) + found.At;
                    continue;
                }
                NpcChoreographyActivityDef.Window(plan, b, 0f, secondsPerGameHour, out _, out double whole);
                ChoreoPieceWhere left = work.PieceAt(id, whole, whole, plan.WalkSpeedMetresPerSecond, out _, out _,
                                                     out bool placed, out Vector2 at);
                if (left == ChoreoPieceWhere.InHands || left == ChoreoPieceWhere.Gone) where = ChoreoPieceWhere.Gone;
                else if (placed) { where = ChoreoPieceWhere.AtHome; home = StationOf(plan, b, work) + at; }
            }
            if (!any) return false;
            for (int b = 0; b < block && b < plan.BlockCount; b++)
            {
                // A piece carried away from its work is put away at the first block without it (she is home).
                if (!(plan.DoingAt(b) is NpcChoreographyActivityDef work) || !work.TryProp(id, out _))
                {
                    if (where == ChoreoPieceWhere.InHands) where = ChoreoPieceWhere.Gone;
                    continue;
                }
                NpcChoreographyActivityDef.Window(plan, b, 0f, secondsPerGameHour, out _, out double whole);
                ChoreoPieceWhere after = work.PieceAt(id, whole, whole, plan.WalkSpeedMetresPerSecond, out int done,
                                                      out bool emptied, out bool placed, out Vector2 at);
                fills = emptied ? done : fills + done;
                if (after != ChoreoPieceWhere.Untold) where = after;
                if (placed) home = StationOf(plan, b, work) + at;
                owner = work;
            }
            return true;
        }

        /// <summary>
        /// Where prop <paramref name="id"/> is at <paramref name="hourOfDay"/> on the day of <paramref name="plan"/>, with
        /// her pose then: as the work's steps say while she is at it, carried on the walks between the work that takes it
        /// up and the work that sets it down, and on the ground where it was last set down otherwise. How many clams
        /// (Fill steps) are in it, and its place on the ground. Untold (not drawn) when no block names it. Pure;
        /// allocation-free.
        /// </summary>
        public static ChoreoPieceWhere PropAt(RoutinePlan plan, string id, float hourOfDay, float secondsPerGameHour,
                                              in RoutinePose pose, out int fills, out Vector2 home, out ChoreoProp prop)
        {
            int c = pose.BlockIndex;
            if (!Track(plan, id, c, secondsPerGameHour, out ChoreoPieceWhere where, out home, out fills, out prop, out _))
                return ChoreoPieceWhere.Untold;
            // On the walk to block c: as the work before left it, or in her hands when c's work brings it from home.
            if (pose.Walking)
                return where != ChoreoPieceWhere.InHands && ArrivesWith(plan, c, id, out _) ? ChoreoPieceWhere.InHands : where;
            if (plan.DoingAt(c) is NpcChoreographyActivityDef work && work.TryProp(id, out _))
            {
                NpcChoreographyActivityDef.Window(plan, c, hourOfDay, secondsPerGameHour, out double since, out double window);
                ChoreoPieceWhere now = work.PieceAt(id, since, window, plan.WalkSpeedMetresPerSecond, out int done,
                                                    out bool emptied, out bool placed, out Vector2 at);
                fills = emptied ? done : fills + done;
                if (placed) home = StationOf(plan, c, work) + at;
                if (now != ChoreoPieceWhere.Untold) return now;
                return where;
            }
            // At a block that does not have it: on the ground where it was left (one left in her hands is not drawn).
            return where == ChoreoPieceWhere.InHands ? ChoreoPieceWhere.Untold : where;
        }
    }

    /// <summary>Placing a piece of dressing in a carrier's hands, or standing it on the ground, sorted with the village.</summary>
    public static class CarriedDressing
    {
        /// <summary>Stands <paramref name="picture"/> on the ground at <paramref name="at"/>, sorted by the village's Y sort.</summary>
        public static void Stand(SpriteRenderer picture, Vector2 at)
        {
            Transform t = picture.transform;
            Vector3 p = t.position;
            t.position = new Vector3(at.x, at.y, p.z);
            picture.sortingOrder = SortOrderAt(at.y);
        }

        /// <summary>The village's Y-sort order for something standing at world height <paramref name="y"/>.</summary>
        public static int SortOrderAt(float y) =>
            Mathf.RoundToInt(SortingBands.DecorBase - y * SortingBands.OrdersPerMetre);

        /// <summary>
        /// Puts <paramref name="picture"/> in the hands of the carrier at <paramref name="carrier"/> facing
        /// <paramref name="headingDegrees"/> (0 = north): <paramref name="offset"/> metres to her right (x), ahead of
        /// her (y) and up the screen (z). It draws just in front of her when it is nearer the camera than her feet, just
        /// behind otherwise.
        /// </summary>
        public static void Place(SpriteRenderer picture, Transform carrier, SpriteRenderer carrierSprite,
                                 float headingDegrees, Vector3 offset)
        {
            float h = headingDegrees * Mathf.Deg2Rad;
            var forward = new Vector2(Mathf.Sin(h), Mathf.Cos(h));
            var right = new Vector2(Mathf.Cos(h), -Mathf.Sin(h));
            Vector2 ground = right * offset.x + forward * offset.y;
            Vector3 feet = carrier.position;
            Transform t = picture.transform;
            t.position = new Vector3(feet.x + ground.x, feet.y + ground.y + offset.z, t.position.z);
            bool nearer = ground.y < -0.01f || (Mathf.Abs(ground.y) <= 0.01f && forward.y < 0f);
            int order = carrierSprite != null ? carrierSprite.sortingOrder : SortOrderAt(feet.y);
            picture.sortingOrder = order + (nearer ? 1 : -1);
        }
    }
}
