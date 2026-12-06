# The Dory & Lantern: the building

St Peters' tavern as the owner decided it: a resident keeper, a **bar room**, a **back room**, the **keeper's flat
above** (opened through the keeper relationship), open 12 to 12. This folder is the building: an exterior shell and
two floor levels, baked from the shop kit's own rigs, so the tavern stands in the village the way the general store
and the post office do. Source art only: no scene, prefab or C# is touched.

Draft 1663 has the tavern's name board, wall lamp, lantern post, outside bench and bar pieces; draft 1688 has the flat
and bar furniture. This folder places them; it does not redraw them.

## What is here

| File | Size | What |
|---|---|---|
| `out/Shopfront_doryAndLantern.png` | 4044x1160, 6x2 cells of 674x580 | the exterior shell, 8 facings (cell i = +45 deg x i; cell 4 is the street front) |
| `out/Shopfront_doryAndLantern.json` | | sidecar in `Shopfront_<key>.json`'s shape: pivot (337,368), door / ridge / stack / service-door anchors per cell, massing, the board and lamp placement, era, lamp data |
| `out/ShopLevel_doryAndLantern_ground.png` | 3984x1106, 6x2 cells of 664x553 | bar room 8 x 7 m, snug (the back room) 8 x 3.5 m, kitchen wing 8 x 5 m; the stair up on the bar room's east wall |
| `out/ShopLevel_doryAndLantern_upper.png` | 3408x369, 8x1 cells of 426x369 | the keeper's flat: sitting room and kitchen 8 x 7 m over the bar room (the stair arrives here), bedroom 8 x 3.5 m over the snug, a partition with a door between |
| `out/ShopLevels_doryAndLantern.json` | | per level: rooms, clear floor, the stair, the furniture baked into each sheet (`bakedIn`, metres), and the pieces the game places (`toPlace`) |
| `out/doryAndLantern.contract.json` | | the three entries in `shops.contract.json`'s own shape (`ShopKit.Entry`), ready to merge |
| `out/contact_dory_and_lantern_1x.png` / `_4x.png` | 2746x3728 / 1310x2034 | every facing of all three sheets at 1x, a preview of the front with its board, and eight detail crops at 4x |
| `bake_dory_and_lantern.mjs` | | the bake: the editor's shop bakers transcribed to node, with a byte-for-byte proof |
| `make_contact_sheet.py` | | the contact sheets |

The building: two storeys over an 8 x 10.5 m footprint, grey cedar shingle, brown roof, gable pitch 1.0 (eave 6.29 m,
ridge 10.29 m), the kitchen as a single-storey wing behind under its own lower gable, a pub window and the door on the
street, upper sashes for the flat, a laundry line off the back corner, one chimney. The levels register inside the
shell: same footprint, same pivot (the ground centre of the footprint), upper floor at 3.94 m = the shell's storey line,
the wing from the same `ShopBuilding.wingOf` numbers.

## How it was made

`node docs/art/dory-and-lantern/bake_dory_and_lantern.mjs --prove` first re-bakes every shell and ground level in
`Assets/_Project/Art/Sprites/Buildings/Shops/shops.contract.json` (general store, post office, restaurant, fish market)
from the rigs as committed, in the editor's load order (shopInterior, buildingLifecycle, interiorProp, coastalPass,
shopfront, shopBuilding), with the editor's facing order, union crop (1 px padding), grid choice (4096 cap) and pivot,
and refuses to write unless every byte matches. All eight match. Then it bakes the tavern the same way. The outputs are
reproducible: two runs write identical files.

The shop rigs draw flat stepped tones, no dither, no outline (main d92b2fa9); nothing is merged or repainted after them.

| Sheet | Lone texels | Colours | For comparison (main, same rigs) |
|---|---|---|---|
| shell | 2 | 69 | shop shells 0 to 4 |
| ground | 283 | 133 | shop ground levels 82 to 363 (restaurant 363) |
| upper | 376 | 80 | the kit's own one-room flat 345 |

A lone texel has no same-colour neighbour in any of eight directions. On the levels they are the kit's own small things
(bottles, glasses, knobs), as on main's committed shop levels.

**Three departures from the editor's bakers**, each checked every run:

