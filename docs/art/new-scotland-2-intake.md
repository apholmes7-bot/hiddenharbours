# New Scotland, the city: what the game needs to take it in

The art is in `docs/art/rigs/new-scotland-2/`, the plan in `docs/design/new-scotland-city.md`. **Nothing here has been run in the game**: it was drawn and
checked in Node and Python on a machine without the game's engine. Nothing under `Assets/` or `tools/` was changed. These are notes; none of it is built. It comes after the first release.
What today's harbour needs is in `new-scotland-1-intake.md` and still holds.

## Decide first

1. **Two regions.** Today's harbour keeps its size, middle and numbers; the upper city is a second region of 960 x 280 m on its north edge (middle at world (4840, -512)). The plan, the pictures and
   the lists are all made that way.
2. **The strait gets a second door,** 280 m long, x 4360, y -652 to -372. The strait's artist closes that edge today with weather and signs from y -652 to 60: that has to open for these 280 m, or the
   upper city's water is only looked at, never sailed. Smallest first version: leave it closed. Nothing in the upper city needs a boat.
3. **One colour for the water.** The two finished pictures differ by day: the strait's deep water is `#2c4b5a`, New Scotland's `#3a5c65`. In the game one water shader draws both, so this may solve itself. Look at it once.

## What has to be built

Smallest first version named in each row.

| What | Smallest first version | Later |
|---|---|---|
| Region record and scene for the upper city | the scene with ground, colliders and the shared edge | its own market list and people |
| **The shared edge on foot and by lorry**, 960 m, no water in it | four crossings: the tram street's stairs, the Long Stair, Rope Lane, Quarry Road | the whole edge open |
| The harbour's yard wall, moved out 11 to 35 m round the slip | new height and colliders from `ground/` | |
| **The tram** | two cars on one rope: one number from 0 to 1 and back, the second car is always 1 minus the first; two minutes a way (2.2 m a second), every quarter of an hour. The player steps on, the screen follows, he steps off | bell, brake man, tickets, people getting on |
| **Walls the player walks behind** | terraces are true steps in the height file: a collider along each top edge, stairs as openings | |
| **Bridges over a lane** | closed doors at both ends, looked at only | walk across: two floors at one place is new for the game |
| **The hull on the slip** | one picture, changed by the calendar: winter the keel, spring stage 1, summer 2, autumn 3, launch day 4 | the player's own order drives the stage |
| Launch day | once a year at the big tide, a still scene with people and flags | she slides, 40 s, with wave and rope |
| **The time ball** | the ball at twelve heights; up five minutes to noon, down in one second at noon | the whistle with it, heard over the harbour |
| The yard's whistle | four times a day, one sound | people start and stop by it |
| Lamps by street | each lamp has a number (`lit` in `lists/lamps.json`); one street after the other, two minutes apart, from the quay up | the lamp man |
| Renting a floor in a warehouse | a store chest that keeps goods | prices that move with the month |
| Ice on the stairs | winter pictures of the flights | slower steps without sand |
| The ferry from the upper town | see below | |

**The ferry seen from above.** At the look-out the harbour is 270 m of map to the south and the player's window is 14 m. As on today's hill, the look-out needs its own wide picture
(a coin telescope or "sit down on the bench"): the camera goes south and out, and comes back. Smallest first version: the key scene as a still.

## How the pictures are handed over

- Every piece comes from a function: `node lib/cells2.cjs <outDir> 0/1 <names>` writes day, dusk, glow, winter, shadow, normal, height and a json with foot, lamps, size. The same seed gives the same file.
- **Day pictures are flat**: no cast shadow, no shade from the sky, no pool of light. The shadow is a mask of its own.
- **Normals** are in the picture's own space: x right, y up the screen, z to the viewer. **Heights** are millimetres above -10 m in red and green, counted from the ground at the pivot, as in the strait's kit.
  Nothing in the game reads that pair of heights yet; the lit sprite reads mask, normal, emit and a snow byte. `bake/` shows both forms for a few pieces.
- Cars, people and the ship's flags are pieces of their own.
- The ground pictures here show how it should look. The game paints its own from `ground/` (heights, still water, six paint files for each region). Today's ground kit leaves small steps where two of its own
  pictures of a street meet; `lib/road2.cjs` says in five lines why and cures it.

## Parts, each whole by itself

**Today's harbour is built first, as it is.** Then one part at a time, in this order. After each the place is whole: no street ends in the air, no door opens on nothing. A piece is counted in the first part
that needs it. The last column counts each different 8 x 8 pixel tile once, plus the light.

| Order | Part | Buildings | Things set down | New pieces | MiB | Why here |
|---:|---|---:|---:|---:|---:|---|
| 0 | today's harbour | 46 | as today | 0 | 0 | see `new-scotland-1-intake.md` |
| 1 | the tram, Halfway and the top | 3 | 182 | 34 | 1.6 | the picture people will remember, and the way up. It opens the second region: until the next parts stand, one walks between walls and heath |
| 2 | the warehouse row | 7 | 123 | 32 | 5.2 | the quay side of the city; nothing else has to exist |
| 3 | Office Street and the garden | 8 | 113 | 42 | 3.9 | one wall, its stair starts at the market |
| 4 | the rows east of the tram, and the gaps in today's streets | 19 | 361 | 102 | 11.6 | fills the hill between today's streets and High Street; can be split by row |
| 5 | the works by the brook | 5 | 42 | 26 | 1.7 | small sheds on today's road out |
| 6 | the great yard | 5 | 91 | 43 | 7.4 | moves the south wall. The hull is one picture at a time |
| 7 | High Street and the crescent | 12 | 150 | 52 | 12.2 | Quarry Road makes it a street for lorries |
| 8 | Church Street | 8 | 94 | 36 | 6.5 | two churches, the school |
| 9 | Upper Row, Top Row and the allotments | 8 | 196 | 16 | 4.0 | the last rows, and the gardens under the wood |
| 10 | the quarry | 2 | 39 | 19 | 1.2 | its road is there already |

