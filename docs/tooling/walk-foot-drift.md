# Ashore walk regression checks

Run the EditMode class `WalkCycleTests` with or without graphics. It uses the skins on FisherIso, AuntGinnyIso, BasilIso and RoseMacIsaacIso. It checks ordinary and slow walks, bucket and two-hand walks, pace changes, turns, stops and allocations. The test tracks a point forward of each ankle in ground space, including height. A twisting boot can fail even with a stationary ankle.

For pictures, run the PlayMode method `WharfBuildingPass2PlatePlayTests.StPeters_WalkFootDrift` with graphics. The test stages four temporary figures at the landing, fixes the game camera and writes `Evidence~/walk-foot/{before,after}`. The before pass sends the clock frame directly to `SetPose`. The after pass sends the same inputs to `SetLocomotionPose`. Both use the same live visual references, including the villagers' rig 12 skins. The carry case uses the bucket walk pose. Prop placement has its own tests.

## Reading the measurements

Each CSV row covers one stride at a fixed compass heading and speed in ground metres per second. For each foot the test records the greatest distance from its first contact sample through the last sample before the opposite contact. Samples are 1/60 second apart. The camera projects the drawn ankle through its actual mesh transform, including the snapped root. The resulting distance is expressed at 32 art pixels per world metre, regardless of camera zoom. The limit is **under 0.1 art pixel** per foot. Numbers describe joint motion, so pixel coverage at a trouser cuff can still change.

The PNG series shows a slow eastward walk at 0.6 m/s. Frames span 1.2 seconds in 50 ms increments. Each pose settles for three rendered frames. Check the soles against the seams in the planks. Playing the series at five frames per second shows quarter speed.

## What drives the frame

Both ashore presenters set yaw before asking the renderer to choose a locomotion frame. The raw root displacement is converted to ground metres. One step spans the distance between the boots along the direction of travel at double support. Mid-swing clearance and the time to close the stance also come from the skin. The solver works back from fixed footprints through the snapped draw transform. Each presenter uses the chosen frame for subsequent contact reads. Authored beats, driven climbs, aboard poses and runs keep their existing frame source.
