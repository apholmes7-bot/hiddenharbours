# Port Harding 1: intake

For whoever puts it into the game. Art and plan: `docs/art/rigs/port-harding-1/`. What the place is: `docs/design/port-harding.md`.
**Status: proposed. None of this has been run in the game.** It was drawn and checked in Node on a machine with no editor and no graphics card. Nothing under `Assets/` or `tools/` was changed.

| You need | It is in |
|---|---|
| Heights, still water, six splats, 1600 x 1120 at half a metre | `ground/PortHardingSeabed_HeightTex_plan.png`, `..._StillTex_plan.png`, `PortHardingSplatA` to `F` |
| Shores, dyke, roads, lots, berths, soundings, scene boxes | `ground/plan.json` |
| What the east edge must meet | `ground/seams.json` |
| The banks, lip and foot | `ground/banks.json` |
| The new pictures and where each lies | `bake/port-harding.json` and the two folders beside it |
| Where everything goes, and at which water | `lists/placements.json` |
| Every light | `lists/lamps.json` |
| People by job, by the water | `lists/people.json` |
| Sounds | `lists/sounds.json` (none of the files exists) |

## Settled first

The director settled these on 25 December 2026.

1. **A tide of its own: ten metres.** 4.4 at home. Today the game has one tide everywhere: `RegionDef` carries a mean, an amplitude and an hour for each region, but nothing sets them when a region is entered. `plan.json` gives all three and the formula (`tide`: mean 0, amplitude 5 at springs and 2.25 at neaps, `phase_h` 1). This is the one thing the whole port hangs on.
2. **Cobb's Flats has the same tide, and brown mud on both sides.** The change comes further out, by one rule: ten metres to 40 m beyond the outer line of Cobb's Flats, home's 4.4 from 700 m, a straight slope between. What that means for Cobb's Flats, Timber Bay, Fraser's Passage and South Water is in [`COBBS-FLATS.md`](rigs/port-harding-1/COBBS-FLATS.md), with the numbers in `ground/cobbs-flats-tide.json`.
3. **A limit of its own for how fast the water may rise.** Here it climbs fastest at 3.4 cm in a real second. `TidePacingInvariantTests` holds home to 1.6, and should go on doing so; this port needs a figure beside it. The numbers stay until somebody has played it. Know this before you do: home's own tide ran at 3.5 until 1 August 2026, was found too fast, and was slowed to 1.5. So start with an open mind and a hand on the dial. What would change if the limit had to be 2 is the last section of the design page; its first step, a softened curve, is one line in the tide's formula, brings 3.4 down to 2.6 and leaves every picture as it is.
4. **The weir waits for a reader.** See `With care` in the design page. Every row that belongs to it says `"waiting": true`: in the lists, in `plan.json` (the weir, its two moorings, scene 2, the stations) and in `bake/port-harding.json`, where its pictures lie on sheets of their own (`weir_*`, `weirpool_*`). Leave them out and nothing is missing; scene 2 alone shows them. A check lays out the whole region in four seasons, at three waters, by day and by night, and finds nothing of the weir in it.

## What needs new game code, the smallest first

| | What | Smallest first version |
|---|---|---|
| 1 | The tide by region | keep one level for the whole screen, set from the region's own mean, amplitude and hour, and let the amplitude follow the player's place between here and deep water by the rule above. Across a screen that is wrong by four pixels. Regions join without a cut, so a hard change at a line would show: up to 2.8 m of water at once |
| 2 | A berth that dries | `BerthDef` promises water at the lowest tide. A second kind: `dries`, with the level she floats from and how long she sits; refuse to cast off when she is aground, and say when she will float |
| 3 | Boats that sit | she already sits on the mud (`HullTideRide`), but by the game's draught, while her picture is drawn at its own, shallower one: on dry mud she would hover 0.3 m (a punt) to 1.8 m (the coaster). Afloat the two agree since boats ride the sea as it is drawn; what is left is the ground. Lower the picture until its keel is on the bed. A lean of two to five degrees is a second step |
| 4 | Lines that hold | mooring lines follow the raw water, not the sitting boat, so a short line would go taut under nobody |
| 5 | The wall by the water | five pictures of every wall, changed at +4, +1.5, -0.65 and -3 m (`waters` in the list). All show the whole face to its foot; the water covers it by the height picture. One picture of the five is enough to begin with |
| 6 | Long ladders | `WharfLadderReach` puts a ladder's foot half a metre under the lowest tide; here that is under the mud. Let the foot stop at the bed |
| 7 | People by the water | routines keyed on the level instead of the hour. Smallest: two crowds, low and high, changed when nobody looks |
| 8 | The yard on the mud | scrape and paint while she stands dry, stopped by the tide. Smallest: one action at the yard's timbers, only when the bed is dry |
| 9 | Under the wharf | the deck fades when the player walks in below it. Smallest: leave it shut, and let the picture be seen from outside |
| 10 | Floating stages | the floating deck and the sloping brow exist (`FloatingPlatform`, `GangwayPlatform`). New are the poles, which stay still while the stage rides on them (`ph_stage_pole`, 9.2 m), and the brow's five pictures, each right at one water; `drops` in the list says how far its foot is below the hinge. Between two waters the foot misses the deck by up to 1.5 m: turn the picture, or bake one for every half metre (`brow(level)` in `pieces/stages.cjs` draws any) |
| 11 | Cut off by the flood | nobody drowns. Smallest: the player wades back, slowly, and the withies show the way |
| 12 | The bridge | the front and the roof fade when somebody is inside: `ph_bridge_top` over `ph_bridge_back`, `ph_bridge_floor` and `ph_bridge_under` |

