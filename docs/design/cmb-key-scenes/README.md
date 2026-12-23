# Cumberland key scenes: inventory and plan (art step 1)

This is the first step of Cumberland's gameplay art: what Cumberland holds today, the key scenes its ground
offers, and one key-scene record for each, every row unplaced. Documents and data only. No picture, scene,
save code or test gate is changed. Pillars: P3 (a living coast, the well-off shore beside the working one) and
P1 (the marina's docks are where the tide is read).

Nothing here was run in the game. There is no Unity in the box this was written in. The records were written
by a script and read back by the repo's own record reader (`docs/art/rigs/nmc-shore-kit/lib/keyScene.cjs`).
The new EditMode test has not been compiled or run.

## 1. What Cumberland holds today

Searched for `cumberland`, `Cumberland`, `cmb` and `region.cumberland` across `Assets/`, `docs/`, `backlog/`
and `ProjectSettings/`, including `Data/Golf` and `Data/Homes`. Classes: **F** finished art drawn for
Cumberland; **S** stand-in (greybox, flat boxes, borrowed art); **D** data or code with no picture of its own;
**M** promised by the plan or the design note but missing.

**No picture has been drawn for Cumberland.** Every visible thing in its scene is either shared art (the player,
the dory, eight golfers on other characters' bodies, the sea tile) or ground painted from the plan.

| Thing | Where | Class |
|---|---|---|
| Region record, 760 × 560 m, tide 2.2 | `Data/Regions/Cumberland.asset` | D |
| Ground: height and still-water rasters, six splat maps, surface rules, the plan | `Data/Terrain/CumberlandGround/` | D |
| Bathymetry pointer | `Art/Terrain/Bathymetry/Cumberland.hhbathymetry` | D |
| Scene: terrain, sea, closed edges, three one-way doors, a dev core | `Scenes/Cumberland.unity` (54 objects, 17 sprite renderers) | S |
| The player, rod, dory and oars in that scene | shared `Characters/Iso/Fisher_*`, `Boats/DoryIso.png` | S |
| Eight golfers (the club's visitors), their routines, dialogue, recoloured bodies | `HeronView*` builders, `Data/NPCs`, `Data/Routines` | D, S art |
| Course stations and lanes: tees, greens, a hidden clubhouse door | `CumberlandCourse.cs`, `CumberlandRoutines.cs` | D |
| Golf holes 1 to 4 for a logic-only minigame | `Data/Golf/CumberlandHole01-04.asset` | D |
| Two homes for sale: route house 1 (a bungalow), house 4 (a two-storey) | `Data/Homes/CumberlandRouteBungalow.asset`, `CumberlandTwoStorey.asset` | D (no building) |
| Lobster season, seven fish that list the region | `Data/FishingSeasons/LobsterCumberland.asset`, `Data/Fish/*` | D |
| Builder, ground intake and paint | `CumberlandBuilder.cs`, `GroundFileIntake.Cumberland*.cs` | D |
| Tests | `Cumberland*Tests.cs`, `GolfContentTests`, `HeronViewGolfPlayTests` | D |
| 27 buildings: store, hall, church, five village houses, two route houses, two farmhouses, two barns, the lodge, four cottages, the marina office and shed, the float bar and stage, the clubhouse | `plan.json` lots | M |
| The marina: bulkhead face, main pier, T-head, east pier, ten fingers, the bar float, gangways, fuel, pedestals, lamps, the jetty deck, the breakwater stone, the launch ramp, the hard | `plan.json` marina, grading | M |
| Roads, lanes, 17 drives, 7 paths, the cart path and its brook bridge, hedges, woods | `plan.json` (CMB2's) | M |
| Course furniture: flags, tee markers, ball washers, benches, signs, bunker lips, the cart shed, carts | nowhere | M |
| Beach furniture, coast faces, the point's rocks | nowhere | M |
| Key-scene records | none before this change | M |

The ground plan carries a working name for the golf club in code and docs (the routines' builders). It is not an
owner-given name, so no board in these records carries it (see Q1).

## 2. The ground, read for art

From `plan.json` (pass C), the 16-bit height raster and `surface-rules.json`:

- **Frame and tide.** 760 × 560 m centred on (0, 0); its south edge is Nine Mile Creek's north edge. Tide mean 0,
  spring range −2.2 to +2.2. The plateau sits at +6.
- **The marina** stands in the marina point's lee: a basin dredged to −6, a rubble breakwater (crest +3.6) curving
  85 m west from the point, a short rubble jetty (crest +3.4 to +3.0) on its west side, the mouth facing south-west.
  The apron is filled level at **+3.4** behind a bulkhead along y −126 from x 182 to 286.
- **The only vertical step in the ground is the bulkhead**: +3.4 to −6, 9.4 m. Everything else is a slope. The north
  beach's bank is a grassed 1 in 3; the marina point's bank is about 3 m at 1 in 1 to 1 in 1.7; the basin's and the
  breakwater's sides are underwater 1 in 1.5. A "rough and vertical" face elsewhere needs a ground change (Q6).
- **Floats ride the tide 0.5 m over it**, so their decks move from −1.7 to +2.7. From the +3.4 apron that is a drop
  of up to 5.1 m, which takes a gangway of about 16 m (Q3).
- **The resort** stands on the plateau above the marina: a 64 × 22 m lodge lot facing south over a front lawn to the
  bank's brow, a west lawn falling to the resort beach, four cottage lots east along a lane.
- **The course** is mown ground north of the road: holes 1 to 4 in the frame, the 5th tee and the 18th green at its
  east edge, nine painted bunkers, the brook running south through it from the brook pond, two course ponds. The
  cart path crosses the brook once, at (45.6, 133.3); hole 1's line crosses it at (44, 106). The ground paint already
  carries the fairway stripes, the green collars and the rough, so **no rough or fairway edge pieces are needed**.
- **The north beach** is narrow: the bank top at +6 near x 38 to 44, the sand between +3.4 and +2.2 only 4 to 6 m
  wide at x 50 to 54, then the low-tide flat to the seam.
- **The village** strings along the road to Rocky Point east of the fork: five 10 × 8 m house lots, a hall and a
  church. Two more house lots face Route 91 south of the fork. Two farms lie west of Route 91.

## 3. The key scenes

![Cumberland, the scene boxes and every row](map-sketch.png)

`map-sketch.png`: the ground at 2 px a metre, north up, each scene's box and every row as a dot.

| # | Record | Box [x0, x1, y0, y1] | What it holds | Rows | Art groups |
|---|---|---|---|---:|---|
| 1 | `keyscene.cmb_marina` | 160, 300, −192, −104 | the bulkhead face, the main pier, gangways, T-head, east pier, ten fingers, the bar float with its bar and stage, the fuel section, pedestals, dock boxes, carts, life rings, lamps, gates, breakwater stone, jetty deck and flanks, a NO WAKE sign, the launch ramp, the point's ledges and bank | 112 | A (D for the point) |
| 2 | `keyscene.cmb_marina_ashore` | 180, 290, −126, −100 | the office and chandlery, the washroom block, the boat shed, their signs, cradles and stands on the hard, the travel lift as a later variant, car park lamps, parked cars, tables, benches, flagpole, waste | 30 | A (E for cars) |
| 3 | `keyscene.cmb_resort` | 124, 345, −126, −10 | the lodge, its dining front, four cottages, terrace tables, umbrellas, loungers, planters, benches, croquet, the boardwalk to the beach, the steps to the marina, path lamps, the gate sign | 59 | B |
| 4 | `keyscene.cmb_clubhouse` | 190, 306, 0, 143 | the clubhouse, its pro shop and name boards, the gate sign, the cart shed, six carts, the bag rack, the 1st tee's kit, the 18th flag, bunkers 8 and 9, drive lamps | 21 | C |
| 5 | `keyscene.cmb_course` | −150, 380, 34, 280 | tees 2 to 5 with their markers, washers, benches and boards, flags 1 to 4, bunkers 1 to 7, the cart path bridge and a footbridge on hole 1, two pond benches | 31 | C |
| 6 | `keyscene.cmb_north_beach` | 20, 110, −280, −180 | the canteen and its sign, two change huts, the stairs down the bank, the lifeguard chair, umbrellas and towels, snow fence on the crest, the swimming line | 29 | D |
| 7 | `keyscene.cmb_village` | −196, 36, −128, 2 | five houses, five garages, mailboxes, front fences and walls, parked cars, street lamps, the road in pieces; the hall and the church | 33 | E (hall and church: none) |
| 8 | `keyscene.cmb_fork` | −236, −156, −155, −85 | the Y, the store and its pumps, the direction board, a stop sign, lamps, the south farm's mailbox, gate and lane | 11 | E (store: none) |
| 9 | `keyscene.cmb_route_91` | −236, −150, −280, −155 | the two route houses, their garages and mailboxes, the hedges along Route 91, the road | 9 | E |

**Against the handoff's list.** The marina and its buildings are two scenes, as asked, split at the bulkhead: the
water side is CMB1's and CMB4's, the apron CMB3's. The resort, the north beach and the fork are as asked. The course
is two scenes, because its furniture spreads over 530 m: the clubhouse with the 1st tee and the 18th green (the plan's
own `keyscene.cmb_clubhouse`), and the holes. The houses are two scenes because the ground puts them in two places:
five in the village and two on Route 91, 120 m apart.

**Against the plan's own list of six.** `cmb_marina`, `cmb_clubhouse`, `cmb_fork` and `cmb_north_beach` keep the
plan's ids. The plan's "resort from the water" is a view, not a place; `cmb_resort` holds the place. The plan's
`cmb_route_91_town_end` stands on both regions' ground at the door to Nine Mile Creek, which is not this lane's;
`cmb_route_91` holds Cumberland's side only, and its box stops at the seam. The north beach's box is likewise
clipped at the seam.

## 4. The records

`Assets/_Project/Data/KeyScenes/KeyScene_cmb_<name>.asset`, one per scene, `RegionId: region.cumberland`,
`Placed: 0`, no `PlacementIds`. Each record's identity is registered in
`Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/<guid>.json`. They are written by
`tools/cmb_key_scenes.py` from the plan and its height raster:

    python3 docs/design/cmb-key-scenes/tools/cmb_key_scenes.py           # write
    python3 docs/design/cmb-key-scenes/tools/cmb_key_scenes.py --check   # fails if anything would change

A re-run keeps every GUID and changes no byte. `rows.tsv` lists every row on one line.

How a row is described, on the Nine Mile Creek pattern:

- **At** is the piece's ground point in Cumberland's ground metres (x east, y north), the sprite's pivot to be.
- **Z** is what it stands on: the height raster at its place, +3.4 on the apron, the lot's pad for a building, the
  float deck at mean tide (+0.5, `StandsOn: water`) for anything on a float.
- **Dir** is the side its front faces (0 N, 2 W, 4 S, 6 E).
- **SortY** is set for a building: its footprint's south edge. Other pieces sort by their pivot until their bake's
  sidecar gives the sort line.
- **Collider** is the walk-blocking outline in the plan's words: a building's footprint polygon; for the rest the
  bake's sidecar gives the polygon.
- **Options** keep the art facts under `cmb.*`: `cmb.name`, `cmb.artGroup` (A to E; `none` for a piece in no group of
  this handoff; `other` for another lane's art), `cmb.status` (`missing`, or `reuse` with `cmb.reuse` naming the
  existing art), `cmb.size` in metres, `cmb.source` (the plan id it came from), `cmb.lettering` (plain working words),
  `cmb.signWaiting` (a name the owner has not given), `cmb.question` (a question below), `cmb.ownerScene`.
- **Owner** names the wave that places it: CMB1 the bulkhead and faces, CMB2 roads and lanes, CMB3 the standing
  pieces, CMB4 the floats, berths and fuel. **Kit** names the kit that draws it; a planned kit is marked so.
- **Lights** list every lamp, gooseneck and pedestal dome by its row: 65 in all. The scene step places none.
- **Words** are empty everywhere: there is no words-table entry for Cumberland yet.

## 5. Art that already exists: reuse, after a look check

These are not redrawn. Each still needs a look check against the owner's rules (no keyline, one texel size, flat
tones, the same three-quarter view) before a row uses it; Group A does that check for its own.

| For | Existing art |
|---|---|
| Floats, fingers, gangways in tide steps, pedestals, the security gate, the pump-out, waste, the bar float's venue | `docs/art/rigs/nmc-marina-kit` on the wharf rig pass 2 (`docs/art/rigs/nmc-shipyard-kit/wharfRig2.*.js`); Nine Mile Creek's baked water side in `Art/Sprites/NineMileCreek/WaterSide` |
| Life ring posts, benches | `Art/Sprites/NineMileCreek/Landing` |
| Picnic tables, stop sign, store pumps | `Art/Sprites/NineMileCreek/FuelStop`, `Art/Sprites/GasStation/Iso` |
| Cradles, keel blocks, a travel lift | `Art/Sprites/Shipyard/Iso`, `Art/Sprites/NineMileCreek/Shore/NmcShore_boatCradle.png` (the travel lift has speckle: Group A draws it new) |
| Hulls on the hard | `Art/Sprites/NineMileCreek/Yard` (hardA, hardB, hardC) |
| Mailboxes, hedges, stone walls, picket fences, gate piers | `Art/Sprites/NineMileCreek/Shore`, `Art/Sprites/Yard` (Group E draws the mailbox, the picket fence and the stone wall through Nine Mile Creek's own builders; its hedge is a clipped privet, so the hedgerow is drawn new) |
| Dock cart, flagpole | `Art/Sprites/Wharf/Decor` (the flagpole has speckle: Group A draws it new) |
| Street lamps, a beacon | `Art/Sprites/Utility` (the street lamp has scattered single pixels: Group E draws a cobra-head lamp new) |
| Sandstone ledges | `docs/art/rigs/rock-px-kit` (its sandstone sheets have scattered single pixels: Group D draws the point's ledges new) |
| Roads and lanes | `docs/art/rigs/road-path-kit-v4` (the kit Nine Mile Creek's roads use; its baked atlases have soft edges and scattered pixels, so Group E draws flat tiling pieces) |

Not found anywhere: a golf cart, a flag in its cup, tee markers, a ball washer, a lifeguard chair. Those are drawn new.

## 6. Signs waiting for a name

Every sign is a board on the building (or on its posts), lit by two gooseneck lamps; the lettering is a separate
layer. These wait for the owner:

| Row | Where | Waiting for |
|---|---|---|
| `prop.cmb_fork_sign` | the direction board at the fork | the place names on it |

Boards with plain working words: OFFICE, CHANDLERY, WASHROOMS SHOWERS, BOAT SHED, FUEL, NO WAKE, DINING ROOM,
PRO SHOP, CANTEEN, STOP, and each tee's HOLE n PAR n. The store has no name in the plan and gets no name board.

Names the owner has given (2026-12-05), lettered in the records (`cmb.lettering`) and on their boards:

| Row | Where | Name |
|---|---|---|
| `prop.cmb_marina_name_board` | the marina office's gable | CUMBERLAND COVE MARINA |
| `prop.cmb_lodge_name_board` | over the lodge's verandah steps | THE CUMBERLAND INN |
| `prop.cmb_resort_gate_sign` | the resort's gate on the road (widened to 3.5 m for the name) | THE CUMBERLAND INN |
| `prop.cmb_club_name_board` | over the clubhouse door | CUMBERLAND LINKS |
| `prop.cmb_club_gate_sign` | the club's drive (widened to 2.74 m for the name) | CUMBERLAND LINKS |

## 7. Open questions (recommendation first)

1. **Names.** Leave the marina, the resort and the club unnamed and their boards blank, as ruled. The golf club's
   working name in code and docs is not on any board. Is it the club's name, or only a working label?
   *Answered 2026-12-05:* the marina is CUMBERLAND COVE MARINA, the resort THE CUMBERLAND INN, the club CUMBERLAND LINKS (§6).
2. **The houses' size.** The plan's seven house lots are all 10 × 8 m (storey-and-a-half, bungalow, two-storey); the
   handoff asks for houses larger than the working harbours', each different. Recommend: keep each lot's place, grow
   the footprints to 12 to 16 m with wings and a garage, and regrade the pads in CMB2. Or keep 10 × 8 and vary only
   roof, colour and porch. House 4 and route house 1 are listed for sale, so they keep their listed kinds.
3. **The docks and the tide.** From the +3.4 apron a float 0.5 m over the tide needs a gangway of about 16 m. The plan's
   main pier is fixed on piles with five floating fingers off it, and its east pier floats right from the bulkhead:
   neither can work over a 4.4 m range. Recommend: the main pier fixed for its first 15.5 m, a 16 m gangway down to the
   T-head, and the main pier's fingers moved onto a float off the T-head; a 16 m gangway at the east pier's root,
   its first finger moved out. The records keep the plan's positions, add both gangways, and mark the rows `Q3`.
   Other ways: fixed fingers on piles with ladders, working-harbour style; or keep the plan as it is.
4. **Fuel.** The plan puts the pumps and the pump-out on the T-head's north face; the handoff says a fuel float.
   Recommend: the T-head's fuel section, with a small attendant's locker carrying the FUEL board. No separate float.
5. **The washrooms.** The plan puts showers inside the 14 × 9 m office; the handoff asks for three marina buildings.
   Recommend: a 6 × 5 m washroom and shower block of its own by the jetty's root, at (185.8, −120.5). Or two buildings
   as the plan has them.
6. **Coast faces.** The only vertical step in the ground is the bulkhead. Recommend: draw the bulkhead face (Group A)
   and give the marina point's 3 m red bank a rough face where the ground is steepest (Group D, rows marked `Q6`);
   leave the north beach's grassed bank to the ground paint. A truly vertical point needs CMB1 to regrade it.
7. **Haul-out.** There is no lift well in the plan. Recommend: cradles and jack stands on the hard now, with hulls on
   them reused from Nine Mile Creek's yard. A travel lift is kept as a later variant: it needs a well cut into the
   bulkhead, which changes the ground.
8. **The resort.** The plan has four cottage lots; the handoff asks for three cabins that differ. Recommend: three
   designs on four lots, the fourth a turned and repainted first. The dining room and bar front in the lodge's west
   wing, opening on the terrace. A lawn terrace, not a pool: the plan has no ground for a pool.
9. **The bar float.** It is in the plan at the owner's word but in none of the handoff's groups. Recommend: Group A
   draws it from the marina kit's venue family (bar, stage, festoons).
10. **The breakwater's head light** is a nav mark. Recommend: the nav-mark lane owns it; the shared beacon is a
    candidate.
11. **Course furniture.** Bunkers are painted sand. Recommend: a turf lip in pieces round each bowl. A cart shed is not in
    the plan; recommend 12 × 6 m at (203, 60), opening onto the cart path.
12. **Vehicles.** The repo's road fleet is mostly modern pickups, vans and trucks. Recommend: Group E draws two period cars
    (a sedan and a station wagon) in two colours at four facings, and reuses an existing vehicle only where it fits
    the 1980s and 1990s.
13. **The hall, the church, the store and the two farms** are on the ground plan but in none of the handoff's groups.
    Recommend: a later group for the village's own buildings. Their rows here are marked `none`.
    Drawn in round 11 (2026-12-05): the store, the hall, the church, the two farmhouses and the two barns with the
    silo, in [`docs/art/rigs/cmb-village-kit/`](../../art/rigs/cmb-village-kit/README.md). The farm buildings have no
    record rows yet; their sidecars carry the plan's structure and lot ids.

None of these blocks Group A's small pieces. Questions 3, 4, 5, 7 and 9 decide the marina's big ones.

## 7a. Group A, the marina: drawn (2026-12-04)

The marina's pictures are baked: [`docs/art/rigs/cmb-marina-kit/`](../../art/rigs/cmb-marina-kit/README.md).
- **Water side:** the wharf rig and marina kit at Cumberland's sizes: floats, fingers, the fixed pier, the bulkhead, the
  breakwater and jetty, the ramp, the 16 m gangway in nine tide steps, and the fixtures.
- **Shore side:** the office and chandlery, the washroom block, the boat shed, the fuel locker and pumps, the dock cart,
  the NO WAKE sign, the cradle and the jack stands.

The big pieces follow this page's recommended answers to questions 3, 4, 5 and 7, which the owner confirmed on 2026-12-05.
The bar float (question 9) is wanted, with its bar and stage, in a later group. It is drawn in round 11:
[`docs/art/rigs/cmb-bar-float-kit/`](../../art/rigs/cmb-bar-float-kit/README.md), the marina kit's venue family set out at the plan's
10 × 18 m float, the bar across its north end and the stage across its south end facing north, in three parts (deck, bar, stage)
that meet exactly. Its three rows keep their ids and stay unplaced.

**The owner's rulings of 2026-12-05**, now in the kit:
- The night pictures carry window glass only. Signs and lamps are lit by the game.
- Letters are one art pixel a pixel: BOAT SHED is no longer drawn at double size.
- The travel lift and the flagpole are drawn new, without speckle. The records' three rows for them point at the kit.
- No picture has a scattered single pixel.
- "DSL" on the yellow pump stands. Names stay blank, and buildings stand square to the grid.
If the owner answers otherwise, the records change and the kit bakes again; row ids stay. Every row stays unplaced.
The marina's name board carries the name the owner gave on 2026-12-05, CUMBERLAND COVE MARINA, on two lines, its
corners in the office's sidecar.

## 7b. Group B, the resort: drawn (2026-12-05)

The resort's pictures are baked: [`docs/art/rigs/cmb-resort-kit/`](../../art/rigs/cmb-resort-kit/README.md).
- **The lodge**, 64 × 22 m, three storeys of shingle under a long gable roof, its verandah along the front, the dining
  room and bar front enclosing the verandah's west end. The name board and the DINING ROOM board are drawn on it.
- **The cottages:** three designs on the four lots (a cape, a gable-front with a screened porch, an L with a deck), the
  fourth lot's a turned and repainted cape, as question 8 recommends.
- **The terrace and lawn:** the table and chairs, the umbrella open and closed, the lounger, the planter, croquet. A lawn
  terrace, not a pool.
- **The walks:** the boardwalk's twelve lengths, cut to meet joint to joint, four modules that tile both ways, and the steps
  down the bank to the marina.
- **The path lamp and the gate sign.**

Every building has its night picture (window glass only). The benches reuse Nine Mile Creek's bench, and the flagpole is
the marina's. The lodge's name board and both faces of the gate sign carry the resort's name, THE CUMBERLAND INN, given on 2026-12-05. The
record stays unplaced.

## 7c. Group C, the course: drawn (2026-12-05)

The clubhouse's and the course's pictures are baked: [`docs/art/rigs/cmb-course-kit/`](../../art/rigs/cmb-course-kit/README.md).
- **The clubhouse**, 26 × 16 m, one storey of white clapboard under a hip roof. Along its front: the pro shop under its
  PRO SHOP board, the locker rooms, the front doors under a gabled porch that carries the name board, and the club room.
  Its deck, 7 × 12 m, runs east over the 18th green.
- **The cart shed**, 12 × 6 m at (203, 60), open to the cart path, as question 11 recommends.
- **The carts** at four facings, the bag rack, and the drive lamps.
- **On the course:** tee markers, ball washers, benches at four facings, the hole boards (HOLE n, PAR p), the flags, and
  the two timber bridges over the brook, square to their ways.
- **The bunkers:** a turf lip round each bowl, as question 11 recommends. One sheet for each bowl radius (5, 6 and 7 m)
  holds eight pieces that close into the ring.
- **The club's gate sign** reuses the resort's sign.

The rough and the fairway are left to the ground paint, so there are no edge pieces. The clubhouse has its night picture,
glass only. The name board and both faces of the gate sign carry the club's name, CUMBERLAND LINKS, given on 2026-12-05. The
records stay unplaced.

## 7d. Group D, the beach and the point: drawn (2026-12-05)

The north beach's pictures and the marina point's rock are baked: [`docs/art/rigs/cmb-shore-kit/`](../../art/rigs/cmb-shore-kit/README.md).
- **The canteen**, 6 × 4 m, white clapboard under a gable roof. Its front has the serving hatch with a sliding window, a
  counter, two shutters folded back, and the CANTEEN board over the hatch with two goosenecks.
- **The change huts**, 4 × 3 m each. One has two cubicles and a toilet. The other has two cubicles and a cold shower
  outside, with a duckboard. Each door has a frosted light over it.
- The canteen and the huts face the camera in the records and in the pictures (facing 4), each square on its record's
  footprint. The records said facing 6, east to the beach, until the director settled it: this camera never shows an east wall.
- **The stairs down the bank** follow the bank's own profile from the plan's height texture: a boardwalk, a flight, a
  landing, then a flight to the sand.
- **On the sand:** the lifeguard chair, beach umbrellas and towels (each in two colourways), the snow fence on the crest,
  and the swimming line, roped float to float.
- **The point:** three shapes of red sandstone ledge, drawn new because the shore rock kit's sheets have scattered pixels,
  and the three 20 m runs of the red bank's rough face (question 6).

The north beach's grassed bank is left to the ground paint. The canteen and the huts have night pictures, glass only. The
point's bank rows stand where the plan's ground has no south-facing bank (the point is a ridge running south), so placing
them waits on the regrade question 6 names. The records stay unplaced.

## 7e. Group E, the houses and the lanes: drawn (2026-12-05)

The village's, Route 91's and the fork's pictures, and the marina's parked cars, are baked:
[`docs/art/rigs/cmb-houses-kit/`](../../art/rigs/cmb-houses-kit/README.md).
- **Seven houses**, each different in footprint, cladding and roof line: two storey-and-a-half Capes with a kitchen ell (one
  in blue-grey clapboard, one in cedar shingle), a gambrel in barn red, a hip-roofed bungalow, a two-storey house under a
  hip roof with a porch across its front, a storey and a half with a steep centre gable, and a bungalow in an L. Each has
  a one-bay garage clad and roofed as its house, and a night picture, glass only.
- The houses follow question 2's recommendation: each lot keeps its place, and the footprints grow to 11 to 15.5 m with
  wings, porches and a garage. The records still say 10 × 8 m; the pads' regrade in CMB2 is not done.
- Each house is drawn at its row's facing, its door to its road. Where the road is north of a house (facing 0) the camera
  sees its back, and beside it (facing 2 or 6) its side, so every face has its windows.
- **The cars** follow question 12's recommendation: a boxy sedan and a station wagon of the late 1980s, two paints each, at
  four facings. No existing vehicle fitted: Main Street's cars show full round wheels, and the road fleet has no family car.
- **Street lamps** with a cobra head reaching over the road, the fork's **direction board** (two blank boards), the south
  farm's **gate** shut and open, the **mailboxes**, the **picket fence and gate** and the **stone wall** (Nine Mile Creek's
  builders), and the **hedgerows**, each cut into its straight runs that meet on a mitre.
- **Road, lane and drive pieces** on a 7 m module, in every quarter turn: straights, bends, a tee, an end, and the road's
  mouth for a lane to leave it; the Y at the fork is one piece. They butt both ways without a seam.

The roads are not laid. The plan's roads run at their own angles, and these pieces turn in quarters, so laying Route 91,
the road to Rocky Point and the farm lane waits on the road kit or the placement. The direction board's names wait (§6).
The records stay unplaced.

## 8. Not this lane's

Boats and their rigs, the door to Nine Mile Creek, the marina's purchase, charters and the resort's business, golf
play, lighting code, scene placement, characters and their outfits, and interiors (the houses stay closed: exteriors
only). Rows that need another lane's art say so (`cmb.artGroup: other`).
