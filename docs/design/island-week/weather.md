# The first week's weather, hour by hour

Worked out by `weather.cjs` from the game's own sums (wind, fog, tide), the clock, and the world number saved in the St Peters
scene (12345). **Nothing on this page changes the game.** Run `node weather.cjs` again if any of those numbers change.

- Day 1 is a Monday. The player steps ashore at 07:30; the hours before that are given only so the sums are whole.
- One hour here is 75 seconds of play. Tide is in metres above or below the middle; the higher the number, the less beach.
- **Wind today** is what the St Peters scene holds now: never more than 5.7 m/s. **Wind meant** is `Wind_StPeters.asset`: up to 24,
  with 13.5 set aside for passing weather. That file is not joined to the scene.
- Each wind is a two hour look around the half hour, the way Basil reads it, and is named by where it comes FROM.
- **Stay home** means some puff in that hour reaches 8 m/s. Basil calls that too much for a dory, and the dory's own sheet stops at the sea that
  goes with it. **Take care** means a puff between 6 and 8.
- The sky is the same in both columns: the game's fog does not listen to the wind.

## The week at a glance

| Day | Tide turns (metres) | Sand bare enough for clams | Fog hours | Strongest puff, today | Strongest puff, meant |
|---|---|---|---|---|---|
| 1 Monday | high 02:06 (2.20), low 08:19 (-2.19), high 14:31 (2.18), low 20:44 (-2.16) | 05:13 to 11:26, 17:38 to 23:51 | 22:00 to 24:00 | 5.0 after 23:00 | 9.6 after 00:00 |
| 2 Tuesday | high 02:56 (2.12), low 09:08 (-2.09), high 15:21 (2.04), low 21:34 (-1.99) | 06:04 to 12:16, 18:29 to 24:00 | 00:00 to 03:00, 09:00 to 15:00 | 5.0 after 00:00 | 4.9 after 00:00 |
| 3 Wednesday | high 03:46 (1.94), low 09:59 (-1.88), high 16:11 (1.81), low 22:23 (-1.75) | 00:00 to 00:41, 06:54 to 13:07, 19:19 to 24:00 | 04:00 to 07:00, 17:00 to 19:00 | 4.5 after 01:00 | 4.2 after 01:00 |
| 4 Thursday | high 04:36 (1.68), low 10:49 (-1.61), high 17:01 (1.54), low 23:14 (-1.47) | 00:00 to 01:32, 07:45 to 13:57, 20:10 to 24:00 | 10:00 to 14:00 | 4.6 after 12:00 | 6.2 after 11:00 |
| 5 Friday | high 05:26 (1.40), low 11:39 (-1.34), high 17:52 (1.27) | 00:00 to 02:22, 08:35 to 14:48, 21:00 to 24:00 | 03:00 to 08:00 | 4.1 after 18:00 | 3.5 after 18:00 |
| 6 Saturday | low 00:04 (-1.22), high 06:17 (1.16), low 12:30 (-1.12), high 18:43 (1.08) | 00:00 to 03:13, 09:25 to 15:38, 21:51 to 24:00 | 05:00 to 07:00 | 4.6 after 06:00 | 15.5 after 23:00 |
| 7 Sunday | low 00:55 (-1.05), high 07:08 (1.02), low 13:21 (-1.00), high 19:34 (0.99) | 00:00 to 04:03, 10:16 to 16:29, 22:41 to 24:00 | none | 5.0 after 01:00 | 15.5 after 00:00 |

## Hours a dory should stay home

| Day | Wind today: stay home | Wind today: take care | Wind meant: stay home | Wind meant: take care |
|---|---|---|---|---|
| 1 Monday | none | none | 00:00 to 02:00 | 02:00 to 04:00 |
| 2 Tuesday | none | none | none | none |
| 3 Wednesday | none | none | none | none |
| 4 Thursday | none | none | none | 10:00 to 12:00 |
| 5 Friday | none | none | none | none |
| 6 Saturday | none | none | 20:00 to 24:00 | 19:00 to 20:00 |
| 7 Sunday | none | none | 00:00 to 06:00 | 06:00 to 07:00 |

## What the week says

