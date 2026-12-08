# Nine Mile Creek warm glass: lit window panes at night

A lit pane used to read as one flat pale block. This kit holds **the warm-glass rule** that every night picture follows
(written out exactly below), the one module that paints it (`warmGlass.cjs`), and the `_glow` overlays it baked for every
Nine Mile Creek building on `main` that has window glass.

**A night picture is warm window glass in two or three flat steps, and nothing else.** No lamp head or lens, no sign
lighting, no pool of light on a wall or the ground: the game lights the lamps. So every lamp of a piece is recorded instead,
in a `<day name>_lamps.json` beside its day picture (where it is in metres, how high, and where it lands in pixels in every
cell), and the overlay never paints it. A string of lights is recorded as one string: its two end points and its bulb
count.

Node 18+, built-ins only. No Unity, no browser. Run from the repository root:

```
node docs/art/rigs/nmc-warm-glass/bake.cjs                  # every overlay and lamp record, their .meta, glow.manifest.json, sources.json (~2 min)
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
| `bake.cjs` | Writes every `_glow.png` and `_lamps.json`, their `.meta`, `glow.manifest.json` and `sources.json`. Same inputs, same bytes. |
| `checks/check-kit.cjs` | The checks (listed at the end). |
| `review/contact-sheet.cjs`, `review/warm-glass-contact-sheet.png` | The review sheet: day, before, after (glass only) and the lamp record marked, per building. |
| `glow.manifest.json` | Every overlay: size in px and metres, its sprites (rect, pivot), its cells, panes, steps, curtains/blinds, and its lamp record's path and count. |
| `sources.json` | The sha256 of every script this kit loads (its own and the kits'), the bake records it reads, and every picture's pixels. |

## How another bake calls it (one line)

```js
const WG = require('../nmc-warm-glass/warmGlass.cjs');
const glow = WG.glowOf('grocery_8f3fde', nightRender);     // a light pass render { w, h, rgba, frame } (NmcStores: { ..., fr })
const glow = WG.glowOf('NmcFishPlant_exterior', nightRender, { lights: 'work' }); // a work site ('new' for a new build)
const glow = WG.fromPictures('grocery_8f3fde', day, night, { isPane }); // or two pictures { w, h, rgba } of one size, no tags
const glow = WG.fromMask('SetPiece_shed', w, h, mask, keys); // or a pane mask you already have (0 none, 1 window, 2 roof light)
// glow = { w, h, rgba, labels, panes, windows, unframed, lamps, strings }: write glow.rgba as <day name>_glow.png beside the
// day picture (warm window glass only), and glow.lamps and glow.strings into the piece's <day name>_lamps.json (the game
// lights them)
```

The one call a pull request with its own night pictures needs is the first line (or the second, with no tags):
`WG.glowOf(name, nightRender)` on the render it already makes. Whatever that render paints for lamps, the overlay that
comes back holds glass only, and every lamp and string comes back with its kind and light colour (rule 10). Pass
`{ lights: 'work' }` for a place where work goes on at night, `{ lights: 'new' }` for a new build.

`glowOf` finds the panes from the light pass's own emitter tags (`gb.em`: `win`, `win:<anything>` is a window, `rooflight` a
roof light) and keys each window by its glass face id (`gb.fid`), so one window makes the same choice from every facing.
Every other emitter (`lamp`, `lamp:<anything>`, a sign light) is a lamp: never painted, and returned in `glow.lamps`, one
entry per lamp (its emitter faces grouped where their boxes touch), with its centre in the model's metres and height and its
centre in picture pixels in this render (`model`, `atPx`, `visible`, `px`), keyed by its model position so a lamp is the same
lamp from every facing. Bulbs that make a string light come back in `glow.strings` instead, one entry per string (rule 10).
A fire (`fire:<anything>`, or a face the kit marks as fire, such as a wharf shed's stove) is neither glass nor a lamp: it
is not painted and not recorded. `bake.cjs` (`lampRecord`) shows how this kit turns those into a `_lamps.json`.
`fromPictures` needs no tags: a pane pixel is opaque in both pictures and lit at night (R >= 170, R >= G >= B, R - B >= 60). It
cannot tell a lamp lens from a pane, so it paints every lit run as a pane unless `o.isPane(box, px)` keeps some out; the runs
it keeps out come back in `glow.lamps` (picture pixels only: `atPx`, `box`, `px`; it knows no metres). A night picture with
lamp lenses in it must pass `isPane`, or use `glowOf`. The checks prove the two ways find the same panes on the community hall.

## The warm-glass rule

Every number here is a constant at the top of `warmGlass.cjs`; this section and that file must agree.

**1. A pane** is a 4-connected run of lit glass pixels inside its frame. Glazing bars and frames are not glass, so they cut a
window into panes, and they never enter the overlay: they stay as the day picture draws them, dark under the night.

**2. The ramp** is the four glass tones of the light pass's own warm ramp (`CoastalPass.light.WARM[1..4]` in
`coastalPass.js`), so a pane sits in the same light as everything else the light pass draws. The overlay holds no other
colour: the ramp's two lamp tones (`WARM[0]` `#5c3a1a` and `WARM[5]` `#fff0c2`) are never written.

