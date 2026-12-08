## What & why
The villagers' own outfits now reach the villagers in the engine. Eighteen of the 25 designed outfits are baked (a visual and a mesh skin each), each villager's build wears its outfit, and a named, idempotent layer-refresh step (`VillagerOutfits`) is ready to re-point the placed villagers in St Peters and Nine Mile Creek. The step has only been dry-run; neither scene file is changed in this PR. The outfit rule stays as it is: an outfit changes clothes, never the person.

**Backlog item:** villager outfits, follow-up to the outfit kit
**Pillar(s) served:** P3 Living Working Coast
**Owning role:** art-pipeline

### What changed
- `CharacterOutfits.All`: 18 villager entries. They are clothes only (garment, hat, outfit, shirt, hatCol). Each one keeps its base preset's person, so `CharacterOutfitsTests.EveryOutfit_AnswersItsFields_AndKeepsItsBasesBody` holds unchanged.
- Person colours: where a build keeps a hair or trim colour its base does not have, it is painted over the outfit at run time by a new component, `CastFigureColours`, using a new `CharacterBuilder.TryRepaint`. This covers Angus Gillis, Dougie MacNeil, Rene Chiasson, Alban Doucet and Lionel Cormier. Only materials whose paint rule reads skin, hair, eyes or trim are repainted, and a test enforces that.
- Ids are append-only. The villager outfit keys stay out of `CharacterBuildsBuilder.Presets`. `VillagerOutfitBuilds()` links each existing `VillagerBuilds/<Name>Build.asset` (same id, same GUID) and never writes a second asset under that id. `CastMapping` now names the outfit key for Aunt Ginny, Rose MacIsaac, Eileen Doiron, Junior Poirier and Wendell Arsenault.
- `CharacterVisualLibraryBuilder`: an outfit's fallback sheets now come from its base kit's own folder. Before this, outfits over the fisher body read an empty folder and came out with no sheets.
- Data:
  - 18 visual defs and 18 skins, with their identity fixtures.
  - The 18 builds now name their outfit's preset and visual.
  - Four boat skippers (Leo Arsenault, Yvette Doiron, Marie Gallant, Ross MacDonald) now point at their outfit visuals.
- Layer refresh `VillagerOutfits` (`StPetersLayerRefresh.VillagerOutfits.cs`, runner `VillagerOutfitsRefresh`, menu `World > Villager Outfits (dry run)`):
  - For each placed villager whose build wears a villager outfit, it re-points the `IsoCharacterSprite` visual and the renderer's first cell.
  - It adds or removes `CastFigureColours` where the build needs it.
  - Nothing else in the scene is touched, and a second plan is empty.
- Seated tiller pose (RowingPoseSolver): when the clear step turns his shoulders to make room for an arm, the head now turns back by the same angle about the vertical. The shoulders make room; the head keeps looking into the turn. This applies to every skin at the tiller and at the oars.

### Held, not baked (7)
- **Hector Bernard:** his outfit needs the cast-only `drab` ramp, which the rig and `CharacterRamps10` do not carry yet.
- **Marguerite LeBlanc, Odile Marchand, Claudette Boudreau, Celeste Bernard, Alma Boudreau, Dan Peters:** each outfit changes `bottom`, which the outfit rule holds to the base. Each needs either a base preset that already has that bottom, or a decision to widen the rule. The test is not edited here.

Until then, each of the seven wears their body exactly as before.

### Dry run (not applied)
| Scene | Villagers re-pointed | Colour components added | Documents edited / added |
|---|---|---|---|
| St Peters | 5: Aunt Ginny, Rose MacIsaac, Eileen Doiron, Junior Poirier by `VillagerOutfits`; Alban Doucet by the keepers step, re-planned with it | 1 (Alban) | 6 / 1 |
| Nine Mile Creek | 3 (Wendell Arsenault, Lionel Cormier, Bernadette Pitre) | 1 (Lionel) | 4 / 1 |

Alban stands under the light keepers' root, which the keepers step writes whole, so that step now carries `CastFigureColours` for a keeper whose build needs it, and the runner re-plans it. Placed villagers whose outfit is held (Marguerite, Odile, Hector) are untouched. Monique, Angus, Theresa, Dougie, Rene, Paul and Claudette are not placed in either scene.

## How I tested
- Full EditMode suite: 26,040 total, 25,977 passed, 40 failed, 23 skipped. Of the 40, 36 are the known graphics-device-only tests. The other 4 are open, see "Still red" below. The head-turn cases of `TillerStationTests` now pass on every skin, and the rowing tests are unchanged.
- New EditMode tests (`VillagerOutfitsRefreshTests`):
  - the step's edits on a synthetic scene, with every other document byte-identical;
  - a second plan is empty, and applying twice changes nothing;
  - a refusal when a villager has no body;
  - both real scenes plan cleanly and re-plan empty;
  - every villager outfit build repaints only person colours.