1. **With today's wind there is no bad hour at all.** A player who asks Basil every morning hears seven fair answers.
2. **With the wind meant for the island there is one real blow, and it lands on Saturday night.** It passes 8 m/s in the hour after 20:00 on Saturday,
   peaks at 15.5, and is under 8 again from 06:00 on Sunday. The proposed supper is on while it gets up. Nobody has to arrange that; it is in the sums.
   There is also the tail of an older blow before sunrise on Monday, over before he lands.
3. **It is a dry week.** Rain needs short sight and a rough sea together, and here they hardly touch: 6 hours with any rain in them at all,
   the wettest 9 parts in a hundred (Tuesday 00:00, either wind; Tuesday 12:00, either wind; Tuesday 13:00, either wind; Thursday 10:00, meant wind only; Thursday 11:00, meant wind only; Thursday 12:00, meant wind only). The Saturday blow comes under a clear sky.
   No line on these pages speaks of rain.
4. **The tides take off all week.** Monday's low is the lowest and Sunday's the highest low, 2.19 below against 1.00. The talk that plays on the flats
   today says the opposite ("further out than it was yesterday", "further still by the weekend, springs"): it is wrong every evening of the first week.
   A true one is offered in `overheard.md`.
5. **Low water walks from breakfast to dinner time**, about fifty minutes later each day, so the digging and the bare slip move across the morning by themselves.
6. **Fog has its own days:** Tuesday around noon, Wednesday early and again at supper time, Thursday late morning, Friday before breakfast, Saturday early.

If the meant wind is ever joined to the scene, note that one of the two sea readings looks at the scene's own numbers and not at the file:
`EnvironmentService.SeaState01At` reads the saved profile, `WaveWindAt` reads the file. Fix that in the same change or the sea will not match the wind.

## Day 1, Monday

Tide: high 02:06 (2.20), low 08:19 (-2.19), high 14:31 (2.18), low 20:44 (-2.16).

| Hour | Tide at half past | Sky | Wind today | Wind meant | Dory, today | Dory, meant |
|---|---|---|---|---|---|---|
| 00:00 | +1.51 making | clear | 2.2 sou'west | 8.6 sou'west | fair | **stay home** |
| 01:00 | +2.10 high water | clear | 2.4 sou'west | 8.1 sou'west | fair | **stay home** |
| 02:00 | +2.16 high water | clear | 2.7 sou'west | 7.2 sou'west | fair | take care |
| 03:00 | +1.67 going | clear | 2.9 sou'west | 5.9 sou'west | fair | take care |
| 04:00 | +0.77 going | clear | 2.8 sou'west | 4.4 sou'west | fair | fair |
| 05:00 | -0.32 going | haze | 2.4 sou'west | 2.8 west | fair | fair |
| 06:00 | -1.33 going | haze | 2.4 sou'west | 2.0 west | fair | fair |
| 07:00 | -2.01 going | haze | 2.3 sou'west | 1.5 sou'west | fair | fair |
| 08:00 | -2.18 low water | haze | 1.9 sou'west | 0.8 sou'west | fair | fair |
| 09:00 | -1.81 making | haze | 1.9 sou'west | 0.7 sou'west | fair | fair |
| 10:00 | -0.98 making | haze | 1.7 sou'west | 0.3 still | fair | fair |
| 11:00 | +0.09 making | haze | 1.8 sou'west | 0.4 still | fair | fair |
| 12:00 | +1.13 making | haze | 1.5 sou'west | 0.2 still | fair | fair |
| 13:00 | +1.89 making | haze | 1.8 sou'west | 0.6 sou'west | fair | fair |
| 14:00 | +2.18 high water | clear | 2.1 sou'west | 0.8 sou'west | fair | fair |
| 15:00 | +1.92 going | clear | 2.0 sou'west | 0.8 sou'west | fair | fair |
| 16:00 | +1.18 going | clear | 2.0 sou'west | 0.8 sou'west | fair | fair |
| 17:00 | +0.14 going | clear | 1.6 sou'west | 0.4 still | fair | fair |
| 18:00 | -0.92 going | clear | 2.2 sou'west | 1.1 sou'west | fair | fair |
| 19:00 | -1.75 going | clear | 2.7 sou'west | 1.8 sou'west | fair | fair |
| 20:00 | -2.14 low water | clear | 2.9 sou'west | 2.1 sou'west | fair | fair |
| 21:00 | -1.99 making | haze | 2.9 sou'west | 2.3 sou'west | fair | fair |
| 22:00 | -1.35 making | fog | 3.2 sou'west | 2.8 sou'west | fair | fair |
| 23:00 | -0.37 making | thick fog | 3.7 sou'west | 3.5 sou'west | fair | fair |

