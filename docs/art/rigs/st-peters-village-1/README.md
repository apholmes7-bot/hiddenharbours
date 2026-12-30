# St Peters, the village: buildings, square and yards (pass 1)

A plan for the middle of St Peters and the pieces it needs, drawn as rig source: the island hall, a house of its own for the
one-man lot, what was built on to the old houses over the years, and the furniture of a square. Nothing here is imported yet;
`docs/art/st-peters-village-1-intake.md` says what the game side needs.

![Today and the plan, from the same camera](review/scene-1-square.png)

## Run it

Node 18 or newer, no packages. The scenes read the game's own pictures, so pull them first:

```
git lfs pull --include="Assets/_Project/Art/Sprites/**,Assets/_Project/Art/Foliage/Trees/**,Assets/_Project/Art/Terrain/**,Assets/_Project/Art/Resources/**"
node docs/art/rigs/st-peters-village-1/tools/extract-today.cjs   # data/today.json, read from the scene
node docs/art/rigs/st-peters-village-1/tools/build-plan.cjs      # plan/st-peters-village-1.plan.json
node docs/art/rigs/st-peters-village-1/scenes.cjs [sheet ...]    # review/*.png
node docs/art/rigs/st-peters-village-1/bake.cjs [--out folder]   # every sheet, _mask, _normal, _emit, snow, manifest.json (about 50 s)
node docs/art/rigs/st-peters-village-1/checks/check.cjs          # every check, with two bakes (about two minutes)
```

The plan's two mountain ashes and Rose's apple are yard-grown trees from tree pass 7. Until that pass is in this branch the scenes read it
from git, so fetch it once: `git fetch origin 56d0f4d24d98f3aa27c5e3b28e66ae778e552c3e`. The bake does not need it.

`SPV1_CACHE=<folder>` keeps rendered sprites between runs while you work. A picture's key holds the hash of every script it could
have been drawn by, so an edit is never served stale.

## Today: an honest audit

`review/audit-1-houses-today.png` (every standing house at 1x, by day, by night and as a black shape) and
`review/audit-2-map-today.png` (the village drawn from the scene).

- **As black shapes, only the harbour gable is really itself.** The others are one idea: a tall box with a peak and a porch. Five
  pairs of the 28 differ in less than 12 % of their joined area: the white gable and the one-man house (0 %, the same picture), the
  cream and red saltboxes (3.6 %), the sage cottage with the cream saltbox (8.2 %), with the school (8.3 %) and with the red
  saltbox (10.0 %). By day colour saves them; at night it does not.
- **The middle is bare.** In the square's view 83 % of the picture is plain grass or dirt.
- **Three buildings never moved, not two.** The brief names the white farmhouse (21, 26) and the red saltbox (25, 8). The **post
  office** also still stands at its old place, (15, 43), behind the row, while its path runs to an empty lot at (18.2, 33).
- **The white farmhouse stands on the street.** Its footprint reaches y 29; Green Row runs y 27.0 to 29.6.
- **The old hearth is under the tavern's eave**, and the Garden Path runs through the ground kept for the tavern.

## Where the brief and the repository differ

- The island already has a **fuel shed with a hand pump**, at (180.5, 4.2) by the wharf head, and a **hen house and run** in Aunt
  Ginny's yard (`island-yard-kit`). This kit draws what those do not: see the intake document.
- The **ice house** is baked and has a prefab, and stands nowhere, as the brief says.

## The plan

`plan/st-peters-village-1.plan.json` holds it, in the village plan's own world units; `review/plan-2-map.png` draws it.
`tools/build-plan.cjs` is where the numbers and their reasons are.

**Three squares were drawn** (`review/plan-1-three-squares.png`), with the same pieces:

- **A, the Hall Square: chosen.** East of the tavern, where both roads come in. The hall stands along its north side with its door to
  the camera, the tavern's gable is its west side, Rose's red house its east, a low wall its south. One view holds the whole of it.
- **B, the store court**, between the tavern and the street. The tavern's roof hides its south-west part, and no building's front is
  in view: it reads as a car park between backs.
