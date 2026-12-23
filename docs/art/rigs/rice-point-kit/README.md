# The Rice Point kit: the wharf, the harbour works and the landing, baked

One kit for Rice Point's five art groups, one library and one draft pull request each (`lib/groups.cjs`):
A the wharf and the harbour works (`RptHarbour`), B the fish landing (`RptLanding`), C the shore by the
wreck (`RptShore`), D the road in and its houses (`RptRoad`), and E the point (`RptPoint`). Every group after A draws on group A's parts (roof, window, door, walls, word board). The bake,
the check and the sheets take `--group B` (default A); each group has its own sprite folder under
`Assets/_Project/Art/Sprites/RicePoint/`, its own manifest, pins (`pins/<group>/`) and review sheets
(`review/<group>/`). Group A's paths are the ones it was first baked to.

The pictures for the Rice Point key-scene rows drawn by this kit's first library, `RptHarbour`
(group A in `docs/design/rpt-key-scenes/`): the bollards and wire reels, the gear store, the ice
house and its chute, the harbour office, the net loft, the weigh shed and the derrick, and the wharf
itself: its deck, its crib faces and its fender run, tiled along its 28 degree face. They are drawn in node from
the key scene records themselves (`Assets/_Project/Data/KeyScenes/KeyScene_rpt_*.asset`), through the
same builder and rasteriser as the Nine Mile Creek buildings (`plaza-stores/nmcStores.js` on
`nmc-set-pieces-kit/lib/coastalPass.js`), the same way `nmc-shore-kit/` bakes its two scenes. No
editor and no browser.

## What is here

