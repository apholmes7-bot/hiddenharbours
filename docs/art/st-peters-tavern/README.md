# St Peters tavern: source art

A small, weathered North Atlantic tavern for St Peters, open noon to midnight, where the village gathers in the
evening (P3 Living Working Coast). This folder is **source art for the local team to import**. Nothing here touches a
scene, prefab, Def asset or C#.

## What is here

| File (in `out/`) | Size | What it is |
|---|---|---|
| `Village_stPetersTavern.png` | 1696x918, 4x2 cells of 424x459 | the exterior, 8 facings (cell i = +45 deg x i), day albedo |
| `Village_stPetersTavern_emit.png` | 1696x918, R8 | the **lit-window overlay for night**: byte = source x 32 + level (0..31) |
| `Village_stPetersTavern_mask.png` | 1696x918, RGBA | L2 light mask: key, rim, depth, coverage |
| `Village_stPetersTavern_normal.png` | 1696x918, RGBA | L2 normals |
| `Village_stPetersTavern.json` | | sidecar: pivot (212,325), anchors (door, ridge, chimney, stovepipe), footprint 7.44 x 9.52 m, the rig options |
| `TavernFront_Sign.png` | 116x13 | the name board, THE DORY & LANTERN (the owner's name, 2026-12-03), fixed to the wall above the door hood |
| `TavernFront_SignNight.png` | 116x13 | the board as its two lamps light it after dark |
| `TavernFront_Bench.png` (+ `.json`) | 480x60, 8x1 cells of 60x60 | the outside bench (the wharf bench, re-baked flat) |
| `InteriorProp_barCounter.png` | 608x72, 8x1 cells of 76x72 | bar counter, walnut with a butcher-block top, 2.2 x 0.62 m, 0.9 m high |
| `InteriorProp_backShelf.png` | 400x77, 8x1 cells of 50x77 | back-bar shelf, walnut, 1.46 m wide, 1.7 m high |
| `InteriorProp_stool.png` | 128x24, 8x1 cells of 16x24 | stool, oak, 0.47 m seat |
| `InteriorProp_roundTable.png` | 352x42, 8x1 cells of 44x42 | round table, oak, 1.24 m across |
| `InteriorProp_wallLamp.png` | 168x53, 8x1 cells of 21x53 | brass wall lamp on an iron bracket, unlit |
| `InteriorProp_wallLamp_lit.png` | 168x53, 8x1 cells of 21x53 | the same, wick burning |
| `InteriorProps_tavern.json` | | sidecar for the four rig-baked props: cells, crop, pivots, footprints, rig options |
| `contact_tavern_1x.png` / `_4x.png` | 720x1333 / 2880x5332 | contact sheet beside LeBlanc's general store (see below) |

## How it was made (the project's own way)

- **The exterior is not painted by hand.** It is the village's house rig (`docs/art/rigs/village-return/houses-kit/Art/houseIsoRig.js`,
  drawn through `CoastalPass`, which never dithers), run in node's V8 exactly as `BuildingRigBaker` runs it in the
  editor (ADR 0021): same load order, same 8 facings, same union crop with 1 px padding, same 2048 cap, same pivot, same
  L2 channel packing. `bake_tavern.mjs --prove` first re-bakes the committed general store (albedo, mask, normal,
  emit), the committed table prop and the committed wharf bench and refuses to write anything unless every byte matches.
- **Rig options** (one building, one entry):
  `{era:'plain',shape:'gable',siding:'shingle',body:'greyShingle',roof:'asphaltBrown',size:0.6,windows:'twoOverTwo',winDensity:0.75,attic:'gable',porch:'none',upperWindows:false,dormers:0,chimneys:1,shutters:'none',doorPaint:'red',stovepipe:true,roofPatches:3,weather:0.6}`.
  An eave-door gable with no porch and no upper windows. That leaves a clear band of shingle between the gutter and
  the door hood (rows 283-306 of the door-facing cell), so the board and its lamps sit **on the wall**, over the door,
  never floating. Weathered grey shingle, a patched brown roof, a red door, a stovepipe for the taproom stove.
