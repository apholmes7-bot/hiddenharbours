# Vehicle dashes 1: intake

What the game side must do to put `docs/art/rigs/ui/vehicle-dashes-1/` in front of a driver. Nothing here has been
imported or opened in the editor. To see it working, open that folder's `page/index.html`.

25 dashes cover the 53 vehicles a player can drive. 314 pieces, 400 sheets, about 214 MB uncompressed if every dash were loaded;
only the one being driven needs to be, at most 10 MB. The two pedals are shared.

## 1. Files and import settings

Copy each dash's sheets from `sheets/` to `Assets/_Project/Art/UI/Vehicles/<Dash>/`, keeping the file names. A sheet belongs to the
dash its name begins with. `pedal_go_press.png` and `pedal_stop_press.png` go in `.../Vehicles/Shared/`.

The settings are the boats' (`docs/art/helm-instruments/IMPORT-LIST.md`, part 2): sprite, 32 pixels a unit, point filter, no
compression, no mip maps, sRGB on, clamp, full rect. In addition:

- Sprite mode multiple, sliced by the `cell` in the piece's JSON, no offset, no padding. Slice from the JSON, not from the grid of an older import.
- Max size 2048. No sheet is wider or taller.
- Read/write on only if the host blits into a draw surface, as the boats' band does.
- Load a dash when the driver sits down and let it go when they step out. Do not keep 25 in memory.

## 2. A host and its data

The boats' host cannot take these: `ConsoleRigKind`, `HelmBandLayoutDef` and the centred 256 pixel wheel are all about boats. Its
pieces, slots, ids and sizes stay as they are.

- **Pieces.** `HelmPieceDef` already has the right form: a body of four cells, parts as strips, `AtEach`. Either use it for
  `dash_piece.*` ids too, or make a sister type in Core. It needs three things more: a part whose frame is a paint, a body that may be missing, and an overlay that may be missing.
- **One data file a dash,** `vehicle_dash.<name>`, from `dashes/<name>.json`: the stack in drawing order with places, the slots,
  the speed scale, the touch areas, the phone stretch, and which vehicles share it. Ids are new and do not touch any that exist.
- **Drawing order** is the stack's order. Layers are only names for people.
- **Place.** A band stands on the bottom edge, centred, its tile repeated to both sides when the window is wider than she is. A pod is centred, with no tile.
- **Which dash.** Put a reference on `VehicleDef`, so a new vehicle names its dash as data.
- **When.** Show on `ActiveVehicleChanged` with someone at the wheel; hide on stepping out. `M` hides a boat's helm: let it hide this too.
- **State.** `day` or `night` by the same rule as the headlamps, so panel and road light together. `off` for the moment of getting in or out. `broken` has no cause today.
- **The head-up display** must give up the bottom of the screen while a band is up, as it does for a helm.

## 3. Values that must first pass through Core

The display code sees Core only, and none of these is in Core today. One small read-only interface beside `IDriveSeat`, filled by
Vehicles and read once a frame without allocating, covers the lot.

| Value | Where it is now | Note |
|---|---|---|
| speed, throttle, brake, steer, distance, both track speeds, afloat | `VehicleController` | use the turned wheel, `Steer`, not `SteerDemand` |
| headlamps lit | `RoadLamps` | not one value: it is "running" and the night gate together. Publish the answer, do not work it out twice |
| what stands open | `VehicleDoors`, groups `drive ride hood tilt rollup gate barn slide` | the cab door lamp is `drive` or `ride` |
| bed loaded | `RoadBed.IsEmpty` | |
| fork height, load, rating, refusal, lift | `ForkCarrier`, `ForkImplementDef` | the rating falls with height; the load dial shows the share of it |
| trailer coupled | `VehicleHitch.IsCoupled`, `BallHitch.Trailer` | two kinds of hitch, one answer |
| trailer swing | headings of tractor and trailer | divide by `JackknifeCapDegrees`; half way is straight, and where it rests with nothing coupled |
| hour | `IGameClock.HourOfDay` | already in Core |

**One fact differs from the brief.** The pickup's ball hitch does tell the driver, at the wheel, that the trailer is lined up or
why it is refused: `BallHitch` publishes `TrailerCaptureChanged`, which is in Core. But it says so in a sentence, and its true or false covers both. Give it a
reason (none, lined up, refused) and both lamps on the trailer box can go live. They are marked `proposal` until then. The semis'
fifth wheel publishes the same event for "lined up".

## 4. Who shares a dash

| Dash | Vehicles |
|---|---|
| `banks_pickup` | the nine `banks_pickup*`. Only `banks_pickup_crew_short` draws the trailer box |
| `wharf_service` | `wharf_service`, `wharf_service_pipe` |
| `creek_panel` | `creek_panel`, `creek_panel_glazed` |
| `creek_highroof` | `creek_highroof`, `_ladder`, `_cold`. Only `_cold` draws the chiller box |
| `strait_cube` | `strait_cube`, `strait_cube_parcel` |
| `medium_truck` | the fifteen `wharf_stake*`, `landings_reefer*`, `ironbound_oil*`, `quarry_tipper*`, `banks_boom*`, `strait_freight*`; each kind draws its own job strip |
| `banks_tractor` | `banks_tractor`, `banks_tractor_day` |
| the other 18 | one each |

