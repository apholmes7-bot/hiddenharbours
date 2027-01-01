using UnityEngine;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// Data definition for a DECK CATCH CONTAINER — the diegetic "how full am I?" read that sits on the
    /// boat's deck and visibly fills as the hold fills (owner canon: FILL-STATE SPRITES — you read
    /// roughly how full a tray/tote is by LOOKING at it; no HUD, no counter — the tray IS the readout).
    ///
    /// <para>The container LADDER is data (ADR 0003): small boats carry a fish TRAY
    /// (<c>container.fish_tray</c>); big hulls take the real-world North Atlantic blue fish TOTES in M2 —
    /// a bigger boat gets a bigger container by referencing a DIFFERENT one of these assets from its
    /// <see cref="BoatHullDef.DeckContainer"/>, never by code. This asset is the first rung; totes drop
    /// in later as new assets.</para>
    ///
    /// <para>Rendered by <see cref="DeckContainerPresenter"/>, a pure READ of the hold — it owns no
    /// state, gates nothing, and saves nothing.</para>
    ///
    /// <para><b>Lifted by hand.</b> The same container can also stand on the ground or a wharf and be picked up
    /// (<see cref="HandsNeeded"/>, <see cref="CarryCapacityUnits"/>, the standing pictures): the owner's ruling
    /// that a full fish tray, a tote of clams and a lobster crate need both hands. The carrying itself is the
    /// Player module's pail component reading these fields; nothing here knows about hands.</para>
    ///
    /// Create via Assets &gt; Create &gt; Hidden Harbours &gt; Deck Container, save in Data/Boats/Containers.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Deck Container", fileName = "DeckContainer")]
    public class DeckContainerDef : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id (append-only), e.g. \"container.fish_tray\" now, \"container.blue_tote\" in M2.")]
        public string Id = "container.fish_tray";

        [Tooltip("Player-facing name, e.g. \"Fish tray\". Flavor for future tooltips/merchant talk.")]
        public string DisplayName = "Fish tray";

        [Header("Ice & lid (M1 §7.3 — the portable cold chain; tunables here, rule 6)")]
        [Min(0f)]
        [Tooltip("In-game HOURS of full protection ONE unit of ice buys in this container, lid OFF. " +
                 "Protection is a DURATION, not a state (the sleep-skip guarantee rides on that): ice " +
                 "arrests rot completely until it runs out, then the catch is ambient again. Keep it " +
                 "short enough that ice extends a trip, never erases the clock (§7.3). PLACEHOLDER " +
                 "pacing — §7.4 (economy-sim) owns the real number.")]
        public float IceHoursPerUnit = 6f;

        [Min(1f)]
        [Tooltip("How much further the same ice stretches with the LID on (duration multiplier ≥ 1). " +
                 "The lid is the cheap one-off buy against ice's recurring cost — 2 = ice lasts twice " +
                 "as long under a lid. PLACEHOLDER pacing (§7.4).")]
        public float LidMeltFactor = 2f;

        [Min(0)]
        [Tooltip("Most ice units this container can usefully hold at once (caps banked protection so " +
                 "one big buy can't stop the clock for days). 0 = this container can't take ice at all.")]
        public int MaxIceUnits = 4;

        [Tooltip("The supply one unit of its ice is: a bag of it is poured in.")]
        public string IceSupplyId = "supply.ice";

        [Min(0f)]
        [Tooltip("Reach from the pictured container at which the deck interact verb can work its lid.")]
        public float LidReachMeters = 1.2f;

        [Header("Fill states (owner canon, 'important': the sprite VISIBLY changes with contents)")]
        [Tooltip("The painted fill states, ordered EMPTY first → BRIM-FULL last (any count ≥ 2). The " +
                 "presenter maps hold fullness onto them: the FIRST sprite is pinned to an empty hold, " +
                 "the LAST to a full hold, and the rest spread evenly across the partial range. Left " +
                 "EMPTY, the container draws NOTHING on deck until the painted art lands — the art " +
                 "drops in here with ZERO code change.")]
        public Sprite[] FillSprites;

        [Header("Lifted by hand (a full fish tray, a tote of clams, a lobster crate)")]
        [Min(0)]
        [Tooltip("How many hands it takes to lift this container off the ground: 0 = it is not lifted by hand " +
                 "(it stays where it is fitted), 1 = one hand, 2 = both hands, and only when both are free. " +
                 "The same for an empty one and a full one.")]
        public int HandsNeeded;

        [Min(0)]
        [Tooltip("How many catch units it holds when carried (one fish, one clam, one lobster each).")]
        public int CarryCapacityUnits;

        [Tooltip("Species ids (fish.*) this container takes when carried. Empty = it takes any catch, like the " +
                 "pail. The clam tote takes clams, mussels and oysters; the lobster crate lobster and crab.")]
        public string[] AcceptedSpeciesIds = System.Array.Empty<string>();

        [Min(0f)]
        [Tooltip("Weight of the empty container, kg.")]
        public float EmptyWeightKg;

        [Min(0f)]
        [Tooltip("Weight of the container full to Carry Capacity Units, kg.")]
        public float FullWeightKg;

        [Range(0f, 1f)]
        [Tooltip("Fraction of Carry Capacity Units at or above which the standing picture is the full one. " +
                 "Empty shows only when nothing is in it; anything between shows the part-full picture.")]
        public float FullAtOrAboveFraction = 0.75f;

        [Min(0f)]
        [Tooltip("How close (m) he must stand to lift it.")]
        public float CarryReachMeters = 1.5f;

        [Tooltip("The empty container standing, one picture per facing, clockwise from north: N, NE, E, SE, " +
                 "S, SW, W, NW (the set-piece frame order). Required for it to be liftable.")]
        public Sprite[] StandingEmptySprites;

        [Tooltip("Part full, same facings. Empty or a missing facing falls back to the empty picture.")]
        public Sprite[] StandingPartSprites;

        [Tooltip("Full, same facings. Empty or a missing facing falls back to the part-full, then the empty picture.")]
        public Sprite[] StandingFullSprites;

        [Header("Standing on her deck, with its lid (the ice box of a small boat)")]
        [Tooltip("Which way it stands on the deck of a hull that carries it, degrees clockwise from her bow (0 = across her).")]
        public float AboardBearingDegrees;

        [Tooltip("The pictures aboard, eight facings each, clockwise from north: shut, open and empty, the same on ice, then " +
                 "for every look few, half, full and brim, each dry and on ice, and last the lid leaning and the lid off. " +
                 "Written by Hidden Harbours > Art > Build the Ice Box Aboard. Empty = nothing is drawn aboard.")]
        public Sprite[] AboardSprites = System.Array.Empty<Sprite>();

        [Tooltip("What its catch looks like in it, in the order of the pictures. The look most of the catch has is shown; " +
                 "a species in no list has the first.")]
        public AboardLook[] AboardLooks = System.Array.Empty<AboardLook>();

        [Tooltip("For each facing: whether the lid leaning on the bow side is drawn over the box (true) or under it.")]
        public bool[] LidOverBox = System.Array.Empty<bool>();

        [Tooltip("Half its length and half its width on the deck (m). Nothing is set down in it.")]
        public Vector2 AboardHalfSizeMeters = new Vector2(0.4f, 0.25f);

        [Min(0f)]
        [Tooltip("How high the lid lies on it (m).")]
        public float LidHeightMeters = 0.2f;

        [Min(0f)]
        [Tooltip("How far from its middle the lid stands when it leans on it (m).")]
        public float LidLeansMeters = 0.33f;

        [Min(0f)]
        [Tooltip("How long the lid is on its way between the box and the deck beside it, once the hand has it (s).")]
        public float LidTravelSeconds = 0.24f;

        [Tooltip("Left hand grip, metres from the pivot (x across, y along the ground, z up), for a carrier " +
                 "standing at the +y side and facing it. For the two-hand carry pose when that art lands.")]
        public Vector3 GripLeftMeters;

        [Tooltip("Right hand grip, metres from the pivot, same frame as the left.")]
        public Vector3 GripRightMeters;

        /// <summary>Facings the standing pictures are drawn in.</summary>
        public const int StandingFacings = 8;

        /// <summary>True when it can be picked up: hands, a capacity and the empty standing pictures.</summary>
        public bool IsLiftable => HandsNeeded > 0 && CarryCapacityUnits > 0
                                  && StandingEmptySprites != null && StandingEmptySprites.Length == StandingFacings;

        /// <summary>The fills each look is drawn in: few, half, full, brim.</summary>
        public const int AboardFills = 4;

        /// <summary>How many pictures <see cref="AboardSprites"/> must have for its looks.</summary>
        public int AboardPictureCount => (3 + AboardLooks.Length * AboardFills * 2 + 2) * StandingFacings;

        /// <summary>True when it can be drawn on a deck, whatever is in it.</summary>
        public bool HasAboardPictures => AboardSprites != null && AboardLooks != null && AboardLooks.Length > 0
                                         && AboardSprites.Length == AboardPictureCount
                                         && LidOverBox != null && LidOverBox.Length == StandingFacings;

        /// <summary>The box shut.</summary>
        public Sprite AboardShut(int facing) => AboardSprites[Facing(facing)];

        /// <summary>The box open: <paramref name="fill"/> 0 = nothing in it, then few, half, full, brim.</summary>
        public Sprite AboardOpen(int fill, int look, bool ice, int facing)
        {
            int state = fill <= 0 ? 1 : 3 + (look * AboardFills + Mathf.Min(fill, AboardFills) - 1) * 2;
            return AboardSprites[(state + (ice ? 1 : 0)) * StandingFacings + Facing(facing)];
        }

        /// <summary>The lid leaning against its bow side.</summary>
        public Sprite LidLeaning(int facing) => AboardSprites[AboardSprites.Length - 2 * StandingFacings + Facing(facing)];

        /// <summary>The lid by itself, lying level.</summary>
        public Sprite LidOff(int facing) => AboardSprites[AboardSprites.Length - StandingFacings + Facing(facing)];

        private static int Facing(int facing) => ((facing % StandingFacings) + StandingFacings) % StandingFacings;

        /// <summary>Which look a species has in it.</summary>
        public int LookOf(string speciesId)
        {
            for (int i = 0; i < AboardLooks.Length; i++)
                if (System.Array.IndexOf(AboardLooks[i].SpeciesIds, speciesId) >= 0) return i;
            return 0;
        }

        /// <summary>True when it takes a catch of <paramref name="speciesId"/>: always with no list, else only the
        /// listed species (ordinal match on the stable id).</summary>
        public bool Accepts(string speciesId)
        {
            if (AcceptedSpeciesIds == null || AcceptedSpeciesIds.Length == 0) return true;
            if (string.IsNullOrEmpty(speciesId)) return false;
            for (int i = 0; i < AcceptedSpeciesIds.Length; i++)
                if (string.Equals(AcceptedSpeciesIds[i], speciesId, System.StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Its weight with <paramref name="units"/> catch units in it, between empty and full.</summary>
        public float WeightKgFor(int units)
            => CarryCapacityUnits <= 0 ? EmptyWeightKg
               : Mathf.Lerp(EmptyWeightKg, FullWeightKg, Mathf.Clamp01((float)units / CarryCapacityUnits));

        /// <summary>Which standing picture <paramref name="units"/> in it shows.</summary>
        public CarriedContainerFill FillFor(int units) => CarriedContainerFillMath.FillFor(units, CarryCapacityUnits, FullAtOrAboveFraction);

        /// <summary>
        /// The standing frame for a CARRIER facing <paramref name="carrierFacing"/> (0 = north, clockwise, the
        /// carried-item facing convention). The frames are drawn with the carrier on the container's north side
        /// facing south, so a carrier facing south sees frame 0 and every other heading turns with him: half a
        /// turn of facings apart.
        /// </summary>
        public static int FrameForCarrierFacing(int carrierFacing)
            => (((carrierFacing + StandingFacings / 2) % StandingFacings) + StandingFacings) % StandingFacings;

        /// <summary>The standing picture for a fill and a frame, falling back toward the empty picture; null
        /// only when the empty pictures are missing too.</summary>
        public Sprite StandingSpriteFor(CarriedContainerFill fill, int frame)
        {
            int f = ((frame % StandingFacings) + StandingFacings) % StandingFacings;
            Sprite pick = null;
            if (fill == CarriedContainerFill.Full) pick = At(StandingFullSprites, f);
            if (pick == null && fill != CarriedContainerFill.Empty) pick = At(StandingPartSprites, f);
            return pick != null ? pick : At(StandingEmptySprites, f);
        }

        private static Sprite At(Sprite[] sprites, int i) => sprites != null && i < sprites.Length ? sprites[i] : null;
    }

    /// <summary>One look of the catch in a container on deck, and the species that have it.</summary>
    [System.Serializable]
    public struct AboardLook
    {
        [Tooltip("The name the pictures were drawn under.")]
        public string Name;
        [Tooltip("Species ids (fish.*).")]
        public string[] SpeciesIds;
    }

    /// <summary>The three standing pictures of a container lifted by hand.</summary>
    public enum CarriedContainerFill
    {
        Empty = 0,
        Part = 1,
        Full = 2,
    }

    /// <summary>The fill rule as pure maths: allocation-free, read whenever the contents change.</summary>
    public static class CarriedContainerFillMath
    {
        /// <summary>Empty only when nothing is in it; full at or above <paramref name="fullAtOrAbove"/> of
        /// <paramref name="capacity"/> (and always when at capacity); part full between.</summary>
        public static CarriedContainerFill FillFor(int units, int capacity, float fullAtOrAbove)
        {
            if (units <= 0) return CarriedContainerFill.Empty;
            if (capacity <= 0 || units >= capacity) return CarriedContainerFill.Full;
            return (double)units / capacity >= fullAtOrAbove ? CarriedContainerFill.Full : CarriedContainerFill.Part;
        }
    }
}
