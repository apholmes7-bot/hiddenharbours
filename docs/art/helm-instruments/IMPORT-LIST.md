# Import list: helm instruments

For the local team with the editor. Nothing here has been imported, opened in Unity, or wired to code.
These are source PNGs plus a JSON record per piece. Every step below is still to do.

**Re-import after the in-game look (9 December).** These pieces changed after the first import, and their
sheets and JSON must be brought in again:

- `tach`, `tach_twin` and `fuel`: numerals on the scale (0 to 6; E and F).
- `tach`, `tach_twin`, `fuel`, `speed`, `wind_speed`, `wind`, `compass` and `compass_white`: the dials now fill
  their housings. The needle and card cells grow (see §1), so their `at`, `pivot` and cell sizes in the
  JSON change. Re-slice from the JSON, not from the old grid.
- Every needle is now three pixels wide. The gauges' needles are red-orange at night, so `temp_oil`,
  `hauler` and `winch` change too, though their cells do not. The autopilot's rudder needle and the
  portable tank's needle are three pixels wide as well and keep their colours; their cells do not change.

Uncompressed, the kit goes from 69.5 MB to 77.6 MB.

## 1. Where the files go

Copy each piece's sheets from `docs/art/helm-instruments/sheets/` into its own folder under
`Assets/_Project/Art/UI/Helm/Instruments/`. Keep the file names: the JSON refers to them. Keep the
JSON beside the art, or turn it into a Def (see §4).

