using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Which of the rig's carry stances a held thing asks for</b> — one row per carriable kind that
    /// has a rig pose, the whole table as one asset.
    ///
    /// <para><b>Why a table and not a switch.</b> The rig's <c>pose()</c> takes a carry stance
    /// (<c>buckets</c>, <c>tray</c>, <c>pot</c>, <c>helm</c>, <c>oars</c>), and a bucket walk braces the
    /// arms and leans differently from a free walk; the skinned figure plays the rig's clip for it
    /// (<see cref="CharacterSkinStateMap.CarryKey"/>). Which game carriable maps to which stance is
    /// content (rule 2): a new carriable with a rig pose is a new row here, never a code edit.</para>
    ///
    /// <para><b>What is NOT here, and why.</b> The rig's <c>tray</c> and <c>pot</c> stances have no
    /// carriable in the game yet (the fish tray is a deck container, <c>DeckContainerDef</c>, and a
    /// lobster pot is not carried by hand), the jerry can is
    /// a fuel container without a rig stance, and a tool or a catch is a HAND PROP held by
    /// <see cref="CarryAnchorTableDef"/>'s rows, which are rig 6's hand anchors and a different table.
    /// A carriable with no row plays the free clip.</para>
    ///
    /// <para><b>Helm and oars are stances, not carries</b> — <see cref="CharacterStance.Helm"/> and
    /// <see cref="CharacterStance.Oars"/> reach them through the state map — so they have no row.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Character Carry Poses", fileName = "CharacterCarryPoses")]
    public class CharacterCarryPoseDef : ScriptableObject
    {
        /// <summary>Where the shipped table lives for a runtime load, following the library
        /// convention (<see cref="CharacterWardrobeDef.ResourcesPath"/>): one asset under
        /// <c>Assets/_Project/Resources</c>, named by the type that reads it.</summary>
        public const string ResourcesPath = "CharacterCarryPoses";

        /// <summary>One carriable kind and the rig carry stance it asks for.</summary>
        [Serializable]
        public struct Row
        {
            [Tooltip("The carriable's DefId — the KIND, shared by every instance " +
                     "(container.bucket for every pail, the clam hod included).")]
            public string CarriableDefId;

            [Tooltip("The rig's carry stance ('buckets', 'tray', 'pot'), exactly as a skin clip's " +
                     "Carry field spells it.")]
            public string Carry;

            [Tooltip("The mesh figure's socket the thing hangs from when it is in the LEFT hand " +
                     "('carry_L' for a pail: the rig's own grip pin for the bail). Empty = the thing " +
                     "is not hung from the mesh figure and keeps the carrier's fallback pose.")]
            public string SocketLeft;

            [Tooltip("The mesh figure's socket the thing hangs from when it is in the RIGHT hand " +
                     "('carry_R' for a pail).")]
            public string SocketRight;

            [Tooltip("The bone the hand's depth is measured against to decide near side or far side " +
                     "('pelvis'). A socket nearer the camera than this bone draws in front of the " +
                     "figure; one farther away draws behind it.")]
            public string BodyBone;

            [Tooltip("How far (in the sprite's world units) the thing's GRIP sits above its sprite " +
                     "pivot, before the object's own scale, so the grip lands on the socket. For the " +
                     "steel pail: the bail lies 12 px above the baked base pivot at 32 px per unit, " +
                     "0.375.")]
            public float GripAbovePivotMeters;

            [Tooltip("The grip is this far below the TOP of the picture the thing wears instead of a height of its " +
                     "own: one row for a family whose sizes differ (every petrol can). 0 = GripAbovePivotMeters.")]
            [Min(0f)] public float GripBelowTopMeters;

            [Tooltip("Within this many metres of the body bone's depth the socket counts as BESIDE " +
                     "the body (facing straight toward or away from the camera), and the facing " +
                     "decides: in front facing the camera, behind facing away. Keeps the order " +
                     "from flickering as a hanging hand swings through the hip line.")]
            [Min(0f)] public float DepthDeadbandMeters;

            [Tooltip("The bucket rig's tier the thing is drawn as when the MESH figure carries it ('pail'): " +
                     "its baked held mesh at the fill and catch it holds, hung by the bail (the mesh's grip) " +
                     "from the socket above, so it sorts with his legs pixel by pixel. Empty = no mesh; the " +
                     "sprite keeps it. A carriable that does not show its fill as baked bucket states (the " +
                     "clam hod) keeps its sprite whatever this says.")]
            public string MeshTier;

            [Tooltip("How far the hung mesh swings back from the way his hand is moving, in degrees per metre " +
                     "per second of the hand's speed against his body (read off the clip on either side of the " +
                     "frame drawn, so it is the same every time the frame is drawn). 0 = it hangs plumb.")]
            [Min(0f)] public float MeshSwingDegPerMetrePerSecond;

            [Tooltip("The most the hung mesh swings off plumb, degrees, so a fast stride never throws it into " +
                     "his leg.")]
            [Range(0f, 45f)] public float MeshSwingMaxDeg;

            [Tooltip("True for a load held in BOTH hands by its sides (a tote, a fish box): its grip is the " +
                     "midpoint of SocketLeft and SocketRight on the frame drawn, so it follows his hands through " +
                     "every clip frame and facing, and GripAbovePivotMeters drops it down the figure's own up " +
                     "(rig metres) rather than down the screen. False = hung from one hand's socket.")]
            public bool BetweenHands;

            [Tooltip("BetweenHands only: where the load's grip rests while it is on the ground in front of him " +
                     "and his hands are not on it yet (the lift's reach) or no longer (after the set-down's " +
                     "release), in the figure's own frame (rig metres: x out, y ahead, z up). The rig's ground " +
                     "grip for the two-hand clips (the gameplay sidecar's work.restL/restR midpoint).")]
            public Vector3 RestGripMetres;

            /// <summary>The socket for one hand, or null when this row hangs nothing from the
            /// figure. <see cref="CarryHandSide.None"/> reads as the right hand, the slots' default.</summary>
            public string SocketFor(CarryHandSide hand)
            {
                string socket = hand == CarryHandSide.Left ? SocketLeft : SocketRight;
                return string.IsNullOrEmpty(socket) ? null : socket;
            }
        }

        [Header("Identity")]
        [Tooltip("Stable id, append-only.")]
        public string Id = "carrypose.character";

        [Header("The rows")]
        [Tooltip("One row per carriable kind with a rig carry stance. A kind with no row plays the " +
                 "free clip.")]
        public Row[] Rows = Array.Empty<Row>();

        [Header("One thing in both hands")]
        [Tooltip("The skin state played standing while ONE held thing takes both hands (its own IHandsNeeded " +
                 "says 2): a tote, a fish box. Keyed off the hands data, never a DefId; empty = the free idle.")]
        public string TwoHandIdleState = "twoHandIdle";

        [Tooltip("The skin state played walking (and running: the rig bakes no two-hand run) while one held " +
                 "thing takes both hands. Empty = the free gait.")]
        public string TwoHandWalkState = "twoHandWalk";

        [Tooltip("The one-shot played once, from its first frame, the moment one thing comes to take both " +
                 "hands (the lift from the ground). Empty = no lift; a step cuts it short.")]
        public string TwoHandLiftState = "twoHandLift";

        [Tooltip("The one-shot played once the moment that thing leaves both hands (set down). Empty = no " +
                 "set-down; a step cuts it short.")]
        public string TwoHandSetState = "twoHandSet";

        [Tooltip("How a load that takes both hands is held when its kind has no row of its own: between the two " +
                 "hands' sockets (BetweenHands), resting at RestGripMetres before the lift's grip frame and after " +
                 "the set-down's release frame. Keyed off the hands data (IHandsNeeded), never a DefId.")]
        public Row TwoHandItem;

        [Tooltip("The lift's first frame with his hands on the load (the rig's work.holding turns true). Before " +
                 "it the load rests on the ground in front of him; from it, it rises with his hands.")]
        [Min(0)] public int TwoHandLiftGripFrame = 7;

        [Tooltip("The set-down's first frame without the load in his hands (the rig's work.holding turns false). " +
                 "Until it the put-down load follows his hands; from it, it lies where it was put. A step that " +
                 "cuts the set-down short lets it go at once.")]
        [Min(0)] public int TwoHandSetReleaseFrame = 8;

        /// <summary>The carry stance for a carriable kind, or null. Ordinal; allocation-free.</summary>
        public string CarryFor(string carriableDefId)
            => TryRow(carriableDefId, out Row r) && !string.IsNullOrEmpty(r.Carry) ? r.Carry : null;

        // 'fuelstore.*' is the row of every kind whose id begins with 'fuelstore.'; a kind's own row comes first.
        private static bool IsFamilyOf(string row, string id)
            => !string.IsNullOrEmpty(row) && row[row.Length - 1] == '*'
               && string.CompareOrdinal(row, 0, id, 0, row.Length - 1) == 0;

        /// <summary>The whole row for a carriable kind. False when the kind has no row. Ordinal;
        /// allocation-free.</summary>
        public bool TryRow(string carriableDefId, out Row row)
        {
            row = default;
            if (Rows == null || string.IsNullOrEmpty(carriableDefId)) return false;
            foreach (Row r in Rows)
            {
                if (!string.Equals(r.CarriableDefId, carriableDefId, StringComparison.Ordinal)) continue;
                row = r;
                return true;
            }
            foreach (Row r in Rows)
            {
                if (!IsFamilyOf(r.CarriableDefId, carriableDefId)) continue;
                row = r;
                return true;
            }
            return false;
        }

        /// <summary>
        /// The carry stance for whatever these hands hold: the first held thing (either hand) whose
        /// kind has a row. One pail asks for the rig's two-pail pose, which is the only bucket pose
        /// the rig has. Allocation-free.
        /// </summary>
        public string CarryFor(ICarrier hands)
        {
            CarriedItem.Both(hands, out ICarriable first, out ICarriable second);
            string carry = first != null ? CarryFor(first.DefId) : null;
            if (carry == null && second != null) carry = CarryFor(second.DefId);
            return carry;
        }
    }
}
