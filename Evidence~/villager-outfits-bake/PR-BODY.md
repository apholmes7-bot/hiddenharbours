## What & why
The villagers' own outfits now reach the villagers in the engine. All 25 designed outfits are baked (a visual and a mesh skin each), each villager's build wears its outfit, and a named, idempotent layer-refresh step (`VillagerOutfits`) is ready to re-point the placed villagers in St Peters and Nine Mile Creek. The step has only been dry-run; neither scene file is changed in this PR. The outfit rule still holds: an outfit changes clothes, never the person. `bottom` (the lower garment) now counts as clothes.

**Backlog item:** villager outfits, follow-up to the outfit kit
**Pillar(s) served:** P3 Living Working Coast
**Owning role:** art-pipeline

### What changed
- `CharacterOutfits.All`: 25 villager entries, clothes only (garment, bottom, hat, outfit, shirt, hatCol). Each keeps its base preset's person, so `CharacterOutfitsTests.EveryOutfit_AnswersItsFields_AndKeepsItsBasesBody` holds.
- `bottom` is clothes, not the person. It is out of that test's protected list, and a comment gives the reasons:
  - the rig draws it as the lower garment of a top;
  - the creator offers it as a clothes choice;
  - the clothing schema has a `bottom` field.

  Every other field in the list is still pinned. The kit's own bake plan agrees.
- **Hector Bernard wears the `drab` ramp.**
  - The host installs it (`CharacterOutfits.CastRamps`) into the rig's palette and options. The pinned rig file is not edited, and a test proves the file does not contain it.
  - `drab` is cast-only: `CharacterBuilderContractBaker.CastOnly` now holds `(outfit, drab)`, so the creator refuses it for the player and allows it for the cast. The test covers both cases.
  - The axis-ramp pin goes from 69 to 70, re-counted from the bake. The rig's 24 wardrobe keys stay pinned; the wardrobe test removes `drab` by name.
- Person colours: where a build keeps a hair or trim colour its base does not have, `CastFigureColours` paints it over the outfit at run time, using `CharacterBuilder.TryRepaint`. Only person materials (skin, hair, eyes, trim) are repainted, and a test checks this.
- Ids are append-only. The outfit keys stay out of `CharacterBuildsBuilder.Presets`. `VillagerOutfitBuilds()` links each existing `VillagerBuilds/<Name>Build.asset` (same id and GUID). `CastMapping` names the outfit key for every placed villager, Marguerite, Hector and Claudette included.
- `CharacterVisualLibraryBuilder`: an outfit's fallback sheets come from its base kit's own folder.
- Data:
  - 25 visual defs and 25 skins, each with its identity fixtures.
  - The 25 builds name their outfit's preset and visual.
  - Seven boat skippers point at their outfit visuals: Leo Arsenault, Yvette Doiron, Marie Gallant, Ross MacDonald, Celeste Bernard, Alma Boudreau and Dan Peters.
  - The NPC defs for Hector, Marguerite and Claudette change only their `Build` line.
- **Tiller bench, girth rule** (`RowingPoseSolver`, `OutboardTillerStation`, `TillerStationConfig`):
  - When the tiller bar or either arm would pass inside a broad figure's body, the figure slides along the bench, away from the tiller, by the least amount that clears it.
  - The slide is capped by `TillerStationConfig.GirthSlideMaxMeters`: 0.06 m on the dory and both punts. The cap is data, at most 6 cm.
  - A figure that clears at no slide does not move. The base bodies sit exactly on the station point, and `HeSitsOnTheBench` still asserts that exactly.
  - For dressed skins the test asserts the pelvis is within the cap, along the bench only (nothing across it), and still on the bench.
  - No change to the grip, any mesh or any clip.
- **Kept off the tiller or the oars** (`CharacterSkinDef.KeptOffTheTiller` / `KeptOffTheOars`): the bake writes these flags from two lists in `CharacterOutfits`.
  - Still clipping at the 6 cm cap, so kept off the tiller: Angus Gillis, Rene Chiasson, Wendell Arsenault and Celeste Bernard.
  - The slide clears only about 0.5 mm of the clip per cm it moves. At the cap they still clip by 0.3 to 5 cm.
  - The game is told by the flag: `DeckRiderVisual.TrySeatedHelm` refuses the seated tiller for such a skin, and he takes the standing helm.
  - Kept off the oars: Claudette Boudreau. Her right forearm comes 1.2 cm from her torso at the oars' rest. `StanceForMode` gives her the balance stance instead of the oars.
  - A test pins the flags on every skin against the lists, and checks that no base body is ever kept off.
  - The tiller and oars sweeps skip the flagged skins: 4 at the tiller, 1 at the oars.
- Layer refresh `VillagerOutfits` (`StPetersLayerRefresh.VillagerOutfits.cs`, runner `VillagerOutfitsRefresh`, menu `World > Villager Outfits (dry run)`):
  - For each placed villager whose build wears an outfit, it re-points the `IsoCharacterSprite` visual and the renderer's first cell.
  - It adds or removes `CastFigureColours` as the build needs.
  - Nothing else is touched, and a second plan is empty.
- Seated tiller pose: when the shoulders turn to make room for an arm, the head turns back by the same angle, so it keeps looking into the turn.