| Piece | Folder | Sheets (slice by the cell size, no offset, no padding) |
|---|---|---|
| `autopilot` | `Assets/_Project/Art/UI/Helm/Instruments/Autopilot/` | `autopilot_body.png`, `autopilot_overlay.png`: cell 112×144, 4 across<br>`autopilot_course_knob.png`: cell 47×47, 36 frames, day and night rows<br>`autopilot_rudder_needle.png`: cell 84×32, 15 frames, day and night rows<br>`autopilot_mode_lever.png`: cell 14×32, 2 frames<br>`autopilot_mode_lamp.png`: cell 17×17, 2 frames |
| `cap` | `Assets/_Project/Art/UI/Helm/Instruments/Cap/` | `cap_body.png`, `cap_overlay.png`: cell 16×144, 4 across |
| `compass` | `Assets/_Project/Art/UI/Helm/Instruments/Compass/` | `compass_body.png`, `compass_overlay.png`: cell 112×144, 4 across<br>`compass_card.png`: cell 85×85, 72 frames (24 across, 3 lines per state), day and night rows<br>`compass_card_unlit.png`: cell 85×85, 72 frames (24 across, 3 lines per state) |
| `compass_white` | `Assets/_Project/Art/UI/Helm/Instruments/CompassWhite/` | `compass_white_body.png`, `compass_white_overlay.png`: cell 112×144, 4 across<br>`compass_white_card.png`: cell 85×85, 72 frames (24 across, 3 lines per state), day and night rows<br>`compass_white_card_unlit.png`: cell 85×85, 72 frames (24 across, 3 lines per state) |
| `dory_tiller` | `Assets/_Project/Art/UI/Helm/Instruments/DoryTiller/` | `dory_tiller_body.png`, `dory_tiller_overlay.png`: cell 179×216, 4 across (empty: everything leans)<br>`dory_tiller_arm.png`: cell 179×216, 9 frames (one per lean), day and night rows; each frame has its own pivot (`pivot_each`)<br>`dory_tiller_arm_broken.png`: cell 179×216, 9 frames, the same pivots<br>`dory_tiller_throttle_seg.png`: cell 13×13, 72 stamps (9 leans × 8 segments), placed by `at_each`<br>`dory_tiller_run_lamps.png`: cell 17×13, 9 stamps (one per lean), placed by `at_each` |
| `fuel` | `Assets/_Project/Art/UI/Helm/Instruments/Fuel/` | `fuel_body.png`, `fuel_overlay.png`: cell 88×144, 4 across<br>`fuel_needle.png`: cell 63×63, 25 frames, day and night rows<br>`fuel_lamp.png`: cell 17×17, 1 frame |
| `gear` | `Assets/_Project/Art/UI/Helm/Instruments/Gear/` | `gear_body.png`, `gear_overlay.png`: cell 24×144, 4 across<br>`gear_lit.png`: cell 14×20, 3 frames |
| `hauler` | `Assets/_Project/Art/UI/Helm/Instruments/Hauler/` | `hauler_body.png`, `hauler_overlay.png`: cell 88×144, 4 across<br>`hauler_lever.png`: cell 28×104, 9 frames, day and night rows<br>`hauler_needle.png`: cell 27×27, 21 frames, day and night rows<br>`hauler_pto_lamp.png`: cell 17×17, 1 frame |
| `lever` | `Assets/_Project/Art/UI/Helm/Instruments/Lever/` | `lever_body.png`, `lever_overlay.png`: cell 96×144, 4 across<br>`lever_lever_chrome.png`: cell 96×144, 25 frames (21 across, 2 lines per state), day and night rows<br>`lever_lever_graphite.png`: cell 96×144, 25 frames (21 across, 2 lines per state), day and night rows |
| `loran` | `Assets/_Project/Art/UI/Helm/Instruments/Loran/` | `loran_body.png`, `loran_overlay.png`: cell 120×144, 4 across<br>`loran_steer_bar.png`: cell 98×14, 12 frames<br>`loran_closing_bar.png`: cell 72×7, 9 frames<br>`loran_memory_pip.png`: cell 5×7, 2 frames<br>`loran_fix_lamp.png`: cell 17×17, 2 frames<br>`loran_power_lamp.png`: cell 9×9, 1 frame |
| `paper_chart` | `Assets/_Project/Art/UI/Helm/Instruments/PaperChart/` | `paper_chart_body.png`, `paper_chart_overlay.png`: cell 112×144, 4 across |
| `plotter` | `Assets/_Project/Art/UI/Helm/Instruments/Plotter/` | `plotter_body.png`, `plotter_overlay.png`: cell 120×144, 4 across<br>`plotter_own_boat.png`: cell 9×9, 16 frames, day and night rows<br>`plotter_marks.png`: cell 9×9, 3 frames, day and night rows<br>`plotter_range_pips.png`: cell 88×4, 7 frames, day and night rows<br>`plotter_sample_chart.png`: cell 96×80, 1 frame, day and night rows |
| `portable_tank` | `Assets/_Project/Art/UI/Helm/Instruments/PortableTank/` | `portable_tank_body.png`, `portable_tank_overlay.png`: cell 112×144, 4 across<br>`portable_tank_needle.png`: cell 21×21, 9 frames, day and night rows |
| `punt_tiller` | `Assets/_Project/Art/UI/Helm/Instruments/PuntTiller/` | `punt_tiller_body.png`, `punt_tiller_overlay.png`: cell 195×228, 4 across (empty: everything leans)<br>`punt_tiller_arm.png`: cell 195×228, 9 frames (one per lean), day and night rows; each frame has its own pivot (`pivot_each`)<br>`punt_tiller_arm_broken.png`: cell 195×228, 9 frames, the same pivots<br>`punt_tiller_throttle_seg.png`: cell 14×14, 72 stamps (9 leans × 8 segments), placed by `at_each`<br>`punt_tiller_run_lamps.png`: cell 28×21, 9 stamps (one per lean), placed by `at_each` |
| `radar` | `Assets/_Project/Art/UI/Helm/Instruments/Radar/` | `radar_body.png`, `radar_overlay.png`: cell 112×144, 4 across<br>`radar_sweep.png`: cell 67×67, 48 frames (30 across, 2 lines per state), day and night rows<br>`radar_echo.png`: cell 5×5, 4 frames, day and night rows<br>`radar_range_knob.png`: cell 15×15, 6 frames, day and night rows<br>`radar_power_lamp.png`: cell 7×7, 1 frame |
| `sounder` | `Assets/_Project/Art/UI/Helm/Instruments/Sounder/` | `sounder_body.png`, `sounder_overlay.png`: cell 112×144, 4 across<br>`sounder_range_knob.png`: cell 19×19, 3 frames, day and night rows<br>`sounder_range_lamp.png`: cell 11×11, 3 frames<br>`sounder_alarm_lamp.png`: cell 13×13, 1 frame<br>`sounder_echo_rock.png`: cell 148×40, 1 frame<br>`sounder_echo2_rock.png`: cell 148×40, 1 frame<br>`sounder_echo_sand.png`: cell 148×40, 1 frame<br>`sounder_echo2_sand.png`: cell 148×40, 1 frame<br>`sounder_echo_mud.png`: cell 148×40, 1 frame<br>`sounder_screen.png`: cell 74×84, 15 frames |
| `speed` | `Assets/_Project/Art/UI/Helm/Instruments/Speed/` | `speed_body.png`, `speed_overlay.png`: cell 88×144, 4 across<br>`speed_needle.png`: cell 63×63, 41 frames (32 across, 2 lines per state), day and night rows |
| `switches` | `Assets/_Project/Art/UI/Helm/Instruments/Switches/` | `switches_body.png`, `switches_overlay.png`: cell 112×144, 4 across<br>`switches_rocker.png`: cell 42×22, 25 frames, day and night rows |
| `tach` | `Assets/_Project/Art/UI/Helm/Instruments/Tach/` | `tach_body.png`, `tach_overlay.png`: cell 112×144, 4 across<br>`tach_needle.png`: cell 87×87, 49 frames (23 across, 3 lines per state), day and night rows |
| `tach_twin` | `Assets/_Project/Art/UI/Helm/Instruments/TachTwin/` | `tach_twin_body.png`, `tach_twin_overlay.png`: cell 88×144, 4 across<br>`tach_twin_needle_port.png`: cell 49×49, 33 frames, day and night rows<br>`tach_twin_needle_stbd.png`: cell 49×49, 33 frames, day and night rows |
| `tanks` | `Assets/_Project/Art/UI/Helm/Instruments/Tanks/` | `tanks_body.png`, `tanks_overlay.png`: cell 64×144, 4 across<br>`tanks_bar_0.png`: cell 8×80, 17 frames, day and night rows<br>`tanks_bar_1.png`: cell 8×80, 17 frames, day and night rows<br>`tanks_bar_2.png`: cell 8×80, 17 frames, day and night rows |
| `telegraph` | `Assets/_Project/Art/UI/Helm/Instruments/Telegraph/` | `telegraph_body.png`, `telegraph_overlay.png`: cell 88×144, 4 across<br>`telegraph_handle.png`: cell 20×144, 7 frames, day and night rows<br>`telegraph_order_lamp.png`: cell 18×9, 7 frames |
| `temp_oil` | `Assets/_Project/Art/UI/Helm/Instruments/TempOil/` | `temp_oil_body.png`, `temp_oil_overlay.png`: cell 64×144, 4 across<br>`temp_oil_needle_temp.png`: cell 41×41, 17 frames, day and night rows<br>`temp_oil_needle_oil.png`: cell 41×41, 17 frames, day and night rows |
| `twin_levers` | `Assets/_Project/Art/UI/Helm/Instruments/TwinLevers/` | `twin_levers_body.png`, `twin_levers_overlay.png`: cell 120×144, 4 across<br>`twin_levers_lever_port.png`: cell 40×112, 9 frames, day and night rows<br>`twin_levers_lever_stbd.png`: cell 40×112, 9 frames, day and night rows<br>`twin_levers_gear_lamp.png`: cell 10×12, 3 frames |
| `vhf` | `Assets/_Project/Art/UI/Helm/Instruments/Vhf/` | `vhf_body.png`, `vhf_overlay.png`: cell 112×144, 4 across<br>`vhf_channel_knob.png`: cell 31×31, 12 frames, day and night rows<br>`vhf_mic.png`: cell 20×38, 2 frames, day and night rows<br>`vhf_lamps.png`: cell 7×7, 3 frames |
| `warn_lamps` | `Assets/_Project/Art/UI/Helm/Instruments/WarnLamps/` | `warn_lamps_body.png`, `warn_lamps_overlay.png`: cell 64×144, 4 across<br>`warn_lamps_lit.png`: cell 19×19, 6 frames |
| `wheel` | `Assets/_Project/Art/UI/Helm/Instruments/Wheel/` | `wheel_body.png`, `wheel_overlay.png`: cell 256×144, 4 across<br>`wheel_spokes.png`: cell 256×144, 24 frames (8 across, 3 lines per state), day and night rows<br>`wheel_king.png`: cell 32×32, 192 frames (64 across, 3 lines per state), day and night rows |
| `winch` | `Assets/_Project/Art/UI/Helm/Instruments/Winch/` | `winch_body.png`, `winch_overlay.png`: cell 112×144, 4 across<br>`winch_lever_port.png`: cell 28×104, 9 frames, day and night rows<br>`winch_lever_stbd.png`: cell 28×104, 9 frames, day and night rows<br>`winch_needle.png`: cell 27×27, 21 frames, day and night rows<br>`winch_pto_lamp.png`: cell 17×17, 1 frame |
| `wind` | `Assets/_Project/Art/UI/Helm/Instruments/Wind/` | `wind_body.png`, `wind_overlay.png`: cell 112×144, 4 across<br>`wind_needle.png`: cell 87×87, 72 frames (23 across, 4 lines per state), day and night rows |
| `wind_speed` | `Assets/_Project/Art/UI/Helm/Instruments/WindSpeed/` | `wind_speed_body.png`, `wind_speed_overlay.png`: cell 88×144, 4 across<br>`wind_speed_needle.png`: cell 63×63, 41 frames (32 across, 2 lines per state), day and night rows |

