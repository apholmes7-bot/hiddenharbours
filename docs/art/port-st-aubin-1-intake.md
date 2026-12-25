# Port St. Aubin 1: intake

For whoever puts it into the game. Art and plan: `docs/art/rigs/port-st-aubin-1/`. What the place is: `docs/design/port-st-aubin.md`.
**Status: proposed. None of this has been run in the game.** It was drawn and checked in Node on a machine with no editor and no graphics card. Nothing under `Assets/` or `tools/` was changed. What the game has today was read from its code on 25 December; what follows are notes, and none of it is built.

| You need | It is in |
|---|---|
| Heights, still water, six splats, 1920 x 1120 at half a metre | `ground/PortStAubinSeabed_HeightTex_plan.png`, `..._StillTex_plan.png`, `PortStAubinSplatA` to `F` |
| Coast, channel, streets, lots, berths, doors, ice, scene boxes | `ground/plan.json` |
| What the east edge must meet, and what the south edge offers | `ground/seams.json`; the chart's own rows in `ground/neighbours.json` |
| The low cliffs, lip and foot metre by metre | `ground/cliffs.json` |
| The new pictures and where each lies | `bake/port-st-aubin.json` and the two folders beside it |
| Where everything goes, and when it is there | `lists/placements.json`; what grows is in `lists/green.json` |
| Every light | `lists/lamps.json` |
| People by job, with hours | `lists/people.json` |
| Sounds | `lists/sounds.json` (none of the files exists) |
| Vans, pickups, a flatbed, bicycles, by the hour | `vehicles` in `lists/placements.json` |
| Birds | `birds` in the same file |
| When the river is open, frozen, or at its sugar | `lists/calendar.json` |
| Picture memory | `lists/memory.json` |

## Settled before you start

1. **Timber Bay comes with it.** Port St. Aubin touches none of the six regions in the game. Alone it cannot be reached at all. Timber Bay (world x -3060 to -2020, y -980 to 260) joins it to South Water. Its bed at our edge is in `seams.json`; it is to be built with the town, as simply as possible: open brown water with a hut on stilts will do.
2. **The ice.** St Peters' lagoon is the first water that freezes, together with ice fishing. This river comes after it and uses the same code, days 10 to 24 of Hard Winter, with a marked road over it.
3. **Market day.** The game has one, Friday, for the whole coast. Here it is Saturday, so that nobody has to choose. That needs no code: people's routines can already carry another day for one weekday.
4. **The yard only repairs at first.** The hull in frame is somebody else's. A ship for the player is a later step of its own.
5. **The current is soft at first:** half speeds on the first two visits. The numbers are under `river.current` in `plan.json`, in `soft`.
6. **The south shore road** will lead to Kingsbridge, the city planned south of this region: `door.psa_south_road_east` in `plan.json`. It stays shut until the city stands. No railway comes in.

**How the lists say when.** `season: winter` is every part of the year the calendar calls `white`: HardWinter and EarlySpring 1 to 7. `spring` is EarlySpring 8 to 28, `summer` is HighSummer, `autumn` is TheTurn. `part` is `open`, `ice` or `sap`, by the calendar. A `!` before a word means every one but that; a `|` between two words means either. What is `on: ice` stands on the frozen river at height 0, not on the bed.

## What has to be built, smallest first version named

