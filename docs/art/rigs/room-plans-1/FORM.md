# One form for every room plan

`plans/<place>_<building>.json`, 94 files, form 1. `convert.cjs` makes them from the plan files of the four rooms kits; do not edit them by hand. `pictures.json` lists every picture they name: file, size, pivot, frames, how often used; `file` is null when nobody has baked it, `inGame` when it stands under `Assets` already.

**The frame.** House metres. The origin is the middle of the floor. **+y is toward the front door's side, +x is to your left as you come in.** `rect` is `[x0, y0, x1, y1]`. Heights (`z`, `high`) are metres above that storey's floor. `floor` is the ground floor's height above the ground, `rise` a storey's height above the ground floor.
**On the screen.** `screen.right` and `screen.down` are house directions. With `v = at - ground`, a point lands `dot(right, v) * 32` pixels right of the picture's `pivot` and `dot(down, v) * 0.6428 * 32 - (z - pivotZ) * 0.7660 * 32` below it. Directions such as `faces` are as seen: south is toward the camera.

| part | what it holds |
|---|---|
| `id`, `place`, `building`, `name`, `use` | `stp.ginny_cottage`; use is home, work, shop, public or the kit's own word |
| `record`, `from`, `people`, `special`, `notes`, `assumed`, `outside` | the outside's record; kit, plan file and dialect; the kit's own words, and what it guessed |
| `screen`, `size`, `ground`, `floor` | how it stands; width and length; where the building's ground point is |
| `storeys[]` | `id` (ground, upper), `rise`, and everything below |
| `pictures[]` | room picture: `file`, `size`, `pivot`, `pivotZ`, `strips` (the sheet with each partition once more by itself) |
| `strips[]` | `id`, `cell` in that sheet (x, y, w, h), `pivot`, `near`; `picture` when a storey has two |
| `outline`, `rooms[]` | outside of the walls; `id`, `name`, `kind`, `floor`, `wall`, `areas` |
| `partitions[]` | `rect`, `high`, `near`, `strip` |
| `doorways[]` | `at`, `clear`, `along` (the wall runs along x or y), `kind`: doorway, opening, or hatch (nobody walks through) |
| `doors[]`, `windows[]` | outside doors: `wall`, `at`, `line`, `clear`, `drawn`, `shut`, `main`, `room`; windows with `drawn: false` are in walls nobody sees |
| `stairs[]`, `holes[]` | `rect`, `foot`, `rise`, `to`; the hole in the floor above and where one arrives |
| `fixed[]` | what is painted into the room and blocks: a stage, a pit, a chimney |
| `rows[]` | one piece: `id`, `kit`, `key`, `name`, `way` (colourway), `options`, `picture`, `frame`, `at`, `z`, `faces`, `high`, `rect`, `blocks`, `mount`, `layer`, `near`, `on`; at times `flue`, `goods`, `big` |
| `places[]` | `use` (sit, sleep, toilet, wash, cook, serve, stand, browse, keeper, customer), `on` (the row), `at`, `z`, `faces`; `pillow` for a bed, `stand` for a toilet |
| `lamps[]`, `lit` | `id` (the row), `at`, `z`; `drawn: false` is a ceiling light with no picture; `lit` says which burn in the `evening` and at `night` |
| `sets` | by name: `takeAway` (row ids), then `rows`, `places`, `lamps` to add. Supper and empty in St Peters' hall; closed, shut, sheets, stripped |
| `festive` | `rows` to add in that season |

**Drawing.** 1. the room picture. 2. `layer: floor`, by `near`. 3. `layer: wall`, by `near`, which there is only an order. 4. Everything that stands, strips and people among it, by `near`: metres down the screen from the middle of the floor; the smaller first. 5. `layer: on` straight after the row in `on`, whatever its own place.
**Blocking.** The outline (walls 0.2 m as drawn), `partitions`, `stairs`, `holes`, `fixed`, and rows with `blocks`.
**Ids** are the kit's key and the row's number, so they stay while the kit's list keeps its order. Rows of a set begin with its name.

## Filled in from the kits' own code

A plan file is silent about some things, and the converter asks the kit's own code: how a piece is mounted, how high it is, the `rect` of a piece that does not block, the colourway when none is named, a picture's name when none is given. St Peters' street doors get their width there (1.05 m; the hall 2.20 m). Room `kind` exists in Nine Mile Creek only, `floor` and `wall` finishes in the other three.

## Left out, and why

| dialect | key | why |
|---|---|---|
| all | `axes`, `units`, `groundPoint` | words about the old frame; this page has the one frame |
| Nine Mile Creek | `schema` | the old form's own name |
| Nine Mile Creek | `frontDoors.id`, `ceilingLamps.kind`, `ceilingLamps.note` | its place in the list; the same word in all 28; `drawn: false` says it |
| Nine Mile Creek | `rows.topM` | the same as `z + high` |
| Cumberland, Rice Point | `onScreen` of doors and windows | follows from `wall` and `screen` |
| St Peters | Ginny's `x` | **turned about**, so that hers obeys the same rule as the rest (`FAULTS.md`, 1) |

`lib/dialects.cjs` lists every key of every dialect with where it went. A plan file with a key that is not in the list stops the converter, and so does a row the kit's code and the plan file disagree about.

## What the form does not know

Light, fire, water and sound; which pieces open or work; prices; who sleeps in which bed; the inner walls' strips in Nine Mile Creek, which were never baked.

## Running it

`node convert.cjs`, then `node checks/check.cjs --prove` (two minutes). After a change in a kit: `convert.cjs`, `checks/check.cjs --write`, `checks/write.cjs`, `checks/maps.cjs`, `checks/compare.cjs`, and read what changed. The check needs the pictures of the golf carts and appliances: `git lfs pull --include="Assets/_Project/Art/Sprites/Cumberland/Course/**,Assets/_Project/Art/Resources/Appliances/**"`.
