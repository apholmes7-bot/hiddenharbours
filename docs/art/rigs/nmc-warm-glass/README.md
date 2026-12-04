# Nine Mile Creek warm glass: lit window panes at night

A lit pane used to read as one flat pale block. This kit holds **the warm-glass rule** that every night picture follows
(written out exactly below), the one module that paints it (`warmGlass.cjs`), and the `_glow` overlays it baked for every
Nine Mile Creek building on `main` that has window glass.

Node 18+, built-ins only. No Unity, no browser. Run from the repository root:

```
node docs/art/rigs/nmc-warm-glass/bake.cjs                  # every overlay, its .meta, glow.manifest.json, sources.json (~2 min)
node docs/art/rigs/nmc-warm-glass/checks/check-kit.cjs      # the look rules and the warm-glass rule, from the pixels
node docs/art/rigs/nmc-warm-glass/checks/check-kit.cjs --rebake   # also re-renders everything and requires it byte for byte
node docs/art/rigs/nmc-warm-glass/review/contact-sheet.cjs  # review/warm-glass-contact-sheet.png
```

The day pictures must be pulled from LFS first:
`git lfs pull --include="Assets/_Project/Art/Sprites/Buildings/NineMileCreek/*.png,Assets/_Project/Art/Sprites/NineMileCreek/SetPieces/*.png,Assets/_Project/Art/Sprites/NineMileCreek/Yard/*.png"`.

## Files