| What | In the game today | Smallest first version |
|---|---|---|
| Region and scene | not there | `RegionDef` `region.port_st_aubin`: 960 x 560, `WorldOrigin` (-3540, 120), 2 texels a metre, `TideMeanLevel` 0, `TideAmplitude` 2.2, `TidePhaseHours` 1, as South Water (a new one starts at 1.6 and 0, and every depth here would be wrong); its line in `WorldMap`; a `LandScenePlanDef`; `WorldLayoutTests` and `world-frame.md` brought up to date. The placements are in the region's own metres and must stay so |
| Ground reader | one reader for each region, each refusing the others' files | a copy of `GroundFileIntake.Cumberland.cs` for this plan. The heights run -24 to 24: `height = -24 + 48 x code / 65535`. All 24 paint channels are the game's own |
| **The current** | one vector for the whole world, turning with the tide, about 0.4 m/s at most; no place, no river | a small river block on `RegionDef` (direction, speeds at ebb, slack and flood, freshet days) that `EnvironmentService` uses while you are in the region. Second step: ask for the current at a point, so that it is slower by the banks. The flood here holds the river **back**, toward the west; the game's flood runs east. For the soft start the game must know whether this is the first, second or third visit. It keeps no such count today, but it saves yes-and-no flags, and two of them are enough |
| Brown water, no swell | a `WaterTypeDef` for each region, with tea stain built in; no `SwellClimate` means no ocean swell | data only: `WaterType_PortStAubin`. Set `WaterSurface._waterTypeSeamMeters` to 0, or the river turns green in its last 32 m |
| **Ice** | none: nothing freezes, a boat would sail through it | one pure question in Core, `is it frozen, on this day of the season`, days as data. An ice road that answers as an `IStandableSurface` at the water's level; `BoatCrossing` that says no; a white picture for the ice, because ground snow stops at +2.36 m |
| A log in the river | nothing drifts and knocks. Nav buoys give way to a hull but are moored | `NavBuoyMooring` without its chain, carried by the current, taken away at the region's edge. No damage, and no towing at first |
| **Goods** | the hold and the market know fish and nothing else. `Data/Commodities` is empty | selling syrup, cheese and wool to the player needs only `SupplyDef` and `SellerDef` assets. Timber, salt and casks in a hold need a second list beside the catch, with weight, and a save step. Then one buyer of salt and one seller of deals. No contracts yet |
| Loading by the gang | cranes are pictures | a talk that moves goods into that list in an hour or two, only near high water |
| **The yard** | a yard sells and repairs, at once, on payment | a second yard with the same service, and nothing new to save. **Later, when it is asked for:** building a ship for the player. Save one number, the day she was ordered. Her keel is laid the day after the next launch and she is launched at the one after; the calendar gives both, and the stage between them. The hull in frame that stands here belongs to somebody else and needs nothing saved |
| The packet | no cargo ship moves; `NpcTrawlDay` starts and ends at a berth | the same pattern, but in by the east door, alongside, and out again. Until then she lies at the first berth by the hour. Berths: `BerthDef` for hers, `PlayerBerth` for yours |
| **Pictures of the people** | the character rig draws them; there are no files of these figures | write them out once. `lists/people.json` names 126 pictures, most with a winter twin; `require('./lib/cells.cjs').get(name)` draws any of them |
| **Sugar maple** | the game has the apple tree and ten others, not this one | export it from tree rig 7, which has it. A third of all trees here, and the red of the hill, is sugar maple |
| People | a routine is a list of hours and stations, with another day for one weekday. It knows no storm, no season and no tide | a `when` on a routine day (season, storm), and an entry counted from high water, turned into hours when the day is planned. Two rows carry `on_call`: the crane's hands, when the player's own boat lies at the first berth |
| Standing figures | a single still picture is accepted for somebody who stands; there is no part that shows it by the hour | that part: show or hide a sprite by hour, weekday, season, part of the year and weather. The nine people who matter most get full bodies first: harbour master, pilot, yard master, baker, innkeeper, priest, gang boss, storekeeper, teacher |
| French | no field for a second language; **the game's font has no é, è, ç, ô or É** | the letters first. Then the French as one line and its meaning as the next |
| One window lit at two in the morning | `NightGlass` is lit all night | an optional `from` and `until` on it. The hours stand under `glass` on every building in `placements.json`: most houses until 22:30, the inn until 23:30, the bakery only from 2:00 on working days. The smith's, the foundry's and the mill's are dark at night. The doctor's, the pilots' and the port office burn all night. A sea light must not go out with a house: the one in the belfry is a piece of its own, `lead_lamp` |
| Vans and pickups | the road kits' vehicles stand still in the other towns | the same: parked by the hour, `vehicles` says where. None has to drive. Their lamps are out |
| Things to photograph | animals only | a fixed place as a subject: an id, a point, when it shows |
| **A fire that goes out** | a picture is lit or it is not | the layer `fire`: the coals by day, laid over a cold hearth while people work there. `fire` on a building and `lit` on a thing give the hours; `day: work` means neither on Sunday nor on launch day |
| A house with two faces | not there | the sugar cabin is `cabin` while the sap runs and `cabin_shut` for the rest of the year and at night: `shut` in the placements says when |
| A rope from here to there | the kits' mooring lines | `line` on a thing or a person gives both ends, in metres; a fishing line ends at the river, wherever the tide stands |
| Sounds at a place | loops by the kind of ground near you; no bell, no whistle | a placed sound: point, clip, reach, hours, weekday, season, storm. Bells and whistle first |
| Snow on these roofs | `FoliageSnowBridge` finds its sheets by the start of their names and lays one-channel masks | these come as painted whole-tone overlays, `*_winter.png` and the snow on `*_over.png`, as the outskirts' do. Either lay them as the outskirts' view does, or turn them into masks and add the new name to its list |
| Reading the bake | `NmcOutskirtsLayer` reads nearly the same form, day, snow, night and sign | a copy of it. New here: `at` (pieces share a sheet), `normal`, `height`. A building's snow ends in `_winter`, not `_snow`, because the importer takes `_snow` for numbers; the snow, lit glass and fire of the loose pieces share one sheet for each kind, `pieces/<kind>_over.png`. **`_height` is numbers and must be imported as numbers**; today it would be taken for colour |
| The scow | the player cannot ride anything | a talk at each landing that takes you over in a few minutes |
| Rooms | the game has them | none is drawn here. A house with no room needs nothing: it is shut |