- **Props** come from the interior prop rig (`docs/art/rigs/interiorPropRig.js`), baked as `InteriorRigBaker` does.
- **Windows at night.** The shell's `_emit` sheet lights the windows in the game, bound like every village house's.
  The tavern's hours pick which storey glows by the byte's source: the ground floor's sources (kitchen, parlour, hall,
  porch) while the bar's lamps are lit, the upper storey's (3) while the flat is lit. `TavernFront_WindowsLit.png` and
  `TavernFront_UpperWindowsLit.png` (`make_tavern_lit_windows.py`) are no longer used by the store front; the two
  pictures over the emitter would have doubled the glow.
- **Flat tones (re-baked after the 12-05 ruling).** The house rig, the room kit and the prop rig now draw flat stepped
  tones by default: no ordered dither, no speckle, and the near-black keyline becomes a ring one step darker than the
  surface it borders. The shell, both room sheets and nine prop sheets were re-baked from them verbatim; sizes, rects,
  pivots, light channels and metas did not move. Two exceptions: the **rug** keeps its earlier bake (`keepCommitted`),
  because the flat rig draws its weave as a one-pixel checker; the **bench** still takes the asserted `BAYER`
  substitution in the wharf decor rig (that rig has no flat switch yet). Alpha is unchanged everywhere.
- **Hand-drawn**: only the board (day, night) and the wall lamp (unlit, lit), by `make_tavern_pieces.py`, in colours
  that already exist in the repo (listed in its header). The lamp is drawn with the rig's KEY and then every KEY pixel
  is stepped by the same helper (`edge_step_png.py`, which needs node); `--outline` keeps the old keyline and
  reproduces the earlier sheets pixel for pixel.

```bash
git lfs pull --include="Assets/_Project/Art/Sprites/Buildings/Village/Village_generalStore*.png,Assets/_Project/Art/Sprites/Interiors/Props/InteriorProp_table.png,Assets/_Project/Art/Sprites/Wharf/Decor/bench.png,Assets/_Project/Art/Sprites/Buildings/Shops/StoreFront/*.png,Assets/_Project/Art/Sprites/Interiors/Props/InteriorProp_chair.png"
```

```bash
node docs/art/st-peters-tavern/bake_tavern.mjs --prove
```

```bash
python3 docs/art/st-peters-tavern/make_tavern_pieces.py
```

```bash
python3 docs/art/st-peters-tavern/make_contact_sheet.py
```

Node 16 or later and Python 3 with Pillow. No Unity, no dependencies to install.

### The front door swung open

```bash
node docs/art/st-peters-tavern/bake_tavern_door.mjs           # writes the strip
node docs/art/st-peters-tavern/bake_tavern_door.mjs --check   # proves, writes nothing
```