1. **The shell's options are a literal**, the kit's tavern preset (`theAnchorInn`: tavern, size 0.48, weather 0.38)
   with four changes: `body:'greyShingle'`, `roof:'asphaltBrown'` (the village's old grey cedar and brown roof, in place
   of the preset's red mainland inn), `bracket:false` (no blank hanging shield: the name board sits on the wall over the
   door, under its own lamps) and `patio:false` (no tables and umbrellas on the walk). The editor bakes a shell from a
   preset key only, so add this line to `Shopfront.PRESETS` in `shopfrontRig.js` and the editor bakes the same sheet:
   `doryAndLantern:{ type:'tavern', size:0.48, weather:0.38, body:'greyShingle', roof:'asphaltBrown', bracket:false, patio:false },`
2. **The shell is baked with shopBuilding loaded**, so it grows the kitchen wing the ground level has. The editor's
   shell bake loads shopfront and its prerequisites only, and `Shopfront` asks `ShopBuilding.wingOf` for the wing, so
   without it the shell has no wing. This is true of main's committed restaurant shell as well: its ground level has a
   kitchen wing behind it and its shell does not (measured here: `dims().wing` is null in the editor's shell host).
3. **The keeper's flat is split in two.** The kit's tavern plan has one open room upstairs. One asserted substitution
   of the tavern's upper plan line in `shopBuildingRig.js` (in the script, `UPPER_SPLIT`) makes it a `flat` over the bar
   room and a `bedroom` over the snug; the kit already pairs the two kinds with a slab door. The ground level bakes byte
   for byte the same with and without it. The rig file is not edited.

## Import (for the local team, in the editor)

1. **Sheets.** Copy the three PNGs into `Assets/_Project/Art/Sprites/Buildings/Shops/` and give them the shop sheets'
   import settings (Sprite Multiple, 32 px per unit, Point, no mipmaps, max size 4096). Slice by the cell sizes above;
   Unity's pivot is `(pivotX/cellW, (cellH-pivotY)/cellH)`, as `unityPivotX/Y` in the contract.
2. **The build.** Add the preset line above to `Shopfront.PRESETS`, the substitution to the tavern's plan in
   `shopBuildingRig.js`, and a `ShopKit.Build("doryAndLantern", "The Dory & Lantern", "tavern", "doryAndLantern", 0.48,
   { ground, upper }, ...)`; then **Bake Shops** re-bakes these same sheets and writes the contract. Until then the
   three entries in `doryAndLantern.contract.json` can be merged into `shells` and `levels` by hand. ShopBakeMenu has
   not baked an `upper` level before, and the shell bake needs shopBuilding in its host for the wing (departure 2).
3. **The front.** On the street front (cell 4), from the building's ground point, in metres:
   the name board `TavernFront_Sign.png` (1663) at **(1.92, -0.9745)**, pivot bottom centre;
   `StoreFront_LampLeft` at **(0.2012, -0.5995)** and `StoreFront_LampRight` at **(3.6387, -0.5995)**, each lit by the
   game: incandescent gooseneck shop lamps, `#ffd694`, dusk to closing. The board's bottom is 3.15 m up the wall, four
   rows over the door's head trim and the pub window's head, centred over the door; the upper sills are 1.8 m above its bottom.
   The board is drawn face-on, so it fits cell 4 only. `era: "rustic"`; no lit signs, no string lights.
4. **The rooms.** Place the pieces in `toPlace`: main's bed and dresser in the keeper's bedroom (the bed at (-1.9,
   -4.07), head to the back wall: it is the flat's bed, so wire it as an `InteriorBed`), 1663's bar stools and round
   tables and 1688's evening furniture (darts, clock, chalkboard, pub tables, booth) in the bar room and snug, 1688's
   flat pieces upstairs. `bakedIn` lists what the sheets already draw, so nothing is placed on top of it.

## What cannot be checked here

There is no Unity, no GPU and no C# toolchain in this environment: the game was not run and no test was run.
Unchecked: the sheets in the game (sorting against the street, the cutaway as the player walks in), the stair as a level
change (no shop level change exists in the game yet), the bed placement against the bedroom's real colliders, and
whether ShopBakeMenu bakes an upper level and a winged shell without changes. The shop kit's light-channel helper needs
a `lights()` the shopfront rig does not publish, so the shell has no night channel (no committed shop shell has one).
The kit draws its ovens' and stoves' fire windows yellow, as on main's restaurant level; left as the kit draws them.