## An order that is whole at each step

1. **Timber Bay's water, then ground, river, doors, the point, the quay's walls and the church.** A place to sail to: brown water, the pilots' station, the spire and its two leading lamps. With the river's current from the first day.
2. **The quay, the lower street and the square**: your berth, the harbour office, the store, the bakery, the inn. Nothing is bought or sold yet, and the houses are shut.
3. **The nine people, then the standing ones**, and the bells.
4. **The upper street and the stairs.** 5. **The yard**, with the hull in frame. It repairs.
6. **Small goods to buy**: syrup, cheese, wool. 7. **The farms, the hill, the sugar bush, the far shore.**
8. **Snow and lamps in deep winter, river still open.** 9. **Goods in the hold, the timber gang, the packet.** 10. **The ice.** 11. **A ship built for you**, when it is asked for.

Steps 1 to 5 need three new things in the code beyond readers: **the river's current**, **a still figure shown by the hour**, and **a sound at a place**. The last two are for step 3.

## How it lies on the screen

- **The map is square, the picture is squashed.** Everything is placed at 32 px a metre both ways. A thing 10 m wide and 10 m deep covers 10 x 6.43 m of the map. Heights add 0.766 m of map for every metre up. Land height does not lift the ground: a drop shows by its face and by nothing else.
- **Walls.** A wall's face hangs below its lip: the quay's stone starts at y 58 and hangs south over the water. Under `walls` in the placements each run says which piece is laid at which middle; the last piece of a run is cut, and says where. The terrace wall between the two streets is the same, at y 98.
- **Boats beside a wall.** The river is lower than the quay, so a boat is drawn `(3.4 - tide) x 0.766` m south of her place on the chart, and rides up and down by that rule. Boats beside floats lie where they are and ride with the float.
- **Bows west**, against the river. The river's own coasters are drawn heading east and lie the other way about; a second drawing is wanted, see below.
- **Order on the ground:** splat, setts and flags, what is marked `flat`, then everything that stands, by its `sortY` where one is given and by its y where none is.
- **Paving.** Grey setts on the lower street, the upper street, the hill street between them, the square, the two narrow stair passages and the stone ramp. Flags on the quay, on the one way across the square, on the walks and before eight doors. The yard's way, the king's road and the lanes are gravel or earth. Where they lie: every road and path in `plan.json` whose `surface` says setts, at its `width`; `land.ramp`; and the outlines under `land.paving`. `paved(x, y)` in `lib/land.cjs` answers it for any point. They are laid by `lib/paving.cjs` in the scenes; the splat under them says Path. The game needs these two as ground of its own, or as decals.
- **In winter** every road has two trodden ruts and every path a trodden line (`RUTS`, `TROD`, `TRACKS` in `lib/land.cjs`).
- **The river ice** is laid by `ice()` in `lib/land.cjs`: open ice, the marked road, the cut, the heaved edge along the shore, its end at the point and the pilots' lead. The numbers are in `plan.json` under `river.ice`.
- **Solid or not.** Loose pieces have their size in metres in `bake/port-st-aubin.json`; buildings have theirs as `size` and `height` in `placements.json`. `solid: false` stands where you walk through or over a thing (stairs, the bridge, floats, the gangplank, the ways, garden beds, crops, leaves, snow heaps); everything else with a size is solid. There are no collider shapes: the footprint is a box. `doors` gives each door's left edge, width and sill on the picture; the plan's `door` is the same place in metres.
- **Lamps.** No light is painted on the ground. `lamps.json` gives place, height, kind, colour and reach. The pools, the wet shine, the rain and the wakes in the ten scenes are stand-ins for the game's own.
- **`night` is lit glass and lamp heads only**, unlit by the scene, from dusk to dawn.

