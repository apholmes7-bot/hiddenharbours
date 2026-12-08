## What & why
The villagers' own outfits now reach the villagers in the engine. All 25 designed outfits are baked (a visual and a mesh skin each), each villager's build wears its outfit, and a named, idempotent layer-refresh step (`VillagerOutfits`) re-points the ten placed villagers in St Peters and Nine Mile Creek. The step is applied to both scene files in this PR, as text patches; nothing else in either scene changes. The outfit rule still holds: an outfit changes clothes, never the person. `bottom` (the lower garment) now counts as clothes.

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
  - It paints from the ashore figure's own skin (`IsoCharacterFigureRenderer.SkinDef`). The presenter's `Skin` names only the figure aboard a boat, and is null for a villager who has only stood ashore. Reading it refused every placed villager with "No skin to paint", on any device.
  - `VillagerCastColoursPlayTests` loads each scene as the game does and checks the three villagers who carry person colours (Marguerite, Alban, Lionel): none logs a refusal and all three paint. It stands the player beside Lionel at noon, because his figure is only built once he is seen. It passes on a GPU and with `-nographics`. Against the old code it fails exactly as CI did.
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
- Layer refresh `VillagerOutfits` (`StPetersLayerRefresh.VillagerOutfits.cs`, runner `VillagerOutfitsRefresh`, menus `World > Villager Outfits (dry run)` and `(apply)`, batch entries `DryRunBatch` and `ApplyBatch`):
  - For each placed villager whose build wears an outfit, it re-points the `IsoCharacterSprite` visual and the renderer's first cell.
  - It adds or removes `CastFigureColours` as the build needs.
  - Nothing else is touched, and a second plan is empty.
- Seated tiller pose: when the shoulders turn to make room for an arm, the head turns back by the same angle, so it keeps looking into the turn.

### Applied to the scenes
| Scene | Step | Documents edited / added | Who |
|---|---|---|---|
| St Peters | `VillagerOutfits` (IslandInhabitants) | 5 / 1 | Marguerite LeBlanc, Eileen Doiron, Junior Poirier, Rose MacIsaac; Marguerite gets the person-colour component |
| St Peters | `VillagerOutfits` (AuntGinny) | 1 / 0 | Aunt Ginny |
| St Peters | keepers step, re-planned | 3 / 1 | Alban Doucet |
| Nine Mile Creek | `VillagerOutfits` (CreekPeople) | 2 / 0 | Wendell Arsenault, Hector Bernard |
| Nine Mile Creek | boat-gear keeper | 2 / 1 | Lionel Cormier |
| Nine Mile Creek | fishing-gear keeper | 1 / 0 | Bernadette Pitre |

Ten villagers re-pointed: six in St Peters, four in Nine Mile Creek. A second plan after applying is empty on both scenes. Odile Marchand is not placed in either scene, and neither are Monique, Angus, Theresa, Dougie, Rene, Paul or Claudette.

## How I tested
- Full EditMode suite, before the scenes were applied: 26,042 total, 25,982 passed, 37 failed, 23 skipped. Of the 37, 36 are the known tests that need a graphics device in batch mode (interior and facet render plates, waterline acceptance). The 37th was the keepers scene test, which waited on the scene step.
- Focused run after applying the scenes, on the latest main: 1,027 total, 1,023 passed, 0 failed, 4 skipped.
  - Covered: content validation, def identity, outfits, the villager-outfits step, tiller, oars, seated-helm contract, landing-stow, clip-state map, creator contract, Basil outfit, `StPetersKeepersTests` (5 of 5, now passing) and `RegionSeamAuditTests` (44 of 44).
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
- Villagers in place (`VillagersInPlacePlatePlayTests`, opt-in): each of the ten where its scene puts it at noon, with the player stood a step beside so an indoor villager is seen through the room's cutaway. All ten are drawn as meshes.
  - `in-place/in-place-sheet-3x.png`: all ten at 3x.
  - Retaken after the person-colour fix, together with the line-up: Marguerite's apron and Alban's red trim now show their own colours.
  - `in-place/<scene>-<name>-game-zoom.png` and `-3x.png`: one pair each.
- What reads badly in place:
  - Rose MacIsaac: maroon apron on the dark slate floor of her kitchen; low contrast, she reads as a dark shape.
  - Wendell Arsenault: dark coat on dark gravel; only his red cap carries him at 1x.
  - Junior Poirier: stands in tall grass at the field edge; the grass hides his legs.
  - Lionel Cormier and Bernadette Pitre: the counter hides each of them below the waist, so they read by cap and top alone. Lionel's red cap and dark coat read like Wendell's.
  - Marguerite, Eileen, Ginny, Alban and Hector read cleanly.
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
- On the outboard dory the standing-helm fallback has no grip of its own. Angus, Rene and Wendell stand amidships with their hands out at wheel height, not on the tiller. It reads as standing, not steering.
- Known limit: Alban Doucet shuffles slightly along the bench on the two punts as the tiller swings. He is the only figure that slides at all (on the dory nobody slides), by 0 to 3 cm with the steer. A fixed slide does not work for him: held at his worst case of 3 cm, the tiller passes up to 3 mm inside him at 6 to 8 degrees of steer.
- The long skirts' hem strip below the dory's bottom edge (above).

## Definition of Done
- [x] Meets the item's acceptance criteria (all outfits in the engine without weakening the outfit rule for the person)
- [x] Obeys the ten project rules
- [x] Tests pass locally: the focused run is green; the full suite's only failures are the 36 tests that need a graphics device
- [x] `Data/` changed: content validation passes
- [x] No stray files; new binaries are LFS-tracked
- [x] Docs updated (outfit kit README and audit)
- [x] Leaves a working, playable build (both scenes load and draw the ten in their outfits)

## Notes for reviewers
- `RowingTargets` (Core) gains the tiller bar end and the girth cap and direction; `CharacterSkinDef` (Core) gains the two kept-off flags. Both are additive.
- No save-format change.
