using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>What one clip of a bird is to a camera: how it sits, and the moment it is, if it is one.</summary>
    [Serializable]
    public struct BirdPhotoState
    {
        [Tooltip("The clip (stalk, carry, dive).")]
        public string State;

        [Tooltip("What the album says it was doing: Resting, Alert, Sliding (on the wing), Swimming (in the water).")]
        public WildlifePose Pose;

        [Tooltip("The camera's moment id, or empty (moment.heron_strike).")]
        public string Moment;
    }

    /// <summary>Turns a drawn bird into what a camera is told. Read only when somebody presses a shutter, so nothing
    /// is worked out while the birds fly.</summary>
    public static class BirdPhotoStates
    {
        public static bool TryFind(BirdPhotoState[] table, string state, out BirdPhotoState found)
        {
            for (int i = 0; table != null && i < table.Length; i++)
                if (table[i].State == state)
                {
                    found = table[i];
                    return true;
                }
            found = default;
            return false;
        }

        /// <summary>A clip the table lacks is on the wing or at rest.</summary>
        public static WildlifeSighting Sight(BirdPhotoState[] table, string state, bool airborne, string species, Vector2 at, int key)
            => TryFind(table, state, out BirdPhotoState s)
                ? new WildlifeSighting(species, at, s.Pose, key, s.Moment)
                : new WildlifeSighting(species, at, airborne ? WildlifePose.Sliding : WildlifePose.Resting, key);
    }
}
