# Hollett's Harbour

The northern village of bright houses on bare rock, and the farthest port in the game: its plan, its ground, its art and its lists. Proposed; none of it runs in the game yet.

- What it is and what a player does there: `docs/design/holletts-harbour.md`
- How the game would take it in: `docs/art/holletts-harbour-1-intake.md`
- What to look at first: `review/`, in number order

## The files
- `ground/places.cjs` is the plan, set out by hand: coast, shelves, houses, walks, berths, lamps, where people stand. Change a number there and build again.
- `ground/build.cjs` makes the ground files, `plan.json` and `seams.json`. `ground/cliffs.cjs` finds every rock face. `chart.cjs` draws the two maps.
- `checks/ground.cjs --prove` reads the plan back from the ground files and spoils each check once.

## To make it again
Node 22, no packages. The sheets need a browser for their words only.

    node ground/build.cjs
    node ground/cliffs.cjs
    node checks/ground.cjs --prove
    node chart.cjs
