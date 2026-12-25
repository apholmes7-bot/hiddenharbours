# Landing places ashore

Where a helicopter comes down on land. One place, 16 x 16 m, in three kinds that carry the same mark, a ring with three short bars, so that a player learns it once. One bar always lies due north.

| Kind | Ground | Edge | Gate | Fire |
|---|---|---|---|---|
| `field`, a mown field | a circle cut in longer grass, the mark in flush limed stones; four seasons | tufts of long grass | white pickets, south | buckets of sand |
| `gravel`, raked gravel | gravel inside flush timber boards, the mark in white shell; four seasons | stray gravel and weeds | split rails, west | buckets of sand |
| `quay`, the corner of a quay | stone flags and a timber cap, the mark in old paint; water to the south-east, to the south-west, or none | uneven flags | iron bars, north | hose on a reel |

Sheet 9 of the kit (`review/09-landing-places.png`) shows all three with people and a helicopter.

## What is here

| File | What |
|---|---|
| `landing-places.json` | everything the game needs: sizes, pivots, the clear circle, what may stand where and how high, lamps, foot boxes, sorting lines |
| `sites.json` | one safe spot proposed for each region, with what it was read from |
| `png/ground` | the grounds, snow for each, and the blown ground, six frames |
| `png/things` | sock, edge light, fences and gates, bench, board, buckets, reel, ring; `_lit` and `_snow` lie over the day picture |
| `src`, `plan.mjs` | the drawings, and the plan of where each thing stands |
| `rigs` | the two drawings as single files, for whoever would rather draw than load |

```
node landing/build.mjs            make every picture and the data
node landing/build.mjs --check    is the disk as it would be made
node landing/check.mjs            fourteen checks
node landing/check.mjs --break    spoil each once; all must be noticed
node landing/look.mjs             judging pictures, into landing/review (not kept)
```

## Rules of the place

- **The clear circle** is 13.2 m across. Nothing over 0.5 m stands in it, nor within 7.1 m of the middle, where the longest tail swings. Fence, board, bench and fire stand out to 8 m and are lower than 1.8 m; the sock, 4.6 m, stands in a corner.
- **She lands with her nose into the wind**, so towards where the sock streams from. The sock's eight columns are the way the wind blows to, as the game's own wind has it.
- **The blown ground** lies over the ground and under everything else. Frames 0 and 1 begin, 2 to 4 go round while she hovers low, 5 ends.
- **The gate opens outward only.** Swung in, it would stand in the clear circle.
- **Tie rings:** two sets of eight. Lay the near set for the light and the middle helicopter, the far set for the large one.
- **Lamps:** eight low lights and one on the sock's pole, nine pools of light in all. No light is painted in; the pools on sheet 9 stand in for the game's own.
- **Ground is drawn square**, 32 px a metre both ways; standing things as the game's other props (`docs/adr/0042`). Foot boxes and the points where one gets out are already pressed to match.

## Still to do or to choose

- Spots for the water regions, Coddle Cove and Harbour Mouth are left to be placed by hand. No spot has been walked in the game.
- The height of the ground was measured only at Finnigan's Landing, New Scotland and West River; elsewhere the sheets are not in the repository.
- Snow covers the place itself, not the field round it: that is the game's own snow.
- The quay's face and the water in the review sheets are stand-ins.
