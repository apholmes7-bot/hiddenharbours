# Rig 10.3 add-on: the stow after the catch

Eight one-shot clips for the player figure (and every rig 10.3 build) that follow `land` and hand back to `hold`.
He turns from showing the fish and puts it in his bucket **on the side of his body that faces the camera**, so the fish
stays in sight the whole way down. As shipped, `land` hands straight to `hold`, whose first frame puts the free left hand
back on the rod butt: the hand and the fish go from the front-left of his chest to the front of his hips in one step,
past the body, and behind it whenever the camera is on his right or at his back.

| | |
|---|---|
| File | `Art/characterIsoRig10.stow.js` (adds `CharacterIso10.STOW`) |
| Rig | rig 10.3, `docs/art/rigs/character/rig10/` — **not modified** |
| Clips | `landStow_N`, `landStow_NE`, `landStow_E`, `landStow_SE`, `landStow_S`, `landStow_SW`, `landStow_W`, `landStow_NW` |
| Timing | `land`'s: 12 frames × 100 ms, played once |
| Joints | rig 10.3's 28 bones, unchanged |
| Mount | `rod` (the rod stays in the right hand; the rig does not draw it, the tool track does) |
| Ends | frame 0 = `land` frame 11 exactly; frame 11 = `hold` frame 0 exactly |
| Fish | left hand (`tool_L`, `pins.handL`) on frames 0–6; in the bucket from frame 7 |
| Bucket | `bucketRig.js` tier 1, the steel bucket (rB 0.115 m, rT 0.150 m, h 0.28 m), on the ground at `pins.stow.bucket.base` |
| Sidecar | `gameplay/characterIsoRig10.fisher.landStow.gameplay.json` |
| Preview | `docs/art/rigs/previews/characterIsoRig10.landStow.contact.png` |
| Checker | `tools/check.cjs` (node, no other dependency) |

## Which clip, when

The suffix is the facing the clip is made for, in rig 10.3's order (dir 0 = N, facing +y, then 45° steps clockwise).
When the fisher stands at facing F, play `landStow_F` after `land` and before `hold`. Each clip renders at any dir, but
only at its own facing is the bucket on the camera's side; that is where every gate below is measured.

## Frame by frame

Every facing follows the same beats; where they differ is where the bucket is and how far he turns to it.

| Frame | What happens |
|---|---|
| 0 | `land` f11 exactly: rod up in the right hand, the fish held up in the left, smiling. |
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
its own facing, frames 0–6 (frame 0 is `land` f11, as shipped):

| Facing | f0 (land f11) | f1 | f2 | f3 | f4 | f5 | f6 |
|---|---|---|---|---|---|---|---|
| N | 0.441 | 1 | 1 | 1 | 1 | 1 | 1 |
| NE | 0.353 | 1 | 1 | 1 | 1 | 1 | 1 |
| E | 0.941 | 1 | 1 | 1 | 1 | 1 | 1 |
| SE | 1 | 1 | 1 | 1 | 1 | 1 | 1 |
| S | 1 | 1 | 1 | 1 | 1 | 1 | 1 |
| SW | 1 | 1 | 1 | 1 | 1 | 1 | 1 |
| W | 0.941 | 1 | 1 | 1 | 1 | 1 | 1 |
| NW | 0.471 | 1 | 1 | 1 | 1 | 1 | 1 |

Frame 0 belongs to `land`: at N, NE and NW its last frame already holds the fish in front of his chest with his back to
the camera. This add-on does not change `land`.

## Load order

`characterIsoRig10.js`, then `Art/characterIsoRig10.stow.js`, then `characterIsoRig10.poses.js`. The pose library is
private to the rig once it registers, so the add-on wraps `definePoses` and adds its eight poses (and their post-solve
pins) when the library registers. It refuses to load after the library. With it loaded, every one of rig 10.3's own
clips exports and renders exactly as without it (the checker compares all 56 clips on every CAST10 build).

rig 10.3's own `characterIsoRig10.checks.js` keeps a frozen copy of its clip table (`ANIMS_SHIPPED`), so its `timing`
check fails whenever extra clips are loaded; run it on rig 10.3 alone, as its README says. The checker here runs all of
rig 10.3's checks with the add-on loaded and requires every gated one but `timing` to pass, and checks the 38 shipped
entries itself.

## Check

```
node docs/art/rigs/character/rig10-stow/tools/check.cjs
```

Gates: `order`, `tables`, `untouched`, `ends`, `sight`, `attached`, `planted`, `reach`, `rigChecks`, `bucket`, `sidecar`,
`sheet`, `sums` (each is described at the top of `tools/check.cjs`). `--quick` runs them on the Fisher only; `--write`
regenerates the sidecar, the contact sheet and `SHA256SUMS.txt`.

The contact sheet is one row per facing (`landStow_F` at dir F), one column per frame, 1 art pixel per png pixel. The
held fish (the catch kit's mackerel sprite) and the bucket (a flat-banded frustum of the tier-1 size, drawn by the
checker for the sheet only) are composited through the depth test the `sight` gate uses. The rig itself draws neither.

## For the engine (not done here)

- The skin bake loads the rig and its pose library only (`CharacterRigKit.PosesPath`). To bake these clips it must load
  this file between the two; the add-on's sha256 is in the sidecar (`derivedFromRigSha256`) beside the two rig files'.
- Play `landStow_<facing>` once between `land` and `hold`.
- Draw the landed fish at the left hand (`tool_L`) while `pins.stow.held`, and keep it there for the whole clip:
  `LandedCatchHold` moves the fish to the nearer hand when the left is behind the body, but this clip keeps the left hand
  on the camera's side from frame 1, and a swap would put the fish on the rod hand. From the let-go frame, show it in
  the bucket (or not at all): never in the air.
- Place the steel bucket at `pins.stow.bucket.base` (figure frame, metres) for the clip.
- A bag instead of the bucket is not part of this delivery: there is no bag rig to take a position from.
- Two-hand catches (a cod cradled in both arms) are not covered: the clip moves one hand.