## 2. Import settings

`Assets/_Project/Art/Editor/ArtImportPipeline.cs` stamps the project's import lock on first import:
Sprite (2D and UI), PPU 32, Point filter, Compression None, mip maps off, sRGB on, Clamp, centre pivot,
Full Rect mesh. None of the sheet names ends in a data-channel suffix (`_mask`, `_normal` …), so all of
them import as colour art. Check that each one has those settings, then per sheet:

- **Sprite Mode: Multiple**, sliced with **Grid By Cell Size** at the JSON `cell` (the table above),
  offset 0, padding 0. Keep the slices in grid order; the JSON's frame index counts left to right, then
  down (`frame_at` in each JSON). A day-and-night sheet has its night frames on the lines below the day
  frames.
- **Max Size: leave it at 2048.** Every sheet is at most 2048 wide (the wheel's two strips are exactly
  2048) and 864 tall. Long strips wrap onto further lines so they stay under the editor's default. Do not let
  any sheet be resampled: one resampled sheet brings back the mixels this pass removes.
- **Read/Write:** off, unless the host chooses to blit frames into the band's `DrawSurface` (§3b). Then it
  needs to be on, for `GetPixels32`.
- `.gitattributes` already sends every `*.png` to LFS. `git check-attr filter <file>` prints `filter: lfs`.

