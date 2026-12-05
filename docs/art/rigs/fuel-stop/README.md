# Fuel stop export and sheets

The four delivered files are pinned by FuelStopKitIntakeTests; `fuelStopRig.js` carries one later pass (below), the other three are unchanged. The H9 sibling
`fuelStopGameplay.js` adds the 17-kind export contract. It reads the rig's station and
footprint APIs; anchors and standing points turn by pi into SetPieceDef's model frame.
The authored composition at dir 4 therefore remains unchanged.

Run from the repository root, with Node 24:

```
node docs/art/rigs/fuel-stop/checks/check-kit.cjs
node docs/art/rigs/fuel-stop/checks/write-today.cjs Assets/_Project/Art/Sprites/NineMileCreek/FuelStop/fuelStop.today.json
node docs/art/rigs/fuel-stop/checks/bake-headless.cjs Assets/_Project/Art/Sprites/NineMileCreek/FuelStop/fuelStop.today.json <output-directory>
```

The driver serves the repository on loopback and launches headless Chrome with its own profile.
`H9_BROWSER` can select another Chromium executable. The page calls FuelStop.render directly;
the rig supplies its own pixel font. Canvas only assembles and encodes the returned RGBA.
Frames include their pivots and ink, in clockwise order (rig dirs 0,7,6,5,4,3,2,1), packed
under the existing 4096 import cap. The contract uses SetPieceSheetSlicer's field names.

One Def represents a kind. The seven shared kinds have stable prop ids; row ids identify
instances. barSign has no row and is retained as an unused kind. No Data asset or scene is
written by these scripts. The today writer refreshes gameplay sidecars with the source hash.

Phase B imports and slices the sheets and builds Defs on the existing route. It also authors
door and island collision geometry: the exported footprint is a bounding polygon, not a
walk blocker for a canopy lane or an enterable store. Empty colliders must not be mistaken
for completed scene collision. Light metadata identifies emitters; the three-state play
proof and runtime lighting remain Phase B work. The named scene patch consumes
NineMileCreekFuelStopPlan's validated 39 placements. The two gull perches use their own route.

The ruled service anchors are prices_read at the pylon base, buy_propane at the propane row,
and buy_ice at the ice box. SUPREME serves mixed; KERO serves stove_oil. DEF is drawn only.
No new stock, fee or price is introduced here.

## The look rules pass

`fuelStopRig.js` carries these changes and nothing else:

- The store's sign takes four gooseneck lamps over it (`GOOSE`).
- Every sign letter is one art pixel per font pixel (`LETTER`); no word is scaled.
- The station's name, CREEK SERVICE (`NAME`, ruled 12-05), is on the store's sign, the canopy fascia and the pylon.
  The pylon's price board is blank.
- A word starts on a whole pixel, and an unlit letter keeps one tone whatever shadow crosses it.
- The lit picture carries no dots (`flat`): a patch of `SPECK` pixels or fewer alone in its colour, or a fragment of
  `FRAGMENT` or fewer that is nowhere two pixels thick, is folded into its surroundings. Sign letters and lit glass are
  left as drawn. Ragged runs along a shadow's edge that join a larger patch are the shared lighting file's and remain.
- `FuelStop.lamps(kind)` and `FuelStop.boards(kind)` give every lamp's place and every blank board's corners, in the
  sidecar's model frame; `write-today.cjs` writes them into each sidecar as `lamps` and `blankBoards`, beside
  `gameplay` (which is unchanged, so the Defs stand).

Bounds, cells, pivots, crops, stations and anchors are as they were, so the committed import settings and Defs stay
valid: seen from straight behind (facing 0) the lamps stand hidden by the board and are not drawn, which keeps that
frame its size. All seventeen sheets were re-baked.

After any rig edit, in this order: `write-today.cjs`, `bake-headless.cjs` into an empty folder, copy the sheets and
`fuelStop.contract.json` over the committed ones, move the rig hash in `check-sheets.cjs` and
`FuelStopKitIntakeTests`, then `check-kit.cjs` and `check-sheets.cjs <folder> --pixels`. On Linux as root, point
`H9_BROWSER` at a wrapper that adds `--no-sandbox`.

## Review sheets

```
node docs/art/rigs/fuel-stop/checks/contact-sheet.cjs [before-ref]
```

writes `review/fuel-stop.contact.png` (every placed kind at facing 4, as the rig stood at `before-ref`, default
`main`, and as it stands, each on mid grey and on asphalt) and `review/fuel-stop.close.png` (the changed parts at
three times size). 