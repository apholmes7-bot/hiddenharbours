using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>Marks a group of new solid, axis-aligned outdoor fixtures. An old ground-floor
    /// anchor can predate their walls. Keep the original save and resolve only the arrival.</summary>
    public sealed class WakeClearance : MonoBehaviour
    {
        public static RestAnchor Resolve(RestAnchor anchor, Transform player)
        {
            if (!anchor.IsSet || anchor.Level != 0) return anchor;
            Physics2D.SyncTransforms();
            var feet = player.GetComponent<CircleCollider2D>();
            bool active = feet != null && feet.enabled && !feet.isTrigger;
            Vector2 half = active ? (Vector2)feet.bounds.extents : Vector2.zero;
            Vector2 offset = active ? (Vector2)(feet.bounds.center - player.position) : Vector2.zero;
            Vector2 start = anchor.Position + offset;
            half += Vector2.one * Physics2D.defaultContactOffset;
            foreach (var hit in Physics2D.OverlapBoxAll(start, 2 * half, 0))
            {
                if (hit.isTrigger || hit.GetComponentInParent<WakeClearance>() == null) continue;
                // Within this distance one can leave even the long axis of the obstacle.
                float range = hit.bounds.size.magnitude + half.magnitude;
                var obstacles = new List<Bounds>();
                var xs = new List<float> { start.x };
                var ys = new List<float> { start.y };
                foreach (var c in Physics2D.OverlapCircleAll(start, range))
                {
                    if (c.isTrigger || c.transform.IsChildOf(player) || c.gameObject.scene != hit.gameObject.scene) continue;
                    var b = c.bounds;
                    b.Expand(new Vector3(2 * half.x, 2 * half.y, 0));
                    obstacles.Add(b);
                    xs.Add(b.min.x); xs.Add(b.max.x);
                    ys.Add(b.min.y); ys.Add(b.max.y);
                }
                // A nearest point outside a union of rectangles lies on a face projection or an
                // intersection of faces. Sorted coordinates break ties independent of physics order.
                xs.Sort(); ys.Sort();
                float best = float.PositiveInfinity;
                Vector2 found = start;
                foreach (float x in xs)
                foreach (float y in ys)
                {
                    var p = new Vector2(x,y);
                    float distance = (p-start).sqrMagnitude;
                    if (distance >= best) continue;
                    bool clear = true;
                    foreach (var b in obstacles)
                        if (x > b.min.x && x < b.max.x && y > b.min.y && y < b.max.y)
                        { clear = false; break; }
                    if (!clear) continue;
                    best = distance;
                    found = p;
                }
                return new RestAnchor(anchor.Region,found-offset,anchor.Level);
            }
            return anchor;
        }
    }
}