## 3. How a piece is drawn (for ui-ux)

Every piece is a stack: **body cell for the state → each part's frame at its `at` offset → overlay
cell**. States are `day`, `night` (panel lights on), `off` (no power) and `broken`. A broken gauge draws
its stuck, bent needle into the overlay, so draw no needle frame for that state. The JSON gives, per
part, the drive (`frame = round(value01 * (frames - 1))` for needles, and so on), the value it reads,
the sweep and pivot, and a `procedural` block for the gauges. That block lets the host draw the needle
with the rigs' `thickLine`, as the C# renderers do today, instead of using the strip. If the host draws a needle that way, a needle two pixels wide needs the extra half-pixel stamps across
its width that `helmpx.Canvas.stroke` adds, or on a diagonal it shows a ladder of one-pixel holes the strips do not have.

Two ways in, both whole-pixel:

- **a. UI Images.** One `Image` per layer at k× native size, positioned in whole band px, with the sprite
  swapped per frame. No rotation and no fractional scale on any of them.
- **b. Blit into the band's `DrawSurface`.** The same stack copied pixel for pixel into the piece's
  surface, the way the plates are drawn now. This keeps the band one texture.

Either way, nothing is rotated at run time: the frames are the drawing at each angle.

**Choosing a state from Core.** A suggestion, not yet agreed with ui-ux. It uses `InstrumentStatus` in
`Core/Boats/WorkingHelm.cs`:

| `InstrumentStatus` | What to draw |
|---|---|
| `NotFitted` | no piece: the band's blank (the `cap` piece's tone, or leave the gap) |
| `Off` | the `off` cell, and no lit overlays |
| `Unavailable` | the `day` or `night` cell with no reading: needles at rest, an empty screen |
| `Ready` | the `day` or `night` cell, by the panel lights |

`broken` is for damage, which has no model yet. For the sounder, `BottomType.Unknown` draws only the
zero line and no echo strip.

## 4. The data (one entity per file)

`pieces/<piece>.json` carries `id: helm_piece.<name>` (stable, append-only) and the schema
`hh.helm-piece/1`. It is the authoring record. Turning it into ScriptableObject Defs needs a new Def type
(Core or UI). That is a lead-architect and tools-editor decision, and no C# was written for it here. Until
then, the JSON is what a hand-written renderer table reads its offsets from.

## 5. What has to change in the game for each piece to show

This pass changed none of these:

