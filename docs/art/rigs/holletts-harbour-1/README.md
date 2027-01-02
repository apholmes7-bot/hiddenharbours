# Hollett's Harbour

The northern village of bright houses on bare rock, and the farthest port in the game: its plan, its ground, its art and its lists. The first version (ground, way in, wharf, shop) is settled, the rest is proposed; none of it runs in the game yet. Nothing is shown to players before an Inuit and an Innu reader have answered the questions in the design page.

- What it is and what a player does there: `docs/design/holletts-harbour.md`
- How the game would take it in: `docs/art/holletts-harbour-1-intake.md`
- What to look at first: `review/`, in number order

## The files
- `ground/places.cjs` is the plan, set out by hand: coast, shelves, houses, walks, berths, lamps, where people stand. Change a number there and build again.
- `ground/build.cjs` makes the ground files, `plan.json` and `seams.json`. `ground/cliffs.cjs` finds every rock face. `ground/gannet-first.cjs` works out the simplest water that will do south of the door (`gannet-head-first.json`). `chart.cjs` draws the two maps.
- `buildings/` and `pieces/` draw everything new, one painter a file. `lib/folk.cjs` poses the people out of the character kit; `lib/hulls.cjs` calls the fleet; `lib/stone.cjs` holds the seven tones of the dark stone for floors, faces and pieces alike.
- `place/` says what stands where and when. `scenes/` lays it all out in the game's camera.
- `bake/` holds the finished pictures with normals and heights, and `holletts-harbour.json`, which says where each lies.
- `lists/` is for the game side: placements, ice, lamps, people, sounds, memory.
- `review/src/` holds the other ports in black and one screen of each, for sheet 10, and `rock-before.png`, scene 5 on the darker, smoother rock, for sheet 9.

## To make it again
Plain JavaScript, no packages but one: the sheets need a browser for their words only (`lib/sheet.cjs`). Run in this order; the same numbers give the same bytes.

    node ground/build.cjs
    node ground/cliffs.cjs
    node ground/gannet-first.cjs
    node checks/ground.cjs --prove
    node bake.cjs
    node lists/build.cjs
    node scenes/scenes.cjs all
    node scenes/views.cjs
    node chart.cjs
    node review.cjs
    node checks/art.cjs --prove

To look at any box of the region: `node scenes/look.cjs x0 x1 y0 y1 day summer out.png 11`.
