# Kingsbridge 1: intake

For whoever puts it into the game. Art and plan: `docs/art/rigs/kingsbridge-1/`. What the place is: `docs/design/kingsbridge.md`.
**Status: proposed. None of this has been run in the game.** It was drawn and checked outside the game, on a machine with no editor and no graphics card. Nothing under `Assets/` or `tools/` was changed. What the game has today was read from its code on 25 December. The world chart and Port St. Aubin's plan were read the same day, from branches that were not yet merged (`ground/neighbours.json` says how): read their figures again once they are in. The city comes after the first release; nothing here is asked for sooner.

| You need | It is in |
|---|---|
| Heights, still water, six splats, 2240 x 1280 at half a metre | `ground/KingsbridgeSeabed_HeightTex_plan.png`, `..._StillTex_plan.png`, `KingsbridgeSplatA` to `F` |
| Harbour, berths, tracks, roads, lots, doors, scene boxes, ground kept free | `ground/plan.json` |
| What the east edge must meet, and what we ask of Timber Bay | `ground/seams.json` |
| The new pictures and where each lies | `bake/kingsbridge.json` and the two folders beside it |
| Where everything goes, and when it is there | `lists/placements.json`; what grows is in `lists/green.json` |
| Trains: which cars, which track, when | `lists/trains.json` |
| Every light that stays in its place | `lists/lamps.json`; those that ride on engines and cars are `lamps` of the piece in `bake/kingsbridge.json` |
| People by job, with hours | `lists/people.json` |
| Sounds | `lists/sounds.json` (none of the files exists) |
| The city's year and week | `lists/calendar.json` |
| The seven steps below, with their buildings | `lists/steps.json` |
| Picture memory | `lists/memory.json` |

## Settled before you start

1. **Timber Bay comes first.** Kingsbridge touches none of the regions in the game, and ships can only come through Timber Bay. What we need from it is one way, 197 m long, bed -10.5 m, dug 74 m wide so that 70 m are always free. It is listed in the design page, and in `seams.json` every 20 m along strips 10 m apart. We changed nothing of theirs.
2. **Freight is pulled by diesels; steam is for the passenger train twice a week.** Dark breath from a diesel, white steam only from the old engine and from chimneys that would give it.
3. **Nobody rides out of the region.** Trains come from the forest and go back into it. The road west stays shut.
4. **Market day is Saturday, the passenger train Tuesday and Friday.** The game's own market day is Friday, for the whole coast. Moving ours costs one word in the lists.
5. **The names** in the lists are ids and proposals. Only *Kingsbridge* is painted on anything, on the station and the harbour office. Every other sign is a trade word.
6. **Four pieces of ground are kept free,** an airfield and three lots, **and one piece of water,** for a yacht quay and a marina. See below. Put nothing there.

**How the lists say when.** `season: winter` is every part of the year the calendar calls `white`. `part` is `open`, `logs`, `rush` or `ice`. `day` is `work`, `market`, `train` or `sunday`; market and train days are work days too. `!` before a word means every one but that. Things, trains, trucks and boats carry these in `when`. A person carries them on the row itself; there the kind of day is `day_of`, because `day` is the person's own list of hours, places and pictures. A sound's `when` is one string of the same words, such as `work !storm`.

## What has to be built, smallest first version named

