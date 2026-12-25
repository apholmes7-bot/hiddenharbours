# New Scotland, the city: what the game needs to take it in

The art is in `docs/art/rigs/new-scotland-2/`, the plan in `docs/design/new-scotland-city.md`. **Nothing here has been run in the game**: it was drawn and
checked in Node and Python on a machine without the game's engine. Nothing under `Assets/` or `tools/` was changed. These are notes; none of it is built. It comes after the first release.
What today's harbour needs is in `new-scotland-1-intake.md` and still holds.

## Decide first

1. **Two regions.** Today's harbour keeps its size, middle and numbers; the upper city is a second region of 960 x 280 m on its north edge (middle at world (4840, -512)). The plan, the pictures and
   the lists are all made that way.
2. **The strait gets a second door,** 280 m long, x 4360, y -652 to -372. The strait's artist closes that edge today with weather and signs from y -652 to 60: that has to open for these 280 m, or the
   upper city's water is only looked at, never sailed. Smallest first version: leave it closed, and close the 120 m of sea on the shared edge with it. Nothing in the upper city needs a boat.
3. **One colour for the water.** The two finished pictures differ by day: the strait's deep water is `#2c4b5a`, New Scotland's `#3a5c65`. In the game one water shader draws both, so this may solve itself. Look at it once.

## What has to be built

Smallest first version named in each row.

| What | Smallest first version | Later |
|---|---|---|
| Region record and scene for the upper city | the scene with ground, colliders and the shared edge | its own market list and people |
| **The shared edge on foot and by lorry**, 960 m. Its west 120 m is open sea, 20 m deep, and the brook crosses it once | five crossings: the tram street's stairs, the Long Stair, the steps from the hill, the close from Long Row to High Street, Quarry Road; the sea part closed to boats | the whole edge open |
| The harbour's yard wall, moved out 11 to 35 m round the slip | new height and colliders from `ground/` | |
| **The tram** | two cars on one rope: one number from 0 to 1 and back, the second car is always 1 minus the first; two minutes a way (2.2 m a second), every quarter of an hour. The player steps on, the screen follows, they step off | bell, brake man, tickets, people getting on |
| **Walls the player walks behind** | terraces are true steps in the height file: a collider along each top edge, stairs as openings | |
| **Bridges over a lane** | closed doors at both ends, looked at only | walk across: two floors at one place is new for the game |
| **The hull on the slip** | one picture, changed by the calendar: winter the keel, spring stage 1, summer 2, autumn 3, launch day 4 | the player's own order drives the stage |
| Launch day | once a year at the big tide, a still scene with people and flags | she slides, 40 s, with wave and rope |
| **The time ball** | the ball at three heights, all drawn: down, half way, up. Up five minutes to noon, down in one second at noon | the whistle with it, heard over the harbour |
| The yard's whistle | four times a day, one sound | people start and stop by it |
| Lamps by street | each street lamp has a number (`lit` in `lists/lamps.json`); one street after the other from the quay up, in eight steps twelve minutes apart, from half past six | the lamp man |
| Renting a floor in a warehouse | a store chest that keeps goods | prices that move with the month |
| A loan from the seamen's bank | one sum against a ship the player owns, paid back with each cargo | interest, a refusal, a second house to ask |
| Buying charts at the chart maker's | a shop with one thing: the next stretch of the chart, uncovered when it is bought | charts with corrections, sold on |
| Papers at the customs house | one conversation when the player's ship has come from another city; the hold opens after it | a paper to fetch before sailing |
| The board of wanted goods in the shipping office | the special orders the game's stores have already, hung on one board for two cities | orders with a day by which they are wanted |
| Bringing the yard what it lacks | an order for steel, timber or ironwork; each one brought moves the hull's stage one week forward | the yard stops when a thing is missing |
| Choosing her lines in the mould loft | one question with three answers when the ship is ordered | the lines change how she handles |
| The yearly visit to the dry dock | mending a boat as the game has it already, at one more place | a clean bottom makes her faster |
| The trail of eleven bronze plates | eleven things to read (`trail` 1 to 11 in `lists/placements.json`), each drawn and in its place; the bench at the end has a short text | a note in the player's book that fills up plate by plate |
| The oil store on the quay | a picture, and the ship's tank filled at the quay as in Finnigan's Landing | a store that runs low until the tanker comes |
| Ice on the stairs | winter pictures of the flights | slower steps without sand |
| The ferry from the upper town | see below | |

**The ferry seen from above.** At the look-out the harbour is about 400 m of map to the south and the player's window is 14 m. As on today's hill, the look-out needs its own wide picture
(a coin telescope or "sit down on the bench"): the camera goes south and out, and comes back. Smallest first version: the key scene as a still.

