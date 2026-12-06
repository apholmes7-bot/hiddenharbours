namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>A machine's own picture, as her working parts see it</b>: the seam a part of her that MOVES
    /// (pallet forks, a crane boom, a tipper bed) uses to pose the baked fitting that draws it, without
    /// naming the renderer or the driver that poses it (rule 4).
    ///
    /// <para><b>Travel in metres, not a door's openness.</b> A sliding fitting was baked as a path of
    /// rigid offsets over a pose fraction 0..1; a door's 0..1 is how far it is open, which is the
    /// right question for a door and the wrong one for a mast whose height is a number of metres off the
    /// machine's own sim. <see cref="SetFittingTravelMeters"/> takes metres along the fitting's own path
    /// and the body converts, so a caller never has to know how long the art drew the path. Setting it
    /// overrides the door path for that fitting until <see cref="ClearFittingTravel"/>.</para>
    ///
    /// <para>Visual only (rule 5), allocation-free, deterministic: the same metres give the same pose.</para>
    /// </summary>
    public interface IVehicleBodyPose
    {
        /// <summary>
        /// Pose the sliding fitting in <paramref name="slot"/> at <paramref name="metres"/> along its baked
        /// path (clamped to the path). False, and nothing changed, when she has no such slot or it does not
        /// slide.
        /// </summary>
        bool SetFittingTravelMeters(string slot, float metres);

        /// <summary>Hand the fitting in <paramref name="slot"/> back to its door path (0 for a part with
        /// no door). False when she has no such slot.</summary>
        bool ClearFittingTravel(string slot);

        /// <summary>How far the sliding fitting in <paramref name="slot"/> travels end to end, metres; 0
        /// when she has no such slot or it does not slide.</summary>
        float FittingTravelLengthMeters(string slot);

        /// <summary>Bumped every time the body is (re)wired, which forgets every travel set on it: a caller
        /// holding a pose re-sends it when this changes.</summary>
        int PoseVersion { get; }

        /// <summary>The order her whole picture sorts at among the decor band (ADR 0032).</summary>
        int SortingOrder { get; }

        /// <summary>The per-pixel occupant slots of her picture (<see cref="IDeckOccupantSlots"/>): what a
        /// thing she carries claims so the parts of her nearer the camera draw over it. Never null.</summary>
        IDeckOccupantSlots Occupants { get; }
    }
}
