## What & why
Every villager in St Peters and Nine Mile Creek gets an outfit of their own, as data: an audit of who wore what (32 exact
look-alike pairs before, none after), 25 villager builds with stable ids (one per changed or new villager, one file each),
10 NPCs pointed at their own build, and a node kit that writes the data, the audit and the review sheets and checks them.
Nothing on screen changes yet: each build still stands on the body that villager wears today, and the cut of each outfit
is an editor bake that is still owed (see Notes).

Brought up to date with main in this pass:
- Hubert Gaudet (The Dory & Lantern) came to main with his own baked outfit (`char_build.hubert`, `charskin.hubert`).
  He keeps it; the draft's second build for him (`char_build.hubert_gaudet`, never shipped) is dropped.
- The kit reads the rig hash from the character contract instead of a copy (main's rig moved on), and strips comments
  before reading the outfit table (a comment between Basil's and Hubert's entries ran one into the other).
- The outfit check now names which outfits the editor's outfit bake can take as they stand (13) and which it cannot (12).

**Backlog item:** ruling: every villager wears an outfit of their own (Basil keeps outfit A)
**Pillar(s) served:** P3 Living Coast
**Owning role:** art-pipeline

## How I tested
- `node docs/art/rigs/villager-outfits-kit/checks/check-outfits.cjs`: all PASS (rig pin, scale, uniqueness, creator
  reach, colour rulings, cast-only ramp, data current, ids, builds valid, no orphans, NpcDef rewires, look rules: alpha
  0/255, no keyline colour, no dither, no speckle, no outline, scale 1; sheets current and LFS-stored; audit current).
- Full EditMode suite in the editor: 26,053 tests, 25,993 passed, 37 failed, 23 skipped. 36 of the reds are the known GPU-only renders (FullMeshInteriorRender 21, HullWaterlineAcceptance 7, IsoFacet* 6, BoatInteriorMeshSpikeRender 1, CharacterSkinFacetPass 1); the 37th, `AssetMetaGuidTests.EveryMeta_HasExactlyOneGuidLine`, read another folder's files during the run and passed 13/13 when re-run alone with `VillagerBuildContentTests` (6/6), `CharacterOutfitsTests` (3/3), `BasilOutfitTests` (4/4) and `HeronViewCatalogTests` (1/1).
- Line-up of every villager in the designed outfit, idle and walk, named, at 3x:
  `Evidence~/villager-outfits/villagers-lineup-3x.png`.

## Definition of Done (check all; see coordination.md §3)
- [x] Meets the item's acceptance criteria for the data and the audit; the visible change waits on the bake (Notes)
- [x] Obeys the ten project rules
- [x] Tests pass locally (see above; reds named)
- [x] If `Data/` changed: content-validation test passes
- [x] No stray files (`Library/`, builds, secrets); new binaries are LFS-tracked
- [x] Docs updated in this PR (`docs/art/villager-outfit-audit.md`, the kit's README)
- [x] Leaves a working, playable build (no scene, no save format, no runtime code touched)

## Notes for reviewers
- **No save format change, no scene change.** Data under `Data/Characters/VillagerBuilds`, 10 `NpcDef.Build` fields, one
  EditMode test file, identity fixtures, docs and the kit.
- **Still owed before anyone looks different in the game** (the kit's README, Owed 1):
  - The editor's outfit rule (`CharacterOutfitsTests.EveryOutfit_AnswersItsFields_AndKeepsItsBasesBody`) holds every baked
    outfit to its base's hair, trim colour and bottom. Eleven designed outfits change one of those (Marguerite LeBlanc,
    Angus Gillis, Dougie MacNeil, Rene Chiasson, Alban Doucet, Odile Marchand, Claudette Boudreau, Lionel Cormier, Celeste
    Bernard, Alma Boudreau, Dan Peters); Hector Bernard's olive drab needs a ramp the rig does not ship yet. Thirteen bake
    as they stand.
  - `CharacterBuildsBuilder` writes `char_build.<key>` into `Data/Characters/Builds` for every outfit key, which would
    clash with the villager build of the same id: the builder must move the villager build in place instead.
  - St Peters and Nine Mile Creek hold each placed villager's figure in the scene, so a baked outfit reaches them through a
    layer-refresh step per region; the seven boat skippers change with the data alone.
- Hubert Gaudet's kept outfit (apron over trousers, bare head) shares its cut with the creator's cutter body, one of the
  four bodies being removed; the check lists it as an open decision rather than a failure.
- Look-alikes worth an eye at game distance: see the line-up; Dougie MacNeil (orange apron, teal cap) and Monique Landry (orange oilskins, teal toque); Bernadette Pitre and Dan Peters (ochre top, blue-grey legs, bucket hat); Eileen Doiron and Claudette Boudreau (moss skirt, white top); Lionel Cormier, Wendell Arsenault and Leo Arsenault (dark body, red cap); Aunt Ginny and Rose MacIsaac (red and wine pinafores).
