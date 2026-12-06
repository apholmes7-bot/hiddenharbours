namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>A carried thing that lies flat when it is set down on the ground</b>, facing the way the person who
    /// put it down was facing. Implemented by the Player lane's carriables (the tool, the bucket, the fuel
    /// can); called by the hands after a ground set-down, never after a thing is put into a rack or a holder.
    ///
    /// <para>The deck half needs nothing new: a deck already states the heading every frame through
    /// <see cref="IDeckSetDownItem.ShowDeckHeading"/>. Lifting the thing again (<see cref="ICarriable.OnLifted"/>)
    /// gives the held look back.</para>
    ///
    /// <para><b>Not saved.</b> A thing set down is session-local; the bearing is not kept across a load.</para>
    /// </summary>
    public interface ILaidFlatItem
    {
        /// <summary>Lie flat with the working end toward <paramref name="compassDegrees"/> (0 = N, clockwise),
        /// snapped to the nearest of the drawn bearings. An item with no laid picture keeps today's look.</summary>
        void LayFlat(float compassDegrees);
    }
}
