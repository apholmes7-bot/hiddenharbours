# Closing up: carrying the street display in, for character rig 12

Five clips for the storekeeper (Marguerite, rig 12 body `packer`) bringing the street display in at closing: pick a small crate or
stand up off the ground with both hands, stand with it, step off, carry it in a walk loop, and set it down. They work on any grown
body. The same clips carry three pieces in turn: the potato crate, the bucket stand and the buoy rack. Each piece is made to one
generic two-hand **slot**, 0.50 m between its two end grips. This is an **add-on** to rig 12, in the same form as the tavern add-on
(`rig12-tavern-clips`):

- rig 12's skeleton, proportions, skins, shading and existing clips are untouched. The `untouched` gate compares every rig 12 clip
  export with and without the add-on, byte for byte, on every core body.
- the add-on adds five clip names to rig 12's tables and five poses to its pose library, and nothing else.

Nothing in the game reads this kit yet: there is no add-on entry, no Def and no re-bake, and the save format is untouched. The
game side comes later and is not in this kit (see "The game side, later").

**No game-engine build or test was run for this kit.** There is no Unity, GPU or C# toolchain where it was made. The checks below
are the kit's own and run in Node (`tools/check.cjs`).

## Why not rig 12's own two-hand carry

Rig 12 already has a two-hand carry (`twoHandLift`, `twoHandIdle`, `twoHandStart`, `twoHandWalk`, `twoHandSet`, mount `load`).
It grips the load's sides 0.170 m out from the chest, times the body's width. So the span changes with the body (0.24 to 0.39 m)
and is far under 0.5 m. With a 0.5 m crate in those clips the palms would be inside the crate, and no one prop would fit every body.
Those clips are already baked into the villagers, so they are not retuned. These clips reuse rig 12's carry for the body (its stand,
gait, first step, crouch and bend) and put the palms on a fixed slot instead.

## Files

| File | What it is |
|------|------------|
| `Art/characterIsoRig12.closing.js` | The add-on. Load order: `characterIsoRig12.js`, then this file, then `characterIsoRig12.poses.js`. Exports `CharacterIso12.CLOSING`. Every number is in its `TUNABLES`. It needs no other add-on. |
| `gameplay/characterIsoRig12.closing.clips.json` | The index: the slot (span, ahead, ground grips, up) and each body's slot as measured, how deep a piece may be per body, the clips (frames, ms, loop or one-shot, ends, the rig 12 clip each is made from) and the exclusions. |
| `gameplay/characterIsoRig12.<body>.closing.gameplay.json` | Per grown core body: every frame of every clip, with `pins.work` (the grips, middle, span, up, holding, rest grips, each palm's target and miss, contacts, phase), the solved palms and the feet on the ground. |
| `previews/characterIsoRig12.closing.<clip>.1x.png`, `.3x.png` | Per clip: the storekeeper (top eight rows) and the Fisher (bottom eight) at every facing, one column per frame, with a stand-in box in the hands. 1x is game scale. |
| `previews/characterIsoRig12.closing.packer.walk.bare.1x.png`, `.3x.png` | The storekeeper's carry walk at every facing, the figure alone as the bake makes it (no stand-in). |
| `previews/characterIsoRig12.closing.packer.sequence.gif` | The storekeeper picks it up, stands, steps off, walks two loops and sets it down, facing SE, at 3x, at each clip's own frame time. |
| `tools/check.cjs` | The checker (below). With `--write` it rewrites the sidecars, the sheets and `SHA256SUMS.txt`. |
| `SHA256SUMS.txt` | The kit's files. |

## The clips

| Clip | Frames | Kind | Starts on | Ends on | Made from (rig 12) |
|------|--------|------|-----------|---------|--------------------|
| `displayLift` | 16 x 80 ms | one-shot | `idle` f0 | `displayIdle` f0 | `twoHandLift`'s clock and crouch |
| `displayIdle` | 6 x 170 ms | loop | | | `twoHandIdle` (the stand, the chest back 2 deg for the weight) |
| `displayStart` | 5 x 90 ms | one-shot | `displayIdle` f0 | `displayCarryWalk` f0 | `twoHandStart` (its feet and root motion, `work.travel_m`) |
| `displayCarryWalk` | 8 x 110 ms | loop | | | `twoHandWalk`: the walk's own gait and rate, any of the eight facings |
| `displaySet` | 16 x 80 ms | one-shot | `displayIdle` f0 | `idle` f0 | `twoHandSet`'s clock and crouch |

Each clip has the same frames, ms and loop flag as the rig 12 clip it is made from (the add-on refuses to load if they drift).
Every clip is mount `load`: the piece rides between `work.gripL` and `work.gripR`, as with rig 12's carry. A turn between facings is
the game's eight-facing turn of the walk, as for every rig 12 walk. There is no spin in these clips.

## Where the hands sit: the slot the props are made to

All figures are in metres, in the figure frame: x to the carrier's right, y ahead, z up, and the origin is the cell pivot on the
ground under the figure. **The slot is fixed and does not scale with the body.**

- **Held:** the palms are on the piece's two **end grips**, **0.50 m apart** (x = -0.25 and +0.25 about the middle), level (same
  height) and square to the carrier (same y). At the stand (`displayIdle` f0) the grips' middle is at **x 0, 0.30 m ahead of the
  pivot, at the body's hip height** (its hip joints, rig 12's `D.hipZ`; Marguerite: **0.833 m**). The middle rides with the chest, so it
  bobs a little in the walk. The piece's up is `[0, 0, 1]`: it is carried level.
