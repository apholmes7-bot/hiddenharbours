using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>A berth that moved.</b> A boat slept aboard is saved where she lay; when a region's berth is moved
    /// (another boat now lies there), a saved pose inside <see cref="Area"/> is read as lying at the new berth:
    /// shifted by <see cref="Offset"/>, the player's anchor aboard with her. Read side only: the save is never
    /// rewritten for it, and the next night aboard stamps the new place anyway.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Save/Moved Berth", fileName = "MovedBerth_")]
    public sealed class MovedBerthDef : ScriptableObject
    {
        /// <summary>Folder under a Resources root the shipped moves load from.</summary>
        public const string ResourcesFolder = "MovedBerths";

        [Tooltip("Stable id, moved_berth.snake_case.")]
        public string Id;

        [Tooltip("The region id the berth is in (the saved boat region).")]
        public string RegionId;

        [Tooltip("World rectangle of the old berth: a saved boat position inside it has moved.")]
        public Rect Area;

        [Tooltip("World metres from the old berth to the new one.")]
        public Vector2 Offset;

        [Tooltip("Why it moved, in a line.")]
        [TextArea] public string Reason;

        /// <summary>The place as it reads after this move: unchanged unless it is aboard, in this region, inside
        /// <see cref="Area"/>.</summary>
        public bool TryMove(in SleepPlace place, out SleepPlace moved)
        {
            moved = place;
            if (!place.IsSet || !place.Aboard) return false;
            if (!string.Equals(place.BoatRegion, RegionId, StringComparison.Ordinal)) return false;
            if (!Area.Contains(place.BoatPosition)) return false;
            RestAnchor a = place.Anchor;
            var anchor = new RestAnchor(a.Region, a.Position + Offset, a.Level);
            moved = new SleepPlace(anchor, place.BedId, place.WokeAtSeconds, true, place.BoatHullId, place.BoatRegion,
                                   place.BoatPosition + Offset, place.BoatRotationDegrees);
            return true;
        }
    }

    /// <summary>The shipped <see cref="MovedBerthDef"/>s, applied in id order, first match wins.</summary>
    public static class MovedBerths
    {
        static MovedBerthDef[] s_Shipped;

        /// <summary>Test seam: replace the shipped list (null restores loading from Resources).</summary>
        public static void Override(MovedBerthDef[] moves) => s_Shipped = moves;

        static MovedBerthDef[] Shipped()
        {
            if (s_Shipped != null) return s_Shipped;
            MovedBerthDef[] found = Resources.LoadAll<MovedBerthDef>(MovedBerthDef.ResourcesFolder) ?? Array.Empty<MovedBerthDef>();
            Array.Sort(found, (x, y) => string.CompareOrdinal(x.Id, y.Id));
            return s_Shipped = found;
        }

        /// <summary>The place, moved to its berth's new spot if the berth it lay at has moved.</summary>
        public static SleepPlace Apply(in SleepPlace place)
        {
            if (!place.IsSet || !place.Aboard) return place;
            foreach (MovedBerthDef move in Shipped())
                if (move != null && move.TryMove(place, out SleepPlace moved)) return moved;
            return place;
        }
    }
}
