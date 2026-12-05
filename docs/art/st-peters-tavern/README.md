# St Peters tavern: source art

**The Dory & Lantern**: a small, weathered North Atlantic tavern for St Peters, open noon to midnight, where the village
gathers in the evening (P3 Living Working Coast). This folder is **source art for the local team to import**. Nothing
here touches a scene, prefab, Def asset or C#.

## What is here

| File (in `out/`) | Size | What it is |
|---|---|---|
| `Village_stPetersTavern.png` | 1696x918, 4x2 cells of 424x459 | the exterior, 8 facings (cell i = +45 deg x i), day albedo |
| `Village_stPetersTavern_emit.png` | 1696x918, R8 | the **night picture**: warm window glass only, in two flat levels (byte = source x 32 + level) |
| `Village_stPetersTavern_mask.png` | 1696x918, RGBA | L2 light mask: key, rim, depth, coverage |
| `Village_stPetersTavern_normal.png` | 1696x918, RGBA | L2 normals |
| `Village_stPetersTavern.json` | | sidecar: pivot (212,325), anchors (door, ridge, chimney, stovepipe, **lantern-post lamp**) per cell, footprint 7.44 x 9.52 m, the rig options |
| `TavernFront_Sign.png` | 113x13 | the name board, **THE DORY & LANTERN**, fixed to the wall above the door hood |
| `TavernFront_SignGlow.png` | 113x13 | the board's **glow sprite**: clear but for the cream letters and marks, flat, same rect and pivot |
| `TavernFront.json` | | the front's data: every piece's offset, the lit sign's data, the two board lamps with their light points, type and colour, hours, no shop id |
| `TavernFront_Bench.png` (+ `.json`) | 480x60, 8x1 cells of 60x60 | the outside bench (the wharf bench, re-baked clean) |
| `InteriorProp_barCounter.png` | 592x70, 8x1 cells of 74x70 | bar counter, walnut with a butcher-block top, 2.2 x 0.62 m, 0.9 m high |
| `InteriorProp_backShelf.png` | 384x75, 8x1 cells of 48x75 | back-bar shelf, walnut, 1.46 m wide, 1.7 m high |
| `InteriorProp_barStool.png` | 128x28, 8x1 cells of 16x28 | **bar stool**, oak, 0.76 m seat (new piece) |
| `InteriorProp_stool.png` | 112x22, 8x1 cells of 14x22 | low stool, oak, 0.47 m seat, for the tables |
| `InteriorProp_roundTable.png` | 336x40, 8x1 cells of 42x40 | round table, oak, 1.24 m across |
| `InteriorProp_wallLamp.png` (+ `.json`) | 168x53, 8x1 cells of 21x53 | brass wall lamp on an iron bracket, drawn unlit; its sidecar gives the light point per cell |
| `InteriorProps_tavern.json` | | sidecar for the five rig-baked props: cells, crop, pivots, footprints, rig options, what the clean bake changed |
| `contact_tavern_1x.png` / `_4x.png` | 720x1327 / 2880x5308 | contact sheet beside LeBlanc's general store (see below) |

## The look rules, and how each piece meets them

The owner's rulings of 12-05: no dark outline on anything; flat tones with no dots of any kind (texture carried by flat
shapes two pixels or larger, never single pixels); the night picture carries warm window glass only, and the game lights
every lamp; sign letters one art pixel per pixel. Round 5 (12-05): lit signs glow in the game at night in their own
colours, from a flat glow sprite; every lamp carries its type and colour in the data.

- **No outline.** The prop rig always draws a 1 px near-black keyline (`#1a1c22`); the clean bake drops it (and the
  dark line the rig draws along every depth step). The wall lamp is redrawn without one; glass, brass and iron part by
  tone. The board has no dark border: a two-texel wood frame, lit top and left, shaded bottom and right.
- **No dots.** Every sheet here has **zero** opaque texels without a 4-neighbour of their own colour. The bakes and
  `make_tavern_pieces.py` check that and refuse to write a sheet that fails it.
