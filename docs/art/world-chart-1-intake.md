# Intake: the world chart

For whoever builds from [`rigs/world-chart-1/`](rigs/world-chart-1/README.md). It is a plan: take the rectangles, the doors, the depths and
the ideas; draw every ground and building anew.

## What can be used as it is

- `world.cjs`: the rectangles in the shared frame, tested for overlap and for doors that meet on one line.
- `ground/<ID>.png` with `ground/floor.json`: planned heights, metres about mean sea, sixteen bits on one range (-200 to 20), half a dot to
  the metre, row 0 the north edge, a dot standing at its middle. They meet each other and the standing regions at the seams.
- `marks.cjs`: where each buoy, light and wreck stands, in the shared frame.
- `cargo.cjs`: how each port takes cargo, what it sends and wants, the anchorages, and four rounds as lines of points in the shared frame.
- `ports/*.cjs`: the plan of each far port as numbers (houses, ways, quays, depths of its harbour), in metres of the shared frame.

## What is only a concept

- Every house, boat, tree, person and ground in `ports/`, `south/`, `waters/` and `edges/`. They were drawn to choose from, not to ship: no
  footprints, no pivots to rely on, no snow or night layers, one facing each. `lib/hull.cjs` makes a boat from one side only.
- The pictures of light, fog, rain, snow, moon and lamps: the game has its own light and should make them itself.

## What must change outside this folder (written down, not done)

- `docs/architecture/world-frame.md` needs a row for every rectangle the director accepts.
- East Point's row is its own artist's: 960 x 520 m at 1900, -460. Its heights are copied here only until its branch is on main; then
  `lib/eastpoint.json` should give way to the picture itself.
- The strait's lane is decided at 2,654 m (`docs/design/world-chart.md`, section 2.2), so the ferries' hours move, and these older pages need
  new numbers:
  - `docs/art/rigs/harbour-mouth-1/day/hours.json`: `strait_m` 2458 to 2654. Its note also gives the two homecomings: 17:40 (was 17:14) and,
    for the later sailing, 20:28 (was 20:02).
  - `docs/art/rigs/harbour-mouth-1/day/README.md`: `node day/page.cjs` writes it anew from that file. The two ferries then pass at 12:20, 807 m
    out (was 12:07 and 710 m); with the later sailing at 13:44 (was 13:31), over the edge at 16:55 (was 16:29).
  - `docs/art/rigs/harbour-mouth-1/checks/day.cjs`: the title of one check names 17:14 and 20:02. `keyscenes/README.md` beside it: the
    terminal's hour, 17:14.
  - `docs/design/harbour-mouth.md`: the sister in at 14:07 (was 13:41) and berthed at 17:40 (was 17:14), the later homecoming 20:28 (was
    20:02), the two passing some 800 m out (was 700). `docs/art/harbour-mouth-1-intake.md`, section 6: 20:28 (was 20:02).
  - `docs/design/new-scotland.md`: the afternoon ferry over the west edge at 16:26 (was 16:00) and berthed at 17:40 (was 17:14).
- Coddle Cove is dropped, and South Water's north line west of x -1140, Rice Point's west side, and Timber Bay's east side north
  of y -280 have no door now; Timber Bay's 700 m door to South Water stands.
- East Water ships at y -420 to 100, which lies over Harbour Mouth. The chart shows it 40 m south, as the Harbour Mouth papers already ask.
- South Water can stay where it ships: Shag Rocks now fills the gap south of St Peters and East Water, so its planned move is not needed.
- South Water's heights and the regions round it do not meet today (St Peters is a level -4 m at a line where South Water is about -20).
  The new floors are bent to each; that old step is not theirs to mend.
- The Loran chains in `docs/design/loran-navigation.md` are laid out for an older, far larger world, in kilometres. They need new masters in
  this frame before a Loran course in the strait can be true.

### Lines in the canon and the older papers that no longer agree

Listed for whoever owns them; none was changed. Line numbers are those of main at 2eaa42f52, 24 December.

- **The uncle's cottage** stands at Nine Mile Creek by the director's word, near 24, -116. These still put it elsewhere:
  - `docs/vision-and-pillars.md` 230: "its place on St Peters is not settled here".
  - `docs/design/world-and-regions.md` 334: "the cottage he left (in the Cove)". Its section 6.1 is kept as history.
  - `docs/design/progression-and-housing.md` 236 and 237: rungs R0 and R1, "Coddle Cove".
  - `docs/design/npcs-and-routines.md` 448: "his cottage in Coddle Cove".
  - `docs/design/world-map-plan.md` 309: the open question where the home cove lies.
  - The early plans: `docs/roadmap.md` 164 and 221; `backlog/backlog.md` 91 and 143; `backlog/milestone-1-vertical-slice.md` 51, 63, 99 and 341.
