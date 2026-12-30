# Vehicle dashes, set 1

A dash of its own for every land vehicle, drawn at the boats' helm scale: one art pixel, flat stepped tones, a
closed palette, light from the upper left, no words. Source art and data only: nothing here is imported or wired up.

Open `page/index.html` in a browser (no network needed), pick a vehicle and drive.

| Path | What it is |
|---|---|
| `defs/` | One drawing a dash. `_open.cjs` holds the handlebars, `_cab.cjs` what closed cabs share |
| `lib/` | Palette and shapes, dials, lamps, wheels, pictures, and the code that makes pieces |
| `sheets/`, `pieces/` | The PNGs, and one JSON a piece, `dash_piece.<name>`, formed as the boats' |
| `dashes/` | One JSON a dash, `vehicle_dash.<name>`: vehicles, stack, slots, touch areas, `cab` |
| `behaviour.md` | A table a vehicle: control, keys, gamepad, touch, what moves, what she does, status |
| `page/` | The page to drive them on |
| `review/` | Pictures: states at 1x, driver's half at 4x, contact sheets, the three windows |

```bash
node docs/art/rigs/ui/vehicle-dashes-1/bake.cjs            # everything; or name some dashes
node docs/art/rigs/ui/vehicle-dashes-1/tools/check.cjs     # ends in RESULT: PASS or FAIL
node docs/art/rigs/ui/vehicle-dashes-1/tools/check.cjs --prove
node docs/art/rigs/ui/vehicle-dashes-1/tools/windows.cjs NAME   # needs a browser through Playwright
```

## How a dash is put together

Draw the `stack` in order. Each entry names a piece, where it stands (`at`), and its layer: body, paint, instrument,
lamps, part, wheel, over, wet. A piece is its body cell for the state (`day, night, off, broken`), then its parts. An
entry with `vehicles` is drawn on those only. One with `at_steer` moves with the bars: it has a place for each wheel frame.

- **Slots.** Each holds an instrument or a blank plate of the same size. `proposal` names a gauge whose value the game does
  not have; the blank stands there until it does. `alternate` is the same dial with numerals, to compare.
- **Speed.** The needle reads the size of the speed, forward or back, against `speed_full_scale`. All vehicles that share
  a dash share its scale.
- **Paint.** One loose piece takes her paint: a frame for each scheme, its ramp read from `PaintSchemes/` or, where a scheme names
  one, from her rig. Night is two steps down each ramp, as in the rigs.
- **Phone.** The same art, sunk so its top 104 rows show. `phone.x` is where the 844 pixel stretch begins; its last 132
  are under the two pedals.
- **`broken`** draws no needle frame: the bent needle is in the body cell. `off` draws the needle's `off_frame` and no lamp.
- **`wet`** lies over an open machine in rain. Closed cabs have none.
- **`cab`** is her dash as a later rig could show it through the glass, 32 pixels a metre, drawn at that size.

## Added ramps

Besides the boats' ramps: `iron`, `rubber`, `cloth`, `galv`, `trim` (all road rigs), `plastic` (sedan rig), `cream`
(tractor rig), `shingle`, `sage`, `slate` (work fleet paints), and the paint ramps of each vehicle. They are listed with
their colours in `lib/px.cjs`.
