# Midwinter at St Peters

GameCalendar offsets elapsed days from HighSummer 1. EarlySpring, HighSummer, TheTurn and HardWinter each last 28 days with one-based days and a seven-day week. There is no Christmas marker. Use HardWinter 10 through 18 inclusive, a week around the middle plus a weekend, leaving both shoulders plain.

HouseIsoRig projects wall, door and pane anchors into eight 32 px/m views. The village-return kit and shops have separate shells and cutaway rooms. BuildingInterior switches renderers and ground/upper prop roots. TavernFurniture uses the same 40-degree projection, wall hooks or floor pivots and separate lamp points. Use the placed facing and its projected sockets for trim, and foot Y for freestanding pieces.

SpriteLightBinder binds the aligned emitter map. SpriteLitDecor uses the packed source and intensity with the darkness gate and room stagger. TavernLamps keeps its own source gains and room lamp overlays. LampPoolSystem handles larger pools. Keep decorative points separate from the pane gains and pool budget.

StPetersLayerRefresh only patches a named layer with preconditions. Never rebuild. Seasonal presentation can follow the existing runtime renderers without changing scene text.

## Dressing a frontage

Run `node docs/art/rigs/festive.cjs` at the repository root. Commit both Festive.png and Festive.json. Each projected fixture has a solid pass and an optional colour pass, side by side in the same point-filtered atlas. The colour pass is modulated with SpriteLightMath.EmitResponse using LitVillageBuilding's night gate. No additional lamp pool or window emitter is installed.

The homes table in the rig names the placed ground pivot, InteriorFrame facing, visible door, sill and eave or rail spans. Coordinates are in the rig's 32 pixels per metre, positive up. Recheck these sockets if a shell changes. A side-on door has no visible door socket. Level 0 leaves a site bare, 1 hangs a wreath, 2 adds a sill light, 3 runs a string wherever there are hooks. Omit level for a stable choice by site key. The two cottages with the same name are distinguished by facing. A boat line maps two atlas points onto mast and rail sockets in posed hull metres. Its emission follows darkness through midnight and its mirrored endpoints use the hull water plane. The outdoor fir uses the young pass-6 balsam at the edge of the green, measured from the tavern.

## Filming

In an editor PlayMode harness, set `driver.WinterDayForCapture = 14` on the loaded scene's `FestiveLights` component. Clear it with `null` in teardown. The override selects only the day used to dress that scene. The hour, snow, NPC routines and tides still follow the game. Outside the configured interval, for example day 19, the decorations come down. Allow five frames after each change and give the tavern lamps their usual real-time check.

For the full clock-driven camera test, set `HH_FESTIVE_PLATES` to an output directory, redirect the save with `HH_TEST_RUN_SAVE` and run PlayMode filter `TavernBandPlatePlayTests.FestiveStreet` with graphics. It seeks Hard Winter 14 via PlateCalendar. Use 21.5 for the warm facade and 22 for the band. The test also times sixteen alternating blocks of 36 frames at 22, with the driver and mounts disabled together for the baseline. Set `HH_FESTIVE_TIMING_ONLY=1` for the summer lock and cost pass alone.
