# Import list: Nine Mile Creek wholesalers, houses for sale, goods

The source sprites are baked and checked in under `sprites/`. This branch edits no scene, prefab, C# or Def: import
and wiring are done locally (owner, 12-05), from the sprites and the notes below.

To import, run `node docs/art/rigs/nmc-wholesale-homes-kit/bake.cjs --assets` from the repository root. It writes each
sprite below into its Assets folder with a `.meta` file:
- sprite mode 2 (single sliced sprite);
- PPU 32;
- point filter;
- no compression;
- no mipmaps;
- the pivot from the sidecar.

A later re-bake keeps each `.meta` file's GUID and sprite id, so references survive. The sprites can also be copied
by hand with the same import settings (art bible section 9).

Every pivot is in px from the sprite's top-left. Unity's pivot is `(x / w, (h - y) / h)`, and the sidecars carry it as
`pivotUnity`.

## 1. Buildings: `Assets/_Project/Art/Sprites/Buildings/NineMileCreek/`

| Sprite | Size (px) | Pivot | Goes on |
|---|---|---|---|
| `NmcBoatGearWholesaler_exterior` | 413 x 414 | 206, 305 | the boat gear prefab's `Shell` |
| `NmcBoatGearWholesaler_night` | 413 x 414 | 206, 305 | a `Shell/Night` child, from sunset to sunrise while the shop is open (warm window glass only) |
| `NmcBoatGearWholesaler_cutaway` | 394 x 252 | 197, 148 | the prefab's `Interior` |
| `NmcFishingGearWholesaler_exterior` | 610 x 556 | 305, 375 | the fishing gear prefab's `Shell` |
| `NmcFishingGearWholesaler_night` | 610 x 556 | 305, 375 | `Shell/Night` while the shop is open (warm window glass only) |
| `NmcFishingGearWholesaler_cutaway` | 586 x 377 | 293, 222 | the prefab's `Interior` |
| `NmcHouse_ShoreLaneSaltbox_exterior` | 371 x 494 | 242, 317 | the saltbox's shell (`structure.nmc_shore_lane_6`) |
| `NmcHouse_ShoreLaneSaltbox_night` | 371 x 494 | 242, 317 | its night child, only while the house is lived in |
| `NmcHouse_ShoreLaneSaltbox_cutaway` | 353 x 262 | 234, 155 | its interior, furnished |
| `NmcHouse_ShoreLaneSaltbox_cutawayBare` | 353 x 252 | 234, 146 | its interior instead, if the rooms get fixture sprites |
| `NmcHouse_CentreGable_exterior` | 427 x 325 | 154, 230 | the centre-gable house's shell |
| `NmcHouse_CentreGable_night` | 427 x 325 | 154, 230 | its night child while lived in |
| `NmcHouse_CentreGable_cutaway` | 407 x 210 | 147, 134 | its interior, furnished |
| `NmcHouse_CentreGable_cutawayBare` | 407 x 193 | 147, 117 | its interior instead, if the rooms get fixture sprites |
| `NmcHouse_HipBungalow_exterior` | 422 x 343 | 197, 232 | the bungalow's shell |
| `NmcHouse_HipBungalow_night` | 422 x 343 | 197, 232 | its night child while lived in |
| `NmcHouse_HipBungalow_cutaway` | 376 x 215 | 188, 134 | its interior, furnished |
| `NmcHouse_HipBungalow_cutawayBare` | 376 x 200 | 188, 119 | its interior instead, if the rooms get fixture sprites |

Each building's sidecar (`<Name>.json`) holds:
- the sprite sizes and pivots;
- `sortPivotYOffsetUnits`: the south wall's foot, as the greybox sorts. The values are boat gear -2.893, fishing
  gear -4.5, saltbox -3.214, centre gable -2.25 and bungalow -2.41;
- the door in px and world;
- each night overlay's lit glass (pixels, panes, steps and the three warm colours);
- `lamps`: every lamp, for the game to light: id, light `kind` and `colour` (rounds 5 and 6: every lamp in this kit
  is `incandescent`, warm `#ffd59a`), `fixture` (gooseneck lamp over the sign, or porch lamp), local metres, px, world
  position for the two shells, and the light the bake checked it with;
