# The Cumberland finish: one weather for every building

Cumberland's buildings were drawn once with the right shapes and empty surfaces: a flat grey sheet for a roof, a flat blue
rectangle for a window, every wall painted yesterday. This folder is the second pass. It is not a kit of its own: it is what
the kits call after they have laid a building's faces, so one change here changes all of them. No wall, door, floor or
ground point is moved by it.

| File | What it is |
|---|---|
| `cmbFinish.js` | Roofs, walls and glass. `apply(C, from, options)` reads back the faces a builder has laid since `from` and dresses them; `dress(kind, fn)` wraps a kind that lays its own; `night()` lights each finished window by its room; `known()` stops the bake at a colour ramp nobody has named (it would be drawn as brick). |
| `cmbDetails.js` | The parts that make one building unlike the next: dormers on any side, cross gables, a hung bay, ventilators, a cupola and vane, the widow's walk, a roof ladder, barn doors, the hay door and its hoist, the stave silo, porch furniture, the church bell, a hull in a shed. |
| `snow.cjs` | Light snow as a picture of its own per building, in the houses' own mask format (`Art/Resources/HouseSnow/`). |
| `records.cjs` | Reads a key-scene record without the yard kit's rows, for the kits that draw the rest. |
| `checks/check-finish.cjs` | Holds the buildings to the eye's rules (below). `checks/places.tsv` is where every building stood before this pass. |
| `review/` | `row_day_1x.png`, `row_night_1x.png`: every building beside Nine Mile Creek's garden cape, before and after. |

## How it draws

- **Roofs**, six kinds: `cedar`, `asphalt`, `slate` (single shingles in two close tones and a rare third), `seam`, `tin` (sheets, ribs, laps)
  and `tar` (strips of felt). A course is counted in the picture's pixels, so a slope reads the same whichever way it is
  turned. A roof has one or two mended areas, whole courses with a clean edge; old ones carry moss at the eave, or a few wide
  runs of rust, each from a lap and none as long as its sheet, and a ridge that hangs up to 0.22 m in its middle. Valleys are leaded, ridges capped.
- **Walls**: each clapboard, shingle or upright board has its own length and tone. One plain step of shade lies under each sill. Paint
  goes thin at the foot and at the west end, where the weather comes from. `half` leaves a stretch unpainted.
- **Windows**: the frame's shadow, a darker upper sash, the sill thrown back in the foot of the glass, one glint, and what the
  owner hung: drapes, a half curtain, a blind, a plant, a lamp, shelves of goods, boards for the winter, coloured glass.
- **Night**: each window belongs to a room: amber (A), pale (B), low (C) or dark (-). The `_glow` picture holds the lit glass
  only. No lamp is painted; the lamps are in the sidecars, where they were.
- Texture is whole shingles, sheets, boards and patches of two pixels or more. No dots, no dither, no outline. The same
  `seed` always draws the same thing; there is no clock and no unseeded random number.

## Giving a building its finish

A house recipe takes `finish: { seed, age, roof, ... }`, `before: (C) => ...` for gables, dormers and bays (they are finished
with the rest) and `extras: (C) => ...` for what stands on or against it. The header of `cmbFinish.js` lists every option.
`age` is `kept`, `tired` or `old`. Every building has its own seed: never share one.

## Check it

    node docs/art/rigs/cmb-finish/checks/check-finish.cjs [--table] [--only <name>]          about a minute, four processes
    node docs/art/rigs/cmb-finish/checks/check-finish.cjs --root <old checkout>/docs/art/rigs

No roof over 45 % in one tone and no bare slope over 6 m; four tones or more in every window over 12 px; no building with all
its windows one tone at night; any two houses 12 % apart as black shapes, any two garages 10 %; a yard group within 6 m of
every building; every building on the ground, door, facing and rows it had; at most 5 % speckle. Run on the art as it was
before (`origin/feat/cmb-village-art`), the first five fail. That is how we know the check looks at the right thing.

Any change here changes every kit's pictures: bake all of them (`cmb-*-kit/bake.cjs`), then run each kit's own check.