## Day 2, Tuesday

Tide: high 02:56 (2.12), low 09:08 (-2.09), high 15:21 (2.04), low 21:34 (-1.99).

| Hour | Tide at half past | Sky | Wind today | Wind meant | Dory, today | Dory, meant |
|---|---|---|---|---|---|---|
| 00:00 | +0.70 making | thick fog | 4.0 sou'west | 3.8 sou'west | fair | fair |
| 01:00 | +1.59 making | thick fog | 3.5 sou'west | 3.1 sou'west | fair | fair |
| 02:00 | +2.07 high water | fog | 3.1 sou'west | 2.5 sou'west | fair | fair |
| 03:00 | +2.04 high water | haze | 2.7 sou'west | 1.8 sou'west | fair | fair |
| 04:00 | +1.50 going | clear | 2.4 sou'west | 1.2 sou'west | fair | fair |
| 05:00 | +0.58 going | clear | 2.6 sou'west | 1.3 sou'west | fair | fair |
| 06:00 | -0.47 going | clear | 2.5 sou'west | 1.2 sou'west | fair | fair |
| 07:00 | -1.40 going | clear | 2.5 sou'west | 1.3 sou'west | fair | fair |
| 08:00 | -1.98 low water | haze | 2.9 sou'west | 2.0 sou'west | fair | fair |
| 09:00 | -2.05 low water | fog | 3.1 sou'west | 2.5 sou'west | fair | fair |
| 10:00 | -1.62 making | fog | 3.7 south | 3.5 south | fair | fair |
| 11:00 | -0.78 making | thick fog | 4.0 south | 3.9 south | fair | fair |
| 12:00 | +0.25 making | thick fog | 4.1 south | 4.0 south | fair | fair |
| 13:00 | +1.21 making | thick fog | 4.3 south | 4.2 sou'west | fair | fair |
| 14:00 | +1.86 making | fog | 3.6 sou'west | 3.3 sou'west | fair | fair |
| 15:00 | +2.04 high water | haze | 3.4 sou'west | 3.0 sou'west | fair | fair |
| 16:00 | +1.71 going | haze | 3.6 sou'west | 3.2 west | fair | fair |
| 17:00 | +0.96 going | haze | 3.8 west | 3.4 west | fair | fair |
| 18:00 | -0.03 going | clear | 3.6 west | 3.1 west | fair | fair |
| 19:00 | -1.00 going | clear | 3.2 west | 2.8 west | fair | fair |
| 20:00 | -1.71 going | clear | 3.3 west | 2.9 west | fair | fair |
| 21:00 | -1.99 low water | clear | 3.5 west | 3.1 west | fair | fair |
| 22:00 | -1.77 making | clear | 3.7 west | 3.4 west | fair | fair |
| 23:00 | -1.11 making | clear | 3.4 west | 3.2 west | fair | fair |

## Day 3, Wednesday

Tide: high 03:46 (1.94), low 09:59 (-1.88), high 16:11 (1.81), low 22:23 (-1.75).

