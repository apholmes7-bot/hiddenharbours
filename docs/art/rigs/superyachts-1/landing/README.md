# Landing places ashore

Where a helicopter comes down on land. One place, 16 x 16 m, in three kinds that carry the same mark, so that a player learns it once: the ring and the H of the yachts' own pads. A short bar outside the ring lies due north.

| Kind | Ground | Edge | Gate | Fire |
|---|---|---|---|---|
| `field`, a mown field | a circle cut in longer grass, the mark in flush limed stones; four seasons | tufts of long grass | white pickets, south | buckets of sand |
| `gravel`, raked gravel | grey gravel inside flush timber boards, raked round with the ring, the mark in crushed white shell; four seasons | stray gravel and weeds | split rails, north | buckets of sand |
| `quay`, the corner of a quay | stone flags and a timber cap, the mark in old paint; water to the south-east, to the south-west, or none | uneven flags | iron bars, north | hose on a reel |

Sheet 9 of the kit (`review/09-landing-places.png`) shows all three with people and a helicopter.

## What is here

| File | What |
|---|---|
| `landing-places.json` | everything the game needs: sizes, pivots, the clear circle, what may stand where and how high, lamps, foot boxes, sorting lines |
| `sites.json` | a safe spot proposed for seven regions, with what it was read from |
| `png/ground` | the grounds, snow for each, and the blown ground, six frames |
| `png/things` | sock, edge light, fences and gates, bench, board, buckets, reel, ring; `_lit` and `_snow` lie over the day picture |
| `src`, `plan.mjs` | the drawings, and the plan of where each thing stands |
| `rigs` | the two drawings as single files, for whoever would rather draw than load |

```
node landing/build.mjs            make every picture and the data
node landing/build.mjs --check    is the disk as it would be made
node landing/check.mjs            fifteen checks
node landing/check.mjs --break    spoil each once; all must be noticed
node landing/look.mjs             judging pictures, into landing/review (not kept)
```

## Rules of the place

- **The clear circle** is 13.2 m across. Nothing over 0.5 m stands in it, nor within 7.1 m of the middle, where the longest tail swings. Fence, board, bench and fire stand out to 8 m and are lower than 1.8 m. The sock, 4.6 m, stands level with the circle, 9.9 m to one side of it (east on the field, west on the gravel, on the land side of the quay), so that it is in the player's window while they stand by her. That is 2 m outside the square, on the region's own ground.
- **She lands with her nose into the wind**, so towards where the sock streams from. The sock's eight columns are the way the wind blows to, as the game's own wind has it. Blown due north or south it is drawn a little to the east of the line, or it would lie on its own pole; with no wind it hangs short and folded.
- **The blown ground** lies over the ground and under everything else. Frames 0 and 1 begin, 2 to 4 go round while she hovers low, 5 ends.
- **People aboard** are flat upright pictures, taller on the screen than the room under her roof. While her roof is on, they are drawn behind her roof and glass: one sees them only through a door that stands open, cut to that opening. Whole they are drawn only in the cut with the roof lifted. Each helicopter's walk file says so under `anchors.aboard`.
- **At night** the panes at her sides are lit while someone is aboard. Set her state `unlit` to 1 when she stands empty.
- **The gate opens outward only.** Swung in, it would stand in the clear circle.
- **Tie rings:** two sets of eight. Lay the near set for the light and the middle helicopter, the far set for the large one.
- **Lamps:** eight low lights and one on the sock's pole, nine pools of light in all. No light is painted in; the pools on sheet 9 stand in for the game's own.
- **Ground is drawn square**, 32 px a metre both ways; standing things as the game's other props (`docs/adr/0042`). Foot boxes and the points where one gets out are already pressed to match.

## Still to do or to choose

- Coddle Cove and Harbour Mouth are left to be placed by hand; the waters need none; the six far ports have none yet, because their plans are still open. No spot has been walked in the game.
- The height of the ground was measured only at Finnigan's Landing, New Scotland and West River; elsewhere the sheets are not in the repository.
- Snow covers the place itself, not the field round it: that is the game's own snow.
- The quay's face and the water in the review sheets are stand-ins.
- New Scotland's spot was chosen clear of the city's plan as well, which is still a proposal: look again if that plan changes.