## How it lies on the screen

- **The map is square, the picture is squashed.** Everything is placed at 32 px a metre both ways, by its foot, and its `z` lifts nothing: a drop shows by its face and by nothing else. Only what rides on the water moves on the screen, 0.766 m of map for every metre up: boats, the two stages, and what stands on them.
- **The long wharf.** Its lip is at y 70, 5.8 m up. Its face hangs 5.82 m of map further south, so the first mud you see is at y 64.2.
- **Boats at a wall** have one place in the plan, where they lie at mean water. At a level z they are drawn z x 0.766 m further north, or south when z is below the mean, and when they sit they go no lower. Stages do the same.
- **Water that is part of a piece:** `ph_weir_pool` and the three `ph_sluice_run` pictures have their own water in them. Grade it by the hour as the ground's still water is graded, not as wood is, or it goes grey at dusk.
- **Order:** splat, planks, what is marked `flat`, then everything that stands, by its `sortY` where one is given and by its y where none is.
- **{water}** in a wall's name is one of `full`, `falling`, `half`, `last`, `empty`.
- **`z`** is what the foot stands on, in metres over the mean water. Give it to the height picture, so that the sea covers the piece from below: a piece's height at any pixel is `z` plus its own height map. Nothing throws a shadow on the water that covers its foot, and no snow lies on what stands lower than +2.25.
- **The fields.** `at` east and north; `when` the water it is there for, the hours, the season (`a|b` either, `!a` never), `storm: false` and `winter: false` taken in; `flat` lies on the ground and goes under with it; `waiting` see above; `afloat` the picture an ice cake changes to when the water has lifted it. A plant is one short row, `[name, x, y, seasons]`, and `{season}` in its name is the season's own picture.
- **Names.** Every id is made from the thing and its place, so a row keeps its name when others come and go.
- **Layers.** `day`, `snow`, `night` (lit windows and lamps), `normal`, `height`, and `fest` on eighteen buildings: a wreath on the door for the weeks of midwinter. The trade signs are painted into the day picture.
- **People and hulls** are not baked here. `lib/folk.cjs` draws them from the people kit (`docs/art/rigs/character/rig13`), `lib/hulls.cjs` from the fleet kits, `lib/flora.cjs` and `lib/beasts.cjs` from the plant, bird and farm kits; the names in the lists are what these take.
- **Decks in winter:** the wet planks, and on each tile the snow made for that one place, in the order the list gives. What is walked is shovelled: along the edge, to the doors, round the hoist and the derrick. Move one of these, and its way in `pieces/tidewall.cjs` moves with it.
- **`spare`** at the end of `placements.json` names what is drawn and stands nowhere yet.
- **Lamps.** No light is painted on the ground. The pools, the glints on black water, the fog and the wakes in the scenes are stand-ins for the game's own.

## An order that is whole at each step

1. **Ground, the tide, the channel and its withies.** You can come in, sit on the mud and walk round your boat. That is already the port.
2. **The long wharf, the visitors' stage, the fish house, the tide board.** Sell, sleep, wake at the foot of the wall.
3. **The two crowds,** low water and high.
4. **The yard's timbers.** 5. **The street, the store, the eating house.** 6. **The tide berth and the cargo boat on her round.**
7. **The covered bridge, the farm, the orchards, the marsh.** 8. **Winter: the ice.** 9. **The weir, if and when the reader has answered.** Steps 1 to 8 do not need it.

## Memory

New pictures only, RGBA with nothing compressed. The kits' own pieces are already counted where they live.

