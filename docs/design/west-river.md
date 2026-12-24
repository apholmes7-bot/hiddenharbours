# The West River

A slow river that is a different place at high and at low water, where a few people farm the water and the land, with room to
breathe between them. Art and plan for later: the first week of play is on St Peters. Source: `docs/art/rigs/west-river-1/`.

Nothing here has been run in the game. What is not in the first table is a proposal.

## What is ruled

| The director's words | What the drawing does |
|---|---|
| "7 is the west river with rocky point to its south and it winds offering shelter for shellfish farming and to fish river fish on the various streams and river landing into the west river." | One winding tidal river, leases in its shelter, three brooks, a landing. Route 91 crosses it |
| "The whole wall is a door." "Doors do not teleport." | Both seams carry the neighbour's heights exactly, so a mover comes out at the same point |
| "i also want to create mussel leases [...] the same can be done for oyster farms." | Places and gear only. Lease play, prices and licences are **not released** |
| Winter is white, paths trodden dark, every berth open, nobody walks on ice | Snow, dark ways, ice along the edges, ponds frozen, the middle open |
| "we drive on right side of the road." | Every vehicle keeps right |

Ruled on 2026-12-23, when the director went with the recommendations below ("i go with your leans"):

| Question | Ruling |
|---|---|
| Which bridge is covered? | The small one on the farm lane. Route 91's stays plain, for lorries must pass and a roof would hide the player |
| May the marsh creek strand a dory? | Yes. White-headed stakes warn in time and the plank way leads out on foot |
| Which new river fish comes first? | Gaspereau: its spring run ends at the mill dam |
| Can the American eel be caught? | No. It is seen at night and never caught |

## The frame

| | |
|---|---|
| Region | proposed id `region.west_river`, prefix `wsr`, 760 x 560 m, centre (0, 0), world origin (0, 1120) |
| South edge | Cumberland, y -280: +6.00 in every texel. Route 91 at x -213.0 |
| East edge | the city, x 380: `ground/seam-east.json`. Route 91 at y 31.2, the channel deepest at y -206 |
| North and west | closed: a fence and thorn hedge, and in the west a fallen tree across the narrow river |
| Tide | the shared one, mean 0, at most 2.2 m up or down |

| Door (a fallback, for keyed doors stand down on the world map) | Band centre, size | Own arrival | Neighbour's half |
|---|---|---|---|
| `door.wsr_route_91_south`, on foot | (-213, -277), 5.8 x 6 | `cmb_route_91` (-213, -266) | `wsr_route_91` (-213, 277), arrive (-212.7, 266) |
| `door.wsr_route_91_east`, on foot | (377, 31.3), 6 x 5.8 | `finnigans_route_91` (366, 31.9) | `wsr_route_91` (-637, 293.1), arrive (-626, 292.5) |
| `door.wsr_river`, boats | (377, -210.5), 6 x 74 | `finnigans_river` (356, -206), dry (356, -150) | `wsr_river` (-637, 51.5), arrive (-617, 47.5) |

## The river

| Reach | Channel at the lowest tide | Shelf beside it | What a player sees at low water |
|---|---|---|---|
| Mouth, 306 m | 2.7 to 1.7 m deep, 20 to 69 m wide (the lease pocket included) | -1.65 m | eelgrass, sand bars, the lease pocket still afloat |
| Mid, 403 m | 1.7 to 1.2 m deep, 21 to 30 m wide | -0.77 m | red mud, oyster reef, boats on their sides |
| Head, 423 m | 1.2 to 0.4 m deep, 8 to 21 m wide | -0.33 m | a thread between mud and marsh |

| Boat: draught, height over water | To the landing | Under the bridge | In the head |
|---|---|---|---|
| Dory, canoe, kayak, oyster skiff: up to 0.4 | always | always | always |
| Punt 0.5 | always | always | 91 % |
| Lease scow 0.8, 2.3 | always | always | 81 % |
| Mussel boat 1.2, 4.1 | always | 68 %, below +1.2 | no work there |
| Lobster boat 1.3, 5.46 | always | 38 %, from -2.1 to -0.16 | no |

Shares are of a spring tide. The bridge is a second gate: too little water stops a deep boat, too much stops a tall one.
The mussel boat has no file in the game yet; her draught is her drawn waterline, 0.45, over 0.38.

**The marsh creek** is the one arm that closes. Its bed is -0.77: a dory floats at its head for 57 % of a spring tide. White-headed
stakes, leaning grass and wet mud warn in time, and a plank way leads out to the south on foot.

## The places