| What | In the game today | Smallest first version |
|---|---|---|
| Region and scene | not there | `RegionDef` `region.kingsbridge`: 1120 x 640, `WorldOrigin` (-3620, -480), 2 texels a metre, `TideAmplitude` 2.2, `TideMeanLevel` 0 and `TidePhaseHours` as Timber Bay gets; its line in `WorldMap`; the world-frame tests brought up to date. Placements are in the region's own metres and must stay so |
| Ground reader | one reader for each region | one more, for this plan. Heights: `height = -24 + 48 x code / 65535` |
| **A train** | nothing runs on rails. But `ScheduledTrip` already drives a truck along a line of points straight from the clock: nothing ticked, nothing saved | **One train that only runs along one track.** The same idea with cars in place of a truck: each car is a picture at its own metre behind the engine. `runs_first` in `trains.json` has it whole: the afternoon freight, eight cars, out of the yard and into the forest on the straight middle track. 433 m at 5 m a second, 87 seconds, leaving at about twenty past four on work days. No street crosses that track, so there is no gate, and the flat pictures of each car are enough. **Second:** `runs_second`, the grain train over the elevator crossing, through the yard and into the forest. She stands in two halves, so that trucks can pass between them, and must be made one first: `first` says how her front half backs 14 m on to the other. Then 747 m in 187 seconds. She bends on the way, so her cars need turned pictures every five degrees up to 35 (`require('./lib/cells.cjs').get('boxcar_brown@170')` draws any; she looks west, so the names run from `@175` down; only the three that standing trains use are baked), and the gates must go down for her. After that, trains that come out of the forest. **Later:** the player drives the yard engine along one track. **Not needed:** switches, a dispatcher, a railway system |
| Trains that stand | nothing | the rows in `trains.json` are trains and cuts of cars at rest, with their hours. They are pictures in a place, and most of the yard is made of them |
| A gate that goes down | nothing | show `gate_down` in place of `gate_up` while a train stands or runs within reach, and a wall across the road for player and trucks. Two crossings have gates; at the three quay crossings and at the upper one signs stand; the boards by the roundhouse are for the yard's own people and have none. A train at the freight or the grain pier is parted where the quay road crosses, as the rule is, so trucks can pass |
| Wheat falling into a ship | nothing | `grain_fall_a`, `_b`, `_c` turned over like a film, on while the big grain ship is in and the men work; the sound with it. When she is not there the spouts are up: `spout_up` |
| A long truck that turns | the road fleet, trailers and scheduled trips with a trailer are there. A trip needs a way it can drive **through** at both ends | that is how these six ways are drawn: from every quay to the west road without reversing, checked with a 16.3 m trailer. The routes come from `ground/trucks.cjs`. Trucks have no colliders yet, so people must not stand in the way: none does |
| **Goods** | the hold and the market know fish. `Data/Commodities` is empty | first a freight run without any new goods: a paid errand, sealed cargo, by the harbour office's list. Then wheat, flour, coal and paper by weight, in a second list beside the catch, with a save step. No contracts yet |
| A ship's turn at the spouts | nothing | a talk with the harbour master that gives a berth and an hour |
| Ships that come and go | no big ship moves. But the trawler (`NpcTrawlBoats`) and the pot boats (`NpcPotBoats`) already leave their berths and come home by the clock | each big ship lies at her berth on her own days of the week: `weekdays` in her row, and `ships` in `calendar.json`. Later the same pattern: in by the way, round the circle, alongside |
| Ice | nothing freezes | the shared question "is it frozen on this day" that Port St. Aubin also needs. Here nobody walks on it. First version: the white picture for the basins, less traffic, and the tug's broken way stays open |
| People at work | routines have hours, stations and other days for any weekdays (`WeeklyDays` is a list). They know no storm, no season, no part of the year | the ten who matter get bodies: harbour master, stationmaster, gatekeeper, yard engine's driver, spoutsman, grain inspector, baker, lunch counter's cook, the old engine's driver, the child at the crossing. All others are still figures shown by the hour: a part that shows and hides a sprite by hour, weekday, season, part of year and weather. The children who wave need one thing more: wave only while an engine moves near them: within 40 m at the crossing, within 160 m at the lookout |
| Pictures of the people | the character rig draws them; there are no files | write them out once. `people.json` names 167, most with a winter twin; `require('./lib/cells.cjs').get(name)` draws any of them |
| A clock that tells the time | nothing | two hands turned by the game over a face without hands. Today there are four fixed pictures |
| One window lit at two in the morning | `NightGlass` is lit all night | an optional from and until on it. `glass` on every building in the placements gives the hours: pairs of from and until, or `dusk to dawn`, or `never`. The 48 houses do not all go dark at one time |
| A fire that goes out | a picture is lit or it is not | the layer `fire`, over the day picture, while people work there |
| Sounds at a place | loops by the kind of ground, and two placed loops, the tavern's hearth (`HearthAudio`) and the hens; a bell on the store's door; no whistle | a placed sound: point, clip, reach, hours, weekday. Every sound says its `step`. Wheat in a spout first (step 1), then the yard's bell and the bell of the elevator crossing (step 3); the noon whistle comes with the mill (step 6) |
| Riding the yard engine, the night in the roundhouse, washing the old engine | nothing | three small errands made of talk and one short walk each. No new system |
| Snow on the new roofs | `FoliageSnowBridge` lays masks | ours are painted whole-tone overlays, `*_winter.png` and the snow on `pieces/*_over.png`, as the outskirts have |
| Reading the bake | `NmcOutskirtsLayer` reads a form that looks much the same, but a copy of it cannot read this one | a new reader, small, for a manifest of our own form. It cuts the 17 sheets of loose pieces by `at`, `w` and `h`; takes each layer's pivot from `pivotUnity`, which can lie below 0 or above 1; lights from `lists/lamps.json`, and those that ride on engines and cars from `lamps` of the piece; what is solid from `feet`, `solid` and `metres`, as under "Solid or not". A building's snow ends in `_winter`, because the importer takes `_snow` for numbers. **`_height` is numbers and must be imported as numbers** |
| Rooms | the game has them | none is drawn here. A house with no room is shut |

