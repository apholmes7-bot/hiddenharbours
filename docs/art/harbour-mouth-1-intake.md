# Harbour Mouth 1: intake

For the game side. Everything lies in `docs/art/rigs/harbour-mouth-1/`. Nothing under `Assets/` was touched and **no game test was run**: this was made in Node, with no editor.

## 1. Proposals to rule on first

| What | From | To |
|---|---|---|
| The region | not there | `region.harbour_mouth`, origin (1330, 279), 1900 x 438 m |
| The city's place | not in the frame | origin (1020, 858) |
| The East Water | (1520, -160) | (1520, -200). The scripted opening from St Peters to it needs a look |
| A second ferry | not there | hull id `island_ferry_2`, a new row beside `island_ferry` |
| Her draught in the game | 6.6 m by the fleet's rule | 2.5 m, as drawn. The bed is dug for either |

`ground/seams.json` holds the rows for `docs/architecture/world-frame.md` and, as a fallback, doors and arrivals in the form of `docs/design/region-seam-audit.md`.

## 2. The ground

| File | Size | Form |
|---|---|---|
| `HarbourMouthSeabed_HeightTex_plan.png` | 3800 x 876 | 16 bit grey, height = -13 + 25 x code / 65535, as at St Peters |
| `HarbourMouthSeabed_StillTex_plan.png` | 3800 x 876 | the same form; every code 0, there is no pond |
| `HarbourMouthSplatA.png` to `F.png` | 3800 x 876 | RGBA, one kind a channel, in the order of `TerrainSplatSurface.cs` |

Pixel (col, row) lies at x = -950 + (col + 0.5) / 2, y = 219 - (row + 0.5) / 2. About 89 MB uncompressed. Roads and the yard are not in the splats: `terminal/yard.cjs` has the yard as a rule, `plan.json` has the roads as lines.

The south-west corner cannot suit both neighbours (-6 and -4). The south wins; the west edge eases over y -219 to -209.

## 3. The ferry

- **Hull id `island_ferry`, unchanged.** Use `ferry/islandFerryIsoRig.js` and its walk file. The game builds her from the rig's faces; the pictures are proofs.
- **New state keys:** `ship` (`a`, `b`), `age` (`kept`, `light`, `tired`, `new`) and `season` (`none`, `winter`, `december`). The key `vehicles` still exists and draws nothing.
- **`ferry/lamps.json`:** one fitting of the boat lamp kit at every lamp point. Running lights are marked `going +y` or `going -y`: light only the set for the end that leads.
- **`festive` in the same file:** December's bulbs as points, by `docs/art/festive-lights.md`.
- **`ferry/loads.json`:** empty, half, full, in her own frame. Tractor and trailer are two pieces with `coupled` set.
- **Count her again:** 34 cars only if every one is a 4.5 m sedan. The mixed full load is 26 vehicles, one of them a tractor with a 53 ft trailer, 22.15 m at the coupling points with the sleeper cab.
- Triangles: 10,277 outside at most, 2,457 for the rooms. The second ship is about the same.

### Her sister

- **Hull id `island_ferry_2`, from the same rig file** with `ship: 'b'`, and her own walk file. Hull, decks, lanes, ramps, doors and room ids are the same faces, so either ship fits either berth with no new number. `loads.json` and `lamps.json` serve both.
- **Lifeboats** in place of raft drums. Hung out, they reach 8.2 m from her centre line, 0.7 m past her side, about 8 m over the water: clear above the dolphins. No collider is needed at sea level.
- **At night** light the faces marked `lit`. The first ship's row is even; the second's runs long, short, long, short, long, with round lights under it.
- **Name plates:** four on each ship, 3.2 x 0.62 m, blank. `ferry/plates.json` has the places and three proposed pairs. Names are data to choose, not paint. One plain web search found no ferry by any of the six; no ship register was searched.

## 4. The terminal

