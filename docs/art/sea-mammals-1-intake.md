# Intake note: sea mammals 1

Everything is in `docs/art/rigs/sea-mammals-1/` (start with its `README.md`). Nothing there has been run in the game.

## Ruled by the director, 2026-12-23
"i go with your leans", on the four questions of pull request 1954:
1. **The big whales are a bending mesh,** the humpback and the minke. Their sheets stay as the picture the mesh must
   match, and need not be imported. Seal, porpoise and pilot whale stay pictures.
2. **The camera frame is not widened** for a whole humpback. Her picture is the tail.
3. **Porpoises pass the cliff walk as they do now,** about every 72 s while the tide is above -0.1.
4. **Small animals get a closer album picture.** Our proposal: crop the middle 5 x 3.5 m of the frame for the porpoise,
   which draws it twice as long in the same 48 x 34 pixels. The size and which animals count as small are the game
   side's to settle, as data. What counts as in the frame stays 10 x 7 m.

## The seal, two ways
- **Sheet A, `sheets/Seal.png`, fits today's code frame for frame:** 480 x 200, same cells, pivot, facing and spare
  cells, coats by multiplying. **The game must cast a shadow first:** the old sheet had one painted, this has none.
  It is nearly the same size (74 pixels long). In the water the head is smaller than today's, at true size.
- **Set B, `GreySeal_*.png`,** needs a new cut, eight headings, coat sheets (pale, brown, dark, each dry and wet), a
  live water line and a haul-out facing the rock.

## The others need new data and code
- **A reader** for sheets, height pictures, and the under and deep looks. The contracts give cells, pivots and columns.
- **The pivot must ride the sea.** Set it at the height of the water where the animal is, swell included, and cut
  with only the small difference that is left. A fixed pivot loses a whole porpoise roll in 0.3 m of swell
  (`previews/4-water-line-cuts-2x.png`).
- **Depth.** `schedule()` gives the depth of the body. Shift the picture down by (that depth - the depth the frame is
  drawn at, `body_axis_depth_m`) x 0.766 x 32 pixels.
- **Habits.** Copy `habits/seaMammalHabits.js`; `vectors/` holds 240 schedule rows or more a species and three boat
  runs each. Ask it from `totalSeconds`; save nothing.
- **Mesh.** `bodyMesh()` and `clips()` are ready. For the humpback, 421 MiB of pictures against 167 KB. **Ruled: a mesh** (below).

## Camera (`Photography/PhotoCamera.asset`)
- A **Subjects** row for each animal (names in `WORDS.md`), and a **Places** row for `region.south_water`.
- **Poses are saved as numbers.** Diving counts as unseen, 0 to 2 as on land. So: roll, log, spyhop, rise and arch are
  **Swimming**; travel, veer and dive are **Diving**. **"Tail up" needs a new pose at the end** (5), with
  `PoseCount`, `PoseQuality`, `PoseWords` and `SaveMigration`.
- **The counted point is not the pivot.** The sidecars give it per frame (`counted_point`, metres ahead of the pivot):
  the foot of the fin, the eye, the water line under the root of the tail. The seal stays as today.

## Field guide
Plates go in steps of 20 pixels a metre with a bar of 1 m at most. The minke (18) and humpback (11) are off those steps
and need bars of 2 m and 5 m. The small ones for a room of 89 x 80 are 15, 10 and 6 for the three whales.
`plates/plates.json` has every number.

## Things that differ from the brief
- **Cliff walk:** asked for above a tide of -1.0. The shallow end is fully open only above **-0.1**, about half of all
  hours. Between the two the animals are changing over and do not rise there.
- **South Water doors** at St Peters and the East Water have a bed of -4, Rice Point -7. Keep-off is as the brief says.
- **Pilot whale blow:** two sources disagree on whether it is seen. Ours is small.
- `StPetersSeabed_HeightTex.png` and `SouthWaterPlan.cs` were copied as numbers into `tools/beds.cjs`: if they change,
  run `tools/places.cjs --write` and the checks.

## Every sheet
Over 2048 a sheet is shrunk in silence unless its import size is raised: **use the last column.**