| Hour | Tide at half past | Sky | Wind today | Wind meant | Dory, today | Dory, meant |
|---|---|---|---|---|---|---|
| 00:00 | -0.18 making | clear | 3.9 west | 3.6 west | fair | fair |
| 01:00 | +0.79 making | clear | 3.5 sou'west | 3.2 west | fair | fair |
| 02:00 | +1.55 making | haze | 3.2 sou'west | 2.7 west | fair | fair |
| 03:00 | +1.92 high water | haze | 2.9 sou'west | 2.2 sou'west | fair | fair |
| 04:00 | +1.81 high water | fog | 2.5 sou'west | 1.7 sou'west | fair | fair |
| 05:00 | +1.24 going | fog | 2.5 sou'west | 1.6 sou'west | fair | fair |
| 06:00 | +0.38 going | fog | 2.4 sou'west | 1.3 sou'west | fair | fair |
| 07:00 | -0.58 going | haze | 2.7 sou'west | 1.7 sou'west | fair | fair |
| 08:00 | -1.37 going | haze | 2.7 sou'west | 1.8 sou'west | fair | fair |
| 09:00 | -1.82 low water | clear | 2.5 sou'west | 1.6 sou'west | fair | fair |
| 10:00 | -1.81 low water | clear | 2.5 sou'west | 1.5 sou'west | fair | fair |
| 11:00 | -1.35 making | clear | 2.8 sou'west | 1.9 sou'west | fair | fair |
| 12:00 | -0.56 making | clear | 3.1 sou'west | 2.2 sou'west | fair | fair |
| 13:00 | +0.37 making | clear | 2.5 sou'west | 1.5 sou'west | fair | fair |
| 14:00 | +1.19 making | clear | 2.6 sou'west | 1.6 sou'west | fair | fair |
| 15:00 | +1.71 high water | haze | 3.0 south | 2.0 south | fair | fair |
| 16:00 | +1.79 high water | haze | 2.9 south | 1.9 south | fair | fair |
| 17:00 | +1.43 going | fog | 2.4 south | 1.3 south | fair | fair |
| 18:00 | +0.72 going | fog | 2.4 south | 1.3 south | fair | fair |
| 19:00 | -0.17 going | haze | 2.6 south | 1.5 south | fair | fair |
| 20:00 | -1.00 going | haze | 2.4 south | 1.2 south | fair | fair |
| 21:00 | -1.57 going | clear | 2.1 sou'west | 0.9 sou'west | fair | fair |
| 22:00 | -1.74 low water | clear | 2.1 sou'west | 0.9 sou'west | fair | fair |
| 23:00 | -1.48 making | clear | 2.6 sou'west | 1.5 sou'west | fair | fair |

## Day 4, Thursday

Tide: high 04:36 (1.68), low 10:49 (-1.61), high 17:01 (1.54), low 23:14 (-1.47).

| Hour | Tide at half past | Sky | Wind today | Wind meant | Dory, today | Dory, meant |
|---|---|---|---|---|---|---|
| 00:00 | -0.85 making | clear | 2.4 sou'west | 1.3 sou'west | fair | fair |
| 01:00 | -0.02 making | clear | 2.2 sou'west | 1.3 sou'west | fair | fair |
| 02:00 | +0.81 making | clear | 2.3 sou'west | 1.8 sou'west | fair | fair |
| 03:00 | +1.42 making | clear | 2.2 sou'west | 2.1 sou'west | fair | fair |
| 04:00 | +1.68 high water | clear | 2.2 south | 2.7 south | fair | fair |
| 05:00 | +1.51 going | clear | 1.9 south | 2.9 south | fair | fair |
| 06:00 | +0.97 going | clear | 1.5 south | 2.9 south | fair | fair |
| 07:00 | +0.19 going | clear | 1.7 sou'west | 3.5 sou'west | fair | fair |
| 08:00 | -0.62 going | clear | 2.2 sou'west | 4.1 sou'west | fair | fair |
| 09:00 | -1.26 going | haze | 3.1 sou'west | 5.1 sou'west | fair | fair |
| 10:00 | -1.59 low water | fog | 3.6 sou'west | 5.4 sou'west | fair | take care |
| 11:00 | -1.51 low water | fog | 3.8 sou'west | 5.3 sou'west | fair | take care |
| 12:00 | -1.06 making | fog | 3.7 sou'west | 4.6 sou'west | fair | fair |
| 13:00 | -0.35 making | fog | 3.1 sou'west | 3.4 west | fair | fair |
| 14:00 | +0.43 making | haze | 2.8 sou'west | 2.5 west | fair | fair |
| 15:00 | +1.10 making | haze | 2.2 sou'west | 1.4 west | fair | fair |
| 16:00 | +1.48 high water | clear | 1.6 west | 0.5 still | fair | fair |
| 17:00 | +1.49 high water | clear | 1.9 sou'west | 0.7 west | fair | fair |
| 18:00 | +1.13 going | clear | 2.0 sou'west | 0.7 sou'west | fair | fair |
| 19:00 | +0.49 going | clear | 2.3 sou'west | 0.9 sou'west | fair | fair |
| 20:00 | -0.26 going | clear | 1.9 sou'west | 0.5 sou'west | fair | fair |
| 21:00 | -0.94 going | clear | 1.7 sou'west | 0.4 still | fair | fair |
| 22:00 | -1.37 low water | haze | 1.8 south | 0.5 south | fair | fair |
| 23:00 | -1.46 low water | haze | 2.0 south | 0.7 south | fair | fair |

