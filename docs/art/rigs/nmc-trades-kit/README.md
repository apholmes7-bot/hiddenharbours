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
| `nmcIndustrialYard.js` | `structure.nmc_industrial_shed` (steel shed, service pit, lift bay, office) and 6 props. Its three machines (the forklift, the tractor, the loader tractor with a bucket or forks) are reference pictures and sizes only, not sprites (below). |
| `nmcGym.js` | `structure.nmc_gym_hall` (block hall, training floor, changing room, showers) and 17 equipment props. |
| `tradeLight.js` | This kit's pass over the shared light: it asks for the shared flat-light mode, keeps gooseneck lamps from casting a baked shadow, uses finer shadow maps, and runs a flat-tone clean-up that leaves no lone pixels on a building. |
| `bake.cjs` | Writes the PNGs, their `.meta` files, the building sidecars, the kit contracts, `gameplay/*.gameplay.json`, the pole sign's glow sheet, and the machine references (`vehicles/*.vehicle.json`, pictures in `docs/art/proofs/nmc-trades/vehicles/`). |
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
  is plain: no field of holes. The shared light file now has its own flat-light mode, asked per frame; `tradeLight.js`
  asks for it on every frame and runs its own clean-up after it. Its finer maps and the gooseneck rule stay in this kit.
- **No dark outlines or borders.** No keyline. Sign boards sit in a frame one tone below the board (`boardRim`) or a
  light trim, never a dark border. The interior furniture set and the fuel storage kit both use dither and a keyline,
  so their lockers, mirror, shower and fuel tank were redrawn here instead of reused.
- **Three-quarter top-down.** Camera at 40 degrees, as every Nine Mile Creek sheet.
- **Same palette and pixel scale.** Same ramps, same sky (`WeatherSky.at({ time: 14, cloud: 0.1, wind: 0.3 })`) and
  the same light pass as the fish plant and community hall bakes, with finer shadow maps (above). The proofs put the
  repo's community hall and cold store beside each kit. The cold store is flat; the community hall on main still has
  the old speckle (4,567 lone pixels), and that sheet is not this kit's to re-bake.
- **Signs sit on the building, lit by goosenecks.** The dealer's name board sits on the mansard under three goosenecks.
  The shed's wall sign sits over the bay doors under three. The gym's sign sits over the double door under two: it is a
  painted board, not a lit sign. The roadside pole sign is the one lit sign: a backlit box with a backlit reader board
  under it, so it has no goosenecks; its glow is a separate sheet (below). Every sign face is blank and tagged
  `words.<id>`, so the game letters it.
- **Lights cast shadows.** In the bake, sun shadows come from the light pass; the gooseneck arms, shades and lenses
  cast none, so no streak crosses a sign board. In the game, every lamp is listed with `castsShadows: true`, its
  position, height, kind and colour, so each becomes a `SceneLight` with `CastsShadows` on and casters carry
  `SpriteShadow` (docs/design/lighting-and-daynight.md section 5.2).
- **No painted shadow on a floor.** A cutaway is rendered with no casting faces (`tradeLight.js` 1.2.0,
  `TUNE.cutawayShadows` off), so the walls cut at 1.1 m throw no sun or sky shadow across the rooms. The exteriors and
  the props keep their sun shadows.
- **Night.** Nothing is baked lit and there is no night proof. No glow, halo or light pool is painted. The pole sign's
  glow sheet is flat colour on the sign faces only, for the game to show at night; the lot string's bulbs are not drawn
  at all (the game draws them from `anchors.strings`); lamps and sign light are the game's SceneLights.
- **Era.** Each building and prop records its era (`era` in the sidecar, the contract and the gameplay files): the
  dealer and the gym are `contemporary`, the industrial yard is `mid`.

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
| `NmcVehicleDealer_exterior.png` | 559 x 389 | 0.499, 0.391 | -3.535 | `words.nmc_vehicle_dealer` | metal halide `#e4ecff`: `light.dealer_sign_w` (100, 255) 4.85 m; `light.dealer_sign_c` (199, 255) 4.85 m; `light.dealer_sign_e` (298, 255) 4.85 m; `light.dealer_bay` (455, 268) 3.47 m |
| `NmcVehicleDealer_cutaway.png` | 534 x 301 | 0.509, 0.505 | -3.535 | none | none |
| `NmcIndustrialShed_exterior.png` | 673 x 515 | 0.499, 0.416 | -4.5 | `words.nmc_industrial_yard` | high-pressure sodium `#ff9d4a`: `light.industrial_sign_w` (230, 323) 5.58 m; `light.industrial_sign_c` (330, 323) 5.58 m; `light.industrial_sign_e` (429, 323) 5.58 m; `light.industrial_office_door` (533, 387) 2.47 m |
| `NmcIndustrialShed_cutaway.png` | 651 x 392 | 0.499, 0.546 | -4.5 | none | none |
| `NmcGymHall_exterior.png` | 545 x 409 | 0.499, 0.399 | -3.857 | `words.nmc_gym` | LED `#f0f3f7`: `light.gym_sign_w` (221, 290) 3.76 m; `light.gym_sign_e` (323, 290) 3.76 m |
| `NmcGymHall_cutaway.png` | 523 x 325 | 0.499, 0.505 | -3.857 | none | none |