### Dry run (not applied)
| Scene | Step | Documents edited / added | Who |
|---|---|---|---|
| St Peters | `VillagerOutfits` (IslandInhabitants) | 5 / 1 | Marguerite LeBlanc, Eileen Doiron, Junior Poirier, Rose MacIsaac; Marguerite gets the person-colour component |
| St Peters | `VillagerOutfits` (AuntGinny) | 1 / 0 | Aunt Ginny |
| St Peters | keepers step, re-planned | 3 / 1 | Alban Doucet |
| Nine Mile Creek | `VillagerOutfits` (CreekPeople) | 2 / 0 | Wendell Arsenault, Hector Bernard |
| Nine Mile Creek | boat-gear keeper | 2 / 1 | Lionel Cormier |
| Nine Mile Creek | fishing-gear keeper | 1 / 0 | Bernadette Pitre |

Odile Marchand is not placed in either scene, and neither are Monique, Angus, Theresa, Dougie, Rene, Paul or Claudette.

## How I tested
- Full EditMode suite: 26,042 total, 25,982 passed, 37 failed, 23 skipped. Of the 37, 36 are the known tests that need a graphics device in batch mode (interior and facet render plates, waterline acceptance). The other one is the keepers scene test, listed under "Open". The tiller self-clip test now passes on every hull.
- Focused run over the touched tests: 1,105 total, 1,101 passed, 4 skipped.
  - Covered: tiller, oars, seated-helm contract, landing-stow, clip-state map, outfits, creator contract, def identity.
- New tests:
  - `CastRamps_PaintInTheHost_AndTheRigFileIsUntouched`;
  - `KeptOffASeat_IsWhatTheBakeWroteOnTheSkin_AndNeverABaseBody`;
  - the creator refusing `drab`;
  - the girth checks in `TillerStationTests` (the cap is data, the slid figure stays on the bench, it moves only along the bench and away from the grip, and a rower gets no slide);
  - `VillagerOutfitsRefreshTests`, as before.
- Count pins, re-counted from the data:
  - The skin folder holds 37 skins: 10 presets, Basil, Hubert and 25 villagers.
  - `CharacterClipStateMapContentTests`, `LandingStowClipsTests` and `SeatedHelmContractTests` go from 30 to 37 skins.
  - The seated-helm frame count goes from 720 to 888.
- `BasilOutfitTests`: the Hector check now asserts that he wears his own outfit (`charskin.hector_bernard`), not the skipper's and not Basil's. The Basil check reads the skipper skin directly.
- Long skirts seated: Marguerite LeBlanc, Odile Marchand and Alma Boudreau pass every seated, tiller, oars and landing-stow check.
  - Close plate: `tiller/tiller-long-skirts-seated.png`.
  - The skirt does not stretch between the knees; the lap reads as cloth over the thighs.
  - Each hem shows a 2 to 3 pixel strip of skirt colour just below the dory's bottom edge, under the transom. The plain-trousered figures do not show it. See "Open" below.
- Engine line-up (`VillagerOutfitsLineupPlatePlayTests`, opt-in): St Peters at noon. All 25 villagers plus Basil and Hubert stand on the wharf deck, all drawn as meshes.
  - `lineup-game-zoom.png`: the game's own zoom.
  - `lineup-row-a-3x.png` and `lineup-row-b-3x.png`: each row at 3x.
- Tiller sheet (`VillagerTillerPlatePlayTests`, opt-in): `tiller/tiller-before-after-girth.png`.
  - Three rows: before, after the head change, and with the girth rule. The three long skirts are added at the bottom.
  - Fisher and Alban Doucet sit. Angus, Rene and Wendell stand at the helm, kept off the tiller.

### Look-alikes, as they now read
- The old packer group is gone. Marguerite (cream top, purple skirt), Odile (teal coat and skirt, straw hat), Claudette (white shirt, green apron, dark cap) and Celeste (straw hat, canvas apron) each read as their own figure.
- Hector reads apart in olive drab oilskins.
- **Wendell / Lionel:** both wear a dark coat and a red cap; they read alike at 1x.
- **Odile / Marie:** both wear teal. A long coat with a straw hat against coveralls; they separate at 3x.
- **Bernadette / Dan:** both wear mustard tops. A blue cap against a grey cap; close at 1x.
- **Celeste / Hubert:** both wear canvas aprons. A straw hat against grey hair.
- **Ginny / Rose:** a red apron against a maroon one, both over a long skirt; close at 1x, apart at 3x.

### Open (not fixed here)
- `StPetersKeepersTests.TheScene_HoldsExactlyTheKeepersTheirStepWouldWrite_AndTheInteractorTalksToThem` stays red until the scene step is applied. `VillagerOutfitsRefreshTests` applies the dry run in memory and proves the keepers step then has nothing left to write.
- On the outboard dory the standing-helm fallback has no grip of its own. Angus, Rene and Wendell stand amidships with their hands out at wheel height, not on the tiller. It reads as standing, not steering.
- The girth slide is solved each frame from the steer angle, so a broad figure may shift by up to the cap as the tiller swings. A fixed slide per skin, its worst case over the sweep, would remove that.
- The long skirts' hem strip below the dory's bottom edge (above).

## Definition of Done
- [x] Meets the item's acceptance criteria (all outfits in the engine without weakening the outfit rule for the person)
- [x] Obeys the ten project rules
- [ ] Tests pass locally: every test passes apart from the 36 that need a graphics device and the one keepers scene test listed under "Open"
- [x] `Data/` changed: content validation passes
- [x] No stray files; new binaries are LFS-tracked
- [x] Docs updated (outfit kit README and audit)
- [x] Leaves a working, playable build (the scene step is not applied, so the scenes draw as before)

## Notes for reviewers
- `RowingTargets` (Core) gains the tiller bar end and the girth cap and direction; `CharacterSkinDef` (Core) gains the two kept-off flags. Both are additive.
- No save-format change.
