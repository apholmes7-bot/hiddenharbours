using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// One drawn road bridge that climbs from the street to a high middle span. The picture lifts the deck up the screen,
    /// so the ground a walker or a wheel uses is the drawn strip itself: its middle line stands
    /// <see cref="RiseAt"/> north of the straight line between the bridge's two feet.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/Road Bridge")]
    public sealed class RoadBridgeDef : ScriptableObject
    {
        public string Id;
        [Min(0f), Tooltip("From the middle to either foot, metres.")] public float HalfLength = 84f;
        [Min(0f), Tooltip("From the roadway's middle to the inside of a parapet, metres.")] public float HalfWidth = 4.1f;
        [Min(0f), Tooltip("How far north of the deck a body still counts as on it: feet are read at the body.")] public float StandingReach = 0.8f;
        [Tooltip("The street's height at the feet, metres above mean sea level.")] public float StreetElevation = 3.2f;
        [Tooltip("How far up the screen the deck is drawn, by distance in from a foot: x metres, y drawn metres. Straight between points.")]
        public Vector2[] Rise;
        [Min(0.01f), Tooltip("Drawn metres to one metre of real height.")] public float DrawnPerMetreOfHeight = 0.766f;
        [Min(0f), Tooltip("Half the gap between the walls at the middle, metres: the span boats pass under.")] public float OpenSpanHalf = 11.6f;

        /// <summary>How far up the screen the deck is drawn, <paramref name="along"/> metres from the middle.</summary>
        public float RiseAt(float along)
        {
            float d = HalfLength - Mathf.Abs(along);
            if (Rise == null || Rise.Length == 0 || d <= Rise[0].x) return 0f;
            for (int i = 1; i < Rise.Length; i++)
                if (d <= Rise[i].x)
                    return Mathf.Lerp(Rise[i - 1].y, Rise[i].y, (d - Rise[i - 1].x) / Mathf.Max(1e-4f, Rise[i].x - Rise[i - 1].x));
            return Rise[Rise.Length - 1].y;
        }

        /// <summary>How far north of the bridge's middle its deck sorts: its far edge at its highest, so whoever is on it draws over it.</summary>
        public float DeckSortsAt => RiseAt(0f) + HalfWidth + StandingReach;

        /// <summary>The deck's real height there, metres above mean sea level.</summary>
        public float ElevationAt(float along) => StreetElevation + RiseAt(along) / Mathf.Max(0.01f, DrawnPerMetreOfHeight);

        /// <summary>Is a place, measured from the bridge's middle, on the deck?</summary>
        public bool Covers(Vector2 fromMiddle)
        {
            if (Mathf.Abs(fromMiddle.x) > HalfLength) return false;
            float across = fromMiddle.y - RiseAt(fromMiddle.x);
            return across >= -HalfWidth && across <= HalfWidth + StandingReach;
        }

        /// <summary>One wall's points from the middle span out to a foot. side: +1 east or -1 west; edge: +1 north or -1 south.</summary>
        public Vector2[] Wall(int side, int edge)
        {
            var points = new System.Collections.Generic.List<Vector2>();
            void Add(float along) => points.Add(new Vector2(side * along,
                RiseAt(along) + edge * HalfWidth + (edge > 0 ? StandingReach : 0f)));
            Add(OpenSpanHalf);
            for (int i = (Rise?.Length ?? 0) - 1; i >= 0; i--)
                if (HalfLength - Rise[i].x > OpenSpanHalf) Add(HalfLength - Rise[i].x);
            if (points[points.Count - 1].x * side < HalfLength) Add(HalfLength);
            return points.ToArray();
        }
    }
}
