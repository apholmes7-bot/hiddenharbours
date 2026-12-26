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

        /// <summary>How far a thwart's top stands above her bottom boards, at least, metres.</summary>
        public const float ThwartRise = 0.12f;
        /// <summary>How far in from her stem and transom the search keeps, metres.</summary>
        public const float EndClear = 0.3f;
        /// <summary>How far either way her bottom boards are looked at to judge a thwart's rise, metres.</summary>
        public const float FloorWindowMetres = 0.5f;

        /// <summary>
        /// A dory's lantern: on its own short post, standing on one of her THWARTS on the centreline. Down
        /// her centreline, a thwart is a raised run of up-facing tops with her bottom boards lower on both
        /// sides of it (the stem's breasthook, which runs into the bow, is not); the run nearest
        /// <paramref name="stationShare"/> along her (0 = her transom, 1 = her stem) carries the post's foot at its
        /// middle; a share of 0 is the forward-most run.
        /// </summary>
        public static Result Lantern(SidelightMountProbe.HullShape s, float footDepth, float postHalf, float stationShare = 0f)
        {
            float y0 = s.Bounds.min.y + EndClear, y1 = s.Bounds.max.y - EndClear;
            int n = Mathf.Max(2, Mathf.CeilToInt((y1 - y0) / Step) + 1);
            var h = new float[n];
            float floor = float.MaxValue;
            float top = s.Bounds.max.z + 1f;
            for (int i = 0; i < n; i++)
            {
                float y = y0 + i * Step;
                h[i] = float.NaN;
                if (LampMountGeometry.Raycast(new Vector3(0f, y, top), Vector3.back, s.V, s.T, null, top - s.Bounds.min.z + 1f,
                                              out float d, out _, out Vector3 nn) && nn.z >= DownMin)
                { h[i] = top - d; floor = Mathf.Min(floor, h[i]); }
            }
            if (floor == float.MaxValue) return new Result { Note = "nothing of her under her centreline" };
            // Raised against her LOCAL bottom (it rises toward the bow): the lowest boards within a window.
            int win = Mathf.CeilToInt(FloorWindowMetres / Step);
            var raised = new bool[n];
            for (int i = 0; i < n; i++)
            {
                float local = float.MaxValue;
                for (int k = Mathf.Max(0, i - win); k <= Mathf.Min(n - 1, i + win); k++)
                    if (!float.IsNaN(h[k])) local = Mathf.Min(local, h[k]);
                raised[i] = !float.IsNaN(h[i]) && h[i] >= local + ThwartRise;
            }
            float wanted = stationShare > 0f ? Mathf.Lerp(s.Bounds.min.y, s.Bounds.max.y, stationShare) : float.MaxValue;
            float nearest = float.MaxValue;
            int best0 = -1, best1 = -1;
            for (int i = 1; i < n; i++)
            {
                if (!raised[i] || raised[i - 1]) continue;   // a run starts
                int j = i;
                while (j + 1 < n && raised[j + 1]) j++;
                float off = Mathf.Abs(wanted - (y0 + (i + j) * 0.5f * Step));
                // Closed on both sides: a thwart, not the stem. With no station given the last, forward-most, stays.
                if (j + 1 < n && (stationShare <= 0f || off < nearest)) { best0 = i; best1 = j; nearest = off; }
                i = j;
            }
            if (best0 < 0) return new Result { Note = "no thwart found down her centreline" };
            int mid = (best0 + best1) / 2;
            float yc = y0 + mid * Step;
            float run = (best1 - best0 + 1) * Step;
            if (run < postHalf * 2f) return new Result { Note = $"her thwart is narrower ({run:F2} m) than the post" };
            var foot = new Vector3(0f, yc, h[mid]);
            return new Result { Found = true, Mount = foot, Lens = foot + new Vector3(0f, 0f, footDepth),
                                Note = $"on her thwart at {yc:F2} m ({run:F2} m wide), {h[mid]:F2} m up" };
        }

        /// <summary>
        /// A POLE FLOOD: its pole stepped on her open working deck, its head <paramref name="headHeight"/> above that
        /// step. From <paramref name="stationY"/> the search steps aft and takes the first spot that is her working DECK
        /// (her lowest open boards aft of the station, not a house roof, a console, a hatch or a box standing on them)
        /// with open air straight up past the head over the whole of the head's footprint (no roof, no rail, no
        /// windscreen in the way). Where a house stands just forward of that spot, the pole is moved out to the house's
        /// after CORNER on <paramref name="side"/> (<paramref name="cornerInset"/> in from its side wall), so her door
        /// stays clear; with no house there it stays on her centreline. Her rigging is looked through for the deck but
        /// not for the air: a pole may not stand inside an arch.
        /// </summary>
        /// <param name="stationY">Where to start looking, rig metres along her length.</param>
        /// <param name="headHeight">How far above the step the head's centre (the fitting's origin) stands, metres.</param>
        /// <param name="headHalf">The head's half-size across and along her (x, y), metres: the air it needs.</param>
        /// <param name="headTop">How far the head stands above its own centre, metres.</param>
        /// <param name="side">+1 her starboard corner, -1 her port.</param>
        /// <param name="cornerInset">How far in from the house's side wall the pole stands, metres.</param>
        public static Result PoleFlood(SidelightMountProbe.HullShape s, float stationY, float headHeight, Vector2 headHalf, float headTop,
                                       int side = 1, float cornerInset = 0.1f)
        {
            bool[] skip = RiggingSkip(s);
            float y0 = s.Bounds.min.y + EndClear, y1 = s.Bounds.max.y - EndClear;
            int n = Mathf.Max(2, Mathf.CeilToInt((y1 - y0) / Step) + 1);
            var h = new float[n];
            float top = s.Bounds.max.z + 1f;
            for (int i = 0; i < n; i++)
            {
                h[i] = DeckAt(s, skip, 0f, y0 + i * Step, top);
            }
            int start = Mathf.Clamp(Mathf.FloorToInt((stationY - y0) / Step), 0, n - 1);
            // Her working deck is her LOWEST open boards between her transom and the station: anything standing higher
            // (a house roof, a console, a box, a hatch, a raised foredeck) is not where a pole is stepped.
            float floor = float.MaxValue;
            for (int i = 0; i <= start; i++) if (!float.IsNaN(h[i])) floor = Mathf.Min(floor, h[i]);
            if (floor == float.MaxValue) return new Result { Note = "nothing of her under her centreline aft of the station" };
            float sgn = side < 0 ? -1f : 1f;
            for (int i = start; i >= 0; i--)
            {
                if (float.IsNaN(h[i])) continue;
                if (h[i] >= floor + ThwartRise) continue;   // raised above her working deck
                float y = y0 + i * Step;
                float x = 0f;
                string where = "on her centreline";
                float wall = HouseHalfWidthAhead(s, y, floor + HouseLookUpMetres);
                if (wall > 0f)
                {
                    x = sgn * Mathf.Max(0f, wall - cornerInset);
                    where = $"at her house's {(sgn > 0 ? "starboard" : "port")} after corner ({wall:F2} m out, {cornerInset:F2} m in from its side)";
                }
                float z = x == 0f ? h[i] : DeckAt(s, skip, x, y, top);
                if (float.IsNaN(z) || z >= floor + ThwartRise) continue;
                float rise = headHeight + headTop;
                bool clear = true;
                for (int k = 0; k < 5 && clear; k++)
                {
                    Vector3 at = TopPoint(k, y, new Vector2(headHalf.y, headHalf.x), z + ClearStartMetres) + new Vector3(x, 0f, 0f);
                    if (LampMountGeometry.Raycast(at, Vector3.forward, s.V, s.T, null, rise - ClearStartMetres, out _, out _, out _))
                        clear = false;
                }
                if (!clear) continue;
                var step = new Vector3(x, y, z);
                return new Result { Found = true, Mount = step, Lens = step + new Vector3(0f, 0f, headHeight),
                                    Note = $"stepped on her deck at {y:F2} m ({stationY - y:F2} m aft of where it was looked for), {z:F2} m up, {where}" };
            }
            return new Result { Note = $"no clear deck aft of {stationY:F2} m" };
        }

        /// <summary>How far above her working deck her house's after wall is felt for, metres (about a door's middle).</summary>
        public const float HouseLookUpMetres = 1.0f;
        /// <summary>How close forward of the step a wall must stand to be the house the pole stands at, metres.</summary>
        public const float HouseNearMetres = 0.6f;

        /// <summary>The highest up-facing top of her under (x, y), looking through her rigging; NaN where nothing is.</summary>
        static float DeckAt(SidelightMountProbe.HullShape s, bool[] skip, float x, float y, float top)
        {
            if (LampMountGeometry.Raycast(new Vector3(x, y, top), Vector3.back, s.V, s.T, skip, top - s.Bounds.min.z + 1f,
                                          out float d, out _, out Vector3 nn) && nn.z >= DownMin)
                return top - d;
            return float.NaN;
        }

        /// <summary>The half-width of a house wall standing just forward of <paramref name="y"/> at height
        /// <paramref name="z"/>: rays run forward from her centreline outward and the outermost one that meets a wall
        /// within <see cref="HouseNearMetres"/> marks its side. 0 when no wall stands there.</summary>
        static float HouseHalfWidthAhead(SidelightMountProbe.HullShape s, float y, float z)
        {
            float edge = 0f;
            bool seenCentre = false;
            for (float x = 0f; x <= s.Bounds.max.x; x += Step)
            {
                bool hit = LampMountGeometry.Raycast(new Vector3(x, y, z), Vector3.up, s.V, s.T, null, HouseNearMetres,
                                                     out _, out _, out _);
                if (x == 0f) { seenCentre = hit; if (!hit) return 0f; }
                if (!hit) break;
                edge = x;
            }
            return seenCentre ? edge : 0f;
        }
        /// <summary>How far above her deck the pole flood's air is looked at from (the step itself is her).</summary>
        public const float ClearStartMetres = 0.05f;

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