## Ground kept free

Asked for while the work was under way: an airfield, as every big port will get one, and three lots where a player can put up works. Nothing of it is drawn but a board and pegs at each lot. The ground is level in the height file already, so whoever builds need not touch it. `plan.json` has all of it under `reserved`, and two checks keep it free. The berth for yachts is dug to its depth in the same file; the marina behind it needs no digging for what comes first. Corners are south-west to north-east, in metres on the map. **The airfield and the yacht quay belong to none of the seven steps below:** they are work for later.

| What | On the map, m | In the region | In the world |
|---|---|---|---|
| **The airfield**, all of it (outline in `plan.json`) | 966 x 63 at the most | (-460, -318) to (506, -255.4) | (-4080, -798) to (-3114, -735.4) |
| Runway, paved | 900 x 30 | (-400, -315) to (500, -285) | (-4020, -795) to (-3120, -765) |
| Apron | 170 x 12 | (130, -285) to (300, -273) | (-3490, -765) to (-3320, -753) |
| First hangar | 24 x 11 | (132, -273) to (156, -262) | (-3488, -753) to (-3464, -742) |
| Second hangar | 24 x 11 | (160, -273) to (184, -262) | (-3460, -753) to (-3436, -742) |
| Small terminal | 22 x 9 | (188, -272) to (210, -263) | (-3432, -752) to (-3410, -743) |
| Road in, from the shore road | 6 x 18.6 | (213, -273) to (219, -254.4) | (-3407, -753) to (-3401, -734.4) |
| Cars, a bus, lorries, reached from that road and not over the apron | 43 x 15 | (219, -273) to (262, -258) | (-3401, -753) to (-3358, -738) |
| Freight shed | 28 x 10 | (266, -272) to (294, -262) | (-3354, -752) to (-3326, -742) |
| **Small lot**, works | 24 x 16 | (33, -130.5) to (57, -114.5) | (-3587, -610.5) to (-3563, -594.5) |
| its yard | 12 x 16 | (21, -130.5) to (33, -114.5) | (-3599, -610.5) to (-3587, -594.5) |
| **Middle lot**, works | 32 x 24 | (33, 178) to (65, 202) | (-3587, -302) to (-3555, -278) |
| its yard | 13 x 24 | (20, 178) to (33, 202) | (-3600, -302) to (-3587, -278) |
| **Big lot**, works | 48 x 32 | (-75, 76) to (-27, 108) | (-3695, -404) to (-3647, -372) |
| its yard | 10 x 32 | (-85, 76) to (-75, 108) | (-3705, -404) to (-3695, -372) |
| Its siding, not laid | 156 long, the last 82 straight | from (-184, 57) to (-30.1, 72) | from (-3804, -423) to (-3650.1, -408) |
| **Yacht quay** | 120 x 10 | (240, -141) to (360, -131) | (-3380, -621) to (-3260, -611) |
| its way ashore, its foot cut slantwise along the walk | 10 x 48.6 at the most | (350, -189.6) to (360, -141) | (-3270, -669.6) to (-3260, -621) |
| the berth on its outside | 116 x 12.5 | (242, -130.5) to (358, -118) | (-3378, -610.5) to (-3262, -598) |
| **Marina**, the water kept (outline in `plan.json`) | 111 x 40 at the most | (239, -181) to (350, -141) | (-3381, -661) to (-3270, -621) |

