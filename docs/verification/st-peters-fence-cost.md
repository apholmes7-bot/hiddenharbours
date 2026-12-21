# St Peters diagonal fence cost

The white farmhouse street fits 33 of the 68 diagonal panel centres in a 1920 × 1080 game view at zoom step 2. The final draw path adds **11 calls** and **0.097 ms** to the median editor frame here. Two panels use 13 strips while a moving sort stands at the gate. Other panels draw whole. The 332 prebuilt strips still have a scene-load and memory cost.

| Draw path | Strips | Frames | Median ms | p95 ms | Median draws | p95 draws |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Original | Off | 720 | 19.868 | 33.081 | 477 | 477 |
| Original | Always on | 720 | 21.148 | 35.145 | 685 | 685 |
| Overlap scan | Off | 720 | 18.880 | 29.987 | 478 | 478 |
| Overlap scan | On | 720 | 19.440 | 26.179 | 489 | 489 |
| Indexed by sorting order | Off | 1,440 | 17.075 | 34.500 | 477 | 477 |
| Indexed by sorting order | On | 1,440 | 17.172 | 29.765 | 488 | 488 |

Each pair comes from one Unity 6000.5.0f1 PlayMode session on an RTX 4060. Compare within a pair. Shared editor load varied, and the lower final p95 with strips on is within that variability. The final median difference between adjacent block medians was +0.165 ms. Both final whole-frame medians exceed the 16.67 ms target on this host.

## Repeat the final measurement

Set `HH_TEST_RUN_SAVE` to an isolated save file and `HH_MEDIA_DIR` to a writable output directory. Run the explicit PlayMode method `WharfBuildingPass2PlatePlayTests.StPeters_FenceStripCost` with graphics enabled. Its `fences` directory contains the view census, off/on images and one CSV row per sampled frame.

The camera centres on (24.078125, 26.984375) at noon and covers 30 × 16.875 metres. The probe finds the pixel-aligned view with the most diagonal panel centres. The original pair alternated intact panels with all strips. Both adaptive pairs include a stationary, invisible dynamic Y-sort probe at the gate after checking entry and departure. Off disables the sorting component and restores intact panels. Neither side rebuilds the scene.

The first two pairs used 24 alternating blocks with ten settling frames and 60 samples each. The last used 32 blocks with 12 settling frames and 90 samples each. Timing spans consecutive frame callbacks in real time, with the world held still and v-sync off. Captures precede warmup. Draw counts use Unity's Draw Calls Count counter with the editor statistics fallback. Pool frames by state, average the two central values for the median and use nearest rank for p95.