| Path | What |
|---|---|
| `rptHarbour.js` | The nine pieces, each square to the grid (its roof and its south front to the camera, as the Nine Mile Creek buildings), and the wharf's three tiling pieces (deck, crib face, fender), drawn in their run's own frame and turned onto its 28 degree face. Ramps, textures, the marine window, the plank door, the word board with its letters one pixel per pixel, the gooseneck lamps, the derrick. Sizes, feet, colliders, anchors and sign words in `KINDS`. |
| `rptLanding.js` | Group B: the truck dock and the time clock booth, on group A's parts. |
| `rptShore.js` | Group C: the two torn hull plates, the loop of warp and the lifebuoy off the wreck; what runs below the sand is cut off at it. |
| `rptRoad.js` | Group D: the five houses on the road in, each a residence drawn to its lot's footprint, square to the grid, its door on the south front. |
| `rptPoint.js` | Group E: the point house, the day beacon on the point, and the weed and barnacle rims of the five ledge pools, each drawn to its pool's outline. |
| `lib/groups.cjs` | The five groups: each one's library, script, sprite folder, manifest, pins, review folder and expected row count. |
| `bake.cjs` | Reads the seven Rice Point records, lays each run row's tiles where its record lists them, draws one sprite per distinct piece (piece, turn, options) and, for a piece with later stages, each stage's picture under its own name, clears the lighting pass's dots, writes PNG, night overlay, `.meta`, sidecar, manifest and pin tables. |
| `lib/host.cjs` | The node host for the rig scripts, and a PNG writer and reader. Records are read with `nmc-shore-kit/lib/keyScene.cjs`. |
| `checks/check-kit.cjs` | Draws everything again and holds it against what is committed, and against the look rules. |
| `contact-sheet.cjs` | Writes the review sheets under `review/`. |
| `gameplay/*.gameplay.json` | One sidecar per sprite: bounds, foot, colliders, sort, walk, layer, mount, anchors, the door, the sign words, lights (each lamp's place, for the game to light). |
| `pins/*.tsv` | The bake's pins as plain tables; `tiles.tsv` lists every tile of every run (row, tile, sprite, place, height). |
| `review/` | Every piece at 1x four ways (day and night, on mid-green and mid-grey) beside a Nine Mile Creek house; each at 4x the same four ways (of a run, its first tile, and the approach side's deepest); the two scenes laid out by day and by night, every tile in place. |

Sprites land in `Assets/_Project/Art/Sprites/RicePoint/Harbour/` with `rptHarbour.today.json`, the
manifest (every row, its sprite, its place, its sort offset, every file's size and sha256, and the rows
of the same scenes that other kits draw).

## The second pass

The first pass gave every piece its shape, place and foot. The second gives it a surface and a life: roofs in shingles and sheets, windows
with rooms behind them, a deck that has been worked on, things standing about, and the wreck as a wreck. What the game side needs is in
`docs/art/rice-point-2-intake.md`. Where a section below still says a roof is a flat colour, a window a single blue pane, or a deck a repeated tile, this section wins.

| Path | What |
|---|---|
| `lib/rptFinish.js` | Roofs (cedar, asphalt shingle, standing seam, corrugated tin, tarred), walls in three ages, windows, and what a roof carries. A finish may give each shingle or sheet its own **material**, not only its tone, and a window its own night: `bake.cjs` calls `skin` and `nightOn` for it. |
| `rptGear.js` | Thirteen groups for the deck, two flat stains on it, four groups and three flat pieces for the yard, and Rice Point's own versions of ten pieces of the shared wharf dressing: racks, bench, net piles, reel, totes, trawl doors, fish crates, pallets, wood stacks and scale; and of three other shared pieces: lamp pole, ladder and diesel pump (`RptHarbour`). |
| `rptYards.js` | A yard group a household, a woodpile, a trodden path (`RptRoad`, `RptPoint`). |
| `rptShore.js` | also: the drift, scour pool, mast, ladder, plates and tide line round the wreck. |
| `rptWreck.js`, `wreck-sheet.cjs` | The stern trawler's faces as a wreck, her sidecar and her reference sheet. |
| `scenes.cjs` | Ten windows of the game's size and the wreck whole, before and after, by the hour: `review/scenes/`. |
| `snow.cjs`, `snow/` | A snow mask a building. |
| `checks/check-look.cjs` | Holds the pictures to the brief; `--before` runs it on the first pass, which fails the five marked checks. |
| `lib/before.cjs` | The first pass, drawn from git's history, for the comparisons. |

    node docs/art/rigs/rice-point-kit/checks/check-look.cjs [--before]
    node docs/art/rigs/rice-point-kit/scenes.cjs [scene ...]
    node docs/art/rigs/rice-point-kit/snow.cjs [--check]
    node docs/design/rpt-key-scenes/clear.cjs          # nothing new stands in a lane, a door or on the trap yard pad

**Rules it adds.** No roof has more than 45 % in one tone, and a slope over 6 m carries something. A window has a shadow under its head, something
in it, and four tones; at night rooms differ and some are dark. House windows have one meeting rail, the works' marine windows none; still no
cross. A deck tile has variants (`KINDS.deck.variants`), so no 16 m repeats. Tone patches down to 12 pixels are kept (it was 24), and the light is
taken flat (`fr.flatLight`), so shadows have one clean edge; a board's letters are lit without that pass, which ate them.

**The households.** Strand house: a sun porch full of seedlings. Cove house: a red seam roof, a chair on the deck, a skiff in the yard. Brook house: a net-mender's lean-to
inside the same footprint. Marsh cottage: half its shingles new, the ladder still up. Wharf house: boarded, one plank hanging, tall grass at the step.

## Bake, check, sheets

    node docs/art/rigs/rice-point-kit/bake.cjs [--group A..E]
    node docs/art/rigs/rice-point-kit/checks/check-kit.cjs [--group A..E]
    node docs/art/rigs/rice-point-kit/contact-sheet.cjs [--group A..E]

A second bake over an unchanged tree changes no byte and keeps every `.meta` GUID. If a record, a kit
script or a shared rig library changes, bake again; the check names what moved.

## The pieces

Every building and prop stands square to the grid (the owner's ruling of 12-05), but for the gear store and the ice house with its chute, turned with the wharf on 12-23. Sizes, feet and walk
outlines are region metres about the piece's ground point (the sprite's pivot): east, north, high.

| sprite | rows | size m (e x n x high) | sprite px | pivot px | foot / anchor | walk outline (metres about the pivot) | sort | night |
|---|---|---|---|---|---|---|---|---|
| RptHarbour_bollard | 7 | 0.4 x 0.4 x 0.7 | 14 x 25 | 7, 21 | ground point; foot [-0.2, 0.2, -0.2, 0.2] | (-0.2, -0.2) (0.2, -0.2) (0.2, 0.2) (-0.2, 0.2) | south edge -0.2 m (pivot offset -0.129) | no |
| RptHarbour_derrick | 1 | 10.8 x 7.35 x 7.2 | 348 x 198 | 100, 183 | ground point; foot [-0.35, 0.35, -0.35, 0.35] | (-0.35, -0.35) (0.35, -0.35) (0.35, 0.35) (-0.35, 0.35); (-0.427, 0.073) (-3.257, 2.903) (-2.903, 3.257) (-0.073, 0.427); (0.073, 0.427) (2.903, 3.257) (3.257, 2.903) (0.427, 0.073); (-0.6, 1.1) (0.6, 1.1) (0.6, 1.9) (-0.6, 1.9) | south edge -0.35 m (pivot offset -0.225) | no |
| RptHarbour_gearStore | 1 | 6 x 5 x 4.6, turned -27.9 | 268 x 244 | 134, 167 | ground point; foot [-3, 3, -2.5, 2.5] before the turn | (-3.821, -0.806) (1.481, -3.613) (3.821, 0.806) (-1.481, 3.613) | `southBoundary`, not one line; southmost corner -3.613 m | glass; 2 lamps in the sidecar |
| RptHarbour_iceHouse | 1 | 7 x 7 x 8.1, turned -27.9 | 330 x 357 | 165, 257 | ground point; foot [-3.5, 3.5, -3.5, 3.5] and anchor chute (3.5, 0, 4.5) before the turn | (-4.731, -1.455) (1.455, -4.731) (4.731, 1.455) (-1.455, 4.731) | `southBoundary`, not one line; southmost corner -4.731 m | glass; 1 lamp in the sidecar |
| RptHarbour_iceChute | 1 | 6.8 x 0.6 x 2, turned -27.9 | 203 x 126 | 7, 10 | hangs from the ice house anchor `chute`, 4.5 m up its east wall; pivot = the hinge | none (overhead) | with its host, just in front | no |
| RptHarbour_harbourOffice | 1 | 12 x 8 x 7.2 | 406 x 315 | 203, 202 | ground point; foot [-6, 6, -4, 4] | (-6, -4) (6, -4) (6, 4) (-6, 4) | south edge -4 m (pivot offset -2.571) | glass; 3 lamps in the sidecar |
| RptHarbour_netLoft | 1 | 8 x 14 x 8.5 | 278 x 508 | 139, 361 | ground point; foot [-4, 4, -7, 7] | (-4, -7) (4, -7) (4, 7) (-4, 7) | south edge -7 m (pivot offset -4.5) | glass; 2 lamps in the sidecar |
| RptHarbour_weighShed | 1 | 3.6 x 4.4 x 4.3 | 137 x 187 | 67, 139 | ground point; foot [-1.8, 1.8, -2.2, 2.2] | (-1.8, -2.2) (1.8, -2.2) (1.8, 2.2) (-1.8, 2.2) | south edge -2.2 m (pivot offset -1.414) | glass; 1 lamp in the sidecar |
| RptHarbour_wireReel | 2 | 1.4 x 1.1 x 1.4 | 42 x 52 | 21, 40 | ground point; foot [-0.62, 0.62, -0.55, 0.55] | (-0.62, -0.55) (0.62, -0.55) (0.62, 0.55) (-0.62, 0.55) | south edge -0.55 m (pivot offset -0.354) | no |

## The tiling pieces: the wharf's deck, crib faces and fender run

The owner's ruling of 12-05 (round 2): the wharf deck, the crib face and the fender run follow the
wharf's 28 degree face, as tiling pieces drawn here. Each is a run row in the plan (`run` in
`rpt-key-scenes.json`); `write-records.cjs` works out every tile's place, deck height and, for a face,
its bed at the tile's two ends, and writes them into the record (`rpt.run`, `rpt.tiles`), so a placer
reads them and never works them out again.

| run row | piece | along | tiles | what |
|---|---|---|---|---|
| `crib.rpt_head` | deck | v -26 to 12, at u 26 | 17 of 2.24 m | the head's deck, +3.4, planks laid across |
| `crib.rpt_approach` | deck | u -18 to 20, at v 0 | 17 of 2.24 m | the approach deck, ramping from the yard's +4.0 to +3.4 |
| `crib.rpt_face` | cribFace | v -26 to 12, at u 32 | 17 of 2.24 m | the head's face, where boats lie |
| `crib.rpt_end` | cribFace | u 20 to 32, at v -26 | 5 of 2.4 m | the head's south end |
| `crib.rpt_approach_side` | cribFace | u -18 to 20, at v -4 | 17 of 2.24 m | the approach's south side, from the bank top down the beach |
| `fender.rpt_face` | fender | on the face's joints | 8 | a pile on every second joint, clear of both ladders |

The head's inner side, its north end and the approach's north side look away from the camera and are
hidden behind the deck, so they are not drawn.

- **One tile, laid end to end.** A tile reaches 0.04 m past each end into its neighbours, and every
  texture on it repeats exactly once per tile, so a run reads as one piece. A tile gets no edge step:
  a stepped silhouette would print a dark seam at every join.
- **Turned, not redrawn.** Each piece is drawn in its run's own frame (+e along the run, a face in the
  plane n = 0 looking to -n) and turned by the row's `rpt.rotDeg`: -27.9 lays it along the wharf's u
  (out from the shore), 62.1 along its v (up the face).
