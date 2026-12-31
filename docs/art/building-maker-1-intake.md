# Intake: building maker 1

**Nothing here is ready to be loaded into the game.** This is step 1 of 7, shown for judgement. It says what already holds, so that the
game side can object early.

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
| Shed | 4 x 3 | 154 x 155 | 1.0 MB |
| Cottage | 7 x 5 | 250 x 269 | 2.5 MB |
| Corner cafe | 10 x 10 | 346 x 347 | 4.4 MB |
| Shop, flat above | 8 x 8 | 295 x 341 | 3.7 MB |
| Plant, goods door | 16 x 11 | 538 x 349 | 6.6 MB |
| Net loft | 7 x 10 | 250 x 437 | 4.3 MB |
| Saltbox | 9 x 7 | 314 x 308 | 4.0 MB |
| Boat shop | 11 x 10 | 378 x 430 | 5.3 MB |
| Tall house | 9 x 8 | 316 x 361 | 4.4 MB |
| Market, U shape | 14 x 10 | 476 x 298 | 6.0 MB |
| Fish stand | 6 x 4 | 218 x 186 | 1.6 MB |
| Boarding house | 13 x 9 | 442 x 535 | 7.1 MB |

A picture takes about 18 ms in Node on the machine that drew these. Not measured in the game.

## What walks and what blocks

Each rectangle in `plan().parts` blocks whole. Beyond it, at ground level: a door step reaches 1 m out on a stone or brick base and 0.45 m on a slab;
a porch 1 m, and its step 0.4 m more; an outside stair 1 m, over five squares along the wall. A person uses a door from the square in front of it, facing the wall;
goods go in and out at doors of kind `goods`. `plan().openings` holds every door's wall, place and width.
**Door, stair and hand places are not yet given as squares.** That is step 3.

## Lamps and smoke

After `faces(plan)`, `plan.lamps` and `plan.smoke` hold points in metres (x, y, height), only where a lamp, a chimney or a stove pipe is drawn.
The night light picture is made but has not been judged.

## Not there yet

Layers for roof and near walls, floors by themselves, inside stairs, rooms, building stages, the 300-building test, numbers for a whole village.

## Wanted outside these folders

Nothing.