Lamp pixels are from the sprite's top-left, as `lightsPx` in each sidecar, which also gives each sign board's four
corners (`words[].cornersPx`), the door pixel, the doors and the floor programme (zones in local metres).

For each lamp: add a `SceneLight` at that pixel, set `LampHeightMeters` to the height, its colour to the lamp's
`colour` and turn `CastsShadows` on. Put a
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
| `prop.nmc_dealer_pole_sign` | `Dealer/SetPiece_dealerPoleSign.png` | 1184 x 237 | 8 x 1 of 148 x 237 | yes | none: a backlit box (`anchors.litSigns`) |
| `prop.nmc_dealer_pole_sign` (glow) | `Dealer/SetPiece_dealerPoleSign_glow.png` | 1184 x 237 | the day sheet's cells, rects and pivots | no | the sign faces in flat `#fffbea`, transparent elsewhere |
| `prop.nmc_dealer_lot_light` | `Dealer/SetPiece_dealerLotLight.png` | 592 x 189 | 8 x 1 of 74 x 189 | yes | 2 flood heads, 6.38 m, metal halide `#e4ecff` |
| `prop.nmc_dealer_lot_string` | `Dealer/SetPiece_dealerLotString.png` | 2304 x 243 | 8 x 1 of 288 x 243 | no (overhead) | none: wire and pennants only; bulbs from `anchors.strings` |
| `prop.nmc_dealer_sales_desk` | `Dealer/SetPiece_dealerSalesDesk.png` | 592 x 73 | 8 x 1 of 74 x 73 | yes | none |
| `prop.nmc_dealer_key_board` | `Dealer/SetPiece_dealerKeyBoard.png` | 360 x 76 | 8 x 1 of 45 x 76 | yes | none |
| `prop.nmc_dealer_brochure_rack` | `Dealer/SetPiece_dealerBrochureRack.png` | 176 x 50 | 8 x 1 of 22 x 50 | yes | none |
| `prop.nmc_industrial_lift` | `IndustrialYard/SetPiece_industrialLift.png` | 1080 x 180 | 8 x 1 of 135 x 180 | yes | none |
| `prop.nmc_industrial_parts_rack` | `IndustrialYard/SetPiece_industrialPartsRack.png` | 624 x 107 | 8 x 1 of 78 x 107 | yes | none |
| `prop.nmc_industrial_tyre_stack` | `IndustrialYard/SetPiece_industrialTyreStack.png` | 848 x 99 | 8 x 1 of 106 x 99 | yes | none |
| `prop.nmc_industrial_fuel_tank` | `IndustrialYard/SetPiece_industrialFuelTank.png` | 1040 x 116 | 8 x 1 of 130 x 116 | yes | none (its plate is `words.nmc_industrial_fuel_tank`) |
| `prop.nmc_industrial_fence_run` | `IndustrialYard/SetPiece_industrialFenceRun.png` | 2368 x 244 | 8 x 1 of 296 x 244 | yes | none |
| `prop.nmc_industrial_fence_gate` | `IndustrialYard/SetPiece_industrialFenceGate.png` | 1664 x 185 | 8 x 1 of 208 x 185 | yes | none |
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

### Lamp kinds, the lit sign and the string

Every lamp records `fitting`, `kind` and `colour` (sidecar `lightsPx`, gameplay `anchors.lights`). Kinds in use:

| Kind | Colour | Where |
|------|--------|-------|
| metal halide | `#e4ecff` | the dealer: name board goosenecks, bay wall pack, lot floods |
| high-pressure sodium | `#ff9d4a` | the industrial shed: wall sign goosenecks, office door wall pack |
| LED | `#f0f3f7` | the gym: sign goosenecks |
| fluorescent | `#e2f4e0` | the light the pole sign's boxes cast |
| incandescent | `#ffcf8a` | the lot string's bulbs |

