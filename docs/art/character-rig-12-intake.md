# Character rig 12 intake (rig 12.4, beside rig 10.3)

Rig 12.4 is the accepted character rig: rig 10.3 with head size and stance as **person data** beside the build,
a child's proportions by rule, six new clips, lifted ramps for the two darkest skins, new creator hair, beards and
greying, and a likeness check over the cast. The kit and its own record are in
`docs/art/rigs/character/rig12/README.md`. This page says how the game reads it and what is still to do.

Rig 10.3 is still the live rig. Nothing the player sees changes with this intake.

## What landed (no editor needed)

| What | Where |
|---|---|
| The kit, copied unchanged from the art branch (258 files; both SHA256SUMS files hold) | `docs/art/rigs/character/rig12/` |
| LF rule for its text files, so the sums hold on a CRLF checkout; PNG and GIF renders stay on LFS | `.gitattributes` |
| Catalog entry `characterRig12` (`CharacterIso12`, clockwise, no prerequisite) | `RigCatalog.CharacterKit.cs` |
| Kit `CharacterRigKit.Rig12` (revision 12.4, pass 12, file tag `v12`, preset table `CAST10`, face marks, exported numbers) | `CharacterRigKit.cs` |
| Its copy of the stow add-on, `CharacterClipAddOn.Stow12` (`CharacterIso12.STOW` 1.3.0, the same eight `carryStow_*` clips taken) | `CharacterClipAddOn.cs` |
| The person row each preset bakes with: `CharacterPersonRows`, called once by `CharacterSkinExtractor.Load9` when a kit has `PersonRowsFile` | `CharacterPersonRows.cs`, `CharacterSkinExtractor.V9.cs` |
| Three proposal skins named for the variant bake: `fisher`, `nan`, `boy` from rig 12, and a headless entry that bakes only those (`BakeRig12VariantsCli`) | `CharacterSkinAssetBaker.Variants.cs` |
| Contract tests (below) and the catalog snapshot | `Assets/Tests/EditMode/RigBaking/CharacterRig12KitTests.cs`, `RigCatalogAssemblyTests.cs` |

### The person row

The rig's own `BUILDS` hold every preset at the person defaults (`regular`, `plain`). The kit's build exports
and gameplay sidecars were written with the row in `builds/presets.json` (`builds.<preset>.person`): every preset
`big`, with its own stance (fisher plain, ginny easy, skipper folded, nan stooped, deckboss folded, packer easy,
cutter hips, hand easy, boy plain, girl easy). A bake that read the bare `BUILDS` would draw rig 12 at rig 10's
head and stance and still pass every check that only looks at the rig.

So `CharacterPersonRows.Install` lays each preset's row into a script host's copy of `BUILDS`, the way an outfit
is installed, and only into that host; the rig's file is untouched. It refuses a value the rig does not offer, a
retired id (`upright`, `pockets`), a file of another revision, or a preset with no row, and lays nothing on if any
of those is found. Rigs 9 to 11 have no person rows and are read exactly as before.

Person data never enters the saved character: `FIELDS` is still rig 10's twenty, same names, same order.

Measured with Node 24 on the rig itself (the same JavaScript the C# runs): with the rows laid on, the rig's own
`gameplay()` reproduces every clip pin of the committed sidecars of fisher, nan and boy at seven decimals; without
them, nan's `walkStooped` pins differ. Head size moves no socket, so the head-size check is the person-row test.

### What the tests pin

`CharacterRig12KitTests` (EditMode, no bake, no graphics device):

- the reader loads rig 12 with its stow copy, and one host holds one rig;
- the saved character is rig 10's twenty fields in rig 10's order, and the build key carries twenty;
- `headSize` and `stance` are person fields, not build fields;
- every option id rig 10 offers keeps its index in rig 12 (ids append only); `short` beard and the stances
  `upright` and `pockets` are not offered;
- rig 10's 28 bones (ids and parents) and every rig 10 clip's frame count and timing are kept; the six new clips
  are there;
- every `CAST10` preset is read with the person row its sidecar was written from, and every one is `big`;
- the committed sidecar clip pins of fisher, nan and boy replay on the host;
- a person row with a retired or unknown id is refused and changes nothing;
- the kit's text files match both SHA256SUMS files (renders are left out: a checkout without LFS objects holds
  pointers).

None of this has been compiled or run in Unity yet. The JavaScript expressions the tests evaluate were replayed in
Node 24 against the kit and all pass.

## Steps that need the editor

Run in order, on one checkout, with the editor closed at the end. Nothing here changes a shipped skin.

1. **Compile and import.** Open the project and let it import. Expect three changed and one new editor script
   (`CharacterPersonRows.cs`) and one new test file. Zero compile errors is the first gate: nothing above was
   compiled.
