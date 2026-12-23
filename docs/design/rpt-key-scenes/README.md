# Rice Point key scenes: inventory, plan and records

Step 1 of the Rice Point art: what Rice Point holds today, the key scenes proposed for it, and one
key-scene record per scene with every row **unplaced**. No picture is drawn in this step. Nothing
here was opened or run in Unity: the records were written by a Node script and checked only by that
script (see "How the records are made").

Files:

| file | what |
|------|------|
| `rpt-key-scenes.json` | the plan: every scene and every row (the source the records are written from) |
| `write-records.cjs` | writes the records from the plan; `--check` says whether any file would change |
| `rpt-key-scenes-map.png` | the map sketch: the region and the harbour, scene boxes, rows coloured by group |
| `Assets/_Project/Data/KeyScenes/KeyScene_rpt_*.asset` | the seven KeySceneDef records, `Placed: 0` |
| `Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/<guid>.json` | one identity registration per record |

![Rice Point key scenes](rpt-key-scenes-map.png)

## 1. Inventory: what Rice Point holds

### Finished (in the repository and working)

| what | where |
|------|-------|
| Region, tide 0 +/- 2.2 (the same as Nine Mile Creek) | `Data/Regions/RicePoint.asset` |
| Ground package: coast, roads and lanes as data, lots, the wharf frame, growth stages, the package's key scenes | `Data/Terrain/RicePointGround/plan.json` |
| Height raster, dredged to -7 at the face by the harbour works | `Data/Terrain/RicePointGround/` (+ `harbour-works.json`, `GroundFileIntake.RicePointWorks.cs`) |
| Seabed, surface rules, starter substrate paint, bathymetry | `RicePointSeabed.asset`, `surface-rules.json`, `GroundFileIntake.RicePointPaint.cs`, `Art/Terrain/Bathymetry/RicePoint.hhbathymetry` |
| Scene: ground, doors, the wreck, dev core, camera | `Scenes/RicePoint.unity` |
| Doors, including the Nine Mile Creek seam | `RicePointPlan.asset`, `RicePointDoors.cs`, `NineMileCreekRicePointDoors.cs` |
| The beached stern trawler, its NPC and dialogue | `Data/Wrecks/RicePointSternTrawler.asset`, `Data/NPCs/RicePointWreck.asset` |
| Trawler berths at the face and outside | `Data/Berths/RicePointTrawlerFace.asset`, `RicePointTrawlerOutside.asset` |
| The day trawler at the face | `Data/Trawlers/RicePointFaceTrawlDay.asset` |
| Fish store at the wharf and the truck run to the plant | `Data/FishSupplyChain/rice_point_wharf.asset`, `rice_point_to_plant_run.asset`, `rice_point_to_plant_cargo.asset` |
| Lobster season | `Data/FishingSeasons/LobsterRicePoint.asset` |
| The point house as a home for sale (names `structure.rpt_point_house`) | `Data/Homes/RicePointPointHouse.asset` |
| Tests: region, ground, crib faces, berth, wreck, doors, plates | `Assets/Tests/EditMode/RicePoint*`, `Assets/Tests/PlayMode/RicePoint*` |

### Stand-in (something is there, but not the real thing)

| what | today | the real thing |
|------|-------|----------------|
| The wharf (approach and head cribs) | crib faces graded into the height raster only | its deck, crib faces and fender run, drawn in group A as tiles along the face (`docs/art/rigs/rice-point-kit`) |
| The wreck's paint | `Paint` is empty, so the hull shows its plain scheme | a wrecked scheme exists already: `SternTrawlerIso_Wrecked.asset` (open question 7) |
| The ground | starter substrate paint, no road surfaces, no faces, no scatter | RPT road and coast-face steps |

### Missing (nothing drawn or placed)

- Every building: the old store, the head shed, the ice house, the net loft, the weigh shed, the
  truck dock and time clock booth, six houses (strand, cove, brook, marsh cottage, wharf house, point
  house).
- Every standing piece on the wharf and yard: bollards, ladders, lamps, the crane, totes, fuel pump,
  standpipe, net racks. Most exist in shared kits and need only placing (table in section 4).
