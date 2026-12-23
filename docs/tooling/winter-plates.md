# Winter camera and frame cost

Run WinterPlates in PlayMode with graphics and a redirected HH_TEST_RUN_SAVE.
Set HH_WINTER_DIR to a fresh capture directory. HH_WINTER_REFERENCE points
to a main capture directory for the start.png byte lock. Island captures
St Peters and Mainland captures Nine Mile Creek. For one noon preview use
Island with HH_WINTER_DAY in elapsed days and optional HH_WINTER_KIND
(None, Flurries, Steady, Blowing or Blizzard).

## Steady frame timing, 20 December 2026

The ordinary HH_WINTER_BENCH=1 option on WinterPlates.Island measures
the cost of switching the effects on and off within the current revision.
For this comparison a temporary harness instead alternated the production
render paths of dba659e413e90785befd9ea0862fc15e30d7c098 and
2c4185e3985ad234eedb3ed5f91fcee081e6ec1a in one editor.

* Unity 6000.5.0f1, graphics batch mode, four job workers, 960 x 540
  ARGBHalf. St Peters tavern at (-7.25, 10.69), framing 17, Hard Winter
  14 noon, seed 12345, sea state 0.85. Fixed simulation step 1/60 s.
* For main, load copies of the eight changed shaders with distinct names.
  Swap the shaders of loaded materials, restore default yard materials,
  restore tree cover to 1 and use the main rain tick with its original
  drop count. Bypass the added hull and water property writes. GrassWind
  had no loaded material in this scene. On the branch, rebind cover,
  restore the current shaders and use the 480-flake blizzard with veil.
* Run 12 cycles of main, branch, branch, main. Seek to the same instant,
  settle for 12 frames per block and time 40 frames between coroutine
  resumptions using Time.realtimeSinceStartupAsDouble. The first two
  blocks include a camera grab and 12 more settling frames before timing.
  Exclude all switching, PNG work, scene startup and pool growth.
* Retain all 960 samples per condition. Compare adjacent block medians
  in the same direction (branch minus main) as a check against drift.

| Wall time in ms | Median | Mean | p90 | p95 |
| --- | ---: | ---: | ---: | ---: |
| Main paths | 19.65 | 21.23 | 25.95 | 34.66 |
| Winter | 20.42 | 23.19 | 31.74 | 43.04 |
| Difference before rounding | +0.76 | +1.95 | +5.79 | +8.38 |

The median of 24 adjacent differences was +0.55 ms. The largest was
+21.01 ms. The median and mean fit the 2 ms incremental target, while
the tail exceeds it. This shared editor run cannot establish 60 fps.
The baseline shares the loaded scene, pool capacity and setup code.
The two NPCs looked dark in both diagnostic grabs. Use the ordinary
capture suite for appearance. A quiet standalone player is still needed
to characterize the tail. No temporary shaders or material edits ship.