- **Heights.** The runway falls from 8.0 m in the west to 4.2 m in the east, never more than 0.6 percent. Lots: 3.6, 4.2 and 3.8 m.
- **The sizes are metres on the map.** A building covers 0.643 of its depth there, so works 16 m deep need only 10.3 m of the small lot, and the rest is more yard.
- **Tall things.** From the edge of the runway to the great elevator (48 m tall) 271 m, to the old elevator (27 m) 274 m, to the mill's chimney 529 m. The nearest houses are 36 m away (9 m tall), the white church 38 m (16 m tall), the nurses' house 44 m, the hospital 45 m (14 m tall). Trees stand 10 m from its north edge, and the forest 62 m from its west end, so planes come and go over the bay. The path along the shore passes 36 m beyond its east end.
- **Low things.** What is built on the airfield should stay under 10 m, or its roof hides the shore road behind it.
- **The siding** leaves the yard's northern track, `track.kbr_up_5`, by one switch. Smallest curve 90 m. Three cars stand on it beside the works. Its points are in `plan.json`; it is in no list of tracks, so no train knows it. No standing train covers its switch at any hour: checked.
- **The yacht quay** (`reserve.kbr_yachts`) has two steps. `first` is to be built first: the quay with a small marina from section 13 of the world chart, and the digging for the largest superyacht, which the owner let go ahead on 25 December 2026. `later` is only room kept.
  - **First, a berth for any of the three superyachts, one at a time,** or for two yachts of up to 50.3 m. Kingsbridge is their second port, settled by the owner on the same day; home is the yacht quay planned at New Scotland (pull request 2021). The sizes are the drawn ones, from `docs/design/superyachts.md` (pull request 2032): a berth a tenth longer than the ship, and one metre of water under her at the lowest tide. For the great one, 104 m long, 15.2 m broad, drawing 4.4 m, that is 115 m and 5.4 m of water. She has 116 m and 5.42 m: the bed is at -7.62 m at its highest spot. The same metre is kept under her on her way in from the bay, as the chart's own check asks. `dredge.kbr_yachts` made it so: her berth and the water north of it, about 15 cm deeper than the basin was, 900 cubic metres on the map. It is in the height file.
  - **Behind the quay** one row of 15 boats, in the water as it is: eleven of 12 m, and four of 8 m at the east end, where the bed rises and a longer boat would touch when she turns at the lowest tide. They lie bow or stern to a narrow float with a gangway, because the deck stands 1.2 to 5.6 m above the water. `float` and `slots` have the places; every boat has her middle, length, width and draught.
  - **Later, only when more berths are wanted.** `dig` has two pieces, each with its outline, its bed and its cubic metres, counted on the map as the chart counts them: 3,100 for 31 berths on three floats (6 of 25 m, 13 of 12 m, 12 of 8 m), which take the place of the first row; 100 beside the fish quay's east end, so that the fishing boats pass clear of the long yachts. To dig, move the two from `later.dig` to `P.dredges` in `ground/places.cjs`, build the ground again, and change the words that say it is not dug. The two yacht checks in `checks/ground.cjs` then fail on purpose: they guard the step before, and have to be rewritten.
  - **Build the quay and its way ashore solid:** they are the marina's breakwater. The deck lies at 3.4 m like every quay here; the way ashore falls to the walk, at 3.0 m, over its last ten metres, and there the ground under it is beach and not level.
  - **Our quay is not quite the chart's pier:** 14 m further east, 10 m further north and 10 m wide instead of 8, with four of the 15 boats shorter. That leaves the fishing boats 44 m to pass between it and the fish quay, where the chart's leaves 30. The chart's own check should be run again with it, and with 900 cubic metres instead of its 2,400: it reckoned with a yacht 16 m broad that draws 5 m. The list of planned harbours in `docs/design/superyachts.md` still says that the 104 has to wait for the digging here; on this plan it is done.
  - `lane` is a way in for stores and taxis, from the shore road. The path through the park (`path.kbr_park_shore`) is there and lit already. A gate, a lamp and a diesel pump, as the chart asks, are not drawn.
