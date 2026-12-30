namespace HiddenHarbours.Core
{
    /// <summary>
    /// A view of one player's catch destinations, condition and location. These references do not
    /// create, copy, save or transfer state. A session supplies independently owned personal services;
    /// their dependencies must also address that player, never the default solo save or globals.
    /// Null means that capability is unavailable, not permission to use another player's service.
    /// </summary>
    public readonly struct ActorStateServices
    {
        private readonly ICatchHands _catchHands;
        private readonly IHold _hold;
        private readonly INeedsService _needs;
        private readonly IBodyService _body;
        private readonly ICleanlinessService _cleanliness;
        private readonly IPlayerStrength _strength;
        private readonly IWorldWhereabouts _whereabouts;

        public ICatchHands CatchHands => Live(_catchHands);

        /// <summary>The actor's accessible catch hold. Binding does not move catch into it.</summary>
        public IHold Hold => Live(_hold);

        public INeedsService Needs => Live(_needs);
        public IBodyService Body => Live(_body);
        public ICleanlinessService Cleanliness => Live(_cleanliness);
        public IPlayerStrength Strength => Live(_strength);

        /// <summary>
        /// Read Player for this actor's current region and local pose on every action. Boat still
        /// names world state: two adapters over a shared dory must forward to the same boat owner.
        /// This view grants no travel, boat ownership, occupancy or restore authority.
        /// </summary>
        public IWorldWhereabouts Whereabouts => Live(_whereabouts);

        public ActorStateServices(ICatchHands catchHands, IHold hold, INeedsService needs,
            IBodyService body, ICleanlinessService cleanliness, IPlayerStrength strength,
            IWorldWhereabouts whereabouts)
        {
            _catchHands = catchHands;
            _hold = hold;
            _needs = needs;
            _body = body;
            _cleanliness = cleanliness;
            _strength = strength;
            _whereabouts = whereabouts;
        }

        // Like ActorServices, reject a Unity producer destroyed after the lookup as well.
        private static T Live<T>(T service) where T : class
            => service is UnityEngine.Object producer && producer == null ? null : service;
    }
}
