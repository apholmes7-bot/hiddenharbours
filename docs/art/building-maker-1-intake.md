# Intake: building maker 1

**The description (`make`) and the pictures (`pictures`) can be tried by the game side now**: outside, floors, stairs, rooms and all stages. Nothing has been tried in the game.

| | |
|---|---|
| Source | `docs/art/rigs/building-maker-1/buildingMaker.js`, list version 1 (described in its README) |
| Scale | 32 px a metre, 40 degree camera, depth x 0.643 (20.57 px), height x 0.766 (24.5 px) |
| Headings | eight, `dir` as for the village houses: 4 faces the camera, 5 SE, 6 E, 7 NE, 0 N, 1 NW, 2 W, 3 SW |
| Mirroring | none: the light is from the upper left, so all eight are drawn |
| Pivot | the middle of the outer rectangle on the ground, a whole pixel; one place at all eight headings |
| Squares | whole 1 m squares; `plan().parts` holds each rectangle, `plan().rect` the outer one |
| Transparency | on or off, nothing between |

## The twelve

Memory is plain uncompressed pixels, each picture cut to its own size, day only; the night light would add as much again.

| Building | Squares (outer) | Front picture | All eight |
|---|---|---|---|
| Shed | 4 x 3 | 160 x 155 | 1.0 MB |
| Cottage | 7 x 5 | 256 x 286 | 2.6 MB |
| Corner cafe | 10 x 10 | 352 x 347 | 5.0 MB |
| Shop, flat above | 8 x 8 | 307 x 341 | 4.1 MB |
| Plant, goods door | 16 x 11 | 544 x 349 | 7.8 MB |
| Net loft | 7 x 10 | 256 x 437 | 4.5 MB |
| Saltbox | 9 x 7 | 320 x 308 | 4.2 MB |
| Boat shop | 11 x 10 | 384 x 434 | 5.8 MB |
| Tall house | 9 x 8 | 320 x 361 | 4.6 MB |
| Market, U shape | 14 x 10 | 480 x 308 | 6.3 MB |
| Fish stand | 6 x 4 | 224 x 186 | 1.8 MB |
| Boarding house | 13 x 9 | 448 x 535 | 7.8 MB |

## Numbers for a village

From `numbers.cjs`, in Node on the machine that drew these; **not measured in the game**. One heading, since a building stands one way; each layer cut to its own size.
"All layers" is near walls, roof, night light and every floor.

| Building | Description | Pictures, one heading | Outside only, RGBA | All layers, RGBA | All layers, one byte a pixel | Faces outside | As a mesh | Bytes to save |
|---|---|---|---|---|---|---|---|---|
| Shed | 1 ms | 16 ms | 0.11 MB | 0.22 MB | 0.06 MB | 55 | 6 KB | 253 |
| Cottage | 6 ms | 77 ms | 0.31 MB | 0.84 MB | 0.21 MB | 111 | 12 KB | 284 |
| Corner cafe | 2 ms | 38 ms | 0.53 MB | 1.32 MB | 0.33 MB | 151 | 16 KB | 419 |
| Shop, flat above | 2 ms | 44 ms | 0.47 MB | 1.34 MB | 0.34 MB | 199 | 21 KB | 435 |
| Plant, goods door | 2 ms | 49 ms | 0.81 MB | 2.10 MB | 0.52 MB | 159 | 17 KB | 424 |
| Net loft | 15 ms | 62 ms | 0.53 MB | 1.59 MB | 0.40 MB | 86 | 9 KB | 344 |
| Saltbox | 7 ms | 45 ms | 0.47 MB | 1.32 MB | 0.33 MB | 102 | 11 KB | 196 |
| Boat shop | 13 ms | 83 ms | 0.68 MB | 1.95 MB | 0.49 MB | 139 | 15 KB | 357 |
| Tall house | 11 ms | 70 ms | 0.54 MB | 1.54 MB | 0.38 MB | 238 | 25 KB | 265 |
| Market, U shape | 3 ms | 55 ms | 0.75 MB | 1.99 MB | 0.50 MB | 283 | 29 KB | 277 |
| Fish stand | 1 ms | 14 ms | 0.19 MB | 0.40 MB | 0.10 MB | 51 | 5 KB | 298 |
| Boarding house | 19 ms | 113 ms | 0.92 MB | 2.96 MB | 0.74 MB | 227 | 24 KB | 329 |
| 100 random, middle | 10 ms | 65 ms | 0.59 MB | 1.63 MB | 0.41 MB | 149 | 16 KB | 714 |
| 100 random, most | 47 ms | 156 ms | 1.33 MB | 4.28 MB | 1.07 MB | 285 | 30 KB | 1185 |

No building used more than 95 colours over all its layers, so one byte a pixel and a small colour table lose nothing.

| How many different buildings | |
|---|---|
| Pictures, four bytes a pixel, in 64 MB | about 39 of middle size, 15 of the largest |
| Pictures, one byte a pixel, in 64 MB | about 157 of middle size, 60 of the largest |
| Faces, as a mesh | 16 KB each: a thousand in 16 MB, plus one shared way of laying the surfaces |
| Drawing them when a village loads | about 65 ms each here, so 40 take under three seconds, or one every few frames out of sight |

**Settled by the director:** save only the short list and draw the pictures when a village loads. **Suggestion:** keep the floors only for a building someone is in. Faces are the better way if a building must turn while one looks.

**What the save must hold:** the short list (`shorten`), 196 to 435 bytes for the twelve, 714 in the middle and 1185 at most for random ones full of thin walls and finishes; and per building its square, heading and the day
the work began, a dozen bytes more. The script's list version (`v`) is in it. Pictures, squares, stairs and lamps are worked out again.

## Stages

`stakes footing frame roof finished weathered`, on one canvas and pivot, so going on is a change of picture. At `stakes` one can walk through; from `footing` on, the rectangles in `parts` block.
Doors, lamps and smoke count from `finished`; at `roof` the openings are dark holes. `weathered` is meant for ten years on; the list's own `age` is the wear a building starts with.

## What walks and what blocks

| | |
|---|---|
| Walls | each rectangle in `parts` blocks whole from outside; `floors[f].squares` is what one walks on inside |
| Doors | `doors[i].outside` and `.inside` are the squares to stand on; `faces.in` is the way one looks going in, `faces.out` going out |
| Goods | at doors with `goods: true`: goods doors, and a loft door upstairs |
| Hatch | the person serving stands on `inside`, the customer on `outside` |
| Stairs | `stairs[i].foot` and `.head` give the square and the way one faces; `path` the squares of the flight; `rise` its height |
| Thin walls | `dividers`: blocked between the two squares on either side, open at the squares in `doors`. `rooms` lists each room's squares |
| Steps | a door step reaches 1 m out on a stone or brick base, 0.45 m on a slab |
| Porch, outside stair | squares in `blocks`; the porch floor is as high as the base, so one walks on it |

A hand touches a door at `doors[i].hand` (x, y, height); at a hatch, the middle of its shelf.

## Lamps and smoke

`lamps` and `smoke` hold points in metres (x, y, height), only where a lamp, a chimney or a stove pipe is drawn. Windows, panes in doors and lamps are lit in the night picture.

## Not there yet

Door leaves indoors, and an open state for outside doors: the next piece, once this has been tried in the game.

## Wanted outside these folders

Nothing.