| Name | Hex | Used for |
|---|---|---|
| shade | `#93602b` | a curtain or blind; the edge step of a dim pane (a roof light) |
| edge | `#c88b3d` | a lit pane's edge step, against its frame |
| mid | `#e6b35a` | a lit pane's middle step |
| centre | `#f6d68b` | a lit pane's warm centre |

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

**8. No speck.** Every tone comes in a flat shape of 2 px or more; only a pane that is itself 1-2 px is a single pixel of
glass. After colouring, in a pane of at least **3 px**, a pixel none of whose four neighbours in its own pane has its tone is
folded: it takes the tone most of those neighbours have, among the tones that skip no step against any of them (`shade`, the
curtain, may meet any step); on a tie, the step nearest its own, then the darker. Raster order, repeated until nothing
changes (at most 16 passes). So a single-pixel centre in a 5 x 5 pane becomes `mid` (that pane shows two steps), and a 1 px
tail of one step poking into the next is taken in. Where every choice would skip a step, the pixel stays: it is the 1 px band
that keeps `edge` from `centre` where a slanted wall draws the pane, a diagonal line of one tone. The checks call a pixel a
speck when none of its eight neighbours in its run has its tone, and find none.

**9. Unframed glass is left unlit.** A window sits in a wall, so every pixel around a real pane is opaque (true of every one
of the 1,707 lit panes baked here). A pane more than **1 in 10** of whose surrounding pixels (4-neighbours outside the pane, or
the picture's edge) are transparent is a sheet of glass hanging in the air, a kit defect: it is not painted, and the manifest
lists it. (The loose glass found here has 18 % to 100 % of its surround transparent.)

**10. Lamps are recorded, never painted.** A lamp head or lens, a lantern, a sign lamp, a string-light bulb, and the light
any of them throws, are not in a night picture: the overlay is glass only, and the building under it is the unlit night (the
light pass with every emitter off). Each lamp goes into the piece's `<day name>_lamps.json` instead, so the game can light
it, and each string light as one string:

```
{ "schema": "hidden-harbours/nmc-lamps@1", "piece", "label", "day", "glow", "ppu": 32, "era": "rustic", "note", "frame",
  "lamps": [ { "id": "lamp.0", "emitter": "lamp:door", "fitting": "entry.lamp", "kind": "incandescent", "colour": "#ffbd6e",
               "kindFrom": "a door or porch lamp (entry.lamp)", "metres": [x, y], "height": z, "sizeMetres": [dx, dy, dz],
               "kitLight": "light.staff_door",             // the fish plant and hall only: the kit's own light id, where it has one
               "cells": [ { "cell": 4, "rigDir": 4, "sprite": "<day sprite name>", "atPx": [px, py],
                            "fromPivotPx": [dx, dy], "shows": true }, ... ] }, ... ],
  "strings": [ { "id": "string.0", "emitter": "lamp", "fitting": "lights.bulb", "kind": "incandescent", "colours": ["#ffd08a"],
                 "kindFrom": "a string-light bulb (lights.bulb)", "bulbs": 27, "spacingMetres": 0.75, "sagMetres": 0.35,
                 "bulbSizeMetres": [dx, dy, dz],
                 "ends": [ { "metres": [x, y], "height": z }, { "metres": [x, y], "height": z } ],
                 "cells": [ { "cell": 4, "rigDir": 4, "sprite": "<day sprite name>", "atPx": [[px, py], [px, py]],
                              "fromPivotPx": [[dx, dy], [dx, dy]], "shows": true }, ... ] }, ... ] }
```

- `metres` and `height`: the lamp's centre in the piece's own model frame, whose origin is the piece's ground point. That
  point is each cell's sprite pivot: the bake projects the origin through every cell's camera and it lands on the pivot
  (0.00 px off in every cell). `x`, `y` run along the kit's model axes and turn with the piece; `height` is above the ground.
- `atPx`: the lamp's centre in picture pixels (top-left origin, sub-pixel) in that cell; `fromPivotPx` is `atPx` minus the
  sprite's pivot (x right, y down, 32 px per metre on screen), which is what a sprite-relative light needs.
- `shows`: false where the building itself hides the lamp in that facing (a door lamp round the back), so the game can
  skip it there.
- One lamp is the emitter faces of the kit's model whose boxes touch; it is matched across the eight facings by its model
  position, so `lamp.3` is the same lamp in every cell. The ids are in model order (x, then y, then height).
- **A string light** is at least **3** lamps of one emitter and one size, none over **0.12 m** on a side (a bulb), evenly
  spaced at most **2 m** apart along one straight line in plan, each within **1/10** of the spacing of its place on the
  line. It is recorded once, as its two end bulbs (`ends`, each with `metres` and `height`, and both ends' `atPx` and
  `fromPivotPx` in every cell) and its bulb count (`bulbs`). The bulbs hang evenly from one end to the other; the string
  sags, so its middle hangs `sagMetres` below the straight line between the ends (`spacingMetres` is the plan distance
  between bulbs). `shows` is true in a cell where any of its bulbs shows. The first end is the one with the lower x (then
  y). Where two strings meet at a pole, the bulb there is the end of both: the kit hangs one bulb from each string at the
  pole, so the counts add up to the kit's bulbs. None of a string's bulbs is also in `lamps`.
- Every other emitter that is not glass is a lamp, recorded with the kit's own emitter name (`lamp`, `lamp:door`,
  `lamp:front`, `lamp:bay0..2`): 39 lamps and no string lights in all (main's re-bake of the restaurant took its patio
  string lights away and gave it a neon OPEN sign, whose four tubes are recorded as `neon` lamps).
