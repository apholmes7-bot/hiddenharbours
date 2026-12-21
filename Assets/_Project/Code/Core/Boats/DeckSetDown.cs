using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// Why a carried thing was not set down on a deck. Each value is a cozy refusal (P5): the press was
    /// heard and the game says why; the words live with the carrier (<c>CarryMath.Message</c>).
    ///
    /// <para>Values are <b>append-only</b>.</para>
    /// </summary>
    public enum DeckSetDownRefusal
    {
        /// <summary>It went down.</summary>
        None = 0,
        /// <summary>This boat has no measured deck to set anything on (no deck data, no hull drawn).</summary>
        NoDeck,
        /// <summary>The nearest walkable deck is too far from his feet, or on another floor (he is in a
        /// cabin, on a ladder, on a washboard).</summary>
        OffTheDeck,
        /// <summary>The spot is in the helm's clearance: the wheel or the tiller needs its space.</summary>
        AtTheHelm,
        /// <summary>Another set-down thing already stands there.</summary>
        SpotTaken,
        /// <summary>The hull has no occupant position left to hide another thing behind her superstructure
        /// (or the sprite-hull cap is reached). Refused rather than drawn wrongly.</summary>
        DeckFull,
    }

    public interface IDeckLoadingHands : ICarrier
    {
        bool LoadOnto(IDeckSetDown deck, Vector3 spot);
        bool LiftFrom(ICarriable item);
    }

    /// <summary>
    /// <b>A carried thing that can be set down on a boat's deck</b> — the item half of the deck set-down
    /// seam. Implemented by the Player lane's carriables (the tool, the bucket, the fuel can); read by the
    /// Boats lane's deck host, which may not name a Player class (rule 4).
    ///
    /// <para>The deck host owns WHERE the thing is drawn (the drawn hull, rocked and heaved) and which
    /// occupant position hides it; the item owns what its own art does about that: stand its Y-sort down
    /// (the host writes the order), draw its sprite (not a held mesh), quiet its sun shadow, and turn its
    /// baked facing with the hull.</para>
    /// </summary>
    public interface IDeckSetDownItem : ICarriable
    {
        /// <summary>The sprite the deck host positions, sorts and occludes. Null = nothing to draw (the host
        /// still keeps the item in the hull frame).</summary>
        SpriteRenderer DeckRenderer { get; }

        /// <summary>Called once the host holds the item, with that host. The item stands its own Y-sort and
        /// shadow down and remembers the host so its interact position can be read in the hull frame.</summary>
        void OnSetDownOnDeck(IDeckSetDown deck);

        /// <summary>The compass heading (0 = N, clockwise) the thing faces in the world this frame — the
        /// hull's drawn heading plus the bearing it was set down at. Items with no directional art ignore it.</summary>
        void ShowDeckHeading(float compassDegrees);
    }

    /// <summary>
    /// <b>A boat deck that carried things can be set down on</b> — published by the Boats lane as a
    /// component on the boat's physics root, found by the Player lane with one <c>GetComponent</c>.
    ///
    /// <para><b>Positions are in the hull's own rig metres</b> (+X starboard, +Y bow, +Z up from the keel:
    /// the frame the deck polygons and the occupant positions speak), so a thing set down stays at its deck
    /// spot while the boat sails, turns, rocks and heaves. The host re-draws it every frame where the hull is
    /// DRAWN, claims one deck occupant position for it (<see cref="IDeckOccupantSlots"/>) so the wheelhouse
    /// hides it when the wheelhouse is in front, and parents it to the boat so it crosses regions with her.</para>
    ///
    /// <para><b>Saved</b> (save v30, <see cref="SaveData.DeckItems"/>): a thing with an authored id
    /// (<see cref="ISavedCarriable"/>) is back on its deck spot after a load. A thing set down ashore is still
    /// session-local.</para>
    /// </summary>
    public interface IDeckSetDown
    {
        /// <summary>How many things stand on this deck now.</summary>
        int Count { get; }

        /// <summary>True when <paramref name="thing"/> is standing on this deck.</summary>
        bool Holds(ICarriable thing);

        /// <summary>
        /// Where a thing set down by someone standing at <paramref name="feetRigLocal"/> would land, or why it
        /// cannot. Asks everything <see cref="TryPlace"/> asks, changes nothing.
        /// </summary>
        DeckSetDownRefusal CanPlace(Vector3 feetRigLocal, out Vector3 spotRigLocal);

        /// <summary>
        /// Set <paramref name="item"/> down at the deck spot nearest <paramref name="feetRigLocal"/>, facing
        /// <paramref name="bearingDegrees"/> off the bow. On success the item is the host's (re-parented to the
        /// boat, drawn by it). <paramref name="homeParent"/> is where it should go back to when lifted off the
        /// deck again (the region it came from), handed back by <see cref="TryTakeBack"/>.
        /// </summary>
        DeckSetDownRefusal TryPlace(IDeckSetDownItem item, Vector3 feetRigLocal, float bearingDegrees,
                                    Transform homeParent);

        /// <summary>Give the thing up (it is being lifted): its occupant position is released and its sprite
        /// handed back. False when this deck does not hold it.</summary>
        bool TryTakeBack(ICarriable thing, out Transform homeParent);

        /// <summary>The deck spot, in rig metres, of a thing on this deck.</summary>
        bool TryGetSpot(ICarriable thing, out Vector3 spotRigLocal);

        /// <summary>The thing's LEVEL point in world metres — the deck spot projected without the hull's rock
        /// and heave, which is the frame the deck walk stands the player's root in, so interact reach compares
        /// like with like.</summary>
        bool TryGetLevelPoint(ICarriable thing, out Vector2 world);
    }

    /// <summary>The tunables the deck set-down rule reads (rule 6), as one value so the pure rule and the
    /// host read the same numbers. Built from <see cref="GameConfig"/> by <see cref="From"/>.</summary>
    public readonly struct DeckSetDownTuning
    {
        public readonly float MaxShiftMeters;
        public readonly float FloorToleranceMeters;
        public readonly float HelmClearanceMeters;
        public readonly float SpacingMeters;
        public readonly int KeepFreeOccupantPositions;
        public readonly int MaxItemsWithoutOcclusion;

        public DeckSetDownTuning(float maxShift, float floorTolerance, float helmClearance, float spacing,
                                 int keepFree, int maxWithoutOcclusion)
        {
            MaxShiftMeters = Mathf.Max(0f, maxShift);
            FloorToleranceMeters = Mathf.Max(0f, floorTolerance);
            HelmClearanceMeters = Mathf.Max(0f, helmClearance);
            SpacingMeters = Mathf.Max(0f, spacing);
            KeepFreeOccupantPositions = Mathf.Max(0, keepFree);
            MaxItemsWithoutOcclusion = Mathf.Max(0, maxWithoutOcclusion);
        }

        /// <summary>The config's numbers, or the shipped defaults with no config wired.</summary>
        public static DeckSetDownTuning From(GameConfig config) => config != null
            ? new DeckSetDownTuning(config.DeckSetDownMaxShiftMeters, config.DeckSetDownFloorToleranceMeters,
                                    config.DeckSetDownHelmClearanceMeters, config.DeckSetDownSpacingMeters,
                                    config.DeckSetDownKeepFreeOccupantPositions,
                                    config.DeckSetDownMaxItemsWithoutOcclusion)
            : new DeckSetDownTuning(GameConfig.DefaultDeckSetDownMaxShiftMeters,
                                    GameConfig.DefaultDeckSetDownFloorToleranceMeters,
                                    GameConfig.DefaultDeckSetDownHelmClearanceMeters,
                                    GameConfig.DefaultDeckSetDownSpacingMeters,
                                    GameConfig.DefaultDeckSetDownKeepFreeOccupantPositions,
                                    GameConfig.DefaultDeckSetDownMaxItemsWithoutOcclusion);
    }

    /// <summary>
    /// <b>The deck set-down rule as pure maths</b> — scene-free and allocation-free, so every refusal is
    /// pinned headless. The host does the one thing this cannot (clamping onto the hull's deck polygons,
    /// which are Boats data) and hands the answer in.
    /// </summary>
    public static class DeckSetDownRule
    {
        /// <summary>
        /// Decide a set-down. <paramref name="clamped"/>/<paramref name="clampedZ"/> is the walkable deck point
        /// nearest the feet (washboards excluded) and its height; <paramref name="others"/> the deck spots
        /// already taken. <paramref name="slotCapacity"/>/<paramref name="slotsActive"/> are the hull's
        /// occupant positions: capacity 0 means a hull that hides nothing (a sprite hull), where the cap is
        /// <see cref="DeckSetDownTuning.MaxItemsWithoutOcclusion"/> things instead.
        ///
        /// <para>Order: no deck, off the deck, at the helm, spot taken, deck full — the first that applies
        /// names the thing the player can do something about.</para>
        /// </summary>
        public static DeckSetDownRefusal Check(bool hasDeck, Vector3 feet, Vector2 clamped, float clampedZ,
                                               bool hasHelm, Vector2 helm, IReadOnlyList<Vector3> others,
                                               int slotCapacity, int slotsActive, in DeckSetDownTuning tuning)
        {
            if (!hasDeck) return DeckSetDownRefusal.NoDeck;

            Vector2 feetPlan = new Vector2(feet.x, feet.y);
            if ((clamped - feetPlan).sqrMagnitude > tuning.MaxShiftMeters * tuning.MaxShiftMeters ||
                Mathf.Abs(clampedZ - feet.z) > tuning.FloorToleranceMeters)
                return DeckSetDownRefusal.OffTheDeck;

            if (hasHelm && (clamped - helm).sqrMagnitude < tuning.HelmClearanceMeters * tuning.HelmClearanceMeters)
                return DeckSetDownRefusal.AtTheHelm;

            int count = others != null ? others.Count : 0;
            float spacingSqr = tuning.SpacingMeters * tuning.SpacingMeters;
            for (int i = 0; i < count; i++)
            {
                Vector3 o = others[i];
                if ((new Vector2(o.x, o.y) - clamped).sqrMagnitude < spacingSqr &&
                    Mathf.Abs(o.z - clampedZ) <= tuning.FloorToleranceMeters)
                    return DeckSetDownRefusal.SpotTaken;
            }

            if (!HasRoom(slotCapacity, slotsActive, count, tuning)) return DeckSetDownRefusal.DeckFull;
            return DeckSetDownRefusal.None;
        }

        /// <summary>
        /// True when one more thing may stand on the deck. On a hull that hides (capacity &gt; 0) one more
        /// occupant position must be free AFTER keeping <see cref="DeckSetDownTuning.KeepFreeOccupantPositions"/>
        /// for people who come aboard later: a hand boarding beats a bucket. On a hull that hides nothing the
        /// sprite-hull cap applies.
        /// </summary>
        public static bool HasRoom(int slotCapacity, int slotsActive, int itemsOnDeck, in DeckSetDownTuning tuning)
        {
            if (slotCapacity <= 0) return itemsOnDeck < tuning.MaxItemsWithoutOcclusion;
            int free = slotCapacity - Mathf.Max(0, slotsActive);
            return free > tuning.KeepFreeOccupantPositions;
        }
    }
}
