# The ferry's day

`ferryDay.cjs` gives `ferryAt(day, secondsOfDay, tide)`: her place, heading, speed, leading end, ramps, span, lights, and every car and walker, worked out from those three numbers. Nothing is kept or saved. A game day is 1800 real seconds, an hour by the clock 75.

**Proposed speed: 6 m a real second, and one sailing each way a day.** One ship goes out at 07:00; her sister crosses the east edge at 13:41, is berthed at 17:14 and sleeps here. The 1442 m from berth to east edge take 4.4 minutes at the screen, 3.5 hours by the clock.

| Speed | Berth to edge, real minutes | By the clock | Her sister berthed here |
|---|---|---|---|
| 3.2 m/s, the coastal packet’s most | 8.3 | 6.6 h | 02:11 |
| 4.5 m/s | 5.9 | 4.7 h | 20:38 |
| 6 m/s, proposed | 4.4 | 3.5 h | 17:14 |
| 8 m/s | 3.3 | 2.7 h | 14:40 |
| 10 m/s | 2.7 | 2.1 h | 13:08 |

The last column has her leave the far shore at 07:00, with 2458 m of open strait between.

## The hours

**All of them come from one small table, `hours.json`.** Change a number there and `ferryAt` and this page follow. They are approved: away at 07:00, her sister in at 17:14. Worked out, never sailed.

| | Leaves her berth | Enters the strait | Leaves the strait | Berthed |
|---|---|---|---|---|
| The ship from here | 07:00 | 10:32, our east edge | 16:00 | 17:14, far shore |
| Her sister, from the far shore | 07:00 | 08:14 | 13:41, our east edge | 17:14, here |

They pass at 12:07, 710 m outside our east edge, so nobody here sees them meet. Emptying a ship takes 94 real seconds.

**The other choice:** with `leaves_far_shore` at 9.8 (09:48) she crosses our edge at 16:29 and is berthed at 20:02; they pass at 13:31.

## Two ships

Two sisters, the first (`island_ferry`) and the second (`island_ferry_2`). One leaves each shore every morning and sleeps at the far berth. So the ship that came in yesterday leaves this morning, and later today the other comes in. `ferryAt` gives `ship` (`a` or `b`) and `hull`. On odd days the first ship goes out from here and the second comes in; on even days the other way about.

| Day | Leaves here in the morning | Comes in later |
|---|---|---|
| 1 | first | second |
| 2 | second | first |
| 3 | first | second |

## Step by step (day 5, the Saturday boat)

| Clock | Second | What | Ship | Where she is | m/s | Leading end |
|---|---|---|---|---|---|---|
| 00:00 | 0 | night at the berth | first | -9, 130 |  |  |
| 05:27 | 409 | walkers on | first | -9, 130 |  |  |
| 05:48 | 435 | cars on | first | -9, 130 |  |  |
| 06:50 | 513 | the span lifts | first | -9, 130 |  |  |
| 07:00 | 525 | leaving | first | -9, 130 |  | stern |
| 07:40 | 575 | on the loop | first | -150, 97 | 6.0 | stern |
| 08:24 | 630 | going out | first | -12, -100 | 6.0 | stern |
| 10:33 | 791 | away |  | beyond the edge |  |  |
| 13:42 | 1027 | coming in | second | 948, -88 | 6.0 | bow |
| 15:58 | 1198 | on the loop | second | -78, -100 | 6.0 | bow |
| 16:34 | 1243 | slowing for the dolphins | second | -146, 101 | 5.9 | bow |
| 17:14 | 1293 | lines ashore | second | -9, 130 |  |  |
| 17:22 | 1303 | the span comes down | second | -9, 130 |  |  |
| 17:29 | 1311 | cars off | second | -9, 130 |  |  |
| 18:18 | 1373 | walkers off | second | -9, 130 |  |  |
| 18:30 | 1387 | evening at the berth | second | -9, 130 |  |  |
| 22:00 | 1650 | night at the berth | second | -9, 130 |  |  |

Cars come off in a file, each a length and 3.5 m after the one before; then the walkers. In the morning walkers board first, then the lanes in order. Coming in she keeps y -88 on the straight, going out y -112: 12 m to starboard of the middle, so a 108 m ship can pass her port side to port side.

## Seen from the neighbours

From St Peters' corner (-190, -219) and from the nearest point of the East Water's north edge. She passes that edge 107 m off. Bearings: 0 north, 90 east.

| Clock | What | From the corner: metres, bearing | From the East Water: metres, bearing |
|---|---|---|---|
| 07:20 | leaving | 377, 22 | 349, 0 |
| 07:40 | on the loop | 319, 7 | 316, 0 |
| 08:00 | on the loop | 179, 6 | 178, 0 |
| 08:20 | on the loop | 190, 51 | 119, 0 |
| 08:40 | going out | 320, 69 | 116, 0 |
| 09:00 | going out | 460, 77 | 107, 0 |
| 09:20 | going out | 607, 80 | 107, 0 |
| 09:40 | going out | 755, 82 | 107, 0 |
| 10:00 | going out | 904, 83 | 174, 52 |
| 10:20 | going out | 1053, 84 | 307, 70 |
| 14:00 | coming in | 1009, 83 | 273, 61 |
| 14:20 | coming in | 860, 81 | 159, 34 |
| 14:40 | coming in | 712, 79 | 131, 0 |
| 15:00 | coming in | 565, 77 | 131, 0 |
| 15:20 | coming in | 421, 72 | 131, 0 |
| 15:40 | coming in | 277, 65 | 119, 0 |
| 16:00 | on the loop | 157, 40 | 121, 0 |
| 16:20 | on the loop | 223, 1 | 223, 0 |
| 16:40 | slowing for the dolphins | 349, 13 | 340, 0 |
| 17:00 | slowing for the dolphins | 385, 25 | 349, 0 |

## Things to know

- **At the berth she is drawn 2.6 m lower on the map than she lies** (`picture_dy`). The quay's ground at +3.4 is drawn flat, so all that floats beside it must sit lower in the picture. It eases in over her last 61 m.
- The far berth and the strait beyond the edge are only hours here, not places. In that time `ferryAt` says she is away.
- `load` follows the day of the week and the call: Saturdays full, else empty, half or full.
