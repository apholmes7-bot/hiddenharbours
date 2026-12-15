using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// Where a work light is bolted onto a hull, measured against her own mesh (never typed).
    ///
    /// <para><b>The deck light</b> goes under the AFTER EDGE of her wheelhouse roof, on the centreline, lens
    /// down: from her room (the cabin row) a ray is cast straight up and stepped aft while it still meets a
    /// down-facing underside; the last one is the roof's after edge. The housing's whole flat back must land
    /// on that underside, and the space under the lens must be open air to the after deck (an after wall
    /// between them means the roof does not overhang: no deck light, and the bake says so).</para>
    /// </summary>
    public static class WorkLightProbe
    {
        public struct Result
        {
            public bool Found;
            public Vector3 Mount;
            public Vector3 Lens;
            public string Note;
        }

        /// <summary>How far aft each step looks, metres.</summary>
        public const float Step = 0.02f;
        /// <summary>How far up a ray looks for her roof from inside her room, metres.</summary>
        public const float MaxUp = 3.5f;
        /// <summary>How far inside the roof's after edge the housing's after end sits, metres.</summary>
        public const float EdgeInset = 0.03f;
        /// <summary>How far the roof's underside may wander under the housing's back and still be flat, metres.</summary>
        public const float BackFitMetres = 0.03f;
        /// <summary>How far down from the lens the after deck must be open air, metres.</summary>
        public const float ClearBelowMetres = 0.6f;
        /// <summary>The most the underside may stand above the housing's top anywhere over it, metres (the gap a
        /// fixing block takes up where a roof's edge has a header beam under it).</summary>
        public const float MaxGapMetres = 0.12f;
        /// <summary>A face whose normal points down by at least this much is an underside.</summary>
        public const float DownMin = 0.5f;

        /// <param name="room">Her room's point (the cabin row), rig metres.</param>
        /// <param name="back">The fitting's lens-to-back distance, metres.</param>
        /// <param name="half">The housing back's half-size: x along the bow, y across her beam.</param>
        public static Result DeckLight(SidelightMountProbe.HullShape s, Vector3 room, float back, Vector2 half)
        {
            bool[] skip = RiggingSkip(s);
            bool seen = false;
            float edgeY = 0f;
            // Stepped aft while her roof is over the whole width of the housing, flat: the last such step is
            // the roof's usable after edge (a roof with rounded corners or a crown ends where the housing stops fitting).
            for (float y = room.y; y >= s.Bounds.min.y; y -= Step)
            {
                if (Up(s, skip, new Vector3(0f, y, room.z), out float z0)
                    && Up(s, skip, new Vector3(-half.y, y, room.z), out float zl)
                    && Up(s, skip, new Vector3(half.y, y, room.z), out float zr)
                    && Mathf.Abs(zl - z0) <= BackFitMetres && Mathf.Abs(zr - z0) <= BackFitMetres)
                { seen = true; edgeY = y; continue; }
                if (seen) break;
            }
            if (!seen) return new Result { Note = "no roof over her room" };

            // The housing's after end at the roof's edge; its flat top screwed to the LOWEST structure over it
            // (the roof's underside, or the after header beam that carries the roof's edge), and every corner
            // of it under her roof within a fixing's gap.
            float yc = edgeY + half.x;
            float lowest = float.MaxValue;
            var tops = new float[5];
            for (int k = 0; k < 5; k++)
            {
                Vector3 at = TopPoint(k, yc, half, room.z);
                if (!Up(s, skip, at, out tops[k])) return new Result { Note = $"her roof does not cover the housing at {at:F2}" };
                lowest = Mathf.Min(lowest, tops[k]);
            }
            for (int k = 0; k < 5; k++)
                if (tops[k] - lowest > MaxGapMetres)
                    return new Result { Note = $"the underside steps {tops[k] - lowest:F2} m over the housing: too uneven to fix to" };
            float zc = lowest;

            var mount = new Vector3(0f, yc, zc);
            var lens = mount - new Vector3(0f, 0f, back);
            // The lens must look down into the open after deck, not into a cabin: nothing of hers just below it
            // but deck, and no after wall between it and the deck aft of it.
            Vector3 below = lens - new Vector3(0f, 0f, 0.01f);
            if (LampMountGeometry.Raycast(below, Vector3.back, s.V, s.T, skip, ClearBelowMetres, out float d, out _, out Vector3 n)
                && n.z < DownMin)
                return new Result { Note = $"something other than deck {d:F2} m under the lens" };
            if (LampMountGeometry.Raycast(lens, Vector3.down, s.V, s.T, skip, half.x * 2f + EdgeInset * 2f, out _, out _, out _))
                return new Result { Note = "an after wall stands right under the roof's edge: she has no overhang" };

            return new Result { Found = true, Mount = mount, Lens = lens,
                                Note = $"under her roof's after edge at {edgeY:F2} m, {zc:F2} m up" };
        }

        /// <summary>The housing top's centre (k = 0) and four corners, at height z.</summary>
        public static Vector3 TopPoint(int k, float yc, Vector2 half, float z)
        {
            if (k == 0) return new Vector3(0f, yc, z);
            float sx = (k & 1) == 0 ? -1f : 1f, sy = k <= 2 ? -1f : 1f;
            return new Vector3(sx * half.y, yc + sy * half.x, z);
        }

        static bool Up(SidelightMountProbe.HullShape s, bool[] skip, Vector3 origin, out float z)
        {
            z = 0f;
            if (!LampMountGeometry.Raycast(origin, Vector3.forward, s.V, s.T, skip, MaxUp, out float d, out _, out Vector3 n))
                return false;
            if (n.z > -DownMin) return false;   // the normal faces back down the ray: an underside
            z = origin.z + d;
            return true;
        }

        static bool[] RiggingSkip(SidelightMountProbe.HullShape s)
        {
            if (s.Levels == null) return null;
            var skip = new bool[s.Levels.Length];
            for (int i = 0; i < skip.Length; i++) skip[i] = s.Levels[i] == SidelightMountProbe.RiggingLevel;
            return skip;
        }
    }
}
