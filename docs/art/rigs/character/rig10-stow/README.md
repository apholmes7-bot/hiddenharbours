# Rig 10.3 add-on: the stow after the catch

Eight one-shot clips for the player figure (and every rig 10.3 build) that follow `land` and hand back to `hold`, and
five more, `land_N`, `land_NE`, `land_E`, `land_W` and `land_NW`, that replace `land` at the facings where its last
frame hides part of the fish, and eight `carryStow_<F>` that do the same stow from where main's show-catch beat leaves
him (`walkCarry` frame 0).
He turns from showing the fish and puts it in his bucket **on the side of his body that faces the camera**, so the fish
stays in sight the whole way down. As shipped, `land` hands straight to `hold`, whose first frame puts the free left hand
back on the rod butt: the hand and the fish go from the front-left of his chest to the front of his hips in one step,
past the body, and behind it whenever the camera is on his right or at his back.

| | |
|---|---|
| File | `Art/characterIsoRig10.stow.js` (adds `CharacterIso10.STOW`, version 1.3.0) |
| Rig | rig 10.3, `docs/art/rigs/character/rig10/` — **not modified** |
| Clips | `landStow_N`, `landStow_NE`, `landStow_E`, `landStow_SE`, `landStow_S`, `landStow_SW`, `landStow_W`, `landStow_NW`; `land_N`, `land_NE`, `land_E`, `land_W`, `land_NW`; and `carryStow_N`, `carryStow_NE`, `carryStow_E`, `carryStow_SE`, `carryStow_S`, `carryStow_SW`, `carryStow_W`, `carryStow_NW` |
| Timing | `land`'s: 12 frames × 100 ms, played once |
| Joints | rig 10.3's 28 bones, unchanged |
| Mount | `rod` (the rod stays in the right hand; the rig does not draw it, the tool track does) |
| Ends | `landStow_F`: frame 0 = frame 11 of the clip before it (`land_<F>` at N, NE, E, W, NW; `land` elsewhere) exactly. `carryStow_F`: frame 0 = `walkCarry` frame 0 exactly. Both: frame 11 = `hold` frame 0 exactly |
| Fish | left hand (`tool_L`, `pins.handL`) on frames 0–6; in the bucket from frame 7 |
| Bucket | `bucketRig.js` tier 1, the steel bucket (rB 0.115 m, rT 0.150 m, h 0.28 m), on the ground at `pins.stow.bucket.base` |
| Sidecar | `gameplay/characterIsoRig10.fisher.landStow.gameplay.json` |
| Preview | `docs/art/rigs/previews/characterIsoRig10.landStow.contact.png`; `docs/art/rigs/previews/characterIsoRig10.landShow.contact.png`; `docs/art/rigs/previews/characterIsoRig10.carryStow.contact.png` |
| Checker | `tools/check.cjs` (node, no other dependency) |

## Which clip, when

The suffix is the facing the clip is made for, in rig 10.3's order (dir 0 = N, facing +y, then 45° steps clockwise).
When the fisher stands at facing F:

| Facing | Play |
|---|---|
| N, NE, E, W, NW | `reel` → `land_F` → `landStow_F` → `hold` |
| SE, S, SW | `reel` → `land` → `landStow_F` → `hold` |
| any, with main's show-catch beat on | the beat (`walkCarry` out, `showCatch`, `walkCarry` back), then `carryStow_F` at its stow in place of `stowCatch`, then `hold` |

With the beat on, F is the facing he stands at once he is back round; `STOW.carryFor(F)` and the sidecar's
`facings[].beat.clip` name the clip. Play it whole, once, at its own timing (12 frames × 100 ms: the beat's
`StowSeconds` 1.2 and `StowScrub01` 1). `landStow_F` stays for a landing with the beat off.

`STOW.landFor(F)` names the clip before the stow; the sidecar gives it as `facings[].before`. Each clip renders at any dir, but
only at its own facing is the bucket on the camera's side; that is where every gate below is measured.

## land_N, land_NE, land_E, land_W, land_NW (the owner's rulings of 12-05)

