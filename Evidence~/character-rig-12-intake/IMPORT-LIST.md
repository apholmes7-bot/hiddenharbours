# Character rig 12: the import list (updated 2026-12-08, from the art branch at ef9862384a, rig 12.4)

Replaces the local notes of 12-08 taken at 79b5d0bb (fifth review). What changed since those notes:

- Odile Marchand wears **rose**, not plum (plum is Marguerite LeBlanc's, of the same place).
- Vey Corren: **sky** shirt and an **oat flat cap** (`hat: flatcap`, `hatCol: oat`).
- Mara Fenwick: a **straw sun hat** (`hat: sunhat`, `hatCol: straw`).
- The `short` beard is **retired** (never saved anywhere; never to be offered or reused).
- Stubble is **one tone of the skin ramp** (`STUBBLE.tone`), the same on every facet and heading.
- The hat band is **mesh data** in the hat's own ramp, one tone down (`HAT_BAND`); nothing to paint.
- Claudette Boudreau's signature line is **plum** ("a plum quilted vest and skirt").

Open, not decided here: **Armand Chiasson's trousers.** The likeness check proposes moss (`likeness.changes.armand_chiasson`
in `data/villagers.proposal.json`: Basil and Armand share the skipper body, a jumper and charcoal trousers; denim, navy and
slate made him read as Angus or Rene). Locally he is a mustard jumper over charcoal trousers under a charcoal sou'wester.
The kit draws him charcoal (`armandBody`) and lists moss as a proposal only. The project lead decides.

## Done in this intake (no editor)

1. The kit is in the tree, unchanged: `docs/art/rigs/character/rig12/` (258 files; `SHA256SUMS.txt` 257 ok,
   `stow/SHA256SUMS.txt` 3 ok, on a CRLF checkout, after the `.gitattributes` LF rule).
2. Catalog entry `characterRig12`, kit `CharacterRigKit.Rig12` (the 32-tone rule as rig 10: `CharacterSkinDef.V9RampSlots`;
   the kit reports at most 26 materials over its proof cast, 25 over the villagers), its stow copy `Stow12`.
3. The bake reads the person rows: `CharacterPersonRows` lays `builds/presets.json` `builds.<preset>.person` into the
   host's copy of `BUILDS` (every preset `big`; stances as the sidecars). The per-face numbers (`sn`, `b`, material,
   `LONE` in the mesh) need no code: rig 12's faces carry the same fields as rig 10's and no new material name.
   `LONE_TONE` is a view rule and is **not** ported (it cannot be baked; adding it live would be a figure-shader change).
4. Proposal skins named: `fisher`, `nan`, `boy` from rig 12 (`BakeRig12VariantsCli`), to their own folder and ids.
5. EditMode contract tests: `CharacterRig12KitTests` (see `docs/art/character-rig-12-intake.md`).

## Needs the editor (this intake; in order, on one checkout)

1. Open and import: zero compile errors (nothing was compiled).
2. EditMode: `HiddenHarbours.Tests.RigBaking.CharacterRig12KitTests`, `HiddenHarbours.Tests.RigBaking.RigCatalogAssemblyTests`,
   then all of `HiddenHarbours.Tests.RigBaking` (rig 10's guards must read as before: `Load9` now calls the person-row
   install for every kit, a no-op without rows). Check each filter ran more than zero tests.
3. Bake: `-executeMethod HiddenHarbours.Tools.RigBaking.CharacterSkinAssetBaker.BakeRig12VariantsCli`; expect
   `[char-skin] CLI variant bake OK — 3 skins.` and `Assets/_Project/Data/Characters/SkinNext/{fisher,nan,boy}_rig12.asset`
   with metas; rig 11's two assets unchanged; each log block `usable = True`, materials under 32, the six new clips present.
4. Ledger: one `Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/<guid>.json` per new skin (`HiddenHarbours.Core.CharacterSkinDef`,
   ids `charskin.fisher_rig12`, `charskin.nan_rig12`, `charskin.boy_rig12`).
5. EditMode after the bake: `CharacterSkinBakeGuardTests.EveryCommittedSkinDef_PinsTheRigsAsTheyAreToday` (5 proposal defs)
   and the Def identity tests.
6. Plate (graphics device): the three rig 12 skins beside the shipped fisher, nan and boy on the St Peters landing, dawn,
   noon and dusk, standing and mid-stride (extend `NextIterationFigurePlatePlayTests` or add a sibling). PNGs to `Evidence~/`.

No slice step: the cast are skinned meshes, not sprite sheets.

