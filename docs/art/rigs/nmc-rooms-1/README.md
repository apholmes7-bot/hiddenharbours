# The rooms of Nine Mile Creek, pass 1

The insides of 28 buildings, each on its own footprint, facing and ground point. Global `NmcRooms`. The fittings are in `../shop-fittings-1/`.
What the game side needs is in `docs/art/rooms-2-intake.md`.

```
node docs/art/rigs/nmc-rooms-1/bake.cjs                 pictures/, plan/*.plan.json, manifest.json, and the fittings' pictures (about 5 s)
node docs/art/rigs/nmc-rooms-1/docs.cjs                 ROOMS.md and PIECES.md
node docs/art/rigs/nmc-rooms-1/checks/check.cjs         every check, or name some: fronts notBare twins walk sight finish apart memory seed
node docs/art/rigs/nmc-rooms-1/checks/check.cjs --today    the starred checks on today's rooms: they must fail
node docs/art/rigs/nmc-rooms-1/checks/check.cjs --prove    each check on a copy broken on purpose: it must fail
node docs/art/rigs/nmc-rooms-1/lib/fronts.cjs --write   read the doors and windows of the fronts again (plan/fronts.json)
node docs/art/rigs/nmc-rooms-1/review/axes.cjs          plan/<id>.axes.png
node docs/art/rigs/nmc-rooms-1/review/street.cjs out.png west_block pharmacy     fronts with their insides; add "evening" for the tinted ones
```

Node 18 or later, built-ins only. The same seed always draws the same thing.

| File | What it is |
|---|---|
| `AUDIT.md` | Part 1: every building of the town, and how many plans the rest would need |
| `ROOMS.md` | every room picture: size, ground point, memory |
| `rooms.js` | floors, walls, the shell of a room, the stair, back doors and back windows |
| `plans/*.js` | the plans by hand: rooms, walls, rows, keepers, customers. `zz_states.js` adds lamps, closing time and midwinter by rule |
| `plan/*.plan.json` | the same as data, in metres from the building's ground point; `*.axes.png` proves the axes |
| `lib/fronts.cjs` | reads where the fronts' doors and windows are, from the fronts' own models |

## The cut

The back wall and the outer side walls stand 2.7 m. The street wall is cut at 0.3 m: doors are gaps with a stone sill, windows a glass line. Walls across a
room are cut at 0.9 m, the height the game already uses. So a shop's one big thing stands on the true back wall or in the open, where the camera sees
it from the door, and nobody disappears behind a partition.

## Decisions taken on the way

- **Flats' stairs** stand at the back, behind a door to the back lane, because the fronts have no doors for the flats.
- **The window stage is seen from the street side,** not from behind: the camera looks north, through the cut street wall.
- **Sheds have no back room** and count as rooms of their owners' work, not as shops. "No twins" compares street shops with street shops, sheds with sheds
  and work halls with work halls.
- **The ground floor flat of the east block** is left as a bare room: it is a home, for a later pass.
- **Dates in the records** (the gift shop's) are left out of art and text.

## The sheets

`review/gate.png` (two shops by day and evening beside the tavern's barroom), `street-1.png` to `street-4-restaurant.png` (fronts with insides), `work-1.png`,
`sheds.png`, `states.png` (open, shut at night, midwinter), `today-rooms.png` (what the game has now). Every evening picture is a flat tint over the day
picture with the lit lamps left bright. The figures are character rig 13's, for size only.

## What still reads wrong

- **The restaurant's dining room is dark and plain on its walls.** Its back wall is a low partition, so its navy paint hardly shows. The tables carry it.
- **The clothing boutique** is a front room and a long corridor to its mirror. It is the least shop-like plan on the street.
- **The ice cream cone** hides part of the wall behind it and stands close to the bakery's bread shelf across the party wall.
- **The hall's big floor** still has empty stretches between the chairs and the trestles. A hall needs them, but at 1x it is the plainest room.
- **The plant's front row** is one long strip; the rest of the plant's floors stay as they were.
- **Toilets stand in plain view** in the back of small shops. The low walls round them read as low walls, not as a closed room.
- **The bakery's oven is not under the block's chimney,** which stands at the other end of the roof. The roof is finished, so the oven stays where its door sees it.
- **Stairs end at the cut.** There is a full flight but no landing above, because the floor above is not shown.
- **Shed walls carry their outside paint inside too.** That ties each to its front, but real sheds would be raw boards.