- **The great bulk terminals** belong to the three cities, not to Nine Mile Creek. These still put one there: `docs/vision-and-pillars.md` 243;
  `docs/design/world-and-regions.md` 769 and 1017 to 1019. The harbour that is built has about two metres at low water.
- **Bell Bank** lies south of the strait by the director's word. `docs/design/world-and-regions.md` 54 calls its place unruled, and 148 and 150 make it a
  neighbour of the Banks only. Here its neighbours are Shag Rocks, Strait East and Burnt Point Shore; East Point's side is shut.
- **Three big cities.** `docs/design/new-scotland.md` 77 says "home's city stays the big port"; New Scotland now grows into a second one.
- **New names** the canon does not have yet: Kingsbridge, and Keating's Island in Fraser's Passage.

### For the artists of the two new cities

- The rooms are in `world.cjs` as `ROOMS`: New Scotland x 4360 to 5640, y -1212 to -92; Kingsbridge x -4340 to -3060, y -980 to -160. A finished rectangle
  may be smaller; then its doors move with it, on both sides, and `checks/world.cjs` says where one is missing.
- `ground/NSG.png` and `ground/KNG.png` are planned floors only: flat land, the coast and the water before it.
- **Kingsbridge's water is dug** to -10.2 m: the quay along x -3170 from y -712 to -428, the pool round -2965, -570, and the way from there to -2420, -432. If the quay
  moves, move the two berths in `cargo.cjs` with it. The ships' waiting place nearest to it is the inner anchorage of Timber Bay, -2654, -770.
- **New Scotland:** the cargo roads use the quay of the harbour that is planned, 225 m and 8.2 m deep. Deeper or longer quays for the city are its artist's to offer.
  The waiting place for ships is at 4124, -478, clear of the room.
- Kingsbridge's railway leaves the chart to the west. The home island has none: the old siding in the city is out of use.

### For the cargo roads (section 10 of the design page)

- **East Point** needs a cargo pier on its strait side: a face of 124 m near 2711, 62, with 7.7 m at low water. Its own artist decides.
- **Wharves that are not in the scenes yet:** Hollett's Harbour, 66 m along x 4072, y 2462 to 2528, with an arm to the shore; Martin Islands, along x 2770, y 1898 to
  1998, with a hole beside it dug to 5.4 m at low water; Port St. Aubin, 82 m along y 112, x -3591 to -3509, on piles from the shore.
- **Port Harding's gut** is dug to dry out level at low water, from the channel at -3420, -1545 to the wharf. Without it no carrier gets in.
- **Rice Point:** the coaster's berth is the face trawler's. She uses it while the trawler is at sea, and lies outside her at other times.
- **St Peters:** the coaster lies across the end of the landing as it was lengthened, at x 999. Nothing there has to be built.
- **The ice** is proposed to leave Hollett's bay on day 14 of Early Spring. The director may move the day.
- **Fuel for ships.** Only the city's Long Quay has tanks and loading arms. The game has no way yet for a big ship to take fuel. The director keeps three stores in the plan: at New
  Scotland, at East Point's pier and at Port St. Aubin. On the ranges of `docs/design/fuel-and-refuelling.md` (9.6.2) the packet cannot do the northern round without the first, nor
  the western one without the last. The tanker fills her own tanks at Kingsbridge from the pipe she loads by.
- **The island coaster** (`cargo-fleet-1`) has no speed, tank or anchor in any paper. Here she borrows the packet's speed, and lies to a mooring at Nine Mile Creek
  that keeps her 40 m from the wall. The lobster carrier, used as the lighter, borrows the same speed.
- **Cumberland's marina** has a float three metres wide and no crane, so sacks go by hand cart. A small derrick there would help.
- **Nine Mile Creek** keeps a small working harbour; the big ships stop off Rice Point instead.
- **New to the game, as far as the papers show:** a voyage with many calls, lighters, oil and gas in drums and bottles, loading
  that takes time, room for one ship at a berth, and
  ports that shut with the season. Freight belongs to a later phase of the roadmap, so none of this is asked for now.

### For the airports and strips (section 12 of the design page)

- **A proposal only.** Nothing here is on the player's sea chart, no airport is drawn, and no region's rectangle moves. The places are in `air.cjs`; `checks/air.cjs` tests them.
- **Three pieces of new ground**, if the director says yes, each a row for `docs/architecture/world-frame.md`: 1,000 x 200 m north of the city, 1,000 x 200 m south-east of New
  Scotland's harbour, 560 x 140 m north of Hollett's Harbour. The first two each open by one road, the last by a path.
- **Kingsbridge** needs no new ground: its artist keeps a field for 900 x 30 m free along the plan's south edge (`plan.json`, `reserved.airfield`, on that artist's branch). The runway's clear side
  reaches 40 m beyond the plan, so whoever draws the country south of it keeps the trees low there.