- **On the ground** (before the pick-up and after the set-down): the grips are at **x -0.25 and +0.25, 0.40 m ahead, 0.26 m up**
  (`restL`, `restR`). This is the same for every body, so the game can put the piece down at one fixed offset.
- **To make a piece:** put its two grips 0.50 m apart along its x, level, with its up along +z. Draw it with the grips on
  `work.gripL` and `work.gripR`. **How deep a piece may be** is limited by the carrier's thighs, which swing forward in the walk.
  The index gives the deepest piece, centred on the grips, that clears each body, by how far it hangs below the grips
  (`slot.perBody.<body>.maxDepth_m`). The table below gives the numbers.

| Body | Hold middle at the stand (x, y, z) | Grips held, left / right | Deepest piece hanging 0 / 0.05 / 0.10 / 0.15 m under the grips |
|------|------|------|------|
| fisher | (0, 0.3, 0.905) | (-0.25, 0.3, 0.905) / (0.25, 0.3, 0.905) | 0.35 / 0.35 / 0.21 / 0.21 m |
| skipper | (0, 0.3, 0.8149) | (-0.25, 0.3, 0.8149) / (0.25, 0.3, 0.8149) | 0.31 / 0.31 / 0.21 / 0.21 m |
| hand | (0, 0.3, 0.8646) | (-0.25, 0.3, 0.8646) / (0.25, 0.3, 0.8646) | 0.39 / 0.39 / 0.24 / 0.24 m |
| deckboss | (0, 0.3, 0.9612) | (-0.25, 0.3, 0.9612) / (0.25, 0.3, 0.9612) | 0.30 / 0.30 / 0.15 / 0.15 m |
| cutter | (0, 0.3, 0.7711) | (-0.25, 0.3, 0.7711) / (0.25, 0.3, 0.7711) | 0.40 / 0.40 / 0.27 / 0.27 m |
| packer (Marguerite) | (0, 0.3, 0.8328) | (-0.25, 0.3, 0.8328) / (0.25, 0.3, 0.8328) | 0.34 / 0.34 / 0.20 / 0.20 m |
| nan | (0, 0.3, 0.7712) | (-0.25, 0.3, 0.7712) / (0.25, 0.3, 0.7712) | 0.60 / 0.26 / 0.22 / 0.22 m |
| ginny | (0, 0.3, 0.8451) | (-0.25, 0.3, 0.8451) / (0.25, 0.3, 0.8451) | 0.38 / 0.38 / 0.23 / 0.23 m |

The hold height is each body's hip joints (rig 12's `D.hipZ`, the "hip z" the brief measured). It is the one slot figure that
changes with the body, because the piece is held where that body's hips are. Everything else is the same for all bodies.

## Bodies

