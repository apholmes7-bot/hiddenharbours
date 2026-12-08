# The dory, keel-up — a yard prop for the Whelps cottage

The player's own Banks dory turned bottom-up on two timber cribs on the grass by the Whelps cottage
(`keyscene.stp_whelps_lookout`), part way through a repair: a few planks new and pale against her sun-bleached old wood.

Version 1.2.0 is a redraw so that she reads as a boat at game size. Baked at 1×, 1.1.0 read as a log or a rock: her
mid-browns sat at the value of the noon grass and only the pale repair planks read. The changes are listed under
[What 1.2.0 changed](#what-120-changed).

| | |
|---|---|
| Id | `prop.stp_whelps_dory_keel_up` (def type `SetPieceDef`, layer `raised`, walk `behind`, mount `ground`) |
| Rig | `doryKeelUpRig.js`, global `DoryKeelUpIso`, version 1.2.0 |
| Needs | `docs/art/rigs/doryIsoRig.js` (`DoryIso`) loaded first, unmodified |
| Directions | 8, the dory's turntable: counter-clockwise (bake with ccw = TRUE, as the dory) |
| Cell | 160 × 126, pivot (80, 75) = amidships, centreline, on the grass; one cell for all eight |
| Views to bake | dir 2 (broadside, bow W) and dir 3 (three-quarter, bow SW toward the camera); **use dir 3** (`VIEWS`) |
| Scale | 32 px = 1 m, 40° elevation, drawn at 1× |
| Sidecar | `gameplay/prop.stp_whelps_dory_keel_up.gameplay.json` |
| Preview | `docs/art/rigs/previews/doryKeelUp.contact.png` (dirs 0–7, left to right); `doryKeelUp.views.png` and `doryKeelUp.views4x.png` (the two views on mid-green, 1× and 4×) |
| Checker | `tools/check.cjs` (node, no other dependency) |

## What 1.2.0 changed

1. **Hull against grass.** Her planking takes `WEATHERED`, sun-bleached and two steps paler and greyer than the
   dory's pine-tar wood, in flat tones. Her two main planking tones sit 52 luminance over the views' mid-green
   (lum 107). In 1.1.0 her main mid-brown (`#8a6a48`, lum 110) was within 3 of it.
2. **Say "boat".**
   - A keel batten runs along her top, with a skeg at the stern, deepest at the transom and running out over 0.9 m.
   - An outer stem rakes down her bow.
   - These three are in `WEATHERED_TRIM` (oiled oak gone dark) so the line reads on her pale bottom.
   - Her two plank seams a side are flat bands one strake-girth of 8.5 cm, two tones under the strake: at least 2 px
     thick.
   - The turn of the bilge is one tone step: her bottom (her top now) loses the dory's underside step. Her planking
     takes its own softer light (`TUNABLES.planking`), so the bottom is one flat tone and the sides one step under it
     at both baked views.
   - Her gunwale is one dark edge: the band of the sheer strake next to the rail goes with the rail and rub strake.
3. **No painted shade.** Neither the render nor `F` carries the ground shade or the tufts by default; the game draws
   shadows. `render(dir, {ground: true})` still draws 1.1.0's dressing.
4. **Cribs.**
   - Box cribs of stacked timber, a touch taller (0.505 m).
   - Moved out toward her ends, under the high part of her sheer, at y −1.42 m and +1.12 m.
   - Each has four crossed courses: a fore-and-aft pair, then an athwartships pair, then fore-and-aft, then
     athwartships.
   - Every timber's outer face stands outboard of her rail, so each whole stack shows under the gunwale at both
     views. From the side a crib reads as bar, two blocks, bar, two blocks.
5. **A second view.** Dir 3, three-quarter with her bow toward the camera, is baked alongside the broadside. It reads
   more like a boat at 1× than the broadside, so it is the one to use (`VIEWS.use`): her keel ridge runs up to the skeg,
   the stem rakes at the camera, and both cribs stand clear. The broadside also reads now (keel line, skeg, stem,
   gunwale, a crib under each end) if the yard wants her along a wall.

The same rig file, the same export contract (one name added: `VIEWS`) and the same render call, so the bake script
that baked 1.1.0 re-bakes her unchanged.

## She is the same boat

Nothing of the hull is redrawn. The rig reads `DoryIso.faceList()` (her oars build, her default `pine-tar` scheme or the
one `opts.scheme` names), turns every face half a turn about her fore-and-aft axis and sets her down. Her length, beam,
sheer, strakes, frames and rail are the dory rig's own numbers; if the dory changes, this prop changes with her, and the
sidecar's `sourceRigSha256` turns that into a visible mismatch.

Three parts are the prop's own. The dory rig draws her afloat, where her bottom is never seen, so it has none of them:

- the keel batten and the skeg, built on her bottom's centreline as her own bottom faces give it (rocker and rake
  included);
- the outer stem, built on her own stem face.

