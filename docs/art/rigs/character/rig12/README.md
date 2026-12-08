# Character rig 12.0 (a proposal beside rig 10.3)

Rig 10.3 is what the game bakes and it is untouched. Rig 11.0 (a look proposal) is untouched. Nothing reads this
kit yet: no catalog entry, no baker, no Def, no scene.

Rig 12.0 is rig 10.3 (as of the idle pass of 12-03 and the carry clips) with four additions. With the two new
build fields left at their defaults a build is rig 10.3's: the same 28 bones and sockets, the same materials, and
every 10.3 clip puts every bone in the same place on every frame (measured, worst difference 0 m). All 30 presets
render as 10.3 with the two fields at their defaults.

## What is new

1. **`headSize`, a build field**: `regular` (10.3's head, the default), `large` (x1.14), `big` (x1.28). The head is
   scaled about the head bone; the face marks stay one pixel each. The cell is still 80 x 104.
2. **`stance`, a build field**: how the person stands. `plain` (10.3's idle, the default), `upright`, `easy`
   (weight on one leg), `stooped`, `pockets`, `folded`. The table is `STANCES` in the rig. A stance is read by the
   idle pose, so `idle` and every idle fidget carry it (`STANCE_CLIPS`). No other clip does: walk, cast, board and
   the rest start from and end on the plain idle, exactly as in 10.3.
3. **`stanceOut`, `stanceIn`**: two one-shots, 7 frames x 110 ms. `stanceOut` goes from the stance to the plain
   idle; `stanceIn` is the same frames backwards. A foot that has to move is lifted and stepped, one foot at a time.
   On a `plain` build both hold idle frame 0.
4. **Three idle fidgets**, each starting and ending on idle frame 0 with both feet planted:
   `idleStretch` (18 x 200 ms, hands to the small of the back, lean back, chin up),
   `idleCap` (16 x 170 ms, the right hand to the cap's peak, the head dips, the hand goes down; the cap is part of
   the head and does not move), `idleBounce` (12 x 130 ms, a child up on the toes twice; each foot turns about its
   toe, which stays put). The six fidgets 10.3 already has are kept under their names; their arm paths now start
   from the stance's hand, so a scratch from folded arms does not jump.
**Tried and taken out: a light eye on the two darkest skins** (`deep`, `ebony`). The audit found the one-pixel
ink eye weak in those faces, and a white eye was tried. At 1x it reads as glowing eyes; the owner rejected it. The
table `EYE_ON_DARK` stays in the rig with an empty skin list, so every skin has 10.3's ink eye. Six other colours
were compared; none beat the ink eye.

Not new, because 10.3 has them: the blink (`BLINK`), the look direction and `lookAt()` (`LOOK`), seven head shapes
(`HEADS`), and the fidgets shift, scratch, hands on hips, look around, hands in pockets and shade the eyes
(`idleSky` is the look out to sea with a hand over the eyes; no second clip was made for it).

## Changed numbers

| What | 10.3 | 12.0 |
|---|---|---|
| `revision` | 10.3 | 12.0 |
| `FIELDS` | 20 | 22 (`headSize`, `stance` appended) |
| Clips in `ANIMS` | 54 | 59 |
| Bones and sockets | 28 | 28, the same ids and rest |
| Material names on the Fisher | 22 | 22, the same names |
| `AIM.bar_deg` | 4.0 | 6.5. A stance tilts the chest that `lookAt()` works in; worst measured 5.92 deg (an elder, big head, stooped or easy). `lookAt()` itself is unchanged. |
| `heights` check | the crown in idle | the crown in the plain idle (`stanceOut`'s last frame); the stance's own crown is reported |
| `handoffs` check | against idle f0 | action clips against the plain idle; fidgets against idle f0; three rows for the transitions |

## Files

| File | What |
|---|---|
| `Art/characterIsoRig12.js` | the rig (`CharacterIso12`) |
| `Art/characterIsoRig12.poses.js` | the pose library |
| `Art/characterIsoRig12.checks.js` | the checks |
| `data/options.v12.json` | every option, generated (adds `headSizes`, `stances`, `stanceClips`, `eyeOnDark`) |
| `data/shading.v12.json` | the shading contract, generated |
| `data/people.proposal.json` | hand-written: per preset a head size, a stance and two favourite fidgets; the fidget table (who, how often); when to play the transitions. A proposal, applied to nothing |
| `builds/presets.json` | the thirty presets as rig 12 normalises them (every one `regular`, `plain`) |
| `gameplay/characterIsoRig12.<fisher, boy, nan>.gameplay.json` | the sidecar of the three worked figures as proposed (pins for all 59 clips) |
| `golden-report.json` | every check on the thirty as shipped and as proposed |
| `renders/audit/` | rig 10.3 as it ships: the before |
| `renders/proof/` | before beside after, strips and GIFs of the clips, silhouettes, the line-up; `report.json` lists every sheet's layout and the silhouette count |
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

Run the sheets before `--write`, because the sums cover the renders. The golden suite takes about eight minutes.

Result on Node 22: **1140 / 1140** gated checks on the thirty presets, as shipped and as proposed. A sweep of every
stance on four bodies with the big head (boy, nan, deck boss, cutter; seven checks each) passed 138 of 140: the
cutter shows one pixel of see-through at the neck with the head turned to a limit in `upright` and `folded`. That
is the class 10.3's README already lists as open for random builds.

None of this ran in Unity. No bake, no import, no C# test was run.

## Using it

```
const C = CharacterIso12;                                       // C.revision === '12.0'
const b = Object.assign({}, C.normBuild('nan'), { preset:null, headSize:'large', stance:'stooped' });
C.render({ build:b, clip:'idleStretch', frame:8, dir:4 });
C.STANCES; C.STANCE_CLIPS; C.HEAD_SIZES; C.EYE_ON_DARK;
```

## Open

* Walking does not carry the stance. A stooped person stands stooped and walks as 10.3 walks.
* `folded` from the side shows both hands in front of the chest; it reads as folded arms from the front and the
  diagonals, and less well at E and W.
* `idleCap` on a build with no cap reads as a hand to the brow. The proposal gives it only to cap wearers.
* More hair, beards and greying for the creator were not started.