The house rig draws its own front door open (`houseIsoRig.js`, `openDoor`, asked for with the live look's
`doorOpen`, 0 shut to 1 open; shut, the rig draws exactly what it always drew). The bake first re-bakes the shell's
exterior cell (cell 2) shut and stops unless all four channels are byte for byte the committed sheets; then bakes the
door at 25, 50, 75 and 100 percent open and cuts every frame to the one rectangle the open door changes (34 x 48 px
at 235, 428 of the cell; fully opaque, so it covers the shut door it lies over). Out: `TavernDoor_Leaf.png` and its
`_mask`, `_normal`, `_emit` channels, four frames in a row, and `TavernDoor_Leaf.json` (frame size, the pivot that
lands each frame on the shell's door, the openness of each). Only the tavern door bake supplies a painted room behind the open leaf. It draws the floorboards,
shelf, stool and glowing sconce through the house rig's own polygon routine. The stamped house rig and other
buildings keep their original hall. The check compares all four open strip PNGs in both output directories. In the editor,
`Hidden Harbours/World/St Peters Tavern/Front Door (dry run)` then `(apply)` (`StPetersTavernDoor`) imports the strip
and stands it on the tavern prefab.

## Reused instead of redrawn

Every furniture and room-kit piece was checked first (`docs/art/home-furniture-audit.md`, `Interiors.json`, the prop
rig's catalogue, `Sprites/Fixtures`, the store front, the wharf decor).

| Need | Reused | Notes |
|---|---|---|
| gooseneck lamps over the board | `StoreFront_LampLeft.png` / `_LampRight.png` | unchanged; hung over the board's ends the way they hang over LeBlanc's |
| stove | `Sprites/Fixtures/Fixture_stove.png` | the existing cook stove; the tavern's stovepipe is drawn by the house rig |
| hearth | the room kit's `hearth:true` option | no new hearth art |
| side tables, chairs | `InteriorProp_table.png`, `InteriorProp_chair.png` | as committed |
| outside bench | the wharf bench (`Wharf/Decor/bench.png`, `wharfDecorRig.js` 'bench') | same model and recipe, re-baked without its dither |
| bar counter, back shelf, stool, round table | the prop rig's own catalogue entries `counter`, `shelf`, `stool`, `roundTable` | existing definitions, baked for the first time |
| door, entry hood, lantern post, downspout, rain barrel, stovepipe, roof patches | the house rig | all part of the building bake |

Checked and not used: bed, dresser and sea chest (home pieces); the store's displays (buoy rack, potato crate, bucket
stand), which belong to a shop. **No wall lamp existed** in the interior set (the audit lists only five baked props:
no lamps, shelves or rugs), so the lamp is new.

## Import steps (for the local team, in the editor)

1. **Exterior.** Either copy the four `Village_stPetersTavern*.png` into `Assets/_Project/Art/Sprites/Buildings/Village/`,
   or (better) add a `stPetersTavern` build to the village building kit with the rig options above and bake there. The
   Node bake reproduces the kit's committed general-store sheets byte for byte, so the kit should write these same
   bytes for these options. That is expected, not verified in the editor. If copying, match
   `Village_generalStore.png`'s import settings: Sprite (Multiple), 32 px per unit, Point filter, no mipmaps, max size
   2048, alpha is transparency. Slice a 4x2 grid of 424x459 cells with a custom pivot of (212,325) px from the cell's
   top-left, i.e. Unity (0.5, 0.29194). `_emit` is linear (sRGB off), single channel R8, alpha not transparency;
   `_mask` / `_normal` are linear. Then add the entry to `Buildings.json` through the kit, not by hand.
2. **Place it** in the St Peters region scene (scene per region, prefab authored), with its interior (`BuildingInterior`)
   and the room kit's `hearth:true`.
3. **Store front data.** One new `StoreFrontDef` asset in `Data/Resources/StoreFronts/` (one entity, one file), modelled
   on `StPetersGeneralStoreFront.asset`:
   - `Id: storefront.st_peters_tavern`, `BuildingName`: the tavern's GameObject name.
   - `OpensHour: 12`, `ClosesHour: 24`. `IsOpenAt` is "from the opening hour up to, not including, the closing
     hour", so `ClosesHour: 0` would never open.
   - `front.sign`: `TavernFront_Sign`, Offset **(0, 0.5625)**, NightSprite `TavernFront_SignNight`,
     `HideWhileInside: 1`, `OnlyWhileOpen: 0`.
   - `front.sign_lamp_left`: `StoreFront_LampLeft`, Offset **(-0.8125, 0.9375)**, `Glows: 1`, GlowOffset (0.109, 0.016),
     `HideWhileInside: 1`.
   - `front.sign_lamp_right`: `StoreFront_LampRight`, Offset **(0.8125, 0.9375)**, `Glows: 1`, GlowOffset (-0.109, 0.016),
     `HideWhileInside: 1`.
   - `front.bench`: `TavernFront_Bench` (cell 0, square to the camera on the door-facing view), Offset
     **(2.3125, -2.59)** (on the ground in front of the foundation, under the right-hand window, clear of the lantern
     post), `HideWhileInside: 0`, `OnlyWhileOpen: 0`.
   - Sorting orders by the village's Y-sort rule as the store's are (sign under its lamps).

   These offsets were measured on the door-facing cell. The sign's bottom sits on row 307: 18 px over the building's
   ground point, in the clear shingle band, with its top under the gutter's shadow line at row 282. The lamps' feet
   are on row 295, so the bulbs come down over the board's top row, as at LeBlanc's.
4. **Sprites for the front.** `TavernFront_Sign` and `_SignNight`: Sprite (Single), 32 px per unit, Point, no mipmaps,
   pivot bottom centre (0.5, 0), like `StoreFront_Sign.png`. `TavernFront_Bench`: Sprite (Multiple), 8x1 cells of
   60x60, pivot (30,42) px from the top-left = (0.5, 0.3), like `Wharf/Decor/bench.png`.
5. **Interior props.** Copy the `InteriorProp_*.png` into `Assets/_Project/Art/Sprites/Interiors/Props/` with
   `InteriorProp_table.png`'s import settings (Sprite Multiple, 32 px per unit, Point, no mipmaps, max 2048). Slice
   8x1 at the cell sizes and pivots in `InteriorProps_tavern.json`. Unity's pivot is (pivotX/cellW, (cellH-pivotY)/cellH).
   For the wall lamp: cells 21x53, pivot (0.5, 0). Its pivot is the floor point under the wall plate, so place it
   against the wall like a wall-hung piece. **Do not re-bake these four in the editor's interior baker**: it would put
   the dither back.
6. **Lay out the taproom**: bar counter with the back shelf against the wall behind it, stools along the counter,
   round tables with the existing chairs, the stove (or the hearth), wall lamps lit after dark.

## What could not be verified here

This container has no Unity, no GPU and no C# toolchain, so the game and its tests were not run. Nothing here was
seen in-engine. Unverified:

- how the sheets look under the game's lighting, night grade and lamp glow. The night half of the contact sheet is a
  flat preview: albedo times a cool tint, emit levels lit warm. It is not the shader.
- whether the village's L2 light path reads the new `_mask` / `_normal` / `_emit` exactly as it reads the store's (they are
  packed by the same law, ported and byte-proven on the store);
- the store-front offsets and sorting orders in the scene;
- whether a content test requires a `StoreFrontDef` to have a `ShopId` with matching island shelves. The tavern sells
  nothing yet. If one is required, it needs a shop entry or the test's say-so;
- whether interiors have a day/night swap for a prop. If not, choose the lit or unlit lamp per room;
- the slicing and pivots in the importer (they follow the sidecars; `tools/rig-recipes/check-slices.mjs` can hold
  them to the `.meta` once imported).

## What still reads wrong

- **The stool is a low table stool (0.47 m seat), not a bar-height stool.** The prop rig's `stool` has no height
  option, and the rig sources are the art director's. A bar stool needs a new rig piece, or a `stool` height option.
- **The roof reads busier than the store's metal roof**: weather 0.6 plus three patches on the asphalt shingle. It
  matches the sage cottage's asphalt roof (weather 0.55) more than the store's. Lower `weather` if it reads too dirty
  in game.
- **43 of the exterior's 107 colours do not occur in the 16 committed village sheets.** They are the rig's own
  `greyShingle` siding ramp (and its relit steps and the red door's shade), which no committed village building uses
  yet. Every colour comes from the house rig's ramps; none was picked by hand.
- **The existing table and chair still carry the prop rig's dither**, so next to the new flat pieces they look slightly
  grainier. That is pre-existing and was left alone.
- **The wall lamp is tiny** (8 px across, true to 0.24 m). It reads as a lamp at 1x, but only just. The lit sheet
  carries the light; there is no glow sprite for it.
- **The board's lettering is 7 px high** in the hand of LeBlanc's board. TAVERN reads at 1x; the V and N are the least
  certain glyphs.

## Occupied places in St Peters

A drink is part of the villager's pose. No sale, inventory change or save entry occurs. The tavern admits no pets. Only the hearth flickers.

Set DrinkRestState on the activity to a clip whose first frame has a resting vessel. The seated activities use drinkSeated for the pewter mug, the standing customer uses drinkStanding for stoneware. The round table and booth set their own grip points and height corrections. DrinkSortRungs clears the furniture at the seat's sort point. Leave DrinkRestState empty elsewhere.

The presenter uses one mesh for the whole visit. SipEveryTurns schedules one cycle of SipState with an offset from the villager's key. Other turns keep the weighted choices, including quiet turns and gestures that follow the band. The right hand targets the adjusted grip after the pose blend. No drink is spawned on the furniture prefab.

For a four-place camera check, run TavernLifeBeatPlatePlayTests with `-tavernLifeBeatPlates <output> -drinkTable yes`. The fixture lends the door table two extra places and restores the stations and routines after capture.