**One time on the world chart differs.** The chart now draws a longer lane for the two ferries and has both at their berths at 17:40. The brief for this city says the ferry times stay, so everything here keeps 17:14.
If 17:40 becomes true, the nine people who walk up from the ferry (`people.json`, 17:15 to 18:00) go 26 minutes later, the third panel of sheet 4 is drawn again, and two sentences of the design page change.

## How the pictures are handed over

- Every piece comes from a function: `node lib/cells2.cjs <outDir> 0/1 <names>` writes day, dusk, glow, winter, shadow, normal, height and a json with foot, lamps, size. The same seed gives the same file.
- **Day pictures are flat**: no cast shadow, no shade from the sky, no pool of light. The shadow is a mask of its own.
- **Normals** are in the picture's own space: x right, y up the screen, z to the viewer. **Heights** are millimetres above -10 m in red and green, counted from the ground at the pivot, as in the strait's kit.
  Nothing in the game reads that pair of heights yet. The game's own way of drawing a piece in changing light wants four things: where the piece is solid, its normals, what glows, and where snow lies.
  `bake/` holds the first form for all pieces; the second still has to be packed from it: the glow picture says what glows, the winter picture where snow lies.
- Cars and people are pieces of their own. The ship's flags are painted into her launch-day picture.
- The cut faces of the quarry and of the bluffs come from `node lib/faces2.cjs <folder>`; their places stand in `ground/plan.json` under `quarry.faces` and `bluffs`.
- The ground pictures here show how it should look. The game paints its own from `ground/` (heights, still water, six paint files for each region). Today's ground kit leaves small steps where two of its own
  pictures of a street meet; `lib/road2.cjs` says in five lines why and cures it.

## Parts, each whole by itself

**Today's harbour is built first, as it is.** Then one part at a time, in this order. After each the place is whole: no street ends in the air, no door opens on nothing, no house stands on a slope
that is not there yet. A piece is counted in the first part that needs it. The MiB column counts each different 8 x 8 pixel tile once, plus the light: that is what stands in memory if the pictures are cut up well.

| Order | Part | Buildings | Things set down | New pieces | MiB | Why here |
|---:|---|---:|---:|---:|---:|---|
| 0 | today's harbour | 46 | as today | 0 | 0 | see `new-scotland-1-intake.md` |
| 1 | the hill and its tram | 3 | 385 | 158 | 7.5 | the ground of both regions with every wall, street, stair and lamp; the tram, Halfway, the look-out. The way up, and the picture people will remember. The empty plots keep today's spruce |
| 2 | the warehouse row | 7 | 105 | 22 | 4.7 | the quay side of the city, and the oil store the cargo rounds need |
| 3 | Office Street and the garden | 8 | 112 | 26 | 3.2 | one wall, its stair starts at the market |
| 4 | the rows east of the tram, and the gaps in today's streets | 19 | 196 | 43 | 8.8 | fills the hill between today's streets and High Street; can be split by row |
| 5 | the works by the brook | 5 | 37 | 25 | 1.7 | small sheds on today's road out |
| 6 | the great yard | 5 | 84 | 41 | 7.2 | brings its own piece of ground, with the south wall moved out. The hull is one picture at a time |
| 7 | High Street and the crescent | 12 | 155 | 38 | 11.6 | Quarry Road makes it a street for lorries |
| 8 | Church Street | 8 | 70 | 24 | 5.7 | two churches, the school |
| 9 | Upper Row, Top Row and the allotments | 8 | 178 | 14 | 4.0 | the last rows, and the gardens under the wood |
| 10 | the quarry | 2 | 33 | 17 | 1.1 | its road is there already |

**The ground goes in twice.** With part 1: everything but the yard's piece. With part 6: the harbour's files south of y 61 and east of x 230. Along that line nothing of today's ground is changed, so either piece can lie beside today's.

`lists/placements.json` names the part of every thing, so a part can be switched on by its name. It also lists 863 things of today that give way, each with the part that needs its place: loose stacks, boulders, spruce, the yard's
old edge. The woods, 2,904 trees among 3,724 wild things, are in `lists/wild.json` and come with part 1. They are all today's own trees and stones, but for the 16 pieces of the new brook.

## Lists

All in `docs/art/rigs/new-scotland-2/lists/`, in metres of today's region: its middle (0, 0) is world (4840, -932), east x, north y. The upper region is y 280 to 560.

