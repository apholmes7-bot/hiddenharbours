# New Scotland 1: what the game needs to take it in

The art is in `docs/art/rigs/new-scotland-1/`, the plan in `docs/design/new-scotland.md`. **Nothing here has been run in the game**: it was drawn and
checked in Node and Python on a machine without Unity. Nothing under `Assets/` or `tools/` was changed. These are notes; none of it is built.

## Decide first

1. **A colour ramp for one region.** Today's Ledge, Talus, Rockweed and Shelf are home's stone. `ground/GraniteSeasons.json` gives grey ramps in ground-10's form, four
   seasons, the drawing unchanged. A ramp chosen by region is new for the game. Without it, paint Shelf as it is today: `review/ground-kinds.png` shows both.
2. **The granite cliff as a third skin.** `lib/graniteFace.js` hangs on `PxCliffFace.DEF.basalt` by the recipe the game already uses for its other skins, on colour rows 12 to 17, so
   no row is added. S, SW and W at wall slope are drawn. Today's basalt face is the stand-in.
3. **The turf lip.** coast-11's lip has red soil in it. The pictures here use its grass only. The game needs that lip without its soil.

## What has to be built

| What | Note |
|---|---|
| Region and scene records | `region.new_scotland`, one scene, loaded additively. Own frame, 960 x 560 m, no shared edge |
| A ground reader for the wider range | heights run -24 to 24, not -6 to 6: `height = -24 + 48 x code / 65535`. The range is data |
| The strait door | the whole west edge, 6 x 560 m at (-456, 0). A fallback until the strait is drawn: then the edge is a crossing along its length. **The strait is a wide ocean**, so the sail across is content of its own |
| Water edges that hold the boat | north (x -480 to -358) and south (x -480 to 170) are closed water |
| The ferry | two sister ships, one leaving each shore every morning; one sleeps at this berth every night, and they are never here together. Tickets, foot passengers first. Her draught: drawn 2.5 m, but `FleetHullDefLadderTests.cs` divides by 0.38 and makes 6.6 m. The bed is at -10.2 or lower, so she floats by either |
| The bridge that follows the tide | hinge (-60, 40) at +3.4, 37 m; its outer end is the tide + 1.055 m, from -1.15 to +3.26, 108 px on the screen |
| The terminal kit's far shore | the kit turns the whole plan over for this shore. **Only the foot way may turn.** Inland is east at both ends, so with the lanes and the way off turned over too, vehicles would come ashore on the left of the waiting lanes. Here the lanes, the booth, the way off, the fender wall and the dolphins keep the kit's own sides. `terminal-kit.json` should say so |
| The light from far out | the first thing a sailor sees. It stands on the headland's bare west brow, clear from the south round by west to north-west; the game has to show it over the water before the town |
| Things on the water beside things on the land | the pictures stand at tide +1.1: a piece whose foot is on the water is set 56 px lower than the land beside it. In the game that number follows the tide |
| The dock that opens on a big tide | above +1.5 for the packet |
| Faces | quay, dock, walls, bluffs and outcrops are true steps in the height file. Their lines and heights are in `plan.json` (`coast`) |
| Colliders, rooms, sellers | every lot has a footprint and a door in `plan.json`. No rooms are drawn |
| Lamps | `scenes/lamps.json`: place, height, kind, colour, reach, and whether it burns after closing. The pictures show no pools of light: the game adds them |
| Paint | `SplatF` keeps its last three channels empty. The places for Woodsfloor, Heath and Tilled are listed in `plan.json` under `ground10` |
| Winter | each new piece has a winter picture: snow in whole tones on what looks up. The game already lays snow masks on houses; these can be turned into that form |

## An order that is whole at each step

1. The ground, water and west door: a place to sail to, with the light, the leading lights and the ledges.
2. The landing, the ferry as a foot passenger, Main Street with three doors open.
3. The cargo quay with its own trade.
4. The market hall and rope works. 5. The dry dock. 6. The cove, look-out and hill.

## Names of files the game would load

Every new piece comes from a function, not a picture in this folder: `node lib/cellsRun.cjs <scene.json> <outDir> 0/1` writes each as day, dusk, glow, shadow and winter pictures with a
json of its foot, lamps and size. Ids are proposed, prefix `nsc`, append-only once taken in.
