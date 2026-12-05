using System.Collections.Generic;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>The relationship web's save seam</b> (relationships slice 2, save v29). A separate, optional contract
    /// beside <see cref="IRelationshipService"/> so the read API (<c>Stage</c>, <c>Record</c>, <c>ApplyDay</c>)
    /// keeps its shape and a test fake of the service never has to learn the save. <see cref="RelationshipDays"/>
    /// asks <see cref="GameServices.Relationships"/> for it with an <c>is</c> check; a service without it is
    /// simply not saved.
    ///
    /// <para><b>Strengths only.</b> Events recorded since the last day's apply are not part of the seam: they
    /// are applied at the next midnight, so a game saved by sleeping (the clock crosses midnight before the
    /// wake writes) carries them, and one quit in the middle of a day loses that day's talk and gifts.</para>
    /// </summary>
    public interface IRelationshipPersistence
    {
        /// <summary>Every stored pair, in ordinal pair order (what the save writes).</summary>
        List<RelationshipPairState> Snapshot();

        /// <summary>Start again from the shipped seeds, then lay <paramref name="saved"/> over them: a saved
        /// pair keeps its saved strength, a seeded pair the save does not name (an older save, or a tie added
        /// by a later build) starts as seeded. Null or empty means everyone starts as seeded. Clears any
        /// queued events.</summary>
        void Restore(IEnumerable<RelationshipPairState> saved);
    }
}