- **Night.** `_emit` holds window glass in two flat levels (18 and 25 of 31) and nothing else. The lantern post's lamp
  (emit source 5, 175 texels across the five facings that show it) is **left out**, and its position is recorded per
  cell in `Village_stPetersTavern.json` (`anchors[].lamp`). The two gooseneck lamps over the board are lit by the game
  (`Glows: 1`), and their light points are in `TavernFront.json`. The wall lamp is drawn unlit, with its flame point
  per cell in `InteriorProp_wallLamp.json`.
- **The board's glow.** The board is a painted board lit by its two gooseneck lamps, so what glows is the pale paint
  they light: the cream letters and the two painted marks. `TavernFront_SignGlow.png` is the board with everything
  else made clear (272 texels, `#ece2c6` and `#d4c6a4`, flat). It has no halo, no falloff, and no light on the red
  field, the frame or the wall; the game adds the bloom and the cast light. Its data is `litSigns` in
  `TavernFront.json`: id `sign.st_peters_tavern`, its colours, a small cast light (`#ffd694`, 1 m, strength 0.3), and
  on at night.
- **Lamp colour by type**, in each lamp's data entry; no light is painted:

  | Lamp | Type | Colour | Where it is recorded |
  |---|---|---|---|
  | two over the board | incandescent shop lamp (gooseneck) | `#ffd694`, the store's lamps | `TavernFront.json` `lamps.signLamps` |
  | lantern post by the door | hung lantern, oil flame | `#ff7e00` (the `HungLantern` preset's 1800 K), reach 3.4 m, dusk to closing, as the general store's doorstep lantern | `Village_stPetersTavern.json` `lampLight` |
  | wall lamp, taproom | oil lamp, flame | `#ff7e00` | `InteriorProp_wallLamp.json` `type`, `colour`, `glow` |
- **Letters.** THE DORY & LANTERN in the 7-row sign-painter's hand of LeBlanc's board, one art pixel per pixel. The board
  was widened to fit the name (113 px, 3.53 m); no glyph was scaled.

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
- **Where the tavern bake departs from the editor's bakers**, all in `bake_tavern.mjs`, none in a rig file:
  1. *Props and bench, clean.* The prop rig and the wharf rig are run from their committed sources with asserted text
     substitutions (each must occur exactly once, or nothing is baked): the 4x4 dither threshold held at one half (each
     texel takes the nearer ramp step); no dark depth-edge line; no weathering speckle (the weather's grime tint on the
     ramps stays); and, in the prop rig, no keyline. Alpha changes only where the keyline was.
  2. *The bar stool* is a new catalogue entry, `barStool`, injected the same way: built from the prop rig's own
     primitives and wood ramp (four legs, a square of rungs, a 12-sided seat at 0.76 m). The rig's own `stool` is not
     touched. If the art director wants it in the rig itself, the builder's text is `BAR_STOOL_FN` in the script.
  3. *Small shapes merged.* After the rig, any same-colour shape smaller than 3 texels takes the colour of the shape it
     borders most (`mergeSmallShapes`); alpha never changes. On the props and bench this catches a facet's tone step
     landing on one texel. On the house it is the big one: **the house rig's shingle and siding courses break into single
     and paired texels where a slope is foreshortened** (37,964 single texels across the eight facings, almost all on the
     diagonal facings' far roof slope). The rig's `weather` option does not change that count (37,964 at weather 0.6
     and at 0; `roofPatches: 0` takes it to 37,462), so lowering the roof weathering cannot remove it. The merge
     re-tones 62,344 texels and leaves none.
  4. *The lantern post's lamp* is left out of `_emit` (see Night above). The general store in the proof keeps its own.
- **Hand-drawn**: only the board (and its glow sprite, cut from it) and the wall lamp, by `make_tavern_pieces.py`, in colours that already exist in the
  repo (listed in its header). It also writes `TavernFront.json` and `InteriorProp_wallLamp.json`.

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

Node 16 or later and Python 3 with Pillow. No Unity, no dependencies to install. Every output is the same bytes on a
re-run.

## Reused instead of redrawn

Every furniture and room-kit piece was checked first (`docs/art/home-furniture-audit.md`, `Interiors.json`, the prop
rig's catalogue, `Sprites/Fixtures`, the store front, the wharf decor).

| Need | Reused | Notes |
|---|---|---|
| gooseneck lamps over the board | `StoreFront_LampLeft.png` / `_LampRight.png` | unchanged; hung over the board's ends the way they hang over LeBlanc's, lit by the game |
| stove | `Sprites/Fixtures/Fixture_stove.png` | the existing cook stove; the tavern's stovepipe is drawn by the house rig |
| hearth | the room kit's `hearth:true` option | no new hearth art |
| side tables, chairs | `InteriorProp_table.png`, `InteriorProp_chair.png` | as committed |
| outside bench | the wharf bench (`Wharf/Decor/bench.png`, `wharfDecorRig.js` 'bench') | same model, recipe, crop and pivot, re-baked clean |
| bar counter, back shelf, low stool, round table | the prop rig's own catalogue entries `counter`, `shelf`, `stool`, `roundTable` | existing definitions, baked for the first time |
| door, entry hood, lantern post, downspout, rain barrel, stovepipe, roof patches | the house rig | all part of the building bake |

Checked and not used: bed, dresser and sea chest (home pieces); the store's displays (buoy rack, potato crate, bucket
stand), which belong to a shop. **No wall lamp and no bar-height stool existed**, so those two are new.

## Import steps (for the local team, in the editor)

1. **Exterior.** Copy the four `Village_stPetersTavern*.png` into `Assets/_Project/Art/Sprites/Buildings/Village/`.
   Match `Village_generalStore.png`'s import settings: Sprite (Multiple), 32 px per unit, Point filter, no mipmaps,
   max size 2048, alpha is transparency. Slice a 4x2 grid of 424x459 cells with a custom pivot of (212,325) px from the
   cell's top-left, i.e. Unity (0.5, 0.29194). `_emit` is linear (sRGB off), single channel R8, alpha not transparency;
   `_mask` / `_normal` are linear. Add the entry to `Buildings.json` through the kit with the rig options above.
   **Do not re-bake the tavern in the kit's baker** until the house rig's shingle speckle is fixed at its source: the
   kit would write the speckle and the lit lantern back. Mask and normal would come out the same; albedo and emit not.
2. **Place it** in the St Peters region scene (scene per region, prefab authored), with its interior (`BuildingInterior`)
   and the room kit's `hearth:true`.
3. **Store front data.** One new `StoreFrontDef` asset in `Data/Resources/StoreFronts/` (one entity, one file), modelled
   on `StPetersGeneralStoreFront.asset`, from `out/TavernFront.json`:
   - `Id: storefront.st_peters_tavern`, `BuildingName`: the tavern's GameObject name. **No `ShopId`**: the tavern sells
     nothing yet.
   - `OpensHour: 12`, `ClosesHour: 24`. `IsOpenAt` is "from the opening hour up to, not including, the closing
     hour", so `ClosesHour: 0` would never open.
   - `front.sign`: `TavernFront_Sign`, Offset **(0, 0.5625)**, **NightSprite `TavernFront_SignGlow`** (StoreFront shows
     it over the board from sunset to sunrise), `HideWhileInside: 1`, `OnlyWhileOpen: 0`. The glow wants an unlit or
     additive material so the night grade does not darken it; how the game blooms it is the lighting owner's call.
   - `front.sign_lamp_left`: `StoreFront_LampLeft`, Offset **(-1.71875, 0.9375)**, `Glows: 1`, GlowOffset (0.109, 0.016),
     GlowColor (1, 0.84, 0.58), range 1.25 m, intensity 1, `HideWhileInside: 1`.
   - `front.sign_lamp_right`: `StoreFront_LampRight`, Offset **(1.71875, 0.9375)**, `Glows: 1`, GlowOffset (-0.109, 0.016),
     the same glow, `HideWhileInside: 1`.
   - `front.bench`: `TavernFront_Bench` (cell 0, square to the camera on the door-facing view), Offset
     **(2.3125, -2.59)** (on the ground in front of the foundation, under the right-hand window, clear of the lantern
     post), `HideWhileInside: 0`, `OnlyWhileOpen: 0`.
   - Sorting orders by the village's Y-sort rule as the store's are (sign under its lamps).
   - The lantern post's lamp is part of the building, not the store front: light it at `anchors[].lamp` of the facing
     shown (cells 5-7 hide it behind the house), with a `LightPostDef` like the general store's doorstep lantern
     (`HungLantern`, reach 3.4, its `lampLight` entry).

   These offsets were measured on the door-facing cell (cell 2). The board's bottom sits on row 307: 18 px over the
   building's ground point, in the clear shingle band between the gutter (row 282) and the hood's ridge, clear of the
   window heads (row 332). The lamps hang 1.5 px in from the board's ends with their feet one row over its top.
4. **Sprites for the front.** `TavernFront_Sign` and `TavernFront_SignGlow`: Sprite (Single), 32 px per unit, Point,
   no mipmaps, pivot bottom centre (0.5, 0), like `StoreFront_Sign.png`. `TavernFront_Bench`: Sprite (Multiple), 8x1 cells of 60x60, pivot
   (30,42) px from the top-left = (0.5, 0.3), like `Wharf/Decor/bench.png`.
5. **Interior props.** Copy the `InteriorProp_*.png` into `Assets/_Project/Art/Sprites/Interiors/Props/` with
   `InteriorProp_table.png`'s import settings (Sprite Multiple, 32 px per unit, Point, no mipmaps, max 2048). Slice
   8x1 at the cell sizes and pivots in `InteriorProps_tavern.json`. Unity's pivot is (pivotX/cellW, (cellH-pivotY)/cellH).
   For the wall lamp: cells 21x53, pivot (0.5, 0). Its pivot is the floor point under the wall plate, so place it
   against the wall like a wall-hung piece, and put a light at its flame point (`InteriorProp_wallLamp.json`).
   **Do not re-bake these in the editor's interior baker**: it would put the outline and the dither back, and it has
   no bar stool.
6. **Lay out the taproom**: bar counter with the back shelf against the wall behind it, bar stools along the counter,
   round tables with the low stools and the existing chairs, the stove (or the hearth), wall lamps lit after dark.

## What could not be verified here

This container has no Unity, no GPU and no C# toolchain, so the game and its tests were not run, and no test result
is claimed. Nothing here was seen in-engine. Unverified:

- how the sheets look under the game's lighting, night grade and lamp glow. The night half of the contact sheet is a
  flat preview: albedo times a cool tint, emit levels lit warm, the board's glow sprite laid over its tinted board, cyan
  crosses where the game would light a lamp. It is not the shader.
- whether the village's L2 light path reads the new `_mask` / `_normal` / `_emit` exactly as it reads the store's (they are
  packed by the same law, ported and byte-proven on the store);
- how the board's glow sprite reads with the game's bloom and night grade, and which material it needs;
- the store-front offsets and sorting orders in the scene;
- whether interiors can light a wall lamp at a point (the lamp is drawn unlit and carries no lit sheet now);
- the slicing and pivots in the importer (they follow the sidecars; `tools/rig-recipes/check-slices.mjs` can hold
  them to the `.meta` once imported).

## What still reads wrong

- **The roof is mottled, not dotted.** With singles and pairs merged, the far roof slope on the diagonal facings reads as
  blotchy weathered shingle in 3 px and larger shapes. The real fix is in the house rig, which would remove the
  speckle from every village building at once (see the Status section of the pull request).
- **The existing table and chair still carry the prop rig's keyline and dither**, so next to the new pieces they look
  outlined and grainy. They are committed art outside this delivery and were left alone.
- **The reused gooseneck lamps are the committed store-front sprites** and keep whatever edge they have; they were not
  redrawn.
- **42 of the exterior's 101 colours do not occur in the 16 committed village sheets.** They are the rig's own
  `greyShingle` siding ramp (and its relit steps and the red door's shade), which no committed village building uses
  yet. Every colour comes from the house rig's ramps; none was picked by hand.
- **The wall lamp is tiny** (11 px across with its bracket, true to 0.24 m). It reads as a lamp at 1x, but only just.
- **The ampersand is the least certain glyph**: drawn so every stroke runs through its neighbours, it reads as "&" in
  context but is closer to an 8 with a tail on its own.
