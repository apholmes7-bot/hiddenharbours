using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// A machine's forks took a load off the ground. Published by the Vehicles module after every check
    /// has passed; the load's contents went with it unchanged. Its own file beside the other additive
    /// signal files (<c>GameSignals.cs</c> is lead-architect's).
    /// </summary>
    public readonly struct LoadLifted
    {
        public readonly string LiftableId;
        /// <summary>The machine's <c>vehicle.*</c> id.</summary>
        public readonly string VehicleId;

        public LoadLifted(string liftableId, string vehicleId)
        {
            LiftableId = liftableId; VehicleId = vehicleId;
        }
    }

    /// <summary>
    /// A machine's forks set a load down on the ground at <see cref="Position"/>. Published by the Vehicles
    /// module after the room check passed. What a delivery, a store or a job listens for to learn that
    /// goods arrived somewhere (rule 4: it reads the load through <see cref="ILiftable"/> and
    /// <see cref="IGoodsLoad"/>, never the pallet class).
    /// </summary>
    public readonly struct LoadSetDown
    {
        public readonly string LiftableId;
        public readonly string VehicleId;
        public readonly Vector2 Position;

        public LoadSetDown(string liftableId, string vehicleId, Vector2 position)
        {
            LiftableId = liftableId; VehicleId = vehicleId; Position = position;
        }
    }

    /// <summary>
    /// A fork move was refused; nothing changed. Carries a code, not a sentence (the words are
    /// <see cref="ForkRefusalWords"/>). Published once per press of the lift control, not every frame.
    /// </summary>
    public readonly struct ForkRefused
    {
        public readonly string VehicleId;
        /// <summary>The load the refusal is about, or empty when there was none in reach.</summary>
        public readonly string LiftableId;
        public readonly ForkRefusal Reason;

        public ForkRefused(string vehicleId, string liftableId, ForkRefusal reason)
        {
            VehicleId = vehicleId; LiftableId = liftableId; Reason = reason;
        }
    }

    /// <summary>
    /// A load was set down inside a named drop spot (<see cref="SpotId"/>: a wharf head, a store door).
    /// Published by the spot after <see cref="LoadSetDown"/>; a consumer that pays for or stocks the goods
    /// subscribes to this. Nothing consumes it yet.
    /// </summary>
    public readonly struct LoadDelivered
    {
        public readonly string SpotId;
        public readonly string LiftableId;
        public readonly string VehicleId;

        public LoadDelivered(string spotId, string liftableId, string vehicleId)
        {
            SpotId = spotId; LiftableId = liftableId; VehicleId = vehicleId;
        }
    }
}
