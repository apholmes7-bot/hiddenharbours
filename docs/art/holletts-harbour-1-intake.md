# Hollett's Harbour 1: intake

For whoever puts it into the game. Art and plan: `docs/art/rigs/holletts-harbour-1/`. What the place is: `docs/design/holletts-harbour.md`.
**Status: proposed. None of this has been run in the game.** It was drawn and checked by script, on a machine with no editor and no graphics card. Nothing under `Assets/` or `tools/` was changed. What follows are notes; none of it is built.

| You need | It is in |
|---|---|
| Heights, still water, six splats, 1600 x 1120 at half a metre | `ground/HollettsHarbourSeabed_HeightTex_plan.png`, `..._StillTex_plan.png`, `HollettsHarbourSplatA` to `F` |
| Coast, walks, stairs, lots, berths, the door, depths, scene boxes | `ground/plan.json` |
| What the edge must meet | `ground/seams.json`; Gannet Head's own row is in `ground/gannet-head-edge.json` |
| Where the rock faces run, lip and foot every quarter metre | `ground/cliffs.json` |
| The rock faces as pieces, with normals, heights and snow | `rock_*` in the bake: straight, slanting and sea faces, shelves, corners, buttresses, falls of rock |
| The new pictures and where each lies | `bake/holletts-harbour.json` and the two folders beside it |
| Where everything goes, and when it is there | `lists/placements.json` |
| The drift ice, its lanes and what a boat can push | `lists/ice.json` |
| Every light | `lists/lamps.json` |
| People by job, with hours | `lists/people.json`: one person is one figure all day; each row has its own rule, and a row with `on` stands aboard that boat |
| Sounds | `lists/sounds.json` (none of the files exists) |

## Decide first

1. **Gannet Head's water first, or a passage.** Its only door is the whole south edge, y -280, to water nobody has drawn finished. The bed along that edge follows the world chart's own function to 5 mm, from -4.4 to -40.3 m. If Gannet Head is not ready, the edge can carry a voyage screen and nothing here changes. How the ice crosses that edge is below.
2. **An Inuit and an Innu reader before anything is shown.** The questions are in the design page under "With care".
3. **The light's rhythm** is proposed: two short, one long, every ten seconds. The horn is a hand horn.

## The smallest first version

**Ground, the way in, the wharf and the shop; no moving ice and no drying fish.** You sail through the gap, tie up, sell, buy, look at the houses and sail home. The play in it is what the game has already: a region, a door, cliffs, a berth, a deck, a buyer. Three small things come first even so: a ground reader for the wider height range, the dark stone's colours, and a voyage screen in place of Gannet Head's water. Everything else can come after it, one piece at a time.

## What needs new game code

