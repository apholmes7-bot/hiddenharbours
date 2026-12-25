# Hollett's Harbour 1: intake

For whoever puts it into the game. Art and plan: `docs/art/rigs/holletts-harbour-1/`. What the place is: `docs/design/holletts-harbour.md`.
**Status: the first version is settled, the rest is proposed. None of this has been run in the game.** It was drawn and checked by script, on a machine with no editor and no graphics card. Nothing under `Assets/` or `tools/` was changed. What follows are notes; none of it is built.

| You need | It is in |
|---|---|
| Heights, still water, six splats, 1600 x 1120 at half a metre | `ground/HollettsHarbourSeabed_HeightTex_plan.png`, `..._StillTex_plan.png`, `HollettsHarbourSplatA` to `F` |
| Coast, walks, stairs, lots, berths, the door, depths, scene boxes | `ground/plan.json` |
| What the edge must meet | `ground/seams.json`. (`ground/gannet-head-edge.json` is the world chart's row, kept to compare with. From our x -262 to -168 it still has a shoal we took out: do not build from it) |
| The simplest water that will do south of it | `ground/gannet-head-first.json` |
| Where the rock faces run, lip and foot every quarter metre | `ground/cliffs.json` |
| The rock faces as pieces, with normals, heights and snow | `rock_*` in the bake: straight, slanting and sea faces, shelves, corners, buttresses, falls of rock |
| The new pictures and where each lies | `bake/holletts-harbour.json` and the two folders beside it |
| Where everything goes, and when it is there | `lists/placements.json` |
| The drift ice, its lanes and what a boat can push | `lists/ice.json` |
| Every light | `lists/lamps.json` |
| People by job, with hours | `lists/people.json`: one person is one figure all day; each row has its own rule, and a row with `on` stands aboard that boat |
| Sounds | `lists/sounds.json` (none of the files exists) |
| The world chart this follows | `docs/design/world-chart.md` and `docs/art/rigs/world-chart-1/`: a plan of its own, not on main yet |

## Settled, and still open

**Settled by the owner:**

1. **One sails in from Gannet Head's water.** That water comes first, in a simple form; what it must have is in the next section. There is no voyage screen: doors do not teleport (ADR 0057).
2. **The light** shows two short, one long, every ten seconds. The horn is a hand horn that gives the same, once a minute, in fog.
3. **The first version** is the ground, the way in, the wharf with its store, and the shop. No ice, no drying fish and no houses yet. More under "The smallest first version".
4. The rock under water west of the gap is **the hidden rock**, in names and lists alike. The other small names stay proposals.
5. **The gap stays 15.5 m wide** until it has been steered in the game.

**Taken on our own recommendation,** and easy to change:

6. The light is white all round at first, and later red over the hidden rock. The big buoy has a white quick flash.
7. At the two open stretches of sea, west and east, a boat is held by the world frame as at any other outer edge. Swell and a word of warning can come later.
8. The way in is open all year at first. That it opens only in mild spells in Hard Winter comes later.
9. In the first version the shop's buyer takes fresh fish, and the shelf holds plain stores the game already has. No dry cod before its step.

**Still open: an Inuit and an Innu reader.** Both are asked before anything ships. The questions are in the design page under "With care". **Nothing of this place is shown to players before they are answered.** Building it may go on.

## Gannet Head's water, the simplest version

Only what our south edge needs. It is less than a finished region: no rock, no light of its own, no birds, no ice, no painted bed. It has the shape the game already has for open water, a plan like the South Water's: a box, a tide, a deep floor and a row of flat boxes on it. The numbers are in `ground/gannet-head-first.json`, in Gannet Head's own metres.

| It must have | Why, and how much |
|---|---|
| **Its place in the world frame** | `region.gannet_head`, 1,400 x 1,100 m, origin (4020, 1650), on the world map's list together with ours at (4040, 2480). A place of ours plus (20, 830) is the same place there. The open-water builder does not write the origin: set it by hand, or the box lies on top of Nine Mile Creek |
| **An open north edge from x -380 to 420** | that is our whole south edge. One goes over it anywhere, at any tide, in any boat, and comes out at the same point with the same heading and speed. The picture goes black for a moment there, as at every line, and nobody looks across it. Nothing solid stands near the line on either side. West of x -380 and east of x 420 nobody lies beyond: closed |
| **Our bed along that edge** | from -10.2 to -40.2 m. A deep floor of -44 m and 40 flat boxes along the edge hold it to 0.7 m at the worst, 0.1 m as a rule and 0.2 m where it is shoal. The list is ready to copy. Whoever paints the bed instead takes the row from `ground/seams.json` |
| **The same sea** | the tide goes 2.2 m up and 2.2 m down from the middle, phase one hour, and the swell file is the one every region has, `Data/Swell/HomeBaySwell.asset`. The builder does not write that either. Without the same numbers there is a step in the water at the line |
| **Deep water all the way** | the straight line in is due north along x 80, which meets our way in at x 60. At the lowest tide there are 30 m on it, and 25 m or more within 20 m to either side |
| **Our horn, heard across the line** | in fog, from (70, 804.2), which is 254 m beyond its north edge. The horn carries 700 m, so it reaches 446 m into that water. While one sails there our region is asleep or not loaded, so the horn has to be placed in Gannet Head's scene, at that point beyond its edge. If a light can ever be seen from farther off than one screen, our light has to be placed there too. Until the horn is made, the game's own fog horn will do |
| **What the game asks of every region** | its scene in the build's list, or our edge is a wall and no door. An anchor with one default place for a boat: (80, 300) will do. A fish that can be caught there in every season: haddock or pollock will do, and cod for whoever has the licence. The region's id goes on the fish's own record, and the floor of both regions into the depth table of `RegionCatchRealismTests`. Both regions and their 800 m of shared edge in the table of `docs/architecture/world-frame.md` and in the tests that hold the list of regions, scenes and edges word for word. Both names, `HollettsHarbour` and `GannetHead`, in the demo's two lists of other regions (`DemoPayload.cs`, `DemoContentBudget.json`): that keeps the place out of the demo until the readers have answered. Ours needs all of this too |
| **Its other doors** | none is needed to build and test; one at least before it can be reached from home. See below |

**The sea will change its look at the line.** The game's open water is the older, flat sea; a land region like ours has the raised one, whose waves stand up. It is the same today between St Peters and the South Water. Take the flat one for the first version: the raised sea is laid over a whole box at once, and this box is more than three times Nine Mile Creek's.

**Leave out for now, on purpose:** the big rock with its light (its middle is at (-130, -60), some 600 m south of our door), and two small rocks that the chart puts close under our edge. One lies just west of the door, at (-460, 500). The other is dry at (365, 515), and there is less than 5 m of water to within 7 m of the door. Do not take over the bed of a rock that is not drawn yet: a boat would strike something nobody can see. When the rocks are drawn, the bed comes with them; then the way from the south-west goes round the big one, by (80, -200): 1.5 km, with 24 m or more at the lowest tide.

**How one gets as far as that.** By the chart the road goes from Nine Mile Creek through the Harbour Mouth and Strait West to Gannet Head. Strait West joins Gannet Head along 200 m, x -700 to -500 of its south edge. None of the three is a region in the game today. Until they are, start in our own scene. Made with the game's land builder, as Rice Point is, it has a test player and a boat when it is played in the editor. Sail out over the south edge and come back in. (An open-water scene has neither, and cannot be started by itself. The test player has no cod licence, and the game puts cod back without one; haddock and pollock need none.) That is good enough to build and test the first version, and not enough to ship it.

## The smallest first version

**Ground, the way in, the wharf with its store, and the shop. No ice yet, neither moving nor still, and no drying fish.** You sail in from Gannet Head's water, go through the gap, tie up, sell, buy and sail home. The play in it is what the game has already: a region, a door, cliffs, a berth, a deck, a buyer. Two things come first even so: Gannet Head's water in its simplest form, and the dark stone's colours. Two small pieces of code belong to it: the light's rhythm on a house, and the horn. Neither holds it up: until they are there, a steady lamp and the game's own fog horn will do. Everything else can come after it, one piece at a time.

The eighteen houses are the next step. They are pictures that stand on the rock and need no new code, and without them there is little colour behind the gap: if a day is left over, spend it on them.

## What needs new game code

| What | Smallest form | Later |
|---|---|---|
| **Ice that moves** | the pans of `lists/ice.json` as fixed solids in Early Spring, with the lanes left open. No motion at all | the whole field slides with the wind, a few metres a day, worked out from the seed and the hour like the tide, so nothing is saved. Then small pans give way to a bow |
| **Fish that dries** | the flakes show fish on dry days and are covered on wet ones. That is only a picture that follows the weather | a player's own batch: put down, so many dry hours, taken up. Hours are counted from the weather's own record, so a batch is a start time and a weight |
| **Stairs on rock** | each flight is a sloped walkable shape between two decks; the game has the shape (Rice Point's wharf) and no stair | a stair of its own kind |
| **The light** | white all round. The game reads such a rhythm already, written `Fl(2)+LFl W 10s`, and has the lamp that flashes it, but only on a floating buoy. A light on a house needs one small part that hands the same text to the lamp | red over the hidden rock: a light of two colours is new |
| **The horn** | a sound with a place, once a minute in fog, gone at 700 m. The game has a fog horn that sounds everywhere, every 90 seconds in thick fog: it must be silent in these two regions, or two horns answer each other | the other sounds of `lists/sounds.json` |
| **Goats and hens** | they stand | they walk inside their fence |
| **The packet's day** | one day in seven, everything marked `day: packet` is there from morning till evening | she comes in through the gap |
| **The lighter** | she lies at the wharf | cargo work out to the big buoy |
| **Paint a house** | none | the colour left over from the player's boat |
| **The fiddle** | a sound at the hall's door on Saturdays | one tune more at each visit: a counter |

## What has to be built

| What | Note |
|---|---|
| Region and scene records | `region.holletts_harbour`, one scene, loaded additively. Shared frame x 3640 to 4440, y 2200 to 2760; own + (4040, 2480) = shared |
| The wider height range | heights run -64 to 64: `height = -64 + 128 x code / 65535`, 2 mm a step. New Scotland's -24 to 24 cannot hold the bed at the door. The game's painted ground carries its own range, so this is two numbers on its record and a 16-bit import, and no new code |
| The door | the whole south edge, by sea. North is land and holds the player. **West (y -280 to 19) and east (y -280 to -6) are open sea with nobody beyond:** the world frame holds a boat at such an edge, as it does everywhere else. `seams.json` lists the two stretches under `open` |
| Still water inside | the game's harbour shelter does it: `Harbour` (-34, 100, 128, 74), `HarbourSwellShare` 0, `HarbourFeatherMeters` 30. All the water behind the gap lies in that box and none of the open coast. In the gap itself the rocks stop the swell, as the game reckons it. The wind's own ripple stays |
| Dark rock on the splats | the ground uses the same 24 kinds; the dark stone needs its own colour ramps for ledge, talus, shelf and rockweed, the way New Scotland's grey ones are made. The seven tones are in `lib/stone.cjs`, and floors, faces and pieces all take them from there. The floors also need the grain of the bed, low plates in one tone up or down: `grain()` in `lib/ground.cjs`; without it large slabs look smooth |
| Rock faces | `ground/cliffs.json` gives a lip and a foot for each. Faces hang to the south only; build them from the `rock_*` pieces, or from the game's cliff wall with a dark skin. **The game's wall blocks from brow to foot**, so every walk and stair here has its own deck, and every path goes round a wall and never down one |
| Walkable decks | boardwalks, stairs, stage heads and the wharf: `placements.json` marks them `floor`. Heights are in `plan.json` under `walks` and `decks` |
| Boats beside a deck | drawn (deck - tide) x 0.766 m south of their place on the chart, and they ride by that rule |
| Snow | whole-tone overlays, as the outskirts have them. The boards are swept on the wharf and trodden elsewhere. By night the snow is the lightest thing there is, on a roof as on the ground: the pictures lift it by a third |
| Bog pools | small ones lie in the wet hollows of the pictures only (`lib/ground.cjs`). The splats ask for wet sedge there and hold no pool |
| Colliders | every lot has a footprint and a door in `plan.json`; loose pieces have `metres`: across, deep, high |
| The shop's trade | a shop record and a buyer. For the first version (point 9 above): the game's own fish buyer, who takes whatever fresh fish is in the hold, at the scales in the lean-to; and on the shelf what the game already has: bread, oatcakes, tinned beans, soap, ice and bait. None of the goods in the design page is in the game yet; each comes with its own step. The shopkeeper of `lists/people.json` stands there from the start, 8 to 18 |
| Rooms | none is drawn. The shop's counter and scales are seen through its window; the scales for fish stand in the open lean-to beside it |

## How it lies on the screen

- **The map is square, the picture is squashed.** Everything is placed at 32 px a metre both ways. A house 6 m wide and 6 m deep covers 6 x 3.86 m of the map; heights add 0.766 m of map for every metre up. Land height does not lift the ground.
- **What faces north shows no face**, only its top. That is why the way in turns: a straight gap would have shown two flat edges. The walls stand as broken steps, one before the other, and the Black Wall closes the view.
- **Houses on posts.** The posts are part of the house's picture and reach down to the rock under it. `z` is the height of the floor's rock at the back.
- **Order on the ground:** splat, rock faces, what is marked `flat`, what is marked `floor`, then everything that stands, by `sortY` where one is given and by its y where none is.
- **Ice** floats: it takes the tide's height and never the ground's. Sort it by `sortY`.
- **Lamps.** No light is painted into a picture. `night` is lit glass and lamp heads only. The pools, the glints on wet boards, the fog, the rain, the wakes and the mooring lines in the ten scenes are stand-ins for the game's own.

## An order that is whole at each step

1. **Gannet Head's water, in its simplest form.** Something to sail in from.
2. **Ground, water, the door, the rock faces, the light and the two white marks.** A place to find.
3. **The wharf with its store, the shop and its keeper, your berth.** Sell and buy. *This is the first version.*
4. **The walks and stairs, the eighteen houses, church, school, hall.** Somewhere to walk.
5. **The six stages, their boats, the flakes.**
6. **People, by the hour:** 58 who live here and 5 who come with the packet, the six crews and the wharf first.
7. **The hill:** gardens, goats, graveyard, barrens, lookout.
8. **The yard.**
9. **The ice, standing still.**
10. **The packet's day.**
11. **Fish that dries, ice that moves.**

**Two things stand between step 3 and the players:** the way from home, for which the Harbour Mouth and Strait West have to be regions first, and the two readers' answers.

## How the ice crosses the seam

For step 9 and later. The first version has no ice on either side.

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
- On disk the pictures of the bake are 6.0 MB and the ground 3 MB.
- People, boats and birds come from the kits (253 pictures of them are asked for) and are not counted.

## What is a stand-in

- **The coastal packet, the punts, dories, the Cape Islander and the draggers** are the fleet's own hulls in their kits' present finish. The trap skiff and the lighter are new.
- **The way people row, chop, knit, peg out washing and pull a sledge** are the nearest poses the character kit has. Rowing is a standing figure cut by the boat's side.
- **Clothes** are the kit's own: trousers, jumpers, work shirts, overalls, aprons over trousers, oilskins, rubber boots, and in winter its one padded coat for most, a pea jacket and a knitted cap for eleven, a long buttoned coat for four. What is missing is listed in the design page.
- **Seals, gulls and hens** are the kits'. There is no gannet, puffin, raven or kittiwake; none was drawn.
- **Moving water, spray on the rocks, wakes, fog, rain, lamp light, the light's beam and its glitter, ropes from boat to wharf, people's soft shadow on the boards** are painted for the scenes only.
- **The bed under Gannet Head's side of the door** comes from the world chart, which is a plan. From our x -262 to -168 the chart has the foot of a shore that is not there in our plan; it would have been a shoal along the line, with two metres over it. We let it down to 12 m.

## Where the brief, the repository and this differ

1. **Names.** The canon now says Gannet Head and Hollett's Harbour, in its table of names. Some older pages still say "Ironbound"; they are to be read by that table and were not touched.
2. **The chart's gap is 50 m wide and straight.** This one is 15.5 m at its narrowest, lies between three pairs of rocks and has a corner behind it, so that it is deep and not a hole in a wall. The packet, 60 m long and 10.4 m wide, has 1.7 m to spare on each side at the tightest, on the course the plan gives. That is a tight fit on purpose, and it stays so until it has been steered in the game. If it is too tight then, the place to widen is `P.coast`, between y -44 and 24.
3. **The chart put the harbour's head at y 100.** The bowl here reaches y 174.5 and opens to the west, because the village needed four levels of rock.
4. **Height range -64 to 64.** No region has it yet.
5. **The brief asks for the player's boat to come in through ice.** The main lane is 15 m at its narrowest, so the packet (10.4 m) can creep in. The two others that lead through are 9 m: a dragger (7 m) fits and has nothing to spare. Five lanes are dead ends on purpose.

## Checked, and not checked

Checked by code, and each check shown to notice when its subject is spoilt: the bed at the door against the world chart's row to 5 mm, except from x -262 to -168, where we let a shoal down, and deep enough all along it for every boat at the lowest tide; the boxes of Gannet Head's first water against our bed, and its door, line in and horn against ours; the still-water box against the harbour and the open sea; every boat afloat in her berth at the lowest tide with the bed read under the whole of her; the packet's whole way in, swept as a hull 60 m long; the bowl not to be seen from the sea; every door reached dry-shod from your berth; no path with a drop in it; every boardwalk whole; nobody standing in the sea, in a wall, in a barrel or in two places at once; no two buildings, things or boats in one another; no fish lying open in fog, rain or a gale; one picture on every flake at every hour; no two pieces of ice touching, and every lane that is a way through open from end to end; no light without a lamp; no half-clear pixel; every picture the same bytes twice; no words that do not belong here.

**Not checked, because it cannot be from here:** anything in the engine. Frame rate with some 3,600 pieces of ice, sorting by the game's own rules, colliders, real light on the normals, how the gap feels at the helm, whether a player finds the white marks, how long the voyage is.
