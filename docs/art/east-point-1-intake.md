# East Point 1: intake

For whoever puts it into the game. Art and plan: `docs/art/rigs/east-point-1/`. What the place is: `docs/design/east-point.md`.
**Status: proposed. None of this has been run in the game.** It was drawn and checked in Node on a machine with no editor and no graphics card. Nothing under `Assets/` or `tools/` was changed. What follows are notes; none of it is built.

| You need | It is in |
|---|---|
| Heights, still water, six splats, 1920 x 1040 at half a metre | `ground/EastPointSeabed_HeightTex_plan.png`, `..._StillTex_plan.png`, `EastPointSplatA` to `F` |
| Coast, roads, lots, berths, doors, depths, scene boxes | `ground/plan.json` |
| Where the snow is trodden away in winter, 3840 x 2080 at a quarter of a metre | `ground/EastPointTrodden_plan.png` |
| What each edge must meet | `ground/seams.json` |
| The low cliffs, lip and foot metre by metre | `ground/cliffs.json` |
| The new pictures and where each lies | `bake/east-point.json`, with `bake/buildings/` and `bake/pieces/` |
| The reused pieces, as they stand here | `bake/kits.json`, with `bake/kits/`: people, goods, lorries, birds, trees, plants, floats. Colour, winter and glow; no normals and no heights, because their kits' painters give none |
| Where everything goes, and when it is there | `lists/placements.json` |
| Every light but the boats' own | `lists/lamps.json`. When a boat's deck lights burn is in her row in `placements.json`, `deckLights` |
| People by job, with hours | `lists/people.json` |
| Sounds | `lists/sounds.json` (none of the files exists) |

## Settled on 25 December

1. **East Point may go in before the strait.** The strait has a plan of its own now and no scene yet. Until it has one, the big boats' way out, the east part of the north wall, stays shut. Everything else can go in without it. Till then a player's own side dragger comes and goes only over 4 m of water, by the East Water or, once that region is in, by Harbour Mouth's door, for about six tenths of a big tide, and a stern trawler for four tenths.
2. **The East Water stays 4 m deep, and the dug way with it.** Built that way here.
3. **The lights' rhythms stand as proposed**, in `sea_lights` in `lists/lamps.json`, written the way the game's reader of lights takes them. The lighthouse is her own: one long white flash every eight seconds. No other light within sight of her may show a single long white flash, because the great ships in the strait steer by her too.
4. **Heights are stored in one channel of two bytes; the normals stay at full size** until they have been judged in the game. See Memory.
5. **The cargo pier is taken, the small one, and it is built last.** It is one part that can wait: see "The cargo pier" below.

Taken as recommended where nobody has said otherwise: the big boats' berths at -7.2, the island road shut with a bar, every small name still a proposal.

## What has to be built