## Day 5, Friday

Tide: high 05:26 (1.40), low 11:39 (-1.34), high 17:52 (1.27).

| Hour | Tide at half past | Sky | Wind today | Wind meant | Dory, today | Dory, meant |
|---|---|---|---|---|---|---|
| 00:00 | -1.18 making | haze | 1.7 south | 0.5 still | fair | fair |
| 01:00 | -0.61 making | haze | 1.0 sou'west | 0.0 still | fair | fair |
| 02:00 | +0.10 making | haze | 1.2 sou'west | 0.1 still | fair | fair |
| 03:00 | +0.77 making | fog | 1.4 sou'west | 0.1 still | fair | fair |
| 04:00 | +1.24 making | fog | 1.4 sou'west | 0.1 still | fair | fair |
| 05:00 | +1.40 high water | thick fog | 1.6 sou'west | 0.3 still | fair | fair |
| 06:00 | +1.21 going | thick fog | 1.3 sou'west | 0.1 still | fair | fair |
| 07:00 | +0.71 going | fog | 1.5 sou'west | 0.2 still | fair | fair |
| 08:00 | +0.05 going | haze | 1.4 sou'west | 0.2 still | fair | fair |
| 09:00 | -0.61 going | haze | 1.7 sou'west | 0.4 still | fair | fair |
| 10:00 | -1.11 going | clear | 2.1 sou'west | 0.8 sou'west | fair | fair |
| 11:00 | -1.33 low water | clear | 2.0 sou'west | 0.8 sou'west | fair | fair |
| 12:00 | -1.21 making | clear | 2.1 sou'west | 1.0 sou'west | fair | fair |
| 13:00 | -0.80 making | clear | 2.4 sou'west | 1.2 sou'west | fair | fair |
| 14:00 | -0.19 making | clear | 2.4 sou'west | 1.4 sou'west | fair | fair |
| 15:00 | +0.46 making | clear | 2.5 sou'west | 1.5 sou'west | fair | fair |
| 16:00 | +0.98 making | haze | 3.0 sou'west | 2.2 sou'west | fair | fair |
| 17:00 | +1.25 high water | haze | 3.2 sou'west | 2.6 sou'west | fair | fair |
| 18:00 | +1.21 high water | haze | 3.5 sou'west | 2.8 sou'west | fair | fair |
| 19:00 | +0.86 going | haze | 3.2 sou'west | 2.5 sou'west | fair | fair |
| 20:00 | +0.31 going | haze | 3.1 sou'west | 2.3 sou'west | fair | fair |
| 21:00 | -0.31 going | clear | 2.4 sou'west | 1.5 sou'west | fair | fair |
| 22:00 | -0.85 going | clear | 2.1 sou'west | 1.1 sou'west | fair | fair |
| 23:00 | -1.17 low water | clear | 2.0 south | 0.9 south | fair | fair |

## Day 6, Saturday

Tide: low 00:04 (-1.22), high 06:17 (1.16), low 12:30 (-1.12), high 18:43 (1.08).

