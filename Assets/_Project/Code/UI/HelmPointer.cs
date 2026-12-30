using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.UI
{
    /// <summary>
    /// May the helm read the pointer now? Not while the title or the pause menu is up, and not while anything
    /// else holds the player: the open book, a conversation, a list to choose from. Those lie over the band and
    /// the raised card, and they read the same mouse. A host that is told to stand down also ends the pull it
    /// had begun.
    /// </summary>
    internal static class HelmPointer
    {
        private static int _heldFrame = -1;

        /// <summary>True still in the frame the thing over the helm goes away: the press that shut it is spent,
        /// whichever Update ran first.</summary>
        public static bool StandsDown
        {
            get
            {
                if (ShellFlow.WorldInputBlocked || InteractionGate.IsBlocked)
                {
                    _heldFrame = Time.frameCount;
                    return true;
                }
                int since = Time.frameCount - _heldFrame;
                return _heldFrame >= 0 && since >= 0 && since <= 1;
            }
        }
    }
}
