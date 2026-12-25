# Intake: the world chart

For whoever builds from [`rigs/world-chart-1/`](rigs/world-chart-1/README.md). It is a plan: take the rectangles, the doors, the depths and
the ideas; draw every ground and building anew.

## What can be used as it is

- `world.cjs`: the rectangles in the shared frame, tested for overlap and for doors that meet on one line.
- `ground/<ID>.png` with `ground/floor.json`: planned heights, metres about mean sea, sixteen bits on one range (-200 to 12), half a dot to
  the metre, row 0 the north edge, a dot standing at its middle. They meet each other and the standing regions at the seams.
- `marks.cjs`: where each buoy, light and wreck stands, in the shared frame.

- `ports/*.cjs`: the plan of each far port as numbers (houses, ways, quays, depths of its harbour), in metres of the shared frame.

## What is only a concept

- Every house, boat, tree, person and ground in `ports/`, `south/`, `waters/` and `edges/`. They were drawn to choose from, not to ship: no
  footprints, no pivots to rely on, no snow or night layers, one facing each. `lib/hull.cjs` makes a boat from one side only.
- The pictures of light, fog, rain, snow, moon and lamps: the game has its own light and should make them itself.

## What must change outside this folder (written down, not done)

- `docs/architecture/world-frame.md` needs a row for every rectangle the director accepts.
- East Point's row is its own artist's: 960 x 520 m at 1900, -460. Its heights are copied here only until that branch is on main; then
  `lib/eastpoint.json` should give way to the picture itself.
- The strait's lane is 2,654 m, not the ruled 2,460: see the clash in `docs/design/world-chart.md`, section 2.2. The director decides.
- East Water ships at y -420 to 100, which lies over Harbour Mouth. The chart shows it 40 m south, as the Harbour Mouth papers already ask.
- South Water can stay where it ships: the Sunkers now fills the gap south of St Peters and East Water, so its planned move is not needed.
- South Water's heights and the regions round it do not meet today (St Peters is a level -4 m at a line where South Water is about -20).
  The new floors are bent to each; that old step is not theirs to mend.
- The Loran chains in `docs/design/loran-navigation.md` are laid out for an older, far larger world, in kilometres. They need new masters in
  this frame before a Loran course in the strait can be true.
- The canon's name for the tide race is a real place's name; the chart letters it "the Rips".
- The canon puts the Smother beyond the Banks. Here it lies south of the strait, where it can guard the southern shore; if the director
  prefers the canon's place, only one rectangle moves.