## Memory

New pictures only, four bytes a pixel, nothing compressed. The kits' own trees, plants, people, vehicles, birds and boats are not counted. About 4,870 trees and 2,740 plants stand in the region, 410 rows and stands of crops, and 2,560 patches of leaves in autumn; the thinning that the game does with distance is needed on the hill.

| | In memory |
|---|---|
| A summer day, colour alone | 64 MB |
| The same with normals and heights | 191 MB |
| The same, normals at half size and heights in two bytes | 111 MB |
| A summer night, all of it | 223 MB |
| A winter night, all of it | 257 MB |
| Ground: heights, still water, six splats | 57 MB |

On disk the 308 pictures are 3.8 MB. The world chart guessed 58 MB for the whole region; colour alone is a little over that. Three ways down. Recommended: the second and third from the start, the first after a look at a few buildings in the game.

1. **Compress.** Block compression on a desktop card takes a byte a pixel in place of four: a winter night with everything comes to about 64 MB. Whole-pixel art can show it, so look first; normals and heights will not.
2. **Leave the heights out** of everything that never stands in moving water. Only the quay walls, the river pieces, the yard's ways and the boats need them: about 40 MB saved, uncompressed.
3. **Load the buildings' snow with the first snow** and their lit windows with dusk, not with the region: 34 MB and 8 MB. The loose pieces keep both on one sheet, 24 MB.

## What is a stand-in

