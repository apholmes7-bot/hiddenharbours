# Tavern street frame cost

The seasonal presentation added zero median draw calls. The median paired change in main-thread time was -1.2867 ms. This is below the 0.3 ms target as a point estimate. The run cannot establish a 0.3 ms upper bound. Individual pairs ranged from -5.8419 to +0.6700 ms, and the editor itself ran slower than a 60 Hz frame. Treat the negative difference as noise.

| Unity editor sample | Original presentation | Seasonal presentation |
|---|---:|---:|
| Frames | 480 | 480 |
| Main thread median, ms | 21.9433 | 20.3810 |
| Main thread p95, ms | 57.8248 | 45.5198 |
| Draw calls median | 386 | 386 |
| Draw calls p95 | 386 | 386 |

## Method

Use PlantYearVillage with graphics enabled in one Unity 6000.5.0f1 editor. Hold the St Peters game camera at (-19, 5), 960 x 540, 32 pixels per metre. Pin Hard Winter 14 at noon with 0.85 foliage cover. Repeat eight pairs in original then seasonal order. Each block discards ten frames after switching, then records sixty frames. Compare the median of each block to the preceding original block. The frame percentiles use all samples in each mode with linear interpolation.

The editor-only PlantYear.Baseline switch restores the authored sprites, tree materials and property blocks and clears the new shader season vector. Existing Plants5 and pass-six seasonal art stays live in both modes. This compares the two presentations within one executable. It cannot separate shared shader overhead or measure a different build, calendar-change work, scene loading or the first upload. Unity's render-thread recorder returned zero throughout, so no render-thread or GPU timing is inferred. The draw recorder falls back to UnityStats.drawCalls when unavailable.

## Resources

Each placement continues to draw its existing renderer. Garden sprites share a single point-filtered 4096 x 2657 page, about 41.5 MiB in RGBA32. Scene-load registration and the first use of a sprite view can allocate. The daily selection reuses cached views. Trees share the existing pass-six assets. Grass and field draws remain grouped by their original mesh paths. Draw-call totals can still vary with sorting and material changes elsewhere in the world.