- Count pins re-counted from the data: the skin folder now holds 30 skins (10 presets, Basil, Hubert and 18 villagers), so `CharacterClipStateMapContentTests`, `LandingStowClipsTests` and `SeatedHelmContractTests` go from 12 to 30 (frames 288 to 720).
- The outfit kit's check passes in full.
- Engine plate (`VillagerOutfitsLineupPlatePlayTests`, opt-in): St Peters at noon. All 25 villagers plus Basil and Hubert stand on the wharf deck, and all 27 are drawn as meshes.
  - `lineup-game-zoom.png`: the game's own zoom.
  - `lineup-row-a-3x.png` and `lineup-row-b-3x.png`: each row at 3x.

### How they read in the engine (left to right)
- **Row A:** Aunt Ginny, Hector Bernard (held), Rose MacIsaac, Marguerite LeBlanc (held), Eileen Doiron, Junior Poirier, Monique Landry, Angus Gillis, Theresa Gillis, Dougie MacNeil, Rene Chiasson, Paul Landry, Alban Doucet.
- **Row B:** Odile Marchand (held), Wendell Arsenault, Claudette Boudreau (held), Lionel Cormier, Bernadette Pitre, Leo Arsenault, Yvette Doiron, Marie Gallant, Celeste Bernard (held), Alma Boudreau (held), Ross MacDonald, Dan Peters (held). After a gap: Basil, Hubert.

### Look-alikes, honestly
- **Four held villagers are the same figure:** Marguerite, Odile, Claudette and Celeste all still wear the packer body. Each has a white shirt, a khaki apron and a teal cap.
- **Hubert** (white shirt, canvas apron, grey hair) reads close to that packer group at the game zoom.
- **Wendell / Lionel:** both have a dark coat and a red cap; they read alike at 1x. **Leo** (navy oilskins, rust cap) separates.
- **Marie / Dan:** both are in teal coveralls (Dan is held on the fisher body).
- **Ginny / Rose:** red apron against maroon apron, both over a long skirt; they read close at 1x and separate at 3x.
- **Dougie / Monique:** they share the teal cap; the body colour separates them (orange oilskins against a red shirt and khaki apron). Dougie reads closer to **Junior** (red shirt, khaki) than to Monique.
- **Bernadette / Dan** and **Eileen / Claudette** read apart in the engine.
- Basil is unchanged (cream jumper, navy peaked cap). Hubert keeps the outfit main already carries.
- A walking islander crossed the row behind Paul and Alban during the capture.

### Still red (not fixed here)
- `StPetersKeepersTests.TheScene_HoldsExactlyTheKeepersTheirStepWouldWrite_AndTheInteractorTalksToThem`: Alban's build now wears his outfit, but the scene still holds his old visual until this step is applied. `VillagerOutfitsRefreshTests.TheRealScenes_PlanCleanly_AndASecondPlanIsEmpty` applies the dry run in memory and proves the keepers step then has nothing left to write.
- `TillerStationTests.NoSelfClip_HisArmsAndTheTillerStayOutsideHisBody_AcrossTheWholeSweep` (dory and both punts):
  - Angus Gillis and Rene Chiasson, on every hull: the tiller grip is up to 1.7 cm (dory) and 2.7 cm (punts) inside the torso, mostly near amidships.
  - Wendell Arsenault, on the dory and the punts; Alban Doucet, on the punts only, by under 0.1 cm.
  - The cause: with the tiller amidships, the grip sits at his waist, about 11.5 cm off his centreline. On the base bodies the trunk volume has a gap at the waist, between the top of the spine slab and the bottom of the chest. The grip passes through that gap. A life vest, a breton top or a coat is weighted to the spine and fills the gap, so its hull holds the grip.
  - Turning the shoulders up to 45 degrees and leaning back up to 20 degrees was tried; neither clears it. The intrusion is in the spine slab, right at the pivot of both moves. Shifting the pelvis 4 cm along the bench clears Alban but not the others.
  - The fix has to move either where he sits on the bench or the tiller grip, and the station's tests pin both. No clip changes, and the test is left as it is.
- Close plates of four of them at the dory's tiller, before and after the head change (`VillagerTillerPlatePlayTests`, opt-in): `tiller/tiller-before-after.png`.
## Definition of Done
- [x] Meets the item's acceptance criteria (outfits in the engine without weakening the outfit rule)
- [x] Obeys the ten project rules
- [ ] Tests pass locally: the new tests pass; 4 existing reds are listed under "Still red"
- [x] `Data/` changed: content validation passes
- [x] No stray files; new binaries are LFS-tracked
- [x] Docs updated (outfit kit README and audit)
- [x] Leaves a working, playable build (the scene step is not applied, so the scenes draw as before)

## Notes for reviewers
- `TryRepaint` is new in Core. `CastFigureColours` is a small run-time component in Art.
- No save-format change.
