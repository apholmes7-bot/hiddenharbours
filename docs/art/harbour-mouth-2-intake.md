# Harbour Mouth, pass 2: what the game side needs

Everything lies in `docs/art/rigs/harbour-mouth-2/`, complete in itself: nothing has to be fetched from pass 1. The plan in plain words is `docs/design/harbour-mouth-2.md`. File names below are inside that folder unless they begin with `Assets/`, `tools/` or `docs/`.

Nothing under `Assets/` or `tools/` was touched. It was made without the editor: **no game test was run and nothing was seen in the game.** All of it goes in after the demo.

## 1. Start here

| File | What is in it |
|---|---|
| `plan.json` | the whole region: ground, roads, ways, marks, fishing, lots, and under `things` all 314 placed things, each with id, kind, place, heading, size, what it blocks, where a person stands, what draws it. Also `doors`, `lamps`, `places`, `small_boat_ways`, `bus`, `cliff_beach` |
| `growing.json` | 1246 trees and 5014 plants, one row each. An id stays with its plant |
| `life.json` | the region's own numbers, stations, daily routines, birds, seals, porpoises, pot strings, fishing, finds, night walk and sounds, in the field names of the game's own forms |
| `ground/seams.json` | today's numbers on both sides of every edge, the doors, and the lines for `docs/architecture/world-frame.md` |
| `terminal/terminal-kit.json` | every number of the terminal, in its hinge frame |
| `day/hours.json`, `day/ferryDay.cjs` | the ferry's clock, and where she is at any second |

**How to read a place.** Metres from the region's middle: x east, y north. On the map a metre north is a full metre, 32 px. Inside one standing picture depth counts .643. `blocks` is on the map already and allows for that. Ids only ever get added.

## 2. Rule on these first

| What | Today | Proposed |
|---|---|---|
| The region | not there | `region.harbour_mouth`, origin (1330, 279), 1900 x 438 m |
| The East Water | (1520, -160), 760 x 520 m; 40 m of it lie over this region | stays where it is and gives up its northern 40 m: middle (0, -20), 760 x 480 m. Decided by the director |
| A second ferry | not there | hull id `island_ferry_2`, beside `island_ferry` |
| The ferries' draught | 6.6 m by the fleet's rule | 2.5 m, as drawn. The bed is dug for either |
| The hours | not there | away at 07:00, the sister in at 17:14, both in `day/hours.json`. Decided by the director |
| The sisters' names | not there | `island_ferry` is Early Tide, `island_ferry_2` is Late Tide. Decided by the director |

## 3. Outside this folder: what has to change

- **Finnigan's Landing:** 20 north cardinal buoys on this region's y 236, x -448 to 46, shut the mouth. They go on the day this region opens, not before.
- **Finnigan's Landing:** its bed drops 1.3 m within 5 m north of the edge at x 42 to 56. Under water; ease it or leave it.
- **East Water:** it would be the first region whose middle is not its origin. Look at the door heights in `EastWaterPlan` and at the tests that pin its size. Its opening, its southern storm and its seam with St Peters do not move.
- **St Peters:** the storm in the north (`StPetersStormNorth`) lifts on `st_peters.weather_turned`. Behind it is this region's south edge, so it needs a passage there.
- **Fish:** each fish lists its regions in its own asset (`Assets/_Project/Data/Fish/`). `life.json` names the fish for this region.
- **Two things for the species lists:** cormorants, terns and sandpipers are drawn (`docs/art/rigs/birds-2`), but the game knows only the herring gull at its bird places today.
- **`docs/art/rigs/README.md`** wants one line for this folder.

## 4. The list of files, after Finnigan's Landing

**Ready** means the file can be taken over as it lies here. **To make** means the game side writes it, from the file named.

