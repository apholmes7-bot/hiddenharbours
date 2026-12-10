## What

The crates and the pot on the NPC lobster boats' decks looked like flat 2D sprites on the 3D mesh hulls. This branch makes them real hull meshes, baked from their rigs.

## Why each one looked flat

- **Deck crate.** It was an eight-facing sprite sheet (`DeckCrate.png`). The deck split publishes one depth per item and it used the crate's centre, so the hull marked the planking under the crate's near half as "in front" and the shader cut the crate's whole near side away. Only the lid was left: a tan rectangle with lines. On top of that it snapped to the nearest of 8 facings (up to 22.5 degrees off on a hull that turns smoothly), and its baked light was not the hull's facet light.
- **Lobster pot at the hauler.** `TrapDef.TrapSprite` (`PotWood.png`) is one front-on picture with a 1 px keyline. It was drawn at the plan-view rail point with the default sprite material: no facing, no deck height, no occlusion, no hull light.

## Change

- **Deck gear as hull fittings.** The crate and the pot become `HullPropMeshDef` fittings bolted to the mesh hull. They are drawn in her own facet pass and depth buffer, so they turn with her at every heading, use her key light and ramps, and use flat tones.
  - New `HullPropMeshDef.StandsOnDeck` flag. With it set, a fitting writes the hull's deck split, so it hides a figure behind it the same way her bulwark does.
- **Rigs.**
  - `deckCrateRig.js` now exports its mesh contract (`faces`, `MATS`, the turntable constants, `pivot`, `origin`, `footprint`). The sheet render is byte-identical: sha256 checked before and after in node.
  - `trapIsoRig.js` (the deck-loop kit's file) is left untouched. Its wooden bow-top build is reached through an in-memory `RigMeshSymbols.Reconstructions` entry. In node, those faces rendered through the turntable match `TrapIso.render('wood')` byte for byte, dry and wet.
- **Baking.** `DeckGearMeshFleet` and `DeckGearMeshBaker` (menu: Hidden Harbours > Art > Bake Deck Gear Meshes) bake `hullprop.deck_crate`, `hullprop.lobster_pot_wood` and `hullprop.lobster_pot_wood_wet`. The baker sets `FlatTones` and `StandsOnDeck`, then assigns the crate to every crate-stowing pot day and the pots to `trap.lobster`. The fleet is kept separate from `HullPropFleet.All`, so those pinned tests are unchanged.
- **Runtime.** On a mesh hull, `NpcPotDeck` attaches the meshes and the pictures stop drawing (`forceRenderingOff`, so `enabled` still says what is aboard). `NpcPotBoats` skips the pot picture while the mesh pot is shown.
  - Sprite hulls keep the pictures.
  - A picture crate on a mesh hull now publishes the corner of its footprint nearest the camera as its depth (`DeckFootprintMath`), not its centre.
- **Data.** The four crate-stowing pot days carry `DeckCrateFootprintMeters` (0.72 x 0.56, from the rig DIMS). New fields are append-only: `NpcPotDayDef.DeckCrateMesh`, `DeckCrateFootprintMeters`, `PotAboardYawDegrees`; `TrapDef.PotMesh`, `PotMeshWet`.
- **Tests.** `DeckGearMeshTests` covers the corner math, the fleet rows and ids, the crate rig contract, extraction of all three rows, the pot-day footprint against the rig, assigned meshes being flat-toned deck gear, and the renderer flag.

No save-format change. No scene edits.

## Second pot pass
- The deck pot is drawn from its own rig, `docs/art/rigs/deck-crate-kit/deckPotRig.js`: a 1.12 m wooden bow-top (the long end of the real 0.9 to 1.2 m range, about 36 x 19 px in plan) with three bows and seven laths, each member at least two pixels across, a near-black inside, and dark netting ends. The kit's `trapIsoRig.js` keeps drawing the trap pictures and is untouched; the in-memory reconstruction of it is gone.
- Value, not hue, carries the form. Sky-facing oak is drawn from a light bleached ramp and side-facing oak from a dark one, and the crate gets a light lid and dark sides the same way, so both stay lighter than the deck on top and darker on the sides under the sunset tint. Measured on the plates: crate lid luma about 148 by day and 165 at sunset against a deck of 80 to 83, sides 30 to 40. The crate picture sheet is re-baked from the same rig.
- The pot is landed on the starboard washboard, about 0.75 m aft of where she stands at the hauler (`NpcPotDayDef.PotRestAftOfHaulerMeters`). The rail's line and height come from each hull's own deck data (washboard polygons and their height planes), so there is no fixed lift. Measured: 1.15 m on her lobster boat against a hull rail top of 1.11 m, and 1.55 m on a Nine Mile Creek boat against 1.50 m.
- The plates add night and a Nine Mile Creek boat.

- Third pot pass: the pot is laid across the rail (`PotAboardYawDegrees` 0) with its outer end flush with the rail's outer edge, so at the side-on headings a D-shaped end with a dark netted funnel faces the camera. It sits 1.0 m aft of her stand. The bows have 18 segments, and the laths and bows are stepped in tone around the arc (crown light, shoulders mid, lower sides dark), so the half-round reads from tone alone.

## Not yet verified

Nothing here has been compiled or run in the editor. Steps left:

1. Open the project and let it compile. Run EditMode: `DeckGearMeshTests`, `DeckCrateArtTests`, `BoatFlatTonesTests`, `HullPropBakeUnchangedTests`, `PropMeshMaterialOrderTests`, `RigMeshVariantExtractionTests`.
2. Run Hidden Harbours > Art > Bake Deck Gear Meshes, or `-executeMethod HiddenHarbours.Tools.RigBaking.DeckGearMeshBaker.BakeFromCommandLine`. Commit the three new assets under `Assets/_Project/Data/Boats/HullProps/` and the reassigned pot days and `LobsterTrap.asset`.
3. Add one `DefIdentityAdditions/<guid>.json` per new `HullPropMeshDef`, using the guids Unity gave the baked assets.
4. Take plates of Monique Landry's boat at three headings, day and sunset. Check that the crates show their near side and turn with the hull, that the pot lies along the rail at the hauler, that the skipper is hidden behind gear nearer the camera, and that no keyline shows.

## Follow-ups (not in this PR)

- The player's pot (`PotDeckWorkController`) is still the front-on `TrapSprite`.
- `DeckSetDownHost` and `SternDeckGearPresenter` still publish their item's centre as its depth.
- The crate carried ashore and the `CarryLobsterCrate` sprites are still pictures. This is right for in-hand items off the hull.
- `PotMeshWet` is baked and assigned but not drawn yet (the NPC deck draws the dry pot at the hauler, as before).