At N, NE and NW the last frame of `land` holds the fish in front of his chest with his back to the camera, and at E and W
side-on with a few of its pixels behind him, so part of it is hidden before the stow starts. These five clips are `land`
itself (its own pose function, called) through frame 8, skinned identically; over frames 9–11 the left hand takes the
fish out to the camera's side (to his left at N, NE, W and NW, forward and a little to his right at E), the trunk
twists toward it (pelvis, spine and chest share the twist), the head turns to it, and the feet do not move. Same 12
frames × 100 ms, mount `rod`, same face (the smile on 9–11).

| Clip | Hand at frame 11 (bearing, radius, palm height) | Trunk twist | Path | Ease (share of the way at f8, f9, f10, f11) |
|---|---|---|---|---|
| `land_N` | −105°, 0.42 m, 1.00 | −30° | through −75°, 0.45 m | 0, 0.259, 0.741, 1 |
| `land_NE` | −118°, 0.44 m, 1.02 | −28° | through −80°, 0.42 m | 0, 0.22, 0.64, 1 |
| `land_E` | 18°, 0.42 m, 1.00 | 15° | straight | 0, 0.22, 0.64, 1 |
| `land_W` | −60°, 0.46 m, 1.00 | −20° | straight | 0, 0.22, 0.64, 1 |
| `land_NW` | −120°, 0.40 m, 0.98 | −25° | straight | 0, 0.22, 0.64, 1 |

The paths and eases are set so the fish goes round in sight and no frame moves a limb further than rig 10.3's travel
gate allows on any build (the boy's and the girl's gate, 0.358 m, is the tight one). Rig 10.3's own `land` is not
changed; it is still what plays at the other three facings (SE, S, SW).

## carryStow_N … carryStow_NW: the stow for main's show-catch beat (the owner's ruling of 12-05, round 15)

Main's show-catch beat (`ShowCatchBeat`) steps him round on `walkCarry`, shows the fish on `showCatch`, steps him back,
then plays a stow clip. With the player's beat data (`TurnSteps` 4 over `WalkStepsPerCycle` 2) the step back ends on
`walkCarry` frame 0, the fish at his side: not `land`'s last frame, where `landStow_F` starts. These eight clips are the
same camera-side stow from that pose. Frame 0 is `walkCarry` frame 0 exactly. Over frames 1–4 both feet step from its
stride into `hold`'s stance, in the turn's out windows, one foot off the ground at a time (each foot's angle changes only
while it is lifted). From there on they follow `landStow_F`'s path. Frame 11 is `hold` frame 0 exactly. At NE the swing-out
point is −134°, 0.50 m, palm 0.98 m (`TUNABLES.carry.facings`): from his side the stow's own point let 3% of the fish
pass behind him on frame 3. Main's `walkCarry`, `showCatch` and `stowCatch` are not changed.

| Clip | Length | Fish in the left hand | Leaves his hand | Fish in sight on frame 0 (`walkCarry` f0) | Worst move, the Fisher (gate 0.575 m) | Closest to its gate |
|---|---|---|---|---|---|---|
| `carryStow_N` | 12 × 100 ms | frames 0–6 | frame 7, into the bucket | 0.471 | 0.473 m (f3–4) | deckboss 0.526 of 0.613 m |
| `carryStow_NE` | 12 × 100 ms | frames 0–6 | frame 7, into the bucket | 0.118 | 0.502 m (f3–4) | deckboss 0.554 of 0.613 m |
| `carryStow_E` | 12 × 100 ms | frames 0–6 | frame 7, into the bucket | 0.353 | 0.432 m (f0–1) | skipper 0.483 of 0.512 m |
| `carryStow_SE` | 12 × 100 ms | frames 0–6 | frame 7, into the bucket | 1 | 0.404 m (f2–3) | skipper 0.429 of 0.512 m |
| `carryStow_S` | 12 × 100 ms | frames 0–6 | frame 7, into the bucket | 1 | 0.388 m (f3–4) | deckboss 0.436 of 0.613 m |
| `carryStow_SW` | 12 × 100 ms | frames 0–6 | frame 7, into the bucket | 1 | 0.403 m (f3–4) | deckboss 0.455 of 0.613 m |
| `carryStow_W` | 12 × 100 ms | frames 0–6 | frame 7, into the bucket | 1 | 0.419 m (f3–4) | deckboss 0.472 of 0.613 m |
| `carryStow_NW` | 12 × 100 ms | frames 0–6 | frame 7, into the bucket | 0.912 | 0.460 m (f3–4) | deckboss 0.513 of 0.613 m |

