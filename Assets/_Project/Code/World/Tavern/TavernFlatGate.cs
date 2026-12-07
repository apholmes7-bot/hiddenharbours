using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>The keeper's flat is his own</b> (owner 2026-12-04: "tavern flat should be visitible once player has
    /// relationship with tavern keeper"). The gate on the backroom stair's up half: it lets the player up once
    /// he stands at <see cref="TavernDef.FlatOpensAtStage"/> or warmer with the keeper
    /// (<see cref="TavernDef.Keeper"/>), asked through the relationship seam
    /// (<see cref="GameServices.Relationships"/>), and says <see cref="TavernDef.FlatClosedLine"/> until then.
    ///
    /// <para>Nothing is stored here: the stage is asked at the press. The keeper himself is never held by it,
    /// because a villager's day carries him between storeys and never presses a stair.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TavernFlatGate : MonoBehaviour, IStairGate
    {
        [Tooltip("The tavern: its keeper, the stage the flat opens at, and the closed line.")]
        [SerializeField] private TavernDef _def;

        /// <summary>The tavern this gate reads.</summary>
        public TavernDef Def => _def;

        /// <summary>Wire it (the prefab builder, or a test).</summary>
        public void Configure(TavernDef def) => _def = def;

        /// <inheritdoc/>
        public bool LetsThrough(string playerKey) => LetsThrough(_def, GameServices.Relationships, playerKey);

        /// <inheritdoc/>
        public string ClosedLine => _def != null ? _def.FlatClosedLine : "";

        /// <summary>
        /// The whole rule, pure: open when the tavern has a keeper and the player who pressed
        /// (<paramref name="playerKey"/>) stands with him at the tavern's stage or warmer. A tavern with no
        /// keeper (or no def) keeps its stair open, as a house's is. A press with no player named is refused.
        /// </summary>
        public static bool LetsThrough(TavernDef def, IRelationshipService relationships, string playerKey)
        {
            if (def == null || def.Keeper == null || string.IsNullOrEmpty(def.Keeper.Id)) return true;
            if (relationships == null || string.IsNullOrEmpty(playerKey)) return false;
            string endpoint = RelationshipGraph.EndpointFor(playerKey);
            return def.FlatOpenTo(relationships.Stage(endpoint, def.Keeper.Id));
        }
    }
}
