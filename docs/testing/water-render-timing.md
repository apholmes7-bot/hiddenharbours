# Water render timing

The new water passed both limits against main in all twelve views, on a machine with no other editor open. Eleven views are faster. The wharf at night with six lamps in sight is 0.86 ms slower at the median and equal at p95. The widest view, 135 m, still takes 61 ms: in an earlier run about two thirds of that view was land, trees and grass.

## Sea shaded once per screen pixel in the wide views

Main `d57a81e2f1` with the gale and the night lamps joined, against the same with the water step (`2b0a078983`). Three redrawn boats went into main afterwards and are in neither side. The method is the one below: pool both blocks per side, median and nearest-rank p95 of all samples, no exclusions. Order main, water, water, main. 20 to 22 GB of memory free at each start.

Camera | Main median | Water median | Change | Main p95 | Water p95 | Change
---|---:|---:|---:|---:|---:|---:
t2-harbour | 23.523 | 7.754 | -15.769 | 27.555 | 10.917 | -16.638
t3-rough | 17.537 | 6.508 | -11.029 | 22.123 | 7.988 | -14.134
t1-beach | 26.819 | 7.648 | -19.171 | 30.918 | 8.793 | -22.125
t5-beach-full-res | 26.178 | 21.258 | -4.920 | 33.546 | 24.834 | -8.712
t6-wide | 27.238 | 18.765 | -8.473 | 28.507 | 21.567 | -6.940
t11-wide-101 | 33.416 | 20.464 | -12.952 | 41.585 | 22.889 | -18.696
t7-widest | 76.201 | 61.153 | -15.048 | 83.597 | 68.843 | -14.754
t8-moon | 22.565 | 19.585 | -2.980 | 29.642 | 23.825 | -5.817
t9-blow-beach | 23.357 | 21.811 | -1.545 | 26.858 | 25.613 | -1.245
t10-nmc-harbour | 27.891 | 23.516 | -4.376 | 32.170 | 25.714 | -6.456
t4-harbour-again | 21.733 | 7.144 | -14.589 | 22.734 | 7.961 | -14.773
t12-lamps | 19.895 | 20.752 | +0.856 | 22.519 | 22.504 | -0.015

Blocks in order, median / p95

Camera | main | water | water | main
---|---:|---:|---:|---:
t2-harbour | 23.696 / 28.049 | 7.955 / 13.643 | 7.589 / 8.901 | 23.478 / 27.443
t3-rough | 16.962 / 17.895 | 6.508 / 8.619 | 6.507 / 7.577 | 18.701 / 22.576
t1-beach | 25.715 / 26.557 | 7.738 / 8.790 | 7.579 / 8.912 | 27.705 / 33.744
t5-beach-full-res | 25.823 / 26.956 | 20.842 / 24.817 | 21.601 / 24.933 | 28.961 / 34.441
t6-wide | 22.835 / 23.694 | 18.549 / 21.640 | 18.893 / 21.410 | 27.780 / 28.741
t11-wide-101 | 33.047 / 34.057 | 20.340 / 22.456 | 20.686 / 23.141 | 33.766 / 42.207
t7-widest | 76.177 / 84.740 | 60.924 / 67.172 | 61.298 / 69.696 | 76.201 / 82.639
t8-moon | 22.042 / 22.911 | 19.080 / 23.407 | 21.393 / 24.073 | 26.168 / 30.155
t9-blow-beach | 23.054 / 24.387 | 21.208 / 25.314 | 22.736 / 25.909 | 23.489 / 29.591
t10-nmc-harbour | 28.005 / 32.231 | 23.590 / 25.861 | 23.390 / 25.375 | 27.809 / 31.935
t4-harbour-again | 21.723 / 22.742 | 7.379 / 8.069 | 6.920 / 7.650 | 21.752 / 22.726
t12-lamps | 19.895 / 22.541 | 20.733 / 21.992 | 20.774 / 22.995 | 19.909 / 22.382

What each view held (view height in brackets; the gale look is 0 below 6 m/s and full at 12 m/s):

