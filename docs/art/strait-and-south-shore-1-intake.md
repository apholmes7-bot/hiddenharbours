# The strait, Bell Bank and Burnt Point Shore 1: intake

For whoever puts it into the game. Art and plan: `docs/art/rigs/strait-and-south-shore-1/`. What the place is: `docs/design/strait-and-south-shore.md`.
**Status: proposed. None of this has been run in the game.** It was drawn and checked in Node on a machine with no editor and no graphics card. Nothing under `Assets/` or `tools/` was changed. What follows are notes; none of it is built.

| You need | It is in (under `docs/art/rigs/strait-and-south-shore-1/`) |
|---|---|
| Soundings, one dot in two metres; the landing window at four dots a metre | `ground/StraitWest_`, `StraitEast_`, `BellBank_`, `BurntPointShore_`, `BurntPointCove_HeightTex_plan.png` |
| Regions, lane, marks, bottom, depths, berths, doors | `ground/plan.json` |
| What each edge must meet | `ground/seams.json` |
| The new pictures and where each lies on its sheet | `bake/strait.json`, 312 pieces in 108 pictures |
| Where everything stands, floats or lies | `lists/placements.json`, 812 rows; the trees in `lists/forest-wall.json` |
| Every light, with colour and rhythm | `lists/lamps.json` |
| Ferries and ships, by day and hour | `lists/ferry.json`, `lists/ships.json` |
| Sounds you would expect | `lists/sounds.json` (none of the files exists) |
| The four signs at each open side | `lists/edges.json` |
| Memory, and what is missing in code | `lists/memory.json`, `lists/needs.json` |

## Settled, and the one thing that is not

The director's answers of 25 December 2026, passed on by the coordinator, and what was then taken by our own recommendation, are all in section 13 of the design page. For the build they mean:

1. **The gap behind East Point,** x 2860 to 3320, y -460 to 60, belongs to no region and stays shut: foul ground and a race. Three of our sides border on it. They have no signs, because the lane runs close by: rock in sight, and a race in the last 8 m (`turns: the ground` in `lists/edges.json`).
2. **Lane buoy 2** is a red cone at the side, not in the middle as the chart had it.
3. **The strait is 2,654 m.** `strait_m` in the Harbour Mouth's `day/hours.json` still says 2458; it is changed when that part is built, and every ferry hour after it moves with it. `lists/ferry.json` has the hours that follow. That file was not touched.
4. **New Scotland grows** along our east edge from y -652 to -92. `ground/seams.json` has the bed it must meet there, every two metres: `seam.ste_e_m652`, marked `will meet ours`. The bed there lies between 19 and 39 m, deepest near y -263: take the rows, not a slope. Until that part is drawn, the side turns a boat back like the open stretch north of it: `edge.strait_east_e_-652` in `lists/edges.json`, a row for the time being.
5. **East Point's cargo pier** may stand near (2711, 72), 12 m inside Strait West. The measures are our own, for East Point to use or to change with us: `keptFree` in `ground/plan.json` is the box to stay inside, x 2641 to 2781, y 60 to 95, bed about 10 m down, the pier's north side no farther north than y 75. Nothing of ours stands in it, and `checks/plan.cjs` watches the plan, the ships' ways and `lists/placements.json` for that.
6. **Not settled: Burnt Point Shore.** It waits for a Mi'kmaw reader. The seven questions are in section 10 of the design page. Everything else can go in without it. As long as it waits, Bell Bank's way south turns a boat back: `edge.bell_bank_s_1900`.

The Martin Islands have been drawn since, on a branch of their own. Their south edge, `seam.mis_strait` at commit 05d51f33 of 25 December 2026, meets our north edge to within 1.5 cm. Sheet 11 and `ground/seams.json` still compare that side with the world chart, 15 cm at most, and say so.

## What has to be built, smallest first version named

| What | Smallest version worth having | Size |
|---|---|---|
| Water regions for the two halves and the bank | two water plans the way South Water was made, from `ground/*_plan.png` and `plan.json`. The Harbour Mouth, East Point and New Scotland have no scene yet, so the first test joins only our two halves | small |
| A ground reader for the wider range | heights run -72 to 24: `height = -72 + 96 x code / 65535` | small |
| Grey granite, and a black tide line | a second colour ramp for Ledge, Shelf and Talus, chosen by region, and a dark band from 1.25 to 2.35 m over mean water | small |
| A mooring with a solid outline and a lamp | the light vessel; going aboard, mail and papers later | small |
| A bell and a whistle that sound with the sea | two fields on the buoy's data: a sound, and how far it is heard (460 m); struck every 6 to 12 s by the state of the sea | small |
| A horn that belongs to a place | a point, a blast, a time, a distance. Today's fog never gets thick enough to sound any horn: the line is 0.35 and the thickest fog leaves 0.65 | small |
| The signs at the edge | two edge storms, one inside the other: the outer has no push and says one line, the inner is today's storm | small |
| A voice on the radio | the speech bubble that exists, with a new kind and a crackle, shown at the dash | small |
| Fog as a place | the storm at the edge without its push and with a pale tint; next, a fog with an outline and a daily breath from seed and time | small |
| Hauling out on the slip | hold the button at its foot: she is set above high water, and back again. One set of data: foot, head, longest boat | small |
| Whales to photograph | two rows in the wildlife lists, what and where, and a rule that she goes down when a boat comes nearer than 9.5 m | small |
| A colony | one picture with two beats, swapped every 1.2 s; loose birds as the gulls today | small |
| A mast that shows with the tide | three pictures by the height of the water | small |
| Drift | weed and wood that move 15 m with the tide along a line: a sum of the tide, not saved | small |
| The landing as a painted place in a region of water | only the window of 280 x 240 m is painted; the rest is water and wall | middle |
| The forest wall | trees are one scene object each today. Smallest: the six pieces of 24 m, one object each; then a strip drawn in chunks, as the plant fields are | middle |
| Ships that sail through several regions | a passage: ship, way, speed, hour, days. Her place is a sum of day and second, so nothing is saved; each region draws her only while she is in it. She keeps her course, the player gives way | middle |
| Fog you steer in | the white and the sounds first, then the radar. Never a wall | middle |
| A light seen from beyond the picture's edge | a soft glow on the side it lies on, in time with its flash, by night or in fog | middle |

