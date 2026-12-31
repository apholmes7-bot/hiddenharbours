# Intake: a place of your own, 1

**Ready to take in:** the camper outside (10 states), the camper inside (4 states) and six pieces for the lot. The other pieces in `pieces.json` are models only; their sheets follow.

## The sheets (`docs/art/rigs/a-place-of-your-own-1/sheets/`, described in `manifest.json`)
Eight cells, four across: cell k faces 45 k degrees clockwise from north, so cell 4 faces the player. All states of a piece share one cell and one pivot.
Beside a colour sheet there may be `_emit` (night light: source x 32 + strength 0 to 31; source 1 a window, 5 a lamp or fire) and `_snow`
(the house snow byte). States that shine or gather snow alike share one such file, and `manifest.json` names which.

| Sheets | Squares | Cell | Pivot rule | States | All states, uncompressed |
|---|---|---|---|---|---|
| `Camper_*` | 6 x 2 | 194 x 177 | middle of the squares, on the ground | rundown, clean, painted x 4, home x 4 | 12.05 MB |
| `CamperRoom_*` | 6 x 2 | 172 x 147 | **the camper's own** | musty, swept, warm, warm_lit | 3.28 MB |
| `FishRack_*` | 3 x 1 | 96 x 83 | same rule | empty, fresh, half, dry | 1.09 MB |
| `WoodPile_*` | 2 x 1 | 64 x 67 | same rule | fill0 to fill3 | 0.65 MB |
| `WorkBench` | 2 x 1 | 62 x 61 | same rule | one | 0.14 MB |
| `ChopBlock` | 1 x 1 | 42 x 51 | same rule | one | 0.08 MB |
| `CrateBarrel` | 1 x 1 | 40 x 43 | same rule | one | 0.07 MB |
| `RainBarrel` | 1 x 1 | 26 x 38 | same rule | one | 0.04 MB |

Only the camper's present state need be loaded: about 1.6 MB with its night and snow pictures.

`pieces.json` gives, for every piece, what blocks walking, where a person stands and faces, where goods go in and out, where a hand touches it, lamps and smoke.
Empty (`null`) means not set.

## The inside
- Put `CamperRoom` at the camper's own point and hide the camper: walls, floor and window line up. The floor is 0.68 m up, so a person inside is drawn 17 pixels higher.
- Walls between the player and the room are cut low, and there is no ceiling. Each heading is its own picture.
- Standing places are in `pieces.json` under `camperRoom`: bed, stove, sink, table, chest, door. The clear floor is about 2 x 1.2 m, room for one person.
- `warm_lit` is the evening: lamp on the table, fire in the stove.

## Things the game side should know
- The game already has a camper: the long one on Ginny's lot (`home.ginny_lot_camper`), with a room inside. This lot's camper is a shorter, 16 ft one, 6 x 2 squares with the drawbar.
  The long one's room does not fit it, so this one has its own.
- `NOW.md` puts new art on hold until the demo is done. This was asked for by the owner directly; it changes nothing in the game.

## Not drawn yet
- The door standing open is in the model (`door: 1`) but has no sheet.
- Snow on the camper is in its `_snow` sheets, but no winter picture has been looked at yet.

## Stand-ins in the review sheets
The strip of sea, the shore stones, the lane, the evening colour, the lamp pools and the smoke are drawn by the sheet, not by the game. The place itself is not a real spot on St Peters.