- **New Scotland's** artist keeps a second place in mind, on the tops north of the city (`plan.json`, `airfield`, on that artist's branch). This chart's coast would have to move some 200 m north for it.
- **A fourth, small piece at Port Harding.** The director wants this strip, for private planes only, once the port's artist agrees: the first 90 m of the grass strip lie west of the plan, a corner of 120 x 90 m. The port's artist has level meadow right up to that edge. This chart's own
  ground still shows the low end of an old inlet just outside it, so the corner must be drawn from the port's plan, not from this chart. The port's west edge is shut today: it would open along
  the corner, y -1670 to -1580, and the corner's own three outer sides are shut instead. The strip lies so far west to keep clear of the
  tidal creek, whose head lies 30 m beyond its east end.
- **What each artist would have to add** stands in the table of section 12.3: a road or a path to the edge of the plan, and at Port Harding five short pipes. The two city artists have looked at their own ground; nobody else has been asked yet.
  Port Harding's artist comes first: their page keeps the south side empty on purpose.
- **New to the game, as far as the papers show:** a plane, a flight, a ticket and a wind sock. At 24 m a second a plane crosses a piece of a thousand metres in 42 seconds, not quite twice as fast as the
  fastest car, so the pieces ahead must load that much sooner. A plane at height h stands 0.766 h higher in the picture than its shadow, so the view has to follow the plane, or it leaves the picture.
- **The canon** has no word on flying. It needs a line, and so does the roadmap, with the rule the director has settled: a ticket can only be bought to a place the player has already reached by sea. It is not in today's phase.

### For the marinas (section 13 of the design page)

- **Chosen by the director on 25 December 2026, not drawn yet.** Nothing is on the player's chart, no region's rectangle moves. The places are in `marinas.cjs`, `checks/marinas.cjs` tests them, `chart/world-of-marinas.png` shows them.
- **Two things to draw**, each by the artist of the place. At East Point a working float along the inner end of the fleet wharf's north side (2492, -219.5), 56 x 16 m, with 2.0 m under it at the lowest tide, so
  nothing is dug. Five buoys: two at Martin Islands (2826, 1910 and 2852, 1906), two at Port St. Aubin (-3390, 25 and -3335, 22), one in Fraser's Passage (-1928, -1964). And four small ones for the stern lines: two at
  Harbour Mouth, two at Martin Islands.
- **The yacht quays and marinas of New Scotland and Kingsbridge are their own artists'** (`plan.json`, `yachts` and `reserved.yachts`, on their branches). Both keep the room and have drawn no picture. This page follows them, as they stood
  on 26 December 2026: 30 berths at New Scotland, 15 at Kingsbridge, where the berth for the largest yacht is dug in the ground already. The draggers from Kingsbridge's fish quay pass round the west end of the yacht quay, and the check tries it.
- **Boats that are drawn where a guest would lie:** every berth of the city, both buoys at Harbour Mouth, one buoy at Hollett's Harbour, the stage and the pool at Port Harding, the south wall of New Scotland's landing (a tug and a Cape Islander). Section 13.3 says at each place what has to move; for New Scotland's landing it is in 13.4.
- **What each artist would be asked** stands under "Who must agree" in section 13.3. The artists of New Scotland and Kingsbridge have taken their parts into their plans. The other artists and the readers have not been asked yet.
- **Boats for it are in the game already**: the Sloop 30, the 12 m lobster boats, the sport fisher, the larger motor yachts to 36.75 m, and a yacht tender. The yachts of 58, 78 and 104 m, with boats of their own, are drawn too (`docs/art/superyachts-1-intake.md`, on that artist's branch).

### Found while measuring, for the artists concerned

- **Timber Bay, the inner waiting place** (table of section 10.4): it has 7 m at home's lowest tide. Port Harding's artist has since settled how the great tide there runs out into Timber Bay. By that rule 5.2 m are left,
  and the coastal packet draws 5. One of the two has to give: the place moves east, or the tide slopes off sooner. The same rule, taken by distance alone, would reach into Kingsbridge's harbour, which is drawn for home's tide. The director has settled that it does not: Kingsbridge keeps home's tide.
- **Two places to wait in the strait.** This chart has the strait roads at 2850, 575; the strait's artist put a waiting ground at 3120, 316. At Martin Islands it is 3225, 1120 here and 3040, 1248 in the islands' plan. One of each should go.
- **Finnigan's Landing**: two green buoys and a lit one stand inside the circle where ships turn (1194, 698; 1206, 760; 1268, 804).
- **Fraser's Passage**: this chart had a gap 45 m deep north of Keating's Island, so a boat could go round the tide race. It is closed now, in `lib/bed.cjs` and `ground/RIP.png`; whoever took that picture before should take it again.
