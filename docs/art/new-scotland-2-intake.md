# New Scotland, the city: what the game needs to take it in

The art is in `docs/art/rigs/new-scotland-2/`, the plan in `docs/design/new-scotland-city.md`. **Nothing here has been run in the game**: it was drawn and
checked in Node and Python on a machine without Unity. Nothing under `Assets/` or `tools/` was changed. These are notes; none of it is built. It comes after the first release.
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

