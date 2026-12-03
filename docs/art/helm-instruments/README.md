# Helm instruments: source art

The band's missing instruments, and the ones it showed as stand-ins (a flat box, a blank plate, or a
word doing the job of a picture), drawn as pixel art at the band's own scale. Also refined: the existing
pieces that were weak or dated beside the rest (the tach, fuel and switch crops with printed numerals and
words, the gear letter, the flush compass card with 1 px numerals, the text-heavy radar and sounder
faces, and the tiller that leans by rotating a raster).

This is **source art plus data, not a Unity integration**. No scene, prefab or C# file was changed.
The local team brings the sheets in by following [`IMPORT-LIST.md`](IMPORT-LIST.md).

## Make it

```bash
python -I docs/art/helm-instruments/make_helm_instruments.py
```

```bash
python -I docs/art/helm-instruments/contact.py
```

You need Python 3.10+, Pillow and numpy. The first command writes `sheets/` and `pieces/`, the second
writes `contact/`. Both are byte-identical from run to run: nothing is random, and every irregular shape
(a rocky bottom, a crack) comes from a fixed seed.

`reference/` holds renders of the existing finished rigs (wheel, lever, flush compass, wind dial,
tiller), made by `reference/render_reference.cjs` (Node + Playwright) from `docs/art/rigs/ui`. They are
committed so `contact.py` runs on Python alone. Re-run the Node script only when one of those rigs
changes.

| Path | What it is |
|---|---|
| `helmpx.py` | The pixel library: closed palette, the rigs' primitives (rowInset rounded rects, scanline circles, the rigs' `thickLine`), a shading step keyed from the fixed light, and the pictograms. |
| `make_helm_instruments.py` | Draws every piece and writes its sheets and its JSON. |
| `contact.py` | Composes the pieces and lays out the per-class contact sheets. It only reads the sheets and JSON. |
| `sheets/` | The PNGs to import. |
| `pieces/<piece>.json` | One entity per file, with the id `helm_piece.<name>`: sizes, cells, frames, offsets, drive and hit boxes. |
| `contact/` | Contact sheets at 1x and 4x, one per boat class, plus state and comparison sheets. |

## The rules the drawing keeps

- **One pixel size.** Everything is drawn at 1 rig px, on the band's 144 px height. Nothing is scaled by
  a fraction or rotated as a raster. Moving parts are drawn **at each angle** on the grid, then stored as
  frames: needles, compass cards, knobs, levers, the tiller arm. This is the rigs' rule ("drawn at
  angle, not rotated"), pre-made. Shown at the band's whole-number scale k (1 from 720p to 1440p, 2 at
  4K), so k×k blocks stay square.
- **Flat stepped tones from a closed palette.** No ramps, no dither, no partial alpha. `Canvas.save()`
  refuses any colour outside `helmpx.PALETTE` and any alpha other than 0 or 255. The palette is the
  rigs' own ramps plus the band plate colours: GRAPH, STEEL, RUBBER, CHR, RED, GREEN, BRASS, the amber
  night backlight, the LCD greys, phosphor, and the flush compass's gelcoat. A few new period ramps sit
  inside it: the colour-sounder echo scale, chart paper, and tank red.
- **No words and no written read-outs.** Every read is a needle, a card, a lamp, a bar, a position or a
  picture. Pictograms are ISO-style panel symbols. No digit or letter appears anywhere.