- **The roads to the lots.** Lorries reach the middle lot by the old coast road, the long trucks do not. The lane to the big lot is one lorry wide.
- **For the lots** the backlog already has the work: M3-28, vacant lots you can buy, and M3-29, building on them step by step. `lot_board` and `lot_stake` are small pieces that go away when a lot is sold; the small lot's come with step 1, the other two with step 7.
- **The south edge.** Until an airfield is built, a post-and-wire fence (`fence_wire_e`, 6 m a piece) along it stops the player. It is not in the lists.
- **The bus** is `bus_w`, a new piece, nose to the west, there from about twenty past every hour until twenty to the next, from seven in the morning to half past nine at night. For now she only appears and is gone. A scheduled trip from the square to the shelter and back needs her drawn looking east as well, and turned pictures for the bend.

## Seven steps, each whole by itself

The ground, the harbour with all its quay walls, and the tracks lie from the first day: the ground is one file. What is not built yet is a grassy lot or an empty track, and that is an honest sight in a railway town. A picture's memory is given as four bytes a pixel, uncompressed, colour by day only, then with every layer.

| Step | What | Buildings | New code | MB by day | MB, all |
|---|---|---|---|---|---|
| 1 | **The grain pier, the quay, the foot of Main Street.** A place to sail to: elevator, ship, gallery, your berth, the harbour office, lunch, the small lot | 16 | the region and its readers; still figures by the hour | 37 | 170 |
| 2 | **Main Street, the square, the station, the hotel** | 24 | the market by weekday; the clock | 33 | 151 |
| 3 | **The yard and the roundhouse, the lookout, and the first train that runs** | 9 | the train along one track, the gate, sounds at a place | 18 | 77 |
| 4 | **The freight pier** | 2 | the paid freight run | 6 | 26 |
| 5 | **The houses, churches, school, rink, park, hospital** | 49 | nothing | 33 | 142 |
| 6 | **The paper mill, the log pond, the paper pier** | 9 | goods by weight | 29 | 128 |
| 7 | **Railway Row, the king's bridge, the road north,** the middle and the big lot | 10 | the join with Port St. Aubin | 4 | 16 |

Deep winter, the log drive and the grain rush are not steps. The log drive and the rush are the rows with that `part`; deep winter is the rows with `season: winter`, the ships' `weekdays` under `ice`, and the sound of the ice. Each can be switched on when all it touches is there. `steps.json` says which building belongs to which step, and every row of things, trains, lamps, people and boats says its own `step`. The 290 loose pieces lie on 17 sets of sheets by kind, are shared by all steps, and take 40 MB by day. (One MB here is always 1,048,576 bytes.)

If you only ever build steps 1 to 3, Kingsbridge is still a whole place.

## Beside Finnigan's Landing

| | Finnigan's Landing | Kingsbridge | |
|---|---|---|---|
| Ground | 1,280 x 720 m | 1,120 x 640 m | 22 percent less |
| Buildings | 162 | 119 | 27 percent fewer |
| Ground files in memory, counted as the world chart counts | 99 MB | 77 MB | 22 percent less |

**Lighter in ground and in number, but about twice as heavy in pictures.** Lighter was asked for, and in pictures this is not. That city's papers count its pictures in two ways: every picture once and whole, and every different little square of 8 x 8 pixels once. Ours are counted here in the same two ways. Both columns are colour by day only, four bytes a pixel; light, snow, people, trees, ships and vehicles are left out on both sides. We drew that city's own pieces again and got its printed figures back, so the columns can be compared. The squares were counted once, by hand, before the last small changes: take them as good to two or three MB.

