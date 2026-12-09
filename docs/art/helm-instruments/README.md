# Helm instruments: source art

The band's missing instruments, and the ones it showed as stand-ins (a flat box, a blank plate, or a
word doing the job of a picture), drawn as pixel art at the band's own scale. Also refined: the existing
pieces that were weak or dated beside the rest (the tach, fuel and switch crops with printed numerals and
words, the gear letter, the flush compass card with 1 px numerals, the text-heavy radar and sounder
faces, and the tillers that lean by rotating a raster). The wheel, the lever, the wind dial, the dory
outboard tiller and the band's end caps are redrawn in the same hand: no keyline, a night form, no words,
and every moving part drawn at each angle as frames. The only characters anywhere are the numerals on two
gauge scales (the tach's 0 to 6 and the fuel gauge's E and F), asked for after the import was seen in game.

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

**Versions used for the committed sheets:** Python 3.13.18, numpy 2.5.3, Pillow 13.0.0. Every position is
snapped to a 2^-20 pixel grid before it is rounded to a pixel (`helmpx.snap`, `rsnap`, `snap_np`), so a
point that should land exactly on a half pixel rounds the same way when another Python, numpy or C library
puts it an ulp either side. Before that snap, a run on Python 3.14 with Pillow 12.2 gave 7 of the 134 sheets
2 to 24 pixels different (the compass cards, the autopilot knob and rudder needle, the radar body), and
the tillers' sampling left two more (the punt tiller's arm sheets). With the snap, a run on Python 3.14.6,
numpy 2.5.5 and Pillow 12.2.0 gives all 134 sheets and every piece JSON byte for byte the same as the
committed ones. Pillow only writes the PNGs, so its version changes the file bytes at most, never a pixel.

`reference/` holds renders of the existing rigs (wheel, lever, flush compass, wind dial, tiller), made by
`reference/render_reference.cjs` (Node + Playwright) from `docs/art/rigs/ui`. They are committed so
`contact.py` runs on Python alone, and they are used only for the before-and-after sheet. Re-run the Node
script only when one of those rigs changes.

```bash
python -I docs/art/helm-instruments/lookcheck.py
```

`lookcheck.py` counts single-pixel dots and dark outlines in every sheet (`--list` prints where). Dots
must stay at 0. The outline count is a guide, not a gate: most of its hits are the face showing between
two marks on a dark dial or screen, which is not a keyline.