| Sheet | Size | Cell | Pivot from top left | requiredMaxTextureSize |
|---|---|---|---|---|
| `GreySeal_rock_dry.png` | 1716 x 728 | 78 x 91 | 39, 40 | 2048 |
| `GreySeal_rock_height.png` | 1716 x 728 | 78 x 91 | 39, 40 | 2048 |
| `GreySeal_rock_under.png` | 1716 x 728 | 78 x 91 | 39, 40 | 2048 |
| `GreySeal_rock_wet.png` | 1716 x 728 | 78 x 91 | 39, 40 | 2048 |
| `GreySeal_water_wet.png` | 684 x 672 | 76 x 84 | 38, 14 | 1024 |
| `GreySeal_water_height.png` | 684 x 672 | 76 x 84 | 38, 14 | 1024 |
| `GreySeal_water_under.png` | 684 x 672 | 76 x 84 | 38, 14 | 1024 |
| `GreySeal_rock_brown_dry.png` | 1716 x 728 | 78 x 91 | 39, 40 | 2048 |
| `GreySeal_rock_brown_wet.png` | 1716 x 728 | 78 x 91 | 39, 40 | 2048 |
| `GreySeal_rock_dark_dry.png` | 1716 x 728 | 78 x 91 | 39, 40 | 2048 |
| `GreySeal_rock_dark_wet.png` | 1716 x 728 | 78 x 91 | 39, 40 | 2048 |
| `GreySeal_water_brown_wet.png` | 684 x 672 | 76 x 84 | 38, 14 | 1024 |
| `GreySeal_water_dark_wet.png` | 684 x 672 | 76 x 84 | 38, 14 | 1024 |
| `HarbourPorpoise_surface.png` | 960 x 464 | 60 x 58 | 30, 17 | 1024 |
| `HarbourPorpoise_surface_height.png` | 960 x 464 | 60 x 58 | 30, 17 | 1024 |
| `HarbourPorpoise_surface_under.png` | 960 x 464 | 60 x 58 | 30, 17 | 1024 |
| `HarbourPorpoise_swim_under.png` | 924 x 448 | 66 x 56 | 33, 10 | 1024 |
| `HarbourPorpoise_swim_deep.png` | 924 x 448 | 66 x 56 | 33, 10 | 1024 |
| `HumpbackWhale_rise.png` | 1448 x 1944 | 362 x 243 | 181, 102 | 2048 |
| `HumpbackWhale_rise_height.png` | 1448 x 1944 | 362 x 243 | 181, 102 | 2048 |
| `HumpbackWhale_rise_under.png` | 1984 x 2672 | 496 x 334 | 248, 102 | 4096 |
| `HumpbackWhale_roll_a.png` | 2400 x 2072 | 400 x 259 | 200, 105 | 4096 |
| `HumpbackWhale_roll_b.png` | 2400 x 2072 | 400 x 259 | 200, 105 | 4096 |
| `HumpbackWhale_roll_height_a.png` | 2400 x 2072 | 400 x 259 | 200, 105 | 4096 |
| `HumpbackWhale_roll_height_b.png` | 2400 x 2072 | 400 x 259 | 200, 105 | 4096 |
| `HumpbackWhale_roll_under_a.png` | 2928 x 2656 | 488 x 332 | 244, 109 | 4096 |
| `HumpbackWhale_roll_under_b.png` | 2928 x 2656 | 488 x 332 | 244, 109 | 4096 |
| `HumpbackWhale_arch.png` | 3040 x 2016 | 380 x 252 | 190, 105 | 4096 |
| `HumpbackWhale_arch_height.png` | 3040 x 2016 | 380 x 252 | 190, 105 | 4096 |
| `HumpbackWhale_arch_under.png` | 3856 x 2568 | 482 x 321 | 241, 105 | 4096 |
| `HumpbackWhale_tail_up_a.png` | 2610 x 3096 | 522 x 387 | 261, 238 | 4096 |
| `HumpbackWhale_tail_up_b.png` | 2610 x 3096 | 522 x 387 | 261, 238 | 4096 |
| `HumpbackWhale_tail_up_height_a.png` | 2610 x 3096 | 522 x 387 | 261, 238 | 4096 |
| `HumpbackWhale_tail_up_height_b.png` | 2610 x 3096 | 522 x 387 | 261, 238 | 4096 |
| `HumpbackWhale_tail_up_under_a.png` | 2610 x 3568 | 522 x 446 | 261, 238 | 4096 |
| `HumpbackWhale_tail_up_under_b.png` | 2610 x 3568 | 522 x 446 | 261, 238 | 4096 |
| `HumpbackWhale_dive_deep.png` | 2628 x 3944 | 438 x 493 | 219, 112 | 4096 |
| `HumpbackWhale_travel_under.png` | 4016 x 2992 | 502 x 374 | 251, 116 | 4096 |
| `HumpbackWhale_travel_deep.png` | 4016 x 2992 | 502 x 374 | 251, 116 | 4096 |
| `HumpbackWhale_veer_under_a.png` | 2176 x 2960 | 544 x 370 | 272, 105 | 4096 |
| `HumpbackWhale_veer_under_b.png` | 2176 x 2960 | 544 x 370 | 272, 105 | 4096 |
| `HumpbackWhale_veer_deep_a.png` | 2176 x 2960 | 544 x 370 | 272, 105 | 4096 |
| `HumpbackWhale_veer_deep_b.png` | 2176 x 2960 | 544 x 370 | 272, 105 | 4096 |
| `MinkeWhale_rise.png` | 1150 x 1296 | 230 x 162 | 115, 70 | 2048 |
| `MinkeWhale_rise_height.png` | 1150 x 1296 | 230 x 162 | 115, 70 | 2048 |
| `MinkeWhale_rise_under.png` | 1440 x 1696 | 288 x 212 | 144, 70 | 2048 |
| `MinkeWhale_roll.png` | 2780 x 1472 | 278 x 184 | 139, 70 | 4096 |
| `MinkeWhale_roll_height.png` | 2780 x 1472 | 278 x 184 | 139, 70 | 4096 |
| `MinkeWhale_roll_under.png` | 2800 x 1624 | 280 x 203 | 140, 70 | 4096 |
| `MinkeWhale_arch.png` | 2780 x 1552 | 278 x 194 | 139, 81 | 4096 |
| `MinkeWhale_arch_height.png` | 2780 x 1552 | 278 x 194 | 139, 81 | 4096 |
| `MinkeWhale_arch_under.png` | 2780 x 1696 | 278 x 212 | 139, 81 | 4096 |
| `MinkeWhale_dive_under.png` | 1716 x 2216 | 286 x 277 | 143, 67 | 4096 |
| `MinkeWhale_dive_deep.png` | 1716 x 2216 | 286 x 277 | 143, 67 | 4096 |
| `MinkeWhale_travel_under.png` | 2336 x 1704 | 292 x 213 | 146, 60 | 4096 |
| `MinkeWhale_travel_deep.png` | 2336 x 1704 | 292 x 213 | 146, 60 | 4096 |
| `MinkeWhale_veer_under.png` | 2464 x 1704 | 308 x 213 | 154, 54 | 4096 |
| `MinkeWhale_veer_deep.png` | 2464 x 1704 | 308 x 213 | 154, 54 | 4096 |
| `PilotWhale_roll.png` | 2112 x 1032 | 176 x 129 | 88, 51 | 4096 |
| `PilotWhale_roll_height.png` | 2112 x 1032 | 176 x 129 | 88, 51 | 4096 |
| `PilotWhale_roll_under.png` | 2160 x 1152 | 180 x 144 | 90, 51 | 4096 |
| `PilotWhale_dive.png` | 1780 x 1064 | 178 x 133 | 89, 54 | 2048 |
| `PilotWhale_dive_height.png` | 1780 x 1064 | 178 x 133 | 89, 54 | 2048 |
| `PilotWhale_dive_under.png` | 1780 x 1144 | 178 x 143 | 89, 54 | 2048 |
| `PilotWhale_log.png` | 744 x 1016 | 186 x 127 | 93, 53 | 1024 |
| `PilotWhale_log_height.png` | 744 x 1016 | 186 x 127 | 93, 53 | 1024 |
| `PilotWhale_log_under.png` | 744 x 1016 | 186 x 127 | 93, 53 | 1024 |
| `PilotWhale_spyhop.png` | 1300 x 752 | 130 x 94 | 65, 36 | 2048 |
| `PilotWhale_spyhop_height.png` | 1300 x 752 | 130 x 94 | 65, 36 | 2048 |
| `PilotWhale_spyhop_under.png` | 1400 x 1320 | 140 x 165 | 70, 36 | 2048 |
| `PilotWhale_swim_under.png` | 3136 x 1176 | 196 x 147 | 98, 34 | 4096 |
| `PilotWhale_swim_deep.png` | 3136 x 1176 | 196 x 147 | 98, 34 | 4096 |
| `SeaMark_blow_pilot.png` | 224 x 28 | 32 x 28 | 15, 26 | 256 |
| `SeaMark_blow_minke.png` | 296 x 54 | 37 x 54 | 18, 52 | 512 |
| `SeaMark_blow_humpback.png` | 1056 x 75 | 88 x 75 | 42, 73 | 2048 |
| `SeaMark_splash_small.png` | 200 x 27 | 40 x 27 | 18, 14 | 256 |
| `SeaMark_splash_middle.png` | 552 x 65 | 92 x 65 | 42, 33 | 1024 |
| `SeaMark_splash_large.png` | 1393 x 134 | 199 x 134 | 103, 69 | 2048 |
| `SeaMark_ring_small.png` | 324 x 38 | 54 x 38 | 24, 19 | 512 |
| `SeaMark_ring_large.png` | 994 x 101 | 142 x 101 | 62, 49 | 1024 |
| `SeaMark_footprint.png` | 1256 x 112 | 157 x 112 | 68, 54 | 2048 |
| `SeaMark_wake_small.png` | 156 x 216 | 39 x 27 | 19, 13 | 256 |
| `SeaMark_wake_large.png` | 452 x 584 | 113 x 73 | 56, 36 | 1024 |
| `Seal.png` | 480 x 200 | 80 x 40 | 40, 32 | 512 |
