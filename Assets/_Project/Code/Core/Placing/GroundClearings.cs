using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core.Placing
{
    /// <summary>
    /// <b>Ground somebody has laid out for himself</b>, in world metres. What the world grows by itself (the meadow) stays
    /// off it, because the owner of the ground draws its own. Empty unless a place asks: then nothing anywhere changes.
    /// </summary>
    public static class GroundClearings
    {
        private static readonly Dictionary<object, Rect> Held = new Dictionary<object, Rect>();

        /// <summary>A clearing came or went: the ground it is about. Only what grows there has to be looked at again.</summary>
        public static event Action<Rect> Changed;

        public static bool Any => Held.Count > 0;

        public static void Set(object owner, Rect ground)
        {
            if (owner == null) return;
            bool had = Held.TryGetValue(owner, out Rect was);
            if (had && was == ground) return;
            Held[owner] = ground;
            if (had) Changed?.Invoke(was);
            Changed?.Invoke(ground);
        }

        public static void Clear(object owner)
        {
            if (owner == null || !Held.TryGetValue(owner, out Rect was)) return;
            Held.Remove(owner);
            Changed?.Invoke(was);
        }

        public static bool Covers(Vector2 at)
        {
            foreach (KeyValuePair<object, Rect> it in Held) if (it.Value.Contains(at)) return true;
            return false;
        }
    }
}
