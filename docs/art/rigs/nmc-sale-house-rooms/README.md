# Nine Mile Creek: rooms for the three houses for sale

Room pictures for the three modest houses the player can buy in Nine Mile Creek:
- the saltbox on Shore Lane;
- the centre-gable house;
- the hip-roof bungalow.

Each house has a kitchen, a bathroom, a bedroom and a main room, plus whatever halls, stair and back rooms its plan needs.

They are drawn the way main's cottage rooms are (`Interiors/Rooms/Interior_sageCottage.png` and the rest):
- **Same rig:** main's own room rig (`village-return/houses-kit/Art/interiorIsoRig.js`), run through the same chain the editor's Bake Interiors runs.
- **Eight facings:** cell *i* shows dir (8 − *i*) mod 8.
- **Open dollhouse:** the two walls facing the camera are dropped, partitions are cut at 1.15 m, and there is no ceiling.
- **Crop and pivot:** each cell is cropped to the union of its eight renders plus 1 px. The pivot is the floor centre.
- **Look:** the rig's own flat tones, with no dither and no keyline.
- **Furniture:** main's own furniture. Every piece is a `PropIso` entry from `interiorPropRig.js`, the one catalogue main's rooms are furnished from. Carpets are the cottage pass's own flat carpet.
- **What this kit adds:** no furniture, only each house's floor plan (see "What had to be added").

This folder writes no scene, prefab, C# or Def, and changes no shared rig file. How the sheets go into the game is in `IMPORT-LIST.md`.

## Files

| File | What it is |
|---|---|
| `plans/*.json` | One plan per house: the footprint, the rooms (name, rectangle, floor), the partitions with their doorways, the stair foot, and the furniture (which `PropIso` piece stands against which wall). The centre-gable house has two boxes: the main block and the back-kitchen ell. |
| `lib/roomPlan.js` | Turns a plan into the plan object the shared cottage pass draws. It uses the pass's own schema: partitions, props, stair and floors. Each piece goes against its named wall, at the nearest slot clear of doorways, the stair and other pieces, in the way `cottagePlan` places its furniture. |
| `bake.cjs` | Writes `sprites/`: one sheet per box (`Interior_<key>.png`) and one sidecar per house (`NmcRooms_<House>.json`). |
| `contact_sheets.py` | The review sheets: `review/sheet_rooms_1x.png` (main's sage cottage room, then each house's eight facings) and `review/sheet_rooms_4x.png` (each house's kitchen, bathroom, bedroom and main room at 4x). |

Run from the repository root (Node 18+ with built-ins only; the sheets need Pillow):

```bash
node docs/art/rigs/nmc-sale-house-rooms/bake.cjs
```

```bash
python3 docs/art/rigs/nmc-sale-house-rooms/contact_sheets.py
```

The bake takes about 7 s.

## How the plan reaches the shared rig

- **The problem:** the shared cottage pass (`houses-kit/Art/coastalPass.js`) furnishes every cottage from one fixed plan: kitchen at the back, parlour at the front, one partition.
- **The fix:** `bake.cjs` hands it this house's plan instead. It does this at load time, in memory, with five small text replacements in that file (`PATCHES` in `bake.cjs`). Each one must match exactly once, or the bake stops.
- **What the replacements do:** use the plan when `opts.nmcPlan` is given; lay a floor band per room; let a band stop short of the side walls; lay the plan's carpets in place of the fixed front-room carpet.
- **Without a plan:** the pass runs exactly as before.
- **The footprint:** each box gets its own rig type with its exact width and length (`InteriorIso.TYPES`), so the room is the house's real size.
- **The ell's doorway:** the ell's outside door is moved to its west wall, into the dining room, by the shell entrance rule the rig already follows.

## What had to be added

- **Furniture: none.** Every piece is one of main's.
- **Floor plans:** one per house (`plans/`), as data.
- **Two swaps from the pieces first chosen:**
  - **Standalone rug → cottage carpet.** `PropIso`'s rug weaves its pile as a one-pixel checker, which the 12-05 ruling forbids. The rooms lay the cottage pass's flat carpet instead, as main's cottages do.
  - **Piano → writing desk.** The piano's front panel is a gold one-pixel checker, so the centre-gable parlour has main's writing desk instead.
- **A no-lone-pixel pass.** Any opaque pixel with no neighbour of its own colour takes the commonest colour round it. The rig leaves a few one-pixel knobs and taps. The pass clears 96 such pixels on the saltbox sheet, 260 on the centre-gable main block, 68 on its ell and 119 on the bungalow, and records the counts per cell in the sidecars (`lonePixelsCleared`).

## Checked

- **Dots:** the repository's dot count (`tools/flat-tones/dots.cjs`) finds 0 lone pixels on all four sheets.
- **Checker cells:** what is left are single steps along diagonal lines: floorboard seams, stair rails, and partition and window edges seen at the diagonal facings. Main's sage cottage room shows the same. One three-cell patch sits on a diagonal window edge in the bungalow; the rig draws that edge so.
- **Required rooms:** every house has a kitchen, a bathroom, a bedroom and a main room. The bake refuses a plan without them, and each sidecar lists them (`required`).
- **Placement:** no piece is left unplaced (`warnings` is empty for every box). None covers a doorway, the stair foot or another piece.