## Adoption (after the plates are approved; each item needs the editor and changes what ships)

1. **Live kit.** `CharacterSkinAssetBaker.LiveRig` to rig 12; move every `CharacterOutfits` row to `CharacterRigKit.Rig12`;
   re-bake the ten presets and every outfit; rig 12 twins of the rig 10 export, golden and strip guards.
2. **Ramps, appended so no existing key moves** (builder contract kit to rig 12, then re-bake `CharacterRamps10.asset`
   and the builder contract):
   - `deep` lifted: `#45291a #5e3a24 #7a4f31 #966843 #b08055 #c89a69` (was `#301c12` .. `#b08055`);
   - `ebony` lifted, still the warm ramp: `#3d251a #573424 #724530 #93583e #b66d4c #d0825a` (was `#221a1a` .. `#8e7a70`);
   - hair, 24 appended: `jet`, `chestnut`, `strawberry`, `ash`, then `_g1` and `_g2` greying of `blond sand black brown
     auburn ginger jet chestnut strawberry ash` (`GREYING`: each tone 0.38 / 0.70 of the way to `grey`).
3. **Default hair `jet`** on the deck boss and wharf girl presets (also ferry, diver, swimmer among the archetypes): already
   in rig 12's `BUILDS`; it comes with the re-bake.
4. **Cast outfit rows** (outfits table `docs/art/rigs/villager-outfits-kit/outfits.json`, `CharacterOutfits`, the
   villager build defs, then a re-bake of each baked outfit's skin; a build's Preset and Visual move together):
   - Orrin Vale: `hatCol` teal (the row and `Data/Characters/Builds/OrrinValeBuild.asset` both still say oat).
   - Lionel Cormier: `hatCol` white (was rust).
   - Dougie MacNeil: `apronCol` rubber (was orange).
   - Alma Boudreau: `hatCol` (kerchief) teal (was navy).
   - Claudette Boudreau: `outfit` plum (was moss), and her signature line plum.
   - Vey Corren: `shirt` sky (was moss), `hat` flatcap, `hatCol` oat (a new hat needs an outfit bake: Vey stands on
     the deckhand body today).
   - Odile Marchand: `outfit` rose (was teal).
   - Mara Fenwick: `hat` sunhat, `hatCol` straw (a new hat: an outfit bake, as Vey).
   - Armand Chiasson: open (above).
5. **Hair colour to the person row**, out of the clothes row: Angus ginger, Alban salt, Lionel brown, Dan black, Mara grey,
   Tobin black, Elsi ginger, Orrin grey, Nella black, Vey black, Ione white, Pell sand.
6. **Person data in the game.** Head size: everyone `big` (decided), so it can be a rule. Stance and two fidgets per
   person: `data/villagers.proposal.json` and `data/people.proposal.json` are proposals; they need a home beside the
   build (never in the saved character's twenty fields; no save change). Ids, defaults and retired ids:
   `data/options.v12.json` `person`. When the transitions play (`stanceOut` before any clip outside the idle family,
   `stanceIn` after standing still): `people.proposal.json` `transitions`.
7. **Elder walk.** `walkStooped` plants the feet at the walk's x0.58: nan 0.591 m/s, old salt 0.656 m/s (each sidecar's
   `walkStooped.speed_mps`). Only when the clip ships: those speeds into each stooped elder's
   `RoutineDef.WalkSpeedMetresPerSecond`, then the routine content tests (slower walks can overrun their blocks).
8. **Creator options**, appended ids only: hair colours `jet chestnut strawberry ash` and the 20 greying steps; styles
   `fade shoulder receding thin`; beards `walrus curtain`. Never `short` (retired). The earlier hold on `receding` was
   "until fixed or retired"; 12.4 delivers it described and swept (`renders/proof/sweep.json`): confirm on the plate.

## For the project lead

- Armand's trousers (above).
- `lookAt()` assumes a level chest; on a stooped elder the head aims up to 7.9 deg off (the kit widened `AIM.bar_deg`
  to 9.0). The fix changes the numbers `lookAt()` hands the game for every build with a stance. Under one pixel at 32 px/m.
- Known and listed by the kit: `folded` seen from due east or west can read as carrying something; the packer at the
  unused `huge` head fails `look` by 1 px; Basil and Orrin fail `look` by 1 px at the head-turn limit (as in the outfit
  alone); lone lit pixels are not zero with the view rule off (`specks` in the two reports).
- Which presets to bake as proposals: this intake names fisher (player), nan (stooped elder) and boy (child).
