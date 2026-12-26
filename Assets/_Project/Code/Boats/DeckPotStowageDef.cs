using System;
using UnityEngine;

namespace HiddenHarbours.Boats
{
    /// <summary>What a reserved patch of deck is kept clear for.</summary>
    public enum PotStowageReserveKind
    {
        House = 0,
        Walkway = 1,
        HaulerStation = 2,
        BaitAndCrates = 3,
    }

    /// <summary>Which way the pots lie in their stacks.</summary>
    public enum PotStowageOrientation
    {
        /// <summary>Whichever of the two fits more stacks (along the hull on a tie).</summary>
        Best = 0,
        /// <summary>Pot length along the keel, D ends fore and aft.</summary>
        AlongHull = 1,
        /// <summary>Pot length across the beam, D ends to the rails.</summary>
        Athwartships = 2,
    }

    /// <summary>A patch of deck no stack may stand on, as an axis-aligned rectangle in hull-local metres.</summary>
    [Serializable]
    public sealed class PotStowageReserve
    {
        [Tooltip("What it is kept clear for.")]
        public PotStowageReserveKind Kind = PotStowageReserveKind.Walkway;

        [Tooltip("Hull-local metres (+x starboard, +y bow): the rectangle's low corner.")]
        public Vector2 Min;

        [Tooltip("Hull-local metres: the rectangle's high corner.")]
        public Vector2 Max;

        [Tooltip("Kept clear on the deck only (a lane on her sole): the washboard above it may still take stacks.")]
        public bool DeckOnly;
    }

    /// <summary>
    /// <b>Where one hull stows her pots</b>: which of her deck areas take stacks, and the patches of those areas
    /// kept clear (her house, the walkway from the house door to the hauler and aft, the hauler station where
    /// she works and a pot lands, the bait and crates at the transom). <see cref="DeckPotPacker"/> fills the rest
    /// with stacks, deterministically, off her own <see cref="BoatDeckDef"/> outline.
    ///
    /// <para>This replaces the single stack base per surface (<see cref="BoatDeckStackBase"/>, one column of
    /// five) with a deck full of columns. The reserves are read off each hull's gameplay sidecar (her house's
    /// aft end, her hauler anchor) by a fixed rule written on each asset's <see cref="ReserveRule"/>; tune them
    /// here.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Deck Pot Stowage", fileName = "DeckPotStowage")]
    public sealed class DeckPotStowageDef : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id, append-only: potstowage.snake_case (the deck's own name).")]
        public string Id = "";

        [Tooltip("The hull's deck: the outline the stacks are packed into.")]
        public BoatDeckDef Deck;

        [Tooltip("Where the reserves were read from, for the reader checking a number.")]
        public string SourceSidecar = "";

        [Tooltip("The rule the reserves were made by, in words.")]
        [TextArea] public string ReserveRule = "";

        [Header("Where stacks may stand")]
        [Tooltip("The deck areas (DeckArea.Id, Kind Deck) that take stacks. Her foredeck and house floor do not.")]
        public string[] AreaIds = { "cockpit" };

        [Tooltip("The inside of her bulwarks, hull-local metres, for a deck whose area is only where a person's " +
                 "middle may go: stacks are packed to this line instead of to that area's outline and holes. " +
                 "Empty: the deck area's own.")]
        public Vector2[] SoleOutlineMeters = Array.Empty<Vector2>();

        [Tooltip("The patches of those areas kept clear.")]
        public PotStowageReserve[] Reserves = Array.Empty<PotStowageReserve>();

        [Tooltip("The casings of her deck (BoatDeckDef.Casings ids) whose lid takes stacks, as high as the deck stacks beside " +
                 "them. Every casing is kept clear on the deck by itself. A lid stack is loaded last and taken first: an " +
                 "engine's lid must be free wherever the engine is ever opened.")]
        public string[] LidCasingIds = Array.Empty<string>();

        [Tooltip("Where she hauls and sets, hull-local metres: stacks nearest it are set first, so a deck is " +
                 "loaded from the far end and emptied from the near one.")]
        public Vector2 HaulerLocalMeters;

        [Tooltip("Which way the pots lie on her deck. Athwartships puts the round ends out to the rails, where the " +
                 "camera sees them when she lies side-on.")]
        public PotStowageOrientation Orientation = PotStowageOrientation.Athwartships;

        [Tooltip("The washboards (DeckArea.Id, Kind Washboard) that take stacks, up to the pot's washboard tier cap. " +
                 "A washboard is narrower than a pot is long, so these lie along the rail, their outer side flush " +
                 "with the rail's outer edge; a stack the deck's own stacks would run into is left out.")]
        public string[] WashboardAreaIds = { "washboard_port", "washboard_starboard" };

        [Tooltip("Clear space between neighbouring stacks and between a stack and the deck's edge, metres.")]
        [Min(0f)] public float ClearanceMeters = 0.04f;

        [Tooltip("Extra space a deck stack keeps from the edge of its area (the bulwarks, the transom, the house front), " +
                 "metres, so a stack five high stands inside the rail rather than on its line.")]
        [Min(0f)] public float EdgeInsetMeters = 0.06f;
    }
}
