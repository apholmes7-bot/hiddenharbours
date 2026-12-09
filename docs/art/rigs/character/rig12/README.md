# Character rig 12 (revision 12.4, a proposal beside rig 10.3)

Rig 10.3 is what the game bakes and it is untouched. Rig 11.0 (a look proposal) is untouched. Nothing reads this
kit yet: no catalog entry, no baker, no Def, no scene.

Rig 12 is rig 10.3 (as of the idle pass of 12-03 and the carry clips) with the additions below. The skeleton is
10.3's: the same 28 bones and sockets with the same ids, the same 80 x 104 cell and pivot (40, 90), and every 10.3
clip keeps its name, frame count and timing.

**The saved character is rig 10.3's twenty build fields, same names, same order** (`FIELDS`). Nothing is added to
it. Head size and stance are **person data**, carried beside the build in a separate row keyed the same way
(`PERSON_FIELDS`, ids in `PERSON_OPTIONS`; `normBuild(build, person)` or `withPerson(build, person)`). A child's
proportions follow from `age: child` by rule; there is no field and no option for them. Ids are append only.
Retired, never to be reused (`RETIRED`): the stance ids `upright` and `pockets`. `large` and `huge` stay as head-size
ids though nobody uses them.

With a person row at its defaults (`regular`, `plain`) every 10.3 clip puts every bone where 10.3 puts it, on
every build but a child (whose proportions are now the child's own). The pixels differ from 10.3 on the two darkest
skins (new ramps) and where a shape rule below acts.

Every colour effect is a ramp. The speck clean-up is **deleted**: the lone lit pixels are fixed in the mesh only (see 7).
The bake has no shading rule to add.

## What is new

1. **`headSize`, person data**: `regular` (10.3's head, the default), `large` (x1.14), `big` (x1.28), `huge` (x1.42).
   Decided: **everyone `big`**, adults and children, Basil included. The head, its hair, hat, hood, kerchief, beard,
   ears and face are scaled about the head bone; the face marks stay one pixel each. It is a scale of what hangs on
   one bone, so it could become a slider.
2. **`stance`, person data**: `plain` (10.3's idle, the default), `easy` (weight on one leg), `stooped`,
   `folded` (arms folded), `hips` (hands on hips). The table is `STANCES`. A stance is read by the idle pose, so
   `idle` and every idle fidget carry it (`STANCE_CLIPS`). Second pass: `upright` and `pockets` were dropped (at 1x
   `upright` was the plain stance and `pockets` read as bent arms); `hips` was added. Third pass: `stooped` keeps its 10 deg but stands on nearly straight
   knees (pelvis drop 0.008 m; bent knees were what read as creeping); the `hips` elbows point back and down, not straight
   out, and the stance no longer leans back (the lean opened a pixel at the neck under the big head); `folded` sits lower and flatter with the elbows wider, and the Breton's forearm stripes are laid flat while the arms
   are folded (`FOLD_FLAT`), so they do not fight the chest's; `easy` no longer spreads the legs at E and W.
3. **A child's proportions, by rule** (`PROPORTIONS.child`): every build whose age is child, and no other. Legs x0.82
   under a body x1.15, shoulders x0.86, thinner limbs, a shorter neck (x0.7), arms x1.06 so the hands still reach the ground work, and the
   head shape taken 0.6 of the way to the round head with fuller cheeks.
4. **`stanceOut`, `stanceIn`**: two one-shots, 7 frames x 110 ms. `stanceOut` goes from the stance to the plain
   idle; `stanceIn` is the same frames backwards. A foot that has to move is lifted and stepped. On a `plain`
   build both hold idle frame 0. **`walkStooped`** (8 x 110 ms): on a build whose stance carries into the walk
   (`STANCES.<stance>.walk`, only `stooped`) it is an elder's walk, `STANCE_WALK`: the stoop held whole on straight knees,
   stride x0.58, knee lift x0.40, heel strike and toe-off x0.45, arm swing x0.40, hip turn x0.50. The period is the walk's,
   so the feet stay planted at **ground speed = the walk's x0.58** (nan 0.591 m/s against her walk's 1.019; old salt
   0.656 against 1.132; `speed_mps` in the sidecar). The game has to move an elder at that speed while this clip
   plays, or play `walk`; nothing here changes gameplay speed. On any other build it is `walk`.
   `walk` itself is 10.3's on every build.
5. **Three idle fidgets**: `idleStretch` (18 x 200 ms), `idleCap` (16 x 170 ms), `idleBounce` (12 x 130 ms, a
   child up on the toes twice; second pass: heels 44 deg, arms swinging up). The six fidgets 10.3 has are kept under
   their names. `idleShift` is larger in rig 12 (the hips travel 0.072 m, about 2 px, and the foot that takes the
   weight first steps out 0.045 m and back); same 12 frames x 200 ms.
6. **The two darkest skins, by ramp.** 12.1 and 12.2 drew `deep` and `ebony` one tone up by a rule in the renderer
   (`FACE_VALUE`). The game swaps whole ramps at fixed steps and cannot do that, so the rule is gone (`FACE_VALUE`
   is kept as an empty, retired table) and the lift is in the ramps: `deep` is `#45291a` to `#c89a69` and `ebony`
   `#3d251a` to `#d0825a`, each its old ladder moved one step up with a new top tone. These are the tones the 12.2
   sheets showed; drawn with fixed steps they are one step lighter than 10.3's ramps, and `ebony` is still the warm
   ramp. Near-black hair is kept apart from such a face by the hair ramp: `jet` (appended to the hair colours, black
   one step down). The five presets with black hair on these skins use it (deck boss, wharf girl; ferry, diver,
   swimmer). The eye is 10.3's ink eye on every skin.
7. **Lone lit pixels (12.4).** The pixel clean-up is deleted; `render({ countSpecks:true })` only counts what is left
   and changes no pixel.
   * **In the mesh** (`LONE`, applied in `meshOf`): the facets that caught the light alone get numbers the bake
     already reads per face, the smooth normal `sn`, the tone bias `b` and the material. The rules, with what each
     is for, are in the rig beside `LONE` and in `data/shading.v12.json` under `loneFacets`. Nothing to copy if the
     bake takes faces from the rig.
   * **Skin is left alone** (`LONE_SKIN`): no rule changes a skin or stubble facet's tone or normal, so the same
     person reads the same on rig 12 as on rig 10.3 on every skin ramp (`proof/skins.rig10-rig12`, and `skinTones`
     in `renders/proof/report.json`). The rules had drawn hands, neck, nose and ears a tone down, which on the
     bronze ramp made a villager read as a darker person.
   * **`LONE_TONE` is not for the game.** It is a view rule (a face of which at most `px` pixels show takes its
     neighbours' tone); the game does not take it. It is **off** (`px: 0`) in the rig and in every proof sheet, so
     the sheets show what the game will show, and it is kept only as a measuring tool.
   The count left per person and heading is in `renders/proof/report.json` and `renders/villagers/report.json`
   under `specks`. It is not zero: see Open.
8. **The brim and the beard** (`BRIM_BEARD`). On a build with a `full` or `long` beard and a brimmed hat or cap, the
   hat's front edge is one row higher, the beard puts nothing on the eye row, and the row under the eyes is skin with only
   the moustache and the edge by the ear; the beard is solid from the mouth row down. So the eye row has a clear skin
   row above and below it. Presets it acts on: skipper, monger, oldsalt; villagers: anyone on those bodies who keeps
   the beard and wears a brim (Orrin Vale).
9. **Hair under a kerchief** (`HAIR_UNDER`). The hair bands on the back of the head are not drawn under a kerchief:
   at the larger head they showed as two light dots on the back of the head at N, NE and NW. The fringe and the hair
   at the temples stay.
10. **A ponytail on a larger head** (`TAIL_IN`). The tail's front hangs closer to the neck as the head size goes up: at
   `big` the scaled tail stood a pixel off the turned head and the ground showed through.
11. **The ear on a head that narrows under it** (`EAR_TUCK`). The ear was rooted in the skull at its middle only. On
   the heart head the skull narrows below that, so the ear's lower half hung past the jaw; at the big head the gap
   was a whole pixel of ground between jaw, ear and collar when the head turned (the `look` check, 1 px, on the
   packer and cutter bodies). The ear's lower edge now comes up until the skull under it is as wide as the ear's root.
12. **A hat's shell** (`HAT_EDGE`, 1.5 mm thicker; not the hood's). On the long head at `big` the flat cap's lower edge ran exactly
   through pixel centres and one pixel fell to the cap at E and to the hair at W (the `light` check, 1 px, on the
   skipper body). It is a knife-edge and a nudge moves it off; `tools/sweep.cjs` runs every head shape at every head
   size on the ten core bodies, and every hat on every head shape and size, through both checks
   (`renders/proof/sweep.json`).
13. **The stow add-on, copied for rig 12**: `stow/` is rig 10's `rig10-stow` add-on (the `landStow_<F>`, `land_<F>`
   and `carryStow_<F>` clips) with only the rig it names changed, with its own checker, sidecar, sheets and sums
   (`node stow/tools/check.cjs`). Rig 12 itself does not carry those clips. They are the player's: by rule a child
   body (`age: child`) is outside the add-on's single-frame travel gate, and its travel is reported, not gated.
14. **Creator hair, beards and greying (12.4).** All are appended values of the existing `hair`, `hairStyle` and
    `beard` fields; no field and no body is added, and none is for villagers only.
    * Hair colours `chestnut`, `strawberry`, `ash`: five-tone ramps like the rest.
    * Greying: for every colour that is not already a grey, `<colour>_g1` (first grey) and `<colour>_g2` (mostly
      grey), each tone mixed 0.38 / 0.70 of the way to the same tone of `grey` (`GREYING`). Ramps, appended after
      all base colours.
    * Hair styles `fade` (short back and sides: hair on top, the back and sides painted on the skull, so it reads
      from behind and under a cap), `shoulder` (between the bob and the long), `receding` (no hair on the front or
      the corners, a bare temple band on each side, the crown's hair cut back behind the brow but for a middle
      tongue), `thin` (a ring of short hair, the crown bare).
    * Beards `walrus` (a moustache over the mouth), `curtain` (under the jaw from ear to ear, lip and cheeks bare).
      `short` was tried and retired before it was saved anywhere: at 1x it could not be told from no beard.
    * `stubble` is one tone of the skin ramp (`STUBBLE.tone`), the same on every facet and at every heading;
      `tools/sweep.cjs` checks that the stubble material shows exactly one colour (`stubble` in `sweep.json`), and
      `proof/creator.stubble` shows it on every skin.
    * Where a hat meets the hair (the sides and the back of its lower edge) it carries a band one tone down its own
      ramp (`HAT_BAND`, mesh data). `proof/creator.hair-vs-hats` shows it, `.before` the same sheet without it.
    * A cap must sit well away from every hair colour or it reads as hair or a bald head at 1x. Every hair colour is
      measured against the nine hat colours; the pairs that read as one are in `renders/proof/report.json` under
      `creator.hairVsHat`, with the sheet `proof/creator.hair-vs-hats`.
    * `tools/sweep.cjs` runs each new style and beard on every head shape and head size and under every hat, and
      every gated check on the fisher wearing each.
    * `idleCap` set the eyes to `down`, a state the face has no shape for, so no eyes were drawn while the cap was
      tugged. It now uses `half` (the half-shut eye, which exists); no eyes-down shape is added. `tools/check.cjs`
      fails on any clip frame that sets a face state without a shape.
15. **Anchors** (`tools/anchors.cjs`): the head, crown, palm, carry, back and seat marks on the ten core bodies at
    every head size (8 headings) and in every stance over the idle loop, with the measurements in
    `renders/proof/anchors.json`. Head size scales the mesh on the head bone, not a bone: no socket moves.
16. **Who reads as the same person** (`tools/likeness.cjs`, 12.4). Every pair of the cast across cuts (the villagers
    of the outfits table, Armand Chiasson from `armandBody`, the default player), at S and SE, 1x: 0.30 x silhouette
    overlap + 0.70 x the colour of three bands (head and hat, torso, legs). Two people of one place count double in
    the ranking, and the default player is of every place. **Gate: no two people of the same place at 0.62 or
    above.** The changes that clear it are clothes only, existing colours only, in `data/villagers.proposal.json`
    under `likeness.changes`; the sheets draw them and `renders/villagers/report.json` `importList` lists them for the
    outfits table, which this kit does not edit. Results and the ranked tables: `renders/villagers/likeness.json`.
    Odile Marchand wears rose (plum was Marguerite's, of the same place; `likeness.odile-marguerite` shows teal, plum
    and rose beside her); Claudette Boudreau's signature line becomes a plum vest and skirt; two golf visitors get
    hats that already exist (Mara a straw sun hat, Vey an oat flat cap).

Not new, because 10.3 has them: the blink (`BLINK`), the look direction and `lookAt()` (`LOOK`), seven head shapes
(`HEADS`), and the fidgets shift, scratch, hands on hips, look around, hands in pockets and shade the eyes.

## Changed numbers

| What | 10.3 | 12 |
|---|---|---|
| `FIELDS` | 20 | 20, the same names and order. `PERSON_FIELDS`: `headSize`, `stance` (not build fields) |
| Hair colours | 9 | 10 (`jet` appended) |
| New clips | | `stanceIn` 7 x 110 ms, `stanceOut` 7 x 110, `walkStooped` 8 x 110, `idleStretch` 18 x 200, `idleCap` 16 x 170, `idleBounce` 12 x 130 |
| Clips in `ANIMS` | 54 | 60 |
| Bones and sockets | 28 | 28, the same ids and rest |
| `AIM.bar_deg` | 4.0 | 9.0; worst measured 7.9 deg, on a stooped elder. See "Why the aim bar is wide" below. |
| `heights` check | the crown in idle | the crown in the plain idle (`stanceOut`'s last frame); the stance's own crown is reported |
| `handoffs` check | against idle f0 | action clips against the plain idle; fidgets against idle f0; three rows for the transitions |

## Why the aim bar is wide

`lookAt()` returns neck and head turns in the chest's frame and assumes the chest is level, as it is in 10.3's idle.
A stance pitches the chest (10 deg on `stooped`), so the same turns point the head a few degrees off the target: 7.9
deg worst, at a target far to one side. Measuring from the stance-neutral chest instead would bring the number back
under 10.3's 4 deg, but it would measure a pose a stooped elder never looks from: in game the head rides on the
stooped chest, and the error would still be on screen, unmeasured. So the check measures the pose as played and the
bar says what it found. The real fix is for `lookAt()` to take the chest's pitch out before it solves. That changes
the numbers `lookAt()` hands the game for every build with a stance, so it is left for the local team to agree to;
at 32 px/m, 8 deg is under one pixel of head turn.

## Files

| File | What |
|---|---|
| `Art/characterIsoRig12.js` | the rig (`CharacterIso12`) |
| `Art/characterIsoRig12.poses.js` | the pose library |
| `Art/characterIsoRig12.checks.js` | the checks |
| `data/options.v12.json` | every option, generated (`options` and `fields` are the twenty; `person` holds the person fields, their ids, defaults and the retired ids; also `headSizes`, `stances`, `stanceClips`, `stanceWalk`, `proportions`, `specks`) |
| `data/shading.v12.json` | the shading contract, generated |
| `data/people.proposal.json` | hand-written: per preset a head size, a stance and two favourite fidgets; the fidget table (who, how often); when to play the transitions. A proposal, applied to nothing |
| `builds/presets.json` | the thirty presets: `build` (the twenty fields) and `person` (the row that bakes with it). The ten core bodies are the game's; the other twenty are archetypes nobody wears |
| `builds/<core>.v12.json` | one build file per core body, with its person row laid on |
| `gameplay/characterIsoRig12.<core>.gameplay.json` | one sidecar per core body, of the build and person row in `builds/` (pins for all 60 clips). `walkStooped.planted_speed_mps` is the speed at which that body's feet stay planted when a stooped person walks on it |
| `stow/` | the rig 12 copy of the stow add-on |
| `tools/sweep.cjs` | the head and hat sweep |
| `golden-report.json` | every check on the thirty as shipped and as proposed |
| `renders/audit/` | rig 10.3 as it ships: the before |
| `renders/proof/` | before beside after, strips and GIFs of the clips, silhouettes, the line-up; `report.json` lists every sheet's layout, the silhouette count, the materials each preset uses and the speck count |
| `tools/check.cjs`, `tools/sheets.cjs`, `tools/kit.js` | the checker, the sheet writer, the file writers |
| `data/villagers.proposal.json` | hand-written: per villager (the 37 row keys of the outfits table on main, each with the id the game stores) person data only: a head shape, a head size, a stance, for six people their body numbers on a core body, and two fidgets. No clothes. A proposal, applied to nothing |
| `tools/villagers.cjs` | reads the villagers' outfits (below) and writes `renders/villagers/` |
| `renders/villagers/` | the 37 villagers in the outfits they will wear: rig 10.3 beside rig 12.3 as proposed at 8 facings, silhouettes, the cast in colour, the line-up; `report.json` holds the silhouette count, the outfits that fight a head or a stance, the pairs still alike and the gates |

## Checking and regenerating

```
node tools/sheets.cjs            # every proof sheet (reads ../rig10 for the before half)
node tools/check.cjs --write     # data files, sidecars, golden report, then SHA256SUMS.txt
node tools/check.cjs             # checks all of the above against a fresh regeneration
```

`node tools/villagers.cjs [--gates] [--ref <git ref>]` writes the villager sheets. It does not copy the outfits kit:
it reads `docs/art/rigs/villager-outfits-kit/outfits.json` from disk when that folder is there, and otherwise from
git (`origin/main` by default). The table's cast-only colours are registered in memory only. Basil and Hubert are
`current` in that table; their clothes are read from `CharacterOutfits.cs` on main and held in
`data/villagers.proposal.json` (`basilBody`, `hubertBody`). When the table changes, run it again.
`--gates` runs rig 12's checks on every villager as proposed (about six minutes). A failure that also happens with
the outfit alone (no person row) is reported as such and does not fail the run; the results are in
`renders/villagers/report.json` under `gates`.

Run the sheets before `--write`, because the sums cover the renders. The golden suite takes about twelve minutes.

Results on Node 22 are in `golden-report.json` (`summary`), `renders/villagers/report.json` (`gates`),
`renders/proof/sweep.json` (`summary` and the four `fails` lists), `renders/proof/anchors.json` (`summary`) and the
stow copy's own output. Known, and left listed: the packer at the unused `huge` head fails `look` by 1 px on four
head shapes; Basil and Orrin fail `look` by 1 px with the head turned to its limit, as they do in the outfit alone.

None of this ran in Unity. No bake, no import, no C# test was run.

## Using it

```
const C = CharacterIso12;                                       // C.revision === '12.4'
const b = C.normBuild('nan', { headSize:'big', stance:'stooped' });   // the build is the twenty fields; the person row rides beside it
C.render({ build:b, clip:'idleStretch', frame:8, dir:4 });
C.FIELDS; C.PERSON_FIELDS; C.PERSON_OPTIONS; C.RETIRED; C.STANCES; C.STANCE_WALK; C.HEAD_SIZES; C.PROPORTIONS;
```

## Open

* `folded` from due east or west: the forearm is a bar across the body that clears the chest line. It can read as
  carrying something.
* The eye is one ink pixel on every face.
* The game's skin ramps come from `docs/art/rigs/character/options.json` (the rig 6 file), untouched here. Adopting
  rig 12 means taking the `deep` and `ebony` ramps and the `jet` hair ramp from `data/options.v12.json`.
* `lookAt()` assumes a level chest (see "Why the aim bar is wide").
* The packer at `huge`; Basil's and Orrin's neck at the head's turn limit (above).
* Tone slots: counted the baker's way (every material name on the mesh, every face state), under the 32 slots of
  `CharacterSkinDef.V9RampSlots`; `materials.highest` in the two reports.
* Lone lit pixels are not at zero with the view rule off: see `specks` in the two reports. What is left is mostly a
  larger facet of which one to three pixels show past another part at one heading; a per-face number cannot settle
  that for every heading at once.
* The sun hat's and the bowler's brim hide most of the darker band; the hood has none.
* Black hair: rig 12's deck boss, wharf girl, ferry captain, diver and swimmer presets wear `jet` where 10.3's wore
  `black`. The `black` ramp is unchanged from 10.3, so `hair: "black"` on the person row reproduces 10.3's black
  exactly; `renders/villagers/report.json` `blackHair` lists the villagers whose build takes `jet` from its base.
* Orrin Vale is drawn with a teal cap (owner decision); main's outfits row still says `oat`.
  `renders/villagers/report.json` `importList` holds that and the rows whose hair colour should move to the person
  row. This kit does not edit the outfits table.