- A fire is not recorded (the stoves inside the wharf sheds, `fire:stove`, which never show from outside).
- **Kind and colour.** Every lamp has a `kind` and a hex `colour` (the light the game casts; the art never paints it), and
  every string a `kind` and `colours`, a list that repeats bulb by bulb along it. `fitting` is the kit's own tag for the
  lamp's faces and `kindFrom` the rule that chose the kind; `guessed: true` marks a lamp no rule could name. The kinds,
  mixed as a real town is (sodium on the old waterfront, metal halide where work goes on at night, LED only on something
  new):

  | kind | colour | for |
  |---|---|---|
  | `sodium` | `#ff9a3c` | high-pressure sodium, orange: older street lamps, wharf and yard floods |
  | `metal_halide` | `#e4ecff` | bright blue-white: the plant, the shipyard, the dealer lot, sports and work floods |
  | `led` | `#eef3ff` | clean cool white: newer fittings only (the marina, the resort, the fuel stop canopy) |
  | `fluorescent` | `#e3f7e6` | green-white: canopies, work sheds, shop interiors seen through glass |
  | `incandescent` | `#ffbd6e` | warm: porches, cottages, old shops |
  | `neon` | its own (fallback `#ff4a7a`) | a neon fitting |
  | `marker` | red `#ff3a2a`, green `#2ee05a`, white `#ffffff` (amber `#ffb02a` for a road clearance lamp) | navigation and marker lights, by the lens |

  `WG.lampKind` chooses, from the fitting's tag, its emitter name and its lens material, first match wins: a neon fitting;
  a marker (`clearance`, `marker`, `nav`, `beacon`, `anchor`: the lens colour named in the tag or material); a canopy or
  tube (fluorescent); a string bulb (incandescent); a flood (`flood`, `intake`, `outbound`, `gable`, `dock`, `yard`,
  `pack`, `bay`, `mast`, `street`, `pole`: sodium) or a wall pack (an emitter `lamp:<x>` other than `door` or `porch`:
  sodium); a door or porch lamp (`door`, `porch`, `entry`, `public`, `staff`, `service`: incandescent); a lamp over a
  sign (`sign`, `name`, `board`: incandescent); otherwise incandescent, flagged `guessed`. Where work goes on at night
  (`lights: 'work'`: here the fish plant and the shipyard) every one of these but a marker or neon is metal halide; on a
  new build (`lights: 'new'`: none here) LED. A string's colours are all warm white (`#ffd08a`) unless a bake passes
  `o.stringColours` (for example red, yellow, green, blue). Those are the rules with no era; every building here has one.