| File | What is in it |
|---|---|
| `placements.json` | 1,355 things set down by hand, each with a name of its own that stays: piece, place, height of the ground, region, part, lot. `moment` marks what belongs to one scene of the day and not to every hour; for people, `people.json` decides who is where and when |
| `wild.json` | trees, shrubs and stones, one row a kind |
| `lamps.json` | 498 lights, each at a fitting that is drawn: street lamps with the order in which they come on, yard masts, lamps at doors and on walls, shop lamps, the tram's lamps. The lights of lorries and cars are not in it, they belong to the vehicles |
| `people.json` | who, how many, from when to when, where, and what they do; the yard's whistle; the time ball |
| `sounds.json` | 25 sounds: where, how far one hears them, what they are. None is recorded |
| `paving.json` | the 130 paved ways: what they are paved with, their line and width, their part |
| `scenes.json` | the ship's six stages and the 14 key scenes: what each takes away and sets down |
| `parts.json`, `memory.json` | the parts, and the counting below |

`ground/plan.json` holds the plan itself: streets with their slopes, stairs, walls, lots, doors, soundings. `bake/manifest.json` holds every piece's place on its sheet, its pivot, its lamps and its shadow.

## Memory, and whether it is lighter than Finnigan's Landing

A count, not a measurement: nothing was loaded. It is counted as the city kit counts, so that the two can be compared: four bytes a pixel, one view of each thing, no smaller copies, each different tile once, the light with one byte.

| | Buildings loaded | New art | Art from other kits | Together |
|---|---:|---:|---:|---:|
| Finnigan's Landing, 1,280 x 720 m | 162 | 34.1 | 10.7 | 44.8 |
| New Scotland, the harbour, 960 x 560 m | 92 | 30.2 | 18.2 | 48.4 |
| New Scotland, the upper city, 960 x 280 m | 31 | 28.2 | 1.1 | 29.3 |

- **Things are fewer.** The whole city has 123 buildings, a quarter fewer than 162. At any one time 92 or 31 are loaded: 43 and 81 percent fewer.
- **New art, one region at a time, is 12 and 17 percent lighter.** That is all the plan gives by itself.
- **The harbour region as a whole is 8 percent heavier,** because today's port already brings 18.2 of its own. Of the hull on the slip one stage is loaded, 0.8 to 3.6 more.
- **Both regions at once would be about 55 of new art, 58.1 with every season's pieces**, a good deal more than Finnigan's. So the join must unload one side, or hold only what stands within a screen or two of the seam.
- **Do not load the pieces as whole pictures.** They would need 178 MiB, by day only.

**What would make it truly light: one byte a pixel.** No piece has more than 240 colours by day, and for 495 of 501 day and dusk together fit one table of 255. With a table of colours for each piece the new art falls to a quarter,
53.5 to 13.4 MiB, and dusk costs nothing more. The game cannot do that today. It would help Finnigan's Landing as much. If it is not wanted, High Street (11.6) and the rows (8.8) are the parts to thin first.

## People: clothes and movements the kits lack

Everybody here is made from the kits' own bodies and clothes. Nothing was drawn to fill a gap, so some trades are told by their tools alone.

- **Clothes:** hard hat, goggles, welding mask, leather apron, cap with a badge, uniform jacket (customs, tram), nurse's dress, white coat, school satchel, work gloves, ear muffs.
- **In the hand:** umbrella, walking stick, brass horns for the band.
- **Movements:** kneel, hammer, plane a board, wind a crank, climb a ladder, ride on somebody's shoulders.

## Checked by code

We put one mistake into each check on purpose, and each time it was caught. The checks read files and pictures. None is a game test.

| File | What it checks |
|---|---|
| `checks/ground2.cjs` | the frame; the strait's soundings, held against the strait's own list; no step at the seam; today's ground and today's water kept outside what is changed; nothing overlaps; the hill's view; every ship floats in her berth and on her way there at the lowest tide, 2.2 m below mean; the launch; every door reached dry (the crescent's by the pavement that is painted into its picture). **A lorry of 6 m with a trailer of 12** drives from the cargo quay, the ferry's ramp and the yard to the road out, and from the road out up to the quarry, round the hospital's green and down to the quay, in one go: every wheel on paving, clear of every post, stack and wall. Every way ends at another way or at something that ends it; every door has a way before it; no paved patch lies alone; the slopes |
| `checks/joins2.cjs` | the two regions meet to the pixel, by day and in winter, at eight places along the line; no ruled line along the seam; blocks meet; where nothing changed, the ground is today's own picture |
| `checks/art2.cjs` | every piece is drawn; no house stands twice; each fits its lot; nothing half see-through; normals and heights agree with the picture; the same seed gives the same picture (fourteen pieces drawn again). Nothing stands in a street, on a stair or in another thing; nothing hangs on a wall's face; every street and stair has light at night; people stand on ground, never in a house or on the tram's rails; nobody is in two places at one hour; every part is whole: what it needs comes with it or before it |

## What only the game can tell

Speed and memory on a real machine; the lit look with the game's own light, shade, rain and snow; walking behind walls and under bridges; whether the tram feels good to ride; whether the join is noticed in play.