| File | What it is |
|---|---|
| `warmGlass.cjs` | The rule. `paint()` is the core; `glowOf()`, `fromPictures()` and `fromMask()` are the three ways in. |
| `lib/buildings.cjs` | The buildings on `main` with glass, and how each one is re-rendered through its own kit (four routes, below). |
| `lib/png.cjs` | PNG writer and reader (copied from the main street kit's `lib/host.cjs`, so nothing here depends on an open pull request). |
| `lib/meta.cjs` | The `.meta` of a `_glow` picture: the importer lock, one sprite per day sprite, same rect and pivot. |
| `bake.cjs` | Writes every `_glow.png`, its `.meta`, `glow.manifest.json` and `sources.json`. Same inputs, same bytes. |
| `checks/check-kit.cjs` | The checks (listed at the end). |
| `review/contact-sheet.cjs`, `review/warm-glass-contact-sheet.png` | The review sheet. |
| `glow.manifest.json` | Every overlay: size in px and metres, its sprites (rect, pivot), its cells, panes, steps and curtains/blinds. |
| `sources.json` | The sha256 of every script this kit loads (its own and the kits'), the bake records it reads, and every picture's pixels. |

## How another bake calls it (one line)

```js
const WG = require('../nmc-warm-glass/warmGlass.cjs');
const glow = WG.glowOf('grocery_8f3fde', nightRender);     // a light pass render { w, h, rgba, frame } (NmcStores: { ..., fr })
const glow = WG.fromPictures('grocery_8f3fde', day, night); // or two pictures { w, h, rgba } of one size, no tags
const glow = WG.fromMask('SetPiece_shed', w, h, mask, keys); // or a pane mask you already have (0 none, 1 window, 2 roof light)
// glow = { w, h, rgba, labels, panes, windows, unframed }; write glow.rgba as <day name>_glow.png beside the day picture
```

`glowOf` finds the panes from the light pass's own emitter tags (`gb.em`: `win`, `win:<anything>` is a window, `rooflight` a
roof light) and keys each window by its glass face id (`gb.fid`), so one window makes the same choice from every facing.
`fromPictures` needs no tags: a pane pixel is opaque in both pictures and lit at night (R >= 170, R >= G >= B, R - B >= 60). It
cannot tell a lamp lens from a pane, so it paints every lit run as a pane unless `o.isPane(box, px)` keeps some out. The
checks prove the two ways find the same panes on the community hall.

## The warm-glass rule

Every number here is a constant at the top of `warmGlass.cjs`; this section and that file must agree.

**1. A pane** is a 4-connected run of lit glass pixels inside its frame. Glazing bars and frames are not glass, so they cut a
window into panes, and they never enter the overlay: they stay as the day picture draws them, dark under the night.

**2. The ramp** is the light pass's own warm ramp (`CoastalPass.light.WARM` in `coastalPass.js`), so a pane sits in the same
light as every lamp lens the light pass draws. The overlay holds no other colour.

| Name | Hex | Used for |
|---|---|---|
| deep | `#5c3a1a` | a carried-over lamp pixel darker than half way (never in a pane) |
| shade | `#93602b` | a curtain or blind; the edge step of a dim pane (a roof light) |
| edge | `#c88b3d` | a lit pane's edge step, against its frame |
| mid | `#e6b35a` | a lit pane's middle step |
| centre | `#f6d68b` | a lit pane's warm centre |
| hot | `#fff0c2` | a carried-over lamp lens (never in a pane) |

**3. Steps.** For each pane pixel, `d` = its 4-neighbour (city-block) distance to the nearest pixel outside the pane (an edge
pixel has `d = 1`). `D` = the largest `d` in the pane (a w x h rectangle has `D = ceil(min(w, h) / 2)`).

- `D = 1` (a pane 1-2 px thick): **one step**, every pixel `mid`.
- `D = 2` (3-4 px thick): **two steps**, `d = 1` is `mid`, the rest `centre`.
- `D >= 3` (5 px and thicker): **three steps**, with `e = max(1, floor(D / 6))` and `m = max(1, floor(D / 3))`:
  `d <= e` is `edge`, `d <= e + m` is `mid`, the rest `centre`.

Bands across the thinnest direction of a pane t px thick (the same on both sides; the centre takes what is left):

| t (px) | D | steps | edge band (px) | mid band (px) | centre (px) |
|---|---|---|---|---|---|
| 1 | 1 | 1 | - | all | - |
| 2 | 1 | 1 | - | all | - |
| 3 | 2 | 2 | - | 1 | 1 |
| 4 | 2 | 2 | - | 1 | 2 |
| 5 | 3 | 3 | 1 | 1 | 1 |
| 6 | 3 | 3 | 1 | 1 | 2 |
| 7 | 4 | 3 | 1 | 1 | 3 |
| 8 | 4 | 3 | 1 | 1 | 4 |
| 9 | 5 | 3 | 1 | 1 | 5 |
| 10 | 5 | 3 | 1 | 1 | 6 |
| 11 | 6 | 3 | 1 | 2 | 5 |
| 12 | 6 | 3 | 1 | 2 | 6 |
| 13 | 7 | 3 | 1 | 2 | 7 |
| 14 | 7 | 3 | 1 | 2 | 8 |
| 16 | 8 | 3 | 1 | 2 | 10 |
| 18 | 9 | 3 | 1 | 3 | 10 |
| 20 | 10 | 3 | 1 | 3 | 12 |
| 24 | 12 | 3 | 2 | 4 | 12 |
| 30 | 15 | 3 | 2 | 5 | 16 |
| 36 | 18 | 3 | 3 | 6 | 18 |
| 40 | 20 | 3 | 3 | 6 | 22 |
| 48 | 24 | 3 | 4 | 8 | 24 |

Because the distance is city-block, the inner steps cut their corners on the diagonal: the centre reads as a soft rounded
glow, still in flat steps. Each step only ever meets the next one (never `edge` beside `centre`).

**4. Dim panes** (a roof light, which passes the work lights below at half): the same bands one ramp step darker,
`shade` / `edge` / `mid`. A dim pane never carries a curtain or blind.

**5. Windows.** Lit panes that share a glass face id, or whose boxes are at most **2 px** apart (one glazing bar), are one
window. A curtain or blind belongs to the window, so it crosses its bars (which stay dark).

**6. Which windows carry a curtain or blind** (deterministic, no randomness): `h = FNV-1a 32-bit of "<id>|<key>"`, where `id`
is the picture's name (the day picture's file name, e.g. `NmcWharf_shed_alma`, the same for all eight cells of a sheet) and
`key` is `f<face id>` (the window's smallest glass face id) or, with no tags, `<x0>,<y0>` (the window box's top-left pixel).

