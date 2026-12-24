# Catch storage 1: what the game side has to do

The kit is `docs/art/rigs/catch-storage-1/`: 615 pictures and masks in `sheets/`, 108 files of faces in `held/`, and `manifest.json` with every file's
size, cell, pivot, layout, look, step and whether it replaces a picture (**R**) or is new (**N**). Made and checked with plain Node only.
**No game test, no editor and no import has been run.**

## 1. Replace by name

| Files | Go to (under `Assets/_Project/Art/`) |
|---|---|
| `Bucket_pail_*.png` (R 13, N 76), `Hod2_*.png` (R 6, N 12) | `Fishing/Storage/` |
| `LaidTool_clam_bucket_*.png` (R 2, N 3) | `Fishing/Iso/LaidTools/` |
| `CarryFishTray_*`, `CarryClamTote_*` (R 48), their looks `CarryLobsterCrate_Part/Full*` and `CarryLobsterCrateOpen_*` (N) | `Sprites/DeckGear/Carry/` |
| `DeckTray_*`, `DeckCrateOpen_*`, `DeckCrateStack` (N) | a place of your choice; `DeckCrate.png` stays as it is |
| `Appliance_chestFreezer*.png` (R 2) | `Resources/Appliances/` |
| `codFlake.png`, `herringSticks.png` (R), `_bare` (N) | `Sprites/Wharf/Decor/` |
| `PalletGmaFishTotes_*` (R 16) | `Sprites/Wharf/Pallets/` |
| `sf_*` (R 7, N 1) | `docs/art/rigs/shop-fittings-1/pictures/`, the rooms' kit |
| `snow/` | the snow masks' folder |

**The carry pictures are trimmed,** and a tail or a claw over the rim makes some of them larger than today's: take size and pivot from the manifest, not from the old meta files.

## 2. Code, tests and bakers

1. `CatchStorageSheetSliceTests.cs` turns red for any file in `Fishing/Storage/` it does not know: add slicer and test rows for the new pail and hod sheets.
2. Stop the old bakers from writing the old pictures back: `CatchStorageBaker.cs` (pails), `CatchPass2StorageBaker.cs` and `tools/flat-tones/bake-catch-pictures.cjs` (hod).
3. `codFlake.recipe.json` and `herringSticks.recipe.json` hold the sheet's hash: renew both. `tools/rig-recipes/nmc-flat-decor.cjs` would write the old sheets back.
4. `CatchFillMath.BucketGroupFor` and the picture list of `BucketFillPresenter.cs` know three looks: teach them the thirteen. Until then `fish`, `shell` and `crust` are fair for their whole group.
5. A mixed load, advice: show the mixed look from about a third of the second kind; below that, the look of the commonest.
6. `LaidToolDef.cs` knows empty and shellfish: add mussels, fish and crabs.
7. Held pail: bake the meshes from `held/pail_*.json`. No dark line (`RigMeshExtractor.cs` asks for one today).
8. A look for the hod, the tray, the tote and the crate; import the crate's part and full. **Two sets to choose from:** `CarryLobsterCrate_Part/Full` has its lid on, the catch seen through the slats; `CarryLobsterCrateOpen_Part/Full` is the same crate carried without its lid, the lobsters or crabs in plain sight. The open one reads far better.
9. Deck tray: eight facings or the mesh; `_ice` when there is ice in it, `DeckTray_Lid` for the lid. `DeckContainerPresenter.cs` shows one upright picture for every heading today.
10. Neighbours' crate: `crateOpen_*.json` on the pot boats, `DeckCrateOpen_*` at the landing, `DeckCrateStack` where two stand.
11. Lying fish in the freezer, on the board and in crates: column 0 of `Fish_<sp>_deck.png` only. The other columns are a fish in mid flop.
12. `CookingStationFoodPresenter.FilletFor` makes a plain blob: use `Fillet_<cod, whitefish, mackerel>_raw` and `_cooked`.
13. The freezer sheets are baked by the game from `applianceIsoRig.js`: take the new bed (`lib/cold.cjs`) into that rig, or its tests turn red.
14. Wet pail: `_wet` for crab, lobster and shell looks.
15. Snow: `FoliageSnowBridge.cs` finds a mask by the picture's name when the scene loads, and in St Peters only for names it knows. Teach it these names, and things that are carried about.
16. A bare flake and bare sticks for wet days and winter.

## 3. Things noticed

- **Two dark specks on the old cod flake's wood** (its posts showing between the slats) are today's own pixels. The wood was not to be touched, so they stay.
- The two large fish in the market's front window, one grey and one orange, are still the old shapes. They belong to the window's slab (`stage`), which is not among the seven pictures replaced here. They need a pass of their own.
- `herringSticks` can not be drawn bare by its own rig. The kit makes that one change in memory; an option in the rig would be better.
- **Sizes against capacity.** The fish tray counts 12 fish and is 0.80 m long. A middle cod of the new kit is 30 pixels, 0.94 m: it does not fit in at all, and is drawn slantwise with its tail over the end. Twelve herring lie in it easily, twelve cod do not. See the open question.

## 4. Decided

- A light cod may stand head down in the pail, its tail out.
- The neighbours' crates: open at the hauler, shut when stacked.
- The mixed look shows from about a third of the second kind (step 5 above).

## 5. Open question

**Should a fish's size count toward what fits?** Today a tray takes 12 fish of any size. It changes numbers in the game's data, so it is not decided here. The kit's advice: yes, later.