- t2-harbour (foot): hour 12.00 wind 0.0 m/s gale look 0.00 sea01 0.00 rain 0.00 lamps in view 0
- t3-rough (boat): hour 12.00 wind 15.6 m/s gale look 1.00 sea01 1.00 rain 0.00 lamps in view 0
- t1-beach (foot): hour 12.75 wind 2.4 m/s gale look 0.00 sea01 0.31 rain 0.00 lamps in view 0
- t5-beach-full-res (33.75): hour 12.75 wind 2.4 m/s gale look 0.00 sea01 0.31 rain 0.00 lamps in view 0
- t6-wide (67.5): hour 12.00 wind 15.6 m/s gale look 1.00 sea01 1.00 rain 0.00 lamps in view 0
- t11-wide-101 (101.25): hour 12.00 wind 15.6 m/s gale look 1.00 sea01 1.00 rain 0.00 lamps in view 0
- t7-widest (135): hour 12.75 wind 2.4 m/s gale look 0.00 sea01 0.31 rain 0.00 lamps in view 8
- t8-moon (33.75): hour 23.75 wind 4.3 m/s gale look 0.00 sea01 0.45 rain 0.00 lamps in view 0
- t9-blow-beach (33.75): hour 11.50 wind 6.5 m/s gale look 0.09 sea01 0.61 rain 0.05 lamps in view 0
- t10-nmc-harbour (67.5): hour 12.00 wind 3.0 m/s gale look 0.00 sea01 0.36 rain 0.00 lamps in view 13
- t4-harbour-again (foot): hour 12.00 wind 0.0 m/s gale look 0.00 sea01 0.00 rain 0.00 lamps in view 0
- t12-lamps (33.75): hour 21.00 wind 0.0 m/s gale look 0.00 sea01 0.00 rain 0.00 lamps in view 6

The plan, for `-waterAuditPlan`:

```text
still|t2-harbour|StPeters|232|0|foot|calm|12|any|frameMs=256
still|t3-rough|StPeters|120|-150|boat|rough|12|any|boat=drift;force=0.78;lookdy=-4;frameMs=256
still|t1-beach|StPeters|25|-65|foot|breeze|9-17|mid|waterline=0,-1;frameMs=256
still|t5-beach-full-res|StPeters|25|-65|33.75|breeze|9-17|mid|waterline=0,-1;frameMs=256
still|t6-wide|StPeters|120|-150|67.5|rough|12|any|frameMs=256
still|t11-wide-101|StPeters|120|-150|101.25|rough|12|any|frameMs=192
still|t7-widest|StPeters|25|-65|135|breeze|9-17|mid|frameMs=192
still|t8-moon|StPeters|120|-150|33.75|moon|22-23.75|any|boat=drift;lookdy=-2;frameMs=192
still|t9-blow-beach|StPeters|25|-65|33.75|blow|9-17|mid|waterline=0,-1;frameMs=192
still|t10-nmc-harbour|NineMileCreek|105|80|67.5|breeze|12|any|frameMs=192
still|t4-harbour-again|StPeters|232|0|foot|calm|12|any|frameMs=256
still|t12-lamps|StPeters|214|-2|33.75|calm|21|any|frameMs=192
```

### What the night lamps cost

Main `ffcbff58cc` against the water step joined with it. Median of 192 renders, one editor run per version with other editors open, so differences of a few tenths are uncertain.

View at 21:00 | Main | Water
---|---:|---:
St Peters wharf, 33.75 m, six lamps | 20.24, 20.81 | 21.24, 21.41
The same, lamps off | 18.90, 18.97 | 19.56, 19.86
Nine Mile Creek harbour, 67.5 m, 13 lamps | 32.99 | 24.70
The same, lamps off | 24.63 | 20.40
Empty calm sea, 33.75 m | 17.04 | 15.52

A lamp at St Peters costs about 0.3 ms in both versions. Thirteen lamps at Nine Mile Creek cost 8.4 ms on main and 4.3 ms with the water step. The wharf's 0.7 to 0.9 ms on a calm night is there with the lamps off too; its cause is unexplained.

From 33.75 m up the sea keeps two more screen-sized targets, about 94 MB at 1080p, while the view is wide or zooming. The first sight of the water in a built game has not been measured.

## Corrected water, earlier

Main `f69f18de21c0e3fbf87b2d5ff992bd78685e27e9` against `36f120dc673b7d93705eb4456b8beca374417471`. Same method as below after restoring the common bed composite, limiting the rim cut to the active beach lip and balancing the mirror.

Camera | Main median | Water median | Change | Main p95 | Water p95 | Change
---|---:|---:|---:|---:|---:|---:
t1-beach | 26.385 | 14.622 | -11.763 | 30.304 | 19.475 | -10.828
t2-harbour | 21.732 | 9.204 | -12.527 | 23.311 | 12.962 | -10.349
t3-rough | 17.197 | 7.931 | -9.266 | 19.078 | 9.712 | -9.365

Blocks in order, median / p95


Camera | a7 | b9 | b10 | a8
---|---:|---:|---:|---:
t1-beach | 27.391 / 30.857 | 14.861 / 20.901 | 14.260 / 18.243 | 25.446 / 26.932
t2-harbour | 21.648 / 24.749 | 8.652 / 15.086 | 9.328 / 11.906 | 21.798 / 23.053
t3-rough | 17.050 / 19.317 | 8.205 / 9.630 | 7.552 / 10.497 | 17.358 / 18.893

