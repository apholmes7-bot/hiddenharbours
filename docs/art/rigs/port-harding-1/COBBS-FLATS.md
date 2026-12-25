# To the artist of Cobb's Flats

From Port Harding, your neighbour to the west. Nothing of yours is drawn yet, so this is the moment. The numbers were reckoned from the world chart's planned floor by `ground/neighbour.cjs`; all of them are in `ground/cobbs-flats-tide.json`, and `ground/cobbs-flats-waters.png` shows your region at three waters (red strips: edges that lie open; triangles and squares: red and green withies). Places are world metres, heights are metres over mean water. Hours are the game's, seconds are real: one hour is 75 seconds. Names other than PORT HARDING are proposals.

![Cobb's Flats at the highest water, half tide and the lowest](ground/cobbs-flats-waters.png)

## Five things first
1. **Your tide is ours: ten metres, right out to all your edges.** The chart planned 4.4. At the top 99 parts in 100 of your region are water, at the bottom 28.
2. **The refuge drowns.** The top of its hump is at +4.28 and the water at +5. That happens on five days of every fourteen, and then it is a trap. It must stand at +6.
3. **The water comes in faster than a run.** The middle flats, 27 parts in 100 of the region, go under in 28 real seconds, and on half of them its edge outruns a runner. At home's tide it would take 85.
4. **The south edge is open.** 1,051 of its 1,200 metres are under water at the top of the tide, 13 m deep in the east corner, with no region behind. Close it with land; Fraser's Passage does the same with the 126 m of its west edge that follow.
5. **Brown mud, on both sides of our seam.** Not the red-brown of the chart. The colours are at the end.

## The tide
Level = 5 x sin(2 pi (hour + 1) / 12.42), and 2.25 for the 5 on the weakest tides. Same hour as home, more height. One turn lasts 932 real seconds, fifteen and a half minutes.

| | highest | falling | weak, high | half | the last of it | weak, low | lowest | *the chart's own* |
|---|---|---|---|---|---|---|---|---|
| Level | +5 | +3 | +2.25 | 0 | -1.3 | -2.25 | -5 | *+2.2 / -2.2* |
| Water, % of your region | 99.3 | 98.7 | 98.3 | 89 | 71.4 | 48 | 28 | *98.3 / 48.6* |
| Bare, % | 0.7 | 1.3 | 1.7 | 11 | 28.6 | 52 | 72 | *1.7 / 51.4* |

At its fastest the water rises 3.4 cm a real second (home 1.5), and the stream the game makes from it runs 0.84 m a second (home 0.37). Whether that is fun is still to be tried in play; if the ten metres change, run the script again.

## Fixed
- **The seam**, x -3220, y -1820 to -1260: 1,120 heights, one every half metre, in `ground/seams.json`. Every ten metres they are the chart's own; between, ours run straight, up to 5 cm off the chart. Take ours, and there is no step. Do not move that line unless you tell us, and ease into your own ground over the first 60 m.
- **The channel at the seam:** middle at y -1560, floor -5.4, 0.4 m of water at the very lowest and 3.15 m on a weak tide. Yours and ours meet there exactly. Under -5 it is 79 m wide at its narrowest.
- **Our outermost pair of withies** stands 16 m inside our side: red at (-3236, -1514), green at (-3236, -1606). Going in, red is on the north side, to starboard. Keep that all the way.
- **Your bar** (top -1.4) and the deep water on your east side stay where the chart has them.
- **The ground on our side**, so that yours can carry on, by world y: -1820 to -1760 grey shingle and some mud (+0.5 to +1.3) · to -1620 rippled mud with wet mud between (down to -3.6) · to -1510 the channel, wet mud, with bare grey floor in patches in its northern half (-5.4, up to -4.3) · to -1360 rippled and wet mud again (up to -0.7) · to -1270 smooth mud (up to +1.3) · to -1260 grey shingle (+1.5).

## Asked of you
**Land.** With us grass begins at +5.2, and between +3 and +5.2 lies salt marsh. So the shore the chart held dry becomes marsh, and that is lovely; only what must stay dry has to rise.

| Where | Dry on the chart | Floods now | What to do |
|---|---|---|---|
| the refuge (-2640, -1420) | 2,288 m² | all of it, 0.7 m deep, 2.1 hours a turn | top at +6, room for a few people over +5.8 |
| your north-west and south-west corners | 6,800 and 11,248 m² | 4,336 and 5,744 m² | grass over 5.2, marsh below it |

**Edges with no region behind.** Raise the last strip to +5.8 or more, so that nobody can sail off the world; a walker is stopped there as at any shut edge. All four were partly open at home's tide too.

| Edge | Length | Under water at +2.2 | At +5 | Deepest |
|---|---|---|---|---|
| south, y -1980 | 1,200 m | 955 m | 1,051 m, from x -3071 east | 13.4 m |
| west, south of our seam | 160 m | 25 m | 80 m | 3.7 m |
| west, north of our seam | 280 m | 85 m | 161 m | 3.5 m |
| north, x -3220 to -3060 | 160 m | 105 m | 128 m | 7.7 m |

**Marks.** One rule, ours and yours: a withy stands with its foot on ground that dries (-5 or higher) and its top at +5.8. So its height over the ground is 5.8 less the ground.

- The two withies on the chart stand on the channel's floor, on -5.4, 28 and 30 m north of its middle. Move them out to its sides, 43 to 58 m off the middle, where the ground is -4.8. There they are 10.6 m tall; our tallest, `ph_withy_red_deep` and `ph_withy_green_deep` (10.8 m), will do. Eight pairs, 120 m apart, are drawn in the picture.
- The bones (-1.7) and the stumps (-1.5) are for low water. At the top 6.7 and 6.4 m of water lie over them, so they need not stand clear.

**The walker.** He walks 3 m a second and runs 5.5. He wades to half a metre. Deeper he swims, ever slower; past two metres he makes 0.75 m a second. The game never drowns him.

| | Big tide | Weak tide | At home's tide |
|---|---|---|---|
| Flats at -1.4 are bare for | 5.1 h, 382 s | 3.6 h, 267 s | 3.5 h |
| Edge of the water on the middle flats (-1.5) | on half of that ground 9.8 m a second or more, on a quarter 21 | | 3.3 |
| Edge of the water at half tide, higher up the shore | 1.5 m a second | | 0.7 |
| From our shore and back in one low water: walking | 61 % of your region; stays 90 s at the refuge, 0 at the bones | 39 %; 0 at the refuge | |
| The same, running all the way | 80 %; 208 s, 152 s | 53 %; 54 s, 0 at the bones | |

- Caught at -1.4 he has 15 seconds from wet feet until he swims, and 60 until the water is two metres deep. In that minute he makes 94 m, or 124 if he runs while he can. So he must be warned long before: birds lifting, the gutters filling, a bell.
- **The water comes from behind.** The two gutters (-3.6 and -3.2) fill first. The ground round the refuge is an island from -1.93; he can no longer wade off it 13 seconds before ground at -1 gets wet.
- The safe way out there is by boat: let her sit down beside you.

## Boats in the channel
She needs her draught and 0.35 m. From the end of the race's deep water to our Hole, where ships lie afloat, are 1,240 m; she starts at your east line. The speeds are the chart's; coasters and the refrigerated ship go at the packet's. The stream is left out: in the game a whole flood carries a boat 250 m and the ebb takes it back, and no yes or no in the last column changes with it.

| Boat | Draught | Channel open, big and weak tide | She takes | In one tide? |
|---|---|---|---|---|
| dory, rowed | 0.3 | 11.2 h, always | 8.1 h | to the Hole; to the wharf only on a weak tide |
| your first proper boat (lobster boat) | 1.3 | 9.6 h, always | 5.4 h | to the wharf, if she starts 75 to 125 s after low water |
| Cape boat | 1.4 | 9.4 h, always | 5.6 h | to the wharf, 75 to 100 s after low water |
| longliner, island coaster | 2.9 | 8 h, 11.2 h | 6.8, 7.4 h | to the Hole; to the wharf on the next tide |
| fuel coaster | 3.2 | 7.7 h, 10 h | 7.4 h | the same, but on a big tide only if she starts 130 to 185 s after low water |
| refrigerated ship, packet | 4.9, 5.0 | 6.3 and 6.2 h, 6.5 and 6.3 h | 7.4 h | **no: the water leaves before she is through** |

So the good voyage is: through the race at low slack, wait an hour for the flood, come up with it. At high slack it is too late on a big tide.

**The race.** The bar still sends boats through Fraser's Passage, but not round high water. The back way round through your two gutters is -3.6 at its shallowest, and with ten metres it opens for longer: 4.8 hours a turn for the packet where the chart had 2.6.

**The chart's lighters** cross your flats. The packet and the tanker lie in Timber Bay, and a small carrier (2.1 m) brings their goods: down x -2280, over the east gutter at (-2351, -1581), a wait in the channel at (-2600, -1640), up to our wharf on the next tide. On a big tide only 0.4 m is left where she waits, so she sits on the mud.

## Only advice
1. **A saddle at -1.4 across each gutter**, 80 to 140 m north of the channel's middle. The way round is then no better than the bar: 2.6 hours for the packet on a big tide and none on a weak one, 4.7 for a coaster, 6 for a lobster boat. Leave the bar as it is and accept that: at the top of the tide small boats go straight over, and that is how it should feel. A bar that stopped even a lobster boat would have to stand at +3.4. The lighters cross the east saddle and still get over it, on every tide.
2. **The big ships.** Simplest: show them lying in the Hole and never under way on your flats. Or leave them in Timber Bay, as the chart does. If one is to be seen coming, make a pool half way, near x -2674, as deep as our Hole (-11), where she waits a tide, and the lighters too. A whole channel at -8.9, or a ship at 2.8 m a second, would just do it, with a minute to spare; both change more.

## The waters further out
**The change of tide lies outside your region**, by one rule for all three neighbours: ten metres to 40 m beyond your line, home's 4.4 from 700 m, a straight slope between. By distance, so the three agree where they touch. At the worst moment the water then slopes 42 cm in 100 m (19 on a weak tide). The fastest boat on the chart sees 1.3 cm a second from it, the fastest in the game 1.8; home's own tide is 1.5. Together with the tide it is never over 3.8, and 3.4 is what your flats have anyway.

| Neighbour | Depth at your line, at half tide | Deeper than 10 m | What it means there |
|---|---|---|---|
| Timber Bay, y -980 | 3.5 to 5.6 m west of x -2640, 12 to 70 m east of x -2540 | 270 to 380 m out; never along its west edge | done by y -280, 120 m before the door to Port St. Aubin, which keeps its 6 m. **Its west edge**, y -980 to -160, has no shore on the chart (ground -2.7 to +1.3): all 820 m are under water at the top of a big tide, with no region behind. It needs land. Anchorages: 25.3 and 9.5 m left at the lowest |
| Fraser's Passage, x -2020 | 6 to 24 m south of the bar, the bar at -1.4, 57 to 70 m north of it | at once, but 380 to 420 m out at y -1810 to -1750 | done by x -1320. **Gate Island** lies in the change: the water comes to +4.7 at its west end, +3.8 at its east. Of 10,000 m² that the chart holds dry 2,400 stay so; the top is 5.29, at (-1860, -1764). The light needs rock at +5.5; its mark on the chart stands in 9.6 m of water at half tide. South shore: 1 of 23 hectares floods. 126 m of the west edge, y -2106 to -1980, need closing |
| South Water, y -1480 to -980 | 70 m | at once | nothing but water: done by x -1320. No shore, no work |

**In the game** there is one level at a time, for the whole screen. With a hard line between two regions the water jumps 2.8 m at worst, 69 drawn pixels (31 on a weak tide), and it is under 30 cm only 7 % of the time. At Timber Bay's line a boat in 2.9 m of water would find herself in 0.1. A dark screen does not help her there.

**The smallest first version:** keep one level for the whole screen, but let the height of the tide follow the player's place by the rule above. Across a screen of 40 m that is wrong by 17 cm, four pixels; across the packet's 90 m, nine. Nothing has to be drawn differently. Later the level can be asked for at every point.

## The brown
Dark to light, by day. In winter the mud keeps its colours; ice and slush lie on it, and the wet shine turns grey.

| For | Ours | Instead of the chart's |
|---|---|---|
| mud, open flats | `#473828 #604d37 #7a6447 #917a5b #ab9677` | mudflat `#4f3a30 #5f473a #6f5545 #7e6250 #8c705c #9b8069` |
| soft smooth mud | `#4d3e2c #67543c #826c4e #988262 #b19d7e` | mudflat |
| wet mud, channel floor | `#3a2f22 #4f402e #66533c #7d6950 #958166` | mudwet `#46362f #53413a #614d44 #6f5b51 #7e6a60 #8f7d74` |
| sides of channel and gutters, marsh edge | `#3a2f22 #4e4030 #5e4d38 #705c44 #887258` | mudwet |
| film of water, day; winter | `#5d5548 #7d7465 #958c7b #aea592 #c6beab`; `#5b5a55 #7b7c78 #969995 #b0b5b3 #ccd2d1` | |
| winter: ice crust; slush | `#7d8c98 #a3b2bb #c3ced3 #dbe2e4 #eef2f2`; `#5c5a52 #78766c #95938a #b1b1aa #cccecb` | |
| marsh grass, summer; winter | `#4b5029 #6a7038 #8c8d48 #aca65a #c8bd78`; `#57503c #7b7155 #9c9070 #b9ad8c #d3c9ac` | |
| water, shoal to deep | `#a89f88 #9d947f #8c8876 #7e7f71 #717669 #676d64 #5c645f` | shoal `#8f8478`, deep `#7c7470`, channel `#6c686a` |