- `era` and `eraNote` (round 7: signs and lamps follow the building's era): both wholesalers, the saltbox and the
  centre-gable house are `rustic`; the hip-roof bungalow is `mid` (a 1950s-60s house; a house, so no sign, and its porch
  lamp is incandescent). The bake refuses a rustic building with a lit sign or a lamp that is not incandescent or sodium;
- `litSigns: []`: neither wholesaler has a lit sign. Their boards are painted and lit from outside by the goosenecks
  (`lettering[].litSign: false`, `litBy`), so there is no glow sprite. This is the plain wholesaler sign of round 6;
  the two boards differ in design and colour (white with navy letters, and cream with dark red-brown letters);
- the lettering (text, board rectangle, ink);
- for the houses, the rooms with their local rectangles.

A sprite's pivot is the building's plan centre on the ground (the prefab root), so every sprite of one building sits
at local (0, 0).

## 2. Wiring the wholesalers onto their greybox prefabs

The prefabs are `Assets/_Project/Prefabs/Buildings/NineMileCreek/NmcBoatGearWholesaler.prefab` and
`NmcFishingGearWholesaler.prefab`. Wire them as `nmc-buildings-bake/README.md` wires the hall and the plant.

1. **`Shell`**
   - Set the sprite to `<Name>_exterior`, the colour to white, the position to (0, 0, 0) and the scale to (1, 1, 1).
   - Set `YSortSprite.SortPivotYOffset` from the sidecar.
   - Add `SpriteShadow`.
2. **`Shell/Night`** (new child)
   - A SpriteRenderer with `<Name>_night`, the same position, and a sorting order above the shell's.
   - Show it from sunset to sunrise, at the shared sky's hours (`WatchFaceState.NightAt`).
   - It is drawn above the night's darkness the way a lit pane is (the `StoreFrontPiece.NightSprite` convention).
   - It holds warm window glass only. Hide it while the shop is shut.
   - The gooseneck lamps are drawn in the day picture as hardware, unlit. Light each one in the game at its `lamps`
     entry in the sidecar, in its `colour` (incandescent, warm); no lamp light or sign light is painted into any sprite.
     The board is lit only by those lamps: it has no glow sprite.
3. **`Interior`**
   - Set the sprite to `<Name>_cutaway`, the colour to white, the position to (0, 0, 0) and the scale to (1, 1, 1).
   - Turn off the `Zone_*` tints.
   - The cutaway draws floors, cut walls, partitions and the back-of-house stock: the stock room shelving (boat gear),
     and the pallet racking and floor pallets (fishing gear). Turn off the greybox blocks it replaces: `StockShelving`
     and `StockPallet` (boat gear), and `PalletRackWest`, `PalletRackNorth` and `FloorPallets` (fishing gear).
4. **Replace the shop-floor blocks with the fixture sprites** in section 4, one per block, at the block's centre on the
   ground. Keep the blocks' colliders, or give each fixture its own.
5. **Leave alone:**
   - footprint, colliders, door and zones (the art was drawn from the shell's numbers);
   - the staff microwave, toilet and sink, which `RoomFixturePlan` places from the existing appliance art.

The doors the art draws:

| | Boat gear | Fishing gear |
|---|---|---|
| Centre (world) | (-148.4, 235.9) | (-301, 125) |
| Shop door | the glazed navy door with a step, in the south wall at shell x 0: the opening at world (-148.4, 231.4), in line with the shell's door point (-148.4, 233.0) inside it | the green glazed door under the canopy, in the south wall at shell x +2: the opening at world (-299, 118), in line with the shell's door point (-299, 120.5) |
| Loading door | south wall, shell x -5.15..-1.35 (local x 1.35..5.15): a white sliding door, drawn shut | south wall, shell x -6.4..-2.0: a galvanised roll-up, drawn shut |
| Sign | "BOAT GEAR WHOLESALE", 5.8 m board, two gooseneck lamps | "FISHING GEAR WHOLESALE", 7.4 m board, three gooseneck lamps |

The sign text is the SellerDef's DisplayName in capitals, as built today. If the DisplayName changes, re-bake with the
piece's `o.text`.

## 3. The houses

`HomeDef.BuildingKey` points at a structure. Only the saltbox has one today:

| House | Structure | HomeDef today | Note |
|---|---|---|---|
| Saltbox | `structure.nmc_shore_lane_6` | `home.nmc_shore_lane_saltbox` (5000) | A match. The key scene's spec is drawn as written. The lane door is on the north wall (hidden at dir 4); the deck door faces the camera. |
| Centre gable | `structure.nmc_sale_house_centre_gable` (new id, no Def yet) | none yet: an **added** listing | Owner, 12-05: an added listing, not a replacement for the waterfront house or the south-shore estate. Its price and its residents are not decided, so they are left out. |
| Bungalow | `structure.nmc_sale_house_bungalow` (new id, no Def yet) | none yet: an **added** listing | as above |

For each house:
1. Make a shell prefab: its `Shell` gets the exterior, a `Shell/Night` child gets the night overlay, and its
   `Interior` gets the cutaway.
2. Its footprint is the main body: saltbox 7.2 x 10 m, centre gable 9 x 7 m, bungalow 11.5 x 7.5 m. Add the saltbox's
   lean-to (3.6 x 5.2 m, west end) and deck (7.2 x 2.8 m, south), and the centre gable's ell (3.5 x 4 m, east,
   set back 3 m).
3. Show the night overlay only while the house is lived in. A house for sale is vacant, so its windows are dark and
   its porch lamp is off. The porch lamp is in the sidecar's `lamps`, for the game to light while the house is lived in.
4. **Furnished or bare.**
   - `_cutaway` has the furniture baked in.
   - If the rooms are to be furnished with the project's own fixture sprites (`RoomFixturePlan`, `Fixture_*.png`),
     use `_cutawayBare` instead, so nothing is drawn twice.
   - The sidecar's `rooms` give each room's local rectangle and kind (kitchen, bath, bedroom, living, hall, mudroom,
     utility, shed).

## 4. Shop fixtures and goods

Goods go to `Assets/_Project/Art/Sprites/Buildings/Shops/ShelfGoods/` and fixtures to `.../Shops/Fixtures/`.

Every pivot is the piece's ground centre, as the fixture contract asks (`shopFixtures.contract.json`: a bottom-centre
pivot sinks a piece under the 3/4 camera). All are lit as they stand indoors.