| What | Note |
|---|---|
| Region and scene records | `region.east_point`, one scene, loaded additively. Shared frame x 1900 to 2860, y -460 to 60; own + (2380, -200) = shared. Do not reuse `region.port_greywick` |
| A ground reader for the wider range | heights run -24 to 24: `height = -24 + 48 x code / 65535`, as New Scotland's do |
| Doors | the whole west wall (East Water) open; the west 380 m of the north wall open as soon as Harbour Mouth is a scene in the game; its other 580 m as soon as the strait's west half is one. Until then the edge holds the player there, and only the working boats pass. The south wall, the road and the water at both ends of the east wall stay shut. The heights along every stretch of wall that has a neighbour are in `seams.json`; the strait and Bell Bank were drawn to them. The east wall and the last 40 m of the west wall at the south meet nobody |
| The way out into the strait | the dug way ends 2 m past the wall, at (2420, 62): the strait should take it on from there. Ships and ferries in the strait's lane keep their course; every boat out of East Point, yours or the game's, gives way and waits south of the lane, y below 100 at x 2420. The middle of the lane passes 77 to 119 m north of the wall. The outgoing ships keep about 26 m south of it, so at the wall's east end a ferry's side is 44 m off and the edge of the lane 32 m |
| Boats two and three abreast | the game lies one boat to a berth today, save Rice Point's one raft. Without rafting, use rank 0 of every berth: the wharf still looks worked |
| Berth records | one `PlayerBerth` for each place the player may lie, in `Data/Resources/PlayerBerths/`, in the region's own metres. The hall's second berth: `Face` (-2, 30), `Approach` x -22 to 18 and y 18 to 30, `WallBearing` 90, `Heading` 90, `Length` 39, `HalfBeam` 4.8, `Draught` 4.3; leave the list's own boats out of it while the player lies there. The player's own berth, bow north on the east side of the middle finger: `Face` (107.5, 15.48), `Approach` x 107.5 to 112.9 and y 8 to 23, `WallBearing` 0, `Heading` 0, `Length` 14.6, `HalfBeam` 2.9, `Draught` 1.45. Both: `LipElevation` 3.4, `Gap` 0, `Roads` (-300, 0), on the dug way outside the gap. The game lays her side right at the foot of the wall; our pictures leave 0.35 m for the fenders. `BerthDef` holds the water of the bigger working boats' berths, as at Rice Point: measure it where the boat stands in the game, 2.6 m south of her row on the south sides |
| The auction | a sale at an hour, lots, bids. No such system exists. The buyer at the plant is the ordinary one and can stand alone at first. Nine Mile Creek's trade seal is the proposed key |
| Snow on the ground and on the floors | see "In winter" below: the ground's own snow, `floor_snow` over concrete, planks and boards, and the trodden picture that takes both away |
| Snow on the roofs | `FoliageSnowBridge.cs` knows sheets by the start of their name; a new start needs one line there. East Point's snow comes as whole-tone overlays, the way the outskirts' does |
| The overlays | the outskirts' importer reads this form of overlay (`NmcOutskirtsLayer`, `bake/outskirts.json`). `bake/east-point.json` has the same names for the same things, `file, w, h, pivotPx, pivotUnity`; what is new is `at`, the corner on a shared sheet, `normal` and `height` |
| The slip | the cradle comes in two halves, `cradle_ew_back` before the boat and `cradle_ew_front` after her. The boat stands with her keel 1.2 m up. Order: the cradle's back, `hull_stern_gear` (her rudder, propeller and skeg), the boat, the cradle's front. When no boat is up, use `cradle_empty`. This boat and the one for sale stand on dry ground at +3.5. If they are hulls of the game, give the one on the slip `HullTideRide.Configure(2.3, 0)` and the one for sale `HullTideRide.Configure(2.9, 0)`. That raises each by her own `liftM`, so do not add it again. Set `BoatWaveMotion.MasterStrength` to 0 on both, or the waves can rock them on dry land. And give each a hull mesh of her own with `RestingDraftMeters` 0, as the wreck at Rice Point has, or the moving sea draws them 1.2 m and 0.6 m too low. Left as it comes, the tide ride lifts them by ground and draught together, 4.9 m and 3.75 m north of where they stand |
| Floats and gangway | six float pieces ride the tide with the boats beside them. The gangway is a piece of its own: it hangs from the quay's lip at (106, 30) and changes its slope. `byTide` names nine pictures, one for every 0.55 m of tide. Between two, take the lower tide's, which is the steeper gangway: `GangwayVisual.cs` rounds the same way |
| The low cliffs | eight lines in `ground/cliffs.json`. `red` wears the Sandstone face and `soil` the Till face of `docs/art/coast-11-intake.md`, under its TurfLip; until that is in, today's faces of the same names |
| Eight paints | the game has the hulls, but the scallop dragger only in fundy blue and the seiner only in spruce green. Eight boats here, in ten rows of the list, wear eight others: the dragger in oxide red, black and buff, spruce green, tar black; the seiner in fundy blue, tar black, oxide red, black and buff. The fleet kit draws all of them. Each boat's row names its `asset` and `paint`, and says `paintInGame: false` where it is missing |
| Lamps by the sun | the lamps say `dusk to dawn, and all day in a storm or a fog`; the game's one sun decides the hour, the same in every season (up 05:30, down 21:30, full night at 22:00). The three fires in a drum have hours of their own, and are not lit in a storm. Their `night` layer is the fire itself: show it in the `lit` hours, by day too. A lamp on a thing that is not always there carries that thing's `when` |
| Colliders | every lot has a footprint and a door in `plan.json`, and the door is where it is painted, not in the middle of the front; where a front has several, it is the one the player uses, and `bake/east-point.json` names them all; loose pieces have `metres`, across, deep and high: true metres, but for the floors (`deck_`, `walk_`, `floor_snow`), whose depth is metres of the map. The breakwater's top is walked on; its sides are not |
| Birds | the rows show where they are seen, as still pictures. Living gulls can stand in for the gull rows: one `BirdHauntDef` each for the hall's quay and the fleet wharf, listed in `BirdHauntLibrary`; then leave the still gulls there out. The eiders, crows and herons of St Peters cannot come here yet: `CoastalFlock` knows only the region of the first place in its list. Until it asks each place for its region, the winter eiders at (-120, 40) stay a still picture |
| Wind | on main, since 25 December, only St Peters has gales. Every other region gets a plain wind that never passes 5.7 m a second, and a storm starts at 14. Until East Point has a wind of its own (nothing reads `RegionDef.WindProfile` yet), no storm row, no storm lamp and no ship's lost turn is ever seen. Fog works as it is |
| The cargo pier | a deck to walk and drive on over the water, and ships that come now and then: see its own section |
| Rooms | none is drawn |