`terminal/terminal-kit.json` has every number, in the hinge frame: x inland, y north, z over mean water. Region point = (60, 130) + (x, y). For the far shore every y turns over.

| Piece | Pivot | Sorting line (hinge y) | Blocks |
|---|---|---|---|
| Linkspan, nine tides, two sides | hinge middle, mean water | -12 | rails both sides of the foot way, girders |
| Tower frames, counterweights | the same | -12 | legs, 0.4 m square |
| Fender wall | the same | 7 | boats |
| Catwalk | the same | 11 | rails |
| Dolphin | its middle, mean water | its y + 1.5 or - 1.5, whichever faces away from her | boats, 1.5 m round |
| Waiting room | middle of its footprint | 27 | 18 x 10 m, and a porch at each end, 1.9 x 2.4 m, its door in the south side |
| Booth | middle of its footprint | 0.45 | 3.2 x 2.2 m |
| Lane head | stop line at the lane's middle | the lane's south edge | the barrier when down |
| Poles, masts, small pieces | the foot | the foot | the foot |

- **Tide:** lip z = 1.055 + tide. The hinge pin slides, so the lip always ends 37.0 m out. Pictures 0 (high) to 8 (low) stand every 0.55 m; between them move the span's columns by whole pixels.
- **Pictures stop at -2.6 m,** under the lowest tide. The water covers the rest.
- **Snow on the span** is one picture a side at mean tide, slid the same way.
- **Lamps** are points with height, colour and reach. Nothing glows in the paint but the lit windows, which are pictures of their own.

**Look at this one.** The quay's ground lies at +3.4 but is drawn flat on the map. So the berth's pictures place the hinge on the ground, and all that floats there comes out 3.4 x 0.766 = 2.6 m lower on the map than it lies. `ferryDay.cjs` gives it as `picture_dy`, eased in over her last 61 m. Colliders and mooring points at the berth must take the same shift.

**The far shore** places the same pieces, side `S`, with her stern to the land (`rampStern` down). Its bow and stern never change over: she does not turn round.

## 5. The marks

`src/marks.cjs`, and the list in `plan.json`: each with place, kind, size and its winter stand-in (a spar for the unlit steel ones). New: the bell buoy, on the 2.4 m hull, and two range marks. Everything else is `nav-buoy-kit` as it is.

## 6. Her day

`day/ferryDay.cjs`. Real seconds, 1800 a day. It reads `src/lines.cjs`, `src/terminal.cjs` and `ferry/loads.json`. `ship` (`a` or `b`) and `hull` (the hull id) say which sister it is, both `null` while no ship is in the region; the first ship leaves on odd days. Every clock time comes from one small table, `day/hours.json`, still to be approved; set `leaves_far_shore` to 9.8 for a homecoming at 20:02. Her place is region metres; `heading` is where her +y end points; `leading` is the end that goes first.

## 7. Order of placing

0. North edge: 84 m of it, east of the city, faces nothing in the world plan and is closed on the game side by standing bad weather. No mark or mooring stands there.
1. Rule on section 1, then the region, its ground and its seams.
2. Marks and ways: they work without the terminal.
3. Quay, span, dolphins, wall, catwalk, then the ferry lying still.
4. Yard, waiting room, booth, lane heads, lamps.
5. Her day.
6. Shore houses, landing, bight. Winter and December last.

## 8. Reused, stand-ins, left to do

| | |
|---|---|
| Reused as they are | buoy kit, boat lamps, vehicles, trailer, people (rig 13), trees 7, plants land and shore, Cumberland's houses, cargo ship, coastal packet, dory, lobster boats |
| Stand-ins | ground and cliffs (today's, behind a switch), the bus, snow on the houses, the hay |
| Left to do | rooms for the waiting room and shore houses, a bus, a bench of sounds, fog and gale days, anything at sea that others draw (shells, birds, seals, whales, fish) |

New pictures come to about 37 MB uncompressed, the span's nine tides for two sides being 23 of them.