The keeper needs nothing new: he or she is a villager with a routine (door, wood, mending, lantern). Every light's rhythm is written so that the game's reader takes it as it is (`Fl`, `LFl`, groups, one colour).

## How it lies on the screen

- **The map is square, the picture is squashed.** Everything is placed at 32 px a metre both ways. A thing 10 m wide and 10 m deep covers 10 x 6.43 m of the map; heights add 0.766 m of map for every metre up. Land height does not lift the ground: a drop shows by its face and by nothing else.
- **A shore that faces north shows no face.** The wood stands south of the water and its tops reach over the ledge, 0.766 m of map for each metre of tree. So tall trees stand back from the rock. `lib/wall.cjs` keeps the rule, `lists/forest-wall.json` has the result.
- **Order:** ground, then what is marked `flat`, then all that stands, by `sortY` where one is given and by its y where none is, north first.
- **What floats** rides the tide: `floats` in the placements, z counted from the water. The bird rock, the wreck's mast and the ledges have true heights over mean sea level (`trueHeight`), so the water covers them by itself.
- **Layers.** `day`, `normal`, `height`, and over the day picture only what changes: `snow` or `winter`, `spring`, `autumn`. `night` is lit glass and lamp heads only, unlit by the scene, from dusk. No light is painted on the ground, and no shadow. Height is `R x 256 + G` in millimetres over -10 m.
- **The light vessel** has four headings and the sleeping ship three. They swing with wind and tide: take the nearest and change over while nobody looks. Her crew stands at `crewAt`, in pixels from her pivot; the cook, the mate and the rest are separate pictures. `front` is drawn after the crew: rails and boats that stand before them.
- **Buoys** have five pictures each: upright, leaning left and right, thrown by a sea, iced. Choose by current and sea, not by time.
- **The fog bank** is `fog_roof` tiles first, then `fog_billow` along the face from north to south, then `fog_streak` flat on the water before it. Solid pictures, nothing see-through.
- **Pictures, not promises.** The water, wakes, rain, spray, light pools and the veil inside the fog in the seventeen scenes are stand-ins for the game's own. What is new and yours is in `bake/`.

## An order that is whole at each step

1. **Strait West and Strait East as water,** with buoys, light vessel and bird rock. A crossing with something new every three minutes.
2. **The ferries,** then the ships' rounds and the waiting ground.
3. **The edges of the three water regions:** outer sign, radio, storm. Never on a marked way or the waiting ground.
4. **Bell Bank and its fog.**
5. **Burnt Point Shore,** the landing first, then the wall and the rest: only after the reader's answers, and only if they allow it.

## Memory

328.8 MB if every picture of every season and heading were open at once, unpacked and uncompressed, which is never needed; 9.7 MB on disk. One summer visit, with normals and heights: light vessel 9.7 MB, bird rock 19.4, the whole landing 23.0, the wall's trees 6.1, the fog bank 7.4, all buoys 1.8. **The sleeping ship is the dear one: 29.6 MB for one heading.** Load one heading at a time.

## Where the papers disagree, and what we took

1. The chart says boats at the edge are "never moved"; the storm in the code pushes. Here the storm stays and stands behind three signs, so that a careful player never meets the push.
2. `strait_m`, 2458 against 2654: settled, see above.
3. The chart puts one boat on this shore that the order for this work leaves out. It is left out.
4. The chart asks for new Loran stations; the chain that stands covers the strait.
5. The chart's current in the strait runs north and south; the game has one current, east and west, for the whole world.
6. The first scene's wind cannot pass Moderate, so no gale is possible at sea outside a storm wall. Scene 8 shows what a gale would look like.
7. The chart has 40 m under the East Water; East Point and the Harbour Mouth were drawn to its shallow bed, and ours meets theirs.

## What was checked, and what was not

`node checks/plan.cjs --prove` and `node checks/art.cjs --prove`, 20 and 17 checks; every check that can be spoiled was spoiled once on purpose, and noticed. Among them: depth under a tanker along the lane, the water kept free for East Point's pier, the bed New Scotland has to meet, every metre of every side being a door or an edge, room for two ferries, seams, lights, nothing standing on another thing, the doors' paths on dry ground, every boat afloat in her berth at the lowest tide, normals and heights under every pixel, and all pictures drawn a second time in fresh processes, byte for byte the same.

**Not checked:** anything in the game. No scene, no import, no frame rate, no test of the project was run. Whether the light falls right on the normals, whether the tide shader covers the ledges, how the fog looks moving, and how far a bell should carry have to be seen in the editor.
