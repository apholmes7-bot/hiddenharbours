namespace HiddenHarbours.Fishing
{
    /// <summary>The three pictures a shellfish bed has, by how much of it is left.</summary>
    public enum PickingBedLookState
    {
        /// <summary>The bed as it grows when nobody has picked it.</summary>
        Full = 0,

        /// <summary>Clumps taken out.</summary>
        PartPicked = 1,

        /// <summary>Spat and litter only.</summary>
        Bare = 2,
    }

    /// <summary>
    /// <b>Which picture a bed shows</b>, as pure maths: a function of the stock left and the bed's two
    /// thresholds (data on <see cref="PickingBedDef"/>). The stock left is itself a pure function of the
    /// recorded picks and the game time (<see cref="PickingBedSession.RemainingAt"/>), so the picture is
    /// deterministic and regrows on the same clock the stock does.
    /// </summary>
    public static class PickingBedLook
    {
        /// <summary>
        /// Bare at or below <paramref name="bareAtOrBelow"/> of <paramref name="capacity"/>, full at or above
        /// <paramref name="fullAtOrAbove"/>, part picked between. Bare is asked first, so a bed with none left
        /// is always bare and thresholds set the wrong way round can never show a picked-out bed as full. A
        /// bed with no capacity reads full (nothing to pick, nothing taken).
        /// </summary>
        public static PickingBedLookState StateFor(int remaining, int capacity, float fullAtOrAbove,
            float bareAtOrBelow)
        {
            if (capacity <= 0) return PickingBedLookState.Full;
            if (remaining <= 0) return PickingBedLookState.Bare;
            if (remaining >= capacity) return PickingBedLookState.Full;
            double left = (double)remaining / capacity;
            if (left <= bareAtOrBelow) return PickingBedLookState.Bare;
            if (left >= fullAtOrAbove) return PickingBedLookState.Full;
            return PickingBedLookState.PartPicked;
        }
    }
}