- Fender runs for the face (the NMC string fits; open question 4).
- Shore pieces: rocks on the ledges, marsh plants, driftwood, the wreck's litter.
- Bank and cliff faces along the point and the road surfaces (RPT coast-face and road steps).
- Key-scene records: **added by this step**.
- A words table for Rice Point signs (none exists; NMC's records leave Words empty for the words lane).

## 2. The key scenes

Seven scenes. Where the ground package already named a scene, its id and box are kept.

| # | id | name | box (x0, x1, y0, y1) | rows | what it shows | groups |
|---|----|------|----------------------|------|---------------|--------|
| 1 | `keyscene.rpt_wharf` | the trawler wharf | -100, -36, -134, -72 | 35 | the head and approach, the day trawler at the face, the ice house and chute, the gear store, bollards, ladders, lamps, crane, totes, fuel pump | A, ref |
| 2 | `keyscene.rpt_harbour_works` | the harbour works | -142, -88, -100, -50 | 12 | the harbour office (the old store reopened), the net loft and net yard, the weigh shed | A, ref |
| 3 | `keyscene.rpt_fish_landing` | the fish landing | -128, -86, -96, -52 | 10 | the truck dock, the dually backed to it, the forklift, pallets, the time clock booth | B, ref |
| 4 | `keyscene.rpt_beached_trawler` | the beached trawler | -150, -95, -140, -108 | 12 | the wreck (already placed by its Def) and what has come off it: plate, warp, a lifebuoy, rope, floats | C, ref, owned |
| 5 | `keyscene.rpt_cove_marsh` | the cove head | -60, 30, -60, 15 | 13 | the salt marsh: cordgrass low, salt hay on the platform, black rush on the upper edge, cattail by the brook | ref |
| 6 | `keyscene.rpt_road_in` | the road in | -100, 310, -70, 50 | 14 | the five houses along Route 91 with mailboxes and yards | D, ref |
| 7 | `keyscene.rpt_point_ledges` | the point at spring low | -215, -95, -165, -60 | 17 | the point house, the day beacon at the tip, the bench on the bank top, the ledges bared with weed round their pools | E, ref |

Package scenes not carried as records: `keyscene.rpt_strand_crossing` (the strand house is in "the
road in"), `keyscene.rpt_gut` (water and the trawler's run, not art pieces) and
`keyscene.rpt_back_shore` (the camp and dune, with the farm, are left for later). Open question 9.

Groups: **A** wharf and harbour works, **B** landing and trucks, **C** the shore, **D** the road and
houses, **E** the point. `ref` rows use a piece that already exists; `owned` rows are another lane's
(the wreck, the trawler) and are shown only so the scene reads whole.

## 3. How the records are made

```
node docs/design/rpt-key-scenes/write-records.cjs           # write
node docs/design/rpt-key-scenes/write-records.cjs --check   # exits 1 if any file would change
```

Node 18 or later, built-ins only. The script reads the plan, the package's wharf frame and the
committed height raster, then writes each record in the same field order as the Nine Mile Creek
records. Rules it enforces (each one stops the run):

- ids are `type.rpt_snake_case`, scene ids `keyscene.rpt_*`, every id unique across the scenes;
- kinds are KeySceneDef's kinds plus `vehicle`, as the NMC records use it;
- every row stands inside the region; a mount row names a host row, and only a mount row does.

Heights are read, never typed: a ground row's Z comes off the height raster at its place; a deck row's
off the wharf deck (+3.4 on the head, the approach ramping from the yard's +4.0); a mount row's from
the anchor height in the plan. The one exception is a pool's rim (group E): its row stands at the
middle of a pool cut below the rim, so it gives the rim height the ground plan measured (`z`), and
`rpt.groundZ` still records the raster's height there. Every record is written with `Placed: 0`, `PlacementIds: []`,
`HasFoot: 0`, `HasSortY: 0`: the foot, sort line, collider and placement come with each group's bake
manifest and the named placement step. Each row also carries `rpt.uv` (its wharf-frame place),
`rpt.sizeM`, `rpt.note`, `rpt.reference` (where an existing piece is), `rpt.group` and
`rpt.groundZ` in its Options. Every building and piece drawn for Rice Point stands square to the
grid, its front to the south (`Dir` 4), as the Nine Mile Creek buildings do: the owner's ruling of
12-05. Two follow the wharf since 12-23, set in its corners so a truck can turn between them: the gear store and the ice house, with its chute (`rpt.rotDeg` -27.9). Otherwise only the wharf deck, the crib faces and the fender run follow the wharf's 28 degree face, as
tiling pieces drawn along it. Each of those is a run row: `run` in the plan names the frame axis it
runs on, its two ends, its tile count and, for a face, which way it looks (`E` out along u, `S` along
-v); the row stands at the run's middle and turns its piece with `rpt.rotDeg` (counterclockwise
degrees: -27.9 along u, 62.1 along v). The writer works out each tile's place and deck height and,
for a face, the bed at the tile's two ends (the seabed 0.75 m out, in 0.2 m steps, never deeper than
0.4 m under the spring low), and writes them into the record as `rpt.run` and `rpt.tiles`, with the
region's neap and spring high water for the face's bands.

A record's `.meta` and identity file are written once, with a fresh GUID, and never rewritten.
Sign words stay in the plan (`sign`) and in each piece's sidecar, never in a record: a record's boards
carry words-table ids, and St Peters' tests forbid sign text in the key-scene folder.

## 4. What already exists and is referenced, not redrawn

| piece | rows | where it is |
|-------|------|-------------|
| wharf ladder | `ladder.rpt_*` | now this kit's `faceLadder`, after `prop.wharf_ladder_nmc`: drawn for a +3.4 deck and the 0 +/- 2.2 tide |
| lamp pole | `prop.rpt_wharf_lamp_*`, `prop.rpt_landing_lamp` | now this kit's `wharfLamp`, after the fuel stop's `lampPole` |
| totes, fish boxes, trawl doors, net pile, net racks, net reel, pallets, scale, wood stack, bench | many | `Art/Sprites/Wharf/Decor` (kit `wharfDecor`) |
| diesel pump | `prop.rpt_fuel_bowser` | now this kit's `dieselPump`, after `pump_sSingle_diesel`; moved 0.95 m toward the face, out from behind the lamp pole |
| standpipe | `prop.rpt_water_standpipe` | `Art/Sprites/Utility` |
| dually truck | `vehicle.rpt_landing_dually` | `vehicleIsoRig.js` (mesh rig; no sprite yet: Group B bakes it) |
| forklift | `vehicle.rpt_landing_forklift` | the shipyard rig (rig only: Group B bakes it) |
| rocks | `rock.rpt_*` | `Art/Sprites/Shore/RockPx` (kit `pxRockIso3`) |
| marsh plants | `plant.rpt_marsh_*` | `Art/Sprites/Shore/Plants` (shore plant rig) |
| driftwood, rope, floats, trap lath | `prop.rpt_*_driftwood` and others | shore finds (kit `shoreFinds`) |
| gulls | `gull.rpt_*` | seagull kit, `perch` |
| mailbox, picket fence, clothesline, vegetable rows | road-in and point rows | NMC north creek and shore lane props, yard kit |
| bench on the point | `prop.rpt_point_bench` | `nmc-set-pieces-kit`, `bench` |
| the wreck | `wreck.rpt_stern_trawler` | `Data/Wrecks/RicePointSternTrawler.asset` (already in the scene) |

## 5. What is to be drawn, by group

Sizes are metres: width across the front, depth front to back, height to the top. The foot, sort
line and walk outline of each piece are fixed in its group's bake manifest and sidecar, the way the
NMC shore kit does it.

| group | piece | rows | size | note |
|-------|-------|------|------|------|
| A | bollard | 7 | 0.4 x 0.4 x 0.7 | timber, iron-capped |
| A | gearStore | `shed.rpt_head_shed` | 6 x 5 x 4.6 | word sign, two gooseneck lamps, marine windows |
| A | iceHouse | `structure.rpt_ice_house` | 7 x 7 x 8.1 | flake-ice plant over a bin; word sign |
| A | iceChute | `prop.rpt_ice_chute` | 6.8 x 0.6 x 2.0 | mounted on the ice house's east wall, 4.5 m over the deck, reaching 6.5 m out over the berth |
| A | harbourOffice | `shed.rpt_store` | 12 x 8 x 7.2 | the old store reopened; word sign over the door on its south front |
| A | netLoft | `structure.rpt_net_loft` | 8 x 14 x 8.5 | two storeys, loading door and beam |
| A | weighShed | `structure.rpt_weigh_shed` | 3.6 x 4.4 x 4.3 | over the platform scale; board WEIGH SCALE |
| A | derrick | `prop.rpt_head_derrick` | 10.8 x 7.35 x 7.2 | a 1970s steel stiff-leg derrick, red oxide, set back 3.6 m on 12-23 so vehicles can pass, its boom out over the berth |
| A | deck (tiles) | `crib.rpt_head`, `crib.rpt_approach` | 17 tiles of 2.24 m each | the head's deck (12 m wide, +3.4) and the approach deck (8 m wide, +4.0 to +3.4), planks laid across |
| A | cribFace (tiles) | `crib.rpt_face`, `crib.rpt_end`, `crib.rpt_approach_side` | 17, 5 and 17 tiles | cap log over the stacked logs, banded by tide: crib, barnacle, rockweed; down to the bed |
| A | fender | `fender.rpt_face` | 0.34 x 0.32 x 6.2, 8 of them | a creosoted pile on every second joint of the face, clear of both ladders |
| A | wireReel | 2 | 1.4 x 1.1 x 1.4 | trawl warp on a timber drum |
| B | truckDock | `structure.rpt_truck_dock` | 6 x 5 x 1.2 | loading platform at truck-bed height, square; the truck backs to its north edge |
| B | timeClockShed | `structure.rpt_time_clock` | 1.8 x 1.5 x 2.6 | the crew's punch clock; door and window on its south front |
| ref | dually, forklift | 2 | - | reused, not drawn (12-05): the dually is the runtime vehicle; no landing-sized forklift exists yet |
| C | rustedPlate | `prop.rpt_wreck_plate_1`, `prop.rpt_wreck_plate_2` | 1.6 x 1 x 0.1 | torn hull plate, outer face up: dull red bottom paint in patches, rust over the rest; two shapes (`variant 1`, `variant 2`) |
| C | wireCable | `prop.rpt_wreck_cable` | 2.7 x 1.2 x 0.1 | a loop of rusted trawl warp diving in and out of the sand |
| C | lifebuoy | `prop.rpt_wreck_lifebuoy` | 0.75 x 0.75 x 0.12 | faded orange, four bands of worn tape, no rope, no letters |
| D | strandHouse | `structure.rpt_strand_house` | 12 x 8 x 7.5 | storey-and-a-half Cape, white shingles, two dormers, a glassed porch to the south |
| D | coveHouse | `structure.rpt_cove_house` | 9 x 7 x 5.1 | small blue clapboard bungalow, a railed deck over the cove, a stovepipe |
| D | brookHouse | `structure.rpt_brook_house` | 7 x 10 x 7.5 | storey-and-a-half, grey shingles, its gable end and door to the south |
| D | marshCottage | `structure.rpt_marsh_cottage` | 8 x 6 x 6 | fisherman's cottage, red ochre shingles, a dormer over the door |
| D | wharfHouse | `structure.rpt_wharf_house` | 7 x 8 x 8.5 | two storeys, pale yellow clapboard, its gable end and door to the south; boarded up today, with its lived-in picture kept for stage 2 (the bunkhouse) |
| E | pointHouse | `structure.rpt_point_house` | 10 x 8 x 7.5 | storey-and-a-half, white clapboard, red trim, a centre gable over the door; a residence with a kitchen and a bathroom; for sale, empty until bought |
| E | dayMark | `aid.rpt_point_day_mark` | 1.5 x 1.55 x 5 | a port-hand day beacon at the point's tip: a green square board with a white border on a braced post |
| E | poolRim | `prop.rpt_pool_rim_1` to `_5` | 4.3 to 6.2 m across, flat | rockweed and barnacles round each ledge pool, drawn to its outline; shown while the tide is below its rim |

The look rules hold for every piece: no outlines, 32 px a metre at scale 1, flat stepped tones,
three-quarter top-down like the NMC buildings, signs with readable words on the building lit by
gooseneck lamps, a night picture for every building with windows (lit panes in two or three warm
steps), marine windows without a cross frame, every residence with a kitchen and a bathroom.
Every building stands square to the grid and shows its roof and its south front; its door and its
word board are on that front. The night picture is window glass only: lamps are lit by the game from
each sidecar's lamp list. Undecided names stay blank boards.

## 6. The owner's rulings of 12-05

From the coordinator's answers file (`docs/handoffs/art-session-answers-2026-12-05.md`, branch
`docs/art-session-answers`):

