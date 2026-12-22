# St Peters reading order

## Baseline on 1542ecd629686c7fe2763b884c1c87d60bda264c

All entries start on Default, the only sorting layer. The mode matters more than the order.
An overlay is composited after the game camera, outside its sprite, mesh, shadow, weather
and volume passes. A camera-space canvas competes with them. Changing modes to get UI
into a RenderTexture changes the result.

| Reading surface | Owner and root | Mode | Order | What can cover it |
| --- | --- | --- | ---: | --- |
| Task note and folded chip | QuestPanelPresenter / QuestNoteCanvas | Overlay | 94 | Higher UI including the popup |
| Catch and feedback messages | DevToast_Canvas | Overlay | 96 | Other messages, HUD, speech |
| Watch | HudController / HUD_Canvas | Overlay | 100 | Speech and menus |
| Inner voice and passing lines | AmbientSpeechPresenter / AmbientSpeech_Canvas | Overlay | 109 | Modal speech and menus |
| Speech, name chip, text, marker and choices | DialoguePresenter / Dialogue_Canvas | Overlay | 110 | Menus and unsuppressed prompts. All parts inherit one canvas. |
| Interaction offer and chooser | InteractPopup_Canvas and InteractChooser_Canvas via PaperUi | Overlay | 208 | They share a slot. Interaction gating suppresses the offer while the chooser owns the key. |
| Villager conversation | ChatterDirector / Chatter | World space | 32764 | Ties snow, below the lamp ceiling. Subject to camera post-processing. |

### What a game-camera capture changes

* On Default, Y-sorted scenery (SortingBands orders 2 through 2402, centred at 1202)
  can draw over every converted overlay here. This includes plants over the watch or note,
  and pier ropes and posts over speech. A mesh in a SortingGroup takes the group's outer
  order. Changing just the child renderer cannot protect the text.
* Rain starts at 2502. DayNightController multiplies at 32760. Ground pools and sun
  shade use 32762 and 32763, clouds use 32763, snow can reach 32764 and SceneLight
  and LampShadowSystem can reach 32767. Raising a camera canvas to 31000 still leaves
  the multipliers above it. MoodGradeDirector uses a global URP volume after camera
  drawing. A sorting number cannot bypass that pass.
* The task leaf is 179 kit pixels wide. The 34% width budget at 960 allows only 326
  pixels, forcing a 1x bitmap face. Doubling the scaler externally doubles the drawing
  without updating QuestNoteFootprint or its click target. A capture using a different
  screen from the one reported by HudScreen also misplaces the offer. The popup reserves
  300 reference units, while its actual right-aligned bubble can extend farther left.
* DevToast starts every message immediately. Four independent timers can run at once,
  with 44-unit text rectangles only 38 units apart. This happens in ordinary play too.
## Reproducing the failures

PlayMode, St Peters, seed 12345, normal follow camera (orthographic half-height
8.4375), 960×540 and 1920×1080. Set both HudScreen and the follow camera to the
target size. Settle the camera, then allow at least three frames after changes.
For the original capture path, redirect active root overlays to ScreenSpaceCamera
on the main camera at near clip plus one. Leave layer and order alone.

| Place in metres | Staged state | Result on the baseline |
| --- | --- | --- |
| 16.63, 4.68 | Task and bucket offer, then Ginny line | Plants cross the note, watch and type. A building covers the right side of the bubble. |
| 3.20, 29.22 | LeBlanc counter, anchored line | The shop covers most of the words. With the earlier driver’s additional 2x scaler and order 31000 the task covers the offer and still takes shadows. |
| 3.85, 30.10 | Marguerite line without an anchor | A post through the centre, a fence through the right and crates over the name. |
| 232.60, 6.00 | Basil line, then three catch signals together | The camera’s water reflection picks up lettering. Three notices draw together. |
| 206.90, 5.65 | Basil without an anchor | A coil of rope crosses the second line. Vegetation hides the watch. |
| 207, 3.62 | Basil line at night | Watch, task and speech are almost black. |

These are staged presentation checks using existing dialogue assets, a supplied demo
save and scripted positions. They do not establish a quest or sale outcome. The
regular overlay path does not put these words in the reflection input.

## Final order and regression checks

ReadingSurface reserves Reading above Default for world and camera canvases. Unity
can reset the layer during a render-mode switch, so the component checks it before
rendering. Gameplay overlays continue to use their own compositor after the grade.
In ascending order the slots are chatter 90, tasks 94, notices 96, watch 100,
ambient speech and inner voice 109, dialogue including name and choices 110,
offer 208 and chooser 209. Never assign a world renderer or sorting group to Reading.

The 38% width allowance gives the note a 2x face at 960 and 4x at 1920. Its own
fit drives drawing, click targets and the published footprint. The offer accounts
for its widest label. A free conversation can move up to clear the leaf when there
is room. A speaker-anchored conversation keeps its existing tail solver. Notices
queue in arrival order and stop aging while a modal interaction owns the key.

Run ReadingSurfaceTests in EditMode and ReadingSurfacePlayTests in PlayMode,
including with a null device. The layout check reserves the entire top band for
the watch. The canvas check forces a canvas update after changing render mode.
For camera comparisons, set the target size as above and leave sorting and note
scale untouched. Camera-only pictures can still reflect the UI in calm water
because the reflection samples the camera image after transparents.