| A region needs | At Finnigan's Landing | Here | From |
|---|---|---|---|
| Region file | `Assets/_Project/Data/Regions/FinnigansLanding.asset` | to make | `life.json`, `region` |
| Heights, still water | `..Seabed_HeightTex_plan.png`, `..StillTex_plan.png` | **ready** | `ground/HarbourMouthSeabed_HeightTex_plan.png`, `ground/HarbourMouthSeabed_StillTex_plan.png` |
| Ground kinds | `..SplatA.png` to `F` | **ready** | `ground/HarbourMouthSplatA.png` to `F` |
| Ground plan and rules | `plan.json`, `surface-rules.json` | **ready** | `ground/plan.json`, `ground/surface-rules.json` |
| Ground intake | `GroundFileIntake.FinnigansLanding.cs`, `tools/finnigans-landing/ground.cjs` | to make | the three rows above |
| Cliff and banks | `CliffWallDef` assets | to make, one a row | `ground/walls.json`, already in that form; falls of stone in `ground/shore-pieces.json`, loose stones in `ground/stones.json` |
| Road network, road floor | `FinnigansLandingRoadNetwork.json`, `RoadFloor.json`, `tools/finnigans-landing/network.cjs` | to make | `plan.json`: `roads`, `lanes`, `drives`, `paths`, `junctions`; the yard from `terminal/yard.cjs` |
| Scene builder | `FinnigansLandingBuilder.cs`, `FinnigansLandingWays.cs`, the scene, its line in the build settings | to make | `plan.json` |
| Buildings, cells | `FinnigansLandingBuildings.cs`, `Buildings.json`, `Cells.json`, prefabs | to make | `plan.json`: `things`, `doors`; houses are `cmb-houses-kit` as it is |
| Rooms | rooms by plan | plans and pictures **ready**, prefabs to make | `rooms/manifest.json`, `rooms/plan/waiting_room.plan.json` and its four neighbours |
| Seams and passages | `Data/Regions/Passages`, world frame, `RegionSeamAuditTests` | to make | `ground/seams.json` |
| Marks, moorings, ways | buoys in the scene | to make | `plan.json`: `marks`, `channels`, `small_boat_ways` |
| Life: stations, parked cars | `FinnigansLandingLife.json`, `FinnigansLandingLife.cs` | to make | `life.json`: `stations`, `parked` |
| People, routines | `Data/NPCs`, `Data/Characters`, `Data/Routines` | to make; names and faces are the director's | `life.json`: `routines`, four days worked out |
| Bird places | `Data/Birds/Haunts/FinnigansLanding` | to make | `life.json`: `birds` |
| Seals, porpoises | `Data/Wildlife` | to make | `life.json`: `seals`, `porpoises` |
| Fishing places | `FishingGroundDef` | to make | `life.json`: `fishing` |
| Night walk | `NightWalk_FinnigansLanding.asset` | to make | `life.json`: `night_walk`; lamps in `plan.json` |
| Lots for sale | `LotDef` | to make | `plan.json`: `lots.for_sale` |
| The ferry | nothing like it yet | rig, lamps, loads **ready**; her day to make | `ferry/islandFerryIsoRig.js`, `ferry/lamps.json`, `ferry/loads.json`, `ferry/plates.json`, `day/README.md` |
| The bus | nothing like it yet | drawing **ready**, its run to make | `land/bus.cjs`, `plan.json`: `bus` |
| Tests | `FinnigansLandingRegionTests.cs`, `..LifeTests.cs`, `..PlayTests.cs` | to make | the rules in `checks/` say what to hold; `plan.json`: `checkpoints` has heights to measure |

## 5. Order of building

Each step can be played before the next begins. The director has said yes to step 1 right after the demo, and judges the distances in it before anything else is built.

1. **Water and ground with all seams.** Region file, heights, ground kinds, edges, passages, swell. The city's 20 buoys go; the East Water gives up its 40 m. *You can sail from St Peters to the city.*
2. **Marks and ways.** 65 marks, the bell, the range marks, moorings, tide pole, fishing places. *You can read your way, by night too, and fish.*
3. **Shores and plants.** Cliff, banks, stones, trees, plants, beach steps and red post, weir, old ribs, birds, seals, finds. *You can land.*
4. **Terminal and road.** Quay, span, wall, dolphins, yard, waiting room, booth, lamps, the road in from the city. *You can walk in from the city.*
5. **Ferry.** First lying still, then her day, then her sister. Last the bus.
6. **Houses and people.** Four houses with rooms, lane, landing stage, hay, lots, routines, night walk.

## 6. What needs care

**The beach under the red cliff.** The director's rule: nobody may be trapped.
- From every part of the beach one can walk to the steps until the tide stands at **1.21 m**, the foot of the red post `prop.hbm_red_post`. The way is over wading at about 1.7 m.
- At the highest tides the way is wet from **2.0 hours before high water to 2.0 hours after**. At the smallest it stays dry all day.
- Warn a player who stands there at 1.0 m and rising. `src/wayup.cjs` works it out for any tide.

