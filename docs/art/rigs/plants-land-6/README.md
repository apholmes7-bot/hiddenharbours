# Land plants, rig 6

`landPlantRig6.js` (global `LandPlantRig6`) draws the shrubs, ferns, wildflowers and grasses of the land, and the pieces they
make when they grow together: thickets, mats, drifts, meadow and wet stands. It stands beside plant rig 5.1
(`docs/art/rigs/plants/`), which is not changed.

Nothing here has been run in the game. Every picture and number comes from Node.

## The audit: what rig 5.1 looks like today

`proofs/1-audit-<season>.png` shows all 36 land plants of rig 5.1 on the game's ground, beside a pass 6 birch and spruce and a
rig 12 villager (summer and winter also at 4x).

- **Shrubs.** The tall ones are bundles of dark poles with small leaf puffs at the top. At 1x the eye reads poles, not leaves.
  The trees beside them have a few large lit masses; the shrubs have none.
- **Tone.** In summer 24 to 71 % of a woody plant's pixels are darker than brightness 62. They sit in the grass as holes.
- **Six heaths, one sprig.** Sheep laurel, rhodora, huckleberry, leatherleaf, sweet gale and sweet fern cannot be told apart
  at 1x in summer. Only autumn colour separates two of them.
- **Flowers.** Two to four sticks with a dab. A lupin is three thin spikes, and nothing says "lupins along the lane".
- **Grass.** Thin lines from one point. Each tuft is a star on the ground, and no number of them makes a field.
- **Speckle.** Up to 35 % of pixels have no neighbour of their own colour (lupin 35, blueberry 33, goldenrod 31).
- **What works and is kept.** True sizes, the light, the seasons' order, the winter idea of bare stems with the dogwood red.

## What rig 6 does about it

| today | now |
|---|---|
| tall shrubs are poles, leaves from 23 % up | one lit mass built of smaller masses, leafy from within 9 % of the ground; sumac and old serviceberry keep bare stems |
| puffs of one size on a wire | the largest mass is at least 4 x the smallest; leaves are flat clusters with a shape of their own (round, long, drooping, feathered, frond) |
| 24 to 71 % of a shrub nearly black | at most 26 % (alder, on purpose the darkest); the dark sits under and behind |
| six heaths alike | laurel dark blue-green with pink cups, rhodora open and blue-green, huckleberry round and yellow-green, leatherleaf low and olive, sweet gale pale sage, sweet fern a wide mound of crinkled yellow-green leaves |
| tall shrubs of one outline | alder many-topped, dark and cool with a shaded underside, willow a fan, serviceberry a small tree, hazelnut wide below, wild raisin a vase, elderberry round, winterberry a column |
| flowers as sticks | lupin with its fan of leaves and full spikes; and drifts of 12 to 40 stems at mixed heights and ages |
| tufts like stars | tufts of broad locks with a shaded foot, and meadow in three heights, each with its own green, that covers the ground and runs out at its rim |

The light is rig 5.1's, unchanged. What is new sits in the shapes and in the tones of each species.

## The gate

`proofs/2-gate-*.png`: rig 5.1 above, rig 6 below, same light, in summer, autumn and winter at noon, sunset and night.
`proofs/3-lane-old-summer-noon.png` and `proofs/3-lane-new-summer-noon.png`: one lane edge about 20 m wide, the same spots,
first rig 5.1, then rig 6. The other `3-lane-new-*` sheets are the same lane through the year and the day.

## The group pieces

Full-grown only, four looks each, all four seasons. The key is the main species and a word: `Lupin.drift`.