A stack entry with `vehicles` is drawn on those only. Paints of one vehicle share a dash; the paint piece's `paints` list says which frame belongs to which `vehiclepaint.*` id.

**None needed:** `bunk_dory` and `utility_short` (trailers, though they sit in the same data folder), the flatbed and reefer trailers, the campers.
**Waiting, because they are only scenery:** the golf cart (`CmbCourse_GolfCart`), the red and grey sedans (`CmbHouses_Car_Sedan`) and the blue and white wagons (`CmbHouses_Car_Wagon`).

## 5. Keys and gamepad

No key that works today changes. Driving has no gamepad or touch binding at all, so all of the right hand columns are new.

| What | Key | Gamepad | Clashes to settle |
|---|---|---|---|
| go | W, up | right trigger | the camera's shutter has it, never while driving |
| stop, then back | Space; S, down | left trigger | S backs as today. On a pad, the trigger stops first and backs when pulled again from a stand |
| steer | A D, left, right | left stick | the chooser moves its mark with the same stick: it must take the stick while it is open |
| forks | R, F | right stick up, down | |
| get out | E | A | A also confirms in the chooser |
| lamps (new) | L | d-pad up | L is the boats' searchlight, in another mode. The chooser reads the d-pad while open |
| horn (new) | B | press the left stick | B is free. H is in use |
| mast tilt (new) | J, U | right stick left, right | both free |
| hide the dash | M | none | M already hides a boat's helm |

X on the pad folds the tasks note in every mode, and Y is the autopilot and the camera: neither is used here. C stays free. Offer the
click on the dash first: every touch area works for a mouse. Input goes through the `Drive` map and its source, not a key read in the display (ADR 0043).

## 6. The phone

The display canvas is 1280 by 720 matched to the window, and the band's scale is the window's height over 1080, never below 1. On a phone with three real pixels to a page pixel that
draws the band at a third to a half of the size meant here: far too small to press.

- Work in page pixels: one art pixel to one page pixel, so three real pixels on most phones, always a whole number.
- Sink the dash until its top 104 rows show. Show 844 pixels from `phone.x`; on a wider phone show more at the right.
- The two pedals stand at the right, 60 by 104 each, over the last 132 pixels. Nothing that is read or pressed lies under them.
- Touch areas in `dashes/*.json` are in the dash's own pixels, at least 44 by 44, none overlapping. For a mouse the same areas do.
- `review/window_*_phone_scales.png` shows the first four at this scale (above) and at three art pixels to two (below). At three to two the whole band fits, but a lamp is
  14 pixels wide and touch areas shrink to 29. My advice is one to one for the dashes, even if the boats choose otherwise.
- Keep clear of the notch and the home bar: the sunk rows are at the bottom, so the bar covers dash and not controls.

## 7. Tests to write

- Every drivable vehicle names a dash; every dash's vehicles exist; each paint scheme has a frame.
- Each sheet is as large as its JSON says, and imports with the settings above.
- The needle's frame at rest, at half and at top speed, and the same in reverse; full speed stays on the scale for every vehicle that shares it.
- The wheel's frame at -1, 0 and +1, with +1 to the left.
- Each lamp follows its value: brake, reverse, each door group, load, water, refusal, coupled.
- A trailer box only on the short crew cab; the right job strip on each of the fifteen.
- Nothing allocates while driving. Nothing shows without a driver. Shipped keys are unchanged.
- At 844x390 every touch area is 44 or more page pixels and lies on the screen.

## 8. Saved games

Nothing above changes a saved game: all of it is read live or worked out again. Two things would, so they are apart, for a decision:

- **A distance counter that lasts.** `OdometerMeters` starts at nothing when a vehicle is set. The classic semi's distance hand shows only this drive.
- **A lamp switch that is remembered.** Without saving it, lamps go back to lighting by themselves.

## 9. What still reads wrong

- The trike and the enduro are the nearest pair by shape. Lamp shell and tall shroud tell them apart, but the bars are close kin.
- Four dark cabs (`modern_350`, `modern_2500`, `suv_4door`, `sedan_4door`) lose much of their difference at night, when only the lit dials stand out.
- The dually's strip dial, the classic semi's wood and red doors, the pale lower half of the 3500 and the green and blue steel of two work trucks are my choice. The rigs give nearly every cab the same dark tone.
- A small lamp picture is 13 pixels wide. Roll-up door and side door need a second look at 1x.
- The bars of the open machines turn in 17 steps about a dial that stays still. On the real thing the trike's lamp and dial would turn with them.
- The steel dent of the `broken` state is plain. It is not seen today.
- The marks on the speed dials are even steps with no unit. `banks_pickup_speed_numerals` is the same dial with numbers from 0 to 12, metres a second,
  to compare. Other dashes' scales end at uneven values, so numbers there would need the scales changed first.