The loose gear does not ride a boat turned over, so it comes off: the painter and its coil, the bailer, and the four
thole pins. Everything fixed stays (thwarts, knees, frames, boards, chocks, ring bolts, stem head).

Her inside planking (`inner`: the lining, its seam strips, the bilge floor, the transom's inner face) is left out. With
her open side to the grass it is never in sight. Its seam strips are biased forward for the upright boat, and turned
over they won the depth test through her outer skin by a few millimetres, which drew 1-px near-black lines along her
side.

## How she lies

Two box cribs (`TUNABLES.crib`), at y −1.42 m and +1.12 m along her length.

- Each crib is four courses of crossed timber, bottom up:
  - two fore-and-aft (0.62 × 0.15 × 0.125 m) at ±0.735 m;
  - two athwartships (1.62 × 0.15 × 0.125 m) at ±0.21 m;
  - two fore-and-aft again;
  - two athwartships (0.16 wide, 0.13 high) carrying her rail.
- Both stand clear of her two thole stations, so the rail and not a chock lies on each top course.
- Each crib is turned a few degrees off square (3.5° and −2.5°), as cribs set by hand are.

Where she lies is solved, not placed: the pitch that puts the lowest point of her rail over each crib's top course at
its top (bisection), then the lift.

| | |
|---|---|
| Pitch | 0.62° (bow up) |
| Crib top | 0.505 m |
| Rail on each crib | 0.5050 m (both) |
| Lowest point of the hull | 0.165 m above the grass (her stem head; the gate is 0.02 m) |
| Height over all | 1.284 m (the heel of her skeg) |
| Footprint (collider) | 1.65 × 4.51 m, the convex hull of her rail and every crib timber |

## The repair

Three new planks, named in the dory's own frame in `TUNABLES.fresh` and painted in the `fresh` ramp (new pine, unoiled,
warmer and a little paler than her weathered wood):

1. a new garboard, starboard, from y −0.30 to +1.00 m (scarfed in amidships);
2. a new length of broad strake, port, aft, from y −1.55 to −0.55 m;
3. a new bottom plank just starboard of the centreline, half-breadths 0.06–0.27 m, from y −0.80 to +0.70 m.

Strakes are found by shared corners with her bottom and her sheer strake (not by corner order: the dory winds one side
the other way round); the bottom plank is cut out of her bottom faces exactly, so its edges are straight. Each plank shows
in at least three directions (the checker counts its pixels per direction), and every direction shows new wood.

## The look

- One pixel size: drawn at 1×, 32 px = 1 m, never scaled.
- Flat stepped tones, no dither: every material paints at `dith 0`, a clean band edge at the half step, including the
  dory's own wood and rope, which her own sheet dithers.
- Weathered, in her own scheme:
  - her planking takes `WEATHERED` with its own light (`TUNABLES.planking`: gain 0.75, bias 3.15);
  - her rail, rub strake, stem, keel batten, skeg and the oak chocks on her rail take `WEATHERED_TRIM`;
  - `opts.scheme` paints her in any of the dory's schemes, unweathered, as the A/B arm.
- Set tones are material steps: the seams, the gunwale band, the keel, the skeg and the stem take their tone as a
  material offset (`off`), not a face bias. So the dory's two-sided rule never lifts them (that rule lights a face
  from behind when it has a bias of −1 or under and is turned from the light).
- No dark outline: ringless by default (`KEYLINE_DEFAULT = false`); `render(dir, {outline: true})` draws her `KEY` ring
  as the A/B arm only. The depth-edge darkening (the farther side of a depth step over 0.30 m) is **one tone step**
  (`TUNABLES.edge.steps`), and nothing on the prop is near-black: no face tone and no edge step falls under luminance
  40 (`TUNABLES.minLum`); the dory's darkest iron and inside-of-hull steps are lifted to the first step of their ramp
  over it.
