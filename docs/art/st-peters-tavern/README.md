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
| `TavernFront.json` | | the front's data: every piece's offset, the era (rustic), the two board lamps with their light points, kind and colour, hours, no shop id |
| `TavernFront_Bench.png` (+ `.json`) | 480x60, 8x1 cells of 60x60 | the outside bench (the wharf bench, re-baked clean) |
| `InteriorProp_barCounter.png` | 608x72, 8x1 cells of 76x72 | bar counter, walnut with a butcher-block top, 2.2 x 0.62 m, 0.9 m high |
| `InteriorProp_backShelf.png` | 400x77, 8x1 cells of 50x77 | back-bar shelf, walnut, 1.46 m wide, 1.7 m high |
| `InteriorProp_barStool.png` | 144x30, 8x1 cells of 18x30 | **bar stool**, oak, 0.76 m seat (new piece) |
| `InteriorProp_stool.png` | 128x24, 8x1 cells of 16x24 | low stool, oak, 0.47 m seat, for the tables |
| `InteriorProp_roundTable.png` | 352x42, 8x1 cells of 44x42 | round table, oak, 1.24 m across |
| `InteriorProp_wallLamp.png` (+ `.json`) | 168x53, 8x1 cells of 21x53 | brass wall lamp on an iron bracket, drawn unlit; its sidecar gives the light point per cell |
| `InteriorProps_tavern.json` | | sidecar for the five rig-baked props: cells, crop, pivots, footprints, rig options, lone-texel counts |
| `contact_tavern_1x.png` / `_4x.png` | 720x1333 / 2880x5332 | contact sheet beside LeBlanc's general store (see below) |

## The look rules, and how each piece meets them

The owner's rulings of 12-05: no dark outline on anything; flat tones with no dots of any kind (texture carried by flat
shapes two pixels or larger, never single pixels); the night picture carries warm window glass only, and the game lights
every lamp; sign letters one art pixel per pixel. Rounds 5 to 7 (12-05): every lamp carries its kind and colour in the
data, and signs and lamps follow the building's era. The tavern is **rustic**: a painted board lit by warm lamps, no
neon, no backlit box, no LED or metal halide, and no glow sprite.

- **Flat tones, no outline, from the shared rigs.** Since main `d92b2fa9` the house rig, its coastal pass and the
  interior prop rig draw flat stepped tones themselves: no dither, no speckle, and in place of the near-black keyline
  a ring one tone darker than the surface it borders, as on the village's re-baked table and chair. The exterior and
  the props are those rigs' own output, so they match their neighbours, and a local re-bake changes nothing. The wall
  lamp is drawn without an outline; glass, brass and iron part by tone. The board has no dark border: a two-texel
  wood frame, lit top and left, shaded bottom and right.