- **The deck** is planks laid across the run, eight a tile, told apart by tone, not by seam lines.
- **A crib face** hangs from the deck edge: a creosoted cap log proud of the face, then the stacked logs
  in bands by absolute height, the region's tide levels from the ground plan: grey crib above the
  spring high (+2.2), the barnacle band down to the neap high (+0.99), rockweed below. The log courses
  sit at absolute heights too, so they line up from tile to tile on the approach's ramp.
- **Down to the bed.** A face is drawn down to the seabed 0.75 m out from it (in 0.2 m steps), never
  deeper than 0.4 m under the spring low: what the sea covers at every tide is the game's tidal face
  to hide, so drawing deeper buys nothing. On the approach the bed rises up the beach, so each of its
  17 tiles is its own sprite; the head's face and end are one sprite each.
- **The tide.** Each face tile and fender lists its lip (the deck edge it hangs from: two ends, region
  metres and height) in its sidecar and in the manifest, for the game's tidal face
  (`TidalFaceWaterline`). That cut is a flat line. These faces run off the grid, so a flat cut is right
  at a tile's middle and off at its ends by up to `tile.tide.flatCutErrorPx`: about 20 px on the head's
  face, 11 px on the south faces. A question in the pull request.
- **Layers.** Deck tiles are the walking surface (`layer: deck`, no collider: the ground is already
  raised to the deck inside the crib outlines). Faces and fenders are `layer: face`, the tidal faces'
  band, the fenders drawn over the face.

