# Character rig 13 intake: what the game side needs

Rig 13 stands beside rig 12.4 and rig 10.3. This page lists everything the game has to do to take it in. The kit is `docs/art/rigs/character/rig13/`, five line-ending rules in
`.gitattributes` and this page; nothing of it was baked or seen in Unity by the one who drew it. **Pull request 1938 did the intake and was merged on 2026-12-23, with the kit as it was before section 0.** Section 0 is what has to be made again before the revised kit can follow it.

What the kit is and what still reads wrong: `docs/art/rigs/character/rig13/README.md`. Every new clip with its frames, holds and contacts: `CLIPS.md` there, and the same as data in `data/clips.v13.json`.

## 0. Decided on 2026-12-23 and 24, and what has to be made again

| Question | Decision |
|---|---|
| Hats and kerchief | rounder and softer, and lower where there was room (the captain's cap and the bucket hat from every side, the flat cap from behind): done in the kit (the rig script changed) |
| Hands on hips | four people instead of eleven: done in `data/people.v13.json`. Raymond Poirier no longer folds his arms: with the new hats he and René Chiasson read alike (0.63 against the 0.62 gate) |
| Winter sleeves | the upper sleeve reaches past the elbow, so no ground shows through it: done in `weather.js`. No face was added. The committed winter clothes keep the gap until they are baked again, and **no test says so** |
| Two pairs that looked alike | Dougie MacNeil a white apron, Lionel Cormier a white cap: done in the kit, **not yet in the game's own table of clothes** (section 3) |
| Skins | **`olive` and `ebony` are warmer** (2026-12-24): done in the kit (the rig script changed). Worn by Rose MacIsaac, Monique Landry, Bernadette Pitre, Yvette Doiron, Elsi Brindle and the Cutter body (olive), Lucie Landry and the Girl body (ebony). The keys are the same. No build in the game names either, so nothing else needs to change |
| Yvette Doiron's boots | yellow rubber, not green: with the warmer skin she and Alma Boudreau read alike (0.634). Done in `data/people.v13.json` |
| Who wears a hat | unchanged. Judge it in the game's light first |
| 742 new frames | all of them, switched on in step 4 below. The older closed hold (`tavernHold.js`, `danceHold*`, 192 frames) **stays out of the bake**: the waltz does its work |
| Face and footwear of the player | kept when the creator offers them, not before (section 3) |
| Danielle's braids, Marc | left open until they can be judged in the game. Neither is in it yet: pull request 1938 skips both, and they have no NPC, build or place |

This is pull request 1990. `docs/art/nmc-people-1-intake.md` was written when it was still part of 1953 and calls it "pull request 1953 (rounder hats)". Its sixteen new people come after it, so that nobody is baked twice.

**The rig script has a new hash, so every rig 13 skin baked before this is out of date.** The bake guard compares the hash of `characterIsoRig13.js` and `characterIsoRig13.poses.js` with the one in each skin. These have to be made again: the 51 rig 13 skins, the creator's tables
(`CharacterContract10`, `CharacterFit10`, `CharacterRamps10`), and the two files in `docs/art/rigs/character/contracts13/`. Pull request 1938 went in first, so this kit turns nine tests red until it is done (the first seven seen on 2026-12-23 with the hats only; the last two follow from the warmer skins and were read in the code, not run):

- `CharacterSkinBakeGuardTests.EveryCommittedSkinDef_PinsTheRigsAsTheyAreToday` (all 51 skins)
- `CharacterBuilderOracleTests.TheCommittedTables_AreTheRigsOwn_AsLiftedToday`
- `SeatedHelmContractTests.CommittedSkins_ReplayEveryCalibratedFrameAndContactFromTheSourceRig(True)`
- four of `RowStrokeContractTests`: `EveryCommittedSkin_CarriesTheContractsClip_OnceBaked(True)`, `Rig13_OneStrokeMatchesTheArtistsCalibratedLoopOnEveryFrame`, `TheContractReads_ItsRigPinsAreCurrent_AndItAsksForAtLeastEightFramesAStroke(True)`, `TheFinerReader_ReproducesTheRigsOwnFrames_EveryFourthFrame(True)`
- two more of `CharacterBuilderOracleTests`: `EveryPresetAndEveryColourOption_IsTheRigsOwnPaint_ByteForByte` and `TheTenDefs_AreTheRigsPaint_AndRebuildThroughTheBuilder`. Both are green again with the bake

**Two tests say the skins are rig 10's, and that is no longer meant to be true.** They have to be changed in the same pull request as the bake, for `olive` and `ebony` only:

- `CharacterOutfitsTests.Rig13UsesIndividualFacesButKeepsClothesAndSkinRamps` compares each villager's skin with rig 10's. It is red as soon as this kit is in.
- `CharacterBuilderContentTests.TheBuildersRamps_KeepEveryWardrobeRamp_ButHairWhite_AndAddTwentyFourKeys` expects `hair.white` to be the only ramp that differs. It turns red when the tables are baked: `skin.olive` and `skin.ebony` join the list.

The order that works:

1. Take a branch from main and merge this kit into it. Do not edit the rig after that.
2. Put the new hashes into `contracts13/row-stroke.contract.json` and `contracts13/seated-helm.contract.json`. No number in them moves: the hands, the seats and the feet are where they were (`helms`, 37 numbers).
3. Change the two colours of clothes by hand (section 3 says where). Lionel's cap is part of his skin, so with this done first he is baked once.
4. Switch the new clips on in `CharacterClipAddOn.Rig13`: `life` takes `CharacterIso13.LIFE.names()`, and `tavernHold` stays at `[]`. That list holds for every skin, so where a set belongs to some people only (the kit's README, "The cost") filter it by person in the
   bake, as the tavern clips are. Main already picks a few that way (`SelectPersonalIdles`, `StampActivity` in `CharacterSkinAssetBaker`: the idles, the waltz, `lookSea`, `turnSign`, `warmHands`, and Hubert's two kitchen clips): build on those rather than beside them. `CharacterRig13KitTests.AddOns_LoadBeforePoses_AndUnusedSetsStayOut` says today that `crewSet` is **not** taken: turn that line round in the same change and keep the one for `danceHoldLead`.
5. `BakePlayer13Cli`, then `BakeCast13Cli` for **all 41 villagers, with their winter and rain clothes in the same run**. The weather clothes are patches laid on the wearer's own mesh by number. Baked apart from it they come out broken, and no test notices.
6. Commit the skins, tables and weather clothes together. Look at the hats, the two warmer skins and the winter coats from behind, then merge.

A stance and a face come from `data/people.v13.json` when a villager is baked, and nothing turns red if that is forgotten: a villager who was not baked again keeps the old stance.

**Done by pull request 1938 and kept here as a record:** sections 1 and 2, the person rows of section 3, the helm and row of section 4, the first couple's waltz in section 5, and steps 1 to 5 of section 7. **Still open:** section 0, the rest of sections 3 and 4, the second couple, the job sets, and section 8.

## In short

1. Register the kit (catalog entry, `CharacterRigKit.Rig13`, its add-ons in the order below).
2. Bake three people beside their rig 12 skins and look at them **in the game** before anything else.
3. Change how the ashore walk sets the feet down, or the new heel-and-toe walk will not be seen.
4. Move people over in batches, as rig 12 did; the player last, once the helms are baked.
5. Switch the new clips on: decided for all of them (section 0, step 4).

## What does not change

The 28 bones and their rest lengths, the sockets, the seat heights, the twenty saved build fields and their order, the ten core bodies' foot contacts, every id, and the frames, times and loop flags of rig 12's 139 clips. Checked by
`node tools/check.cjs` in the kit (`nothing lost`, `golden`, `stow`, `tavern`).

## 1. The kit

**Global** `CharacterIso13`, revision `13.0`, file tag `v13`, preset table `CAST10`, person rows `builds/presets.json`, face marks on, numbers exported: the same shape as `CharacterRigKit.Rig12`.

**Load order** (`tools/load.cjs` is the working copy). An add-on wraps `definePoses`, so it must come after the rig and before the poses:

| # | File in `Art/` | Holds | Clip list | Rig 12's was |
|---|---|---|---|---|
| 1 | `characterIsoRig13.js` | the rig | `ANIMS` | `rig12/Art/` |
| 2 | `characterIsoRig13.castPalette.js` | the cast's ramps | none | `rig12/Art/` |
| 3 | `characterIsoRig13.keyed.js` | loads, line, ladder, deck roll | `KEYED.clips` (20) | `rig12/Art/` |
| 4 | `characterIsoRig13.stow.js` | landing and stowing a fish | `STOW`, `VERSION` 1.3.0 | `rig12/stow/Art/` |
| 5 | `characterIsoRig13.tavern.js` | tavern life | `TAVERN.clips` (38), `VERSION` 1.2.0 | `rig12-tavern-clips/Art/` |
| 5b | `characterIsoRig13.kitchen.js` | Hubert at the range: `stirPot`, `tasteSpoon` | `KITCHEN.clips` (2), `VERSION` 1.0.0 | added with pull request 1970. The game loads it; `tools/load.cjs` and the kit's checks do not |
| 6 | `characterIsoRig13.tavernHold.js` | the draft's closed hold | `TAVERN_HOLD.clips` (12) | a draft |
| 7 | `characterIsoRig13.closing.js` | the stall display carry | `CLOSING.clips` (5) | a draft |
| 8 | `characterIsoRig13.life.js` | turning, waiting, talking, hungry and tired, children | `LIFE.names()` (61, with 9 to 11) | new |
| 9 | `characterIsoRig13.helm.js` | the helms, the row, the tiller | in `LIFE.names()`; the five carried rows are in `ANIMS` | rig 10's contracts |
| 10 | `characterIsoRig13.dance.js` | the waltz and the two-hand turn | in `LIFE.names()` | new |
| 11 | `characterIsoRig13.work.js` | wharf, shop, two people | in `LIFE.names()` | new |
| 12 | `characterIsoRig13.poses.js` | the pose library, **last** | | `rig12/Art/` |
| 13 | `characterIsoRig13.weather.js` | winter and rain clothes, on a bake host after the ramps and builds | none | `rig12/Art/` |

`Art/tavernProps.js` and `Art/lifeProps.js` stand alone. `lifeProps.js` is for the kit's own pictures: the game draws its own crate, bucket, fish and line. Its `DIMS` are the sizes the hands were set on; compare them with the
game's (crate 0.50 x 0.40 x 0.35 m; box 0.30 x 0.24 x 0.24; broom 1.32 long; shop sign 0.30 x 0.20; cleat 0.26 long, 0.09 high; big crate 0.56 x 0.95 x 0.42; bucket 0.26 high with a 0.12 bail).

**Code that names rig 12 and needs a rig 13 twin**, all under `Assets/_Project/Code/Tools/Editor/RigBaking/`:

- `RigCatalog.CharacterKit.cs` and `RigCatalog.TavernProps.cs`: the catalog entries.
- `CharacterRigKit.cs`: `Rig13` and its place in `All`.
- `CharacterClipAddOn.cs`: `Stow`, `Tavern`, `Keyed` for 13, and new ones for rows 6 to 11. `TakenClipsJs` is where a set can be left out of a bake (see the cost below).
- `CharacterPersonRows.cs`: reads `builds/presets.json` as it stands; the rows are head size and stance, as rig 12's were. The four new person fields fall to their defaults there.
- `CharacterSkinAssetBaker.{Variants,Tavern,TavernProps,Weather,Keyed,SeatedHelm,RowStroke,SeatSteps}.cs`: the kit constants; `Keyed` and the seated-helm restamp name `CharacterIso12` or `CharacterRigKit.Rig10` in the text.
- `CharacterOutfits.cs`: outfits on rig 13 (section 3).
- The builder contract (`CharacterBuilderContractBaker.cs`): six new haircuts (section 3).

**Tests that need twins or a widened list:** `CharacterRig12KitTests`, `RigCatalogAssemblyTests`, `CharacterOutfitsTests`, `WeatherOutfitTests`, `TavernClipPropsTests`, `TavernClipsIntakeTests`, `CharacterSkinBakeGuardTests`, `SeatedHelmContractTests`, `RowStrokeContractTests`,
`KeyedCharacterTests`, `TavernStageTests`, `TavernCounterStepTests`, `FootstepAudioTests`.

**Files for them:** `gameplay/characterIsoRig13.<preset>.gameplay.json` (ten: the bare rig and its poses, 79 clips with every pin, as rig 12's `gameplay/` was), `data/clips.v13.json` (the clips the add-ons bring: frames, holds, contacts, partners, and the speed on every body), `data/options.v13.json`,
`data/shading.v13.json`, `builds/presets.json`, `SHA256SUMS.txt`. The pins of an add-on's clips on another body come from the rig itself, `C.pinsOf(C.evalClip(clip, C.uOf(clip, frame), C.buildOf(build)))`, as the bake reads them. The ten `builds/<preset>.v13.json` exports are 8 MB each and are not
committed; `node tools/check.cjs --builds <folder>` writes them.

## 2. The walk: change this first

On land the game does not play the walk's feet as drawn. `WalkCycle` (`Assets/_Project/Code/Core/Iso/WalkCycle.cs`) takes the stride from frame 0, the lift from frame 2 and the flat soles from `idle`, and then places both boots itself: a flat sole on a round arc from
print to print. That holds the feet to the ground at any speed, which is right, but it **throws away the part rig 13 redrew**: the heel that peels up behind, the low swing with the toe trailing, the heel that lands first.

What rig 13 gives it as it is: the same stride (0.516 m a step on the fisher) and a lower lift (0.091 m, was 0.136; 0.053, was 0.115, on nan), so the marching is less.

What is asked for: let the swing and the stance take their **sole pitch and height from the clip** at the same phase, and only the ground position from `WalkCycle`. The clip has them on every frame, and its feet hold still at its own speed to 0.5 mm, so at that speed the two agree.
Without this change the new walk will look like a softer rig 12 walk and not like the pictures in `renders/`.

Also:

- `FootPlants.IsStepClip` knows a step clip by a name that starts with `walk` or `run`. `walkSlow`, `walkNod` pass. **`hungryWalk`, `wornWalk`, `schoolWalk`, `displayCarryWalk`, `crewCarryWalk`, `crewCarryBack`, `skip`, `chaseRun`, `chaseFlee` do not**: no footstep sound and no held feet until they are listed.
- A clip that travels states its speed on **each body** (`speed_mps` in the sidecars and pins, `speed_by_body` in `data/clips.v13.json`). Move the person at that speed or scale the clip to the speed; never let them differ.
- `carryBucketWalk` and `carryParcelWalk` stated one `travel` for everyone (1.032 m a loop), right for nobody: the feet stride as far as the body's own walk does. Rig 13 keeps `travel` as it was and adds `pins.travel.speed_mps`, the true speed on each body. Use that.

## 3. People, clothes and the creator

`data/people.v13.json`: 43 rows. `build` is the twenty saved fields, `person` the kit's own fields beside them:

| Person field | Values | Rig 12 had it |
|---|---|---|
| `headSize`, `stance` | as rig 12 | yes |
| `footwear` | `auto`, `rubber`, `work`, `shoes`, `sneakers`, `redboots`, `yellowboots` | no |
| `eyeHeight` | `low`, `mid`, `high` | no |
| `eyeSpacing` | `close`, `mid`, `wide` | no |
| `mouthHeight` | `low`, `mid`, `high` | no |

- An outfit took its base preset's person row before 1938. These rows give every villager their own, and `CharacterOutfits` now lays a person row for each villager.
- **The eight at Heron View are proposals.** The game draws them on a core body in that body's clothes and takes only the head, haircut, beard, eye shape and person fields from these rows (`CharacterOutfits.InstallPeople`). For Odile Marchand, Claudette Boudreau and Marie Gallant it also keeps the core body's age, height, weight and build. So these eleven will not look quite like the kit's pictures, and the likeness check was not made on them as the game draws them.
- `was` says what a row changes from rig 12's: head, cut, beard or eye shape only. `agreed` (two people) is a change of clothes the director allowed on 2026-12-23, as `[old, new]`.
- **Where those two still have their old colours in the game.** A test compares every villager's clothes on rig 13 with the shared table, so change the table and not rig 13 alone:
  - Dougie's apron, orange to white: his row in `docs/art/rigs/villager-outfits-kit/outfits.json`, the comment over his row in `CharacterOutfits.cs`, and `ApronCol` in `VillagerBuilds/DougieMacNeilBuild.asset`. It is paint laid on at run time and needs no bake.
  - Lionel's cap, rust to white: his row in `CharacterOutfits.cs`, his row in `outfits.json`, `HatCol` in `VillagerBuilds/LionelCormierBuild.asset`, **and a bake of his skin**, all in one change. The asset alone turns `VillagerOutfitsRefreshTests` red. His winter toque is a garment of its own (`weather.js`) and stays rust.
  - `outfits.json` is read by the villager outfits kit too, and that kit's `bake.cjs` **has not run since #1938**: `lib/rig.cjs` takes rig 10's hash from `CharacterContract10`, which holds rig 13's there, and `lib/cast.cjs` does not know the new builds of Sam and Lucie Landry. No C# test reads the audit or the sheets it makes, so they can wait until the kit is mended.
- `fidgets` names the idles each person falls into. `weather` holds the four pupils' winter and rain outfits; grown-ups go by the weather add-on, which now dresses everyone.
- **Creator:** six haircuts appended (`pigtails`, `braids`, `perm`, `chignon`, `mullet`, `curly`), three face steppers, footwear. Do **not** offer the skins `deep_light` and `ebony_light`: they are kept only because ids are append-only.
- Seven of the nine skins are rig 10.3's ramps exactly; `olive` and `ebony` are the two warmer ones (section 0). Run-time recolouring (`CastFigureColours`) needs no new skin row.

### The player's haircut, face and footwear (agreed, not made yet)

The creator offers whole bodies and colours. A haircut, an eye height or a mouth is **shape**, and the game's bodies are baked shapes, so choosing one needs a baked piece for each choice before there is anything to save. The director agreed to keep the player's
choices when the creator is worked on. The creator was worked on (what it already has was made better: colours, names, random, undo), and these four fields were **left out on purpose**: saved today, they would be choices no one can see, and a saved id is there for good.

The smallest step that would be real:

- Bake haircuts and faces as small patches on a body, the way the weather clothes are (`CharacterAttireDef`). Two bodies first, Fisher and Cutter, both bare-headed; five haircuts and three eye shapes are about 28 patches. Then the three steppers.
- In the same change, and not before: person options in the contract, recipe version 2, save 34 (`docs/adr/0070` keeps that number for the next change of shape) with its migration and an old-save test. `eyeHeight`, `eyeSpacing`, `mouthHeight`: appended ids, each falling back to `mid`.
- **Footwear better goes with the clothes.** Boots are already something the player owns, wears and saves (the feet slot). Work boots, shoes, sneakers and coloured boots as garments need no new saved field.

`headSize` and `stance` are not saved either. Villagers need no save change: their rows are data.

## 4. New clips: what each needs from the game

Frame numbers, holds, and places in metres are in `CLIPS.md`. On every frame `pins.life` carries `phase`, `contact` (what each palm is on), `props` (the thing's grip point and attitude, and `held`), and where it applies `shared`, `heading_deg`, `speed_mps`, `seat`, `wall`, `desk`, `shelf`, `edge`, `cleat`.

| Clips | The game must |
|---|---|
| `turnRight`, `turnLeft` | hold the drawn facing at the **old** heading while it plays (the clip turns the figure itself, `heading_deg` by frame), then set the heading 90 degrees on and play `idle`. For an eighth of a turn, keep swapping the picture |
| `leanWallIn`, `leanWall`, `leanWallOut` | stand the person facing away from a wall whose face is 0.30 m behind the feet point |
| `sitWait` | a seat top at 0.44 m, as `sitIdle` |
| `lookSea`, `warmHands`, `nudgeStone`, `wave`, `pointWay` | play once from `idle` frame 0 and return to it. `pointWay` points **35 degrees to the right** of the facing, so the face stays with the one who asked and the arm is clear of the body: stand the person so that the way lies there. `lookSea` looks ahead: face the water. The stone goes with the toe from frame 5; the game may leave it out |
| `walkNod` | one loop in place of one loop of `walk`, on the same foot |
| `peckish`, `yawn` | once in a while at the first stage of hunger and tiredness, standing still |
| `hungryIdle`, `hungryWalk`, `wornIdle`, `wornWalk` | replace `idle` and `walk` at the second stage. The two walks are set down at nine tenths of the walk's speed (0.901), which is the game's own 10 percent. When both are true, play the worn pair |
| `drive_helm_*`, `astride_helm_jet_ski`, `row_oars` | re-pin `rig10/seated-helm.contract.json` and `rig10/row-stroke.contract.json` for rig 13 (they pin the rig's and the poses' hashes), then `BakeSeatedHelmsCli` and `BakeRowStrokeCli` on the rig 13 skins. State names, frames and numbers are rig 10's |
| `tiller_helm_dory`, `_back`, `tiller_swing_dory` | seat the operator at (0.30, -1.665) on the stern bench, boards at 0.091 m. `tiller_swing_dory` is not played but **posed**: frame k is the engine at -18 + 6k degrees. The engine turns 32 degrees each way and a seated arm holds the grip only from **18 to starboard to 24 to port**: hold the drawn tiller inside that, or the hand comes off it |
| `crateUpToWharf` with `crateTakeFromBoat` | the edge 1.25 m above the deck and 0.62 m ahead of the lifter; the taker at (0, 0.84, 1.25) from the lifter, facing back. One clock. The crate is the lifter's to frame 9 and the taker's from frame 7. The hands were set for that height and no other: offer it when the tide has the deck within about a hand (0.1 m) of it, and ask for a second height if that is too seldom |
| `lineCatch`, `lineMakeFast`, `lineLetGo` | the line reaches the hands on frame 5; the cleat is at (0.03, 0.40, 0.09) from the feet; on `lineLetGo` the line leaves the hand after frame 12 |
| `sweep` | draw the broom from `props[0].from` to `.to`, head along `.wide` |
| `turnSign` | the card at (0.06, 0.44, 1.42) from the feet, on its string; it turns with the hand on frames 4 to 9 |
| `stackShelf` | a shelf at 1.34 m, the box down at frame 8, 0.50 m ahead |
| `fishPass`/`fishTake`, `bucketPass`/`bucketTake`, `swapLoads` | the second person at 0.94, 0.96 and 0.94 m, facing the first; both clips on one tick. Between `hand.on` and `hand.off` both hold the thing: draw it once, from `shared` |
| `crewLift`, `crewCarryIdle`, `crewCarryWalk` with `crewCarryBack`, `crewSet` | two people 1.69 m apart facing each other, one crate between them, 0.5 m/s. The one going backward plays `crewCarryBack`. Turn the pair as one thing about the crate |
| `skip`, `chaseRun`/`chaseFlee`, `chaseTag`/`chaseCaught` | children only. The chased runs 0.66 m ahead. The tag starts on frame 0 of a loop and takes one loop; the hand lands on frame 3; then they may change places |
| `poolDown`, `poolLook`, `poolUp`, `throwStone` | children only. The pool's edge 0.25 m ahead. The stone leaves the hand after frame 7 |
| `schoolWalk` | the bag at `props[0]`, its strap through the three points of `strap` |
| `deskRead`, `deskWrite`, `deskHandUp` | a seat at 0.32 m, 0.12 m behind the feet point; a desk top at 0.54 m from 0.06 to 0.42 m ahead. Feet are on the floor at that size and at no other: make the school desks to it. `deskHandUp` may wait on frames 4 and 5 for as long as the hand stays up |
| `display*` | the stall display, as the draft wrote it |

## 5. The dance

Before 1938, and still for the second couple (`TavernDanceCircuit`, `DanceCircuitMath`, `NpcDanceActivityDef`, `tavern_band.st_peters.asset`) a couple stands side by side 0.62 m apart and goes round an oval of 0.65 by 1.25 m, six loops of two bars to a lap. The waltz replaces that arrangement:

| | Waltz | Two-hand turn |
|---|---|---|
| Clips | `waltzLead`, `waltzFollow` | `twoHandTurn` for both |
| Length | 12 beats, 4 bars, 48 frames at 227 ms (10.9 s) | 6 beats, 2 bars, 24 frames |
| Turn | a quarter turn a bar, clockwise | half round in a loop, to the left |
| Travel | a quarter of a circle of radius 1.25 m in a loop, counter-clockwise: 0.49 m a bar, 0.18 m/s; once round in 4 loops, 43.6 s | none |
| Between the two | 0.61 m ahead and 0.16 m to the side, middle to middle | 0.63 to 0.77 m |
| In and out | `waltzStart*`, `waltzEnd*`, 2 beats | `twoHandTurnStart`, `twoHandTurnEnd`, 2 beats |

How to play the waltz:

- **One spot, one facing, one clock.** Draw both dancers at the couple's middle with the same facing. The clips stand each of them off it. Do not add a hold gap.
- Put the middle on the circle at one of eight places, 45 degrees apart, facing along it. In a loop, move the middle as `DANCE.middle(beat)` says and **hold the facing**. At each wrap turn the facing 90 degrees to the left and play on. The steps were set down on that path: any other radius or a turning facing makes the feet slide.
- Two couples start opposite one another and stay 2.5 m apart. No turn pace, downbeat drive, sway or rise from the band asset may be added: they are in the clip.
- **Who is in front:** sort the two by `pins.life.at`, turned by the facing: the one lower on the picture is in front. `DANCE.front(clip, frame, dir)` says the same (`lead`, `follow` or `either`). It changes hands about once a loop at every heading.
- The start plays on the spot from each dancer's own place, so walk them there first (`pins.life.at` on frame 0). The evening should be cut to whole loops, so the end follows frame 47.
- The feet reach 1.67 m from the circle's middle, and a boot's length beyond. The St Peters floor is 3.9 m by 2.56 m at the depth scale, about 3.9 by 4.0 on the ground: it fits, with nobody standing on it.
- Let the second couple dance the two-hand turn in the middle or at a corner, so two couples never match.

If the game keeps its own circuit for now, the draft's hold (`danceHold*`, 24 frames, turning on one spot) drops into it more easily, but it does not travel by itself, and that was the complaint.

## 6. What it costs

A rig 12 skin asset is about 6 MB in the project for about 1,850 frames, so roughly 3 KB a frame for each body. By that measure, **an estimate and not a bake**: the common set (226 frames) adds about 0.7 MB to each body; the player with everything but the children's and draft clips
about 2 MB. Measure it on the three trial bakes before going on.

To spend less, in this order: leave out the draft's hold (192 frames; the waltz does its work); bake hungry and tired (64) for the player only; bake each job set only for the people who do that job, through `TakenClipsJs` or a list for each skin.

Skins stay inside the limits: 503 to 874 faces, at most 26 of 32 tone slots.

## 7. Order of work in the editor

1. Compile with the catalog entry and `Rig13`; run the kit and catalog tests.
2. Bake `fisher`, `nan` and `boy` from rig 13 beside their rig 12 skins, and look at a plate at St Peters at noon and before sunset, standing and in mid-stride. **This is the gate:** the kit's own pictures are flat-lit and the game's are not. Look hardest at the hair's lit crown, the eyes on dark skins and the skirt.
3. Change `WalkCycle` (section 2) and look again with people walking.
4. Move villagers in batches with their person rows; the four pupils together.
5. Bake the helms and the row, sit on every one of the four hulls and row the dory; then move the player.
6. The dance, then the job sets.

## 8. To check in the game, because it could not be checked here

- Everything under the game's light, fog and night tones, and every picture at the game's own zoom.
- That a hand meets the game's own crate, bucket, oar, wheel, counter and door. Here it meets the kit's stand-ins and rig 10's contract numbers.
- The size of a baked skin, and the frame rate with a full tavern.
- That blinks and `CharacterFigureLife` sit right on the new faces.
- The deck levels on a moving boat. Their clips are rig 12's, untouched.

## 9. Faults found on the way, not mended here

- `rig12/SHA256SUMS.txt` is short of three files added after it was written (`Art/WeatherOutfits.md`, `Art/characterIsoRig12.keyed.js`, `Art/characterIsoRig12.weather.js`), so rig 12's own check fails today.
- Rig 12's keyed carry clips hold shorter people off the floor (5 to 9 cm on several bodies, 37 cm on the children), and some of their palms stop short of the load. Rig 13's copy puts the feet right on every body; the palms (20 to 84 mm short with a bucket on some grown-ups) are as they were.
- `carryCrateWalk` still has rig 12's own legs, a short heavy step with the foot lifted high. It is right in its feet and speed and was left alone.
- Children cannot reach the rungs of `ladderUp` or the bucket's bail as those clips are keyed. Do not give them to children.