- **C, the east court**, before the lots of the two moved houses. It is handsome, and nobody has a reason to go there.

**The green** is apart from it, across the street from the school: a fence, two benches, a swing, a seesaw and two horseshoe pits
round 7 x 6 m of grass with nothing on it. **The two lost houses** stand side by side on Rose's Lane, turned so their own front
doors face it. **The hall stops short of the street**: its roof ends at y 27, so it hides nobody walking there.

## The pieces

| file | what |
|---|---|
| `parts/common.js` | paints, textures, windows, doors, roofs; global `SPV` |
| `parts/houses.js` | the three new houses as dials on `houseIsoRig.js`, and the overlays that make six standing houses differ |
| `parts/addons.js` | lean-to, back kitchen, storm porch, wall woodshed, cellar hatch, outside stair, wood box, wash line |
| `parts/buildings.js` | the hall (two states), fuel shed (two), drum rack, fog bell (two), root cellar, boathouse, well |
| `parts/square.js` | hearth, log bench, long table (set and bare), notice board, low wall, platform, horseshoe pit, seesaw, rope edge, bank steps, stile, plank bridge |
| `parts/yards.js` | gate leaves, bean poles, flower border, chopping, washing, mending and potting pieces |
| `stPetersVillage1.js` | the loader: global `StPetersVillage1` |

**Drawn through the newest rig of its kind.** The houses are the village return's house rig. The rest is on `NmcStores`' builder, as the
island's yard pieces are, lit by the same `CoastalPass.light`. The hall is not a house-rig house: that rig raises its eave with its
size, and a hall is long and low.

**The one-man house** keeps the white gable's footprint and door, so Basil's two rooms still fit under it. It has the wheelhouse of
an old boat on its ridge for a lookout.

**Overlays.** Each is only the pixels that differ from the sheet the game already has. The driver first redraws the committed sheet
and stops if one pixel is different.

**The eleven things the yard list asks for** (`review/yards-3-the-eleven-asked-for.png`): woodpile, rain barrel, birdbath, compost bin,
doghouse, lilac, mailbox, raspberry row, rhubarb, rose bush and sandbox are **all good enough as `yardIsoRig.js` draws them**. The rain
barrel carries a length of downpipe, so it must stand against a wall. One thing nobody asked about is not good enough: the dooryard
clothesline reads as party bunting. `washPulley` replaces it.

**Whose lot is it** (`review/yards-5-whose-lot-is-it.png`). Each household has things only it would have: Rose flowers and fruit, the
Poiriers food for four, Junior traps and buoys, the two cannery hands a wash tub and a gutting table, the Landrys a sandbox and a dog, the
Gillises the flakes, Basil his nets, wood and boats, the teacher a bicycle and a chair, the nurse roses and a bench to wait on. Sixteen
ready groups (`review/yards-4-clusters.png`) carry most of it.

**The nurse's house and Basil's** were both a tall gable over a porch from the front. The nurse's wing now has a low roof and a plain front
(`review/gate-6-finishing.png` shows the two without colour). **The hall's two states** are side by side in
`review/gate-5-hall-both-states.png`, by day and in the evening. **West of the store** its stove wood is stacked for sale, with the cart that
takes it round and a bench that looks over the green (`review/scene-2-street.png`).

**Rooms:** the cape and the ell have none yet. `ROOMS-NEXT.md` says what each could hold and how big.

## What still reads wrong

- The freshly painted front of the cream saltbox is only a shade cleaner. The pail on its porch does more than the paint.
- The school and the sage cottage differ by 12.2 %, a hair over the limit. The new houses are what make the row read as varied.
- The lanes and cobbles in the scenes are stand-ins. They show what is wanted (wheel-worn middles, broken grassy rims, a smoother way
  across the square, moss only at its rim); the ground kit has to do it in the game.
- The tree behind the tavern's roof hides a person standing at the south edge of the green.
- The grass between the flakes and the teacher’s cape is still thin.
- The outside stair stands on a side wall, so from the front its rail is seen edge on and its door is a thin upright.