| sprite | run row | laid | tile length m | high m | sprite px | pivot px | layer | flat cut error px |
|---|---|---|---|---|---|---|---|---|
| RptHarbour_deck_head | crib.rpt_head | 17 | 2.235 | 0 | 376 x 160 | 188, 80 | deck | - |
| RptHarbour_deck_approach | crib.rpt_approach | 17 | 2.235 | 0.036 | 186 x 170 | 93, 85 | deck | - |
| RptHarbour_cribFace_face | crib.rpt_face | 17 | 2.235 | 6 | 40 x 190 | 18, 22 | face | 20.3 |
| RptHarbour_cribFace_end | crib.rpt_end | 5 | 2.4 | 6 | 74 x 173 | 38, 13 | face | 11.6 |
| RptHarbour_cribFace_approachSide_1 to _17 | crib.rpt_approach_side | 1 each | 2.235 | 1.0 to 5.9 | 70 x 49 to 70 x 169 | 36, 13 | face | 11.2 |
| RptHarbour_fender_face | fender.rpt_face | 8 | - | 6.2 | 17 x 163 | 0, 8 | face | - |

## Group B: the fish landing

The truck dock and the time clock booth (`rptLanding.js`), in `Assets/_Project/Art/Sprites/RicePoint/Landing/`.
The trucks are not drawn: the owner's ruling of 12-05 reuses the existing ones. The dually is the
game's own runtime vehicle (`vehicle.dually_3500`); no landing-sized forklift exists (the shipyard
rig's is a boat-hauling machine with no sprite, and a forklift rig is proposed for M3), so both
vehicle rows are references.

