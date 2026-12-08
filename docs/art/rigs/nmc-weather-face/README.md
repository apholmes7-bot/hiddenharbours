# The weather face: set pieces at their rows' options

`keyscene.nmc_weather_face` asks the set pieces kit (`../nmc-set-pieces-kit`, unchanged here) for five pieces:
the gully steps, the lookout's rail, a sign board, a life ring post and a bench. Each row carries its own options
(the steps' run and rise, the rail's length), so each row is baked on its own sheet, on the row's id. The six
ledge rocks are the rock kit's committed sheets and are not baked here.

Run from the repository root, Node 22 or later, built-ins only (no browser, no editor):

```
node docs/art/rigs/nmc-weather-face/checks/bake.cjs
node docs/art/rigs/nmc-weather-face/checks/check.cjs
node docs/art/rigs/nmc-weather-face/checks/contact-sheet.cjs
```

`bake.cjs` reads the rows and their options from the key scene record, renders the kit's eight facings under the
set pieces' bake sky, and writes `Assets/_Project/Art/Sprites/NineMileCreek/WeatherFace/`: one
`WeatherFace_<kind>.png` per row, `nmcWeatherFace.today.json` and `nmcWeatherFace.contract.json` (the set pieces'
own schemas and field names), and `gameplay/<row id>.gameplay.json` here (the kit's gameplay block at the row's
options: bounds, cells, colliders, anchors, walk, layer).

`check.cjs` re-renders every cell and compares it with the committed sheet pixel for pixel, and checks the kit
script hashes, the today hash, hard alpha, pivots inside cells, the sidecars, and that no silhouette pixel is the
retired outline colour. If the kit's scripts change, bake again.

`contact-sheet.cjs` writes `review/weather-face.contact.png`: the five rows at their own facings and the six
rocks at their rows' variant, mirror and tide, at twice size, on mid grey and on turf.

## Still owed in the editor

The sheets are committed unsliced. The existing Def builder names a Def by kind (`SetPiece_<kind>.asset`), which
would collide with the fuel stop's bench, so these rows need a by-row build before the scene step can place them.
The sheets were re-baked against the set pieces kit as it stands on main (its script hash moved): the life ring now
has its hole, and its sheet grew from 224 x 52 to 240 x 56 (cell 30 x 56).
