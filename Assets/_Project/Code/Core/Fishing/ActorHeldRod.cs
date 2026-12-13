using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>Read the held rod and fittings under one explicit participant identity.</summary>
    public static class ActorHeldRod
    {
        /// <summary>
        /// Resolve fresh hands on every cast, then use the existing fitting arithmetic and hand order.
        /// Missing identities and unbound participants never borrow the solo hands or fitting entry.
        /// The actor here is an identity-only query, not an interaction or a position claim.
        /// </summary>
        public static bool TryRead(IActorServices actors, string playerKey, IRodFittingBook fittings,
                                   out RodFishingProfile profile)
        {
            profile = RodFishingProfile.Default;
            if (actors == null || fittings == null || string.IsNullOrWhiteSpace(playerKey)) return false;
            var actor = new InteractActor(Vector2.zero, Vector2.zero, InteractContext.None, playerKey);
            if (!actors.TryResolve(in actor, out ActorServices services)) return false;
            return RodFit.TryReadHeld(services.Hands, fittings.For(actor.PlayerKey), out profile);
        }
    }
}
