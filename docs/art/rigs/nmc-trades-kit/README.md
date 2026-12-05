# Nine Mile Creek trades kit: the vehicle dealer, the industrial yard, the gym

Source art for three Nine Mile Creek places that had none: the car and truck dealer, the industrial vehicle seller and
repair yard, and the gym. Everything is generated from the JS sources in this folder, drawn through the fish plant kit
(`../nmc-fish-plant-kit/nmcFishPlant.js`) and the shared light pass (`../nmc-set-pieces-kit/lib/coastalPass.js`), as
the community hall kit is, with this kit's own pass over the light (`tradeLight.js`, below). Nothing is painted by hand and nothing here is placed in a scene: the editor pass that
imports and places it is listed at the end.

| File | What it is |
|------|------------|
| `tradeParts.js` | Shared parts: ramps copied from set pieces kit 1.4.0 and the community hall kit (no new colours), surface textures, helpers (panels, wheels, gooseneck lamps, blank sign boards, door and window frames, chain-link). |
| `nmcVehicleDealer.js` | `structure.nmc_vehicle_dealer` (showroom and handover bay) and 7 props. |
| `nmcIndustrialYard.js` | `structure.nmc_industrial_shed` (steel shed, service pit, lift bay, office) and 10 props, including the forklift, the tractor, and the loader tractor in two variants. |
| `nmcGym.js` | `structure.nmc_gym_hall` (block hall, training floor, changing room, showers) and 17 equipment props. |
| `tradeLight.js` | This kit's pass over the shared light: gooseneck lamps cast no baked shadow, finer shadow maps, and a flat-tone clean-up that leaves no lone pixels. |
| `bake.cjs` | Writes the PNGs, their `.meta` files, the building sidecars, the kit contracts and `gameplay/*.gameplay.json`. |
| `contact-sheet.cjs` | Reads the baked PNGs back and writes proof sheets to `docs/art/proofs/nmc-trades/`. |

```bash
node docs/art/rigs/nmc-trades-kit/bake.cjs
```

```bash
node docs/art/rigs/nmc-trades-kit/contact-sheet.cjs
```

Node 18+, built-ins only. A bake to a scratch folder (`bake.cjs <outDir>`) writes no metas. A re-bake keeps every
GUID and sprite id in the existing metas; only rects and pivots change.

## The look rules, and how each is met

- **No mixels.** Every sprite is rendered at its native size: 32 px per metre, one sprite pixel per screen pixel at
  PPU 32. Nothing is scaled. The 4x proofs are nearest-neighbour blow-ups of the shipped PNGs.
