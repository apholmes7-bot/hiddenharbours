# Shore plant kit 6

Everything that grows in or beside the sea, and the weed that comes loose from it: 17 plants, 55 bed and stand pieces, the
floating clumps, the washed-up clumps and the wrack line. All of it is drawn by one file, so one plant has one shape, one set
of tones and one light wherever it lies.

It starts from plant rig 5.1 (`../plants/plantIsoRig5.js`, not edited) and keeps its contract. What the game needs to take it
in is in `docs/art/shore-plants-6-intake.md`. **None of this has been run in Unity.**

| File | What it is |
|---|---|
| `shorePlantRig6.js` | the rig, global `ShorePlantRig6`. Plain JavaScript, no imports |
| `bakeShore.js` | the bake contract, global `ShoreBake6`: which picture goes where |
| `bake.cjs` | `node bake.cjs` rewrites `catalog.json` and `loose/`; `node bake.cjs <folder>` writes every page |
| `catalog.json` | every state of every plant and piece: size, pivot, height, page, place |
| `loose/` | the four floating sheets and their `DriftWeed.json`, in the old kit's own form |
| `checks/check.cjs` | the checks, about 25 seconds. `--break` damages the rig and expects every check to fail |
| `sheets.cjs` | draws every picture in `proof/`, about 10 seconds |
| `AUDIT.md` | what was there before, drawn and measured |

After a change to the rig: `node bake.cjs`, `node checks/check.cjs`, `node sheets.cjs`, then look at every sheet at 1x.

## Look first
- `proof/shore-low-noon`, `shore-half-noon`, `shore-high-noon`: the same 20 m of shore at three tides, a villager for size.
- `proof/flats-today` and `flats-rig6`: 20 x 15 m of flats at low tide, now and with beds.
- `proof/gate-*`: today beside rig 6, dry, awash and covered, at noon, sunset and night.
- `proof/kit-sea`, `kit-marsh`, `kit-loose`, `beds-*`, `stands`, `raked`: the drawings alone.

The water in these pictures is a simple stand-in (darker and bluer with depth), not the game's.

## How a plant answers the tide
The game asks for one of five depths. Each has a pose, and depths with the same pose share one picture.

| | dry, -0.85 m | 0 m | 0.5 m | 1 m | 2 m |
|---|---|---|---|---|---|
| kelps, wracks, eelgrass | dry | dry | awash | covered | covered |
| Irish moss, sea lettuce, dulse, half-grown beds | dry | dry | covered | covered | covered |
| cordgrass, cattail, threesquare, black rush | dry | dry | standing in 0.5 m | standing in 1 m | dry picture |
| hay, glasswort, marram, beach pea, sea lavender, raked stubs | dry | dry | dry | dry | dry |

- **Dry:** fallen, heavy, lapped like thatch, combed one way by the ebb (down the shore and a little east).
- **Awash:** the stalks lean up, the tips lie flat on the water. The wet part of weed is one
  tone darker, with only a breath of the sea in it: 5.1's blue made pale wedges of the stalks. Marsh plants keep 5.1's blue.
- **Covered:** up and streaming with gaps between. **No water is painted on it and nothing is cut away.** The game's water
  does the darkening and the blue.
- A marsh plant too short to stand out of a depth (a seedling in 1 m) keeps its dry picture there.
- Moss, lettuce and dulse are a hand high. They have an awash drawing (`pose: 'awash'`), but none of the five depths falls in
  that hand of water, so the bake does not hold it.
- `heightM` in the catalog is **the height the game should compare with the water**, not the drawn height. See the intake.

## The plants
Sea: `SugarKelp` `IrishMoss` `Eelgrass` `KnottedWrack` `Bladderwrack` `SeaLettuce`, new `HorsetailKelp` `Dulse`.
Marsh: `Cordgrass` `Glasswort` `SaltmeadowHay` `BlackRush` `Cattail` `Threesquare`, new `SeaLavender`.
Dune: `MarramGrass` `BeachPea`. The true sizes are 5.1's table; nothing is drawn larger than it.

The two brown wracks use the cliff-foot rockweed's six tones exactly, so the weed on the flats, afloat, in the wrack line and
at the foot of a cliff is one plant.

## The pieces
Each answers the same calls as a plant, by name: `ShorePlantRig6.frame('KnottedWrack.bed3', { variant, season, water })`.
Four variants each. The pivot is the middle of the patch on the ground. The near rim of a stand of tall grass is low and broken, so a
marsh does not start as a wall.

| Name | What | Looks a year |
|---|---|---|
| `.bed2` `.bed3` `.bed5` | 1.5, 3 and 5 m beds (a dry 5 m bed of wrack has two or three darker, stiller places in it): both wracks, sugar kelp, eelgrass, Irish moss (horsetail kelp has no 5 m) | 2: fresh in spring and summer, worn in autumn and winter |
| `KnottedWrack.drape2` `.drape3` | 1.5 and 3 m of wrack over the lip of a ledge. The pivot is on the lip | 2 |
| `.stand2` `.stand3` | 1.5 and 3 m stands: the marsh plants, marram, sea lavender; beach pea has the 3 m only | 4 |
| `MarramGrass.line3` | a 3 m line of tufts | 4 |
| `.cut2` `.cut3` `.cut5` | the same bed just raked: stubs. Both wracks and Irish moss | 1 |
| `.half2` `.half3` `.half5` | the same bed half grown back | 1 |