- `h % 16` in 0..4: **curtain** (5 in 16); in 5..8: **blind** (4 in 16); 9..15: plain glass (7 in 16).
- Curtain side: bit 4 of `h` (1 right, 0 left). On a window at least **16 px** wide, bit 5 set makes it a **parted pair**.
- Blind depth: `(h >>> 6) % 3` picks **1/4, 1/3 or 3/5** of the window's height.
- Sizes: a curtain needs a window at least 4 px wide and 5 px tall, a blind at least 3 wide and 4 tall; a smaller window
  stays plain glass. This is what happens to 1-2 px panes: one flat `mid` step, no curtain, no blind.

**7. The shapes**, both in the one `shade` tone (a darker warm band or drape; it replaces glass pixels only):

- *Curtain*: on each row, the curtain covers the first (left) or last (right) `cw` glass pixels of that row's span across the
  window, `cw = max(1, round(span x f))`, capped at `span - 2` (a parted half at `floor(span / 2) - 1`, and `f x 0.6`).
  On a window at least **12 px** tall and taller than wide, `f` follows a drape gathered at a tie-back: `f = 0.34` at the top
  narrowing to `0.18` at 60 % of the height, then `0.22` to the sill. Any other window gets a straight band, `f = 0.25`.
- *Blind*: on each column, the first `round(height x depth)` glass pixels from that column's top glass pixel.

**8. No lone pixel.** After colouring, a pane pixel whose four neighbours are all one other pane colour takes that colour
(a single-pixel centre in a 5 x 5 pane becomes `mid`, so that pane shows two steps).