| Sprite | Size | Pivot | Folder | Footprint (m) | Stands in for (greybox block) |
|---|---|---|---|---|---|
| `NmcShop_TradeCounterBoatGear` | 93 x 51 | 46, 43 | Fixtures | 2.66 x 0.62 | boat gear `TradeCounter` (shell x 1.8..4.4, y -0.9..-0.4); the till is at its east end |
| `NmcShop_DemoCaseLoranSounder` | 110 x 55 | 55, 45 | Fixtures | 3.2 x 0.5 | boat gear `ElectronicsCase` (x -4.2..-1.0); a demo Loran-C and a depth sounder, switched on |
| `NmcShelf_Electronics` | 65 x 73 | 32, 65 | ShelfGoods | 1.8 x 0.45 | boat gear `WallShelfWest` and `ShelfGondola` (stocked) |
| `NmcShelf_ElectronicsEmpty` | 65 x 66 | 32, 57 | ShelfGoods | 1.8 x 0.45 | the same, sold out (the empty cover) |
| `NmcShop_AntennaCableReels` | 78 x 73 | 47, 62 | Fixtures | 1.7 x 0.7 | a floor display on the boat gear shop floor (no block today) |
| `NmcShop_TradeCounterFishingGear` | 153 x 54 | 76, 46 | Fixtures | 4.56 x 0.62 | fishing gear `TradeCounter` (x 3.0..7.5, y -3.0..-2.4); till and platform scale |
| `NmcShop_RopeCoils` | 46 x 50 | 23, 34 | ShelfGoods | 1.2 x 1.2 | fishing gear `RopeCoils` |
| `NmcShelf_Twine` | 65 x 64 | 32, 56 | ShelfGoods | 1.8 x 0.45 | fishing gear `WallShelfEast` and `TackleGondola` (stocked) |
| `NmcShelf_TwineEmpty` | 65 x 62 | 32, 53 | ShelfGoods | 1.8 x 0.45 | the same, sold out |
| `NmcShop_PotStack` | 70 x 60 | 35, 46 | ShelfGoods | 2 x 2 | fishing gear `PotStack` |
| `NmcShop_FloatBins` | 70 x 40 | 35, 28 | ShelfGoods | 2 x 0.9 | the bulk display (no block today) |
| `NmcShop_NetBales` | 59 x 61 | 29, 43 | ShelfGoods | 1.6 x 1.4 | fishing gear `NetBales` |
| `NmcShop_OilskinRack` | 66 x 54 | 33, 45 | ShelfGoods | 1.7 x 0.6 | the trade floor (no block today) |

