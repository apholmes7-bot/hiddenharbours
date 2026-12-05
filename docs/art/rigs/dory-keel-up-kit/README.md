# The dory, keel-up — a yard prop for the Whelps cottage

The player's own Banks dory turned bottom-up on two timber cribs on the grass by the Whelps cottage
(`keyscene.stp_whelps_lookout`), part way through a repair: a few planks new and pale against her oiled old wood.

| | |
|---|---|
| Id | `prop.stp_whelps_dory_keel_up` (def type `SetPieceDef`, layer `raised`, walk `behind`, mount `ground`) |
| Rig | `doryKeelUpRig.js`, global `DoryKeelUpIso`, version 1.1.0 |
| Needs | `docs/art/rigs/doryIsoRig.js` (`DoryIso`) loaded first, unmodified |
| Directions | 8, the dory's turntable: counter-clockwise (bake with ccw = TRUE, as the dory) |
| Cell | 162 × 114, pivot (81, 63) = amidships, centreline, on the grass; one cell for all eight |
| Scale | 32 px = 1 m, 40° elevation, drawn at 1× |
| Sidecar | `gameplay/prop.stp_whelps_dory_keel_up.gameplay.json` |
| Preview | `docs/art/rigs/previews/doryKeelUp.contact.png` (dirs 0–7, left to right) |
| Checker | `tools/check.cjs` (node, no other dependency) |

## She is the same boat

Nothing of the hull is redrawn. The rig reads `DoryIso.faceList()` (her oars build, her default `pine-tar` scheme or the
one `opts.scheme` names), turns every face half a turn about her fore-and-aft axis and sets her down. Her length, beam,
sheer, strakes, frames and rail are the dory rig's own numbers; if the dory changes, this prop changes with her, and the
sidecar's `sourceRigSha256` turns that into a visible mismatch.

The loose gear does not ride a boat turned over, so it comes off: the painter and its coil, the bailer, and the four
thole pins. Everything fixed stays (thwarts, knees, frames, boards, chocks, ring bolts, stem head).

## How she lies

Two cribs, each a pair of short sleepers on the grass and one baulk across them (baulk 1.95 × 0.22 × 0.26 m; sleepers
0.56 × 0.20 × 0.22 m), at y −0.62 m and +0.80 m along her length, both clear of her two thole stations so the rail and
not a chock lies on each baulk. Each crib is turned a few degrees off square (3.5° and −2.5°), as cribs set by hand are.

Where she lies is solved, not placed: the pitch that puts the lowest point of her rail over each baulk at the baulk's
top (bisection), then the lift.

| | |
|---|---|
| Pitch | 1.60° (bow up) |
| Crib top | 0.48 m |
| Rail on each crib | 0.4800 m (both) |
| Lowest point of the hull | 0.078 m above the grass (her stem head; the gate is 0.02 m) |
| Height over all | 0.987 m (her keel) |
| Footprint (collider) | 1.96 × 4.51 m, the convex hull of her rail and the two baulks |

## The repair

Three new planks, named in the dory's own frame in `TUNABLES.fresh` and painted in the `fresh` ramp (new pine, unoiled,
about two steps paler than her wood):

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
- No dark outline: ringless by default (`KEYLINE_DEFAULT = false`); `render(dir, {outline: true})` draws her `KEY` ring
  as the A/B arm only. The depth-edge darkening (the farther side of a depth step over 0.30 m) is **one tone step**
  (`TUNABLES.edge.steps`), and nothing on the prop is near-black: no face tone and no edge step falls under luminance
  40 (`TUNABLES.minLum`); the dory's darkest iron and inside-of-hull steps are lifted to the first step of their ramp
  over it.
- No single pixels as texture (the owner's rulings of 12-05): after the faces, the edge pass and the tufts, a pixel with
  no 8-neighbour of its own colour takes the colour most of its neighbours carry, and a painted speck with no painted
  neighbour at all is cleared (`TUNABLES.despeckle`). Before this pass her thin rail and strakes left 12–66 lone pixels
  per direction; after it, none.
- The shade under her (grass in her own shadow, inside her rail's footprint, a fixed step of the grass ramp) and the
  tufts round the crib feet, her ends and her rail are sprite-only dressing. Each tuft is one flat clump of one tone, at
  least 2 × 2 art pixels (`TUNABLES.grass.clump_px`), drawn whole or not at all, placed from a fixed seed by an integer
  hash (the same every bake). `opts.ground === false` leaves both out.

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
paintFaces(faces, dir, opts, cell, tuftsOn) (`opts.despeckle === false` skips the clean-up, for the checker), toRGBA(out), project(p, dir, opts), facings(), anchors(dir, opts),
footprint(), gameplay(), tufts(), cell`.

`F`, `MATS`, `GAIN`, `BIAS` and `LN` are the five the mesh extractor reads (`RigMeshSymbols.Required`). `F` is the posed
faces in prop-local metres (z up from the grass), each `{v, mat, b, db, part, plank?}`; `MATS` entries are
`{ramp, off, dith}` (and `idx` on `shade`, a pinned step).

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
| lone | no pixel without an 8-neighbour of its own colour, with and without the ground dressing |
| repair | each new plank shows in at least one dir; every dir shows new wood |
| stable | two renders of every dir are byte-identical |
| cell | one cell for all eight dirs, nothing on its edge |
| sidecar | the sidecar is what `gameplay()` prints, both hashes included |
| sheet | the contact sheet is what the rig draws now |
| sums | `SHA256SUMS.txt` lists the kit's files as they are |

`--write` regenerates the sidecar, the sheet and `SHA256SUMS.txt`.

## For the editor (not done here)

- Register the rig: a `RigCatalog` entry for `dory-keel-up-kit/doryKeelUpRig.js`, global `DoryKeelUpIso`,
  `AzimuthConvention.CounterClockwise`, with the dory (`doryIsoRig.js`, today loaded through `HullMeshFleet`) as its
  prerequisite so it loads first.
- Bake the eight dirs through the mesh path (`F`, `MATS`, `GAIN`, `BIAS`, `LN`) at ccw = TRUE, or the sprite path from
  `render(dir)`; the ground dressing is sprite-only (`opts.ground === false` for the mesh).
- Make the `SetPieceDef` asset with the id above, one entity in its own file, and place it in the Whelps cottage yard
  from the sidecar's footprint (walk-blocking polygon, `layer raised`, `walk behind`).