| | MB in memory |
|---|---|
| Everything a summer day shows, colour alone | 62.7 |
| The same with normals and heights at full size | 188.2 |
| The same with normals at half size and heights in two bytes | **109.8** |
| At full size, with snow, lit windows and winter wreaths as well | 242.9 |
| The ground: height, still water, six splats | 47.9 |

257 picture files, 4.4 MB on disk. The walls, the stone bank and the brow drawn for five waters take 14 MB of the colour. One picture of each instead of five is enough for a first version and saves 11, and as much again in normals and in heights. The snow of the decks is a sheet of its own, 11 MB, to be loaded in winter alone; it has no normals and no heights, for it is one flat coat. Without the weir's own sheets it is 4 MB of colour less.

## What the kits lack

Nothing of this was drawn; the pictures use the nearest thing that exists.

- **Clothes:** hip waders, mittens and long gloves for wet work, braces without a bib, a scarf tied under the chin, a hooded rain coat.
- **In the hands:** a clam hoe, a scythe, a hull scraper with a long handle, an apple bag, a peavey. The hay forks and rakes, the apples and the smith's hammer are put together in `lib/folk.cjs` from the people kit's own parts.
- **What people do:** picking from a tree, pitching hay up, mowing, milking, two people on one saw, pulling boots out of mud.
- **Animals:** horses, sandpipers and plovers, geese, swallows, shad. An ox pair, cows, sheep and hens are new here as pictures that stand still; nothing of them walks, and a farm tractor draws the carts.
- **Wires:** the poles along the street carry none. The game's own lines would do.
- **Boats:** an open wooden boat of nine metres for the weir and a hay scow: both are drawn here as pieces, not as hulls that can sail. The port's scow, which brings goods up from the ships in the Hole, is not drawn at all; the hay scow without its hay would do.

## Where the brief, the repository and this differ

1. **"Every boat meant for a berth floats in it at the lowest tide."** Here only the Hole does that. The rule used instead: every other berth floats her on the weakest high water there is and lets her sit level when it goes. Both are checked.
2. **Box 25** in the brief is number 24 on the chart's own list. The rectangle is the same.
3. **The concept's tide** in the tables is 4.4 m, like home. Ten is this page's number, and settled.
4. **The meadows behind the dyke lie at 5.5,** half a metre over the highest tide, so that no sum of tide and ground can drown a road by mistake. The dyke and the sluice are true to look at, but hold back only a storm.
5. **`fundy` presets** in the tide code (7.5 m either way) are used by editor tools only. Ours is 5.0.

## Checked, and not checked

Checked by code, and each check shown to notice when its subject is spoiled:

- **The ground and the plan** (`checks/ground.cjs`, 22 checks): no lot overlaps a lot, a road or a wharf's edge; every door but the store's, which opens on its own gallery, reaches the street on dry ground; every boat that dries comes in with water under her on the weakest high tide and sits down on every low one; the Hole keeps its ships afloat at the lowest of all; a boat can sail to every berth from the east door; more than half of the map is water when it is full; nothing the town stands on is ever under water; no road steeper than one in six; the brook runs downhill to the sea; still water lies in a bed and nowhere stands up over the ground beside it; the east edge is Cobb's Flats' own bed; the same seed gives the same files.
- **Every piece as it is painted** (`checks/pieces.cjs`, 8 checks): solid or empty, no half see-through pixel; hardly any lone pixels, 1.2 in a hundred at most; no dark line drawn round a building (at most 8 in a hundred of its edge pixels are near black against what lies inside; by the same rule the houses of Nine Mile Creek have 0 to 1), and none all round a loose piece (40, for planks and staves show a dark lower side); whole normals and heights; nothing painted outside its picture; no two buildings with one outline; light only from fittings that are drawn.
- **The baked pictures and the lists** (`checks/art.cjs`, 32 checks): no building has the silhouette of a house at Nine Mile Creek; everything that belongs to the weir is marked, and the whole region is laid out without it; nothing stands in a wall, on a way or in another thing; doors in the lists are where they are painted; nothing drifts off on the flood; boats lie right at every water, float in the pictures that say so, and their lines end on a post; the marks stand over the highest tide; nobody is in two places, changes clothes or stands on air; half the people are on the flats at low water and half on the wharf at high; the flats are empty in a storm; every name is used once; every picture is drawn a second time and compared.

Told apart by eye, on review sheet 11: in black from East Point, Nine Mile Creek and New Scotland, and in one screen from these, the city and St Peters. East Point is taken from its own branch, for it is not in main yet.

**Not checked, because it cannot be from here:** anything in the engine. Frame rate, the water at ten metres on the shore's edge, sorting by the game's own rules, colliders, real light on the normals, how it feels to wait for a tide.
