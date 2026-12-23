# Rooms for Cumberland, pass 1

The insides of Cumberland: the inn, the golf club, the marina, the village, nine homes, four resort cottages, the beach, two farms and seven garages, each on its own
footprint and at the facing it stands at. This folder also holds what Rice Point's rooms (`../rice-point-rooms-1/`) share: the plan rig, finishes, bake and checks.

![The gate](review/gate.png)
![The inn](review/01-inn.png)

`SURVEY.md` has every building as measured and where the sources disagree. What the game side needs: `docs/art/rooms-3-intake.md`.

## Run it (Node 18 or newer, no packages)

```
node docs/art/rigs/cumberland-rooms-1/bake.cjs                    every picture, plan and manifest of both places and the pieces (about 10 seconds)
node docs/art/rigs/cumberland-rooms-1/checks/check.cjs            every check; name buildings to check only those
node docs/art/rigs/cumberland-rooms-1/checks/broken.cjs           breaks a good room in every way the checks look for, and sees that each is noticed
node docs/art/rigs/cumberland-rooms-1/checks/same.cjs             bakes twice and compares with each other and with the committed files
node docs/art/rigs/cumberland-rooms-1/tools/read-shells.cjs       data/shells.json: doors, windows and flues read off the outsides (tools/survey.cjs writes SURVEY.md)
node docs/art/rigs/cumberland-rooms-1/tools/docs.cjs              the tables in the documents
ROOM_SISTERS=<folder> node .../tools/borrow.cjs, tools/dress.cjs, review/groups.cjs, review/gate.cjs, review/axes.cjs
```

The last line needs the two sister kits checked out under `<folder>/rooms-1` and `<folder>/rooms-2-nine-mile-creek` until they are on main: their drawings are not copied here.

## How it is made

- **Plans** (`plans/*.cjs`) are laid out in metres as the building stands on the screen; `lib/planfile.cjs` turns them into house metres. `review/11-axes.png` draws four plan
  files, one for each facing, back over their pictures from the files alone.
- **`roomPlanRig.js`** is a copy of Rooms 1's (commit `52b0a94b`); what differs is listed at its head. `finishes.js` adds floors and walls.
- **Doors and windows** come from the outsides themselves. A window in the back wall is drawn where the outside has it; the others are listed.

## Whose is it

<!-- cmb-who -->
| building | who | the one big thing | main floor / wall |
|---|---|---|---|
| the inn | guests, a desk clerk, a cook, two at table, two who keep the rooms | the reception desk under its board of keys, with the stair going up beside it | wide / shellBoard |
| the marina office and chandlery | the harbourmaster, the chandler | the mooring board: the whole basin on the wall, a peg for every berth | seaWeave / seaPale |
| the marina washrooms | crews | a row of striped shower curtains across the back | tileBlue / tileClub |
| the boat shed | whoever is under the hull | the hull on her props, bow to the open doors, as they show her | concDark / slateBoard |
| the floating bar | two behind the counter | the counter it already has | pale / whiteBoard |
| house 4, the summer people’s | nobody: it is for sale | a cold brick hearth, and shapes under dust sheets | pale / seaStripe |
| the first house on the route | nobody: it is for sale, half painted | one wall new white and the next still old green, a trestle and its paint pots between | sand / patchGreen |
| the general store | the storekeeper, and whoever is warming up | the pot-bellied stove with a bench on either side, among the shelves | wide / sageBoard |
| the hall | everybody; twelve chairs out, the rest stacked | the stage and its red curtain across the east end | mapleE / shellBoard |
| the church | whoever comes | the coloured glass over the table, and the long red runner that leads up to it | pale / shellBoard |
| house 1, the neat one | a gardener, and somebody who irons | a bank of plants on their stands under the front windows | honey / rose |
| the second house on the route, the oldest | the oldest house, and the oldest things in it | the stone hearth, with a settle beside it and a crochet hoop left on the chair | dark / plum |
| house 2, the sociable one | a family with children, and usually somebody else’s as well | the long kitchen table, red chairs down one side and a bench down the other | linoRed / whiteBoard |
| house 3, the retired couple’s | a retired couple; one does the crossword and the other builds ships | two wing chairs turned to one hearth | honey / mossPaper |
| house 5, the widow’s | a widow, who sews, and plays when the window is shut | the piano, with its lamp | dark / roseStripe |
| the south farmhouse | a farm household with cows to see to | the long bare table straight in from the door | wide / greenBoard |
| the north farmhouse | a farm household; the younger ones have moved the range out and the radio in | the field-stone hearth, with the daybed drawn up to it | redBoards / skyStripe |
| resort cottage 1 | guests for a week | the yellow sofa under a pair of oars | limedBoards / seaPale |
| resort cottage 2 | guests who sleep on the porch when it is hot | the screened porch with its daybeds | paintSun / pineBoard |
| resort cottage 3 | guests who read | a full bookcase beside the green stove | mapleE / seaBoard |
| resort cottage 4 | guests for a week | two deck-striped chairs drawn up to the stove | limedBoards / seaPale |
| the beach canteen | one behind the hatch in summer | the hooded grill and the red cooler behind the hatch | linoSun / seaBoard |
| change hut 1 | bathers | towels on their hooks: a yellow and a red | driftE / whiteBoard |
| change hut 2 | bathers | towels on their hooks: a blue and a white | driftE / seaBoard |
| the south barn | cows, and whoever milks them | the hay, up to the beam | haymow / stud |
| the north barn | two horses’ worth of stalls, and the feed from the silo | a row of boarded stalls down the back | haymow / studOld |
| the cart shed | eight carts | eight white carts in a row, noses out | conc / studLimed |
| the garage of house 1 | the gardener of house 1 | pots and seed trays on every board | conc / studLimed |
| the garage of house 2 | the children of house 2 | bicycles, and a red canoe hoped for all winter | conc / pineBoard |
| the garage of house 3 | the one who builds ships | a full tool wall over a long bench | patchedPine / pineBoard |
| the garage of house 4 | the summer people | summer put away: a canoe, deck chairs, a croquet box | conc / studLimed |
| the garage of house 5 | the widow of house 5, who gave up the car | split wood from wall to wall | driftE / studOld |
| the garage of the first house on the route | whoever fishes a little | a green skiff on her trailer, buoys on the wall | conc / seaBoard |
| the garage of the second house on the route | the oldest house: nothing was ever thrown away | shelves of tins and jars, end to end | stable / studDark |
| the clubhouse | the club’s keeper, the cook, eight golfers | a brick hearth standing free in the middle of a room carpeted in club plaid | clubPlaid / clubCream |
<!-- /cmb-who -->

## What still reads wrong

- **Pieces against a side wall**: benches, bookcases, coolers and stacked chairs seen from their end are still nearly blank. Tall ones were moved to a back wall wherever it had room.
- **A stair up a side wall** still looks a little like a ladder, though it has strings, a rail and a newel. Houses 1, 2, 4 and 7 and both farmhouses have one.
- **Behind a hearth in the middle of a room** about three metres of floor are hidden, over the hearth's width. The brief's flue rule puts those hearths there.
- **The church's one low window** is off centre, because the outside has it so; the table stands beside it, not under it.
- **The inn's washrooms** show their stall walls edge on; the toilets read, the stalls less so.
- **Upper floors under a roof** have a back wall 1.6 to 1.75 m high, higher than the roof is there. Drawn true, it would vanish.
- **House 7's back bedroom, the inn's box room and staff rooms** are plain.
