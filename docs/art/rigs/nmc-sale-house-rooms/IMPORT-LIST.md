# Import list: rooms for the three houses for sale

Source art only. Nothing here is imported yet, and no scene, prefab, C#, Def or `Interiors.json` is touched. The import and the wiring are done locally, in the editor.

## The sheets

| House | Box | Sheet | Size | Grid (cols x rows of cellW x cellH) | Pivot px (Unity) | Offset (m) | Rooms |
|---|---|---|---|---|---|---|---|
| Saltbox on Shore Lane (`structure.nmc_shore_lane_6`) | `nmcShoreLaneSaltbox` | `Interior_nmcShoreLaneSaltbox.png` | 1970 x 620 | 5 x 2 of 394 x 310 | 197, 183 (0.5, 0.41) | 0, 0 | living room, kitchen, stair, bedroom, back passage, bathroom, mudroom |
| Centre-gable house (`structure.nmc_sale_house_centre_gable`) | `nmcCentreGable` | `Interior_nmcCentreGable.png` | 1830 x 584 | 5 x 2 of 366 x 292 | 183, 174 (0.5, 0.404) | 0, 0 | parlour, front hall and stair, bedroom, bathroom, dining room |
| Centre-gable house | `nmcCentreGableEll` | `Interior_nmcCentreGableEll.png` | 1392 x 176 | 8 x 1 of 174 x 176 | 87, 119 (0.5, 0.324) | −6.25, −1.5 | kitchen (the ell) |
| Hip-roof bungalow (`structure.nmc_sale_house_bungalow`) | `nmcHipBungalow` | `Interior_nmcHipBungalow.png` | 1736 x 686 | 4 x 2 of 434 x 343 | 217, 203 (0.5, 0.408) | 0, 0 | living room, hall, bedroom corridor, bedroom, small bedroom, kitchen, bathroom, utility room |

**Where they go:** `Assets/_Project/Art/Sprites/Interiors/Rooms/`, beside main's rooms.

**Import settings** (main's room sheets):
- 32 pixels per unit, point filter, no compression, sprite mode multiple;
- eight cells sliced at the sidecar's `cells[].rect`;
- custom pivot `pivotUnity` (the floor centre, not bottom-centre).

## Wiring, step by step (local)

1. **Not through Interiors.json.** `Interiors.json` is written by Bake Interiors and must not be hand-edited, and the editor's room set has no way to give the rig a floor plan. Treat these as pre-baked sheets, the way Ginny's painted upstairs is: register each sheet against its shell by data, not through Bake Interiors. To re-bake them, run this kit's `bake.cjs`.
2. **Facings.** Cell *i* shows dir (8 − *i*) mod 8, as main's rooms. The town buildings stand at dir 4, so the walk-in uses cell 4.
3. **Registration.**
   - Each box's sidecar gives `doorPx` per cell: the outside doorway's threshold, projected from the plan. Lay that point on the shell's door anchor.
   - For the main boxes it equals the rig's own door anchor (`rigDoorAnchorPx`).
   - The ell's doorway is on its west wall, into the dining room. The ell is laid at `offsetMetres` from the main block's floor centre; per cell, `offsetPx` is where its pivot falls from the main block's pivot.
   - The main block's east wall is drawn without that doorway. At the facings that show it, it is the far wall, and the ell stands behind it.
4. **Furniture.** It is drawn into the sheets, as in main's cottages. The sidecar lists every piece (`furniture`: `PropIso` name, era, room, metres, facing, size) and every carpet. For the Y-sorted furniture sprites main adds on top (`StPetersInteriors.FurnishingsFor`), main's five standalone pieces (bed, table, chair, dresser, sea chest) can stand at the same spots.
5. **Kitchens and bathrooms.** Each sidecar lists `stations` in `RoomFixturePlan` terms: kind (Stove, KitchenSink, PrepCounter, Fridge, Bath, Toilet, BathroomSink), room, metres in the room frame, and the wall it backs onto (Front, Left, Back, Right). These are the spots where the usable appliances go, on top of the drawn ones.
6. **Rooms and doorways.** Each sidecar records the room rectangles (`rooms`), the partitions as drawn (`partitions`) and the doorways kept clear (`doorways`), all in metres. Per cell, `roomsPx` gives each room's box in cell px, for hit areas or room names.

## Not verified here

There is no editor in this environment, so none of this has been seen in the game:
- slicing, pivots and the 32 pixels-per-unit scale;
- registration against the town shells;
- the ell's offset;
- Y-sorting with the player.

ADR 0060 plans to move houses to meshes one by one. These are sprite rooms, like main's houses today.