- **Light from the upper left, fixed** (the rigs' key, -0.60, -0.72). A part drawn at a new angle keeps
  its highlight where the light is.
- **Housings are the band's own.** `HelmBandPlateRender.Blank` is inset 4/8, radius 6, rim 2, with the
  band plate colours, and is transparent outside. Widths come from the band's set (24, 64, 88, 112, 120).
  Every band piece is 144 tall.
- **Night** is the fleet idiom: amber backlight for gauges and LCDs, a red bulb for the compass and the
  chart lamp, and amber phosphor for the radar. The colour sounder is emissive, so it looks the same
  day and night.

## The layout of a sheet

- `<piece>_body.png` and `<piece>_overlay.png`: one row of four cells, `day | night | off | broken`,
  each one the piece's full size.
- A moving part, `<piece>_<part>.png`, is a frame strip. Its rows are day, then night. A part that is an
  emissive picture (a lit lamp, an echo strip) has a single row. A strip that would pass 2048 px wraps
  onto further lines. Frame `i` of state row `r` sits at
  `x = (i % columns) * cell.w`, `y = (r * lines_per_state + i // columns) * cell.h`.
- Stacking order: body, then the parts in the order the JSON lists them, at their `at` offsets, then the
  overlay (glass glint, or the crack, the bent needle and the leak).
- Every hit box in the JSON is at least 24×24, the band's hit floor.

## The pieces

| Id | Size | What it is | Drive |
|---|---|---|---|
| `helm_piece.tach` | 112×144 | Tachometer: 240° sweep, red zone at the top, engine symbol | needle, 49 frames |
| `helm_piece.tach_twin` | 88×144 | Two tachometers, port above (red dot), starboard below (green dot) | two needles, 33 frames each |
| `helm_piece.fuel` | 88×144 | Fuel gauge: red band and heavy tick at empty, low-fuel amber lamp | needle, 25 frames + lamp |
| `helm_piece.temp_oil` | 64×144 | Water temperature (hot = red on the right) over oil pressure (low = red on the left) | two needles, 17 frames each |
| `helm_piece.speed` | 88×144 | Speed log | needle, 41 frames |
| `helm_piece.wind_speed` | 88×144 | Anemometer dial, red from gale | needle, 41 frames |
| `helm_piece.warn_lamps` | 64×144 | Six lamps: oil, temperature, charge, glow plugs, bilge, low fuel | one lit overlay per lamp |
| `helm_piece.gear` | 24×144 | Gear lamps (ahead, neutral, astern) for the drive piece's 24 px column | one lit overlay of three |
| `helm_piece.tanks` | 64×144 | Three segmented bars: fuel port, fuel starboard, fresh water | three bars, 17 frames each |
| `helm_piece.switches` | 112×144 | Eight lit rockers with pictogram lenses, plus a blank cap | rocker frames per symbol, on/off |
| `helm_piece.sounder` | 112×144 | Colour video echo sounder, showing depth and bottom type | echo strips (mask) or 15 composed frames |
| `helm_piece.loran` | 120×144 | Loran-C: steer bar, closing bar, memory pips, fix lamp, keypad | segment frames |
| `helm_piece.plotter` | 120×144 | Early-1990s monochrome LCD plotter | symbol stamps; the host draws the chart |
| `helm_piece.paper_chart` | 112×144 | A paper chart in a vinyl case, with pencil and dividers | static (the four states) |
| `helm_piece.radar` | 112×144 | Round CRT under a rubber daylight hood, head-up PPI | sweep, 48 frames; echo stamps; range knob |
| `helm_piece.compass` | 112×144 | Black-card compass, wordless (skiffs, runabouts, sloops) | card, 72 frames at 5° |
| `helm_piece.compass_white` | 112×144 | The flush Ritchie-style white card, wordless (pilothouse hulls) | card, 72 frames at 5° |
| `helm_piece.autopilot` | 112×144 | Course knob, mode lamp, auto/standby lever, rudder-angle meter | knob 36, needle 15, lever 2, lamp 2 |
| `helm_piece.vhf` | 112×144 | Twelve-channel crystal VHF: channel knob, transmit and receive lamps, mic on a hook | knob 12, mic 2, lamps |
| `helm_piece.hauler` | 88×144 | Pot hauler valve lever, pressure gauge, pump lamp | lever 3, needle 21 |
| `helm_piece.winch` | 112×144 | Trawl winch: port and starboard valve levers, pressure gauge, pump lamp | levers 3 each, needle 21 |
| `helm_piece.twin_levers` | 120×144 | Twin binnacle levers with a gear-lamp column each | levers 9 frames each (LeverRig's nine-step throw) |
| `helm_piece.telegraph` | 88×144 | Engine order telegraph: handle on seven detents, order and answer windows | handle 7, lamps 7 |
| `helm_piece.portable_tank` | 112×144 card | Six-gallon outboard tank, with a gauge in the cap and a primer bulb | needle, 9 frames |
| `helm_piece.punt_tiller` | 336×244 card | The heavier punt tiller, drawn at nine leans × three throttle steps | arm frames (no raster rotation) |

## The wordless reads I chose

- **Sounder: the bottom type.** Depth is how far down the screen the bottom echo sits, read against the
  left-edge ticks, with the lit range lamp (one, two or three bars) and the range knob's pointer giving
  the scale. The bottom type is told by shape first, then colour:
  - **Rock:** a ragged, stepped top with boulders, a thick red-brown echo, and a strong second echo at
    twice the depth.
  - **Sand:** a flat line with small, even ripples, a thin orange-and-yellow echo with no red, and a faint
    second echo.
  - **Mud:** smooth, with no red at all, a long soft blue tail, two layer lines beneath it, and no second
    echo.

  See `contact/sounder_bottoms_4x.png` for all three at three depths.
- **Loran-C: the getting-back, not the numbers.** A real set shows two time differences in digits. The
  skipper only uses them to get back to the same water, so this set shows that instead:
  - a **steer bar** of eleven segments: the lit one is where the stored numbers lie, port or starboard of
    the bow, and the centre segment means on track;
  - a **closing bar** of eight blocks that empties as the boat arrives;
  - ten **memory pips** that show which slots hold numbers and which one is selected;
  - the **fix lamp:** steady green is a good fix, blinking amber is numbers not to be trusted, dark is no
    chain heard.

  The keys carry pictograms: previous, next, save here, nudge less or more, clear. This maps straight
  onto `LoranReading`, `LoranSteer` and `LoranWaypointStore`. It does mean the logbook's "two numbers"
  never appear on screen (see the PR's open questions).
- **Plotter: a picture screen.** Coast, contour, route and the own-boat dart are drawn by the host from
  `NavChartSource` in four LCD tones. The range is a row of pips along the bottom, not a scale number.
  The keys carry pictograms: zoom in, zoom out, mark, cursor.
- **Radar:** the range is the range knob's pointer (six detents), never a number.
- **Compass:** the heading is the card under the red lubber line. A filled red arrowhead marks north, and
  long heavy ticks mark the cardinals.

## What the contact sheets show

- `contact/class_<n>_<name>_1x.png` and `_4x*.png`: each boat class's whole helm. The existing finished
  pieces are drawn in place from the reference renders: the wheel's top half, the lever through its
  window, the wind dial and the tiller. Where a class needs more than the band holds (1280 px and
  `MaxPieces = 11`), its extra pieces sit on an **overhead row above it, which is a proposal**. Real
  wheelhouses hang the radar, the radio and the switch panel from the deckhead. The band has no such row
  today. `contact/classes.json` lists each class's dash and overhead pieces with their widths.
- `contact/pieces_states_*.png`: every piece in its four states.
- `contact/sounder_bottoms_4x.png`: rock, sand and mud at three depths.
- `contact/beside_existing_4x.png`: the finished wind dial, flush compass and lever next to the new
  gauges and compasses, for the pixel size, outline and bezel match.