| piece | width m | what it is |
|---|---|---|
| `SpeckledAlder.thicket` `RedOsierDogwood.thicket` `WildRose.thicket` `Raspberry.thicket` `Bayberry.thicket` | 2 to 4 | several shrubs of different heights grown into one body, low growth in front |
| `LowbushBlueberry.mat` `CommonJuniper.mat` `BogCranberry.mat` `Bunchberry.carpet` | 1 to 3 | low cushions that run together |
| `OstrichFern.bed` `Bracken.bed` | 1 to 3 | ferns shoulder to shoulder |
| `Lupin.drift` `Fireweed.drift` `Goldenrod.drift` `OxeyeDaisy.drift` `Buttercup.drift` `QueenAnne.drift` | 1.5 to 3 | 12 to 40 stems, some in bud, some over; leaves or turf below |
| `MeadowGrass.short` `MeadowGrass.shortflowers` | 1 to 2.5 | the lowest grass, 0.35 m, flowers in it 0.5 m at most |
| `MeadowGrass.middle` `MeadowGrass.middleflowers` | 1 to 2.5 | 0.7 m with its heads |
| `Timothy.tall` | 1 to 2.5 | leaves to 0.6 m, seed heads to 0.9 m |
| `MeadowGrass.edgeback` `.edgefront` `.edgeleft` `.edgeright` | 1 to 2.5 | the rim of a field: low broken grass that thins out over about a metre toward the far, near, left or right side |
| `SoftRush.stand` `TussockSedge.stand` | 1 to 3 | rushes with blue flag; sedge with marsh marigold |

The pivot of a piece is on its **front** foot line, so it sorts against a walking person by its near edge. A person inside a
piece is therefore covered by its height **and** its depth together. That is why the standing grass of a meadow piece is a narrow
strip at the front (0.50 m deep in the middle height, 0.36 m in the tall one) with only low grass behind it: a villager is seen from
the belt up in all three.

The low grass of the short, middle and tall pieces also **spills 0.36 m forward over the root line**. The game lays its rows further apart
than a piece is deep; without the spill each row shows a foot line and stands like a hedge. A person in front of the root is drawn
over the spill, so it hides nobody. In winter there is no spill. `proofs/10-meadow-as-planted.png` shows the meadow laid by the game's own
rule and numbers (`checks/meadow.js`).

## The year

- **Spring:** pale new leaves, thinner crowns. Blossom on serviceberry, rhodora, blueberry, leatherleaf and elderberry.
- **Summer:** full leaf; lupin, fireweed, daisy, buttercup, rose. Unripe and first fruit.
- **Autumn:** blueberry and huckleberry red, sumac scarlet, dogwood a dull wine red, rose orange, hazelnut and willow yellow, grass tawny over a green foot,
  bracken brown, fireweed white with seed.
- **Winter:** bare stems that rise from the foot, dry stalks and seed heads, the meadow beaten down and grey tan, never gold. Two looks of the four are nearly buried, so a field has clear snow a metre or two wide.
  Autumn keeps the foot of the stand green, so the two seasons cannot be mistaken for each other. A good third of the drift stalks are gone. The
  two bright marks are dogwood's red stems and winterberry's fruit. Six herbs have no winter seedling, as today.

## The three new plants

Bracken (waist high, brown in autumn, broken on the snow in winter), bunchberry (white in summer, red berries on reddening
leaves in autumn) and bog cranberry (small pink flowers, red fruit in autumn). `proofs/8-new-year.png`.

## Files

| file | |
|---|---|
| `landPlantRig6.js` | the rig. `frame(key, {stage, season, variant, wind, frame})`, `relight`, `view(frame, 'unlit' / 'normal' / 'light' / 'detail')`, `castShadow`, `SPECIES` (39), `GROUPS` (28) |
| `bakeLandPlants.js` | `LandPlantBake6`: catalog and pages, in the format of rig 5.1's `bakePlants.js` |
| `bake.cjs` | `node bake.cjs <folder> [key ...]` writes the pages as PNG. It refuses to write a page the checks have not passed |
| `loadRig.cjs`, `catalog.json`, `bake-hashes.json` | loader, the catalog, and the SHA-256 of every map |
| `SHA256SUMS.txt` | the hashes of the files here, proofs left out |
| `checks/run.js` | all checks, about 20 s. `--write` refreshes the catalog and the hashes, `catalog --table` prints memory |
| `checks/table.js` | the two tables of the intake document, made from the catalog |
| `checks/render.js` | the proofs, `node checks/render.js audit gate lane laneyear ground10 planted year groups young new` |
| `checks/meadow.js` | the meadow laid by the game's rule and numbers, used by the `planted` check and proof |
| `checks/game.js` | the baked maps lit by the game shader's own sum, in plain numbers |