| Colour by day, MB | Finnigan's Landing | Kingsbridge | |
|---|---|---|---|
| The buildings, whole pictures | 80 (94 designs for 162 buildings) | 160 (125 pictures for 119 buildings) | 2.0 times |
| The buildings, different squares | 22 | 46 | 2.1 times |
| Everything newly drawn, whole pictures | 104 | 196 | 1.9 times |
| Everything newly drawn, different squares | about 20 | about 60 | 3 times |

There are two reasons. Our buildings are bigger: the elevator, the roundhouse, the station and the mill's hall are each one large picture. And nearly every one of ours is its own design, where that city sets down 94 designs 162 times. For the same painted area we are no more wasteful: in both cities the different squares of the buildings come to about 28 percent of their whole pictures.

**Small savings will not bring us under it.** Three were tried and measured: twelve workers' houses in place of forty-eight save 5 MB of squares, walls and roofs that repeat every few metres save 3, squares that start where they fit each picture best save 1 to 2, and all three together 9.

**What does help is keeping the pictures in another way, and none of it changes a pixel:**

- **A table of colours.** No picture here holds more than 196 colours, so one byte a pixel with a small table is exact. A summer day falls from 201 to 50 MB. Finnigan's Landing could do the same, so it would still be the lighter of the two.
- **Twelve houses in four coats of paint.** With such a table the game can paint one house green, yellow, white or red, so forty-eight houses need twelve pictures and still do not look alike.
- **Load by step.** The grain pier and Main Street with all loose pieces are 33 MB of squares, Main Street and the houses 34, the yard and the mill 26, against about 60 for the whole city.

## Memory

New pictures only, four bytes a pixel, nothing compressed. The kits' trees, plants, people, ships, vehicles and birds are not counted.

| | In memory |
|---|---|
| A summer day, colour alone (196 without the empty room on the sheets) | 201 MB |
| The same with normals and heights | 602 MB |
| The same, normals at half size and heights in two bytes | 351 MB |
| A summer night, all of it | 723 MB |
| A winter night, all of it | 873 MB |
| Ground: heights, still water, six splats | 77 MB |

On disk the 688 pictures are 9 MB. **This must not go in as it is.** Four ways down, all recommended:

1. **A byte a pixel in place of four,** with a table of colours for each picture. For the colour pictures this is exact: `colours` in the bake says how many each holds, 196 at the most by day, 24 in snow, 51 for lit windows. A summer day in colour comes to 50 MB, and a winter night's colour, snow and light together to 118. It needs a small shader. Block compression needs none, but can show in whole-pixel art. The normals are not colours: compress those, about 50 MB.
2. **Leave the heights out** of everything that never stands in moving water. Only the quay walls, the pond's pieces, the jack ladder, the floats and the boats need them: nearly 200 MB saved, uncompressed.
3. **Load snow with the first snow** and lit windows with dusk.
4. **Load by step, not by region.** The mill and the houses are never on one screen with the elevator.

About 5,660 plants stand in the region, 3,290 of them trees; a little under half of all, and most of the trees, stand in the western woods. The thinning that the game does with distance is needed there.

## How it lies on the screen