The preceding water revision before the merge ran at median / p95 of 15.074 / 24.113 at the beach, 9.989 / 12.691 at the wharf and 9.107 / 17.320 in rough water. The corrected medians are lower in every view. Wharf p95 was 0.271 ms above the historical figure and remained well below the paired main measurement. These are synchronized render times and do not establish a sustained frame rate.

## Earlier version under heavier load

The first measurements prompted another check. The median improved in all three views, but the beach missed the 95th-percentile limit in both orders. The wharf missed it in the reverse order.

Compared main `f69f18de21c0e3fbf87b2d5ff992bd78685e27e9` (A) with `034c17b71e101fbae919fcd49f8871e8c0cd3eb2` (B). Use the same PlayMode ZzWaterAuditPlates harness on both revisions. Pass an output directory with `-waterAudit` and a plain text file containing these lines with `-waterAuditPlan`.

```text
still|t1-beach|StPeters|25|-65|foot|breeze|9-17|mid|waterline=0,-1;frameMs=256
still|t2-harbour|StPeters|232|0|foot|calm|12|any|frameMs=256
still|t3-rough|StPeters|120|-150|boat|rough|12|any|boat=drift;force=0.78;lookdy=-4;frameMs=256
```

Unity 6000.5.0f1, Direct3D 12, RTX 4060, seed 12345. Freeze the game camera at 1920 by 1080, warm up 16 renders and time each of the next 256 through one-pixel readback. These are milliseconds including submission and synchronization. They exclude simulation. Pool both blocks per side for each order. Use the median and nearest-rank p95 of all 512 samples, with no exclusions. Accept up to 1 ms extra at median and no increase at p95.

### Main first

Camera | Main median | Water median | Change | Main p95 | Water p95 | Change
---|---:|---:|---:|---:|---:|---:
t1-beach | 32.636 | 18.563 | -14.073 | 53.167 | 92.560 | +39.394
t2-harbour | 26.293 | 11.984 | -14.308 | 31.961 | 14.138 | -17.823
t3-rough | 21.239 | 9.906 | -11.333 | 39.733 | 14.097 | -25.637

Blocks in order, median / p95


Camera | a3 | b5 | b6 | a4
---|---:|---:|---:|---:
t1-beach | 32.037 / 50.902 | 16.326 / 37.472 | 28.987 / 134.465 | 33.618 / 60.536
t2-harbour | 26.901 / 38.011 | 11.542 / 13.191 | 12.528 / 14.550 | 24.712 / 29.095
t3-rough | 22.662 / 41.059 | 9.474 / 15.699 | 10.071 / 12.700 | 20.190 / 25.562

### Water first

Camera | Main median | Water median | Change | Main p95 | Water p95 | Change
---|---:|---:|---:|---:|---:|---:
t1-beach | 36.327 | 23.100 | -13.227 | 115.458 | 118.062 | +2.604
t2-harbour | 27.956 | 15.144 | -12.812 | 57.375 | 78.068 | +20.693
t3-rough | 22.474 | 13.526 | -8.949 | 87.938 | 61.878 | -26.059

Blocks in order, median / p95


Camera | b7 | a5 | a6 | b8
---|---:|---:|---:|---:
t1-beach | 23.467 / 78.502 | 34.903 / 105.327 | 39.182 / 117.545 | 22.860 / 127.966
t2-harbour | 16.113 / 105.030 | 26.972 / 41.537 | 30.110 / 61.949 | 13.997 / 24.656
t3-rough | 12.618 / 25.461 | 21.372 / 27.888 | 25.442 / 110.450 | 17.331 / 94.329

### Both orders together

Camera | Main median | Water median | Change | Main p95 | Water p95 | Change
---|---:|---:|---:|---:|---:|---:
t1-beach | 33.836 | 21.693 | -12.143 | 93.133 | 99.749 | +6.616
t2-harbour | 27.054 | 13.165 | -13.889 | 48.690 | 41.762 | -6.928
t3-rough | 21.886 | 11.325 | -10.561 | 65.324 | 33.749 | -31.575

The earlier short beach run had eight frames above 100 ms in one 64-frame block. Here B6 deteriorated from 17.06 to 72.83 ms median between its first and last 64 frames with the camera frozen. B5 peaked at 59.57 ms. A3 also had five frames above 100 ms. In the reverse order every beach block saw available system memory dip below 8 MiB, and A6 reached 117.55 ms p95 while the GPU sampled at 0 to 51 percent utilization. The stalls also moved to other views. Shared-machine contention is a likely contributor. It does not explain every frame or exclude a cost in the branch. The final run above used the same plan with fewer editors. It did not reproduce those bursts.
