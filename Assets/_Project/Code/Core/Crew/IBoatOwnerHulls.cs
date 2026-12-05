namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Which hull a boat owner sails</b> (deckhand slice S2). A boat owner is named by the stable id
    /// of its <c>BoatOwnerDef</c> (<c>owner.&lt;snake_case&gt;</c>, e.g. <c>owner.arsenault_leo</c>); the
    /// Boats module knows the Def, Core knows only the two ids. <see cref="ICrewAboard"/> reads this to
    /// put a hand on a skipper's boat by the owner's id alone.
    ///
    /// <para>Boats registers one (<c>BoatVoyageCatalog</c>, through <c>BoatVoyageRegistration</c>) as
    /// each moored boat wakes. <b>Never null</b> on <see cref="GameServices.BoatOwnerHulls"/>: unregistered
    /// it reads <see cref="EmptyBoatOwnerHulls"/>, under which every owner is unknown.</para>
    /// FLAG lead-architect: new Core contract (crew).
    /// </summary>
    public interface IBoatOwnerHulls
    {
        /// <summary>The hull id (<c>boat.*</c>) this owner's boat is, or false for an unknown owner.</summary>
        bool TryGetHull(string ownerId, out string hullId);
    }

    /// <summary>No owners: every owner is unknown. What <see cref="GameServices.BoatOwnerHulls"/> reads
    /// until Boats registers its catalog.</summary>
    public sealed class EmptyBoatOwnerHulls : IBoatOwnerHulls
    {
        public static readonly EmptyBoatOwnerHulls Instance = new EmptyBoatOwnerHulls();

        public bool TryGetHull(string ownerId, out string hullId)
        {
            hullId = null;
            return false;
        }
    }
}