- **Moving water, ice, rain, wakes, smoke and lamp light** are painted for the scenes only.
- **People** are the character rig in one pose each: no walk, no turn, no normals.
- **Vehicles** are the road kits' own bodies in plain paint, from one side each. **Birds** are one still picture each. The kits have no osprey, jay or small birds.
- **The soft shade under people and things**, and the figures standing clear of the dawn haze, are the scenes' own.
- **Horses, cows, sheep and hens** are new, drawn as small solids, one pose each. All horses are one bay animal.
- **The packet, the skiffs and the dory** wear their kits' present finish.
- **The river's own coaster** (18 m, for the yard, the timber berth and one day for the player) is drawn from one side, heading east, in three states. She has no rig. To be sailed she needs one.
- **Launch day** has its ways, its flags and its sound. The ship sliding is not drawn: the hull in frame goes and the ways lie bare; no finished ship appears (the coaster at the timber berth is the town's own and lies there every day). The crowd, the flags, the benches and the cold forges are there. The slab ways are in two halves, one dry and one that goes under water with the tide.
- **A ship under way in the yard** has one stage, in frame. Keel, planked and decked stages are not drawn.
- **Rooms**: none.
- **Nothing moves.** The crane, the mill wheel and the pit saw are single pictures.

## Clothes the kits do not have

Everybody wears what the rest of this coast wears: caps, jackets, sweaters, overalls, rubber boots, and in winter the kit's own padded coat, toque, scarf and mittens. Two or three older people are in darker, longer things. All of it is in the character rig. What a town like this would still show, not drawn, as the brief says:

| Missing | Who would wear it | Worn instead |
|---|---|---|
| a leather apron | smith, foundry, shoemaker | the kit's cloth apron in brown |
| a hard hat | crane, mill, timber gang | a cap |
| ear flaps or a fur cap | sleigh drivers, fishers on the ice | a toque |
| a priest's robe | the priest | a long dark coat |
| an umbrella | anybody in the rain | a jacket pulled over the head |

## Where the kits stopped us

Nothing in them was changed; these were gone round, and are listed for whoever keeps them.

- Character rig 13: a bare head with a bun loses its face; the greatcoat takes no notice of a long skirt; some navy, rust and teal come out brighter than their swatches; one olive skin leans green.
- The tree rig has no maple in tap, so the sap pails are a loose piece laid at the trunk.
- In this folder's own painter, `lib/town.cjs`: the far eave of a hipped bell roof is not drawn, and a gallery cannot stand on a gallery. No house here needs either.

## Drawn, but not placed

`river_boat_b`, `drift_log_a`, `_b`, `_c`, `horse_e`, `horse_w`, `sleigh_wood_w`, `stake_mark`, `ramp_side`, `rail_iron_e`, and five of the twelve turns of `boom_log`. The logs are for the river to carry. `cabin_shut` is placed, under `shut`.

## Where the brief, the repository and this differ

1. **The brief says box 26; the chart's own table calls it 25.** The same place.
2. **`docs/design/west-river.md` says nobody walks on ice.** That was ruled for that river. Here the winter road is the point of the season; it is question 1 on the design page.
3. **The game's sun is the same all year**, up at half past five and gone by half past nine. The winter night here is therefore at ten in the evening, not at five.
4. **The packet's draught is 5.0 m in the game's data and 1.9 m as she is drawn at rest.** Berths follow the 5.0, which is what grounds her.
5. **`docs/design/economy-and-business.md` speaks of commodities, contracts and freight routes.** The code has none yet.

## Checked, and not checked

Checked by code, and each check shown to fail when its subject is spoilt: the seam; every boat afloat at the lowest tide in her berth, with the bed read under the whole of her; the packet's way up from the door, and room to turn off the quay; no two boats, buildings, trees or things in one another; nothing standing in a street, a lane or a path; every door reached dry-shod; nobody in the river, inside a wall or inside a thing; no work on open water when it is frozen; no light without a fitting, no window that goes out before the sun does, no fire on a day nobody works; nothing growing in a way or on the picture of a wall; nobody hidden in a key scene, and everybody on the ice standing on ice; no crop below the highest tide; a horse at the end of every pair of reins, and somebody by every horse in harness; no solid box on a stair, a bridge or a path; a log under the feet of the man on the boom; clear water ahead of a boat under way; nothing half see-through; no brick red in the paving; every sign a word from the list of trade words, and every signpost pointing the right way; the anchorage deep enough all over; the leading line in the channel; every door where the plan says it is; vehicles clear of walls and of each other; everyday clothes; every picture drawn twice and the same twice, byte for byte.

**Not checked, because it cannot be from here:** anything in the engine. Frame rate, sorting by the game's own rules, collision, real light on the normals, the tide moving the boats, how the current feels, how loud, how crowded, how long it takes to walk.