**The quay and what floats beside it.** The quay lies at 3.4 m but is drawn flat on the map. All that floats at the berth is therefore drawn 2.6 m lower on the map than it lies. `day/ferryDay.cjs` gives this as `picture_dy`, eased in over her last 61 m. Colliders and mooring points at the berth take the same shift.

**The terminal's pieces** (region point = (60, 130) + hinge point):

| Piece | Pivot | Sorting line (hinge y) | Blocks |
|---|---|---|---|
| Span, nine tides, two sides | hinge middle, mean water | -12 | rails both sides of the foot way, girders |
| Towers, counterweights | the same | -12 | four legs, .4 m square |
| Fender wall | the same | 7 | boats |
| Catwalk | the same | 11 | rails |
| Dolphin | its middle, mean water | its y, 1.5 m to the side away from her | boats, 1.5 m round |
| Waiting room | middle of its footprint | 27 | `plan.json` |
| Booth | middle of its footprint | .45 | `plan.json` |
| Lane barrier | stop line, middle of the lane | the lane's south edge | the barrier when down |

The span's lip stands at 1.055 + tide, always 37.0 m out. Pictures 0 (high) to 8 (low) are .55 m apart; between two of them move its columns by whole pixels.

**The ferries.** Two sisters from one rig file, `ship` `a` or `b`. Hull, decks, ramps and rooms are the same faces, so each fits both berths. Keys: `age` (`kept`, `light`, `tired`, `new`), `season` (`none`, `winter`, `december`). Light only the running lights of the end that leads. Name plates are blank in the drawing; `ferry/plates.json` has the places and the names. A full load is 26 vehicles with one long lorry. One leaves here each morning and the other comes in late in the day. At 6 m a second berth to edge takes 4.4 minutes at the screen.

**Landing stage.** It lies along the map from (475.8, 118.6) to (497, 88), deck at 2.5 m, drawn 1.9 m up. Who stands on it is drawn after it. Its bed at the head is -2.82: .6 m of water at the lowest tide.

**Doors.** House 3 has its front door on the back of the screen and its kitchen door to the lane; house 4 has its front door on the left. `plan.json` gives for every door the side on the screen, its place, and where one stands.

**The lots.** Three, empty, with stakes and a board. No price and no words: the boards stay empty until the director has decided them. The player chooses where the house stands; the dock at the bight has one place. At its head a small boat floats at the lowest tide, 1.35 m.

**Light.** 61 lamps, each with place, height, reach and colour. Nothing glows in the paint but lit windows, which are pictures of their own. Paths, quay and doors are lit; empty shore stays dark. Fog and bad weather stay outside, never in a room.

**A piece that was missing.** The game's low banks come in straight runs. The low lip that turns with the shore is drawn in `src/banks.cjs` as an extension of `coast-11`; the slanting cliff faces in `src/cliff.cjs`.

## 7. Reused, new, stand-ins

| | |
|---|---|
| Used as they are | buoy kit, boat lamps, vehicles and trailer, people, trees pass 7, plants land 6 and shore 6, `coast-11`, `cmb-houses-kit`, `cmb-yard-kit`, `nmc-main-street-kit`, rooms kit, sea mammals 1, birds 2, all boats but the ferries |
| New here | terminal, two ferries, bell buoy, range marks, tide pole, weir, old ribs, perch, red post, floats, bus, landing stage, steps, hay cocks, lot boards and stakes, insides of five buildings |
| Stand-ins, in the pictures only | people and parked cars. In the game they come from routines |
| Not done | the bus's run, sounds (listed in `life.json`, not made), a storm day, the waiting room's talk, words for the boards |

## 8. Memory and checking

- New pictures: 38.8 MB uncompressed out of doors, the span's nine tides the most of it. Each inside is under 2 MB. The ground sheets come to about 89 MB uncompressed, as in pass 1.
- `sh checks/all.sh` runs every check, `sh checks/all.sh --prove` breaks each rule once to see that it notices. They measure drawings and plans, **not the game**.
- `node checks/seams.cjs` says when a neighbour's ground has changed. Run it on the day you begin.
- **Not checked:** anything in the editor; how the game's own water, foam and light look on these shores; frame rate; how the steering feels between the marks. Sailing times are worked out from the boats' numbers, in still water.
