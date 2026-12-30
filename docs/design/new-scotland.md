# New Scotland: the plan

**Status: proposed.** Art and plan only. No game file reads any of this yet, and nothing here has been run in the game.
The numbers live in `docs/art/rigs/new-scotland-1/ground/plan.json`; this page says them in plain words. Every name is a proposal.

![The plan, north up](../art/rigs/new-scotland-1/review/plan-map.png)

## In one look

You drive off the ferry and it is another shore: grey granite, dark spruce, deep cold water and a town that climbs. Home is red
sandstone, fields and shallow bays. The camera, the scale, the people and the light are the same, so it is still the same game.

## Where it lies

**South-east of the home region, across a large ocean strait** (the director, 2026-12-23). Home lies far to the north-west and is out of
sight: no shore of home is drawn, and from the hill you see open ocean. The crossing is a voyage of its own, over open water with a buoyed ship lane, and is drawn elsewhere.
**The first thing a sailor sees of New Scotland is its light**: alone, before the town.
This region stops at its west edge, which is open ocean 20 m deep along its whole length, so a later strait can meet it anywhere.

| Edge | What | Door |
|---|---|---|
| West | open strait, bed -20.0 on every point | **the whole edge**: centre (-456, 0), 6 x 560 m; its own arrival `strait` at (-416, -90) |
| North | strait to x -358, then the headland and spruce wood | closed |
| South | strait to about x 170, then a low spruce point | closed |
| East | land; the road leaves at (480, 70), +6.0 | a road on foot only, **shut**, a barrier across; arrival (466, 70) |
| The ferry | the way in | foot arrival `ferry` at (-46, 33), where the foot way comes ashore on the bridge's south side |

The frame is 960 x 560 m with its own centre at (0, 0). 55 % of it is water.

## Coming in

- **By ship.** A straight run in on two leading lights, along y -90, 70 m wide, green cans to port and red nuns to starboard. The **ledges**
  lie south of it: awash at half tide, hidden at high. A turning circle of 220 m lies before the quay.
- **By ferry.** She follows the same run, rounds the breakwater's head in two bends of 100 m, climbs 130 m north and lies east and west,
  her stern to the shore: she does not turn. There are two sisters, one leaving each shore every morning; one of them sleeps here every night. She has at least 10.2 m under the lowest datum the whole way, and 10 m clear on each side until her pocket.
- **Tide** as everywhere: 2.2 m up and down. The quay and landing stand at +3.4. The bridge is never steeper than 1 in 8.

### The way in from the strait, in numbers

**Agreed by the director, as passed on by the coordinator on 2026-12-23. Worked out, never sailed.** Names, fares and freight pay are still open. This is the only place these numbers stand.

| What | Number |
|---|---|
| Middle of this region in the world | (4840, -932) |
| Where the ship lane meets the west edge | world (4360, -1022), here (-480, -90), heading due east after a straight of 180 m |
| Tanker, west edge to cargo quay | about 6 minutes of play |
| Morning ferry, the ship that slept here | leaves 07:00, crosses the west edge 08:14 |
| Afternoon ferry, her sister from home | crosses the west edge 16:00, berthed 17:14 |
| Bad weather that closes the open south edge | signs from 130 m (here y -150), pushes from 100 m (here y -180) |
| The light is first seen | about 3 minutes out; a sweep of light and seabirds come before the land |

What was drawn before these numbers and does not fit them:

- **The ledges** at (-330, -190) lie inside the pushing water, and their buoy at (-326, -158) lies 8 m inside the signs.
- **The turning circle** at (40, -135), 110 m in radius, reaches y -245. Its south part lies in the weather.

The lane, the leading lights, the ferry's way and every berth fit.

## The places

| Place | Where | What it is for |
|---|---|---|
| Headland and light | light at (-338, 130), ground +12 | the first thing seen: a bare grey stone tower, black lantern |
| Whale look-out | rail at (-357, 160) | deep water comes close in under the west cliff |
| Breakwater | (-352, 88) to (-345, -18), crest +4.5 | shelters cove and ferry; its walk is closed in a blow |
| Fishing cove | x -290 to -215, y 72 to 142 | a timber wharf, two crews, the four oldest houses |
| Ferry landing | x -60 to 80, y 5 to 95 | six lanes for cars, one for trucks, waiting room, booth, drop-off, laid out by the kit both shores share; a knob of bedrock is left standing in it. Vehicles keep right on the ramp and in the lanes too |
| Shore road | y 100, cove to quay, then east | lorries both ways, on the right |
| Main Street | x 40, y 100 to 226, 1 in 10 | shops below, terraces at +9 and +14, meeting house at +16 |
| Cargo quay | face on y 0, x 90 to 315 | a 110 m and a 90 m ship together; two cranes, three sheds, a cold store |
| Market hall | (130, 125) | where everybody meets on a wet day |
| Rope works | (250, 150) | the longest roof in town; buy warp and line |
| Dry dock | inside x 345 to 416, y -47 to -27 | this port's yard: see a ship from below |
| The hill | (150, 250), +22 | a bench, a storm mast, the open ocean over the roofs |
| East side | mud, a brook, spruce | left quiet |

46 buildings and huts in all, not 160: home's city stays the big port.

**Heights do not lift the ground on the screen.** The town climbs because every wall and front faces the player: walls of 5, 3, 2 and 1.5 m, bluffs
and small outcrops, each with the strip of map below it kept free.

**The dry dock and the tide.** Floor -5.8, keel blocks 2.3 m, the coastal packet draws 5.0 m. She clears the blocks only while the tide stands
above +1.5: near the top of the big tides, never at neaps.

## Why come here

Dry dock, market hall, rope works, whale look-out and hill. Home has none of the first three.

**The quay's own trade.** Squared **granite**, **spruce** and **rope** leave. Home sends **potatoes, salt fish, flour and hardware**. The sheds, the stacks and
the lorries show it: a granite shed, a spruce shed and one for goods in transit.

## Who is about

By what they do today, with a place and an hour each, no name and no label: the harbour pilot, the dock master, two crane drivers, a quay gang
of six, two cove crews, three rope makers, eight market holders, a teacher with a class, the keeper, and the lunch counter, opened by somebody who
came in on a ship. Scottish, Acadian, Mi'kmaw and English families and newer arrivals live and work here together; nothing marks who is who.
The hours are in `scenes/nsc-key-scenes.json`.

## Names

Only NEW SCOTLAND stands on a sign, on the ferry's board. Proposals for the rest:

| Place | English | French | Mi'kmaw or Gaelic |
|---|---|---|---|
| The harbour | Greystone Harbour, Landfall, Long Quay | Port-aux-Pierres, La Grande Jetée | to be asked for |
| The headland | Lantern Head, Blackcap | Cap Gris, La Pointe du Feu | to be asked for |
| The cove | Old Cove, Halyard Cove | L'Anse au Vent, La Petite Anse | to be asked for |
| The ledges | The Teeth, The Combs | Les Dents | to be asked for |

None was checked against a map: do that before one is used, so that no real place is named by accident.

## The scenes

`keyscene.nsc_ferry`, `main_street`, `cargo_quay`, `cove`, `light`, `market`, `hill`, `dry_dock`. Their boxes are on the map; their rows, all unplaced, are in
`docs/art/rigs/new-scotland-1/scenes/nsc-key-scenes.json`.

## For the others who draw

Whales pass between the west edge and the cliff, x -388 to -360, y 100 to 240. Seals haul out on the ledges and on the breakwater's west foot.
Sea birds nest on the west cliff north of the look-out. All three are watched and photographed only.