On frames 1–6 the whole fish is in sight at every facing (gated). Frame 0 is main's own pose, so it is reported, not
gated. Moves are measured as rig 10.3's travel check measures them, on all ten CAST10 builds, each against its own gate.

## Frame by frame

Every facing follows the same beats; where they differ is where the bucket is and how far he turns to it.

| Frame | What happens |
|---|---|
| 0 | the clip before's f11 exactly: rod up in the right hand, the fish held up in the left (at N, NE, E, W, NW already out on the camera's side), smiling. |
| 1 | The left hand starts swinging the fish out toward the camera's side; the trunk starts to twist; where he turns on his feet, the leading foot lifts. |
| 2 | The fish is out on the camera's side at chest height, clear of the body. |
| 3 | Turning toward the bucket; the other foot follows; knees and hips start to bend; the head follows the fish. |
| 4 | Over the bucket: the palm 0.24 m above the rim. |
| 5 | Lowering. |
| 6 | The palm 0.10 m over the rim: the fish hangs into the bucket mouth. Still held. |
| 7 | He lets go (`pins.stow.held` false from here; the fish is in the bucket). |
| 8 | The hand rises toward the rod butt; he starts to straighten and turn back, the foot that followed on the way out now leading. |
| 9 | Standing up, turning back; the smile ends after this frame. |
| 10 | Nearly in the `hold` stance; the left hand reaching the butt. |
| 11 | `hold` f0 exactly. |

Per facing (bearings in the figure's frame at frame 0, degrees clockwise from his forward; the camera's bearing is
180 − 45 × dir):

| Facing | Camera | Bucket | Turn on the feet | Trunk twist |
|---|---|---|---|---|
| N | 180 (behind) | −128 (behind-left) | −60 (left) | −40 |
| NE | 135 (behind-right) | −165 (behind) | −90 (left) | −45 |
| E | 90 (his right) | 48 (front-right) | none | +34 |
| SE | 45 (front-right) | 32 (front-right) | none | +22 |
| S | 0 (in front) | −12 (in front) | none | −10 |
| SW | −45 (front-left) | −48 (front-left) | none | −30 |
| W | −90 (his left) | −85 (left) | −30 (left) | −35 |
| NW | −135 (behind-left) | −118 (behind-left) | −50 (left) | −35 |

The turn is animated, never a spin: the cell's dir never changes. Where he turns on his feet, the foot on the turning
side lifts and steps first (frames 1–3), the other follows (2–4); on the way back the other foot leads (8–10, 9–11). A
foot is in contact (`pins.contact`) only while it is planted, and a planted foot does not move.

## Measured (node, the rig's own renderer at 32 px/m)