**9. Unframed glass is left unlit.** A window sits in a wall, so every pixel around a real pane is opaque (true of every one
of the 1,704 lit panes baked here). A pane more than **1 in 10** of whose surrounding pixels (4-neighbours outside the pane, or
the picture's edge) are transparent is a sheet of glass hanging in the air, a kit defect: it is not painted, and the manifest
lists it. (The loose glass found here has 18 % to 100 % of its surround transparent.)

**10. Lamp lenses** and other lit emitters that are not glass are carried into the overlay in the two lamp tones only: the
nearest of `hot` and `deep` (in practice all `hot`). A lens never takes a pane tone, so it never reads as a pane's step.

## The overlays (all new files, beside their day pictures)

`<day name>_glow.png` holds only the pixels the lights change at night (the warm-glass panes and the lamp lenses), alpha 0
or 255, transparent everywhere else, at the day picture's exact size. It is shown over the day picture from dusk to dawn.
Its `.meta` has one sprite per day sprite with the **same rect and pivot**, named `<day sprite name>_glow` (PPU 32, point
filter, uncompressed, no mipmaps). Every picture is 32 px per metre at scale 1.

| Overlay | Building | Size (px) | Size (m) | Cells | Pivot (px from top-left) | Panes | Steps |
|---|---|---|---|---|---|---|---|
| `Buildings/NineMileCreek/NmcFishPlant_exterior_glow.png` | the fish plant | 1653 x 788 | 51.656 x 24.625 | 1 | 785, 471 (the building's centre on the ground) | 49 | 39 three-step windows, 10 dim three-step roof lights |
| `Buildings/NineMileCreek/NmcCommunityHall_exterior_glow.png` | the community hall | 463 x 581 | 14.469 x 18.156 | 1 | 250, 386 (the building's centre on the ground) | 12 | 12 three-step |
| `NineMileCreek/SetPieces/SetPiece_officeTrailer_glow.png` | the harbourmaster's office | 2544 x 271 | 79.5 x 8.469 | 8 | per cell, the day sheet's (cell 4: 1407, 99) | 27 | 27 three-step |
| `NineMileCreek/SetPieces/SetPiece_restaurant_glow.png` | the restaurant | 3532 x 1330 | 110.375 x 41.563 | 8 | per cell (cell 4: 373, 880) | 64 | 62 three-step, 2 one-step |
| `NineMileCreek/SetPieces/SetPiece_fishMarket_glow.png` | the fish market | 2352 x 266 | 73.5 x 8.313 | 8 | per cell (cell 4: 1287, 122) | 3 | 2 three-step, 1 one-step |
| `Buildings/NineMileCreek/NmcWharf_shed_leo_glow.png` | Leo's shed | 3648 x 489 | 114 x 15.281 | 8 | per cell (cell 4: 2052, 344) | 96 | 96 three-step |
| `Buildings/NineMileCreek/NmcWharf_shed_marie_glow.png` | Marie's shed | 2512 x 362 | 78.5 x 11.313 | 8 | per cell (cell 4: 1413, 261) | 96 | 96 three-step |
| `Buildings/NineMileCreek/NmcWharf_shed_yvette_glow.png` | Yvette's shed | 2896 x 381 | 90.5 x 11.906 | 8 | per cell (cell 4: 1629, 265) | 96 | 96 three-step |
| `Buildings/NineMileCreek/NmcWharf_shed_ross_glow.png` | Ross's shed | 2832 x 379 | 88.5 x 11.844 | 8 | per cell (cell 4: 1593, 265) | 96 | 96 three-step |
| `Buildings/NineMileCreek/NmcWharf_shed_hughie_glow.png` | Hughie's shed | 2640 x 343 | 82.5 x 10.719 | 8 | per cell (cell 4: 1485, 237) | 96 | 96 three-step |
| `Buildings/NineMileCreek/NmcWharf_shed_celeste_glow.png` | Celeste's shed | 2464 x 320 | 77 x 10 | 8 | per cell (cell 4: 1386, 221) | 100 | 96 three-step, 4 one-step |
| `Buildings/NineMileCreek/NmcWharf_shed_alma_glow.png` | Alma's shed | 2512 x 322 | 78.5 x 10.063 | 8 | per cell (cell 4: 1413, 221) | 96 | 96 three-step |
| `Buildings/NineMileCreek/NmcWharf_shed_dan_glow.png` | Dan's shed | 2320 x 297 | 72.5 x 9.281 | 8 | per cell (cell 4: 1305, 204) | 98 | 96 three-step, 2 one-step |
| `Buildings/NineMileCreek/NmcWharf_bait_shed_glow.png` | the bait shed | 3072 x 413 | 96 x 12.906 | 8 | per cell (cell 4: 1728, 292) | 96 | 96 three-step |
| `Buildings/NineMileCreek/NmcWharf_trap_store_glow.png` | the trap store | 3536 x 474 | 110.5 x 14.813 | 8 | per cell (cell 4: 1989, 334) | 96 | 96 three-step |
| `Buildings/NineMileCreek/NmcWharf_cold_store_glow.png` | the cold store | 3570 x 1258 | 111.563 x 39.313 | 8 | per cell (cell 4: 3213, 399) | 560 | 310 three-step, 126 two-step, 124 one-step |
| `NineMileCreek/Yard/SetPiece_shed_glow.png` | the shipyard's boat shed | 3216 x 1076 | 100.5 x 33.625 | 8 | per cell (cell 4: 186, 819) | 23 | 7 three-step, 16 dim three-step roof lights |

(Paths under `Assets/_Project/Art/Sprites/`. "Size (m)" is the whole picture at 32 px/m; a sheet's cell is its rect in the
manifest. A cell's pivot is the day sprite's pivot, which is the piece's ground point: the building centre for the two
shells and the wharf buildings, the kit's ground point for the set pieces. Every pivot of every cell is in
`glow.manifest.json`.)

### How each building is re-rendered (`lib/buildings.cjs`)

The overlay is only written when the kit's re-render of the **day** picture is byte-identical to the one on `main`, so every
overlay pixel lands on its day pixel. All seventeen re-render byte for byte. Then the same frame is relit under the night
sky (`WeatherSky.at({ time: 22.5, cloud: 0.05 })`) and the panes are painted.

| Route | Kit (loaded unmodified) | Pictures | Panes from |
|---|---|---|---|
| plant | `nmc-fish-plant-kit` + `nmc-community-hall-kit` (through the set pieces kit's light) | the two `_exterior` pictures, dir 4 | emitter tags `win`, `rooflight` |
| setPiece | `nmc-set-pieces-kit`, cut by `nmcSetPieces.contract.json`, options from `nmcSetPieces.today.json` | office, restaurant, fish market sheets | emitter tags `win` |
| wharf | `wharf-building-kit-v2` (+ `building-lifecycle-kit`), cut by `Buildings.json` (counter-clockwise cells, one crop) | the eleven `NmcWharf_*` sheets | emitter tags `win:<ground/loft/office>:n` |
| shipyard | `nmc-shipyard-kit`, cut by `nmcShipyard.contract.json` | the boat shed sheet | its glass material `sy.glass` (this kit's light has no emitters); glass facing up is a dim roof light |

## Choices made, and why

- **New `_glow` overlays beside the day pictures; no picture overwritten.** No Nine Mile Creek building on `main` has a night
  picture yet (the ones that exist are in open pull requests), so nothing pinned could be overwritten; no test pins any of
  these pictures (`Assets/Tests/**`, `docs/art/rigs/**/sources.json`, `*.contract.json` searched). The overlay is the
  common brief's night convention, it is the smallest file, and it leaves the day picture and its `.meta` untouched.
- **Every day `.meta` is read, never written.** Each new `.meta` takes its GUID and sprite ids from a hash of its own path
  (a re-bake keeps any existing ids).
- **No kit file changed.** The night relight, the pane finding and the painting all happen in this folder.

## Not covered, and why

- **The fuel stop store** (`NineMileCreek/FuelStop/SetPiece_store.png`): the fuel stop is another session's work.
- **The cutaways** (`*_cutaway.png`): the walk-in floor plans have no lit glass to see from outside.
- **The harbour light, wharf crane, landing pad**: no window glass (the harbour light's lens is a light, not a pane).
- **The shipyard's travel lift** (`Yard/SetPiece_lift.png`) has a little cab glass; it is a machine, not a building, and was
  left out. The other shipyard pieces have no glass.
- **The water-side floats and gangways** (`NineMileCreek/WaterSide/`): no buildings, no glass.
- **The chandlery** has windows in the set pieces kit (`structure.nmc_chandlery`) but no picture on `main`; when it is baked,
  its bake can call `WG.glowOf('SetPiece_chandlery', nightRender)`.
- **The light a lamp throws on its wall** is not in these overlays (only the lens is): that is lighting code's job, or a
  piece's own pixel pass (as the open fish plant pull request does for its night picture).

### A defect found in a day picture on main

The shipyard boat shed sheet (`NineMileCreek/Yard/SetPiece_shed.png`) carries loose glass: panels of its glass material with
no wall around them, standing in the air beside the shed in several cells, two of them partly in front of its wall (16 such
runs across the eight cells). Rule 9 leaves them unlit; they are listed per cell in `glow.manifest.json` (`unframedLeftUnlit`). The fix belongs in the shipyard
kit, which this kit may not edit.

## Open pull requests whose night pictures need this pass once they merge

Not changed here. Each can call `WG.glowOf(name, nightRender)` in its own bake (or `WG.fromPictures(name, day, night)`).

- **#1674** (main street + plaza, `_night` pictures with windows): `grocery_8f3fde`, `lumber_31621d`, `lumberShed_937213`,
  `yardOffice_f32635`, and the fifteen `msBlock_*` (`087cf2`, `1471e2`, `15b4bd`, `173970`, `1b52f9`, `20c0b6`, `29a797`,
  `3776fa`, `66b94d`, `681a30`, `6c2360`, `df0c7b`, `e596ca`, `ede51f`, `f5d9c2`). Lights only (no panes, nothing to do):
  `lampPost`, `lotPole` x2, `msBandstand`, `msCharger`, `msFountain`, `msPatio`, `msShelter`, `pylon`.
- **#1675** (south shore + shore lane, `_night`): `NmcShore_estateHouse_1` to `_6`, `NmcShore_gardenCape`,
  `NmcShore_gardenShed`, `NmcShore_saltbox`, `NmcShore_summerCottage`, and the two scene composites
  `nmc_shore_lane_scene_night`, `nmc_south_shore_scene_night`. Lights only: `fireRing`, `gatePiers_1` to `_4`, `lampPost`.
- **#1673** (north creek + campground, `_glow`): the eight `NmcCreek_creekHouse_d4_*`, and the campers with windows
  (`NmcCamp_boxCamper` x6, `fifthWheel` x2, `popup` x2). The tents (`cabinTent`, `dome`, `ridgeTent`) glow through fabric,
  not glass: they keep their own glow. Lights only: `fireRing`, `siteLights`, `lampPost`, `lawnRing`, `poolArea`, `tennisCourt`.
- **#1668** (fish plant fit-out): `NmcFishPlant_exterior_night.png`, a full night overlay with the lamps' light on the walls.
  This kit's `NmcFishPlant_exterior_glow.png` already paints the same panes from the same kit; when #1668 merges its window
  pixels should take the warm-glass pass (or come from this overlay), and one of the two night pictures should be retired.
- **#1669** (dealer, industrial yard, gym): `NmcVehicleDealer_exterior`, `NmcGymHall_exterior`, `NmcIndustrialShed_exterior`
  have windows and no night picture at all; each needs a `_glow` from this module.

## Owed (needs the editor, or a decision)

- **Wiring.** Nothing references a `_glow` sprite yet. `SetPieceDef` has no field for a frame's night sprite
  (`SetPieceFrame` holds only `Sprite`), and this kit may not change a Def's C#: a `SetPieceFrame.GlowSprite` (or a night
  frame list) is owed before the set-piece and shipyard overlays can be placed by data. The two building shells
  (`NmcBuildingShells`) and the wharf buildings need a child SpriteRenderer for the overlay, drawn above the night darkness
  from dusk, as `StoreFront`'s night sprite is.
- **Import check in the editor.** The `.meta` files are written by hand; open the project once to confirm each `_glow`
  imports with the day sprite's rects and pivots.

## Checks (`checks/check-kit.cjs`)

The rule: the six ramp hexes are the light pass's WARM ramp; the band table; synthetic panes of 1 to 20 px give 1, 2 and 3
steps as the table says; the same id and position give the same pixels and another id hashes apart; picture mode finds the
same panes as the tags. Per overlay, from its pixels: size equal to the day picture; the day picture's pixels unchanged;
alpha 0 or 255 only; every lit pixel one of the six ramp hexes (no gradient); no keyline colour; every lit pixel on an opaque
day pixel; no lit run with more than 3 glass steps plus the curtain/blind tone; each step meets only the next; no 2x2
checkerboard; no lone pixel; the `.meta` lock (PPU 32, point, uncompressed, no mips) and its sprites equal to the day
sprites' rects and pivots; its own GUID. `sources.json` pins every script and record. `--rebake` re-renders all seventeen
and requires the committed overlays byte for byte.
