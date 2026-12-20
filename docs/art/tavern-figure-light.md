# Why the taproom loses faces

The people get the room light. At native resolution the mesh pass also tries to undo a much stronger outdoor lamp before the room lamps go on. The correction eats the colour on faces and coats. Only a few edges catch a strong highlight.

The 22:00 St Peters PlayMode probe found the following.

* The taproom sheet uses Default order 1. The five players use Default 1159 through the sorting groups in IsoCharacterFigureRenderer. The world tint at 32760, the alpha-masked RoomAmbient multiply at 32761 and the lamp pools at 32767 cover both. No URP Light2D layer list picks the floor over the people.
* The outside tint was (0.066, 0.074, 0.095). The room multiplied linear channels by (42.06, 34.11, 20.03), bringing ambient back to (0.522, 0.505, 0.467) in display space. Seven of twelve visible pools were indoor. The indoor gain ceilings read 1. Disabling pools and then room light separately at 2x removed the local patches and then darkened the entire room including the people.
* IsoFacet shades the character ramps. At 32 screen pixels per metre FigurePixelGrid stays native. IsoFacetOverlay sees a mesh id and HHLampFaceRatio replaces the projected ground light with face light by dividing out the ground term. LampPoolSystem publishes the outdoor gain and colour to that calculation even for room lamps. The later LampPool pass actually draws the much smaller room gain through the sheet mask. Multiple overlapping lamps compound the error.
* At 64 pixels per metre the separate figure target supplies the colour via HHFigureOver. The ratio sees the id underneath, normally empty over a sprite floor, and returns one. Coats and instruments are visible at the same hour. The difference is tied to render scale, not settling or band timing.

## Comparing the options

LampShadowProfile.RoomFigures ships as WarmFill (B). For filming in the editor, set the taproom component?s `CaptureFigureLook` to `LampShadowProfile.FigureLook.Stage` (C) and restore the previous nullable value in `finally`. Null follows the profile. The override is per room and never serialized. Now preserves the old calculation. RoomPools lets the room lamps cover figures at both scales. WarmFill adds midtone light to their painted colours, preserving black ink. Stage also lights a soft ellipse on the configured stage sheet. Its offset is measured from the sheet pivot and the horizontal radius follows the half-width of the band area. Both room sheets are on the tavern prefab today. The first two changes follow any active RoomAmbient and test the sprite alpha at the feet. No new light, shadow or render pass.

Run the PlayMode test TavernBandPlatePlayTests.TheBandAndTheFloor_AtTwoBeats with a graphics device, an isolated HH_TEST_RUN_SAVE and the additional argument `-tavernFigureLight <output-directory>`. The evidence run uses the room overrides and leaves the profile alone. Its four renders per view share an engine frame. The wide views use 32 px/m and the band uses 64 px/m. The latter already gets room pools in Now so A should match there. At 19:30 with the lamps out every option should match.

The 22:00 test on D3D11 at 720 x 540 measured 349 draws for every frame sampled. Median editor frame intervals in ms were 23.09 (Now), 24.13 (A), 22.46 (B), 23.28 (C). Each look had 48 samples in rotating blocks. The middle halves overlap. These timings include editor overhead and do not establish standalone frame rate or isolate GPU cost.