**Shelves to the back walls (owner, 12-05).** At dir 4 a shelf against an east or west wall shows only its end. The
shelves are drawn open to the camera, so their goods read only against a north wall or partition, facing the door. The
owner ruled that the shelves may move to the back walls. Suggested slots, in shell metres (x east, y north from the
centre):
- **Boat gear `WallShelfWest`** (now x -5.7..-5.2, y -3.6..0.9, on the west wall): against the shop side of
  `BackWallWest`, at x -5.95..-4.25, y 0.5..1.0. This is the stretch of back wall west of the `ElectronicsCase`
  (x -4.2..-1.0), which already stands there facing the door.
- **Fishing gear `WallShelfEast`** (now x 8.2..8.7, y -6.4..-1.0, on the east wall): against the trade floor side of
  `BackWallEast`, at x 7.15..8.95 and 5.35..7.15 (two 1.8 m units), y -1.15..-0.7. That is behind the counter, so the seller
  hands the goods over the counter. Alternatively, put them against `BackWallWest` west of the doorway (x -1.0..1.3),
  where customers reach them.
- The gondolas (`ShelfGondola`, `TackleGondola`) run north to south. Turn them to run east to west so their long faces
  meet the camera.

These are suggestions; the layout is placed locally.

Per slot (`docs/design/shop-at-the-shelf.md`): the stocked sprite is the goods, and the `Empty` sprite is the empty
cover. Pieces with no empty variant (pots, bales, coils, bins, rack) are bulk stock that shrinks or vanishes rather
than going bare.

## 5. Props: `Assets/_Project/Art/Sprites/Buildings/NineMileCreek/`

| Sprite | Size | Pivot | Note |
|---|---|---|---|
| `NmcProp_ForSaleSign` | 46 x 60 | 6, 55 | the post's foot; the board hangs east of it. Stand it at the gate of a house on the market, and take it away when sold. |
| `NmcProp_MovingBoxes` | 70 x 59 | 34, 46 | by the door the day the residents move out |

Both are in `NmcWholesaleHomesProps.json`, with every shop piece's id, options, footprint and note.

## 6. What the art cannot do on its own (for other lanes)

- **Residents.** Not decided (owner, 12-05), so none are set. All three NMC listings have `ResidentNpcIds: []` and `ResidentMove: 0`. Who lives there and when they
  leave is world-content and economy-sim data. The art gives the move-out cartons, and a night overlay to switch off
  once the house is vacant.
- **Defs.** The ids above are stable (`fixture.nmc_*`, `prop.nmc_*`, `structure.nmc_*`). Only `structure.nmc_shore_lane_6` exists in data today; the wholesalers are known by their seller ids, and the other structure ids are proposed here. SetPieceDef and BuildingDef
  assets for them are made at import, when the sprites have GUIDs.
- **Seller keepers and offers.** These are unchanged by this work (`docs/economy/nmc-wholesalers-stock.md`).
