# Character rig 12 (revision 12.1, a proposal beside rig 10.3)

Rig 10.3 is what the game bakes and it is untouched. Rig 11.0 (a look proposal) is untouched. Nothing reads this
kit yet: no catalog entry, no baker, no Def, no scene.

Rig 12 is rig 10.3 (as of the idle pass of 12-03 and the carry clips) with the additions below. The skeleton is
10.3's: the same 28 bones and sockets with the same ids, the same 80 x 104 cell and pivot, and every 10.3 clip keeps
its name, frame count and timing. With the three new build fields at their defaults every 10.3 clip puts every bone
where 10.3 puts it. The pixels are not 10.3's on every build: the face rule (6) changes the two darkest skins and
the speck rule (7) flattens a few pixels on everyone.

## What is new

1. **`headSize`, a build field**: `regular` (10.3's head, the default), `large` (x1.14), `big` (x1.28). Decided
   12-08: adults large, children big. The head is scaled about the head bone; the face marks stay one pixel each.
2. **`stance`, a build field**: `plain` (10.3's idle, the default), `easy` (weight on one leg), `stooped`,
   `folded` (arms folded), `hips` (hands on hips). The table is `STANCES`. A stance is read by the idle pose, so
   `idle` and every idle fidget carry it (`STANCE_CLIPS`). Second pass: `upright` and `pockets` were dropped (at 1x
   `upright` was the plain stance and `pockets` read as bent arms); `hips` was added; `stooped` is deeper (10 deg,
   knees bent, hips forward) so it reads on a skirted elder; `easy` no longer spreads the legs at E and W.
3. **`proportions`, a build field**: `scaled` (10.3's child, an adult scaled down, the default) and `child`
   (`PROPORTIONS.child`). `child` acts only on a build whose age is child: legs x0.82 under a body x1.15, shoulders
   x0.86, thinner limbs, arms x1.06 so the hands still reach the ground work, and the head shape taken 0.6 of the
   way to the round head with fuller cheeks.
4. **`stanceOut`, `stanceIn`**: two one-shots, 7 frames x 110 ms. `stanceOut` goes from the stance to the plain
   idle; `stanceIn` is the same frames backwards. A foot that has to move is lifted and stepped. On a `plain`
   build both hold idle frame 0. **`walkStooped`** (8 x 110 ms, the walk's speed): the walk of a build whose
   stance carries into it (`STANCES.<stance>.walk`, only `stooped`; `STANCE_WALK`). On any other build it is `walk`.
   `walk` itself is 10.3's on every build.
5. **Three idle fidgets**: `idleStretch` (18 x 200 ms), `idleCap` (16 x 170 ms), `idleBounce` (12 x 130 ms, a
   child up on the toes twice; second pass: heels 44 deg, arms swinging up). The six fidgets 10.3 has are kept under
   their names. `idleShift` is larger in rig 12 (the hips travel 0.072 m, about 2 px, and the foot that takes the
   weight first steps out 0.045 m and back); same 12 frames x 200 ms.
6. **The face on the two darkest skins, by value** (`FACE_VALUE`). On `deep` and `ebony` every skin material is
   one tone up its ramp. Hair whose lightest drawn tone is not at least 26 luma below the face's darkest drawn tone
   is one tone down its ramp; hair lighter than the face is left alone. A rule on the ramps, no build hand-tuned.
   The eye is 10.3's ink eye on every skin (`EYE_ON_DARK` has no skin listed: the white eye was rejected).
7. **The speck rule** (`SPECKS`, in the painter). A pixel of a ramp material lighter than every same-ramp pixel
   touching it takes the lightest tone among them; up to three touching hair pixels lighter than everything round
   them take their lightest neighbour. `render({ specks:false })` turns it off; the result's `specks` is the count.

Not new, because 10.3 has them: the blink (`BLINK`), the look direction and `lookAt()` (`LOOK`), seven head shapes
(`HEADS`), and the fidgets shift, scratch, hands on hips, look around, hands in pockets and shade the eyes.

## Changed numbers

| What | 10.3 | 12 |
|---|---|---|
| `FIELDS` | 20 | 23 (`headSize`, `stance`, `proportions` appended) |
| Clips in `ANIMS` | 54 | 60 |
| Bones and sockets | 28 | 28, the same ids and rest |
| `AIM.bar_deg` | 4.0 | 9.0. A stance tilts the chest that `lookAt()` works in; worst measured 8.7 deg (an elder, stooped). `lookAt()` itself is unchanged. |
| `heights` check | the crown in idle | the crown in the plain idle (`stanceOut`'s last frame); the stance's own crown is reported |
| `handoffs` check | against idle f0 | action clips against the plain idle; fidgets against idle f0; three rows for the transitions |

## Files

| File | What |
|---|---|
| `Art/characterIsoRig12.js` | the rig (`CharacterIso12`) |
| `Art/characterIsoRig12.poses.js` | the pose library |
| `Art/characterIsoRig12.checks.js` | the checks |
| `data/options.v12.json` | every option, generated (adds `headSizes`, `stances`, `stanceClips`, `stanceWalk`, `proportions`, `faceValue`, `specks`, `eyeOnDark`) |
| `data/shading.v12.json` | the shading contract, generated |
| `data/people.proposal.json` | hand-written: per preset a head size, a stance and two favourite fidgets; the fidget table (who, how often); when to play the transitions. A proposal, applied to nothing |
| `builds/presets.json` | the thirty presets as rig 12 normalises them (every one `regular`, `plain`, `scaled`) |
| `gameplay/characterIsoRig12.<fisher, boy, nan>.gameplay.json` | the sidecar of the three worked figures as proposed (pins for all 60 clips) |
| `golden-report.json` | every check on the thirty as shipped and as proposed |
| `renders/audit/` | rig 10.3 as it ships: the before |
| `renders/proof/` | before beside after, strips and GIFs of the clips, silhouettes, the line-up; `report.json` lists every sheet's layout, the silhouette count, the materials each preset uses and the speck count |
| `tools/check.cjs`, `tools/sheets.cjs`, `tools/kit.js` | the checker, the sheet writer, the file writers |
| `data/villagers.proposal.json` | hand-written: per villager (the 37 keys of the outfits kit) a head shape, a head size, a stance and two fidgets. A proposal, applied to nothing |
| `tools/villagers.cjs` | reads the villagers' outfits (below) and writes `renders/villagers/` |
| `renders/villagers/` | the 37 villagers in the outfits they will wear: rig 10.3 beside rig 12.0 as proposed at 8 facings, silhouettes, the cast in colour, the line-up; `report.json` holds the silhouette count, the outfits that fight a head or a stance, the pairs still alike and the gates |

## Checking and regenerating

```
node tools/sheets.cjs            # every proof sheet (reads ../rig10 for the before half)
node tools/check.cjs --write     # data files, sidecars, golden report, then SHA256SUMS.txt
node tools/check.cjs             # checks all of the above against a fresh regeneration
```

`node tools/villagers.cjs [--gates] [--ref <git ref>]` writes the villager sheets. It does not copy the outfits kit:
it reads `docs/art/rigs/villager-outfits-kit/outfits.json` from disk when that folder is there, and otherwise from
git (`origin/claude/new-session-3xrhmo-outfits` by default; the sheets here were made from commit `3fb61460`). The
kit's extra outfit colours are registered in memory only. When the kit changes (a villager added, an outfit
changed), run it again; a villager with no row in `data/villagers.proposal.json` is drawn `regular`, `plain`.
`--gates` runs rig 12's checks on every villager as proposed (about six minutes): 701 / 703; the two that fail
(Basil and Orrin Vale, one pixel of see-through at the neck with the head turned to a limit) fail the same way
with the outfit and no proposal.

Run the sheets before `--write`, because the sums cover the renders. The golden suite takes about twelve minutes.

Result on Node 22: **1140 / 1140** gated checks on the thirty presets, as shipped and as proposed, and 701 / 703 on
the 37 villagers in their outfits as proposed (the two are the outfit-alone cases above).

None of this ran in Unity. No bake, no import, no C# test was run.

## Using it

```
const C = CharacterIso12;                                       // C.revision === '12.1'
const b = Object.assign({}, C.normBuild('nan'), { preset:null, headSize:'large', stance:'stooped' });
C.render({ build:b, clip:'idleStretch', frame:8, dir:4 });
C.STANCES; C.STANCE_CLIPS; C.STANCE_WALK; C.HEAD_SIZES; C.PROPORTIONS; C.FACE_VALUE; C.SPECKS;
```

## Open

* `folded` from due east or west shows a forearm and a hand in front of the chest. It reads as folded arms from the
  front, the back and the diagonals.
* `ebony` is a grey-brown ramp: with the face a tone up it is clearer than before and still the weakest face.
* The nan's kerchief: the loose white pixels at its back are gone at N. At NE and NW a band of five or more white
  hair pixels shows under the knot. That is her hair, larger than a speck, and it is kept.
* `idleCap` on a build with no cap reads as a hand to the brow. The proposal gives it only to cap wearers.
* Four presets use more than 16 ramp materials (`renders/proof/report.json`, `materials`): packer 17, cutter 17,
  baker 18, monger 19. Nothing was changed for that here.
* More hair, beards and greying for the creator: the next pass, not started.