`lists/placements.json` names the part of every thing, so a part can be switched on by its name. It also lists 846 things of today that give way: loose stacks, boulders, spruce in the gaps, the yard's old edge.
The woods, 2,904 trees among 3,727 wild things, are in `lists/wild.json`. They are all today's own trees and stones.

## Lists

All in `docs/art/rigs/new-scotland-2/lists/`, in metres of today's region: its middle (0, 0) is world (4840, -932), east x, north y. The upper region is y 280 to 560.

| File | What is in it |
|---|---|
| `placements.json` | 1,391 things set down by hand: piece, place, height of the ground, region, part, lot |
| `wild.json` | trees, shrubs and stones, one row a kind |
| `lamps.json` | 695 lights, each at a fitting that is drawn: street lamps with the order in which they come on, windows, shop lamps, yard masts |
| `people.json` | who, how many, from when to when, where, and what they do; the yard's whistle; the time ball |
| `sounds.json` | 25 sounds: where, how far one hears them, what they are. None is recorded |
| `parts.json`, `memory.json` | the parts, and the counting below |

`ground/plan.json` holds the plan itself: streets with their slopes, stairs, walls, lots, doors, soundings. `bake/manifest.json` holds every piece's place on its sheet, its pivot, its lamps and its shadow.

## Memory, and whether it is lighter than Finnigan's Landing

A count, not a measurement: nothing was loaded. It is counted as the city kit counts: RGBA32, one facing, no mips, each different tile once, light as one channel.

| | Buildings loaded | New art | Art from other kits | Together |
|---|---:|---:|---:|---:|
| Finnigan's Landing, 1,280 x 720 m | 162 | 34.1 | 10.7 | 44.8 |
| New Scotland, the harbour, 960 x 560 m | 92 | 29.8 | 18.2 | 48.0 |
| New Scotland, the upper city, 960 x 280 m | 31 | 28.3 | 1.1 | 29.4 |

- **Things are fewer.** The whole city has 123 buildings, a quarter fewer than 162. At any one time 92 or 31 are loaded: 43 and 81 percent fewer.
- **New art, one region at a time, is 13 and 17 percent lighter.** That is all the plan gives by itself.
- **The harbour region as a whole is 7 percent heavier,** because today's port already brings 18.2 of its own. Of the hull on the slip one stage is loaded, 0.8 to 3.6 more.
- **Both regions at once would be 57.8 of new art**, a good deal more than Finnigan's. So the join must unload one side, or hold only what stands within a screen or two of the seam.
- **Do not load the pieces as whole pictures.** They would need 175 MiB, by day only.

**What would make it truly light: one byte a pixel.** No piece has more than 240 colours by day, and for 482 of 488 day and dusk together fit one table of 255. With a table of colours for each piece the new art falls to a quarter,
53.2 to 13.3 MiB, and dusk costs nothing more. The game cannot do that today. It would help Finnigan's Landing as much. If it is not wanted, High Street (12.2) and the rows (11.6) are the parts to thin first.

## People: clothes and movements the kits lack

Everybody here is made from the kits' own bodies and clothes. Nothing was drawn to fill a gap, so some trades are told by their tools alone.

- **Clothes:** hard hat, goggles, welding mask, leather apron, cap with a badge, uniform jacket (customs, tram), nurse's dress, white coat, school satchel, work gloves, ear muffs. Winter coats for everybody.
- **In the hand:** umbrella, walking stick, brass horns for the band.
- **Movements:** kneel, hammer, plane a board, wind a crank, climb a ladder, ride on somebody's shoulders.

## Checked by code

Each check was spoiled once on purpose and noticed it. They read files and pictures. None is a game test.

| File | What it checks |
|---|---|
| `checks/ground2.cjs` | the frame; the strait's soundings; no step at the seam; today's ground kept outside the changed ground; nothing overlaps; the hill's view; every ship floats in her berth and on her way there at the lowest tide, 2.2 m below mean; the tanker's waiting place; the launch; every door reached dry; a lorry with a long trailer from every quay, and from the quarry, to the road out without reversing; the slopes |
| `checks/joins2.cjs` | the two regions meet to the pixel, by day and in winter; blocks meet; where nothing changed, the ground is today's own picture |
| `checks/art2.cjs` | every piece is drawn; no house stands twice; each fits its lot; nothing half see-through; normals and heights agree with the picture; the same seed gives the same picture; every street has light at night; people stand on ground |

## What only the game can tell

Speed and memory on a real machine; the lit look with the game's own light, shade, rain and snow; walking behind walls and under bridges; whether the tram feels good to ride; whether the join is noticed in play.