The share of the held fish's pixels not hidden by the body (the hand that holds it excepted), the Fisher, each clip at
its own facing, frames 0–6 (frame 0 is the clip before's f11):

| Facing | f0 | f1 | f2 | f3 | f4 | f5 | f6 |
|---|---|---|---|---|---|---|---|
| N | 1 (`land_N` f11) | 1 | 1 | 1 | 1 | 1 | 1 |
| NE | 1 (`land_NE` f11) | 1 | 1 | 1 | 1 | 1 | 1 |
| E | 1 (`land_E` f11) | 1 | 1 | 1 | 1 | 1 | 1 |
| SE | 1 | 1 | 1 | 1 | 1 | 1 | 1 |
| S | 1 | 1 | 1 | 1 | 1 | 1 | 1 |
| SW | 1 | 1 | 1 | 1 | 1 | 1 | 1 |
| W | 1 (`land_W` f11) | 1 | 1 | 1 | 1 | 1 | 1 |
| NW | 1 (`land_NW` f11) | 1 | 1 | 1 | 1 | 1 | 1 |

The five new clips at their own facings, frames 8–11, against `land` as shipped at the same facing:

| Clip | f8 | f9 | f10 | f11 | `land` f8–f11 |
|---|---|---|---|---|---|
| `land_N` | 0.235 | 0.676 | 1 | 1 | 0.235, 0.265, 0.441, 0.441 |
| `land_NE` | 0.706 | 0.618 | 1 | 1 | 0.706, 0.471, 0.294, 0.353 |
| `land_E` | 1 | 1 | 1 | 1 | 1, 1, 1, 0.941 |
| `land_W` | 0.912 | 1 | 1 | 1 | 0.912, 0.912, 0.971, 0.941 |
| `land_NW` | 0.500 | 0.618 | 1 | 1 | 0.500, 0.529, 0.500, 0.471 |

## Load order

`characterIsoRig10.js`, then `Art/characterIsoRig10.stow.js`, then `characterIsoRig10.poses.js`. The pose library is
private to the rig once it registers, so the add-on wraps `definePoses` and adds its twenty-one poses (and the stow's
post-solve pins) when the library registers. It refuses to load after the library. With it loaded, every one of rig 10.3's own
clips exports and renders exactly as without it (the checker compares all of rig 10.3's clips, 60 today, on every CAST10 build).

rig 10.3's own `characterIsoRig10.checks.js` keeps a frozen copy of its clip table (`ANIMS_SHIPPED`), so its `timing`
check fails whenever extra clips are loaded; run it on rig 10.3 alone, as its README says. The checker here runs all of
rig 10.3's checks with the add-on loaded (its travel gate included, on all twenty-one clips) and requires every gated one
but `timing` to pass, and checks rig 10.3's own entries (42 today) itself.

## Check

```
node docs/art/rigs/character/rig10-stow/tools/check.cjs
```

Gates: `order`, `tables`, `untouched`, `ends`, `asLand`, `sight`, `sightCarry`, `attached`, `planted`, `reach`, `travel`,
`rigChecks`, `bucket`, `sidecar`, `sheet`, `sums` (each is described at the top of `tools/check.cjs`). `--quick` runs them on
the Fisher only; `--write` regenerates the sidecar, the contact sheets and `SHA256SUMS.txt`.

The stow sheet is one row per facing (`landStow_F` at dir F), one column per frame, 1 art pixel per png pixel; the
land sheet (`characterIsoRig10.landShow.contact.png`) is `land_N`, `land_NE`, `land_E`, `land_W`, `land_NW` at their own
dirs, frames 0–11, with the fish drawn from frame 8 on; the carry sheet (`characterIsoRig10.carryStow.contact.png`) is one
row per facing (`carryStow_F` at dir F). The held fish and the bucket are composited through the depth test the `sight`
gate uses; the rig itself draws neither. Both are the shared rigs' own sprites as the game draws them, in flat stepped
tones: the catch kit's mackerel (`fishIsoRig2.js`) and the tier-1 steel bucket at rest, empty (`bucketRig.js`). The
bucket's depth per pixel comes from a frustum of its size, so a hand at the mouth shows over the inside and behind the
near rim.

## For the engine (not done here)

- The skin bake loads the rig and its pose library only (`CharacterRigKit.PosesPath`). To bake these clips it must load
  this file between the two; the add-on's sha256 is in the sidecar (`derivedFromRigSha256`) beside the two rig files'.
- At N, NE, E, W and NW play `land_<facing>` in place of `land`; then, at every facing, `landStow_<facing>` once, then `hold`
  (`facings[].before` in the sidecar).
- With main's show-catch beat on: at its stow, play `carryStow_<facing>` (the facing he stands at once back round;
  `facings[].beat.clip` in the sidecar) in place of `stowCatch`, whole and once (`StowSeconds` 1.2, `StowScrub01` 1), then
  `hold`. The fish leaves his hand into the bucket at frame 7 (`facings[].beat.letGo`), not held to the end of the landing.
- Draw the landed fish at the left hand (`tool_L`) while `pins.stow.held`, and keep it there for the whole clip:
  `LandedCatchHold` moves the fish to the nearer hand when the left is behind the body, but this clip keeps the left hand
  on the camera's side from frame 1, and a swap would put the fish on the rod hand. From the let-go frame, show it in
  the bucket (or not at all): never in the air.
- Place the steel bucket at `pins.stow.bucket.base` (figure frame, metres) for the clip.
- A bag instead of the bucket is not part of this delivery: there is no bag rig to take a position from.
- Two-hand catches (a cod cradled in both arms) are not covered: the clip moves one hand.