- Every building stands square to the grid, one front and the roof, like Nine Mile Creek (but for the gear store and the ice house, turned with the wharf on 12-23). Only the
  wharf deck, the crib face and the fender run follow the 28 degree face, as tiling pieces drawn along
  it. Signs go on the front that faces the camera. Night picture: window glass only. One sort line per
  building.
- The ice house's place, 5 m further south with the crane moved, is accepted.
- A working wharf today: yes (question 1). The wreck gets rust and damaged paint (question 7). A day
  mark on the point: yes (question 11). Ledge pools: yes (question 10). Trucks: reuse the existing ones
  (question 14). Crane: a 1970s derrick (question 13).

Round 2 (same file, "Round 2 answers"): start groups B to E now, one draft each; draw the wharf
deck, crib face and fender run here in group A, as tiling pieces along the 28 degree face; keep the
dot fix in the kit; the trade words stand (HARBOUR OFFICE, ICE, GEAR STORE, NET LOFT, WEIGH SCALE);
the derrick 5 m further south and the office moved 3.4 m are accepted; do not use the trap-yard pad.

What changed in the plan for them: the group A rows face 4 and carry no turn; the derrick is a group A
row drawn by the Rice Point kit; the ice chute's place is the ice house's chute anchor, 3.5 m east of
its centre; the gear store moved 0.75 m, the harbour office 3.4 m and the weigh shed 3.2 m along the
wharf frame to keep their squared footprints on the head and the yard (the office still 1 m off the
turning circle), and the derrick 5 m south along the face to clear the ice house's front. The office
bench, the landing forklift and the platform scale moved with them. For round 2 the two crib rows
became the deck's run rows (`crib.rpt_head`, `crib.rpt_approach`, now drawn by the Rice Point kit),
and four run rows were added: `crib.rpt_face`, `crib.rpt_end`, `crib.rpt_approach_side` and
`fender.rpt_face`. For group B the landing was re-laid square on the yard: the truck dock is 6 x 5 m
(6 x 7 did not fit square beside the turning circle and the office) and moved 2.7 m; the dually backs
to its north edge facing north; the booth moved 0.6 m; the forklift, pallets and totes moved off the
dock; both vehicle rows became references. For group C the second plate's row lost its turn (dir 2)
and became a second shape (`variant 2`), so both plates face south; the warp row's size became the
loop as drawn (2.7 x 1.2 x 0.1, inside the 3 x 1.5 x 0.2 first planned). For group D the brook house and
the wharf house were turned to their lots' footprints, square to the grid: 7 x 10 and 7 x 8, dir 4,
each with its gable end and door to the south (they faced west and east); the cove house's height
became 5.1 m (its stovepipe). For group E the day beacon (`aid.rpt_point_day_mark`, on the bank top at the
point's tip) and five pool rims (`prop.rpt_pool_rim_1` to `_5`, one at each pool of the ground plan's
`water.pools`, each carrying its pool's outline and standing at its rim) were added. The questions below that the
rulings do not answer are still open.

## 6b. The second pass

60 rows were added, each with the option `rpt.pass` = 2 and each unplaced: 18 on the wharf, 16 at the works, 5 at the landing, 7 round the wreck, 12 on the
road in, 2 on the point. Twenty-eight first-pass rows then changed their kit and piece, not their place (until the director's changes of 12-23: see the intake note, section 2): the net racks, office bench, net piles, net reel, tote stacks, trawl doors, fish crates, pallets, wood stacks, the scale, the four ladders, the four lamp poles and the diesel pump, which are now drawn here. No other first-pass row changed. `clear.cjs` checks that no new piece stands in a road, a drive, a door, the forklift's lane, a ladder's
head, the turning circle, the berth's edge or on the trap yard pad; `maps.cjs` draws `maps/`, one plan a scene with its list. The deck runs' tiles now take one of four
pictures each (the kit's table, not the record).

## 7. Open questions

Answer by number. Group A carries on while these are read; the other groups wait on the ones that
touch them.

1. **Today's wharf.** (Answered 12-05: a working wharf today.) The ground package's stage 0 has the wharf unused: the store boarded, the power
   dead, the head shed half roofless, two bollards rotted. The 2026-11-12 ruling has trawlers working
   the face today, with a day trip and a truck run to the NMC plant. This plan draws a working wharf
   today. Confirm. Is the package's "as found" look retired, or kept as an older board?
2. **Where the works stand.** (Answered 12-05 in part: do not use the trap-yard pad.) The yard is 24 x 30 m around an 18 m turning circle, too small for the
   works. Proposed: the ice house on the head (u 22..29, v -10..-3, its chute over the trawler's berth and clear of the gear store's sign), the truck dock and landing on the yard's west
   side, the weigh shed by the approach root, the net loft on the shed pad. The shed pad is the
   package's stage-3 cold store site, and the trap yard is its stage-2 bait shed site. Keep those free
   for growth, or use them now?
3. **Sign words.** (Answered 12-05: the trade words stand.) Proposed: HARBOUR OFFICE, ICE, GEAR STORE, NET LOFT, WEIGH SCALE (trade words, not names; at one art pixel a letter they now fit, the weigh shed's on its square front), baked into the
   picture. Should any board carry a name (a co-op, a buyer, the place)? Should a Rice Point words
   table be made, as St Peters has?
4. **Fenders.** (Answered 12-05: drawn here, as a run along the face.) The NMC fender string fits Rice Point's deck (+3.4) and tide exactly. But a fender run
   (`WharfFenderRunDef`) describes only a face lying east-west (one lip y, a list of x), and Rice
   Point's face runs 28 degrees off the grid. Who extends the fender run, or should a Rice Point
   string be drawn at the face's angle?
5. **The cribs.** (Answered 12-05: drawn here, as tiles along the face.) The shared crib kit makes whole modules, and NMC's were baked by the water-side
   step. Bake Rice Point's approach and head in Group A, or leave them to a water-side step?
6. **Off-grid pieces.** Pieces drawn here are square to the wharf frame. Referenced eight-facing
   pieces (ladders, crane, pump) can only take the nearest facing, about 17 degrees off the face. Is
   that acceptable, or should those be redrawn at the frame angle?
7. **The wreck's paint.** (Answered 12-05: rust and damaged paint, by the wreck lane.) `SternTrawlerIso_Wrecked.asset` exists, but the WreckDef's Paint is empty and
   the design note says the rig has no paint axis. Should the wreck lane set it?
8. **The wharf house.** (Answered 12-05, round 3: follow the ground plan; drawn.) Today's picture is
   boarded up, boards over the windows and no night glass; the lived-in picture is kept as the
   package's stage 2, the crew's bunkhouse, under its own name (`RptRoad_wharfHouse_bunkhouse`).
   Is it lived in today, or the crew bunkhouse (the package's stage 2)?
9. **Scenes not carried.** The strand crossing, the gut, the back shore with its camp, and the farm
   are not in this plan. Should any of them be added?
10. **The ledge pools.** (Answered 12-05: yes. Drawn in group E as weed and barnacle rims round the ground plan's five pools.) They lie about 130 m from the cove marsh, so they are in the point scene,
    not the package's cove scene. Acceptable?
11. **A mark on the point.** (Answered 12-05: a day mark, yes. Drawn in group E: a port-hand day beacon.) Neither the package nor the design note puts a light or day mark on the
    point, so none is planned. Should there be one?
12. **Lamps at night.** The referenced lamp pole has no night picture; the lighting code lights the
    ground around it. Should its lit head get a night overlay?
13. **The crane's period.** (Answered 12-05: a 1970s derrick, drawn.) Is the NMC wharf crane right for a 1980s-90s wharf, or should a
    stiff-leg derrick be drawn?
14. **Trucks.** (Answered 12-05: reuse the existing ones.) The dually and the forklift have no sprites yet; Group B bakes them. A 53-foot reefer
    cannot turn in the 18 m circle, so none is planned. Acceptable?

## 8. Not run

No Unity editor, GPU or C# compiler was available. No test was run, in EditMode or PlayMode. The
records have not been imported. What was checked: the writer's own rules (a run row stands at its
run's middle, on a frame axis, with a whole number of tiles), and a second run of the writer that
changed no file.
