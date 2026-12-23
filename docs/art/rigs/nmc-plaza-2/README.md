# The plaza of Nine Mile Creek, pass 2

The grocery and the hardware store, outside and inside, with their front walk, car park, planting, docks and yard, by day, at night, in snow and in December.
Source art, sheets and checks only: **nothing here has been run in the game.** How it goes in is in `docs/art/nmc-plaza-2-intake.md`.

Run from the repository root (Node 18 or later, nothing to install):

```
node docs/art/rigs/nmc-plaza-2/bake.cjs                       every picture and plaza.json, into bake/ (about 4 s)
node docs/art/rigs/nmc-plaza-2/checks/check.cjs               the checks; it ends with "N of N hold"
node docs/art/rigs/nmc-plaza-2/checks/check.cjs --today       the starred checks on today's art: they must fail
node docs/art/rigs/nmc-plaza-2/checks/check.cjs --prove       each check on a copy broken on purpose: it must fail
node docs/art/rigs/nmc-plaza-2/sheets.cjs [name ...]          the review sheets, into review/
node docs/art/rigs/nmc-plaza-2/docs.cjs                       the tables of the intake, from the bake
```

| File | What it is |
|---|---|
| `plan.cjs` | Where everything goes, in region metres. The sheets, the bake and the checks read this one plan. |
| `ground.cjs` | The flat pieces: asphalt, walk, kerbs, beds, paint, yard, snow. 32 px to a metre both ways. |
| `groups.cjs` | What stands on the walks, in the strips, in the car park and in the yard. |
| `buildings/*.cjs` | Grocery, hardware, its canopy (a front piece), road sign, lumber shed, gatehouse. One file paints all layers. |
| `rooms/*.cjs` | One plan a store, in metres from the store's ground point. |
| `lib/room.cjs`, `lib/roomscene.cjs` | The room's shell, the fittings drawn here, partition strips, covers, goods. |
| `lib/goods.cjs` | Things for sale: the same loaf lies in the window, on the walk and on the shelf. |
| `lib/glass.cjs`, `lib/parts.cjs` | A window with goods behind it, painted once for day and night. Roof gear and dock doors. |
| `lib/scene.cjs`, `lib/place.cjs` | The review scenes. Grass, main roads, dusk, lamp pools, cast shadows, figures and the grey box are stand-ins. |
| `borrowed/` | A copy of `shop-fittings-1` from an unmerged branch; see its `NOTE.md`. |
| `today/` | Today's pictures, frozen on 23 December. |
| `bake/` | The delivery. `plaza.json` names every picture (size, pivot, sorting line, what blocks, lamps, words) and every place. |

The painter and the roof finish are the outskirts pass's own (`../nmc-outskirts-1/lib/`), loaded and not copied. `lib/core.cjs` adds six ramps to it.

## The two stores, in a line each

- **Grocery.** Keep: brick, cream, green, the gabled tower, all openings. Mend: the roof, the holes, the side boards. Missing until now: anything behind the glass, a night, a winter, an inside with aisles you can walk.
- **Hardware.** Keep: white ribbed panel, block, green gable, timber truss. Mend: HARDWARE, the posts, the roof. Missing until now: goods at the wall, words you can read under the truss, a canopy you can walk behind.

## Decided by the director on 23 December

The counter for lenses and frames stands in the grocery (`lensCounter`); mowers stand where the hardware store kept a place for it. The planted walk keeps its one stall.
Nails and paint are the hardware store's first goods. The road sign's top line stays NINE MILE CREEK until the plaza has a name.

## Everything asked for, and where it stands

All of it is drawn. Weakest, in this order: the yard's empty middle, the shelves on side walls (seen end on), the closed state (blinds, chained trolleys and dark tills only).
A sofa was only on an unmerged branch, so a plain one is drawn here. Toilets, basins, fridge and microwave are drawn here too, because the appliance kit is dithered and outlined.
