using System;
using System.Collections.Generic;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// Session-owned bindings for separately addressed hands, bags and personal state, with one shared purse.
    /// No binding falls back to the solo globals. Gameplay state remains owned by the supplied services.
    /// </summary>
    public sealed class ActorServicesByPlayer : IActorServices
    {
        private readonly IWallet _purse;
        private readonly Dictionary<string, Binding> _players =
            new Dictionary<string, Binding>(StringComparer.Ordinal);

        public ActorServicesByPlayer(IWallet purse)
        {
            _purse = purse ?? throw new ArgumentNullException(nameof(purse));
        }

        /// <summary>
        /// Bind or replace the live services for an established key. The session assigns keys and retains
        /// a departing guest's held state; rebinding the same key does not create or transfer any goods.
        /// </summary>
        public void Bind(string playerKey, ICarrier hands, IShoppingBagHands bagHands)
            => Bind(playerKey, hands, bagHands, default);

        /// <summary>
        /// Bind the interaction and personal views together. Rebinding replaces the whole binding;
        /// omitted capabilities stay unavailable. Supplied services own their state and lifetime.
        /// </summary>
        public void Bind(string playerKey, ICarrier hands, IShoppingBagHands bagHands,
            in ActorStateServices state)
        {
            if (string.IsNullOrWhiteSpace(playerKey))
                throw new ArgumentException("A player key must be supplied.", nameof(playerKey));

            _players[playerKey] = new Binding(new ActorServices(hands, bagHands, _purse), state);
        }

        /// <summary>Remove a live binding only. Does not discard the player's held state.</summary>
        public bool Unbind(string playerKey) => playerKey != null && _players.Remove(playerKey);

        /// <summary>End these session bindings. The supplied service owners handle their own teardown.</summary>
        public void Clear() => _players.Clear();

        public bool TryResolve(in InteractActor actor, out ActorServices services)
        {
            bool found = _players.TryGetValue(actor.PlayerKey, out Binding binding);
            services = binding.Interaction;
            return found;
        }

        public bool TryResolveState(in InteractActor actor, out ActorStateServices services)
        {
            bool found = _players.TryGetValue(actor.PlayerKey, out Binding binding);
            services = binding.State;
            return found;
        }

        private readonly struct Binding
        {
            public readonly ActorServices Interaction;
            public readonly ActorStateServices State;

            public Binding(ActorServices interaction, ActorStateServices state)
            {
                Interaction = interaction;
                State = state;
            }
        }
    }
}
