# Nine Mile Creek: the two wholesalers, three houses for sale, and their goods

Source art for three owner asks in Nine Mile Creek:
- The boat gear wholesaler (Loran, autopilots, boat electronics), separate from the boatyard.
- The fishing gear wholesaler (rope, twine, pots, floats, nets and oilskins, in bulk).
- Three modest houses for sale to the player, each with real rooms and with residents who move out.

The art is drawn the way the town's other buildings are. The kit's JS rigs are drawn through the fish plant kit's
rasteriser and light, under the bake sky every Nine Mile Creek sheet uses. Colour comes only from the kits' six-step
ramps. The result is flat stepped tones, one pixel size, and no dither or keyline.

This folder writes no scene, prefab, C# or Def. How the sprites go into the game is in `IMPORT-LIST.md`.

## Files

| File | What it is |
|---|---|
| `lib/kitBase.js` | Shared parts for the kit: ramps (copied from the set pieces, wharf and hall kits), textures, and the wall parts every piece uses. The window has a single pane and no cross; a house sash may carry a meeting rail. Also the door, a sign board tagged for lettering, the gooseneck lamp, the porch lamp, gable roofs, and cut walls. |
| `nmcWholesalers.js` | `boatGearWholesaler` (12 x 9 m) and `fishingGearWholesaler` (18 x 14 m). Each is drawn on its greybox shell's footprint, zones and door (`NmcBuildingShells` steps 22 and 23), with an exterior and a walk-in cutaway. |
| `nmcShopGoods.js` | The fixtures and goods not already in the sets: the trade counter with a till (both lengths), a demo case with a Loran-C and a sounder on it, boxed-electronics shelving, antenna and cable reels, rope coils, twine shelving, stacked pots, float bins, net bales, and an oilskin rack. Each shelf comes stocked and bare. |
| `nmcSaleHouses.js` | The three houses (exterior, furnished cutaway and bare cutaway), the FOR SALE sign on a post, and the move-out cartons. |
| `bake.cjs` | Writes everything below, with one sidecar per building and one for the props. `--assets` writes into the Assets folders with `.meta` files, and a re-bake keeps the GUIDs. |
| `contact_sheets.py` | The review sheets, at 1x and 4x, nearest neighbour, beside the community hall, the fish plant and a wharf shed from the repo. |
| `sprites/` | The baked source sprites (PNG in LFS) and the sidecars. |
| `review/` | The contact sheets the work was checked on. |

Run from the repository root (Node 18+ with built-ins only; the sheets need Pillow):

```bash
node docs/art/rigs/nmc-wholesale-homes-kit/bake.cjs
```

```bash
python3 docs/art/rigs/nmc-wholesale-homes-kit/contact_sheets.py
```

A full bake takes about 40 s.

## The pieces

| Piece | id | Look |
|---|---|---|
| Boat gear wholesaler | `structure.nmc_boat_gear_wholesaler` (proposed; the seller is `seller.nmc_boat_gear_wholesaler`) | A two-storey shed: slate-blue board and batten, white trim, and a charcoal standing-seam roof with a ridge running east to west. A radar array, VHF whips and a GPS dome sit on the ridge. A plain shop window, a glazed door and a white sliding loading door. The navy-framed sign "BOAT GEAR WHOLESALE" sits on the wall between the storeys, under two green gooseneck lamps. |
| Fishing gear wholesaler | `structure.nmc_fishing_gear_wholesaler` (proposed; the seller is `seller.nmc_fishing_gear_wholesaler`) | A red-oxide gable-front warehouse with a galvanised roof and a ridge running north to south. It has a roll-up loading door, a customer door under a canopy, buoys on a rail, and a loft door with a hoist beam. The sign "FISHING GEAR WHOLESALE" hangs under three gooseneck lamps. |
| Saltbox on Shore Lane | `structure.nmc_shore_lane_6` | The key scene's "fisherman's place (10 x 7.2 m)": the gable end faces the sea, with the tall side east and the long slope west. Silver cedar shakes, white trim, a red door, a grey roof and a centre chimney. A lean-to gear shed stands on the west end and a deck faces the sea. |
| Centre-gable house | `structure.nmc_sale_house_centre_gable` (proposed) | A storey-and-a-half with a centre gable and a pointed window in it. Butter clapboard, green trim and roof, and a door hood on brackets. A one-storey back-kitchen ell stands to the east. |
| Hip-roof bungalow | `structure.nmc_sale_house_bungalow` (proposed) | Long and low: sage clapboard, a red hip roof, and a single-pane picture window. The bedroom windows have shutters. A concrete stoop with an iron rail, a TV aerial on the chimney, and an oil tank. |
| FOR SALE sign | `prop.nmc_for_sale_sign` | A white post and arm with a hung white board and a red foot band. "FOR / SALE" is lettered in red. |
| Move-out cartons | `prop.nmc_moving_boxes` | Cartons, a rolled rug, a floor lamp and a kitchen chair, set by the door the day the residents leave. |

Every house has a kitchen and a bathroom. The furnished cutaway shows each room:
- **Kitchen:** counter and sink, range, fridge, table and chairs.
- **Bathroom:** tub, toilet and basin.
- **Living room.**
- **Bedrooms.**
- **The stair.**

The rooms, with their names and local rectangles, are in each house's sidecar (`rooms`).

## How the bake differs from the hall's and the plant's (`nmc-buildings-bake`)

- **Finer shadow lookups.** The occlusion map is 32 cells a metre and the sun map 64; the kit default is 12 and 24.
  The model is the kit's own, and only the shadow lookups are sampled finer. At 12 and 24, a gutter's occlusion
  breaks the roof above it into a dotted band, and small props get ragged sun specks.
- **Speck clean.** A lone pixel inside one face whose four neighbours, all of that face, agree on another colour takes
  their colour. A drawn line always has a neighbour of its own colour, so it survives. Each sidecar records how many
  pixels changed.
- **Indoor light.** Walk-ins and shop goods are lit as rooms, through CoastalPass's own `o.indoor` (sky fill, no sun
  through a roof that is lifted).
- **Lettering.** The bake paints the sign letters in the 5 x 7 capitals of `plaza-stores/nmcStores.js`. It paints
  only on the board's own pixels, in a colour the render already made: the sign frame's (or the FOR SALE band's)
  commonest colour.
- **Night overlays.** For each building, the bake renders the night sky twice: once lit (lit windows, and lamps aimed
  at the board they hang over) and once unlit. It keeps only the pixels that differ, coloured as lit. The overlay is
  the same size and pivot as the exterior, as `StoreFrontPiece.NightSprite` asks.