Every grown core body: fisher, skipper, hand, deckboss, cutter, packer, nan and ginny. Children (the boy and the girl) are left
out by age (`TUNABLES.notFor.grown`). Their arms (0.48 m) do not reach the 0.50 m slot: in the carry walk the palms fall up to
58 mm short of the grips. A child would need a smaller slot of its own.

## Checks

`node docs/art/rigs/character/rig12-closing-clips/tools/check.cjs` runs every gate on the ten core bodies (a few minutes).
`--quick` runs the storekeeper alone without the sheets, and `--write` also rewrites the generated files. The gates are listed at
the top of `tools/check.cjs`. In short:

- `untouched`: rig 12's own clips export byte for byte the same with and without the add-on.
- `slot`: while held, the grips are 0.50 m apart, level and square, within one pixel. The stand's middle is at x 0, 0.30 ahead, at
  hip height, and the rest grips are where the index says.
- `reach`: every palm on the piece meets its grip within one pixel on every frame. No limb falls short of its target beyond
  idle's own.
- `loops`, `ends`: the loops close, and each one-shot meets its bases (skinned vertices within rig 12's gate, the face and the grips
  the same), so there is no pop.
- `planted`: no planted foot slides, after the first step's own travel is taken off. The carry walk's feet are rig 12's
  `twoHandWalk`'s, frame for frame, and rig 12's own `contacts` check gates that gait's skate.
- `travel`, `cell`, `materials`, `rigChecks`, `sidecar`, `sheet`, `sums`: as in the tavern kit.

Last run, 2026-12-15, every core body: **all gates pass.** Every palm on the piece meets its grip with 0.00 mm miss over
608 palm-frames (the gate is one pixel, 31 mm). The span, level and square are off by 0.00 mm. Loops and seams are 0 against
rig 12's 1e-6 m gate. The worst planted foot moves 0.98 mm (the deckboss's first step; the gate is 2 mm). The smallest cell
margin is 5 px. Rig 12's own gated checks all pass with the add-on loaded (200 rows). On the boy and the girl, rig 12's
`contacts` check reports the palms short of these clips (50 to 58 mm). That is reported, not gated, because the clips are not
made for children.

## Look

The figure is rig 12's own painter: flat stepped tones, no keylines, no dither and one pixel size. The sheets are at 1x (game
scale) and 3x (each pixel a 3 x 3 block, nearest-neighbour). The stand-in box in the sheets (0.50 wide, 0.18 deep, hanging 0.15
under the grips, one flat wood ramp) is only there so the hold can be judged with something in the hands. It is not a prop, and the
game draws its own pieces.

## What reads badly

- **Without the piece, the hold reads as stiff arms held out at the hips** (see `packer.walk.bare`): the palms are 0.50 m apart
  at hip height, wider than the shoulders. The clips need the piece drawn to read as carrying.
- **The pick-up and set-down are a waist bend, not a squat.** To reach grips 0.26 m off the floor, the back goes nearly flat and
  the head dips over the piece (rig 12's crouch plus its extra bend for a low grip). She stays bent over the piece for about six of
  the sixteen frames (f4 to f11) with little change. The drop into the bend is one large step (f2 to f3, a 0.30 m skinned move,
  inside rig 12's travel gate).
- **The thighs swing up under the piece in the walk.** A piece that hangs more than 0.05 to 0.10 m below its grips must be
  shallower than about 0.20 m front to back for Marguerite (0.15 m for the deckboss), or the knee passes through it. The bucket
  stand and the buoy rack should put their grips near their tops or keep a shallow shape (see the table above).
- **Facing N (away)** the piece and the palms are hidden behind her body, and only the elbows show.
- **The walk is rig 12's ordinary walk with the load:** the same stride and rate, with no shortened or effortful gait. It reads
  light for a full crate of potatoes.

## The game side, later (not in this kit)

- An add-on entry for this file (a `CharacterClipAddOn`), kept apart from the tavern add-on, which the game has taken at 1.2.0.
- A re-bake of the rig 12 villager skins with these five clips.
- The three pieces (potato crate, bucket stand, buoy rack), each made to the slot above, and a held-piece binding that draws one on
  `work.gripL` / `work.gripR`.
