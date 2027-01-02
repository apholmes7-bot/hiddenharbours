using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core.Placing
{
    /// <summary>Somebody or something that stands on the ground without being part of it: a machine, a trailer, a villager, a player.</summary>
    public interface IStandsOnGround
    {
        /// <summary>The ground it covers now, in world metres, as the corners of a convex shape in order. False when it is not there to be seen.</summary>
        bool TryOutline(List<Vector2> corners);

        /// <summary>Go and stand at the nearest clear spot outside <paramref name="ground"/>, from where it can be taken away again.
        /// False when it does not let itself be moved, or there is no such spot.</summary>
        bool StandOutside(Rect ground);

        /// <summary>Stand at this spot instead. Only a player lets himself be put somewhere.</summary>
        bool StandAt(Vector2 spot) => false;
    }

    /// <summary>
    /// <b>Who stands about in the loaded regions</b>, for ground that is laid out: nothing is put down on any of them. They join
    /// while they are enabled. Nothing is saved here.
    /// </summary>
    public static class GroundStanders
    {
        private static readonly List<IStandsOnGround> Here = new List<IStandsOnGround>(64);
        private static readonly List<Vector2> Corners = new List<Vector2>(8);

        public static int Count => Here.Count;
        public static IStandsOnGround Get(int index) => Here[index];

        public static void Join(IStandsOnGround who) { if (who != null && !Here.Contains(who)) Here.Add(who); }
        public static void Leave(IStandsOnGround who) => Here.Remove(who);

        /// <summary>Does anybody stand on this ground?</summary>
        public static bool AnyOn(Rect ground)
        {
            for (int i = 0; i < Here.Count; i++) if (IsOn(Here[i], ground)) return true;
            return false;
        }

        public static bool IsOn(IStandsOnGround who, Rect ground)
        {
            Corners.Clear();
            return who.TryOutline(Corners) && Meets(ground, Corners);
        }

        /// <summary>Do a rectangle and a convex shape share any ground? Touching along a side is not sharing.</summary>
        public static bool Meets(Rect ground, IReadOnlyList<Vector2> shape)
        {
            if (shape.Count == 0) return false;
            if (Apart(ground, shape, Vector2.right) || Apart(ground, shape, Vector2.up)) return false;
            for (int i = 0; shape.Count > 1 && i < shape.Count; i++)
            {
                Vector2 side = shape[(i + 1) % shape.Count] - shape[i];
                if (side.sqrMagnitude > 1e-10f && Apart(ground, shape, new Vector2(side.y, -side.x))) return false;
            }
            return true;
        }

        private static bool Apart(Rect ground, IReadOnlyList<Vector2> shape, Vector2 along)
        {
            float middle = Vector2.Dot(along, ground.center), half = 0.5f * (Mathf.Abs(along.x) * ground.width + Mathf.Abs(along.y) * ground.height);
            float least = float.PositiveInfinity, most = float.NegativeInfinity;
            for (int i = 0; i < shape.Count; i++)
            {
                float at = Vector2.Dot(along, shape[i]);
                least = Mathf.Min(least, at);
                most = Mathf.Max(most, at);
            }
            return most <= middle - half || least >= middle + half;
        }
    }
}