| Hour | Tide at half past | Sky | Wind today | Wind meant | Dory, today | Dory, meant |
|---|---|---|---|---|---|---|
| 00:00 | -1.19 low water | clear | 1.9 sou'west | 0.8 sou'west | fair | fair |
| 01:00 | -0.92 making | clear | 2.2 sou'west | 1.1 sou'west | fair | fair |
| 02:00 | -0.42 making | haze | 2.8 sou'west | 2.0 sou'west | fair | fair |
| 03:00 | +0.18 making | haze | 3.1 sou'west | 2.4 sou'west | fair | fair |
| 04:00 | +0.72 making | haze | 3.6 sou'west | 3.1 sou'west | fair | fair |
| 05:00 | +1.07 making | fog | 3.6 west | 3.2 west | fair | fair |
| 06:00 | +1.16 high water | fog | 3.5 west | 3.1 west | fair | fair |
| 07:00 | +0.95 going | haze | 3.3 sou'west | 2.8 west | fair | fair |
| 08:00 | +0.51 going | haze | 3.1 sou'west | 2.6 sou'west | fair | fair |
| 09:00 | -0.05 going | haze | 3.2 sou'west | 2.7 sou'west | fair | fair |
| 10:00 | -0.59 going | haze | 2.8 sou'west | 2.2 sou'west | fair | fair |
| 11:00 | -0.98 going | clear | 2.6 sou'west | 2.0 sou'west | fair | fair |
| 12:00 | -1.12 low water | clear | 2.6 sou'west | 1.9 sou'west | fair | fair |
| 13:00 | -0.98 making | clear | 2.9 sou'west | 2.3 sou'west | fair | fair |
| 14:00 | -0.60 making | clear | 2.9 sou'west | 2.2 sou'west | fair | fair |
| 15:00 | -0.07 making | clear | 2.7 sou'west | 1.9 sou'west | fair | fair |
| 16:00 | +0.47 making | clear | 2.1 west | 1.5 west | fair | fair |
| 17:00 | +0.88 making | clear | 2.6 west | 2.7 west | fair | fair |
| 18:00 | +1.07 high water | clear | 2.7 west | 4.1 west | fair | fair |
| 19:00 | +0.99 going | clear | 2.8 west | 5.9 west | fair | take care |
| 20:00 | +0.67 going | clear | 2.7 west | 8.1 west | fair | **stay home** |
| 21:00 | +0.18 going | clear | 3.0 west | 10.5 west | fair | **stay home** |
| 22:00 | -0.35 going | clear | 3.4 west | 12.8 west | fair | **stay home** |
| 23:00 | -0.78 going | clear | 4.0 west | 14.4 west | fair | **stay home** |

## Day 7, Sunday

Tide: low 00:55 (-1.05), high 07:08 (1.02), low 13:21 (-1.00), high 19:34 (0.99).

| Hour | Tide at half past | Sky | Wind today | Wind meant | Dory, today | Dory, meant |
|---|---|---|---|---|---|---|
| 00:00 | -1.02 low water | clear | 4.4 west | 14.9 west | fair | **stay home** |
| 01:00 | -1.00 low water | clear | 4.3 sou'west | 14.1 west | fair | **stay home** |
| 02:00 | -0.73 making | clear | 3.9 sou'west | 12.4 sou'west | fair | **stay home** |
| 03:00 | -0.28 making | clear | 4.0 sou'west | 11.0 sou'west | fair | **stay home** |
| 04:00 | +0.23 making | haze | 4.1 sou'west | 9.4 sou'west | fair | **stay home** |
| 05:00 | +0.69 making | haze | 4.2 sou'west | 8.0 sou'west | fair | **stay home** |
| 06:00 | +0.97 high water | haze | 3.8 sou'west | 6.1 sou'west | fair | take care |
| 07:00 | +1.00 high water | clear | 3.8 sou'west | 4.9 sou'west | fair | fair |
| 08:00 | +0.79 going | clear | 3.2 sou'west | 3.3 sou'west | fair | fair |
| 09:00 | +0.38 going | clear | 2.9 sou'west | 2.3 sou'west | fair | fair |
| 10:00 | -0.12 going | clear | 2.3 sou'west | 1.2 sou'west | fair | fair |
| 11:00 | -0.59 going | clear | 1.8 west | 0.5 west | fair | fair |
| 12:00 | -0.91 going | clear | 2.0 west | 0.7 west | fair | fair |
| 13:00 | -1.00 low water | clear | 2.2 west | 1.0 west | fair | fair |
| 14:00 | -0.84 making | clear | 2.6 sou'west | 1.5 west | fair | fair |
| 15:00 | -0.47 making | clear | 2.6 sou'west | 1.7 sou'west | fair | fair |
| 16:00 | +0.02 making | clear | 3.0 sou'west | 2.4 sou'west | fair | fair |
| 17:00 | +0.50 making | clear | 3.4 sou'west | 2.9 sou'west | fair | fair |
| 18:00 | +0.85 making | clear | 3.7 sou'west | 3.2 sou'west | fair | fair |
| 19:00 | +0.99 high water | clear | 3.5 sou'west | 3.1 sou'west | fair | fair |
| 20:00 | +0.88 going | clear | 3.4 sou'west | 3.0 sou'west | fair | fair |
| 21:00 | +0.56 going | clear | 3.2 sou'west | 2.9 west | fair | fair |
| 22:00 | +0.09 going | clear | 3.5 sou'west | 3.3 west | fair | fair |
| 23:00 | -0.40 going | clear | 3.6 sou'west | 3.5 west | fair | fair |
