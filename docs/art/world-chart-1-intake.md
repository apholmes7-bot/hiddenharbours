# Intake: the world chart

For whoever builds from [`rigs/world-chart-1/`](rigs/world-chart-1/README.md). It is a plan: take the rectangles, the doors, the depths and
the ideas; draw every ground and building anew.

## What can be used as it is

- `world.cjs`: the rectangles in the shared frame, tested for overlap and for doors that meet on one line.
- `ground/<ID>.png` with `ground/floor.json`: planned heights, metres about mean sea, sixteen bits on one range (-200 to 12), half a dot to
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
- Coddle Cove is dropped. The canon and more than thirty other pages still name it as the home base with the uncle's cottage; section 2.3 of
  the design page says what that leaves open. South Water's north line west of x -1140, Rice Point's west side, and Timber Bay's east side north
  of y -280 have no door now; Timber Bay's 700 m door to South Water stands.
- East Water ships at y -420 to 100, which lies over Harbour Mouth. The chart shows it 40 m south, as the Harbour Mouth papers already ask.
- South Water can stay where it ships: Shag Rocks now fills the gap south of St Peters and East Water, so its planned move is not needed.
- South Water's heights and the regions round it do not meet today (St Peters is a level -4 m at a line where South Water is about -20).
  The new floors are bent to each; that old step is not theirs to mend.
- The Loran chains in `docs/design/loran-navigation.md` are laid out for an older, far larger world, in kilometres. They need new masters in
  this frame before a Loran course in the strait can be true.
- The names in the canon and the older papers are the working ones. The table in section 8 of `docs/design/world-chart.md` sets the director's
  names beside them; whoever owns those papers should change them. The canon's name for the tide race is a real place's name.
- The canon puts Bell Bank beyond the Banks. Here it lies south of the strait, where it can guard the southern shore; if the director
  prefers the canon's place, only one rectangle moves.

### For the cargo roads (section 10 of the design page)

- **East Point** needs a cargo pier on its strait side: a face of 124 m near 2711, 62, with 7.7 m at low water. Its own artist decides.
- **Wharves that are not in the scenes yet:** Hollett's Harbour, 66 m along x 4072, y 2462 to 2528, with an arm to the shore; Martin Islands, along x 2770, y 1898 to
  1998, with a hole beside it dug to 5.4 m at low water; Port St. Aubin, 82 m along y 112, x -3591 to -3509, on piles from the shore.
- **Port Harding's gut** is dug to dry out level at low water, from the channel at -3420, -1545 to the wharf. Without it no carrier gets in.
- **Rice Point:** the coaster's berth is the face trawler's. She uses it while the trawler is at sea, and lies outside her at other times.
- **St Peters:** the coaster lies across the end of the landing as it was lengthened, at x 999. Nothing there has to be built.
- **The ice** is proposed to leave Hollett's bay on day 14 of Early Spring. The director may move the day.
- **Fuel for ships.** Only the city's Long Quay has tanks and loading arms. The game has no way yet for a big ship to take fuel; stores at New Scotland, at East Point's pier and
  at Port St. Aubin are offered here. On the ranges of `docs/design/fuel-and-refuelling.md` (9.6.2) the packet cannot do the northern round without one.
- **The island coaster** (`cargo-fleet-1`) has no speed, tank or anchor in any paper. Here she borrows the packet's speed, and lies to a mooring at Nine Mile Creek
  that keeps her 40 m from the wall. The lobster carrier, used as the lighter, borrows the same speed.
- **Cumberland's marina** has a float three metres wide and no crane, so sacks go by hand cart. A small derrick there would help.
- **Nine Mile Creek:** the canon and `docs/design/world-and-regions.md` speak of a bulk terminal there for deep ships. The harbour that is
  built has about two metres at low water, and its own paper says it is not a deep berth. Here the big ships stop off Rice Point instead. One of
  the two papers should change.
- **New to the game, as far as the papers show:** a voyage with many calls, lighters, oil and gas in drums and bottles, loading
  that takes time, room for one ship at a berth, and
  ports that shut with the season. Freight belongs to a later phase of the roadmap, so none of this is asked for now.
