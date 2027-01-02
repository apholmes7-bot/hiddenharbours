using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Who may step onto somebody else's boat, and when</b>: the friendship it takes, the times before she
    /// leaves, and the skipper's three lines. One asset, Resources "Boarding"; the rule itself is
    /// <see cref="Boarding"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Boarding Rules", fileName = "Boarding")]
    public sealed class BoardingRulesDef : ScriptableObject
    {
        [Tooltip("Stable id, boarding_rules.snake_case. Append-only.")]
        public string Id = "boarding_rules.default";

        [Tooltip("How close he and her keeper must be before he may board without a job or an invitation.")]
        public RelationshipStage BoardsFrom = RelationshipStage.Friend;

        [Tooltip("Game minutes before she leaves that boarding closes to everybody not of her crew, and the skipper " +
                 "tells whoever is aboard.")]
        [Min(0f)] public float ClosesGameMinutes = 30f;

        [Tooltip("Game minutes before she leaves that whoever is still aboard, and not of her crew, is walked ashore. " +
                 "Long enough for the climb up her ladder.")]
        [Min(0f)] public float AshoreGameMinutes = 10f;

        [Tooltip("How far from her own landing (m) a free spot on the quay is looked for when the landing is taken.")]
        [Min(0f)] public float SearchMetres = 6f;

        [Tooltip("Seconds before a refusal is said again, so a hammered key is answered once.")]
        [Min(0f)] public float RefusalRestSeconds = 3f;

        [Header("The skipper's lines")]
        public string NotFriends = "Maybe when we know each other better.";
        public string LeavingSoon = "We're about to head out. Another time!";
        public string HopOff = "We're heading out soon. Time to hop off!";
    }
}