| Piece | What it replaces or adds | Host work |
|---|---|---|
| `switches` | the switch crops of the dash chrome (printed DECK, SPOT, NAV …) | a new `HelmBandPieceKind` (or a swap of the crop), rockers driven by the same switch states; `cap` for fitted-but-unwired |
| `tach`, `fuel` | the tach and fuel crops (numerals, E/F/FUEL) | swap the crop for the piece; fuel already has a live source (`TryReadFuel`); RPM is faked from throttle today |
| `gear` | `HelmBandPlateRender.GearLetter` (F, N, R) | draw the lit lamp in the drive piece's 24 px column |
| `sounder`, `radar`, `plotter` | the `SounderPlate`, `RadarPlate` and `GpsPlate` word plates | swap each plate for its piece; the sounder reads `KeelDepthReading.Bottom` and depth; the plotter host keeps drawing the chart from `NavChartSource` in the piece's four tones |
| `compass`, `compass_white` | the band compass piece, which draws no compass today, and the flush Ritchie card | heading → card frame. **The white card on open boats** (skiffs, RIBs, runabouts, sloops), **the black card in wheelhouses** (Novi, Cape, sport fishers, draggers, ships) |
| `loran` | nothing (owed by `loran-navigation.md` §7) | the Loran instrument host and its keypad; only `helm.cape_islander` has the slot (not the Novi boats) |
| `autopilot` | nothing (the slice-2 status seam exists, nothing is drawn) | lamp and lever from the autopilot state; the course knob from the set heading. Not on outboard skiffs or runabouts |
| `hauler` | nothing (the haul is a deck station) | a new piece kind: handle frame `round((drive + 1) / 2 * 8)`, detents at 0 (haul), 4 (stop) and 8 (pay out), the in-between frames for its travel; needle from the line's load; pump lamp while engaged. Only once a hauler can be driven: then it takes the plotter's place on the Novi boats (class `5b_novi_hauler`) and the radar's on the Cape Islander (class `6b_cape_hauler`). Until then the Novi keeps its working plotter (class `5_novi`) |
| `temp_oil`, `warn_lamps`, `tanks`, `speed`, `wind_speed`, `vhf`, `winch`, `twin_levers`, `telegraph` | nothing | new piece kinds. Temperature, oil, charge, bilge, split tanks, radio, hauler and winch have no model yet: the JSON `source_note` says what to hold them at until one lands |
| `portable_tank` | nothing (missing on the tiller hulls) | a card beside the tiller card, at the band's scale |
| `punt_tiller` | the punt's borrowed dory tiller, and the rotated-raster lean | a card drawn at nine leans, each frame cut to its own extent in one 195×228 cell. Draw arm frame `round((swing / 45 + 1) * 4)` so its `pivot_each` point sits on the clamp pivot; stamp the lit throttle segments (`lean * 8 + j` for every j below `round(throttle * 8)`) and, while the engine runs, the run lamps, each at its `at_each` from that frame's top-left. HelmOverlayHost stops rotating the card |
| `dory_tiller` | `TillerRig`'s 120×244 card on the dory outboard, and its rotated-raster lean | the same as `punt_tiller`, in a 179×216 cell: the frame's `pivot_each` point sits where the old card's pivot (60, 214) did; frame from the lean, stamps from throttle and running, no rotation |
| `wheel` | `WheelRig`'s per-repaint draw in the band's 256 px wheel cell | spokes frame `round(deg / 1.875) % 24`, then the king spoke stamp `round(deg / 1.875) % 192` at its `at_each` offset; the night row by the panel lights. The grab hit box is unchanged |
| `lever` | `LeverRig`'s redraw in the drive piece's 96 px window | frame `round((drive + 1) / 2 * 24)`; chrome or graphite by hull (graphite on the console skiffs); `grip_at_frame` gives the grip centre for the hit box. The throw is re-centred, so full astern no longer collapses into a blob at the bottom |
| `wind` | the wind dial piece of `WindRig`, whose drum digits break the no-text rule | needle frame `round((awa + 180) / 5) % 72` from `HelmWind.TryRead` |
| `cap` | the band's end caps, which use the plate's near-black rim | draw it at each end of the band |

Every band in `contact/classes.json` fits the band as it is: one row, at most 1280 px, at most 512 px
on each side of the centred wheel, and 11 pieces, caps included. There is no overhead row. The README's
class table lists what each class carries and what was left out for want of room.

## 6. Slot widths: the band tables are code

The band's two layouts (`Skiff` and `Pilot` in `HelmBandGeometry.cs`) hold each slot's width in C#. Four
slot widths already match the pieces; the others do not, so the tables need an edit (code, not data)
before these pieces drop in:

| Slot | Width today (skiff / pilot) | Piece | Piece width |
|---|---|---|---|
| Cap | 16 | `cap` | 16 |
| Wheel | 256 | `wheel` | 256 |
| Compass | 112 | `compass`, `compass_white` | 112 |
| Drive | 120 | `lever` (96) + `gear` (24) | 120 |
| Switches | 134 / 154 | `switches` | 112 |
| Tach | 128 / 116 | `tach` (`tach_twin` 88) | 112 |
| Fuel | 128 / 116 | `fuel` | 88 |
| SounderPlate, RadarPlate, GpsPlate | 104 | `sounder`, `radar` (112), `plotter` (120) | 112, 112, 120 |

A narrower piece can sit centred in a wider slot with the band's panel tone either side, but the
sounder, radar and plotter are wider than their 104 px plates, so those tables have to change. The
class bands in `contact/classes.json` use the piece widths.
