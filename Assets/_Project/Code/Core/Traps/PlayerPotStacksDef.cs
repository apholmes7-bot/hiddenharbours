using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// Where the player's own pots may stand ashore: a block laid out on the wharf like another fisher's, at a
    /// fixed corner, read when that scene is up. Data, never a scene object.
    /// </summary>
    [Serializable]
    public struct WharfPotStackSpotEntry
    {
        [Tooltip("Stable id of the spot (append-only), e.g. spot.stp_wharf_player.")]
        public string SpotId;
        [Tooltip("The scene the spot is in (its region scene's name).")]
        public string SceneName;
        [Tooltip("The block's corner on the wharf (world metres): its first stack stands here.")]
        public Vector2 Corner;
        public Vector2 RowRunsToward;
        public Vector2 RowsStepToward;
        [Min(1)] public int StacksPerRow;
        [Min(1)] public int Rows;
        [Tooltip("Metres from the block's middle within which he can stack or take a pot.")]
        [Min(0f)] public float ReachMeters;
    }

    /// <summary>
    /// <b>The player's own pot stacks, as data.</b> His licence's pot allowance (the tier ladder), the stacks he
    /// starts with, where his pots may stand ashore, and how near he must be to stack or take one. One asset at
    /// <see cref="ResourcePath"/>. The stacks themselves are saved (<see cref="SaveData.PotStacks"/>, v32); <see cref="Starting"/>
    /// only seeds a session with no save (fixtures).
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Traps/Player Pot Stacks", fileName = "PlayerPotStacks")]
    public sealed class PlayerPotStacksDef : ScriptableObject
    {
        public const string ResourcePath = "Catalog/Traps/PlayerPotStacks";

        /// <summary>The deck spot id used when the data names none: one constant, read by the ledger and the runtime.</summary>
        public const string DefaultDeckSpotId = "spot.player_deck";

        public string Id = "potstacks.player";

        [Tooltip("The trap his stacks are of (a TrapDef id).")]
        public string TrapDefId = "trap.lobster";

        [Tooltip("The pots each licence tier allows, smallest first (40 / 80 / 120).")]
        public int[] LicenceTierPots = { 40, 80, 120 };

        [Tooltip("Which tier his licence is (an index into LicenceTierPots). Data for now: the licence he holds in the save carries no tier yet.")]
        [Min(0)] public int LicenceTier;

        [Tooltip("The stacks a session with no save begins with (fixtures). A game begins from its save.")]
        public PotStackRecord[] Starting = Array.Empty<PotStackRecord>();

        [Tooltip("The spot id of his own boat's deck stack.")]
        public string DeckSpotId = DefaultDeckSpotId;

        [Tooltip("Metres from the deck's stack within which he can stack or take a pot aboard.")]
        [Min(0f)] public float DeckReachMeters = 2.5f;

        [Tooltip("Metres above his feet the foot of a carried pot is lifted to when the hands pose it by his feet (his chest), so it is held, not dragged.")]
        [Min(0f)] public float CarryChestLiftMeters = 0.75f;

        public WharfPotStackSpotEntry[] WharfSpots = Array.Empty<WharfPotStackSpotEntry>();

        /// <summary>The pots his licence allows out of the locker at once: the tier's allowance, or 0 with no tiers.</summary>
        public int LicenceCap
        {
            get
            {
                if (LicenceTierPots == null || LicenceTierPots.Length == 0) return 0;
                return Mathf.Max(0, LicenceTierPots[Mathf.Clamp(LicenceTier, 0, LicenceTierPots.Length - 1)]);
            }
        }
    }
}
