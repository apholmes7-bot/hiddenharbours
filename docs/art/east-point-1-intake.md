# East Point 1: intake

For whoever puts it into the game. Art and plan: `docs/art/rigs/east-point-1/`. What the place is: `docs/design/east-point.md`.
**Status: proposed. None of this has been run in the game.** It was drawn and checked in Node on a machine with no editor and no graphics card. Nothing under `Assets/` or `tools/` was changed. What follows are notes; none of it is built.

| You need | It is in |
|---|---|
| Heights, still water, six splats, 1920 x 1040 at half a metre | `ground/EastPointSeabed_HeightTex_plan.png`, `..._StillTex_plan.png`, `EastPointSplatA` to `F` |
| Coast, roads, lots, berths, doors, depths, scene boxes | `ground/plan.json` |
| What each edge must meet | `ground/seams.json` |
| The low cliffs, lip and foot metre by metre | `ground/cliffs.json` |
| The new pictures and where each lies | `bake/east-point.json` and the two folders beside it |
| Where everything goes, and when it is there | `lists/placements.json` |
| Every light | `lists/lamps.json` |
| People by job, with hours | `lists/people.json` |
| Sounds | `lists/sounds.json` (none of the files exists) |

## Decide first

1. **Where the strait goes.** The big boats' way out is the north door, and it is shut until the strait is drawn. The world chart puts the strait's west half on top of East Point; the design page proposes a place that covers nobody. Everything else can go in without it.
2. **The East Water stays 4 m deep.** Built that way here. It is why the dug way exists.
3. **A name for the light's character.** One white flash every eight seconds is proposed. No other light may have the same.

## What has to be built

| What | Note |
|---|---|
| Region and scene records | `region.east_point`, one scene, loaded additively. Shared frame x 1900 to 2860, y -460 to 60; own + (2380, -200) = shared. Do not reuse `region.port_greywick` |
| A ground reader for the wider range | heights run -24 to 24: `height = -24 + 48 x code / 65535`, as New Scotland's do |
| Doors | the whole west wall (East Water) and the west 380 m of the north wall (Harbour Mouth) open; the other 580 m of the north wall, the south wall and the road shut. The shut north wall holds the player only: the working boats use it |
| Boats two and three abreast | the game lies one boat to a berth today, save Rice Point's one raft. Without rafting, use rank 0 of every berth: the wharf still looks worked |
| The auction | a sale at an hour, lots, bids. No such system exists. The buyer at the plant is the ordinary one and can stand alone at first |
| Snow on the roofs | `FoliageSnowBridge.cs` knows sheets by the start of their name; a new start needs one line there. East Point's snow comes as whole-tone overlays, the way the outskirts' does |
| The overlays | the outskirts' importer reads this form of overlay (`NmcOutskirtsLayer`, `bake/outskirts.json`). `bake/east-point.json` has the same names for the same things, `file, w, h, pivotPx, pivotUnity`; what is new is `at`, the corner on a shared sheet, `normal`, `height` and `floor` |
| The slip | the cradle comes in two halves, `cradle_ew_back` before the boat and `cradle_ew_front` after her. The boat stands with her keel 1.2 m up and 1.09 map metres north of the cradle's point |
| Colliders | every lot has a footprint and a door in `plan.json`; loose pieces have `metres`, across, deep and high. The breakwater's top is walked on; its sides are not |
| Rooms | none is drawn |

## How it lies on the screen

- **The map is square, the picture is squashed.** Everything is placed at 32 px a metre both ways. A thing 10 m wide and 10 m deep covers 10 x 6.43 m of the map. Heights add 0.766 m of map for every metre up. Land height does not lift the ground: a drop shows by its face and by nothing else.
- **Walls.** A wall's face hangs below its lip: the steel of the landing quay starts at y 30 and hangs south over the water. The pieces for it are listed under `walls`, one every 12 m, a and b by turns.
- **Boats beside a wall.** The sea is lower than the quay, so a boat is drawn `(3.4 - tide) x 0.766` m south of her place on the chart, and rides up and down with the tide by that rule. On the south sides she hides the foot of the wall. **On the north side of the fleet wharf the deck hides her near side**: draw her first, then the deck, sorted at its north edge, y -28.
- **Way of lying.** On the south sides bows point east, port side to the wall, because the gear hangs over the starboard rail. On the north side bows point west.
- **Order on the ground:** splat, concrete and planks, what is marked `flat`, a piece's own `floor`, then everything that stands, by its `sortY` where one is given and by its y where none is.
- **In winter** a piece's `floor` keeps the snow off where people walk; the ground's snow lies everywhere else. The dark trodden ways follow the roads, the doors and the boardwalk.
- **Lamps.** No light is painted on the ground. `lamps.json` gives place, height, kind, colour and reach. The pools, the glints on wet planks, the fog, the rain and the wakes in the ten scenes are stand-ins for the game's own.
- **`night` is lit glass and lamp heads only**, unlit by the scene, from dusk. `sign` is the one box lit from inside. `fest` and `festNight` as the outskirts have them; the bulbs are `stringLights` for the game to hang.