| Path | What it is |
|---|---|
| `helmpx.py` | The pixel library: closed palette, the rigs' primitives (rowInset rounded rects, scanline circles, the rigs' `thickLine` and `stroke`, the same line with no holes), a shading step keyed from the fixed light, and the pictograms. |
| `make_helm_instruments.py` | Draws every piece and writes its sheets and its JSON. |
| `contact.py` | Composes the pieces and lays out the per-class contact sheets. It only reads the sheets and JSON. |
| `lookcheck.py` | Counts dots and dark outlines per sheet. |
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
  picture. Pictograms are ISO-style panel symbols. No digit or letter appears anywhere else: not on the
  Loran, not as a depth, not on the wind dial. The one exception, asked for after the import was seen in
  game, is numerals on a gauge scale: the tach (and twin tach) reads 0 to 6, the fuel gauge E and F. They
  are drawn in `helmpx.SCALE_FONT`, square strokes with no diagonal steps (4×7 on the large faces, 3×5 on
  the twin tach's small ones), in the major ticks' colour.
- **Needles three pixels wide.** Every needle is a stroke three pixels wide, so it is two or more pixels
  across at any angle at the band's 1080p scale (k = 1). By day it is orange; at night a red-orange
  (`#ff6f5c`), so it stands apart from the amber ticks and numerals.
- **Dials fill their housings.** Each round dial's bezel comes to within a pixel or two of the housing's
  face, which stays round it as the recess: 97 of 112 px across (87%) and 73 of 88 px (83%). That is the
  most the housing's face allows; 90% would run the bezel onto the housing's rim.
- **No dark outlines.** Shapes are told apart by tone, never by a near-black keyline around them. A
  bezel steps from its lit side to its shaded side; a needle is a light or coloured stroke; a housing's
  rim is the panel tone, one step darker than the face, not the plate's near-black rim.
- **No dots.** Texture is carried by flat shapes two pixels or larger: knurls are radial strokes, a rocky
  bottom is blocks, a dashed line has dashes of two or more. No checker fields: a pixel at the centre of a
  2×2 checker pattern takes its sides' colour, while a one-pixel diagonal line is kept as a line. A stroke
  two or more pixels wide is drawn solid (`Canvas.stroke`), so a needle or tick on a diagonal is a bar, not a
  ladder of one-pixel holes. Every piece's frames go through a despeckle
  pass before they are written, so no lone pixel survives, and `lookcheck.py` confirms it.
- **Light from the upper left, fixed** (the rigs' key, -0.60, -0.72). A part drawn at a new angle keeps
  its highlight where the light is.
- **Housings are the band's own shape.** `HelmBandPlateRender.Blank`'s inset 4/8, radius 6 and rim 2,
  transparent outside, with the rim in the panel tone (the ruling above) instead of the plate's near-black.
  Widths come from the band's set (16, 24, 64, 88, 96, 112, 120, 256). Every band piece is 144 tall.
- **Face-on.** The band is a dashboard seen from the helm, so every instrument is drawn face-on, as the
  band's existing pieces are. The world's three-quarter view does not apply to it.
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
| `helm_piece.tach` | 112×144 | Tachometer: 240° sweep, numerals 0 to 6 (thousands of rpm), red zone from 5 to 6, engine symbol | needle, 49 frames |
| `helm_piece.tach_twin` | 88×144 | Two tachometers, port above (red dot), starboard below (green dot), each with numerals 0 to 6 | two needles, 33 frames each |
| `helm_piece.fuel` | 88×144 | Fuel gauge: E and F at the ends, red band and heavy tick at empty, low-fuel amber lamp | needle, 25 frames + lamp |
| `helm_piece.temp_oil` | 64×144 | Water temperature (hot = red on the right) over oil pressure (low = red on the left) | two needles, 17 frames each |
| `helm_piece.speed` | 88×144 | Speed log: boat-and-wake symbol, plain chrome bezel | needle, 41 frames |
| `helm_piece.wind_speed` | 88×144 | Anemometer dial with its own face: the cup rotor on the face and a painted bezel arc, green, then yellow, then red from gale | needle, 41 frames |
| `helm_piece.warn_lamps` | 64×144 | Six lamps: oil, temperature, charge, glow plugs, bilge, low fuel | one lit overlay per lamp |
| `helm_piece.gear` | 24×144 | Gear lamps (ahead, neutral, astern) for the drive piece's 24 px column | one lit overlay of three |
| `helm_piece.tanks` | 64×144 | Three segmented bars: fuel port, fuel starboard, fresh water | three bars, 17 frames each |
| `helm_piece.switches` | 112×144 | Eight lit rockers with pictogram lenses, plus a blank cap. A lit lens is a dim neutral tone by day and amber at night; red is left to the warning lamps | rocker frames per symbol, on/off |
| `helm_piece.sounder` | 112×144 | Colour video echo sounder, showing depth and bottom type | echo strips (mask) or 15 composed frames |
| `helm_piece.loran` | 120×144 | Loran-C: steer bar, closing bar, memory pips, fix lamp, keypad | segment frames |
| `helm_piece.plotter` | 120×144 | Early-1990s monochrome LCD plotter | symbol stamps; the host draws the chart |
| `helm_piece.paper_chart` | 112×144 | A paper chart in a vinyl case, with a pencil and dividers on the course; at night a small red chart-lamp pool on them | static (the four states) |
| `helm_piece.radar` | 112×144 | Round CRT under a rubber daylight hood, head-up PPI | sweep, 48 frames; echo stamps; range knob |
| `helm_piece.compass` | 112×144 | Black-card compass, wordless: **wheelhouses** (Novi, Cape, sport fishers, draggers, ships). Minor marks every 10° are 2×2 blocks, so the ring keeps its shape as the card turns; the two beside each 45° tick are left out so it stands clear | card, 72 frames at 5° |
| `helm_piece.compass_white` | 112×144 | Ritchie-style white card, wordless: **open boats** (skiffs, RIBs, runabouts, sloops). Minor marks as on the black card | card, 72 frames at 5° |
| `helm_piece.autopilot` | 112×144 | Course knob, mode lamp, auto/standby lever, rudder-angle meter | knob 36, needle 15, lever 2, lamp 2 |
| `helm_piece.vhf` | 112×144 | Twelve-channel crystal VHF: channel knob, transmit and receive lamps, mic on a hook | knob 12, mic 2, lamps |
| `helm_piece.hauler` | 88×144 | Pot hauler valve: a red-ball handle out of a cast block, swinging up (pay out) or down (haul) about its boss; pressure gauge, pump lamp | handle 9 frames (detents 0, 4, 8), needle 21 |
| `helm_piece.winch` | 112×144 | Trawl winch: a valve per warp, each with the hauler's red-ball handle out of a cast block; pressure gauge, pump lamp | handles 9 frames each (detents 0, 4, 8), needle 21 |
| `helm_piece.twin_levers` | 120×144 | Twin binnacle levers with a gear-lamp column each | levers 9 frames each (LeverRig's nine-step throw) |
| `helm_piece.telegraph` | 88×144 | Engine order telegraph: handle on seven detents, order and answer windows | handle 7, lamps 7 |
| `helm_piece.portable_tank` | 112×144 card | Six-gallon outboard tank, with a gauge in the cap and a primer bulb | needle, 9 frames |
| `helm_piece.punt_tiller` | 195×228 card | The heavier punt tiller: TillerRig's parts on a wider grip and arm, a steel ferrule, a bigger collar with two bolts and a bigger cowl; drawn at nine leans | arm 9 frames (a pivot per frame), throttle segments 8 stamps per lean, run lamps 1 per lean |
| `helm_piece.dory_tiller` | 179×216 card | The dory outboard's tiller, TillerRig's parts kept: end cap, ribbed twist grip with the stop button, trim rocker, throttle channel, gear rocker with chevrons (no F and R), telltale pod, ribbed boot, kill switch and cord, clamp collar, cowl; drawn at nine leans | as the punt's |
| `helm_piece.wheel` | 256×144 | The destroyer wheel's top half, redrawn with WheelRig's geometry and light, no keyline, a night row | spokes 24 frames at 1.875° (eight spokes repeat every 45°) + the gold king spoke, 192 stamps |
| `helm_piece.lever` | 96×144 | The binnacle lever through the drive window, chrome or graphite, the throw re-centred | lever 25 frames, full astern to full ahead |
| `helm_piece.wind` | 112×144 | Wind dial without digits: red port half, green starboard half, bright close-hauled sectors, hull in the middle | needle, 72 frames at 5° |
| `helm_piece.cap` | 16×144 | The band's end cap, with the panel-tone rim | static |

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
  onto `LoranReading`, `LoranSteer` and `LoranWaypointStore`. The logbook's "two numbers" never appear on
  screen: the no-digits ruling keeps it that way.
- **Plotter: a picture screen.** Coast, contour, route and the own-boat dart are drawn by the host from
  `NavChartSource` in four LCD tones. The range is a row of pips along the bottom, not a scale number.
  The keys carry pictograms: zoom in, zoom out, mark, cursor.
- **Radar:** the range is the range knob's pointer (six detents), never a number.
- **Compass:** the heading is the card under the red lubber line. A filled red arrowhead marks north, and
  long heavy ticks mark the cardinals. The white card goes on open boats, the black card in wheelhouses.
- **Wind dial:** the needle points where the wind comes from, off the bow. The red half is wind on the
  port side, the green half starboard, and the two bright sectors are close-hauled (25° to 50°).
- **Clock:** none is drawn in this set. If one is added, it has ticks only, no numerals.

## What the contact sheets show

- `contact/class_<n>_<name>_1x.png` and `_4x*.png`: each boat class's band, day over night, with the
  redrawn wheel, lever and wind dial in their places. Every band fits the band as it is: at most 1280 px,
  at most 512 px on each side of the centred wheel, and `MaxPieces = 11`, caps included, in one row. There is no overhead row. Where a hull would carry
  more than fits, the band keeps the instruments the game already drives, and the class note says what
  was left out; any 112 px piece can take another's place. `contact/classes.json` lists each class's
  band, its width, the width on each side of the wheel, and its note.

| Class | Band (left to right) | Width | Left out for want of room |
|---|---|---|---|
| Dory (oars) | none | 0 | — |
| Outboard tiller boats | dory tiller or punt tiller card, gear lamps, portable tank | cards | — |
| Console skiffs and RIBs | cap, switches, tach, sounder, wheel, compass_white, fuel, lever (graphite) + gear, cap | 944 | — |
| Twin skiffs and RIBs | cap, switches, tach_twin, sounder, wheel, compass_white, fuel, twin_levers, cap | 920 | — |
| Runabouts | cap, switches, tach, temp_oil, sounder, wheel, compass_white, speed, fuel, lever + gear, cap | 1096 | autopilot (ruled out) |
| Novi lobster boats | cap, switches, tach, sounder, radar, wheel, compass, plotter, fuel, lever + gear, cap | 1176 | Loran (ruled out); hauler (see the next row), temp_oil, vhf, autopilot |
| Novi lobster boats, once a hauler can be driven (`5b_novi_hauler`) | cap, switches, tach, sounder, radar, wheel, compass, hauler, fuel, lever + gear, cap | 1144 | plotter, temp_oil, vhf, autopilot |
| Cape Islander | cap, switches, tach, sounder, loran, wheel, compass, radar, fuel, lever + gear, cap | 1176 | plotter (ruled out); temp_oil, vhf, autopilot. The radar holds the hauler's place until a hauler can be driven |
| Cape Islander, once a hauler can be driven | cap, switches, tach, sounder, loran, wheel, compass, hauler, fuel, lever + gear, cap | 1152 | radar (ruled: the hauler takes its place); temp_oil, vhf, autopilot |
| Sport fishers | cap, switches, tach_twin, sounder, radar, wheel, compass, plotter, tanks, twin_levers, cap | 1128 | temp_oil, vhf, autopilot |
| Draggers | cap, tach, sounder, radar, paper_chart, wheel, compass, winch, fuel, lever + gear, cap | 1168 | switches, warn_lamps, temp_oil, vhf, autopilot |
| Ships | cap, warn_lamps, sounder, radar, vhf, wheel, compass, plotter, autopilot, telegraph, cap | 1120 | temp_oil, tanks |
| Sloops | cap, switches, sounder, wind_speed, wind, wheel, compass_white, speed, autopilot, vhf, cap | 1136 | the auxiliary engine's gauges |

- `contact/pieces_states_*.png`: every band piece in its four states. `contact/tiller_states_*.png`: the
  two tiller cards in theirs.
- `contact/sounder_bottoms_4x.png`: rock, sand and mud at three depths.
- `contact/beside_existing_4x.png`: the existing wheel, lever, wind dial, flush compass and tiller renders
  over their redraws, for the pixel size and bezel match.