2. **EditMode, before any bake.** Run `HiddenHarbours.Tests.RigBaking.CharacterRig12KitTests` and
   `HiddenHarbours.Tests.RigBaking.RigCatalogAssemblyTests`, then the whole `HiddenHarbours.Tests.RigBaking`
   namespace: `Load9` now calls `CharacterPersonRows.Install` for every kit, and it must be a no-op for rig 10
   (the rig 10 guards and the skinned export tests must read as before). Check the filter ran a non-zero count.
3. **Bake the rig 12 proposal skins.** `-executeMethod
   HiddenHarbours.Tools.RigBaking.CharacterSkinAssetBaker.BakeRig12VariantsCli`. Expect the log line
   `[char-skin] CLI variant bake OK — 3 skins.` and three new assets with metas:
   `Assets/_Project/Data/Characters/SkinNext/fisher_rig12.asset`, `nan_rig12.asset`, `boy_rig12.asset`, ids
   `charskin.fisher_rig12`, `charskin.nan_rig12`, `charskin.boy_rig12`. Read from each log block: materials
   (the kit reports 26 at most over its proof cast; the limit is the 32 tones of `CharacterSkinDef.V9RampSlots`),
   the clips (they must include the six new ones, `idleStretch`, `idleCap`, `idleBounce`, `walkStooped`,
   `stanceIn`, `stanceOut`; the variant host does not load the stow copy, so no `carryStow_*`), and
   `usable = True`. Rig 11's two assets must not change.

   **Known art defect, read with a stand-in.** 12.4's `idleCap` shows the eyes `down` while the hand tugs the
   cap, and the face has no `eyes.down` group: the rig's own render draws no eyes on those frames, and the bake
   refused the clip. `CharacterRigKit.Rig12.FaceStandIns` reads `eyes.down` as `eyes.half` (the nearest state the
   face has); the guard reads the rig's rows the same way, and `CharacterRig12KitTests` fails once the art adds
   the group or stops showing the state, so the entry is dropped then. Ask the rig's author for one or the other.
4. **Ledger.** Append the three ids to the Def identity ledger in the form the ledger takes today (one
   `Fixtures/DefIdentityAdditions/<guid>.json` per new asset, `Type` `HiddenHarbours.Core.CharacterSkinDef`, the
   GUID from each new `.asset.meta`). Ids are append-only.
5. **EditMode, after the bake.** `CharacterSkinBakeGuardTests.EveryCommittedSkinDef_PinsTheRigsAsTheyAreToday`
   (it should report 5 proposal defs, each pinning the kit it names) and the Def identity tests.
6. **Plate (needs a graphics device, local only).** `Assets/Tests/PlayMode/Rig12TrialFigurePlatePlayTests.cs`
   (`StPeters_Rig12TrialFigures_ShippedBesideTrial`): each of fisher, nan and boy as shipped (rig 10.3) beside
   its rig 12 skin on the St Peters landing, at 12:30 and a quarter hour before sunset, standing and mid-stride,
   at game zoom (32 px per metre) and a 3x close-up. The trial skins are spawned only in this test; no shipped
   character changes. Look for the big head, the stooped stance on nan, the child proportions on boy, and the
   two dark skins on any cast member who wears them. PNGs go under `Evidence~/`, never committed.

There is no slice step: the cast are skinned meshes drawn live through the facet shader, not sprite sheets.

## Adopting rig 12 (later, after the plates are approved)

Not part of this intake. Each item changes what ships and needs the editor and a review of plates.

1. **Make rig 12 the live kit**: `CharacterSkinAssetBaker.LiveRig` to `CharacterRigKit.Rig12.CatalogKey`, re-bake
   the ten presets and every cast outfit (their `CharacterOutfits` rows move to `CharacterRigKit.Rig12`, and an
   outfit takes its base preset's person row unless it is given its own), and re-run every guard. The rig 10
   guards that name `Rig10` (export, golden, strips) need rig 12 twins.
2. **Ramps**: the builder contract (`CharacterBuilderContractBaker.Kit`) moves to rig 12, which lifts `deep` and
   `ebony` and appends 24 hair ramps (`jet`, `chestnut`, `strawberry`, `ash`, and `_g1`/`_g2` greying of ten
   colours). No existing key moves. Re-bake `CharacterRamps10.asset` and the builder contract.
3. **Person data in the game**: head size is `big` for everyone by decision, so it can stay a rule; stance and
   fidgets need a home on the villager's person row (not on `CharacterBuildDef`'s saved fields), sourced from
   `data/villagers.proposal.json`, which is a proposal.
4. **Elder walk**: `walkStooped` plants the feet at the walk's x0.58 (nan 0.591 m/s, old salt 0.656 m/s, from
   each sidecar's `walkStooped.speed_mps`). The game must move a stooped elder at that speed while it plays, or
   play `walk`. Set `RoutineDef.WalkSpeedMetresPerSecond` only when the clip ships, then run the routine content
   tests (slower walks can overrun their blocks).
5. **Cast outfit rows** from the likeness check, hair moved to person rows, and the creator options: see
   `Evidence~/character-rig-12-intake/IMPORT-LIST.md`, which also carries the open question on Armand Chiasson's
   trousers.