| sprite | rows | size m (e x n x high) | sprite px | pivot px | foot | sort | night |
|---|---|---|---|---|---|---|---|
| RptLanding_truckDock | structure.rpt_truck_dock | 6.9 x 5.15 x 1.35 | 223 x 141 | 126, 86 | foot [-3, 3, -2.5, 2.5]; anchor `load` at (0, 2.5, 1.2); station `truckDock.steps` | south edge -2.5 m | none |
| RptLanding_timeClockShed | structure.rpt_time_clock | 1.8 x 1.5 x 2.6 | 72 x 97 | 36, 73 | foot [-0.9, 0.9, -0.75, 0.75] | south edge -0.75 m | glass |

- **The dock** is a 6 x 5 m timber platform at truck-bed height (1.2 m), square to the grid. The truck
  backs to its north edge, where a rubbing strip runs along the top and two rubber bumpers hang on the
  face (the face looks away from the camera; the strip shows from above). Creosoted posts stand proud
  of the boards on its south front; two steps go up at its west end. Its deck uses group A's plank
  texture.
- **The landing was re-laid** for it. Laid in the wharf's frame, the dock fitted the yard's corner;
  square, at 6 x 7 m, it hung off the yard or into the turning circle or the harbour office wherever it
  stood. At 6 x 5 m it moved 2.7 m and stands 1.4 m off the office; the dually backs to its north edge
  facing north, 2.3 m clear of the turning circle; the booth moved 0.6 m to stand beside the truck,
  and the forklift, the pallets and the totes moved off the dock.
- **The booth** has no word board: its words were not among the five the owner ruled on.

## Group C: the shore by the wreck