The pole sign's `anchors.litSigns` (gameplay file and contract) has one entry per lit part, each with its `id`, its
`faces` (`words.<id>`), the glow sheet's name, `glowColours`, `castLight` (`colour`, `radiusMetres`, `strength`) and
`on` (`night`):

- `sign.nmc_dealer_pole`: a backlit box, both faces; casts fluorescent `#e2f4e0`, 6 m, strength 0.6.
- `sign.nmc_dealer_reader`: a backlit reader board, both faces, changeable letters for the game to set; casts
  fluorescent `#e2f4e0`, 4 m, strength 0.4.

The lot string's `anchors.strings` has `string.dealer_lot_bulbs`: from (-4.5, 0, 6.1) to (4.5, 0, 6.1) in the span's own
metres, sag 0.85 m, 11 bulbs, colours `#ffcf8a` (the list repeats along the string), incandescent, on at night.

### Machine references: `docs/art/proofs/nmc-trades/vehicles/` and `vehicles/*.vehicle.json`

The yard's machines will not ship as sprites; they are built as meshes from the vehicle rigs. Each has one picture (side,
front, three-quarter, left to right; reference only) and a data file (schema `hidden-harbours/vehicle-reference@1`)
with its sizes, body style, era, paints and parked place. Parked places are metres from the 48 x 36 m yard envelope's
centre, +y toward the road.

| Id | Length x width x height (m) | Wheelbase (m) | Wheels front / rear (m) | Body style | Era | Paint | Parked, facing |
|----|-----------------------------|---------------|-------------------------|------------|-----|-------|----------------|
| `vehicle.nmc_industrial_forklift` | 3.62 x 1.26 x 2.32 | 1.58 | 0.66 / 0.54 | counterbalance forklift, LPG, solid tyres, overhead guard, 1.5 t class | contemporary (1990s) | yellow `#ad8925` | (-14, 6), east |
| `vehicle.nmc_industrial_tractor` | 3.18 x 1.72 x 2.34 | 1.8 | 0.76 / 1.28 | compact utility tractor, open seat, two-post roll bar | mid (1970s to 1980s) | red `#894130` or green `#2f6043` | (-4, 9), south |
| `vehicle.nmc_industrial_loader_tractor_bucket` | 4.57 x 1.76 x 2.34 | 1.8 | 0.76 / 1.28 | utility tractor with a front loader and a 1.7 m bucket | mid (1980s) | orange `#c16827` | (6, 9), south |
| `vehicle.nmc_industrial_loader_tractor_forks` | 5.11 x 1.72 x 2.34 | 1.8 | 0.76 / 1.28 | the same tractor with pallet forks on the loader | mid (1980s) | orange `#c16827` | (6, 9), south |

### Ids

Ids are new, stable and append-only: one SetPieceDef per id, one entity per file, at
`Assets/_Project/Data/SetPieces/SetPiece_<key>.asset` as the set pieces kit's. `nmc_yard_*` already belongs to the boat
yard and `nmc_lot_*` to the plaza lot, so this kit uses `nmc_vehicle_dealer`, `nmc_dealer_*`, `nmc_industrial_*` and
`nmc_gym_*`. The machine ids (`vehicle.nmc_industrial_*`) name reference data only; the vehicle Defs that use them are
built locally.

## Where each goes

- **Dealer** (envelope 36 x 28 m, docs/world/nmc-dealer-lot.md): the showroom on the lot's back edge, facing the road.
  The lot in front (2 rows of 9 bays, 2.8 x 5.6 m, a 6 m aisle; `anchors.bays` gives the 18 bay centres, room for the catalogue's nine offers and more). The
  pole sign at the road entrance, its show face toward the approach. Lot lamp poles every 9 m along the aisle or road
  edge, with a string hung between each pair of poles. The sales desk, key board and brochure rack go inside the
  showroom (cutaway floor). The seller stands at the showroom's `seller` anchor; the handover box is in the bay.
- **Industrial yard** (envelope 48 x 36 m): the shed on the back edge, the yard in front fenced with fence runs (9 m
  each) and the gate on the road side. The fuel tank sits in its bund at a yard corner, with the tyre stack near it.
  The machines, once built, park where their reference files say. The lift and parts racks go inside the shed: the lift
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
   lamps in their colours, colliders from the gameplay files, and the words boards lettered. On the pole sign, a second
   SpriteRenderer on the glow sheet (same cell as the day sprite) shown at night, and a SceneLight per `litSigns` entry.
   On the lot string, the bulbs drawn from `anchors.strings`.
4. Place the dealer, the industrial yard and the gym hall in the Nine Mile Creek region scene.
5. Build the forklift, the tractor and the loader tractor from the vehicle rigs to the sizes in `vehicles/`.
