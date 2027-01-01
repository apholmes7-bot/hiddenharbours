# Water comparison captures

Use the same PlayMode harness for both revisions. Give each run a fresh directory. Keep the camera, seed and clock settings fixed. Retain the native PNGs and the camera records so that a comparison can be checked before scaling.

## Sea and beach

Select ZzWaterAuditPlates with a graphics device. Give -waterAudit the output directory and -waterAuditPlan a file with these lines.

~~~text
still|low|StPeters|25|-65|foot|breeze|9-17|low|waterline=0,-1
still|mid|StPeters|25|-65|foot|breeze|12.75|mid|waterline=0,-1
still|high|StPeters|25|-65|foot|breeze|9-17|high|waterline=0,-1
still|noon|StPeters|120|-150|boat|breeze|12|any|boat=drift;lookdy=-2
still|creek|NineMileCreek|64|72|foot|breeze|12|any|
~~~

Use the [timing plan](water-render-timing.md) in a separate launch for a second sample at mid tide, the harbour and the rough dory. Compare the seed, clock, tide and wind in NOTES.csv. The two mid-tide frames are separate samples at the same tide. Foam history, birds and a drifting boat can differ between launches.

## St Peters wharf and snow

Set HH_BERTH_DIR to a separate directory and select ZzBoatBerthingPlates.Zz_WaterAtBerth explicitly. The approach advances the return plan through the last metres. Check the recorded speeds at three seconds before the stop and eight seconds after. The daylight and night pair use the same moored Cape Islander. Check the end of the wharf behind the hull and the broken light below the mast. Winter uses the flurry preview on day 69. All these stills settle for at least three frames after setting the clock.

## Loaded boat

Run BoatLoadFeelPlayTests separately. Set HH_BOAT_LOAD_SMALL_PNG and HH_BOAT_LOAD_FEEL_NUMBERS to output file paths. Compare the second row at Rice Point, empty and 75 traps. Keep both panels at the same scale and vertical origin. Check the visible planking at the same column against the empty baseline and confirm the physical sink in the numbers.