Node 18 or newer, no packages.

## The checks

`node checks/run.js`. Each check is also run on something broken (rig 5.1 where the fault was rig 5.1's) and must fail there.

| check | limit | now |
|---|---|---|
| leaves start, woody plants except sumac and serviceberry | 12 % of the height | 9 % at worst |
| pixels darker than 62, woody, summer | 35 % | 26 % at worst |
| largest to smallest leaf mass, shrubs over 1 m | 3 x | 4 x at least |
| two woody species with the same middle and lit tone | none | none closer than 10 in RGB |
| pixels with no neighbour of their colour | 7 % | 0 %, see below |
| two looks of a piece, shared outline | 0.6 | 0.60 at worst, see below |
| straight edge, blades let off | 6 px | 6 px or less |
| short meadow on 20 x 20 m, no look twice within 3 m | 90 % | 91.9 % |
| the meadow as the game lays it, row step 0.71 in the map | 75 % | 78.6 % |
| the same field in winter, open snow | two thirds | 71 % |
| of that field, in clear patches a metre wide or more | 15 % | 21 % |
| a villager in short, middle and tall meadow, hidden above the belt | 10 % | 9, 7 and 7 % in the worst of 60 places |
| outline, dither, pixel size | none, none, one | as asked |
| memory | 80 MB | 53.3 MB |
| every key, stage, season, variant and depth of today | all | all; five depths, one picture |
| two bakes | equal | byte for byte |

Three of these need a word, because the number alone says too much.

- **Speckle is 0 by construction.** The last step of the rig gives a lone pixel the tone beside it, so the check can hardly
  fail. The harder question is what the game's light does to the maps. `checks/game.js` works the shader's sum out from the
  baked maps: a pixel clearly brighter or darker than all its neighbours is 5.6 % of rig 5.1's summer picture and 0.2 % of
  rig 6's.
- **Shared outline** is measured with the two looks standing on the same root point, as the game would draw them. The root is
  up to 16 % of the width off the middle, differently for each look. Laid middle on middle, thirteen of the 28 pieces share
  between 0.6 and 0.73.
- **Cover** uses `short` and `shortflowers` together, eight looks. Four looks alone cannot cover a field and also stay 3 m
  apart. The spacing (1.81 m across, 0.78 m deep, every second row shifted) is in the check and in the intake document.

The limits for the villager (10 %), the snow (two thirds, 15 %) and the meadow as planted (75 %) are mine, not from the brief.

`proofs/3-lane-new-ground.png` is the same lane in summer, autumn and winter on the grass of ground pass 10. That kit is read from
`docs/art/rigs/ground-10/`, not copied. To use another copy: `GROUND10=/path/to/groundRig10.js node checks/render.js ground10`.

The lane pictures use the tone steps the game ships for its patches (`PlantClump_StPeters.asset`), spread by noise. The light and
dark drifts in them are the game's tints, not extra pages.

## What still reads wrong

- The meadow is still a step lighter than the ground and the trees, as sunlit grass is: on average 122 short, 120 middle and 117 tall,
  on ground of 95 beside a birch crown of 74 (summer noon, 0 to 255). It no longer is the lightest thing in the picture.
- With the game's present row step a fifth of the ground still shows between the meadow pieces. They no longer stand in rows, but
  the field is broken grass, not a closed sward.
- Bracken reads as fern, but its fronds stand in arches that are a little too regular.
- Goldenrod's winter heads are flat pads.
- Huckleberry and blueberry are both red in autumn and differ only in height.
- In winter the game's driest tone step still warms the straw to tan, and the lying blades are small marks.
- In autumn the driest patches of tall grass are still the warmest part of the field, with green under them.
- The rim of a field fades well toward the far side. On the left and right it is still a little scalloped.
- Narrow dogwood thickets read as two shrubs touching.
