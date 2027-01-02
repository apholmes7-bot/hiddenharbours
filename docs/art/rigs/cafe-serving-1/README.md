# cafe-serving-1: soup at The Big Pot

What the kit `shops-you-fit-out-1` (on `feat/big-pot-cafe`) lacks for serving soup, and its table movements on rig 13. `node bake.cjs` writes `pictures/`, `pieces.json`, `clips.json`; `node bake.cjs check` measures the clips on every body; `node sheets.cjs <folder>` makes the review picture (see its first lines for what it needs).

| File | What it is |
|---|---|
| `pictures/Bowl_*`, `Bowls_1..4` | the bowl empty, full, full with its spoon, half, used, used with its spoon, with suds; one to four clean ones |
| `pictures/Plate_*`, `Cup*`, `Spoon` | bread, crumbs, a cup full and empty, the spoon on the table |
| `pictures/BigPot_ladleOut` | the big pot, eight headings, for while `ladleBowl` has the ladle |
| `pictures/Sink_clear` | the sink, east end free, the water in the basin before the one who washes |
| `../character/rig13/Art/characterIsoRig13.cafe.js` | the clips; load after `.ferry`, before `.poses` |
| `../character/rig13/Art/cafeProps.js` | what is in the hands, as faces; `CafeProps.named(pin)` gives the piece for a pin |

**One bowl.** The pictures are the held faces painted by the figures' own painter, so the bowl does not change when a hand lets go. Pivot: the middle of the foot, 32 pixels to the metre, the same at every heading. In two hands its foot hangs 0.045 m under the middle of the palms; on the left palm alone it stands 0.03 m over it.

**Places.** Seated, the bowl is 0.42 m ahead of the seat. At the pot one stands 0.70 m from its middle. At the sink one stands 0.80 m south of its middle; the clean stack's foot is 0.48 m east and 0.15 m south of the sink's middle, 0.90 m up (`washBowl` leaves the bowl there, `bowlTake` takes it from there).

**Order.** `spoonUp`, `eatSeated` as often as wanted with `soupRest` between, `spoonDown`, `coinsSeated`. `bowlTake`, walk, `ladleBowl`, walk, `dishSet`; `dishTake`, walk, `washBowl`. On one's feet with a bowl in both hands: `eatStanding`, four spoonfuls. `clips.json` has frames, seconds, ends, and the frame at which each thing changes hands or state.

**Source.** Clips 1 to 6 are the kit's own, written for rig 12, with the seated bowl 0.02 m further ahead and the serving ones opened to the two small bodies.
