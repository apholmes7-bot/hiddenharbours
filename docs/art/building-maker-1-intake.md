# Intake: building maker 1

**The description (`make`) and the pictures (`pictures`) can be tried by the game side now**, for the outside, the floors and the stairs. Steps 1 to 4 of 7 are done;
building stages, room finishes and the numbers for a whole village are not. Nothing has been tried in the game.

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
| Cottage | 7 x 5 | 250 x 286 | 2.5 MB |
| Corner cafe | 10 x 10 | 346 x 347 | 4.4 MB |
| Shop, flat above | 8 x 8 | 295 x 341 | 3.7 MB |
| Plant, goods door | 16 x 11 | 538 x 349 | 6.6 MB |
| Net loft | 7 x 10 | 250 x 437 | 4.3 MB |
| Saltbox | 9 x 7 | 314 x 308 | 4.0 MB |
| Boat shop | 11 x 10 | 378 x 434 | 5.3 MB |
| Tall house | 9 x 8 | 316 x 361 | 4.4 MB |
| Market, U shape | 14 x 10 | 476 x 298 | 6.0 MB |
| Fish stand | 6 x 4 | 218 x 186 | 1.6 MB |
| Boarding house | 13 x 9 | 442 x 535 | 7.1 MB |

Night light, roof and near walls are each a further picture of the same size, and so is each floor. Kept whole at all eight headings, a building needs the figure above
once for each layer: about 5 times for one floor, 6 for two. Keeping only the heading in use divides everything by eight. All of it is drawn again from the list, so nothing needs saving but the list.

Time in Node, on the machine that drew these: about 10 ms for the description, about 450 ms for all layers at all eight headings. Not measured in the game.

## What walks and what blocks

| | |
|---|---|
| Walls | each rectangle in `parts` blocks whole from outside; `floors[f].squares` is what one walks on inside |
| Doors | `doors[i].outside` and `.inside` are the squares to stand on; `faces.in` is the way one looks going in, `faces.out` going out |
| Goods | at doors with `goods: true`: goods doors, and a loft door upstairs |
| Hatch | the person serving stands on `inside`, the customer on `outside` |
| Stairs | `stairs[i].foot` and `.head` give the square and the way one faces; `path` the squares of the flight; `rise` its height |
| Steps | a door step reaches 1 m out on a stone or brick base, 0.45 m on a slab |
| Porch, outside stair | squares in `blocks`; the porch floor is as high as the base, so one walks on it |

A hand touches a door at the edge of its panel, 1.05 m over the door's foot. **Hand points are not given one by one.**

## Lamps and smoke

`lamps` and `smoke` hold points in metres (x, y, height), only where a lamp, a chimney or a stove pipe is drawn. Windows, panes in doors and lamps are lit in the night picture.

## Not there yet

Building stages, wear after ten years, room finishes and rooms within a part, numbers for a whole village.

## Wanted outside these folders

Nothing.