| What | Smallest form | Later |
|---|---|---|
| **Ice that moves** | the pans of `lists/ice.json` as fixed solids in Early Spring, with the lanes left open. No motion at all | the whole field slides with the wind, a few metres a day, worked out from the seed and the hour like the tide, so nothing is saved. Then small pans give way to a bow |
| **Fish that dries** | the flakes show fish on dry days and are covered on wet ones. That is only a picture that follows the weather | a player's own batch: put down, so many dry hours, taken up. Hours are counted from the weather's own record, so a batch is a start time and a weight |
| **Stairs on rock** | each flight is a sloped walkable shape between two decks; the game has the shape (Rice Point's wharf) and no stair | a stair of its own kind |
| **Goats and hens** | they stand | they walk inside their fence |
| **The packet's day** | one day in seven, everything marked `day: packet` is there from morning till evening | she comes in through the gap |
| **The lighter** | she lies at the wharf | cargo work out to the big buoy |
| **Paint a house** | none | the colour left over from the player's boat |
| **The fiddle** | a sound at the hall's door on Saturdays | one tune more at each visit: a counter |

## What has to be built

| What | Note |
|---|---|
| Region and scene records | `region.holletts_harbour`, one scene, loaded additively. Shared frame x 3640 to 4440, y 2200 to 2760; own + (4040, 2480) = shared |
| A ground reader for the wider range | heights run -64 to 64: `height = -64 + 128 x code / 65535`, 2 mm a step. New Scotland's -24 to 24 cannot hold the bed at the door |
| The door | the whole south edge, by sea. North is land and holds the player. **West (y -280 to 19) and east (y -280 to -6) are open sea with nobody beyond:** they need the water that turns a boat back, or a wall. `seams.json` lists the two stretches under `open` |
| Dark rock on the splats | the ground uses the same 24 kinds; the dark stone needs its own colour ramps for ledge, talus, shelf and rockweed, the way New Scotland's grey ones are made. The seven tones are in `lib/stone.cjs`, and floors, faces and pieces all take them from there. The floors also need the grain of the bed, low plates in one tone up or down: `grain()` in `lib/ground.cjs`; without it large slabs look smooth |
| Rock faces | `ground/cliffs.json` gives a lip and a foot for each. Faces hang to the south only; build them from the `rock_*` pieces, or from the game's cliff wall with a dark skin. **The game's wall blocks from brow to foot**, so every walk and stair here has its own deck, and every path goes round a wall and never down one |
| Walkable decks | boardwalks, stairs, stage heads and the wharf: `placements.json` marks them `floor`. Heights are in `plan.json` under `walks` and `decks` |
| Boats beside a deck | drawn (deck - tide) x 0.766 m south of their place on the chart, and they ride by that rule |
| Snow | whole-tone overlays, as the outskirts have them. The boards are swept on the wharf and trodden elsewhere. By night the snow is the lightest thing there is, on a roof as on the ground: the pictures lift it by a third |
| Bog pools | small ones lie in the wet hollows of the pictures only (`lib/ground.cjs`). The splats ask for wet sedge there and hold no pool |
| Colliders | every lot has a footprint and a door in `plan.json`; loose pieces have `metres`: across, deep, high |
| Rooms | none is drawn. The shop's counter and scales are seen through its window; the scales for fish stand in the open lean-to beside it |

## How it lies on the screen

- **The map is square, the picture is squashed.** Everything is placed at 32 px a metre both ways. A house 6 m wide and 6 m deep covers 6 x 3.86 m of the map; heights add 0.766 m of map for every metre up. Land height does not lift the ground.
- **What faces north shows no face**, only its top. That is why the way in turns: a straight gap would have shown two flat edges. The walls stand as broken steps, one before the other, and the Black Wall closes the view.
- **Houses on posts.** The posts are part of the house's picture and reach down to the rock under it. `z` is the height of the floor's rock at the back.
- **Order on the ground:** splat, rock faces, what is marked `flat`, what is marked `floor`, then everything that stands, by `sortY` where one is given and by its y where none is.
- **Ice** floats: it takes the tide's height and never the ground's. Sort it by `sortY`.
- **Lamps.** No light is painted into a picture. `night` is lit glass and lamp heads only. The pools, the glints on wet boards, the fog, the rain, the wakes and the mooring lines in the ten scenes are stand-ins for the game's own.

## An order that is whole at each step

1. **Ground, water, the door, the rock faces, the light and the white mark.** A place to find.
2. **The wharf, the shop, the freight store, your berth.** Sell and buy.
3. **The walks and stairs, the eighteen houses, church, school, hall.** Somewhere to walk.
4. **The six stages, their boats, the flakes.**
5. **People, by the hour:** 58 who live here and 5 who come with the packet, the six crews and the wharf first.
6. **The hill:** gardens, goats, graveyard, barrens, lookout.
7. **The yard.**
8. **The ice, standing still.**
9. **The packet's day.**
10. **Fish that dries, ice that moves.**

## How the ice crosses the seam

- **Who owns a pan on the line.** The region its middle lies in. 30 pieces of ours (25 pans, a growler and four patches of brash) hang over y -280; `lists/ice.json` gives each one under `crossing`, with its place in Gannet Head's own metres. Gannet Head draws those same pieces there and lays nothing else on the line, so nobody sees a pan cut or doubled.
- **How it goes on.** The same rule, density and seed fill Gannet Head's north strip (`beyond`, 159 pieces). The pack is drawn out in tongues, loses half of itself on the last 40 m of our side, and is gone 45 m beyond the line.
- **Where the lanes meet the line.** The main lane at x 60, the one past the seal rock at x 202, a dead end at x -292. They must stay open on both sides.
- **When the ice moves,** both regions must move it by one number from the seed and the hour, or the pans on the line will part.

## Memory

New pictures only, four bytes a pixel, nothing compressed; `lists/memory.json` has every line.

| What is loaded | MB |
|---|---|
| Colour alone, a summer day | 67 |
| Colour, normals and heights as they stand | 201 |
| The same, normals at half size and heights in two bytes | 117 |
| Everything, with snow and night | 252 |
| The ground: height, still water, six splats | 48 |

- **The ice is the largest part (79 MB) and is needed in Early Spring, a few pieces of it in Hard Winter.** Load it as a set of its own. The buildings are next (59 MB), then the rock faces and the flakes (24 each).
- On disk the bake is 6.1 MB and the ground 3 MB.
- People, boats and birds come from the kits (254 pictures of them are asked for) and are not counted.

## What is a stand-in

- **The coastal packet, the punts, dories, the Cape Islander and the draggers** are the fleet's own hulls in their kits' present finish. The trap skiff and the lighter are new.
- **The way people row, chop, knit, peg out washing and pull a sledge** are the nearest poses the character kit has. Rowing is a standing figure cut by the boat's side.
- **Clothes** are the kit's own: trousers, jumpers, work shirts, overalls, aprons over trousers, oilskins, rubber boots, and in winter its one padded coat for most, a pea jacket and a knitted cap for eleven, a long buttoned coat for four. What is missing is listed in the design page.
- **Seals, gulls and hens** are the kits'. There is no gannet, puffin, raven or kittiwake; none was drawn.
- **Moving water, spray on the rocks, wakes, fog, rain, lamp light, the light's beam and its glitter, ropes from boat to wharf, people's soft shadow on the boards** are painted for the scenes only.
- **The bed under Gannet Head's side of the door** comes from the world chart, which is a plan.

## Where the brief, the repository and this differ

1. **The canon and the older pages still say "Northern Outport" and "Ironbound".** Here it is Hollett's Harbour and Gannet Head throughout. The old names need changing in the pages outside these folders; that was not touched.
2. **The chart's gap is 50 m wide and straight.** This one is 15.5 m at its narrowest, lies between three pairs of rocks and has a corner behind it, so that it is deep and not a hole in a wall. The packet, 60 m long and 10.4 m wide, has 1.7 m to spare at the tightest, on the course the plan gives. That is a tight fit on purpose; if the game steers her by a wider path, widen `P.coast` between y -44 and 24.
3. **The chart put the harbour's head at y 100.** The bowl here reaches y 174.5 and opens to the west, because the village needed four levels of rock.
4. **Height range -64 to 64.** No region has it yet.
5. **The brief asks for the player's boat to come in through ice.** The main lane is 15 m at its narrowest, so the packet (10.4 m) can creep in. The two others that lead through are 9 m: a dragger (7 m) fits and has nothing to spare. Five lanes are dead ends on purpose.

## Checked, and not checked

Checked by code, and each check shown to notice when its subject is spoilt: the bed at the door against Gannet Head's to 5 mm; every boat afloat in her berth at the lowest tide with the bed read under the whole of her; the packet's whole way in, swept as a hull 60 m long; the bowl not to be seen from the sea; every door reached dry-shod from your berth; no path with a drop in it; every boardwalk whole; nobody standing in the sea, in a wall, in a barrel or in two places at once; no two buildings, things or boats in one another; no fish lying open in fog, rain or a gale; one picture on every flake at every hour; no two pieces of ice touching, and every lane that is a way through open from end to end; no light without a lamp; no half-clear pixel; every picture the same bytes twice; no words that do not belong here.

**Not checked, because it cannot be from here:** anything in the engine. Frame rate with some 3,600 pieces of ice, sorting by the game's own rules, colliders, real light on the normals, how the gap feels at the helm, whether a player finds the white mark, how long the voyage is.
