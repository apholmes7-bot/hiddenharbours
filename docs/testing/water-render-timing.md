# St Peters water render timing

The corrected water passed both limits against main in all three views. With five other editors open the beach took 14.62 ms at the median and 19.48 ms at p95. The earlier version had long stalls when eight to eleven other editors shared the machine. The stalls also occurred on main. Treat performance under heavy paging as unresolved.

## Corrected water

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
