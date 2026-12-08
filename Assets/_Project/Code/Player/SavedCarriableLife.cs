using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// The one line every placed carriable runs as it wakes (save v30): join <see cref="SavedCarriables"/>, and
    /// if the same thing is already in a hand or on a deck, this is the region's second copy of it and it goes
    /// before it is ever offered to the press. Written once so the tool, the pail and the can cannot disagree.
    /// </summary>
    internal static class SavedCarriableLife
    {
        /// <summary>Register <paramref name="thing"/>; remove <paramref name="go"/> when it is a duplicate.</summary>
        internal static void Join(ISavedCarriable thing, GameObject go)
        {
            if (SavedCarriables.Register(thing) || go == null) return;
            go.SetActive(false);   // off the interact list now, not at the end of the frame
            if (Application.isPlaying) Object.Destroy(go);
            else Object.DestroyImmediate(go);
        }
    }
}