What the beached stern trawler has shed on the sand round it (`rptShore.js`), in
`Assets/_Project/Art/Sprites/RicePoint/Shore/`. The wreck itself is not drawn here: its rust and
damaged paint belong to the wreck lane (the owner's ruling of 12-05). The rope scrap, the net float,
the driftwood, the rocks and the gull in the same scene are other kits' pieces and are referenced.

| sprite | rows | size m (e x n x high) | sprite px | pivot px | walk, layer | sort | night |
|---|---|---|---|---|---|---|---|
| RptShore_rustedPlate_1 | prop.rpt_wreck_plate_1 (`variant 1`) | 1.6 x 1 x 0.1 | 54 x 23 | 27, 12 | none (stepped over), ground | south edge -0.5 m | none |
| RptShore_rustedPlate_2 | prop.rpt_wreck_plate_2 (`variant 2`) | 1.6 x 1 x 0.1 | 54 x 25 | 27, 14 | none, ground | south edge -0.5 m | none |
| RptShore_wireCable | prop.rpt_wreck_cable | 2.7 x 1.2 x 0.1 | 89 x 28 | 44, 16 | none, ground | south edge -0.55 m | none |
| RptShore_lifebuoy | prop.rpt_wreck_lifebuoy | 0.75 x 0.75 x 0.12 | 26 x 20 | 13, 11 | none, ground | south edge -0.37 m | none |

- **Lying on the sand.** All four lie flat, so a walker steps over them (`walk: none`, no collider)
  and they draw on the ground layer, under figures. The kit names this in each piece's `KINDS`
  (`walk`, `layer`); the bake reads it there when its own tables say nothing.
- **The plates** are sheets of hull plate torn off the wreck, outer face up. The bottom paint stays in
  big dull red patches; rust has taken the rest, in broad blotches, a channel across the plate and a
  band along the torn edges. The torn edges are jagged in steps of two pixels or more; the straight
  edges are the weld seams the plate parted at. Variant 1 is bowed across its width (the turn of the
  bilge); variant 2 is bent near its north edge, which lifts. The second plate's row turned it
  (dir 2); it now faces south like everything else and is a second shape instead.
- **The warp** is a turn and a quarter of trawl warp gone to rust, diving under the sand and coming
  up again; both ends are under. It is drawn 0.08 m thick (about two and a half pixels), thicker than
  a real warp, so it keeps its tone at 1x instead of breaking into dots. What runs below the sand is
  cut off at the sand, so it reads as going in.
- **The lifebuoy** is faded orange with four bands of worn grey tape on its diagonals. The rope is
  gone and the name has worn off, so it carries no letters. Its round section is drawn as three flat
  steps: the crown all round, the outer side on the near half and the inner side of the hole on the
  far half.

## Group D: the road in and its houses

The five houses on the road in (`rptRoad.js`), in `Assets/_Project/Art/Sprites/RicePoint/Road/`.
Each stands on its lot in the ground plan (`Assets/_Project/Data/Terrain/RicePointGround/plan.json`,
`lots.houses`) and is drawn to that lot's footprint, square to the grid, its roof and its south
front to the camera, its door on that front. Each is a residence with a kitchen and a bathroom.
The wharf house is boarded up today; its lived-in picture is kept as a later stage's, under its own
name (the last row below), and no row places it.

| sprite | row | size m (e x n x high) | sprite px | pivot px | foot, door, lamps | sort | night |
|---|---|---|---|---|---|---|---|
| RptRoad_strandHouse | structure.rpt_strand_house | 12 x 8 x 7.5 | 406 x 311 | 203, 215 | foot [-6, 6, -4, 4]; door (0, -4); 1 lamp | south edge -4 m | glass, 8 windows |
| RptRoad_coveHouse | structure.rpt_cove_house | 9 x 7 x 5.1 | 314 x 241 | 157, 149 | foot [-4.5, 4.5, -3.5, 3.5]; door (-2.05, -1.5); 1 lamp | south edge -3.5 m | glass, 2 windows |
| RptRoad_brookHouse | structure.rpt_brook_house | 7 x 10 x 7.5 | 246 x 396 | 123, 280 | foot [-3.5, 3.5, -5, 5]; door (-2.25, -5); 1 lamp | south edge -5 m | glass, 3 windows |
| RptRoad_marshCottage | structure.rpt_marsh_cottage | 8 x 6 x 6 | 278 x 231 | 139, 156 | foot [-4, 4, -3, 3]; door (0, -3); 1 lamp | south edge -3 m | glass, 3 windows |
| RptRoad_wharfHouse | structure.rpt_wharf_house | 7 x 8 x 8.5 | 246 x 389 | 123, 287 | foot [-3.5, 3.5, -4, 4]; door (-2.25, -4); its lamp dark, none listed | south edge -4 m | none: boarded up |
| RptRoad_wharfHouse_bunkhouse | (stage 2 of structure.rpt_wharf_house; not placed) | 7 x 8 x 8.5 | 246 x 389 | 123, 287 | foot [-3.5, 3.5, -4, 4]; door (-2.25, -4); 1 lamp | south edge -4 m | glass, 6 windows |

- **The strand house** is a storey-and-a-half Cape, white shingles and green trim: two dormers on
  the south slope, a central brick chimney, and a glassed porch across the middle of the front, the
  way in. The porch's four panels are lit by night with the rest.
- **The cove house** is a small blue clapboard bungalow with a woodstove's stovepipe and a railed
  deck across its front, over the cove; steps go down at its east end. Its deck boards are told apart
  by tone, as the wharf deck's are.
- **The brook house** and **the wharf house** have lots 7 m wide and 10 m and 8 m deep, which faced
  west and east in the plan. Square to the grid, each shows its gable end to the south, with its
  door there; their rows are now 7 x 10 and 7 x 8, dir 4. The brook house's drive comes up its west
  side; the wharf house's front faces the yard's north edge, 4.5 m off.
- **The marsh cottage** is red ochre shingles with white trim, its back to the road and its front to
  the marsh, one small dormer over the door.
- **The wharf house** is boarded up today, as the ground plan has it (the answer of 12-05, round 3):
  weathered grey planks nailed across every window, proud of the frames, with dark glass in the gaps
  between them; the door is shut and its lamp dark. It has no night picture and its sidecar lists no
  lamp. The lived-in picture is the package's stage 2, the crew's bunkhouse:
  `RptRoad_wharfHouse_bunkhouse` with its night picture and its own sidecar, the same size and pivot,
  so the game swaps it in at that stage. Today's sidecar names it under `stages.later`; its sidecar
  names today's under `stage.today`.
- **Kitchens and bathrooms** are on the backs and sides, which the camera does not see, so they are
  listed (each sidecar's `residence.interior.rooms`), not drawn. The bathroom's plumbing vent shows
  through each roof.
- **Shingles and clapboard.** A shingle is one whole tone (a few a step lighter), its course's butt
  shadow two pixels; clapboard is a two-pixel lap shadow every quarter metre. No joint lines.
- **Windows** are single panes like the harbour's, lit in three warm steps. No name boards: the
  houses' names are not decided. Each door has a lamp in the sidecar for the game to light.

## Group E: the point

The point house, the day beacon and the rims of the ledge pools (`rptPoint.js`), in
`Assets/_Project/Art/Sprites/RicePoint/Point/`.

| sprite | row | size m (e x n x high) | sprite px | pivot px | foot, walk | sort | night |
|---|---|---|---|---|---|---|---|
| RptPoint_pointHouse | structure.rpt_point_house | 10 x 8 x 7.5 | 342 x 295 | 171, 193 | foot [-5, 5, -4, 4]; door (0, -4); 1 lamp | south edge -4 m | glass, 5 windows |
| RptPoint_dayMark | aid.rpt_point_day_mark | 1.5 x 1.55 x 4.96 | 50 x 135 | 25, 127 | foot [-0.35, 0.35, -0.35, 0.35] | south edge -0.35 m | none |
| RptPoint_poolRim_1 | prop.rpt_pool_rim_1 | 6.16 x 3.78 x flat | 198 x 80 | 99, 38 | none (stepped over), ground layer | south edge -2.01 m | none |
| RptPoint_poolRim_2 | prop.rpt_pool_rim_2 | 5.1 x 3.73 x flat | 165 x 78 | 82, 41 | none (stepped over), ground layer | south edge -1.79 m | none |
| RptPoint_poolRim_3 | prop.rpt_pool_rim_3 | 5.18 x 5.04 x flat | 167 x 105 | 87, 55 | none (stepped over), ground layer | south edge -2.39 m | none |
| RptPoint_poolRim_4 | prop.rpt_pool_rim_4 | 4.95 x 4.1 x flat | 159 x 86 | 79, 42 | none (stepped over), ground layer | south edge -2.13 m | none |
| RptPoint_poolRim_5 | prop.rpt_pool_rim_5 | 4.29 x 3.63 x flat | 140 x 77 | 64, 40 | none (stepped over), ground layer | south edge -1.75 m | none |

- **The point house** is a storey-and-a-half on the bank top, white clapboard with red trim, a steep
  gable roof, and a centre gable over a bay 0.4 m proud of the front: the door in the bay, a bedroom
  window in its gable, two windows either side, a chimney at the ridge's east end. It is the home for
  sale (`home.rice_point_point_house`) and stands empty until it is bought, so its sidecar says the
  night picture is for once someone lives there. Its kitchen and bathroom are on the back and side.
- **The day beacon** is a port-hand mark: a green square board, 1.2 m, with a white border, on a
  creosoted post on a concrete footing, braced behind, on the bank top at the point's tip
  (-179, -81). Entering by the gut, the point lies to port (red right returning, as the Nine Mile
  Creek breakwater lights have it). No light and no number board.
- **The pool rims.** The five pools are already in the ground (`plan.json`, `water.pools`): still
  water the ground's own texture draws. Each rim sprite is drawn to its pool's outline, which its row
  carries (`pool`, `outline`): rockweed in clumps round the water's edge, darker where it is wet and
  hanging a little over the water, thicker on the seaward side; pale barnacle patches on the higher
  rock behind. Nothing else is drawn inside the outline. Each row stands at its pool's rim height
  (its record's `Z`, not the ground at its middle, which is the pool's bed) and is shown only while the
  tide is below the rim (`WhenTide`). They are stepped over and lie on the ground layer.

## Look rules the bake holds

- One view: every building shows its roof and one front, the south one, square to the grid like the
  Nine Mile Creek buildings. Its door and its word board are on that front. Two buildings are turned to
  follow the wharf (the director's change of 12-23): the gear store and the ice house, 27.9 degrees, their front to the southwest and
  their east wall seen too. Every other stands square; the wharf deck, the crib faces and the fender run follow its 28 degree face, as
  tiles (above).
- No keyline. A silhouette edge is the fill beside it one step darker (`EDGE_STEP`, only where the form
  is at least three pixels thick), as the Nine Mile Creek bakes. ADR 0031.
- One texel size: 32 px a metre, point filter, no compression, no half-transparent pixel, shown at
  scale 1. The fixed 40 degree camera, facing 4.
- Flat stepped tones from the kit's ramps, no dither, no gradient, and no dots: every patch of one colour
  is at least four pixels (`MIN_SHAPE`), and a tone patch under 24 pixels (`MIN_TONE`) lying inside one
  part is merged into that part's tone. The check fails any patch under four pixels outside a sign.
- No pinholes or slits: where two faces fail to meet, a pixel or a one-pixel line of nothing would let
  the ground show through. Before the edge step, any such gap inside a drawing (under four pixels, or one
  pixel wide all along) takes the colour of the drawn pixels round it. Real openings, such as a truss
  bay or the lifebuoy's middle, are wider and stay open. The dot pass never clears a patch that touches
  drawn pixels. The check fails any gap left.
- Sign letters are one art pixel per pixel (the shared 5 x 7 font on a 6 pixel pitch), drawn as flat
  runs snapped to the pixel grid, with no border on the board. A word that does not fit gets a wider
  board, never smaller or bigger pixels.
- Windows are single panes with no cross frame. By night each pane shows three warm steps: the blind's
  shadow across its head, the room, the lamp-lit middle.
- The night overlay is the window glass and nothing else, the same size and pivot as the day picture.
  The gooseneck lamps over each board are not painted lit: each lamp is in the sidecar's light list
  (place, kind, colour, reach, `castsShadows: true`) for the game to light.
- Lamps carry a kind and its colour (the ruling of 12-05, rounds 5 and 6), and each building its era
  (round 7: `"era"` in the sidecar, beside its sign and lamp data). Every Rice Point building is
  rustic, the old wharf's sheds and the older houses (the cove house, a 1960s bungalow, is `mid`),
  so every lamp on a building is incandescent (`#ffd9a0`, warm): the gooseneck lamps over the five boards, the
  office's door lamp, and every house's door lamp. Sodium is only for a lamp on a pole: the four
  `wharfLamp`s (`onPole` in their sidecars). No Rice Point sign is lit: the boards are painted and lit from outside, so there is
  no glow picture and no sign glow data. There are no string lights.

## What this bake does not do

- It places nothing. Every record stays `Placed: 0`, and no scene file is touched.
- The rows that name existing pieces (the standpipe, gulls, vehicles) and the trawler are other kits' pictures: the manifest lists them under
  `notBakedHere` with where each is.
- One sort line per sprite, the foot of the south front (the two turned buildings need more: `southBoundary` in their sidecars): the rest are square to the grid,
  so it holds along the whole front. The tiles sort by layer (deck, face), not by a line. The derrick's legs run back from its mast, so the mast foot is its south edge.
- No interiors. None of these is a residence.

## Why some things are drawn the way they are

- The dot pass is in this bake, not in the shared lighting file. The dots come from the shared pass
  (`nmc-set-pieces-kit/lib/coastalPass.js` reads its sun shadow and its sky visibility pixel by pixel) and
  from the edge step. Fixing them there would change every sheet that file feeds in other kits, so it is
  left as an open question in the pull request.
- The sign letters are flat runs, not the shared `letters()` boxes: those boxes put their edges on pixel
  centres and show a top face, so every stroke came out two pixels wide and a row too tall.
- The trim board under an east eave is left off: so close under the roof it printed a row of dark specks
  on the roof through the sun's shadow map.
- The ice chute is covered and held by a knee brace from below, not an open trough on a wire: the
  trough's floor and the wire's shadow both came out as ragged patches. It reaches 6.5 m from the ice
  house's east wall, so it still ends over the hold of a boat at the face now that the house is turned with the wharf.
- The derrick's two stiff legs run to the north-west and the north-east, not west and north: from this
  camera a leg straight north hides behind the mast.
- The deck planks are told apart by tone, with no seam lines. A seam thin enough to read as a gap came
  out one pixel on the head and three on the approach, because the two decks run at right angles to
  each other on screen; tone needs no line at all. Every other plank is the mid tone and the planks
  between are a step lighter or darker by length, so two planks side by side never share a tone.
- The log seams on a face are 0.09 m, two pixels high whichever way the face runs: the face is vertical,
  so its seams' height on screen does not depend on its turn.
