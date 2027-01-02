using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>The movements of a hand taking or putting a thing</b>, and when in each the hand meets it. One row
    /// per place a hand can go, plus one for a load that takes both hands. Shipped at
    /// <c>Resources/HandActs</c>; any figure that reaches reads the same rows.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Hand Acts", fileName = "HandActs")]
    public sealed class HandActDef : ScriptableObject
    {
        public const string ResourcesPath = "HandActs";

        [Tooltip("Stable id, append-only.")]
        public string Id = "hand_acts.default";

        [Serializable]
        public struct Row
        {
            [Tooltip("Where the hand goes.")]
            public HandPlace Place;
            [Tooltip("This row is for a load that takes both hands. Its own lift and set-down clips show it; here is only " +
                     "how he comes up to it and how long he stands to it.")]
            public bool BothHands;
            [Tooltip("Empty for the place's own movement. A name: a movement only for the deeds that ask for it by that name.")]
            public string Way;
            [Tooltip("The clip shows the thing in his hands itself; the carried one is not drawn while it plays.")]
            public bool ClipShowsIt;
            [Tooltip("The body clip for the right hand. Empty = no clip of its own.")]
            public string ClipRight;
            [Tooltip("The body clip for the left hand.")]
            public string ClipLeft;
            [Tooltip("When the hand meets the thing (s from the start of the clip). Before it nothing has changed hands; " +
                     "walking away leaves the thing where it is.")]
            [Min(0f)] public float ContactSeconds;
            [Tooltip("From when he may walk off (s): the thing is his, he need not finish straightening.")]
            [Min(0f)] public float FreeSeconds;
            [Tooltip("The whole movement (s).")]
            [Min(0f)] public float LengthSeconds;
            [Tooltip("How far from his feet the palm is at contact (m along the ground).")]
            [Min(0f)] public float PalmMeters;
            [Tooltip("How far round from straight ahead the palm is at contact (degrees, to the hand's own side).")]
            [Range(0f, 90f)] public float PalmTurnDegrees;
            [Tooltip("How long (s) a thing that lies on the ground takes to come round and hang from his hand, from the " +
                     "contact on; put down, to go over, up to it. 0 = at once.")]
            [Min(0f)] public float LieSeconds;
            [Tooltip("How much longer (s) his hand stays on a tool that turns over between his hand and his back: on its way " +
                     "there before the contact, coming from there after it. The clip waits for it.")]
            [Min(0f)] public float TurnSeconds;
            [Tooltip("How long (s) he stays as he is at the contact, while a bag runs empty. He then comes back the way he " +
                     "went: the clip is played back from there, never on to its end.")]
            [Min(0f)] public float HoldSeconds;
            [Tooltip("He comes to the thing until his palm would meet it. Off = he only turns to it (a shelf, a rack).")]
            public bool ComesToIt;
        }

        public Row[] Rows = Array.Empty<Row>();

        [Tooltip("Within this many metres of the right spot his feet shift as he bends; farther off he walks up first.")]
        [Min(0f)] public float ShiftMeters = 0.45f;

        [Tooltip("The longest he walks up to a thing (s). Something in the way: then he reaches from where he is.")]
        [Min(0f)] public float ComeLimitSeconds = 0.9f;

        [Tooltip("A rod or shovel on his back comes to his hand by itself once both hands have been empty this long (s).")]
        [Min(0f)] public float BackReturnSeconds = 0.8f;

        public bool TryRow(HandPlace place, bool bothHands, out Row row)
        {
            for (int i = 0; Rows != null && i < Rows.Length; i++)
                if (string.IsNullOrEmpty(Rows[i].Way) && Rows[i].BothHands == bothHands && Rows[i].Place == place) { row = Rows[i]; return true; }
            // A load for both arms goes up and down in them from any place without a row of its own; emptying one has its own.
            for (int i = 0; bothHands && place != HandPlace.Pour && Rows != null && i < Rows.Length; i++)
                if (string.IsNullOrEmpty(Rows[i].Way) && Rows[i].BothHands && Rows[i].Place != HandPlace.Pour) { row = Rows[i]; return true; }
            row = default;
            return false;
        }

        /// <summary>The movement a reach is made with: its own by name, or its place's.</summary>
        public bool TryRow(in HandReach reach, bool bothHands, out Row row)
        {
            if (string.IsNullOrEmpty(reach.Way)) return TryRow(reach.Place, bothHands, out row);
            return TryWay(reach.Way, out row);
        }

        public bool TryWay(string way, out Row row)
        {
            for (int i = 0; Rows != null && i < Rows.Length; i++)
                if (string.Equals(Rows[i].Way, way, StringComparison.Ordinal)) { row = Rows[i]; return true; }
            row = default;
            return false;
        }

        private static HandActDef _shipped;

        public static HandActDef Shipped => _shipped != null ? _shipped : _shipped = Resources.Load<HandActDef>(ResourcesPath);
    }
}