- **No dots.** No scattered single pixels as texture. Lone texels (no same-colour neighbour in any of eight
  directions), counted per sheet in the sidecars: the exterior 1 (the village's re-baked buildings keep 5 to 7 each);
  props 0 to 8, except the back shelf's 61, which sit on its silhouette where the darker ring breaks along a stepped
  diagonal (the committed table has 64 the same way). The hand-drawn board and wall lamp, and the bench, have no texel
  without a 4-neighbour of its own colour; `make_tavern_pieces.py` refuses to write one that has.
- **Night.** `_emit` holds window glass in two flat levels (18 and 25 of 31) and nothing else. The lantern post's lamp
  (emit source 5, 175 texels across the five facings that show it) is **left out**, and its position is recorded per
  cell in `Village_stPetersTavern.json` (`anchors[].lamp`). The two gooseneck lamps over the board are lit by the game
  (`Glows: 1`), and their light points are in `TavernFront.json`. The wall lamp is drawn unlit, with its flame point
  per cell in `InteriorProp_wallLamp.json`.
- **Era: rustic.** An old St Peters building, so the board stays a painted board with no night picture and no glow
  sprite, and its light is warm and old. The era is recorded as `"era": "rustic"` in `TavernFront.json`,
  `Village_stPetersTavern.json` and `InteriorProp_wallLamp.json`, next to the lamp data. `litSigns` is empty: nothing
  is lit from within. There is no patio in this kit, so no string lights (`stringLights` is empty).
- **Lamp kind and colour**, in each lamp's data entry; no light is painted:

  | Lamp | Kind | Colour | Where it is recorded |
  |---|---|---|---|
  | two gooseneck lamps over the board | incandescent | `#ffd694`, the store's lamps | `TavernFront.json` `lamps.signLamps` |
  | lantern post by the door | flame (a hung oil lantern) | `#ff7e00` (the `HungLantern` preset's 1800 K), reach 3.4 m, dusk to closing, as the general store's doorstep lantern | `Village_stPetersTavern.json` `lampLight` |
  | wall lamp, taproom | flame (a brass oil lamp) | `#ff7e00` | `InteriorProp_wallLamp.json` `kind`, `colour`, `glow` |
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
  1. *The bar stool* is a new catalogue entry, `barStool`, injected into the prop rig by asserted text substitution
     (it must occur exactly once, or nothing is baked): built from the rig's own primitives and wood ramp (four legs, a
     square of rungs, a 12-sided seat at 0.76 m). The rig's own `stool` is not touched, and every catalogue prop is
     checked to bake byte for byte as the rig as committed bakes it. Round 2 of the owner's answers: the bar stool goes
     into the furniture rig locally; its builder's text is `BAR_STOOL_FN` in the script.
  2. *The bench* comes from the wharf decor rig, which is not on flat tones yet. It keeps its asserted substitutions
     (no dither, no depth-edge line, no weathering speckle) and a merge of same-colour shapes under 3 texels into their
     neighbours (`mergeSmallShapes`); alpha never changes. The sheet is unchanged since it was first committed.
  3. *The lantern post's lamp* is left out of `_emit` (see Night above). The general store in the proof keeps its own.
  Before main `d92b2fa9` the exterior and the props also took a clean-up here (dither and keyline substituted out,
  and every same-colour shape under 3 texels merged: 62,344 texels on the house alone). With the shared fix on main
  that clean-up was removed, as the owner's answers asked.
- **Hand-drawn**: only the board and the wall lamp, by `make_tavern_pieces.py`, in colours that already exist in the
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
   **Do not re-bake the tavern in the kit's baker** while the kit still writes the lantern post's lamp into `_emit`:
   albedo, mask and normal would come out the same, but the emit would carry the lit lamp again.
2. **Place it** in the St Peters region scene (scene per region, prefab authored), with its interior (`BuildingInterior`)
   and the room kit's `hearth:true`.
3. **Store front data.** One new `StoreFrontDef` asset in `Data/Resources/StoreFronts/` (one entity, one file), modelled
   on `StPetersGeneralStoreFront.asset`, from `out/TavernFront.json`:
   - `Id: storefront.st_peters_tavern`, `BuildingName`: the tavern's GameObject name. **No `ShopId`**: the tavern sells
     nothing yet.
   - `OpensHour: 12`, `ClosesHour: 24`. `IsOpenAt` is "from the opening hour up to, not including, the closing
     hour", so `ClosesHour: 0` would never open.
   - `front.sign`: `TavernFront_Sign`, Offset **(0, 0.5625)**, **no NightSprite** (a rustic painted board: its lamps
     light it), `HideWhileInside: 1`, `OnlyWhileOpen: 0`.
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
4. **Sprites for the front.** `TavernFront_Sign`: Sprite (Single), 32 px per unit, Point, no mipmaps, pivot bottom
   centre (0.5, 0), like `StoreFront_Sign.png`. `TavernFront_Bench`: Sprite (Multiple), 8x1 cells of 60x60, pivot
   (30,42) px from the top-left = (0.5, 0.3), like `Wharf/Decor/bench.png`.
5. **Interior props.** Copy the `InteriorProp_*.png` into `Assets/_Project/Art/Sprites/Interiors/Props/` with
   `InteriorProp_table.png`'s import settings (Sprite Multiple, 32 px per unit, Point, no mipmaps, max 2048). Slice
   8x1 at the cell sizes and pivots in `InteriorProps_tavern.json`. Unity's pivot is (pivotX/cellW, (cellH-pivotY)/cellH).
   For the wall lamp: cells 21x53, pivot (0.5, 0). Its pivot is the floor point under the wall plate, so place it
   against the wall like a wall-hung piece, and put a light at its flame point (`InteriorProp_wallLamp.json`).
   The four catalogue props re-bake to the same bytes in the editor's interior baker; the bar stool needs its builder
   in the rig first.
6. **Lay out the taproom**: bar counter with the back shelf against the wall behind it, bar stools along the counter,
   round tables with the low stools and the existing chairs, the stove (or the hearth), wall lamps lit after dark.

## What could not be verified here

This container has no Unity, no GPU and no C# toolchain, so the game and its tests were not run, and no test result
is claimed. Nothing here was seen in-engine. Unverified:

- how the sheets look under the game's lighting, night grade and lamp glow. The night half of the contact sheet is a
  flat preview: albedo times a cool tint, emit levels lit warm, cyan crosses where the game would
  light a lamp. It is not the shader.
- whether the village's L2 light path reads the new `_mask` / `_normal` / `_emit` exactly as it reads the store's (they are
  packed by the same law, ported and byte-proven on the store);
- whether the board reads at night between its two lamps (each lights 1.25 m around its bulb; the board is 3.5 m
  wide). If its middle is too dark, raise the lamps' range in the store-front data rather than paint it lit;
- the store-front offsets and sorting orders in the scene;
- whether interiors can light a wall lamp at a point (the lamp is drawn unlit and carries no lit sheet now);
- the slicing and pivots in the importer (they follow the sidecars; `tools/rig-recipes/check-slices.mjs` can hold
  them to the `.meta` once imported).

## What still reads wrong

- **The walnut pieces read darker-edged than the oak ones.** The prop rig's ring (one tone darker than the surface it
  borders) and its depth-edge line (two tones darker) are a shared rig rule; on the dark walnut ramp of the bar counter
  and back shelf they come close to the darkest walnut, so those two read more outlined than the oak table and chair.
  It is the rig's own output and was not changed here.
- **The reused gooseneck lamps are the committed store-front sprites** and keep whatever edge they have; they were not
  redrawn.
- **42 of the exterior's 101 colours do not occur in the 16 committed village sheets.** They are the rig's own
  `greyShingle` siding ramp (and its relit steps and the red door's shade), which no committed village building uses
  yet. Every colour comes from the house rig's ramps; none was picked by hand.
- **The wall lamp is tiny** (11 px across with its bracket, true to 0.24 m). It reads as a lamp at 1x, but only just.
- **The ampersand is the least certain glyph**: drawn so every stroke runs through its neighbours, it reads as "&" in
  context but is closer to an 8 with a tail on its own.