## How it lies on the screen

- **The map is square, the picture is squashed.** Everything is placed at 32 px a metre both ways. A thing 10 m wide and 10 m deep covers 10 x 6.43 m of the map. Heights add 0.766 m of map for every metre up. Land height does not lift the ground: a drop shows by its face and by nothing else.
- **Walls.** A wall's face hangs below its lip: the steel of the landing quay starts at y 30 and hangs south over the water. The pieces are listed under `walls`, each with the middle it is laid at; the last piece of a run is cut, and says where.
- **Boats beside a wall.** The sea is lower than the quay, so a boat is drawn `(3.4 - tide) x 0.766` m south of the place in her row. The game draws everything afloat `tide x 0.766` m north of where it stands (`TidalRide`, `HullTideRide`). So on the south sides and at the floats stand her 2.6 m (3.4 x 0.766) south of her row's `at`, and leave `_bakedWaterlineElevation` at 0: she then lies where these pictures have her at every tide, and her outline is clear of the wall. Floats (`ridesWall`) go 2.6 m south too, footprint and all, with `_bakedDeckElevation` their freeboard. Every `sortY` stays as it is, and so does the gangway's hinge. Do not give the player's boat a baked waterline of 3.4: she takes the number with her into every other region. A boat lying outside another counts from the wall as well: every row's `at` is her own place. On the south sides she hides the foot of the wall.
- **The north side of the fleet wharf is different: the deck hides her near side.** Draw her first, then the deck, sorted at its north edge, y -28 (the game's rule for this is `StPetersPierBoatSorting`). Do not move her 2.6 m south there: her middle would come over the planks, which are +3.4 in the height picture, and the game would set her aground on them. Leave her at her row's `at`. With a baked waterline of 3.4 she lies as in these pictures; a boat that sails must then change to 0, and stand 2.6 m further south, once she is 2 m north of her berth. Simpler, and what the player's dory does at St Peters: 0 from the start. She is then drawn 2.6 m further north than here, just clear of the planks at mean tide and 2 m off them at the highest.
- **What lies on open water** (`onWater`: buoys, foam, spray, the raft, birds) stands where its row says, and the game draws it `tide x 0.766` m north of there, up to 1.7 m either way. The marks get this from `BuoyWaveVisual`; give the rest `TidalRide.ScreenRise(tide, 0)`. Not `SurfaceRiseNow`: it stops at the ground, and the spray's rows lie on the back of the breakwater, at +1.6 to +2.7 m. Our own pictures, all at +1.1 m, draw them at the row itself.
- **The working boats' hours are hours at the berth, not voyages.** At a cruise of about 2.4 m a second it is 4.4 to 5.3 hours by the clock from a berth to the north wall. So the first of the morning's boats would reach it at about twenty past nine and the last at about twenty-five past ten, and four of the boats are away for less time than the way out and back takes. Take a boat off, and bring her back, out of the player's sight on the dug way; do not run her by these hours.
- **Roads.** `pts` in `ground/plan.json` lie close enough that straight legs, the road kit's curve and `TerrainPlanMath.Catmull` all give the same road within a third of a metre. `corners` are the plan's own few points, for reading. A path without `surface` is trodden earth. Not painted: `path.epw_hall_west` and `path.epw_hall_east`, which only say how people cross the court; the two stairs; and the roads whose surface is concrete or plank, where the floor is the surface. `path.epw_beach` is painted only down to about (66, -153), where the ground falls below +2.5 m. The breakwater's top is concrete slabs, 5.2 m wide, along `coast.breakwater` south and north: the road kit's walk in concrete, on the splat and under the stones. `path.epw_breakwater_n` and `_s` are trodden earth only as far as the first slab, at (-206, 66) and (-74, -152).
- **What the tide covers.** For what stands still, not for what floats (`ridesWall`, `onWater`). A pixel stands at its row's `z` (for a wall, its lip, 3.4) plus the metres in its height picture. Below the tide it is under water. The scenes let a third of it go at 0.1 m down, two thirds at 0.3, most at 0.6, and then all.
- **Way of lying.** On the south sides bows point east, port side to the wall, because the gear hangs over the starboard rail. On the north side bows point west.
- **Mooring lines.** Each boat's row has `ties`: where a line leaves her, and the bollard, float or boat it goes to. They hang a little. A line to a bollard on the south sides is sorted 0.06 m south of the wall's lip, at y -44.06 and 29.94: after the wall, before the boat, whose house then hides its end. On the north side of the fleet wharf: after the planks. From boat to boat: after the inner boat, before the outer one. At the floats: after both. A float is named by the `of` of its pieces, and its middle is in `plan.json`, `water.floats`. The scenes' lines are plain strokes of one colour: use the game's own rope if it has one. On a storm day every line is doubled.
- **People aboard.** Who works on a boat has a place on her instead of a place on the map: `aboard`, in metres of the hull, with the height of the deck. The note in `lists/people.json` says how that becomes a place on the screen; they are drawn just after her, and only while she is in. Two of the six stand under her deck lights before dawn: the man at the hall's quay, and the one on the first boat of `fleet_4`. The game lights its own figures (`IsoCharacterFigureRenderer`) one by one from those lamps, and not a flat picture laid over the boat, so let at least these two be such figures. The man at the hall's quay is on a side dragger, whose deck lights are ours and not the game's: see the stand-ins.
- **Order on the ground:** splat; roads, lanes and paths; then concrete and the boardwalk over them (each floor's `laid` says which piece lies where; the narrow strips, `cope_side` and `rail_side`, show the edge of a wall that runs away from the player, and go over the rest), the snow on them in winter; what is marked `flat`, then everything that stands, by its `sortY` where one is given and by its y where none is. Six floors are sorted, by the `sortY` in their rows: the fleet wharf's planks at y -28.01, the rail along its west end (`rail_side`) just after them, at -28.015, and the cargo pier's four.
- **When is it there.** Hours run from the first up to, but not including, the second. `season`, `weather` and `tide` are asked first, and a no there is final. Then a storm, then winter, then the hours: `storm` and `winter` say yes or no for the whole of such a day. So on a storm day in winter it is `storm` that rules. `tide: low` is there only while the water stands below -1.4 m.
- **In winter** everything level is white except where people and wheels go, and where the tide comes. `ground/EastPointTrodden_plan.png` says where feet and wheels go: white is bare, black is snow. The tide is not in it: below +2.2 m the game's own ground snow already stays away (`SpringHighWater`). Off the quays the ground's own snow does it. Over the concrete, the wharf's planks and the boardwalk lay `floor_snow`, 24 x 16 m, which repeats both ways, and leave it out where the picture is white. It lies under everything that stands. On the fleet wharf and on the cargo pier it is sorted with the planks, just after them, so that it hides the boats on the north side as they do. The scenes roughen the edge by a quarter of a metre and put a rim of grey, broken snow along it, two to five pixels; that rim is not in the pictures.
  The rule behind it: on the quays and the fleet wharf two wheel ruts on every road, 0.95 m each side of the middle and 0.8 m wide (but the asphalt lorry road is cleared in one band, like the roads elsewhere), paths up to 1.6 m wide, and tracks, 1.2 m, from door to hoist to boat (`winter.tracks` in `ground/plan.json`). Elsewhere one band, the middle two thirds of a road, and the whole width of a lane or a path. And a strip before every door.
- **Lamps.** No light is painted on the ground, and no cast shadow: the shadows in the scenes stand in for the ones the game throws. `lamps.json` gives place, height, kind, colour and reach. The light in the pictures is a mood, not the game's clock: at five in the morning the game is still full night (first light is 05:30) where the sale is drawn in half-light; at 20:30 its lamps are not yet lit; at 21:30 the sun is only setting. The pools, the glints on wet planks, the fog, the rain and the wakes in the ten scenes are stand-ins for the game's own.
- **`night` is lit glass and lamp heads only**, unlit by the scene, from dusk. `sign` is the one box lit from inside. `fest` and `festNight` as the outskirts have them; the bulbs are `stringLights` for the game to hang.

## An order that is whole at each step

1. **Ground, water, doors, the light and the breakwater.** A place to sail to: ledges, bell, gap, still water behind it.
2. **The landing quay**: auction hall, ice house, plant, fuel, harbour office, and rank 0 at the fleet wharf. Sell to the plant's buyer.
3. **The street and the stairs**: cafe, rooms, outfitter. Somewhere to sleep.
4. **People, by the hour.** 111 in all without the pier's five, at most 58 of them out at once (56 unless the tide is low), at about twenty to four in summer; or first the 28 who are at the hall's quay at five in the morning, one of them aboard.
5. **The yard and its slip.** 6. **The net loft and the drying field.** 7. **The hill, the row, the farm, the beach.**
8. **The auction.** 9. **The strait, and the fleet that comes and goes.** 10. **The cargo pier.**

## Memory

Nothing compressed: four bytes a pixel for colour and normals, two for a height. The first four rows are the new pictures; the ground maps and the reused pieces have a row each.

| | MB |
|---|---|
| A summer day, colour only | 70 |
| With normals and heights | 175 |
| A summer night, everything on | 207 |
| A winter night, everything on | 244 |
| The ground maps | 53, and in winter 8 for the trodden picture |
| The reused pieces, colour only | 12, with their winter 23 |

**The cargo pier alone is 22 of the 175, and 29 of a winter night.** Until it is built, East Point needs 153 and 214.

**Import the `_height` pictures as one channel of sixteen bits**, linear, not as colour and not compressed, like the ground's own heights. 0 is empty; any other code is millimetres above -10 m, counted from the ground at the piece's pivot. This took 35 MB off and lost nothing: every pixel was compared with the earlier form.

It is still a lot for one region. Two ways further down, once the light on the normals has been judged in the game:

- **Normals at half size**: 70 to 18 MB, saves 53, and makes a summer day 123. The light on shingles and planks gets a little coarser.
- **Sheets split by quarter**, so that the farm and the row wait until you walk up the hill.

On disk it is 3.3 MB, and half a megabyte for the reused pieces.

## The cargo pier

Taken on 25 December, the small one, to be built last. On the strait side, over the hill: a short wooden head with one derrick, for a ship of 110 m that brings oil and one of 60 m that brings salt, rope, twine and box wood and takes frozen fish. `cargo-pier/cargo-pier-plan.png` and `cargo-pier/cargo-pier.png` show it. The numbers are `pier` and `shipLane` in `ground/plan.json`.

**It is one part.** Every row of it, in every list, carries `part: cargo_pier`. Leave those rows out and the port is whole: `node checks/art.cjs --quick --no-pier` puts the same checks to the port without them, and it passes. Three things of it are in the ground already and do no harm alone: the gravel lane over the hill with a gap in the hay's fence, the short lane to the tanks, and a strip of the sea bed dug less than half a metre deeper.

| | |
|---|---|
| The ships | The tanker, 110 m, 17.4 m wide, drawing 6.5. The coastal packet, 60 m, drawing 5. One at a time, bow east. The game has both boats, `Tanker` and `CoastalPacket`, of this length and draught, but in their older drawings, which take no paint schemes, and the tanker at 16 pixels a metre. Ours are the redrawn ones: first take steps 7 and 8 of `docs/art/cargo-fleet-1-intake.md`, then make the paints `moss-green` and `slate-ochre` |
| How often | `shipDays` in `placements.json`: day 5, then every ninth day, the tanker and the packet by turns. In at half past six in the morning, out at half past six in the evening. If it storms that day nobody comes and the turn is lost (but see Wind, above). Tune it as you like |
| Water | 7.7 m along the whole berth at the lowest tide, 1.2 m under the tanker |
| The head | 38 x 14 m in the world, 38 x 9 on the map, deck at +3.4, on piles. A derrick for five tonnes, a winch house, a hut, two valves |
| Her lines | two posts beside her on foot bridges, and two that stand free, 124 m apart |
| Trestle and lane | 34 m of trestle on the map, 6 m wide, one lorry at a time; then 102 m of gravel, 4.2 m wide, with a passing place, to the island road at (303, 98). Steepest one in ten; at most a metre and a half of cut or fill. The turn off the island road into the lane is tight, 8 to 9 m, and a lorry backs and turns on the head: not checked by code |
| Fuel | two pipes: from the valves under the planks of the head, along the west side of the trestle, then in the ground to two low tanks at (262, 60) and (274, 60) behind the net loft. No pipe is drawn on land |
| Clear of | the ships' lane by 42 m, the fishing boats' dug way by 197 m, the nearest house by 16 m |

What the game side needs for it:

- **A deck over water.** `ground/` has the sea bed under the head, the trestle, the bridges and the tops of the posts. Give the boxes in `pier` a floor at +3.4 to stand on, and an edge.
- **Order.** The ship lies on the north side, so it is as on the north side of the fleet wharf: she first, then the deck, which hides her near side. The wall row and the four floor rows have their `sortY` (wall 241.9, planks 241.8 and just under), and so have the bents, the trestle's sides, the bridges and the rails. What stands on the deck is sorted at its own y, as everywhere, unless its row gives a `sortY`. Every line of a ship has its own `sortY`: to a post just after that post, to a bollard on the head just after the planks. `herSide` says from where on a line has another one: the packet's stern line goes by behind the second post, and at low water her two springs bend over the pier's edge and go on behind the planks. The bents, the posts and the bridges carry `built`: they stand in the sea on legs of their own, and their `z` is the deck's.
- **Colliders.** No box from `metres` for the trestle's sides, the bents, the foot bridges, the hoses, the brow, the gangway in use or the derrick. On the trestle x 299 to 300.3 (kerb and pipes) and 304.7 to 305 (kerb and rail) are solid, the rest is free. The derrick stands on four boxes, in true metres from the foot of its mast: 1.1 x 1.1 at (-5.4, -5.2) and at (5.4, -5.2), 1.6 x 1.6 at (0, 0.2), and the winch house, 2.7 x 2.2 at (-2.5, -4). Depth x 0.643 on the map, as always.
- **`ship` in a `when`**: `true` while a ship lies there, `false` while none does, `tanker` or `packet` only for that one, `!tanker` at any other time. It is asked first, with the weather and the season.
- **`withShip`**: the picture to show while a ship is in. The derrick has two: hook at rest, and swung out over her.
- **`byTide`**: hoses, gangway and brow run from a deck that stays to a ship that rides. Each has three pictures; take the one for the nearest height of the tide. The brow's low picture is level as far as the edge, with a short ladder down from there.
- **She has gangways of her own**, but they hang too high for this deck, so the pier brings its own. Her pipes are 20.2 m behind her middle: that is where the hoses go.
- **Bringing her in and out** is not drawn. Until the strait is a scene she can lie there in the morning and be gone at night, out of the player's sight.

It touches neither harbour, street, fleet nor the first sight of the place. **It costs** some of the quiet of the cliff walk and the farm, and a quarter of one hay field. The chart's own size, a solid face of 124 m, would have been five screens of bare planks, empty on most days. `node checks/pier.cjs --prove` holds the numbers above.

## What is a stand-in

- **Longliners.** The only longline hull in the kits is a sailing banks schooner, 40 m and an 11 m bowsprit, drawing 4.5 m; she has no berth. Cape Islanders and the largest lobster boats lie at the line berths, with line tubs and dan buoys beside them.
- **The boat on the slip** is an ordinary side dragger. Her half-painted bottom, new red forward and old coat aft, is painted by `lib/hulls.cjs` for the scenes; it is not in the fleet kit nor in `bake/`. Until the game has it, show her with her plain bottom.
- **The boats** wear their kits' present finish. Hull names are the kits' unreadable marks.
- **Moving water, fog, rain, wakes, lamp light and the light's beam** are painted for the scenes only. So are a few passers-by that are in no list: in scene 1 a lobster boat under way, a gull and a cormorant; in scene 2 another lobster boat, three lines of foam and a flock on the wing.
- **Porpoises** are in no list. `sea-mammals-1` keeps a places file for each region and has none for East Point. A harbour porpoise needs 3 m of water, which the dug way has on every tide. Its whales need 8 to 12 m, so they belong in the strait.
- **Seven of the vehicles** (`v_...`: three pickups, two cars, the stake truck, the oil truck) have no winter picture, because their kit has none. They stand there without snow.
- **People** are cells of the character rig in poses that exist. The faces are this place's own; no villager of another place is used. The auctioneer's picture shows a bell and no speaking pose; the call is in the sound list.
- **The tanker stands in for an oil ship.** In the game and in her kit this hull is the gas tanker. The kit's has a flame over a wave on her side; the game's older drawing still says LPG, until step 8 of the cargo fleet's intake is done. The kit's own oil ship is `oil_products_ship`, 92 m, drawing 5.9; she is not in the game yet. There is water enough for her here; her pipes and lines have not been tried.
- **Deck lights on the side draggers, the stern trawlers and the tug** are ours: two flood heads on the wheelhouse roof (`flood` in `lib/hulls.cjs`). The game has none for these hulls today. Until they are in `BoatLampFittings`, the man at the hall's quay has no deck light. The game also burns a deck light only while a boat is under way or somebody is on her deck, so the hours in `deckLights` need something to drive them.

## Where the brief, the repository and this differ

1. **`road-fleet-kit-2` has a lorry lettered with this place's name and a firm's word.** A firm is a brand by the sign rule. Only the plain lorries are used.
2. **`docs/design/economy-and-business.md` still puts the auction hall in Nine Mile Creek.** Here the hall is East Point's and Nine Mile Creek keeps its buyer.
3. **The boat pages give draughts older than the data.** Berths here follow the data, which is what grounds a boat.
4. **The game has two numbers for a stern trawler.** The deck people walk on stands 3.50 m above her keel, in her deck asset as in her rig. The line that keeps the sea out of her, `WatertightDeckHeightMeters`, is 1.75. These pictures use the first, so her deck lies 1.9 m above the water. Each boat's row says how high hers is: `deckAboveWater`.
5. **The plant's lorry doors are 6 m apart; Nine Mile Creek's page asks for 8.** Two lorries can stand side by side with 3.5 m between them, but not both open their cab doors wide. A narrower plan was chosen to keep the plant's court 27 m deep.
6. **One long ice chute and one 50 m belt** were made where the brief says chutes and conveyors, and there is no chute on the fleet wharf.
7. **The gap is wider than a screen.** The two heads stand 70 m apart and are never seen together in the game's camera; the key scene shows the red one. Sheet 4 has a wide picture of both.
8. **The world chart and the strait's plan, which these edges follow, were not on main when this was drawn.** There, `docs/design/world-map-plan.md` says on which side of the bay East Point lies, and gives no rectangle for it or for the strait.

## For others: what does not meet

Written down here and changed nowhere.

**The strait** (`strait-and-south-shore-1`, read at commit 084e40ee). The bed is as we asked: 10 m down from x 2350 to 2860, to the centimetre. What is left:

1. On the slope, x 2287 to 2343, its floor goes down in stairs, up to 16 cm off ours, where its page says 3. It was drawn from a copy of our edge with one height to 4 m; `ground/seams.json` has one to every half metre.
2. No road of its own picks up our dug way. One line would do: from (2420, 62) to (2420, 218), across the lane and into the sand run.
3. "She keeps her course, the player gives way" should say every boat out of East Point, not only the player's.
4. Its door to us is drawn open and ours shut. One rule for both: it opens when both scenes stand.
5. Its timeline has our draggers standing out at half past four. That is when they leave their berths; they would cross the middle of the lane at about (2420, 177) between ten and eleven.
6. It lets you hear our horn at lane buoy 1, which is 635 m away; the horn carries 460. It shows our light there by day, 581 m to the side of the picture: by night only.
7. Lane buoy 1 shows one long white flash, 630 m from a lighthouse that does the same, and so does its outside road buoy at (3418, -284), 1,284 m off. The short and long flash of its other buoys would tell them apart.
8. The ground east of us, x 2860 to 3320, is no gap: about 72 percent of it is land by its own heights, and our road runs into it. Do not widen Strait East over it.
9. The four signs of a shut edge, as listed for that same side, reach across the lane, which runs only 35 to 77 m from it. There only the shore should hold you.

**The world chart:** our light stands at (2148, -95) and the horn at (2147, -107), not at (2168, -94) and (2152, -102). The cargo pier: a head of 38 m and posts 124 m apart in place of a face of 124 m, with the tanker's middle at (2692, 48) and the packet's at (2684, 46).

**The strait, for the pier:** a call at East Point in the round of the tanker and of the coastal packet, every ninth day by turns. In from the lane before half past six in the morning, out after half past six in the evening. Both leave the near side of the lane and come back to it; nothing else of the strait's needs to move.

**The bell buoy and the two nearest of Harbour Mouth's lit green cans**, 357 and 373 m off, all flash green every four seconds, as every lit port-hand mark in the game does. The rhythms are settled, so she keeps hers, and her bell tells her. If they are mixed up when it is played, `Fl(2) G 6s` would be her own.

## Checked, and not checked

Checked by code, and each check but the last shown to fail when its subject is spoilt: seams to the centimetre; every boat afloat at the lowest tide in her berth, with the bed read under the whole of her; no two boats, buildings or things in one another; nothing standing in a road, a lane or a path; doors reached dry-shod from your berth; whole lorry trips to the hall, the quay, the plant and the gear road with no bend under 11 m; traffic on the right and off the boardwalk; nobody in two places at once, a third hidden behind something, or aboard a boat that is out; the same ship never at two berths; no boat coming or going in a storm; deck lights on before each boat sails and never two at once; roads that stay on their line however the curve is drawn, and no drop beside them; the trodden ways of winter all joined to one another; every mooring line on a bollard, a cleat or a neighbour's rail; the ships' lane clear and within reach of light and horn; no light without a lamp; no half-clear pixel; every reused piece has its picture; no outline shared with Nine Mile Creek; the port whole with the pier left out, and both its ships afloat, on their lines and with every hose, gangway and gate where the pier meets them; and last, everything drawn a second time and the same to the byte. That East Point cannot be taken for New Scotland or the city was judged by eye, on sheet 10.

The bed along the strait is checked against a strip of the strait's own heights, kept as `ground/neighbour_StraitWest_south_edge.png`. If the strait's plan changes at that wall, take the strip again.

**Not checked, because it cannot be from here:** anything in the engine. Frame rate, sorting by the game's own rules, colliders, real light on the normals, the tide moving the boats, how loud, how crowded, how long it takes to walk.