- No single pixels as texture (the owner's rulings of 12-05): after the faces, the edge pass and the tufts, a pixel with
  no 8-neighbour of its own colour takes the colour most of its neighbours carry, and a painted speck with no painted
  neighbour at all is cleared (`TUNABLES.despeckle`). Before this pass her thin rail and strakes left 12–66 lone pixels
  per direction; after it, none.
- No checker cells and no holes (the same ruling, `cleanUp()`):
  - A one-pixel diagonal line, where two tone bands meet on a slant, steps on its sides instead of its corners. One
    pixel of the cell takes the line's colour.
  - One empty pixel inside her takes the colour round it.
  - 1.1.0's sheet had 40 checker cells; 1.2.0's has none (`tools/flat-tones/dots.cjs`: iso8 0, chk 0 on all three
    sheets).
- No painted ground by default; the game draws shadows. `render(dir, {ground: true})` draws 1.1.0's sprite-only
  dressing:
  - the shade under her, inside her rail's footprint;
  - flat tufts round the crib feet and her ends, each one clump of one tone, at least 2 × 2, placed from a fixed seed.

## Facings

The order is the dory's (`order` labels `N NE E SE S SW W NW` for dirs 0–7), and so is the turn: counter-clockwise.
Where her bow points on the ground at each dir, measured by projecting it (`facings()` in the rig, `facings` in the
sidecar):

| dir | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 |
|---|---|---|---|---|---|---|---|---|
| bow toward | N | NW | W | SW | S | SE | E | NE |

## Exports (append-only)

`VERSION, id, key, name, scene, W, H, PX, DIRS, pivot, defaultElev, order, CONVENTION, KEYLINE_DEFAULT, KEY, TUNABLES,
F, MATS, GAIN, BIAS, LN, RAMPS, matsFor(opts), faceList(opts), rest(), render(dir, opts), renderCell(dir, opts),
paintFaces(faces, dir, opts, cell, tuftsOn), toRGBA(out), project(p, dir, opts), facings(), anchors(dir, opts),
footprint(), gameplay(), tufts(), cell, VIEWS` (`VIEWS` new in 1.2.0).

`paintFaces` options:

- `opts.despeckle === false` skips the clean-up, for the checker.
- `opts.holes === false` keeps one-pixel holes, for the parity gate.

`F`, `MATS`, `GAIN`, `BIAS` and `LN` are the five the mesh extractor reads (`RigMeshSymbols.Required`).

- `F` is the posed faces in prop-local metres (z up from the grass), each `{v, mat, b, db, part, plank?}`.
  - `part` is one of `hull`, `fresh`, `gunwale`, `keel`, `stem`, `crib`.
  - `skin`, `seam`, `crib` and `course` are there for the checker.
  - By default `F` has no `shade` face.
- `MATS` entries are `{ramp, off, dith}`.
  - `paint` and `seam` also carry `gain` and `bias`: the planking's own light.
  - `shade` carries `idx`, a pinned step.
  - New in 1.2.0: `seam`, `freshSeam`, `gunwale`, `keel`, `stem`.

`RAMPS` adds `WEATHERED` and `WEATHERED_TRIM`.

## Check

```
node docs/art/rigs/dory-keel-up-kit/tools/check.cjs
```

| Gate | What it holds |
|---|---|
| parity | the prop's painter, fed the dory's own faces not turned over, in the dory's cell, covers exactly the pixels `DoryIso.render` covers at every dir (same camera, same raster) |
| rest | the rail meets both crib tops (within 1 mm) and no point of the hull is under 0.02 m |
| palette | every pixel is a step of one of the prop's ramps: nothing blended, no dither |
| ringless | no `KEY` pixel by default; `{outline: true}` draws the ring |
| edge | the depth-edge darkening takes exactly one ramp step (the edge pass alone against no edge pass), and no pixel is under luminance `minLum` |
| lone | no pixel without an 8-neighbour of its own colour, no 2 × 2 checker cell, no one-pixel hole; by default and with the opt-in ground dressing |
| boat | see [The boat gate](#the-boat-gate) |
| repair | each new plank shows in at least one dir; every dir shows new wood |
| stable | two renders of every dir are byte-identical |
| cell | one cell for all eight dirs, nothing on its edge |
| sidecar | the sidecar is what `gameplay()` prints, both hashes included |
| sheet | the contact sheet and the two views sheets are what the rig draws now |
| sums | `SHA256SUMS.txt` lists the kit's files as they are |

`--write` regenerates the sidecar, the sheets and `SHA256SUMS.txt`.

### The boat gate

It holds Round 20's asks at both baked views, on the views' mid-green (rgb 84, 118, 60):

- no painted ground: no shade face and no grass pixel;
- her two main planking tones at least 40 luminance over the green;
- the turn of the bilge exactly one ramp step: her bottom's main tone over her garboard's;
- each plank seam and the gunwale a band at least 2 px thick at 85% of its pixels or more (the rest are band ends);
- her keel batten, skeg and stem in sight;
- both cribs in sight with every course showing.

Its measured values are in the pull request.

## For the editor (not done here)

- Register the rig: a `RigCatalog` entry for `dory-keel-up-kit/doryKeelUpRig.js`, global `DoryKeelUpIso`,
  `AzimuthConvention.CounterClockwise`, with the dory (`doryIsoRig.js`, today loaded through `HullMeshFleet`) as its
  prerequisite so it loads first.
- Bake the two views (`VIEWS`: dir 2 and dir 3; place dir 3) through the sprite path with `render(dir)`, or through
  the mesh path (`F`, `MATS`, `GAIN`, `BIAS`, `LN`) at ccw = TRUE. The ground dressing is off by default, so neither
  path draws a painted shade; the game's own shadow seats her.
- Make the `SetPieceDef` asset with the id above, one entity in its own file, and place it in the Whelps cottage yard
  from the sidecar's footprint (walk-blocking polygon, `layer raised`, `walk behind`).
