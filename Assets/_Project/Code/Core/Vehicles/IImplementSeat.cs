namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>A drive seat that also works an implement</b> (forks now): the second socket beside
    /// <see cref="IDriveSeat.SetDriveInput"/>. Optional: the control mode asks <c>seat as IImplementSeat</c>
    /// and hands it <see cref="DriveDemand.Lift"/> each frame it drives; a seat without an implement simply
    /// does not implement this, so no machine without forks changes.
    /// FLAG lead-architect: additive Core contract (implement input).
    /// </summary>
    public interface IImplementSeat
    {
        /// <summary>The implement demand this frame, −1 (lower) … +1 (raise); 0 holds it where it is.</summary>
        void SetImplementInput(float lift);
    }
}
