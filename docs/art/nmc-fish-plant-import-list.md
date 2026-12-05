# Nine Mile Creek fish plant: art import list

This is for the team with the editor. It covers the plant's exterior, cutaway and lamp anchors, and the set pieces still
drawn as greybox: the court and dock pieces and the interior working pieces. This change delivers the source art (the
rigs), what Node can bake from it, and this list. **Nothing here has been imported, sliced, wired or seen in the game.**
It was made without Unity, without a GPU and without a C# toolchain. No EditMode or PlayMode test, content validation,
editor bake or slicer has run against it. The checks that did run are listed at the end.

Rules this follows: one perspective (¾, camera dir 4, 32 px = 1 m), no mixels, flat stepped tones, no dither, no keyline.
The palette is the set pieces kit's ramps. The south sign is lettered with the business name; the other boards bake blank. Signs sit on the building, lit by gooseneck lamps. Content is data:
one piece, one id, one gameplay sidecar.

## What changed

| Path | What it is |
|---|---|
| `docs/art/rigs/nmc-fish-plant-kit/nmcFishPlant.js` | The plant kit, now **1.1.0** (was 1.0.0). Additions only: gooseneck lamps on the south board (3) and on the east gable board (2), a small backlit box sign on the public door's porch roof with its glow (round 10), rubber dock seals on the intake bays, leveller pits in the cut, dock levellers on the apron (`plantDock` option `levellers`, default on), flat light in the kit's own render (the shared light's `flatLight`, for this kit's pieces only), then despeckle (one- and two-pixel specks, and one-pixel teeth off an edge, which read as a dotted line). The sign frames are light painted trim and the goosenecks galvanised: no dark border round a board (owner ruling 12-05). Also a guard so a piece option named `lights` is never read as the lamp list. No id, export or anchor was removed or renamed. |
| `docs/art/rigs/nmc-fish-plant-kit/nmcFishPlantFitOut.js` | **New** companion kit (`NmcFishPlantFitOut` 1.1.0). It has 21 pieces: 14 in 1.0.0, and 7 in 1.1.0 for the shell blocks 1.0.0 left greybox (round 11). They are drawn through the plant kit's rasteriser, camera and ramps. Loaded after the plant kit, it installs itself. |
| `docs/art/rigs/nmc-fish-plant-kit/gameplay/*.gameplay.json` | One sidecar a piece: the plant's 8 (re-pinned to the 1.1.0 rig) and the fit-out's 21 (new; they also carry the fit-out kit's hash). |
| `docs/art/rigs/nmc-fish-plant-kit/sources.json` | Load order and LF hashes, now including the fit-out kit. |
| `docs/art/rigs/nmc-fish-plant-kit/checks/check-kit.cjs` | The intake check, now for 1.1.0 and the 21 fit-out pieces. |
| `docs/art/rigs/nmc-fish-plant-kit/checks/write-sidecars.cjs` | Writes all 29 sidecars and `sources.json`. |
| `docs/art/rigs/nmc-fish-plant-kit/checks/write-today.cjs` | **New.** Writes the bake options file for the editor's set-piece baker (below). |
| `docs/art/rigs/nmc-fish-plant-kit/checks/render-fitout-review.cjs` | **New.** Writes review boards to `Evidence~/nmc-fish-plant-fitout`: the cutaway with every piece on its block, the pieces at 1x and 4x. (1.0.0 projected with the wrong argument and placed no piece on the fitted board; fixed in round 11.) Never commit the output. |
| `docs/art/rigs/nmc-buildings-bake/bake.cjs` | The building bake. The plant's sprites come out of the kit's render lit flat and despeckled, with the lamp kinds, colours and era, plus the lit sign's glow sprite and data, and the sidecar records how many pixels that changed. The community hall's bake is byte-identical. |
| `Assets/_Project/Art/Sprites/Buildings/NineMileCreek/NmcFishPlant_exterior.png`, `_cutaway.png` | Re-baked at 1.1.0. Same size, pivot, GUID and sprite id as before. |
| `Assets/_Project/Art/Sprites/Buildings/NineMileCreek/NmcFishPlant_exterior_signglow.png` (+ `.meta`) | **New.** The lit sign's glow sprite: same size, rect and pivot as the exterior, transparent except the backlit box's face and letters (section 1e). |
| `Assets/_Project/Art/Sprites/Buildings/NineMileCreek/NmcFishPlant.json` | The building sidecar: adds the five sign-lamp anchors, the despeckle counts, and the lit sign's data and glow sprite (`sprites.exterior.signs`, `signGlow`). |
| `Assets/_Project/Art/Sprites/NineMileCreek/FishPlant/nmcFishPlant.today.json` (+ folder and file `.meta`) | **New.** The set pieces' bake options: 28 pieces and 9 variants. No sheet is baked yet. |

All PNGs are Git LFS (`*.png` in `.gitattributes`). Import settings: PPU 32, point filter, no compression, no mipmaps.
This change adds one new building sprite, the lit sign's glow (`NmcFishPlant_exterior_signglow`, with a fresh `.meta`).
The two re-baked ones keep their `.meta` files.

## 1. The building

### 1a. Exterior and cutaway

Follow `docs/art/rigs/nmc-buildings-bake/README.md` ("Mapping onto PR 1276's shells"). Sizes and pivots have not changed:

- **`Shell`**: set the sprite to `NmcFishPlant_exterior`, colour white, position (0, 0, 0), scale (1, 1, 1).
  - Set `YSortSprite.SortPivotYOffset` to -9.000.
  - Add `SpriteShadow`.
- **`Interior`**: set the sprite to `NmcFishPlant_cutaway`, colour white, position (0, 0, 0), scale (1, 1, 1).
  - Keep `InteriorCatalog.RoomSortingOrder`.
  - Turn the `Zone_*` tint renderers off.

What 1.1.0 changes in these pictures:

- **The south board** (`words.nmc_fish_plant`) carries three gooseneck lamps on its top rail. They arch up off the frame
  and look down at the board, which is lettered NORTH SHORE PACKERS (see 1d).
- **The east gable board** carries two gooseneck lamps. They are edge-on at dir 4.
- **A small backlit box** stands on the front edge of the public door's porch roof, under the painted board. It reads
  NORTH SHORE / PACKERS in red on its cream face. It is the plant's one lit sign (section 1e).
- **The intake bays** have rubber dock seals. The cut shows each intake bay's leveller pit.
- **The whole plant lights flat.** The kit's own pieces (plant and fit-out) turn on the shared light's flat mode
  (`flatLight`): each face takes one smoothed sun and sky tone, so a wall reads as flat stepped bands like its
  neighbours on the wharf. Pieces from other kits are untouched; the kit passes `flat: false` to turn it off.
- **The whole plant is despeckled.** After the flat light, lone pixels and pairs a band off their ring are repainted
  (359 on the exterior, 85 on the cutaway). This applies the owner's no-dither ruling. Silhouettes are never touched.
  The only single pixels left on the exterior are the diagonal strokes of the lettering; the cutaway has none.

### 1b. Night: window glass only

There is no night picture in this change. The owner's ruling (12-05): a night picture carries warm window glass in two or
three flat steps and nothing else. Lamps, sign lighting and light pools on the ground are not painted; the game lights
each lamp. The plant's window glass at night comes from the shared warm-glass pass, a separate change that adds
`NmcFishPlant_exterior_glow`. An earlier version of this change baked its own night picture; it duplicated that pass and
painted lamp pools, so it was removed.

The plant's windows did not move in 1.1.0 (the additions are lamps, seals and levellers), so the glow sprite should still
sit on the re-baked exterior. **Check it does,** at night, once both changes are in.

### 1c. The lamps (in-game light and shadows)

No lamp light is painted into the art. Each lamp's light, its pool on the ground and the shadows of people, trucks and
props come from `SceneLight`s, through `LampShadowSystem`. Every lamp's position is recorded in the gameplay sidecar
(`fishPlant.gameplay.json`, `anchors.lights`: local metres and the drawn pixel) and in the building sidecar
(`NmcFishPlant.json`, `sprites.exterior.lightsPx`).

- Put one light at each anchor below, as a child of the plant root.
- Positions are in units from the root, computed from the kit's anchors at dir 4. **Drawn** is where the lamp head
  draws. **Ground** is the point under it, where the pool belongs. Height is in metres.
- The preset column is a suggestion from `LightPresets.Kind`. Tune the radius in the preset, not here.
- **Lamp, colour and era** (owner rulings 12-05): each lamp's kind and the hex colour for its light, also in the
  sidecars (`anchors.lights[].lamp`, `.colour`, `.era`). The plant is a mid-century fish plant (`"era": "mid"`), so its
  lamps are the two kinds of that time: the three dock lamps under the canopy are fluorescent (green-white, `#e4f5e1`),
  every other lamp is high-pressure sodium (orange, `#ff9330`). The two set pieces carry theirs too: the gate lamp
  (`light.gate`) and the yard light (`light.yard`) are both high-pressure sodium, era mid. The words entries carry the
  same era (`anchors.words[].era`, `sprites.exterior.words[].era`).
- The south board is a painted board under its goosenecks, not lit, so it has no glow. The plant's lit sign is the small
  backlit box on the porch roof (section 1e).

| Anchor | Kind | Drawn (x, y) | Ground (x, y) | Height | Preset | Lamp | Colour |
|---|---|---|---|---|---|---|---|
| `light.public_door` | door lamp | 20.00, -7.22 | 20.00, -9.08 | 2.42 | HungLantern | high-pressure sodium | `#ff9330` |
| `light.staff_door` | door lamp | -9.00, -7.22 | -9.00, -9.08 | 2.42 | HungLantern | high-pressure sodium | `#ff9330` |
| `light.service_door` | door lamp | -19.00, -7.15 | -19.00, -9.08 | 2.52 | HungLantern | high-pressure sodium | `#ff9330` |
| `light.intake1` | dock lamp, under the canopy | 24.15, 2.96 | 24.15, 0.00 | 3.86 | Worklight | fluorescent | `#e4f5e1` |
| `light.intake2` | dock lamp, under the canopy | 24.15, 8.10 | 24.15, 5.14 | 3.86 | Worklight | fluorescent | `#e4f5e1` |
| `light.outbound` | dock lamp, under the canopy | 24.15, 10.67 | 24.15, 7.71 | 3.86 | Worklight | fluorescent | `#e4f5e1` |
| `light.gable_flood` | court floodlight at the east peak | 24.15, 7.31 | 24.15, 1.93 | 7.03 | Floodlight | high-pressure sodium | `#ff9330` |
| `light.sign_1` | gooseneck, south board | 17.10, -6.22 | 17.10, -9.60 | 4.42 | Lightpost (small) | high-pressure sodium | `#ff9330` |
| `light.sign_2` | gooseneck, south board | 19.90, -6.22 | 19.90, -9.60 | 4.42 | Lightpost (small) | high-pressure sodium | `#ff9330` |
| `light.sign_3` | gooseneck, south board | 22.70, -6.22 | 22.70, -9.60 | 4.42 | Lightpost (small) | high-pressure sodium | `#ff9330` |
| `light.gable_sign_1` | gooseneck, east gable board | 24.41, 8.79 | 24.41, 3.28 | 7.20 | Lightpost (small) | high-pressure sodium | `#ff9330` |
| `light.gable_sign_2` | gooseneck, east gable board | 24.41, 6.09 | 24.41, 0.58 | 7.20 | Lightpost (small) | high-pressure sodium | `#ff9330` |

### 1d. The words

The business is **North Shore Packers** (owner ruling 12-05):

- `words.nmc_fish_plant`, the south board, is lettered NORTH SHORE PACKERS in the exterior picture. It uses the fuel stop
  rig's 5 x 7 sign font, one font pixel to one screen pixel, 113 x 7 px, navy on the board's one flat tone. The lettering
  goes in after the pixel pass and only where the board's own face shows, so the gooseneck lamps stay in front of it.
- `words.nmc_fish_plant_box`, the backlit box on the porch roof, is lettered on two lines, NORTH SHORE / PACKERS, in the
  same font (65 x 16 px), red `#894130` on the box's cream face. Its sidecar entry carries `lines` and `sign`.
- `words.nmc_fish_plant_gable`, the east gable board, carries the name in data. It is edge-on at dir 4, so the picture
  cannot letter it.
- `words.nmc_fish_plant_notice`, the delivery hours board by the door, stays blank for the game.
- `words.nmc_fish_plant_gate`, on the gate set piece, stays blank.

Their text and corners in pixels are in the sidecar (`sprites.exterior.words`); where the letters sit is in
`sprites.exterior.lettered`.

### 1e. The lit sign: a small backlit box (owner ruling 12-05, round 10)

The plant is mid era (a 1950s to 1970s fish plant), so it gets one modest lit sign and no neon: a small backlit box with
fluorescent tubes behind a cream plastic face, 2.3 x 0.76 m, on the front edge of the public door's porch roof. By day it
is drawn in the exterior like any board. At night the game shows its glow sprite and casts its light.

- **Glow sprite:** `NmcFishPlant_exterior_signglow.png`, 1653 x 788, pivot (785, 471): the same size, rect and pivot as
  `NmcFishPlant_exterior`. It is transparent except the box's face, 1,332 px: the face in `#fff6e0` and the letters in
  `#e0402e`, both flat. There is no halo, no falloff and no light on the wall or the frame. The game adds the bloom and
  the cast light.
- **Import:** like the exterior (PPU 32, point filter, no compression, no mipmaps). Put it on a sprite renderer under
  `Shell` at (0, 0, 0), sorted just above the shell sprite, and show it while the sign is lit. The glow material and the
  on/off hook are the game's; nothing is wired here.
- **Data:** in the building sidecar (`NmcFishPlant.json`, `sprites.exterior.signs`, and `signGlow` for the sprite) and in
  the gameplay sidecar (`fishPlant.gameplay.json`, `anchors.signs`).

| Sign | Kind | Era | Glow colours | Cast light | Radius | Strength | Lit | Drawn (x, y) | Ground (x, y) | Height |
|---|---|---|---|---|---|---|---|---|---|---|
| `sign.nmc_fish_plant_box` | backlit box (fluorescent tubes) | mid | `#fff6e0` face, `#e0402e` letters | `#fff0d8` | 2.0 m | 0.45 | night (dusk to dawn) | 20.00, -7.37 | 20.00, -9.79 | 3.16 |

Drawn, ground and height follow the lamp table (1c): units from the plant root at dir 4. Put the sign's cast light at the
drawn point.

## 2. The set pieces

### 2a. Bake route (C# kit entry needed)

The pieces follow the shared set-piece route, the same one as `NmcSetPieceKit`:

1. A Node-written options file. This change delivers it.
2. The editor's baker renders through the kit's JS and writes the sheets and the contract.
3. `SetPieceSheetSlicer` slices them.
4. `SetPieceDefBuilder` writes the `SetPieceDef`s.

Steps 2 to 4 need **a C# kit entry**, which this change does not add (no C# here). On the `NmcSetPieceKit` pattern:

```
KitFolder        docs/art/rigs/nmc-fish-plant-kit
GlobalName       NmcFishPlant
Version          1.1.0
SidecarSchema    hidden-harbours/nmc-set-piece@1
TodaySchema      hidden-harbours/nmc-fish-plant-today@1
SheetFolder      Assets/_Project/Art/Sprites/NineMileCreek/FishPlant
TodayPath        SheetFolder + /nmcFishPlant.today.json
ContractPath     SheetFolder + /nmcFishPlant.contract.json      (written by the baker)
ContractSchema   hidden-harbours/nmc-fish-plant-contract@1
ImportSizeCap    4096        Facings 8
Scripts          ../nmc-set-pieces-kit/lib/weatherSky.js, ../nmc-set-pieces-kit/lib/coastalPass.js,
                 nmcFishPlant.js, nmcFishPlantFitOut.js            (this order; the fit-out installs itself)
Pieces           the 28 key -> id pairs in the today file
ExtraGameplayMembers   bake, bays, plate, site, truck, workApron
ExtraAnchorMembers     clear, len, lights, note, state, words
```

Points to check when the kit entry goes in:

- **`lights` anchors.** `lights` is a list of `{ id, at, kind }` on `plantGate` and `yardLight`. The Def builder does not
  know it yet. Retain it as JSON, or teach the builder lamp lists.
- **Single-facing pieces.** `plantDock` and `plantGate` declare `bake.facings: [4]`. The baker bakes the kit's 8 facings
  for every piece. That is harmless (the check kit's plans all fit under 4096), but only dir 4 is meant to be placed.
- **Flat light and despeckle.** The kit's `render` lights every plant and fit-out piece flat and despeckles it by
  default (`pixelPass: 'despeckle'`), so the editor bake gets the same pixels as Node.
- **Regenerating the options file.** Re-run `node docs/art/rigs/nmc-fish-plant-kit/checks/write-today.cjs` after any rig
  edit. The baker refuses an options file whose script hashes do not match.

The options file leaves one piece out, on purpose:

- **`fishPlant`**: the building. `bake.cjs` bakes it as one sprite.

There is no wharf conveyor: the owner dropped it (12-05). The plant at site A is inland and truck-fed.

### 2b. The court and dock (plant kit pieces, never baked until now)

| Piece | Id | Today options | Where |
|---|---|---|---|
| `plantDock` | `structure.nmc_fish_plant_dock` | levellers on | the east apron, paired with the plant's loading face, dir 4 |
| `plantGate` | `structure.nmc_fish_plant_gate` | open; variant `shut` | the court gate at world (-215, -40) |
| `courtBollard` | `prop.nmc_plant_bollard` | h 1.05 | the court |
| `courtKerb` | `prop.nmc_plant_kerb` | len 6 | the court |
| `plantCondenser` | `prop.nmc_plant_condenser` | | yard or roof |
| `toteStack` | `prop.nmc_plant_totes` | tubs, 2 high | by the intake |
| `yardLight` | `prop.nmc_plant_yard_light` | h 7.5 | the court. The shell still dresses the set pieces kit's `lampPole`; swap it when the sheet exists. |

(Ids are copied from the sidecars. If this table and a sidecar ever disagree, the sidecar wins.)

### 2c. The interior: greybox block to piece

The cutaway draws floors and cut walls only. The production floor's machines are greybox blocks in
`NmcBuildingShells.FishPlant.Blocks`. Replace them like this. Block coordinates are the shell's: metres from the centre,
x east, y north. Every piece faces the camera at dir 4 unless the row says otherwise.

| Shell block (x, y extents) | Piece | Options | Count and placement |
|---|---|---|---|
| `IntakeScale` (12.5..14.5, -7..-5) | `plantScale` (`prop.nmc_plant_scale`, floor layer) | | 1, centred |
| `GradingTable` (8..14, -3..-1.8) | `plantGutTable` (`prop.nmc_plant_gut_table`) | len 3 | 2, at x 9.5 and 12.5 |
| `FilletTableA` (-8..4, -6.6..-5.4) | `plantFilletTable` (`prop.nmc_plant_fillet_table`) | len 3, stations 3 | 4, at x -6.5, -3.5, -0.5, 2.5 |
| `FilletTableB` (-8..4, -3.1..-1.9) | `plantFilletTable` | len 3, stations 3 | 4, as A |
| (none; the wet floor between the fillet lines) | `plantTrenchDrain` (`prop.nmc_plant_trench_drain`, floor) | len 3 | 4 along y -4.25 |
| `CanningConveyor` (-8..4, 2.5..3.5) | `plantCanLine` (`prop.nmc_plant_can_line`) | len 4; variant `cans=false` for a stopped line | 3 end to end, at x -6, -2, 2 |
| `Filler` (-9..-6, 6..8.5) | `plantCanSeamer` (`prop.nmc_plant_can_seamer`) | | 1, centred; cans in on its west stub, out on its east |
| `Retort` (1..4, 6..8.5) | `plantRetort` (`prop.nmc_plant_retort`) | n 2 | 1, centred; the steam header to the north |
| (none; by the retorts) | `plantCanStack` (`prop.nmc_plant_can_stack`) | tiers 3 | 1 or 2, east of the retorts |
| `DispatchPallets` (8..16, 11..13) | `plantCases` (`prop.nmc_plant_cases`) | tiers 4 | 5 pallets at 1.5 m |
| (none; by the scale and the fillet line) | `plantIceBin` (`prop.nmc_plant_ice_bin`) | | 1, by the scale |
| (none; the wet floors) | `plantFloorDrain` (`prop.nmc_plant_floor_drain`, floor) | | grading, canning, the staff wash |
| (none; the shell's note "no staff lockers yet: no art exists") | `plantLockers` (`prop.nmc_plant_lockers`) | n 6 | on the staff row's north wall, inside the staff entrance and wash (x about -9.5, y -8.45) |
| (none) | `plantTimeClock` (`prop.nmc_plant_time_clock`, wall) | | on the same wall, by the staff door's route (x about -5.5) |
| (none) | `plantLunchTable` (`prop.nmc_plant_lunch_table`) | dressed; variant `dressed=false` | the staff room (x about 1, y -11.2) |
| `DeliveryEdgeRail` (15.85..16.15, -8..2) | `plantRail` (`structure.nmc_plant_rail`), fit-out 1.1.0 | len 2.5 | 4 end to end at x 16, y -6.75, -4.25, -1.75, 0.75, dir 6 (the public side, +y, east) |
| `ReturnsRail` (16.15..24, 1.85..2.15) | `plantRail` | len 2.62 | 3 end to end at y 2, x 17.46, 20.08, 22.7, dir 4. The cutaway also draws a cut partition on this line (the brief's), so the rail stands on it |
| `OfficeCounter` (16.15..16.85, -13..-10) | `plantOfficeCounter` (`prop.nmc_plant_office_counter`) | len 3; dressed; variant `dressed=false` | 1 at (16.5, -11.5), dir 6, the customer side (+y) on the reception |
| `ReceptionBench` (21.5..23.5, -13.7..-13.2) | `plantReceptionBench` (`prop.nmc_plant_reception_bench`) | len 2 | 1 at (22.5, -13.45), dir 0, the seat facing north into the reception |
| `PackingTableA` (7.5..11.5, 4.5..6) and `PackingTableB` (12.5..16.5, 4.5..6) | `plantPackingTable` (`prop.nmc_plant_packing_table`) | len 4; dressed; variant `dressed=false` | 1 on each block, at (9.5, 5.25) and (14.5, 5.25), dir 4 |
| `ColdStoreDoorA` (-10.15..-9.85, 1..3.4) and `ColdStoreDoorB` (-10.15..-9.85, -6..-3.6) | `plantColdStoreDoor` (`structure.nmc_plant_cold_store_door`) | cut 1.1 (the cutaway's); variants `open=true`, `cut=0` (full 2.4 m with its track) | 1 on each, at (-10, 2.2) and (-10, -4.8), dir 6, the working side (+y) on the lines. At dir 4 they are edge-on: the leaf is a line and the buffer posts show |
| `DryStoreRacks` (-8..4, 11.5..13) | `plantDryRack` (`prop.nmc_plant_dry_rack`) | bays 3; stocked; variant `stocked=false` | 2 side by side at (-5, 12.25) and (1, 12.25), dir 4 |
| (none; the shell's note "no stall partition yet: no art exists") | `plantWashStalls` (`prop.nmc_plant_wash_stalls`) | n 1, cut 1.1, door closed; variant `door=open` | 1 round the toilet (the fixtures set's, x -13.4, y -8.5): at (-13.5, -8.75), dir 4, its back on the staff row's wall |

These are the positions `render-fitout-review.cjs` uses for its fitted board, so the board shows this table. All of it
is set dressing. No piece holds stock or shows a fill level, and the cans and cases are a picture of a working shift.
The storage caps are the economy model's.

### 2d. Still greybox after this change

Fit-out 1.1.0 (round 11) draws a piece for every block the 1.0.0 list left greybox. What is left has art elsewhere:

- the partitions, the office and staff walls and `ColdStoreWall`: the cutaway draws them, cut at 1.1 m. The greybox
  blocks can go once the cutaway sprite is in.
- `IntakeTotes`. The existing tote art is the catch storage kit's; place that.

The staff room's kitchen fixtures come from the existing `Fixtures` set.

## 3. What ran, and what did not

Ran, in Node only. These are picture and data checks, not game tests:

- **The kit's intake check passes (314 checks).** Command: `node docs/art/rigs/nmc-fish-plant-kit/checks/check-kit.cjs`.
  - Every plant and fit-out piece draws at its facings, renders byte-identically twice, and fits a sheet under 4096.
  - No piece draws a keyline by default, and every fit-out material is a plant kit ramp.
  - Every sidecar is the kit's own output.
  - The brief's footprint, rooms, doors, openings, truck stops and gate check as before.
  - The lit sign: one sign, mid era, a backlit box with its data complete. Its glow covers only the box's face, in its
    two flat colours, and the cutaway has none.
- **`write-today.cjs` checks every baked facing's render against its gameplay cell**, the same comparison the editor's
  baker makes (`cellOk`).
- **The community hall's exterior and cutaway re-bake byte-identical** to the committed files.

Not run, because there is no editor here:

- Unity import of the new PNGs and metas, including the glow sprite and how the game shows it
- the C# kit entry, the editor bake, the slicer and the Def builder
- any EditMode or PlayMode test, the content validator, and CI
- a look in game by day or night: sorting against the player, the lamp lights at night, the warm-glass sprite on the
  re-baked exterior, `SpriteShadow` on the new shell