- **The map is square, the picture is squashed.** Everything is placed at 32 px a metre both ways. A thing 10 m wide and 10 m deep covers 10 x 6.43 m of the map. Heights add 0.766 m of map for every metre up.
- **The great elevator hides what is behind it** for about 37 m behind its back wall. Nothing the player needs stands there. While the player is behind it, it should fade as other tall houses do.
- **The gallery stands on legs.** People, trucks and trains pass under it. `gallery_front`, `transfer_tower_front` and `gallery_end_front` are second pieces on the same foot, drawn before whoever is under it. The car shed and the farmers' market have the same two halves: `piece` is the back one and sorts at the row's `sortY`, `front` sorts at the building's own y.
- **Boats beside a wall** are listed where they are drawn at mean tide: at a wall that looks south, the wall's own drop is in it already. As the water rises or falls, move a boat `tide x 0.766` m north or south, and nothing else. Boats beside floats ride with the float. A boat's `picture` is her full name for `lib/cells.cjs`, `sortY` the line she is sorted at, `draught` what she draws as she lies.
- **Trains** are drawn 3 px south of their track's line, so that the wheels sit on the near rail. The rails themselves are laid by `lib/track.cjs` in the scenes along `plan.json`'s tracks. The game needs them as a decal: a strip for the straights and one for the bends.
- **The king's bridge** is three pieces on one road: `king_bridge_deck` lies on the ground, `king_bridge_back` sorts by its own foot behind whoever crosses, `king_bridge_front` before them. The road is at 5 m, the creek about 2 m lower.
- **Walls and floats** are lists of pieces, each with its place; the last piece of a wall is cut where the wall ends.
- **Paving.** Brick on the walks of Main Street and Second Street, the two squares and the passage to the quay. No vehicle drives on it: checked. Concrete on Main Street, Second Street, Water Street, Harbour Road and Bridge Street, the grain pier and the freight pier, planks on the paper pier, the fish quay and the station's platforms, cinders in the yard, gravel in the other streets.
- **Order on the ground:** splat, paving, rails, what is marked `flat` (the edges of the quays that look north, east and west are), then everything that stands, by its `sortY` where one is given and by its y where none is. A wall that looks south stands, and sorts at its own y.
- **Solid or not.** Three rules, in this order. Where a piece in the bake has `feet`, those boxes are solid and nothing else of it is: the legs of the gallery and the cranes, the posts of the car shed, the stalls of the market, every lamp post. They are true metres from the pivot; north ones times 0.643 on the map. Else, where it says `solid: false`, you walk through or over it. Else it is a box of the `metres` in the bake. Do not take `size` in the placements: that is the building's plot. A check sees to it that no solid box stands in the way of a train. `doors` on a building's picture gives left edge, width and sill; the plan's `door` is the same place in metres. Not so for the laundry and the five back houses (`kbr_back_1` to `5`): they turn their backs to us, so the path runs to a street door behind the house, and the door in the picture is the garden door. Let the player in by the one in the picture. The car shed, the lumber shed and the east signal cabin have no door in the picture, only a `door` in the plan.
- **Lamps.** No light is painted on anything. `lamps.json` gives place, height, kind, colour, reach and hours: 1,185 lights; 584 of them hang on the 470 posts in the streets, on the piers and in the yard. The reaches are set so that no way that is lived in has more than 8 m of black at eleven at night, and no view of 25 x 14 m holds twenty lamps (at most 19, by the express shed, just after sunset). `node checks/night.cjs` walks 103 ways, half a metre at a time, looks at the step of every house door, and says where it fails; run it again if you change a reach. What stays dark, and why, is written at the top of that file. If lights cost too much, take the posts of the shore road, the park and the lane to the roundhouse out first. The pools of light, the rain, the haze and the water in the scenes are stand-ins for the game's own.

## What is a stand-in

- **Moving water, ice, rain, smoke, steam and lamp light** are painted for the scenes only.
- **Nothing moves.** Trains, cranes, spouts, the turntable and the saws are single pictures.
- **People** are the character rig in one pose each, most of them from Port St. Aubin and East Point: no walk, no turn. A good number wear the same clothes as somebody there.
- **The ships** are the cargo fleet's own, in their present finish: the 108 m cargo ship, the 92 m oil ship, the container coaster, the reefer, the packet, the island coaster. The holds full of wheat are the fleet's bulk cargo.
- **Cars and trucks** are the road kits' own bodies in plain paint. The town bus is drawn new, and only in one direction: it looks west.
- **The workers' houses** are 48 new designs for the house builder of North Creek. Big buildings, trains, piers and loose pieces are drawn new.
- **The diesel's driver** is a small red shape at the window, not a figure.
- **The station's clock** is four pictures.
- **Rooms**: none. **Animals**: hens, and birds of the kits. No horses.

## What still reads wrong

