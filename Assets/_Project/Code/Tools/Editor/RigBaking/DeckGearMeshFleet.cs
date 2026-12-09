using System;
using System.Collections.Generic;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// <b>The loose gear that stands on a working deck, baked as hull fittings</b>: the stowed catch crate
    /// and the lobster pot at the hauler, dry and wet.
    ///
    /// <para><b>Why they are meshes now.</b> Both were pictures laid over a mesh hull: the crate an
    /// eight-facing turntable sheet, the pot one front-on picture. A mesh hull turns continuously, so a
    /// sheet is up to half a step off her heading; its baked light is not her facet light; and the deck
    /// split publishes ONE depth per occupant, which cut the crate's near side away and left only its lid.
    /// As fittings they are drawn in the hull's own facet pass and depth buffer, so they turn with her,
    /// take her key light and ramps, and stand behind her bulwark pixel for pixel.</para>
    ///
    /// <para><b>Kept apart from <see cref="HullPropFleet.All"/></b> on purpose: that table is pinned by the
    /// fitting tests (unchanged bakes, material order) and is worn through <c>BoatVisualDef</c> slots.
    /// Deck gear is worn through the pot-day and trap Defs instead (<see cref="DeckGearMeshBaker"/>), so
    /// every row here has an empty <see cref="FleetProp.WornBy"/>.</para>
    /// </summary>
    public static class DeckGearMeshFleet
    {
        const string Rigs = "docs/art/rigs";
        public const string PropFolder = "Assets/_Project/Data/Boats/HullProps";

        /// <summary>The shared turntable the crate and trap rigs bind at load.</summary>
        public const string TurntableKey = "deckIsoSolid";

        public const string CrateKey = "deckCrate";
        public const string PotDryKey = "deckLobsterPotWood";
        public const string PotWetKey = "deckLobsterPotWoodWet";

        /// <summary>
        /// The pot boats' catch crate: <c>deckCrateRig.js</c> exports the whole mesh contract itself
        /// (<c>faces()</c>, <c>MATS</c>, the turntable's constants), so nothing is shimmed.
        /// </summary>
        public static readonly FleetProp Crate = new FleetProp(
            key: CrateKey,
            scriptPath: $"{Rigs}/deck-crate-kit/deckCrateRig.js",
            globalName: "DeckCrate",
            assetPath: $"{PropFolder}/DeckCratePropMesh.asset",
            propId: "hullprop.deck_crate",
            extraction: new RigPropExtraction
            {
                FaceBuilderCall = "faces()",
                PivotCall = "origin()",
                PrerequisiteRigKeys = new[] { TurntableKey },
            },
            wornBy: Array.Empty<(string, string)>(),
            label: "Deck crate (pot boats' stowed catch)");

        /// <summary>The rig the deck pot is drawn from: the wooden bow-top made to read at game zoom (members at
        /// least two pixels across, value-split lit and side oak, a dark inside). The deck-loop kit's
        /// <c>trapIsoRig.js</c> keeps drawing the trap pictures; its true-timber laths are under a pixel and
        /// merged on a mesh hull (the 2026-12-08 plates).</summary>
        public const string PotRigPath = Rigs + "/deck-crate-kit/deckPotRig.js";
        public const string PotGlobalName = "DeckPot";

        /// <summary>The deck pot, dry or wet; <c>deckPotRig.js</c> exports the whole mesh contract itself.</summary>
        static FleetProp Pot(bool wet) => new FleetProp(
            key: wet ? PotWetKey : PotDryKey,
            scriptPath: PotRigPath,
            globalName: PotGlobalName,
            assetPath: $"{PropFolder}/LobsterPotWood{(wet ? "Wet" : "")}PropMesh.asset",
            propId: wet ? "hullprop.lobster_pot_wood_wet" : "hullprop.lobster_pot_wood",
            extraction: new RigPropExtraction
            {
                FaceBuilderCall = $"faces({(wet ? "true" : "false")})",
                MaterialsCall = $"mats({(wet ? "true" : "false")})",
                PivotCall = "origin()",
                PrerequisiteRigKeys = new[] { TurntableKey },
            },
            wornBy: Array.Empty<(string, string)>(),
            label: wet ? "Lobster pot, wood, wet (at the hauler)" : "Lobster pot, wood (at the hauler)");

        public static readonly FleetProp PotDry = Pot(false);
        public static readonly FleetProp PotWet = Pot(true);

        public const string PotRiggingKey = "deckLobsterPotRigging";
        public const string PotFarTierKey = "deckLobsterPotFarTier";

        /// <summary>The pieces a STACK is merged from beside the pot itself: the top pot's coiled warp and buoy, and
        /// one tier of the far block. Both baked against the pot's own <c>mats(false)</c>, so their material ids are
        /// the pot's and a stack merges all three into one mesh with one ramp table.</summary>
        static FleetProp StackPiece(string key, string call, string asset, string id, string label) => new FleetProp(
            key: key,
            scriptPath: PotRigPath,
            globalName: PotGlobalName,
            assetPath: $"{PropFolder}/{asset}.asset",
            propId: id,
            extraction: new RigPropExtraction
            {
                FaceBuilderCall = call,
                MaterialsCall = "mats(false)",
                PivotCall = "origin()",
                PrerequisiteRigKeys = new[] { TurntableKey },
            },
            wornBy: Array.Empty<(string, string)>(),
            label: label);

        public static readonly FleetProp PotRigging = StackPiece(PotRiggingKey, "rigFaces()", "LobsterPotRiggingPropMesh",
            "hullprop.lobster_pot_rigging", "Lobster pot rigging (warp coil and buoy on a stack's top pot)");
        public static readonly FleetProp PotFarTier = StackPiece(PotFarTierKey, "lodFaces()", "LobsterPotFarTierPropMesh",
            "hullprop.lobster_pot_far_tier", "Lobster pot stack, far block (one tier)");

        /// <summary>Every row, in bake order.</summary>
        public static readonly IReadOnlyList<FleetProp> All = new[] { Crate, PotDry, PotWet, PotRigging, PotFarTier };
    }
}