A raked piece has the same patch as the bed of the same size and variant, so one can take the other's place.

## Loose weed
`ShorePlantRig6.loose(set, name, { variant, row, season })`

- `float`: `Bladderwrack` (4), `SugarKelp` (3), `Eelgrass` (4), `TornMat` (3). The old cells, rows and points.
- `washed`: `wisp`, `clump`, `mat`, four of each, in the old three cell sizes.
- `line`: eight lengths of wrack line, 1.6 to 3.8 m. `from` and `to` are the pixels where it joins the piece before and after.
- `scrap`: six small bits to break the line up.

## The checks
`tide` dry and covered share little outline, `whole` nothing is cut out of a covered plant, `told` every state tells the game a
height that puts it on the right side of the water, `beds` pieces differ and have no straight edge, `repeat` 30 x 30 m with no
twin within 4 m, `speckle`, `flat` no outline, no dither, one pixel size, `colour`, `size`, `anchors`, `memory`, `nothing_lost`,
`same_seed`, `kept` the lists here are current, `line`.

Speckle is counted over the eight pixels round each one, as 5.1 was measured (it gives the brief's own numbers for 5.1). Worst
here is 1.8 %. Counted over the four sides only, thin grass reaches 22 %, because a one-pixel blade that leans is a diagonal.

## Memory, at 11 bytes a pixel
| Plant | 5.1, MB | One plant, MB (pictures) | Its pieces, MB | Together |
|---|---|---|---|---|
| SugarKelp | 10.95 | 2.68 (144) | bed2 0.76, bed3 2.00, bed5 3.83 | 9.27 |
| IrishMoss | 4.10 | 0.61 (96) | bed2 0.29, bed3 0.84, bed5 1.98, cut2 0.06, half2 0.10, cut3 0.17, half3 0.37, cut5 0.44, half5 0.89 | 5.74 |
| Eelgrass | 5.49 | 1.46 (144) | bed2 0.76, bed3 1.73, bed5 3.61 | 7.55 |
| KnottedWrack | 7.06 | 1.46 (144) | bed2 0.62, bed3 1.45, bed5 2.90, cut2 0.05, half2 0.10, cut3 0.19, half3 0.35, cut5 0.43, half5 0.77, drape2 0.47, drape3 0.88 | 9.66 |
| Bladderwrack | 5.05 | 1.30 (144) | bed2 0.51, bed3 1.50, bed5 3.49, cut2 0.06, half2 0.12, cut3 0.19, half3 0.43, cut5 0.53, half5 1.06 | 9.19 |
| SeaLettuce | 4.42 | 0.59 (96) | none | 0.59 |
| Cordgrass | 10.85 | 2.12 (120) | stand2 1.60, stand3 3.70 | 7.42 |
| Glasswort | 3.32 | 0.28 (48) | stand2 0.22, stand3 0.77 | 1.26 |
| SaltmeadowHay | 4.58 | 0.41 (48) | stand2 0.34, stand3 0.92 | 1.67 |
| BlackRush | 3.33 | 0.37 (72) | stand2 0.57, stand3 1.33 | 2.27 |
| Cattail | 11.42 | 2.00 (124) | stand2 1.30, stand3 3.11 | 6.41 |
| Threesquare | 5.32 | 0.71 (96) | stand2 0.74, stand3 2.06 | 3.51 |
| MarramGrass | 6.38 | 0.49 (48) | stand2 0.34, stand3 0.88, line3 0.63 | 2.35 |
| BeachPea | 5.89 | 0.83 (48) | stand3 0.92 | 1.75 |
| HorsetailKelp | new | 1.92 (144) | bed2 0.79, bed3 1.79 | 4.50 |
| Dulse | new | 0.40 (96) | none | 0.40 |
| SeaLavender | new | 0.17 (48) | stand2 0.26, stand3 0.67 | 1.09 |
| Loose weed | | | the wrack line and washed-up page 0.77, the floating sheets 0.31 | 1.08 |
| **All** | **88.17** | **17.79** | **57.92** | **75.71** |

The 14 plants alone fall from 88.2 MB to 15.3 MB, because depths and seasons that look the same share a picture. The beds, stands,
new plants and raked beds use the rest. To save more, drop the worn look of the 5 m beds first (about 8 MB), then `Cordgrass.stand3`
from four seasons to two (about 2 MB).

## What still reads wrong
- The stalks of awash wrack spread from one point, so a lone plant looks a little like a bird's foot. In a bed it does not show.
- Eelgrass all leans one way, as asked. Where big beds overlap at low tide their rims line up and read a little like brush strokes.
- Raked stubs are small separate tufts. A raked bed reads as thin weed, not at once as cut.
- A 3 m stand has one pivot in its middle, so a person walking through it goes in front of or behind all of it at once.
- Horsetail kelp under water can look like a palm leaf when it stands alone. In a bed it reads as kelp.
- Marram and black rush are on the dark side. Winter hay still has dark hollows. Covered dulse is a small hedge.
- Some holes in the 5 m wrack beds are too round.
- At night dark weed is hard to see, as it is today. The beds now have more lit tips, but the wracks keep the cliff-foot rockweed's six
  tones, so there is no lighter tone to give them. If it is too dark in the game, the night light is the thing to turn.