- **Era.** Every lamp record has the building's `era` at its top level: `rustic`, `mid` or `contemporary`, passed to
  the bake as `o.era` (`glowOf(fr, null, { lights, era })`). The era narrows the kinds (`WG.ERA_KINDS`):
  - `rustic` (old and rustic buildings): a warm lamp (`incandescent`), or `sodium` only on a pole (a fitting tagged
    `pole`, `mast` or `street`). Never neon, a backlit box, LED or metal halide; fluorescent neither. A neon fitting
    gets a warm lamp instead; a flood or wall pack on the wall is a warm lamp.
  - `mid` (a 1950s to 1970s diner, tavern or fish plant): floods and wall packs `sodium`; a tube or canopy, and a door
    lamp where work goes on at night, `fluorescent`; other door, porch and sign lamps `incandescent`; at most one modest
    neon word or a small backlit box. Never LED or metal halide.
  - `contemporary`: any kind (floods metal halide, or LED on a new build; tubes fluorescent, or LED new; the rest LED).
  - String lights may hang on a building of any era (warm bulbs). Markers keep their lens colour in every era.
  `WG.lampKind(L, lights, era)` never returns a kind the era refuses: a last guard turns one into a warm lamp (rustic), or
  sodium (mid), and a rustic sodium lamp off a pole into a warm lamp. An era not in the list stops the bake.
- The eras here: the fish plant `mid` (the ruling's own example); the community hall `rustic`; the harbourmaster's
  office trailer `mid` (a portable office of the 1960s and 70s; its four clearance lamps stay amber markers, which a
  road trailer of any era carries); the restaurant, The Sandbar, `contemporary` (ruled so, with its neon OPEN sign; the set pieces kit's
  own anchors say the same);
  the fish market `rustic` (an old buyer on the wharf); the eight wharf sheds (Leo's, Marie's, Yvette's, Ross's,
  Hughie's, Celeste's, Alma's, Dan's), the bait shed, the trap store and the cold store `rustic`; the shipyard's boat shed `mid` (a corrugated steel work shed; it
  has no lamps).
- Here: 21 incandescent (every door and porch lamp on the rustic buildings, the cold store's front and three dock lamps
  (on the wall, not a pole), and the lamps over the office's and fish market's painted signs), 4 sodium (the fish plant's
  floods), 3 fluorescent (the fish plant's public, staff and service doors), 4 markers (the office trailer's amber
  clearance lamps), 3 LED (the restaurant's porch lamp and the two lamps over its name board) and 4 neon (the tubes of the
  restaurant's OPEN sign). No metal halide. No lamp was guessed.
- The OPEN sign's picture is not this kit's: the set pieces kit draws it as `SetPiece_restaurant_glow.png` and a lit sign
  row lights it. Its four tubes are still listed in the restaurant's lamp record (they are emitters of the model); whoever
  wires the lamp records should skip `fitting: sign.neon` there, or the sign is lit twice.

## The overlays (all new files, beside their day pictures)

`<day name>_glow.png` holds only the warm window glass (rule 10: no lamp, no sign light, no light pool), alpha 0 or 255,
transparent everywhere else, at the day picture's exact size. It is shown over the day picture from dusk to dawn.
Its `.meta` has one sprite per day sprite with the **same rect and pivot**, named `<day sprite name>_glow` (PPU 32, point
filter, uncompressed, no mipmaps). Every picture is 32 px per metre at scale 1.

One exception to the name: the restaurant's sheet already has a lit-sign overlay on `main`, `SetPiece_restaurant_glow.png`
(the OPEN sign, by the set pieces kit, used by `LitSign_nmc_restaurant_open`). Its window overlay is therefore
`SetPiece_restaurant_windows_glow.png`, sprites `SetPiece_restaurant_windows_<n>_glow` (`glowAs` in `lib/buildings.cjs`).
The check `kit.noSignClash` stops any overlay from taking a name the set pieces kit gives a lit sign's glow.

`<day name>_lamps.json` beside it is the piece's lamp record (rule 10), with a text-asset `.meta` (`TextScriptImporter`,
its own GUID), so the game can read it as a `TextAsset`.

