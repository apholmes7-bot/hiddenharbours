# Nine Mile Creek fish plant: art import list

This is for the team with the editor. It covers the plant's exterior, cutaway and night picture, and the set pieces still
drawn as greybox: the court and dock pieces and the interior working pieces. This change delivers the source art (the
rigs), what Node can bake from it, and this list. **Nothing here has been imported, sliced, wired or seen in the game.**
It was made without Unity, without a GPU and without a C# toolchain. No EditMode or PlayMode test, content validation,
editor bake or slicer has run against it. The checks that did run are listed at the end.

Rules this follows: one perspective (¾, camera dir 4, 32 px = 1 m), no mixels, flat stepped tones, no dither, no keyline.
The palette is the set pieces kit's ramps. Signs bake blank, on the building, lit by gooseneck lamps. Content is data:
one piece, one id, one gameplay sidecar.

## What changed

| Path | What it is |
|---|---|
| `docs/art/rigs/nmc-fish-plant-kit/nmcFishPlant.js` | The plant kit, now **1.1.0** (was 1.0.0). Additions only: gooseneck lamps on the south board (3) and on the east gable board (2), rubber dock seals on the intake bays, leveller pits in the cut, dock levellers on the apron (`plantDock` option `levellers`, default on), and despeckle in the kit's own render. Also a guard so a piece option named `lights` is never read as the lamp list. No id, export or anchor was removed or renamed. |
| `docs/art/rigs/nmc-fish-plant-kit/nmcFishPlantFitOut.js` | **New** companion kit (`NmcFishPlantFitOut` 1.0.0). It has 15 pieces, drawn through the plant kit's rasteriser, camera and ramps. Loaded after the plant kit, it installs itself. |
| `docs/art/rigs/nmc-fish-plant-kit/gameplay/*.gameplay.json` | One sidecar a piece: the plant's 8 (re-pinned to the 1.1.0 rig) and the fit-out's 15 (new; they also carry the fit-out kit's hash). |
| `docs/art/rigs/nmc-fish-plant-kit/sources.json` | Load order and LF hashes, now including the fit-out kit. |
| `docs/art/rigs/nmc-fish-plant-kit/checks/check-kit.cjs` | The intake check, now for 1.1.0 and the 15 fit-out pieces. |
| `docs/art/rigs/nmc-fish-plant-kit/checks/write-sidecars.cjs` | Writes all 23 sidecars and `sources.json`. |
| `docs/art/rigs/nmc-fish-plant-kit/checks/write-today.cjs` | **New.** Writes the bake options file for the editor's set-piece baker (below). |
| `docs/art/rigs/nmc-fish-plant-kit/checks/render-fitout-review.cjs` | **New.** Writes review boards to `Evidence~/nmc-fish-plant-fitout`: the cutaway with every piece on its block, the pieces at 1x and 4x. Never commit the output. |
| `docs/art/rigs/nmc-buildings-bake/bake.cjs`, `pixel-pass.cjs` (new) | The building bake. It now also writes the plant's night picture, with lamp shadows, from `pixel-pass.cjs`. The community hall's bake is byte-identical. |
| `Assets/_Project/Art/Sprites/Buildings/NineMileCreek/NmcFishPlant_exterior.png`, `_cutaway.png` | Re-baked at 1.1.0. Same size, pivot, GUID and sprite id as before. |
| `Assets/_Project/Art/Sprites/Buildings/NineMileCreek/NmcFishPlant_exterior_night.png` (+ `.meta`) | **New.** The night picture, on the exterior's rect and pivot. |
| `Assets/_Project/Art/Sprites/Buildings/NineMileCreek/NmcFishPlant.json` | The building sidecar: adds `exteriorNight`, the five sign-lamp anchors and the despeckle counts. |
| `Assets/_Project/Art/Sprites/NineMileCreek/FishPlant/nmcFishPlant.today.json` (+ folder and file `.meta`) | **New.** The set pieces' bake options: 21 pieces and 3 variants. No sheet is baked yet. |

All PNGs are Git LFS (`*.png` in `.gitattributes`). Import settings: PPU 32, point filter, no compression, no mipmaps.
The night sprite's `.meta` is written that way.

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
  and look down at the board, which still bakes blank.
- **The east gable board** carries two gooseneck lamps. They are edge-on at dir 4.
- **The intake bays** have rubber dock seals. The cut shows each intake bay's leveller pit.
- **The whole plant is despeckled.** Lone pixels and pairs a band off their ring are repainted (18,522 on the exterior,
  16,858 on the cutaway). This applies the owner's no-dither ruling. Silhouettes are never touched.

### 1b. The night picture (new)

`NmcFishPlant_exterior_night`: 1653 x 788, pivot (785, 471), the same rect as the exterior.

- **What it holds.** Window glass, the roof lights at half, every lamp lens, and each surface the plant's own 12 lamps
  reach. A surface is lit only where its lamp can see it: a shadow ray is cast from each pixel to each lamp. So the sign
  board shades the wall under it, and the door canopy and its stays shade the door.
- **Elsewhere it is transparent.** Pixels a lamp lifts by less than one band are left to the dark. Without that, the pool
  edges would draw a grey ring that the game's near-black night does not have.
- **The sky it was lit under.** The kit's 22:30 sky, with the moon and sky light at 0.25. At full ambient every pool
  carries a ring of moonlight.

Wire it like StoreFront's night pictures:

1. Add a child `Night` SpriteRenderer at the plant root.
   - Sprite: `NmcFishPlant_exterior_night`. Position (0, 0, 0). Colour white.
   - `sortingOrder` 32765 (`StoreFrontDef.NightSortingOrder`), above `DayNightController`'s overlay at 32760.
2. Show it dusk to dawn, on the same rule StoreFront uses (`WatchFaceState.NightAt(clock.HourOfDay)`).
3. **Hide it while the player is inside.** `BuildingInterior` only does `_shell.enabled = !inside` on the shell
   renderer. The night renderer needs the same treatment, or it will draw over the cutaway at night.

### 1c. The lamps (in-game light and shadows)

The baked picture lights the plant's own walls. The game's light pools and the shadows of people, trucks and props come
from `SceneLight`s, through `LampShadowSystem`.

- Put one light at each anchor below, as a child of the plant root.
- Positions are in units from the root, computed from the kit's anchors at dir 4. **Drawn** is where the lamp head
  draws. **Ground** is the point under it, where the pool belongs. Height is in metres.
- The preset column is a suggestion from `LightPresets.Kind`. Tune the radius in the preset, not here.

| Anchor | Kind | Drawn (x, y) | Ground (x, y) | Height | Preset |
|---|---|---|---|---|---|
| `light.public_door` | door lamp | 20.00, -7.22 | 20.00, -9.08 | 2.42 | HungLantern |
| `light.staff_door` | door lamp | -9.00, -7.22 | -9.00, -9.08 | 2.42 | HungLantern |
| `light.service_door` | door lamp | -19.00, -7.15 | -19.00, -9.08 | 2.52 | HungLantern |
| `light.intake1` | dock lamp, under the canopy | 24.15, 2.96 | 24.15, 0.00 | 3.86 | Worklight |
| `light.intake2` | dock lamp, under the canopy | 24.15, 8.10 | 24.15, 5.14 | 3.86 | Worklight |
| `light.outbound` | dock lamp, under the canopy | 24.15, 10.67 | 24.15, 7.71 | 3.86 | Worklight |
| `light.gable_flood` | court floodlight at the east peak | 24.15, 7.31 | 24.15, 1.93 | 7.03 | Floodlight |
| `light.sign_1` | gooseneck, south board | 17.10, -6.57 | 17.10, -9.70 | 4.08 | Lightpost (small) |
| `light.sign_2` | gooseneck, south board | 19.90, -6.57 | 19.90, -9.70 | 4.08 | Lightpost (small) |
| `light.sign_3` | gooseneck, south board | 22.70, -6.57 | 22.70, -9.70 | 4.08 | Lightpost (small) |
| `light.gable_sign_1` | gooseneck, east gable board | 24.56, 8.53 | 24.56, 3.28 | 6.86 | Lightpost (small) |
| `light.gable_sign_2` | gooseneck, east gable board | 24.56, 5.83 | 24.56, 0.58 | 6.86 | Lightpost (small) |

The baked pools and a `SceneLight`'s additive glow will add up on the wall right under a lamp. StoreFront has the same
stack: a sign baked lit, plus lamp lights. **Look at it at night.** If it is too hot, shrink those lights' radius before
touching the bake.

### 1d. The words

The boards bake blank, and the business has no name yet:

- `words.nmc_fish_plant`: the south board.
- `words.nmc_fish_plant_gable`: the east gable board.
- `words.nmc_fish_plant_notice`: the delivery hours board by the door.

Their corners in pixels are in the sidecar (`sprites.exterior.words`). The lettering goes through `WordsTableDef` when
there is a name.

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
Pieces           the 21 key -> id pairs in the today file
ExtraGameplayMembers   bake, bays, plate, site, truck, workApron
ExtraAnchorMembers     clear, len, lights, note, state
```

Points to check when the kit entry goes in:

- **`lights` anchors.** `lights` is a list of `{ id, at, kind }` on `plantGate` and `yardLight`. The Def builder does not
  know it yet. Retain it as JSON, or teach the builder lamp lists.
- **Single-facing pieces.** `plantDock` and `plantGate` declare `bake.facings: [4]`. The baker bakes the kit's 8 facings
  for every piece. That is harmless (the check kit's plans all fit under 4096), but only dir 4 is meant to be placed.
- **Despeckle.** The kit's `render` despeckles every plant and fit-out piece by default (`pixelPass: 'despeckle'`), so
  the editor bake gets the same pixels as Node.
- **Regenerating the options file.** Re-run `node docs/art/rigs/nmc-fish-plant-kit/checks/write-today.cjs` after any rig
  edit. The baker refuses an options file whose script hashes do not match.

The options file leaves two pieces out, on purpose:

- **`fishPlant`**: the building. `bake.cjs` bakes it as one sprite.
- **`plantConveyor`** (`structure.nmc_plant_conveyor`): **PARKED**. Site A is inland and truck-fed, and the siting audit
  forbids a private plant wharf. The owner decides where a conveyor may stand. Its rig and sidecar exist, so baking it
  later is one line in `write-today.cjs`.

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

These are the positions `render-fitout-review.cjs` uses for its fitted board, so the board shows this table. All of it
is set dressing. No piece holds stock or shows a fill level, and the cans and cases are a picture of a working shift.
The storage caps are the economy model's.

### 2d. Still greybox after this change

No piece in this change replaces these:

- the partitions and cut walls (the cutaway draws them)
- `DeliveryEdgeRail` and `ReturnsRail`
- `OfficeCounter` and `ReceptionBench`
- `PackingTableA` and `PackingTableB`. A fillet table would stand in, but it is the wrong furniture.
- `ColdStoreWall`, `ColdStoreDoorA` and `ColdStoreDoorB`
- `DryStoreRacks`
- `IntakeTotes`. The existing tote art is the catch storage kit's; place that.
- the staff wash's stalls. No partition art exists.

The staff room's kitchen fixtures come from the existing `Fixtures` set.

## 3. What ran, and what did not

Ran, in Node only. These are picture and data checks, not game tests:

- **The kit's intake check passes (248 checks).** Command: `node docs/art/rigs/nmc-fish-plant-kit/checks/check-kit.cjs`.
  - Every plant and fit-out piece draws at its facings, renders byte-identically twice, and fits a sheet under 4096.
  - No piece draws a keyline by default, and every fit-out material is a plant kit ramp.
  - Every sidecar is the kit's own output.
  - The brief's footprint, rooms, doors, openings, truck stops and gate check as before.
- **`write-today.cjs` checks every baked facing's render against its gameplay cell**, the same comparison the editor's
  baker makes (`cellOk`).
- **The community hall's exterior and cutaway re-bake byte-identical** to the committed files.

Not run, because there is no editor here:

- Unity import of the new PNG and metas
- the C# kit entry, the editor bake, the slicer and the Def builder
- any EditMode or PlayMode test, the content validator, and CI
- a look in game by day or night: sorting against the player, the night sprite's gate, the `SceneLight` pools stacked on
  the baked ones, `SpriteShadow` on the new shell