- **Flat stepped tones, no smooth ramps, no dither, no dots.** Every surface picks one of six flat tones from its ramp.
  There is no ordered dither and no keyline. The shared light pass breaks shadow and shading edges into single pixels
  (its sun map is 24 cells a metre and its sky maps 12, against 32 pixels a metre); `tradeLight.js` renders with a sun
  map of 96 and sky maps of 32, then, within each face, gives any patch under 4 pixels and any one-pixel tooth the tone
  around it, and last gives any pixel that no neighbour shares a tone with the tone around it. Every texture line is a
  whole pixel wide and repeats on a whole number of pixels at dir 4, so mortar and seams never break up. The pegboard
  is plain: no field of holes. The fix lives in this kit because the shared file is pinned (copies must match the
  village-return copy, sidecars carry its hash, and a C# test pins it); it is written to fold into the shared file as an
  option once that re-pin is approved.
- **No dark outlines or borders.** No keyline. Sign boards sit in a frame one tone below the board (`boardRim`) or a
  light trim, never a dark border. The interior furniture set and the fuel storage kit both use dither and a keyline,
  so their lockers, mirror, shower and fuel tank were redrawn here instead of reused.
- **Three-quarter top-down.** Camera at 40 degrees, as every Nine Mile Creek sheet.
- **Same palette and pixel scale.** Same ramps, same sky (`WeatherSky.at({ time: 14, cloud: 0.1, wind: 0.3 })`) and
  the same light pass as the fish plant and community hall bakes, with finer shadow maps (above). The proofs put the
  repo's community hall and cold store beside each kit; those two still show the shared pass's speckle.
- **Signs sit on the building, lit by goosenecks.** The dealer's name board sits on the mansard under three goosenecks.
  The shed's wall sign sits over the bay doors under three. The gym's sign sits over the double door under two. The
  pole sign has two goosenecks on each face. Every sign board is blank and tagged `words.<id>`, so the game letters it.
- **Lights cast shadows.** In the bake, sun shadows come from the light pass; the gooseneck arms, shades and lenses
  cast none, so no streak crosses a sign board. In the game, every lamp is listed with `castsShadows: true` and its
  position and height, so each becomes a `SceneLight` with `CastsShadows` on and casters carry `SpriteShadow`
  (docs/design/lighting-and-daynight.md section 5.2).
- **Night.** Nothing is baked lit and there is no night proof: the night picture is warm window glass only, from the
  shared warm-glass pass, and lamps, sign light and light pools are the game's SceneLights, never painted.

## Import list

### Settings every PNG already carries in its .meta

Texture type Sprite (2D and UI). Sprite mode Multiple, one sprite per cell, each with its own custom pivot. Pixels per
unit 32. Filter Point. Compression None. Generate mip maps off. sRGB on. Alpha is transparency. Read/write off. Max
size 4096 (no sheet is larger). Check each of these in the inspector after the first import.

### Buildings: `Assets/_Project/Art/Sprites/Buildings/NineMileCreek/`

One facing (dir 4), as the fish plant and the community hall. Each building has an exterior (roof on), a cutaway
(roof off, walls cut at 1.1 m) and a sidecar `<Name>.json` (schema `nmc-building-art@1`, as `NmcCommunityHall.json`).
The pivot is the building's centre on the ground. Set `YSortSprite.SortPivotYOffset` on the shell to the value given
(the front wall's foot), as the greybox shells sort.

| Sprite | Size | Unity pivot | Sort offset | Words | Lamps (px in sprite, height) |
|--------|------|-------------|-------------|-------|------------------------------|
| `NmcVehicleDealer_exterior.png` | 559 x 389 | 0.499, 0.391 | -3.535 | `words.nmc_vehicle_dealer` | `light.dealer_sign_w` (100, 255) 4.85 m; `light.dealer_sign_c` (199, 255) 4.85 m; `light.dealer_sign_e` (298, 255) 4.85 m; `light.dealer_bay` (455, 268) 3.47 m |
| `NmcVehicleDealer_cutaway.png` | 534 x 301 | 0.509, 0.505 | -3.535 | none | none |
| `NmcIndustrialShed_exterior.png` | 673 x 515 | 0.499, 0.416 | -4.5 | `words.nmc_industrial_yard` | `light.industrial_sign_w` (230, 323) 5.58 m; `light.industrial_sign_c` (330, 323) 5.58 m; `light.industrial_sign_e` (429, 323) 5.58 m; `light.industrial_office_door` (533, 387) 2.47 m |
| `NmcIndustrialShed_cutaway.png` | 651 x 392 | 0.499, 0.546 | -4.5 | none | none |
| `NmcGymHall_exterior.png` | 545 x 409 | 0.499, 0.399 | -3.857 | `words.nmc_gym` | `light.gym_sign_w` (221, 290) 3.76 m; `light.gym_sign_e` (323, 290) 3.76 m |
| `NmcGymHall_cutaway.png` | 523 x 325 | 0.499, 0.505 | -3.857 | none | none |

Lamp pixels are from the sprite's top-left, as `lightsPx` in each sidecar, which also gives each sign board's four
corners (`words[].cornersPx`), the door pixel, the doors and the floor programme (zones in local metres).

For each lamp: add a `SceneLight` at that pixel, set `LampHeightMeters` to the height and turn `CastsShadows` on. Put a
`SpriteShadow` on the exterior. On a building the lamps belong to the exterior only; the cutaway has none.

### Props: `Assets/_Project/Art/Sprites/NineMileCreek/<Dealer|IndustrialYard|Gym>/`

Laid out like the set pieces sheets (`nmcSetPieces.contract.json`, `SetPieceSheetSlicer`). One sheet per piece. Cell
`i` depicts rig dir `(8 - i) % 8`. Every cell is the size of the largest cropped frame, each frame sits at its cell's
top-left with its own pivot (the piece's ground point), and the metas are already sliced: sprite names are
`SetPiece_<key>_<cell>`. A ground piece (the lot) has one cell. Each folder's contract (`nmcVehicleDealer.contract.json`,
`nmcIndustrialYard.contract.json`, `nmcGym.contract.json`) lists every cell's crop and pivot. Footprints, colliders, walk
rule, anchors and lamps in model metres are in `docs/art/rigs/nmc-trades-kit/gameplay/<key>.gameplay.json` (schema
`nmc-set-piece@1`, as the set pieces kit's).

| Id | Sheet | Size | Layout | SpriteShadow | Lamps |
|----|-------|------|--------|--------------|-------|
| `prop.nmc_dealer_lot` | `Dealer/SetPiece_dealerLot.png` | 866 x 358 | 1 cell | no (ground) | none |
| `prop.nmc_dealer_pole_sign` | `Dealer/SetPiece_dealerPoleSign.png` | 1184 x 237 | 8 x 1 of 148 x 237 | yes | 4 goosenecks, 6.2 m |
| `prop.nmc_dealer_lot_light` | `Dealer/SetPiece_dealerLotLight.png` | 592 x 189 | 8 x 1 of 74 x 189 | yes | 2 flood heads, 6.38 m |
| `prop.nmc_dealer_lot_string` | `Dealer/SetPiece_dealerLotString.png` | 2304 x 243 | 8 x 1 of 288 x 243 | no (overhead) | none (bulbs glow with `o.lit`; decoration) |
| `prop.nmc_dealer_sales_desk` | `Dealer/SetPiece_dealerSalesDesk.png` | 592 x 73 | 8 x 1 of 74 x 73 | yes | none |
| `prop.nmc_dealer_key_board` | `Dealer/SetPiece_dealerKeyBoard.png` | 360 x 76 | 8 x 1 of 45 x 76 | yes | none |
| `prop.nmc_dealer_brochure_rack` | `Dealer/SetPiece_dealerBrochureRack.png` | 176 x 50 | 8 x 1 of 22 x 50 | yes | none |
| `prop.nmc_industrial_lift` | `IndustrialYard/SetPiece_industrialLift.png` | 1080 x 180 | 8 x 1 of 135 x 180 | yes | none |
| `prop.nmc_industrial_parts_rack` | `IndustrialYard/SetPiece_industrialPartsRack.png` | 624 x 107 | 8 x 1 of 78 x 107 | yes | none |
| `prop.nmc_industrial_tyre_stack` | `IndustrialYard/SetPiece_industrialTyreStack.png` | 848 x 99 | 8 x 1 of 106 x 99 | yes | none |
| `prop.nmc_industrial_fuel_tank` | `IndustrialYard/SetPiece_industrialFuelTank.png` | 1040 x 116 | 8 x 1 of 130 x 116 | yes | none (its plate is `words.nmc_industrial_fuel_tank`) |
| `prop.nmc_industrial_fence_run` | `IndustrialYard/SetPiece_industrialFenceRun.png` | 2368 x 244 | 8 x 1 of 296 x 244 | yes | none |
| `prop.nmc_industrial_fence_gate` | `IndustrialYard/SetPiece_industrialFenceGate.png` | 1664 x 185 | 8 x 1 of 208 x 185 | yes | none |
| `prop.nmc_industrial_forklift` | `IndustrialYard/SetPiece_industrialForklift.png` | 928 x 118 | 8 x 1 of 116 x 118 | yes | none |
| `prop.nmc_industrial_tractor` | `IndustrialYard/SetPiece_industrialTractor.png` | 816 x 107 | 8 x 1 of 102 x 107 | yes | none |
| `prop.nmc_industrial_loader_tractor` (bucket) | `IndustrialYard/SetPiece_industrialLoaderTractor_bucket.png` | 1168 x 143 | 8 x 1 of 146 x 143 | yes | none |
| `prop.nmc_industrial_loader_tractor` (forks) | `IndustrialYard/SetPiece_industrialLoaderTractor_forks.png` | 1312 x 154 | 8 x 1 of 164 x 154 | yes | none |
| `prop.nmc_gym_dumbbell_rack` | `Gym/SetPiece_gymDumbbellRack.png` | 528 x 63 | 8 x 1 of 66 x 63 | yes | none |
| `prop.nmc_gym_barbell` | `Gym/SetPiece_gymBarbell.png` | 560 x 47 | 8 x 1 of 70 x 47 | yes | none |
| `prop.nmc_gym_plate_tree` | `Gym/SetPiece_gymPlateTree.png` | 224 x 43 | 8 x 1 of 28 x 43 | yes | none |
| `prop.nmc_gym_bench` | `Gym/SetPiece_gymBench.png` | 304 x 35 | 8 x 1 of 38 x 35 | yes | none |
| `prop.nmc_gym_bench_press` | `Gym/SetPiece_gymBenchPress.png` | 560 x 66 | 8 x 1 of 70 x 66 | yes | none |
| `prop.nmc_gym_squat_rack` | `Gym/SetPiece_gymSquatRack.png` | 704 x 101 | 8 x 1 of 88 x 101 | yes | none |
| `prop.nmc_gym_rowing_machine` | `Gym/SetPiece_gymRowingMachine.png` | 664 x 69 | 8 x 1 of 83 x 69 | yes | none |
| `prop.nmc_gym_exercise_bike` | `Gym/SetPiece_gymExerciseBike.png` | 272 x 47 | 8 x 1 of 34 x 47 | yes | none |
| `prop.nmc_gym_heavy_bag` | `Gym/SetPiece_gymHeavyBag.png` | 432 x 82 | 8 x 1 of 54 x 82 | yes | none |
| `prop.nmc_gym_mats` | `Gym/SetPiece_gymMats.png` | 624 x 56 | 8 x 1 of 78 x 56 | no (flat) | none |
| `prop.nmc_gym_wall_mirror` | `Gym/SetPiece_gymWallMirror.png` | 800 x 117 | 8 x 1 of 100 x 117 | no (on a wall) | none |
| `prop.nmc_gym_lockers` | `Gym/SetPiece_gymLockers.png` | 560 x 89 | 8 x 1 of 70 x 89 | yes | none |
| `prop.nmc_gym_shower_stalls` | `Gym/SetPiece_gymShowerStalls.png` | 784 x 115 | 8 x 1 of 98 x 115 | yes | none |
| `prop.nmc_gym_treadmill` | `Gym/SetPiece_gymTreadmill.png` | 480 x 66 | 8 x 1 of 60 x 66 | yes | none |
| `prop.nmc_gym_pull_up_bar` | `Gym/SetPiece_gymPullUpBar.png` | 304 x 82 | 8 x 1 of 38 x 82 | yes | none |
| `prop.nmc_gym_grip_trainer` | `Gym/SetPiece_gymGripTrainer.png` | 208 x 57 | 8 x 1 of 26 x 57 | yes | none |
| `prop.nmc_gym_skipping_rope` | `Gym/SetPiece_gymSkippingRope.png` | 360 x 67 | 8 x 1 of 45 x 67 | yes | none |

A prop's lamp is at `anchors.lights[].at` (x, y, z in the piece's own metres) in its gameplay file. The SceneLight goes at
the piece's pivot plus that offset turned to the placed facing, with `LampHeightMeters` = z and `CastsShadows` on.

### Ids

Ids are new, stable and append-only: one SetPieceDef per id, one entity per file, at
`Assets/_Project/Data/SetPieces/SetPiece_<key>.asset` as the set pieces kit's. `nmc_yard_*` already belongs to the boat
yard and `nmc_lot_*` to the plaza lot, so this kit uses `nmc_vehicle_dealer`, `nmc_dealer_*`, `nmc_industrial_*` and
`nmc_gym_*`. The loader tractor is one id with two baked variants (`tool: bucket | forks`).

## Where each goes

- **Dealer** (envelope 36 x 28 m, docs/world/nmc-dealer-lot.md): the showroom on the lot's back edge, facing the road.
  The lot in front (2 rows of 9 bays, 2.8 x 5.6 m, a 6 m aisle; `anchors.bays` gives the 18 bay centres, room for the catalogue's nine offers and more). The
  pole sign at the road entrance, its show face toward the approach. Lot lamp poles every 9 m along the aisle or road
  edge, with a string hung between each pair of poles. The sales desk, key board and brochure rack go inside the
  showroom (cutaway floor). The seller stands at the showroom's `seller` anchor; the handover box is in the bay.
- **Industrial yard** (envelope 48 x 36 m): the shed on the back edge, the yard in front fenced with fence runs (9 m
  each) and the gate on the road side. The fuel tank sits in its bund at a yard corner, with the tyre stack and the
  machines (forklift, tractor, loader tractor) parked in the yard. The lift and parts racks go inside the shed: the lift
  in bay B, where the cutaway marks it.
- **Gym** (decided: its own hall): `structure.nmc_gym_hall` is the gym. The equipment goes on its training floor and
  the lockers and shower stalls in its changing room, as the cutaway lays out. The seven `gym_equipment` Defs' greybox squares on
  `NmcCommunityHall.prefab` each have a matching piece sized to the Def's footprint: `squat_rack`, `bench_press`,
  `pull_up_bar`, `grip_trainer`, `treadmill`, `rowing_machine`, `skipping_rope`. The wall pieces (mirror, lockers,
  shower stalls, pull-up bar, grip board, skipping rope) stand with their back (-y) to a wall.

docs/world/nmc-gym.md still says the community hall's back room, and the hall's greybox squares are still there; moving
them and updating that doc is placement work for the editor pass.

## What the editor pass still has to do (not done here: no scene, prefab or C# was touched)

1. Let Unity import the PNGs. Check the settings above and that each sheet slices into its cells.
2. Build one SetPieceDef per id. `SetPieceDefBuilder` builds Defs only for kits it is told about (`NmcSetPieceKit.cs`);
   this kit's contract (`hidden-harbours/nmc-trades-contract@1`) gets a new kit entry like it, written locally.
3. Build prefabs: SpriteRenderer, `YSortSprite`, `SpriteShadow` where the table says yes, `SceneLight`s at the listed
   lamps, colliders from the gameplay files, and the words boards lettered.
4. Place the dealer, the industrial yard and the gym hall in the Nine Mile Creek region scene.