## An order that is whole at each step

1. **Ground, water, doors, the light and the breakwater.** A place to sail to: ledges, bell, gap, still water behind it.
2. **The landing quay**: auction hall, ice house, plant, fuel, harbour office, and rank 0 at the fleet wharf. Sell to the plant's buyer.
3. **The street and the stairs**: cafe, rooms, outfitter. Somewhere to sleep.
4. **People, by the hour.** 91 of them, or the 30 of the sale first.
5. **The yard and its slip.** 6. **The net loft and the drying field.** 7. **The hill, the row, the farm, the beach.**
8. **The auction.** 9. **The strait, and the fleet that comes and goes.**

## Memory

New pictures only, RGBA with nothing compressed. The kits' own pieces are already counted where they live.

| | MB |
|---|---|
| A summer day, colour only | 59 |
| With normals and heights | 177 |
| A summer night, everything on | 200 |
| A winter night, everything on | 237 |
| The ground maps | 53 |

That is a lot for one region. Three ways down, none of which changes a pixel you see: load normals at half size (89 to 22 MB of the 118 for normals and heights go); pack the heights into one channel of two bytes; split the sheets by quarter, so that the farm and the row wait until you walk up the hill. On disk it is 2.5 MB.

## What is a stand-in

- **Longliners.** There is no longliner in the kits. Cape Islanders and the largest lobster boats lie at the line berths with line tubs and dan buoys beside them.
- **The boat on the slip** is an ordinary side dragger with her bottom painted red to the line; "half done" is told by the staging, the pots and the two painters, not by the hull itself.
- **The boats** wear their kits' present finish. Hull names are the kits' unreadable marks.
- **Moving water, fog, rain, wakes, lamp light and the light's beam** are painted for the scenes only.
- **People** are cells of the character rig in poses that exist. The auctioneer has a bell, not a voice.

## Where the brief, the repository and this differ

1. **`road-fleet-kit-2` has a lorry lettered with this place's name and a firm's word.** A firm is a brand by the sign rule. Only the plain lorries are used.
2. **`docs/design/economy-and-business.md` still puts the auction hall in Nine Mile Creek.** Here the hall is East Point's and Nine Mile Creek keeps its buyer.
3. **The boat pages give draughts older than the data.** Berths here follow the data, which is what grounds a boat.
4. **A trawler's deck is 1.75 m up in the game's data and 3.50 in her rig.** She is drawn by the rig.
5. **The plant's lorry doors are 6 m apart; Nine Mile Creek's page asks for 8.** Two lorries can stand side by side with 3.5 m between them, but not both open their cab doors wide. A narrower plan was chosen to keep the yard at 26 m.
6. **The world chart gives East Point 380 m of the frame; it needs 960.** The design page says how to make room.

## Checked, and not checked

Checked by code, and each check shown to fail when its subject is spoilt: seams to the centimetre; every boat afloat at the lowest tide in her berth, with the bed read under the whole of her; no two boats, buildings or things in one another; nothing standing in a road; doors reached dry; no bend for a lorry under 11 m; traffic on the right and off the boardwalk; nobody in two places at once; no light without a lamp; no half-clear pixel; every picture the same bytes twice; no outline shared with Nine Mile Creek.

**Not checked, because it cannot be from here:** anything in the engine. Frame rate, sorting by the game's own rules, colliders, real light on the normals, the tide moving the boats, how loud, how crowded, how long it takes to walk.
