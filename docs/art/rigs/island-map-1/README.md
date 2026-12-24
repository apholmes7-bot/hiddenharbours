# Island map 1

The paper map of St Peters a newcomer is handed, the village four times larger, a coast sheet, and a wall calendar.
Ink and flat washes on paper, drawn from the game's own ground. It is not a ground texture.

    node docs/art/rigs/island-map-1/tools/extract.cjs          reads the scene and the plan files into data/st-peters.json
    node docs/art/rigs/island-map-1/bake.cjs                   writes sheets/, places.json, calendar.json, manifest.json
    node docs/art/rigs/island-map-1/review.cjs                 writes review/
    node docs/art/rigs/island-map-1/checks/check.cjs --prove   the checks, and proof that each one can fail

Node only, nothing to install. The height pictures and the paint pictures under `Assets/_Project/Data/Terrain` must be real files,
not pointers. `review.cjs` also reads one picture each from `st-peters-village-1/review` and `st-peters-rooms-1/review`.

| File | What it is |
|---|---|
| `island.cjs`, `village.cjs`, `coast.cjs`, `calendar.cjs` | one sheet each |
| `lib/ground.cjs` | the height pictures, their size and range, and the tide |
| `lib/frames.cjs` | the sum of each sheet: which dot a position falls on |
| `lib/fold.cjs` | shore, flats, cliffs, woods, brooks, roads, buildings, compass, scale |
| `lib/pictures.cjs`, `lib/seasons.cjs` | the little drawings and marks; the calendar's pictures |
| `lib/kit.cjs` | the notebook's letters and colours, and the canvas |
| `data/names.json`, `data/coast.json` | every word on the sheets, where it stands and the game file it comes from |
| `data/places.src.json` | the places a mark can stand on |
| `data/calendar.json` | months, days, weekdays, tide cycle: change the count here and bake |

## What still reads wrong

- Shoals of the north shore are one flat wash; there is no second depth step.
- The brooks' last stretch over the flats is straight, as the plan's own points are.
- The island fold is full near the wharf: buoys, depths, wharf and boat share 90 dots.
- On a small screen at 1 the letters are the notebook's true size and no larger. They read, but they are small.
- At lamp light the brooks and the calendar's sea stay as bright as by day: the chart has one blue for both.
- The calendar has four pictures with small changes from month to month, not twelve.