| Key scene | State | New art in it |
|---|---|---|
| `wsr_bridge` | in full, both tides, day and dusk | the bridge, clearance board and tide staff, span lamps |
| `wsr_landing` | in full, both tides, day and dusk | pier, float and gangway, slip, grading shed, hand crane, yard gear, boards |
| `wsr_leases` | in full, both tides | mussel lines riding high, low and dipping; oyster rows; poles; lit marks |
| `wsr_mill_brook` | in full, day and dusk | mill, dam with sluice and fall, covered bridge in two pictures |
| `wsr_point`, `wsr_beaver_pond`, `wsr_river_farm` | rows, box and map | privy, canoe rack, swimming line; stick dam, plank hide |

Rows: `docs/art/rigs/west-river-1/scenes/`. Five homes. The sheets show 22 people, more than the dozen or so who should be about at any one time: anglers, two families and walkers
are visitors. Two more, with lanterns, come only for the smelt run in Early Spring. `scenes/lists.md` has people, vehicles, boats, lamps and sounds.

**For the other drawing sessions** (spots only; nothing of theirs is drawn here):

| Branch | Spots |
|---|---|
| `art/birds-2` | herons on the head shelf (-300, 44) and (-250, 90), and on the marsh (110, -190); black duck on the mill pond and beaver pond; terns over the Broad (290, -200); cormorants on the lease poles; one eagle in a dead pine at (-100, -240) |
| `art/land-animals-1` | the lodge at (-158, 194.6), now a plain 4 m stand-in, and its gnawed stumps; fox (-140, 140), hare (-180, -200), raccoon at the camp and landing, coyote (-310, 250) |
| `art/sea-mammals-1` | one or two seals on the seam's flat (366, -184) at low water, to watch only |
| `art/sea-life-shell-1` | wild oysters at the marsh creek's head and on the reefs (22, -170) (-86, -186), clams in the mouth's mud (330, -240), green crab |
| `art/sea-life-finfish-1` | smelt in Mill Brook on spring night tides, striped bass at the bridge piers, tomcod and winter flounder in the mouth |

**River fish that would be new** (none drawn; gaspereau first, the eel to be seen and not caught, brook trout still a proposal; sources not re-checked for this document): gaspereau, spring run to the mill dam
(fisheries.noaa.gov/species/river-herring); American eel, by night (fws.gov/species/american-eel-anguilla-rostrata); brook trout above the tide
(fws.gov/species/brook-trout-salvelinus-fontinalis).

## The year

| Season | The river | The shore |
|---|---|---|
| Early Spring | brown and fast, drift on the bars, floats go out | bare wood, wet meadow, lanterns at the smelt run |
| High Summer | clear, floats riding low | hay, green marsh, a full camp |
| The Turn | glassy, the crop hauled | maple and birch at their best, gold marsh, gear stacked at the landing |
| Hard Winter | ice along both edges, broken by the tide; middle, bridge and landing open; lines sunk, only corner poles show | snow, dark ways, the camp shut |

A flood is a look, not a level: brown water, drift, pressed grass, puddles. The tide is never tuned for one region.

## Order of building

Each step stands on its own.

1. **The ground.** Take in the heights, still water and paint; open Cumberland's north edge. A quiet place to walk and row.
2. **Road and bridge.** Route 91, its lamps, the clearance rule for tall boats.
3. **The landing.** Pier, shed, berth, moorings: a place to come ashore.
4. **The leases as scenery.** Floats that ride the tide.
5. **Mill Brook, the farms, the camp, the beaver pond.** One at a time, in any order.
6. **The city's edge,** when the city has its ground.
7. **Later, when ruled:** lease work, new river fish, rooms.

## Known on the game side

- Cumberland's east edge stands at +6.0 where the city is drawn at +3.2.
- The city's flats at the seam (+0.3 to +0.5) are higher than the river beds of `harbour-geography.md`; ours ease down to them over 40 m.
- Neither the city nor this region is in the world frame, so Cumberland's north edge is still shut.

## Not drawn yet

The rest of the river at full size, The Turn, and spring flood (its drift is drawn, its brown water is not). Interiors are not part of this work.

## What still reads wrong

- The great marsh is evenly tufted; from far off it reads as one texture.
- Red banks end in short steps where a shore turns from bank to slope.
- Today's grass keeps its small white and yellow dots and its 8 m repeat. The one sheet on the new ground shows the difference.
- The bridge hides its own piers: only their heads show, because the camera looks along it.
- Cyclists are parked, not riding, and there is no hay wagon on the bridge: the kits have neither facing that way.