1. **It is about twice as heavy in pictures as Finnigan's Landing.** The table above says why, and what would help.
2. **No track reaches the car shop's doors.** The shop stands beside the roundhouse with a yard before it. A track to its door would need one more switch.
3. **At night a lamp at an engine's far end** shines round from behind when she stands north and south, on bends.
4. **The yard is very grey from above.** At the game's own window it is not, because the cars fill it. An empty yard track in step 1 will look bare.
5. **The two sisters are one drawing.** Which of them is out cannot be told.
6. **The tug and the steam engine** have no motion, so their steam stands still.
7. **The gate at the edge of the forest** is seen from its end, so it is a narrow thing on the road rather than a barrier across the screen.

## Clothes the kits do not have

None of these was drawn, as was asked. Everybody wears what the rest of the coast wears.

| Missing | Who would wear it | Worn instead |
|---|---|---|
| a striped cloth cap | engine drivers and firemen | a plain cap |
| a dark coat with buttons and a flat cap with a peak | stationmaster, train's guard, porter, hotel's doorkeeper | a plain coat and cap |
| a leather apron and long gloves | smith, boiler man, stoker | a cloth apron |
| a hard hat | mill, cranes, grain gang | a cap or toque |
| a dust mask or a cloth over the nose | the trimmers in the hold | nothing |
| a cook's tall or paper hat | lunch counter, canteen, baker | a white apron alone |
| a nurse's dress | hospital, nurses' house | everyday clothes |
| boots with spikes | the men on the log boom | rubber boots |
| an umbrella | anybody in the rain | a jacket pulled over the head |

## Drawn, but not placed

`grain_fall_c` (the third picture of the falling wheat), `crane_sling_crate`, `crane_sling_rolls`, `crane_sling_lumber` (for a crane that moves), `boom_log_e`, `wall_end_e`, `wall_end_w`, `fender_tyres`, `iron_ladder_float`, `steam_jet_w` and four pigeons.

## Where the order, the repository and this differ

1. **The chart cut a pool and a quay for this city into Timber Bay's shore.** Our ships turn inside our own harbour, so three quarters of that pool can be shore again.
2. **The chart gives this city no paper mill.** The design page lists the rows we would change, all by adding.
3. **The biggest ship was to be 110 m.** The grain ship is the fleet's 108 m cargo ship. Berths, circle and way are measured for the fleet's biggest, the 110 m gas tanker, which is not placed.
4. **The game's sun is the same all year**, gone by half past nine. Winter nights here are therefore at ten, not at five.
5. **`docs/design/economy-and-business.md` speaks of commodities and contracts.** The code has none yet.

## Checked, and not checked

Checked by code, and each check shown to fail when its subject is spoilt (`node checks/ground.cjs --prove`, `node checks/art.cjs --prove`): nothing overlaps; every door is reached on foot over dry ground; every ship floats in her berth and on her way in at the lowest tide; three ships of 110 m fit at once; the circle and the way are wide and deep enough; a tractor with a 16.3 m trailer gets from each quay to the west road without reversing, and touches nothing on the way; the seams and the soundings agree; trains stay on their tracks, clear of one another, and gates are down when they pass; vehicles keep right and stand on dry land; no two houses are the same; nobody stands in water, in a wall, on a rail or behind something in a key scene; the runway and the three lots are level, on a road and empty, and a siding could reach the big one; the water kept for yachts is empty, clear of the turning circle and of every other ship's way, and deep enough for the great yacht and for the first row of small boats; the later step would work once it is dug; no lamp without a fitting, no post in a way or under a roof, and no way in town with more than 8 m of black at night; no vehicle more than a quarter hidden; no standing train on the switches of the paper track and the siding; the first two trains run their whole way clear of everything; every row says its step, and every house where its doors are; no soft pixel and no speckle; the same seed draws the same bytes twice.

**Not checked, because it cannot be from here:** anything in the engine. Frame rate, sorting by the game's own rules, collision, real light on the normals, the tide moving the boats, how loud, how crowded, how long it takes to walk from the quay to the station, and whether bringing a big ship in is fun.
