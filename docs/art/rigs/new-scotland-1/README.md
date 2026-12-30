# New Scotland 1

A whole new region as art and plan: a small ferry and cargo port on another shore, south-east of home across a wide ocean strait. Grey granite, dark spruce, deep cold
water and a town that climbs. The plan in plain words is [`docs/design/new-scotland.md`](../../../design/new-scotland.md); what the game needs to take it in is
[`docs/art/new-scotland-1-intake.md`](../../new-scotland-1-intake.md).

**The game was not run.** This was made on a machine without Unity, a graphics card or C#. Every check below reads files and pictures only. No game test is claimed.

## What to look at first

| Picture | What it shows |
|---|---|
| [`review/region-tenth-day.png`](review/region-tenth-day.png), [`-dusk`](review/region-tenth-dusk.png) | the whole region at one tenth |
| [`review/gate/`](review/gate) | the ferry, the landing and Main Street at full size, day and dusk, and each beside home's city |
| [`review/gate/granite-beside-red.png`](review/gate/granite-beside-red.png) | 24 m of the granite face, 9 m high, beside home's red one and today's basalt |
| [`review/regions/`](review/regions) | the seventeen mini regions at 1x, 120 x 112 m each, and two strips at the west edge, by day, at dusk and in winter, cut from one drawing |
| [`review/scenes/`](review/scenes) | the eight key scenes at 1x, by day and at dusk |
| [`review/pieces-1.png`](review/pieces-1.png) and on | every new piece by day, at dusk and in winter |
| [`review/plan-map.png`](review/plan-map.png) | the plan, north up |

The pictures show the game's own view with the game's own light and the pieces' own shadow masks laid over them, at tide +1.1. **The pieces themselves carry no cast shadow and no lamp light.**

## New here

- **The granite face**, `lib/graniteFace.js`: great rounded blocks that lap over one another, no beds, few joints. S, SW and W at wall slope, on the shared colour table's own greys.
- **Grey ground ramps**, `ground/GraniteSeasons.json`: Ledge, Talus, Rockweed and Shelf in four seasons.
- **Sixteen houses and shops**, `lib/nscHouses.cjs`, recipes for the creek-house and main-street builders: granite ground floors, dark boards in ochre, bottle green, slate blue and tar black, steep
  slate, deep dormers with slanted sides. A meeting house and a gear shed beside them.
- **The landing**, `lib/nscTerminal.cjs`: the shared terminal kit in this shore's paint, bottle green and grey stone.
- **Works**, `lib/nscWorks.js`: retaining walls of 5, 3, 2 and 1.5 m with corners and rails, wall stairs, market hall, rope works, quay sheds, dry dock, pump house, storm mast, leading lights, stacks of
  squared granite and spruce logs.
- **Eight more cars** nose west for the waiting lanes, `lib/nscCars.cjs`: the car kits in paints they already have.
- **The light**, `lib/nscLight.cjs`: the lighthouse kit's conical tower in bare grey stone with a black lantern.

## Reused, loaded and not edited

Quay, dolphins and bollards (`wharf-rig-kit-v2`), streets (`road-path-kit-v4`), ground (`ground-10`, `terrain/pass9`), boulders in granite and the grass of the cliff lip (`coast-11`), ships (`cargo-fleet-1`), boats, trees (`treeIsoRig7.js`),
plants (`plants-land-6`), people (`character/rig13`), vehicles (`road-fleet-kit-2`, `trailer-kit-2`, car kits), marks (`nav-buoy-kit`), street furniture and goods.

**Copies**, taken from open branches as the brief asks:

| Files in `lib/` | From |
|---|---|
| `cells`, `life`, `harbour`, `harbourHull`, `harbourWharf`, `port`, `front`, `frontages`, `town`, `townExt` (`.cjs`), `cityHarbour.js`, `cityLandmarks.js` | home's city, commit `b8e84ec6657ceaaf9d760390f3db75aa5ff56b3c`. Drawing code only: none of its houses, shops or landmarks is used. Its crane and cold store stand here in another paint |
| `hbm/` | the ferry and the terminal kit both shores share, `docs/art/rigs/harbour-mouth-1/` on draft pull request 1961, commit `880bb24ced024087a5f45c5c241cd4f19a949424`. Its own ferry and terminal checks passed. Two paths changed, nothing else |
| `ferry/` | the ferry as first drawn, commit `962ff14cdcc8e05bfbdb4819b83d8566e331ae6b`. **Not used any more**; it can be deleted |

Changed in the copies: paths; `town.cjs` reads this shore's recipes; `harbourHull.cjs` can read the cargo fleet's painter; `cells`, `front`, `town` and `life` also make a winter picture.

## Stand-ins

- **The second ferry's livery.** The boat that sleeps here is the kit's hull in its default paint; the home artist is making the two sisters different.
- The departures board with NEW SCOTLAND on it is drawn here, because the kit's boards say only FERRY.
- **What lies outside the mini regions** is plain tones on the one-tenth picture: the country north of the cove and the shore road, the wood east of the hill, the south point, the ledges and open water.
- People wear summer clothes in every season. Vehicles, goods and the pieces taken from the city or the terminal kit have no winter picture of their own, so they stand there without snow.

## What still reads wrong

- The headland's south cliff is one straight face, 58 m long, and its corner is square.
- The setts north of the waiting room are still a large, plain field, with a few trees and benches on it.
- Dusk is dark, because the pools of lamp light are laid by the game and are not painted in.
- Some goods and vehicles repeat within one look.
- In the winter pictures people wear summer clothes, and vehicles, boats and small goods carry no snow.
- A faint line shows in the shallows where the painted sea bed stops.
- The hidden ledges, their buoy and the south part of the ships' turning circle lie in the water where bad weather turns people back. See the plan.

## Checks

```
node checks/ground.cjs --prove                 frame, depths, the ferry's and a 110 m ship's way in, bridge, walks, lorries, look-out
node checks/art.cjs <cells> review/regions --prove   grey not red, shapes, lone pixels, edges, memory, night, joins
```

`--prove` breaks the ground checks, grey granite, grey ground, house shapes, hard edges and night on purpose, and each must fail then. Joins, plain ground, lone pixels, memory and the granite's seam and double bake have no such test.

## Make it again

```
node ground/build.cjs && node ground/granite-seasons.cjs
node lib/scene.cjs > W/scene.json && node lib/faces.cjs W/faces
node lib/cellsRun.cjs W/scene.json W/cells 0/1        about four minutes
node lib/groundQueue.cjs W/g                          start one a processor; about an hour and a half on four
node lib/regions.cjs W cells && node lib/regions.cjs W joins && node lib/regions.cjs W gate && node lib/regions.cjs W scenes
node lib/records.cjs W/scene.json W/cells
```