| Overlay | Building | Size (px) | Size (m) | Cells | Pivot (px from top-left) | Panes | Steps | Lamps recorded |
|---|---|---|---|---|---|---|---|---|
| `Buildings/NineMileCreek/NmcFishPlant_exterior_glow.png` | the fish plant | 1653 x 788 | 51.656 x 24.625 | 1 | 785, 471 (the building's centre on the ground) | 49 | 39 three-step windows, 10 dim three-step roof lights | 7 |
| `Buildings/NineMileCreek/NmcCommunityHall_exterior_glow.png` | the community hall | 463 x 581 | 14.469 x 18.156 | 1 | 250, 386 (the building's centre on the ground) | 12 | 12 three-step | 1 |
| `NineMileCreek/SetPieces/SetPiece_officeTrailer_glow.png` | the harbourmaster's office | 2544 x 271 | 79.5 x 8.469 | 8 | per cell, the day sheet's (cell 4: 1407, 99) | 27 | 27 three-step | 7 |
| `NineMileCreek/SetPieces/SetPiece_restaurant_windows_glow.png` | the restaurant (The Sandbar) | 3532 x 1330 | 110.375 x 41.563 | 8 | per cell (cell 4: 373, 880) | 64 | 62 three-step, 2 one-step | 7 (3 LED, 4 neon tubes of the OPEN sign) |
| `NineMileCreek/SetPieces/SetPiece_fishMarket_glow.png` | the fish market | 2352 x 266 | 73.5 x 8.313 | 8 | per cell (cell 4: 1287, 122) | 6 | 5 three-step, 1 one-step | 3 |
| `Buildings/NineMileCreek/NmcWharf_shed_leo_glow.png` | Leo's shed | 3648 x 489 | 114 x 15.281 | 8 | per cell (cell 4: 2052, 344) | 96 | 96 three-step | 1 |
| `Buildings/NineMileCreek/NmcWharf_shed_marie_glow.png` | Marie's shed | 2512 x 362 | 78.5 x 11.313 | 8 | per cell (cell 4: 1413, 261) | 96 | 96 three-step | 1 |
| `Buildings/NineMileCreek/NmcWharf_shed_yvette_glow.png` | Yvette's shed | 2896 x 381 | 90.5 x 11.906 | 8 | per cell (cell 4: 1629, 265) | 96 | 96 three-step | 1 |
| `Buildings/NineMileCreek/NmcWharf_shed_ross_glow.png` | Ross's shed | 2832 x 379 | 88.5 x 11.844 | 8 | per cell (cell 4: 1593, 265) | 96 | 96 three-step | 1 |
| `Buildings/NineMileCreek/NmcWharf_shed_hughie_glow.png` | Hughie's shed | 2640 x 343 | 82.5 x 10.719 | 8 | per cell (cell 4: 1485, 237) | 96 | 96 three-step | 1 |
| `Buildings/NineMileCreek/NmcWharf_shed_celeste_glow.png` | Celeste's shed | 2464 x 320 | 77 x 10 | 8 | per cell (cell 4: 1386, 221) | 100 | 96 three-step, 4 one-step | 1 |
| `Buildings/NineMileCreek/NmcWharf_shed_alma_glow.png` | Alma's shed | 2512 x 322 | 78.5 x 10.063 | 8 | per cell (cell 4: 1413, 221) | 96 | 96 three-step | 1 |
| `Buildings/NineMileCreek/NmcWharf_shed_dan_glow.png` | Dan's shed | 2320 x 297 | 72.5 x 9.281 | 8 | per cell (cell 4: 1305, 204) | 98 | 96 three-step, 2 one-step | 1 |
| `Buildings/NineMileCreek/NmcWharf_bait_shed_glow.png` | the bait shed | 3072 x 413 | 96 x 12.906 | 8 | per cell (cell 4: 1728, 292) | 96 | 96 three-step | 1 |
| `Buildings/NineMileCreek/NmcWharf_trap_store_glow.png` | the trap store | 3536 x 474 | 110.5 x 14.813 | 8 | per cell (cell 4: 1989, 334) | 96 | 96 three-step | 1 |
| `Buildings/NineMileCreek/NmcWharf_cold_store_glow.png` | the cold store | 3570 x 1258 | 111.563 x 39.313 | 8 | per cell (cell 4: 3213, 399) | 560 | 310 three-step, 126 two-step, 124 one-step | 4 |
| `NineMileCreek/Yard/SetPiece_shed_glow.png` | the shipyard's boat shed | 3216 x 1076 | 100.5 x 33.625 | 8 | per cell (cell 4: 186, 819) | 23 | 7 three-step, 16 dim three-step roof lights | 0 |

(Paths under `Assets/_Project/Art/Sprites/`. "Size (m)" is the whole picture at 32 px/m; a sheet's cell is its rect in the
manifest. A cell's pivot is the day sprite's pivot, which is the piece's ground point: the building centre for the two
shells and the wharf buildings, the kit's ground point for the set pieces. Every pivot of every cell is in
`glow.manifest.json`. "Steps" is what rule 3 gives each pane by its thickness; a small or slanted pane can show fewer
tones once rule 8 has folded it, or none but `shade` where a curtain or blind covers the whole pane. "Lamps recorded" is
the count in the piece's `_lamps.json`.)

### How each building is re-rendered (`lib/buildings.cjs`)

The overlay is only written when the kit's re-render of the **day** picture is byte-identical to the one on `main`, so every
overlay pixel lands on its day pixel. All seventeen re-render byte for byte (also after `main` brought new office and fish
market sheets: the fish market gained a door window and two gooseneck sign lamps). Then the same frame is relit under the
night sky (`WeatherSky.at({ time: 22.5, cloud: 0.05 })`): once as the light pass draws it, to find the panes and lamps, and
once with every emitter off (the unlit night the overlay sits on, shown as AFTER on the contact sheet).

| Route | Kit (loaded unmodified) | Pictures | Panes from |
|---|---|---|---|
| plant | `nmc-fish-plant-kit` + `nmc-community-hall-kit` (through the set pieces kit's light) | the two `_exterior` pictures, dir 4 | emitter tags `win`, `rooflight` |
| setPiece | `nmc-set-pieces-kit`, cut by `nmcSetPieces.contract.json`, options from `nmcSetPieces.today.json` | office, restaurant, fish market sheets | emitter tags `win` |
| wharf | `wharf-building-kit-v2` (+ `building-lifecycle-kit`), cut by `Buildings.json` (counter-clockwise cells, one crop) | the eleven `NmcWharf_*` sheets | emitter tags `win:<ground/loft/office>:n` |
| shipyard | `nmc-shipyard-kit`, cut by `nmcShipyard.contract.json` | the boat shed sheet | its glass material `sy.glass` (this kit's light has no emitters); glass facing up is a dim roof light |

## Choices made, and why

- **New `_glow` overlays beside the day pictures; no picture overwritten.** No Nine Mile Creek building on `main` had a
  window night picture when this was drawn (the restaurant's OPEN sign glow, which reached `main` later, keeps its own
  file; see above), so nothing pinned could be overwritten; no test pins any of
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
- **Lamps and the light they throw** are not in these overlays at all (rule 10): the game lights them from `_lamps.json`.
- **String lights from two pictures alone** (`fromPictures`): with no metres, a string cannot be told from its bulbs, so
  picture mode returns only pixel runs in `glow.lamps`. Use `glowOf` on a light pass render to get `glow.strings`.

### A defect found in a day picture on main

The shipyard boat shed sheet (`NineMileCreek/Yard/SetPiece_shed.png`) carries loose glass: panels of its glass material with
no wall around them, standing in the air beside the shed in several cells, two of them partly in front of its wall (16 such
runs across the eight cells). Rule 9 leaves them unlit; they are listed per cell in `glow.manifest.json` (`unframedLeftUnlit`). The fix belongs in the shipyard
kit, which this kit may not edit.

The same sheet was not re-baked by main's flat-tone pass (that pass re-baked the wharf sheds here, and the other shipyard's
sheets under `Shipyard/Iso`), so it still has its old scattered rust dots. The shipyard rig itself now draws flat by
default, so the bake renders this sheet `{ flat: false }`, as committed, unless its record names `bake.flat`. The glass
and the silhouette do not depend on it. If the sheet is re-baked flat without the record saying so, the registration
check stops the bake. The loose glass is still there after that pass: its geometry did not change.

## Open pull requests whose night pictures need this pass

Not changed here, and nothing is pushed to their branches: each waits for its own session to update, and then needs one
line in its own bake, `const glow = WG.glowOf(name, nightRender)` (or, with no emitter tags,
`WG.fromPictures(name, day, night, { isPane })`); it writes `glow.rgba` as `<day name>_glow.png` (glass only) and
`glow.lamps` and `glow.strings` into the piece's `<day name>_lamps.json`. Some of their night pictures (north creek, the campground, the south
shore) have since reached `main` through another merge; they are still those sessions' pictures to re-bake.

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
  Decided: this kit's `NmcFishPlant_exterior_glow.png` is the fish plant's night picture that is kept, and #1668 removes its
  duplicate. The fish plant's seven lamps are in `NmcFishPlant_exterior_lamps.json`, each matched to the kit's own light id
  (`kitLight`: `light.outbound`, `light.intake1`, `light.intake2`, `light.gable_flood`, `light.public_door`,
  `light.staff_door`, `light.service_door`).
- **#1669** (dealer, industrial yard, gym): `NmcVehicleDealer_exterior`, `NmcGymHall_exterior`, `NmcIndustrialShed_exterior`
  have windows and no night picture at all; each needs a `_glow` from this module.

## Owed (needs the editor, or a decision)

- **Wiring.** Nothing references a `_glow` sprite or a `_lamps.json` yet. The data field for a frame's night picture is
  being added by the owner outside this kit (this kit changes no Def's C#); once it is in, the set-piece and shipyard
  overlays can be placed by data. The two building shells (`NmcBuildingShells`) and the wharf buildings need a child
  SpriteRenderer for the overlay, drawn above the night darkness from dusk, as `StoreFront`'s night sprite is. Lighting
  the lamps from the lamp records is the game's lighting work.
- **The shipyard's loose glass** (above) stays as it is, unlit, until the shipyard kit is fixed.
- **Import check in the editor.** The `.meta` files are written by hand; open the project once to confirm each `_glow`
  imports with the day sprite's rects and pivots.

## Checks (`checks/check-kit.cjs`)

The rule: the four glass tones are the light pass's `WARM[1..4]`; the band table; synthetic panes of 1 to 20 px give 1, 2
and 3 steps as the table says; skewed panes (as a side wall draws them) under every treatment come out with no speck; the
same id and position give the same pixels and another id hashes apart; made-up lamps group into the right string lights
(two strings meeting at a pole) and leave uneven rows, lamps too big for bulbs and mixed emitters as lamps; ten made-up
fittings take their kinds, each kind a hex, a red navigation lens red and an unnamed fitting flagged as guessed; the same
fittings in a rustic, a mid and a contemporary building take the kinds their era allows, and no era, fitting or place ever
gets a kind its era refuses; picture mode
finds the same panes as the tags. Per
overlay, from its pixels: size equal to the day picture; the day picture's pixels unchanged; alpha 0 or 255 only; **glass
only** (every lit pixel one of the four glass tones: no lamp lens, sign light or light pool, no gradient); no keyline
colour; every lit pixel on an opaque day pixel; no lit run with more than 3 glass steps plus the curtain/blind tone; each
step meets only the next; no 2x2 checkerboard; **no speck** (in every run of 3 px or more, each pixel has one of its eight
neighbours in its own tone); the `.meta` lock (PPU 32, point, uncompressed, no mips) and its sprites equal to the day
sprites' rects and pivots; its own GUID. Per lamp record: schema, piece and count; finite metres and a height above
ground; every cell's pixel position inside that cell, its pivot offset equal to `atPx` minus the sprite pivot, and a lamp
that shows sitting on an opaque day pixel; every string light held as a string (two ends with metres and a height, a bulb
count of 3 or more, a spacing that agrees with the ends, both ends' pixels inside each cell with their pivot offsets); **no
fire entry**; **no string light left as single bulbs** (no three single lamps of one emitter and one bulb size with one
halfway between the other two); **every lamp a kind from the list and a hex colour, every string a non-empty list of
hex colours**; **an era from the list, the same as the manifest's, and no lamp or string of a kind it refuses** (no metal
halide or LED on a rustic or mid building, no neon or fluorescent on a rustic one); its text-asset `.meta`. `sources.json` pins every script and record.
`--rebake` re-renders all seventeen and requires the committed overlays and lamp records byte for byte (the lamp record
refuses to be written unless the model's origin lands on the sprite pivot in every cell).
