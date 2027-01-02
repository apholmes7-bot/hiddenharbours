# Intake: a place of your own, 1

**Ready to take in:** the camper outside (10 states) and inside (4 states), every piece that is set down on the lot, and everything that is cleared off it.

## The sheets (`docs/art/rigs/a-place-of-your-own-1/sheets/`, described in `manifest.json`)
Eight cells, four across: cell k faces 45 k degrees clockwise from north, so cell 4 faces the player. All states of a piece share one cell and one pivot.
Beside a colour sheet there may be `_emit` (night light: source x 32 + strength 0 to 31; source 1 a window, 5 a lamp or fire) and `_snow`
(the house snow byte). States that shine or gather snow alike share one such file, and `manifest.json` names which.

| Piece | Squares | Cell | States | One state | All states |
|---|---|---|---|---|---|
| `camper` | 6 x 2 | 194 x 177 | rundown, clean, painted x 4, home x 4 | 1.57 MB | 12.05 MB |
| `camperRoom` | 6 x 2 | 172 x 147 | musty, swept, warm, warm_lit | 0.96 MB | 3.28 MB |
| `fishRack` | 3 x 1 | 96 x 83 | empty, fresh, half, dry | 0.30 MB | 1.09 MB |
| `workBench` | 2 x 1 | 62 x 61 | only | 0.14 MB | 0.14 MB |
| `crateBarrel` | 1 x 1 | 40 x 43 | only | 0.07 MB | 0.07 MB |
| `rainBarrel` | 1 x 1 | 26 x 38 | only | 0.04 MB | 0.04 MB |
| `woodPile` | 2 x 1 | 64 x 67 | fill0, fill1, fill2, fill3 | 0.16 MB | 0.65 MB |
| `chopBlock` | 1 x 1 | 42 x 51 | only, billet, split | 0.08 MB | 0.25 MB |
| `mower` | 1 x 1 | 42 x 51 | only, rusty | 0.08 MB | 0.16 MB |
| `sawBuck` | 2 x 1 | 64 x 58 | empty, stem, sawn | 0.14 MB | 0.42 MB |
| `scythe` | 1 x 1 | 48 x 56 | only | 0.10 MB | 0.10 MB |
| `pots` | 2 x 1 | 60 x 59 | only | 0.14 MB | 0.14 MB |
| `netRail` | 3 x 1 | 94 x 94 | only | 0.34 MB | 0.34 MB |
| `bed` | 3 x 1 | 96 x 70 | bare, sown, potato / carrot / cabbage x s1, s2, s3, ripe | 0.26 MB | 3.59 MB |
| `henHouse` | 2 x 2 | 83 x 87 | only, eggs | 0.28 MB | 0.55 MB |
| `washing` | 3 x 1 | 92 x 107 | bare, hung | 0.38 MB | 0.75 MB |
| `fireRing` | 1 x 1 | 33 x 33 | out, lit | 0.01 MB | 0.01 MB |
| `tableBench` | 2 x 2 | 78 x 60 | only, laid | 0.18 MB | 0.36 MB |
| `pathStones` | 1 x 1 | 36 x 25 | a, b, c | 0.03 MB | 0.10 MB |
| `fence` | 1 x 1 | 34 x 41 | white, pine, silver | 0.05 MB | 0.14 MB |
| `fenceCorner` | 1 x 1 | 34 x 40 | white, pine, silver | 0.05 MB | 0.13 MB |
| `fenceEnd` | 1 x 1 | 34 x 39 | white, pine, silver | 0.05 MB | 0.13 MB |
| `gate` | 2 x 1 | 112 x 92 | white_shut, white_open, pine_shut, pine_open, silver_shut, silver_open | 0.39 MB | 2.04 MB |
| `lampPost` | 1 x 1 | 28 x 65 | only | 0.08 MB | 0.08 MB |
| `stall` | 2 x 1 | 66 x 86 | bare, set | 0.22 MB | 0.43 MB |
| `toolRack` | 2 x 1 | 64 x 78 | only | 0.19 MB | 0.19 MB |
| `boatTrestle` | 4 x 2 | 118 x 89 | empty, boat | 0.40 MB | 0.80 MB |
| `flowerTub` | 1 x 1 | 24 x 30 | only | 0.03 MB | 0.03 MB |
| `shedSmall` | 5 x 4 | 194 x 182 | shut, open | 1.62 MB | 2.96 MB |
| `shedRoomSmall` | 5 x 4 | 178 x 164 | day, lit | 1.11 MB | 2.00 MB |
| `storeShelf` | 2 x 1 | 68 x 87 | empty, low, half, full | 0.23 MB | 0.90 MB |
| `storeHooks` | 1 x 1 | 44 x 70 | empty, low, half, full | 0.12 MB | 0.47 MB |
| `storeBins` | 2 x 1 | 66 x 67 | empty, low, half, full | 0.17 MB | 0.67 MB |
| `storeSalt` | 1 x 1 | 46 x 54 | empty, low, half, full | 0.09 MB | 0.38 MB |
| `storeChest` | 1 x 1 | 44 x 47 | shut, empty, low, half, full | 0.08 MB | 0.39 MB |
| `square` | 1 x 1 | 48 x 32 | free, fits, no, stand | 0.05 MB | 0.19 MB |
| `string` | 1 x 1 | 34 x 24 | only | 0.03 MB | 0.03 MB |
| `stringStake` | 1 x 1 | 34 x 24 | only | 0.03 MB | 0.03 MB |
| `stringCorner` | 1 x 1 | 34 x 24 | only | 0.03 MB | 0.03 MB |
| `stringEnd` | 1 x 1 | 34 x 24 | only | 0.03 MB | 0.03 MB |
| `stump` | 1 x 1 | 48 x 38 | whole, half, loose, gone | 0.07 MB | 0.26 MB |
| `stoneBig` | 1 x 1 | 48 x 38 | whole, half, loose, gone | 0.07 MB | 0.26 MB |
| `stoneSmall` | 1 x 1 | 34 x 27 | whole, half, loose, gone | 0.04 MB | 0.13 MB |
| `rottenFence` | 3 x 1 | 100 x 83 | whole, half, loose, gone | 0.32 MB | 1.20 MB |
| `oldNet` | 2 x 1 | 62 x 45 | whole, half, loose, gone | 0.11 MB | 0.40 MB |
| `rustBarrel` | 1 x 1 | 42 x 42 | whole, half, loose, gone | 0.07 MB | 0.26 MB |
| `stoneHeap` | 1 x 1 | 34 x 25 | only | 0.03 MB | 0.03 MB |
| `grassTall` | 1 x 1 | 46 x 40 | whole | 0.01 MB | 0.01 MB |
| `grassMid` | 1 x 1 | 47 x 27 | whole | 0.00 MB | 0.00 MB |
| `grassLow` | 1 x 1 | 48 x 19 | whole | 0.00 MB | 0.00 MB |
| `grassCut` | 1 x 1 | 37 x 23 | loose, gone, gone_b, gone_c | 0.00 MB | 0.01 MB |
| `grassBack` | 1 x 1 | 37 x 22 | bare, sprout, thin, mown | 0.00 MB | 0.01 MB |
| `alder` | 3 x 2 | 137 x 148 | whole, half, loose, gone | 0.08 MB | 0.31 MB |
| `bramble` | 3 x 2 | 96 x 65 | whole, half, loose, gone | 0.02 MB | 0.10 MB |
| `brush` | 3 x 1 | 102 x 62 | loose | 0.02 MB | 0.02 MB |

Memory is uncompressed, night and snow pictures included; all of it together is 39.2 MB. The pivot is the middle of the squares, on the ground; its pixel is in `manifest.json`.
`camperRoom` uses the camper's own pivot.

Only the camper's present state need be loaded: about 1.6 MB with its night and snow pictures.

`pieces.json` gives, for every piece, what blocks walking, where a person stands and faces, where goods go in and out, where a hand touches it, lamps and smoke.
Empty (`null`) means not set.

## What is cleared away
- **Nothing turns into goods by itself.** The steps are `whole`, `half`, `loose`, `gone`. In `loose` the thing is out of the ground or cut, and lies there as itself until somebody carries it off.
  Only then does the game show `gone`: a bare patch, a hole, yellowed grass or stubble.
- `stoneHeap` and `brush` are the same stones and alders after they were carried to a corner. They are pictures of a heap, not a store of goods.
- **One picture for every heading:** grass, alder, bramble and the brush heap, as with all the land plants. The stump, stones, fence, net and barrel have eight.
- A cut alder lies toward the west of its own squares, however the lot is turned. It reaches 0.7 m past them.
- `pieces.json` says what blocks walking. For the plants, `blocksIn` names the steps in which it does; `gone` never blocks.
- **Grass:** cut goes to `grassCut` `loose` (hay lying), then to one of three stubbles, `gone`, `gone_b`, `gone_c`, so the ground does not repeat.
- Grass, alder, bramble and the brush heap have no snow picture. The land plant kit draws its own winter.

## Laying the lot out
- **`square` marks:** `free` (four corner ticks), `fits` (a closed frame), `no` (a cross), `stand` (an arrow head on the square where the person will stand, pointing the way they face).
  Shape tells them apart first, colour second. The two colours stay apart in lightness for the common kinds of colour-blindness and in grey; a check measures it.
- **When a piece does not fit:** only the squares in the way get `no`, drawn on top of the ghost. The rest stay `free`; none of them says `fits`.
- `free`, `fits` and `stand` lie on the ground, under everything that stands. Draw all marks after the light of the hour, or they fade in the evening.
- Each mark keeps a small gap to its neighbours, so rounding to whole pixels never makes two overlap.
- **The ghost** needs no sheets. Take the piece's own colour sheet, work out each pixel's lightness (0.30 red, 0.59 green, 0.11 blue, 0 to 255) and use four flat colours, with steps at 70, 115 and 165.
  Fits: `#2c5f75 #4f8ea6 #86c0d4 #c4ecf6`. Does not fit: `#6b2a12 #a34a1e #cc6526 #e88a45`, and also leave clear every pixel where (x + y) mod 12 is below 4, counted from the pivot. This needs a small shader on the game side.
- **Stakes and string** stand in the ring of squares just outside the lot, on the fence's own line, so a fence piece can take the place of a string piece.
- **The lot at any heading:** turn each square's middle about the lot's middle, and give every piece and mark the lot's own cell.

## Grass that grows back
- A cleared square goes `grassBack` `bare`, `sprout`, `thin`, then `grassLow`, `grassMid`, `grassTall`. All are one square, so a square can move on by itself. How fast is the game's to set, in data.
- The mower turns a square to `grassBack` `mown`. The game's own lawn ground, with its stripes, can lie under it.
- Squares under a piece or a path should not grow.
- **Mower:** it goes the way its show face looks. The person walks behind it at `push`, facing the same way, hands on the grip at `touch`.

## Working up what was cleared
- `sawBuck`: empty, stem (an alder stem laid in it), sawn (billets beside it). `chopBlock`: axe in it, billet, split. Then `woodPile` fills.
- The heaps (`brush`, `stoneHeap`) stay until the player has the means to work on them.
- **Missing movements:** the people have no clip for pushing a mower or for sawing. The review sheet uses `twoHandWalk` for the mower; `chop` exists for the block. A push walk and a sawing clip belong to the character rig.

## Notes on single pieces
- **Hens:** not drawn again. The game already has them: `Assets/_Project/Art/Sprites/Yard/Hen_*.png`. The hen house is the island yard kit's own, put on 2 x 2 squares.
- **Eggs:** the `eggs` state is a basket beside the hen house. From behind and from the nest-box side the house hides it.
- **Fence:** straight, corner and end each fill one square and meet through its middle. White, bare pine and silvered are the three wears.
- **Gate:** the open gate reaches 1.15 m over the squares behind it. Keep them free or let it only open when they are.
- **Lamp post:** one picture; its light is in `_emit`, shown only when lit.
- **Fire ring:** round, one picture for all headings.
- **Tub of flowers** is one piece more than was asked for.

## The inside
- Put `CamperRoom` at the camper's own point and hide the camper: walls, floor and window line up. The floor is 0.68 m up, so a person inside is drawn 17 pixels higher.
- Walls between the player and the room are cut low, and there is no ceiling. Each heading is its own picture.
- Standing places are in `pieces.json` under `camperRoom`: bed, stove, sink, table, chest, door. The clear floor is about 2 x 1.2 m, room for one person.
- `warm_lit` is the evening: lamp on the table, fire in the stove.

## Inside the sheds
- **The small shed:** put `ShedRoomSmall` at the shed's own point and hide the shed. 4 x 3 squares, floor 0.17 m up (4 pixels). The first square's south-west corner, the door's square and the lamps are in `pieces.json` under `shedRoomSmall`.
- **The 8 x 6 shed** and its inside are drawn in pull request 2033 (`room` pictures, floor 0.3 m up) and are not drawn again here. In sheet 10 it is a stand-in with that shed's doors, window and floor.
  That kit has its inside for two headings, south and east. If a lot with that shed lies at another heading, that kit needs more pictures.
- **Stores:** `storeShelf` and `storeBins` take 2 x 1 squares, `storeHooks`, `storeSalt` and `storeChest` one. States `empty, low, half, full`; the chest also `shut`. Each stands on its own feet, so none hangs in the air where a wall is cut away.
- **What is in them** is only a sign of how full they are. The bins always show potatoes, carrots and cabbage, whatever is stored.
- **Seen from behind:** when the shed lies with a store's back to the player, the store hides what is in it. Show how full it is in words there.
- **Rule for the player's layout:** nothing on the door's square, and from the door one must be able to walk to a square in front of each store. `wrong()` in `lib/store.cjs` does exactly this.
- **Light:** the lantern hangs on the north and the south wall, and only the one on a standing wall is drawn. `_emit` has it.
- `workBench`, `toolRack`, `crateBarrel`, `pots` stand inside as well as out.
- **`scythe`** leans north, on whatever stands on the next square. A mowing movement with a scythe is missing in the character rig.

## Things the game side should know
- The game already has a camper: the long one on Ginny's lot (`home.ginny_lot_camper`), with a room inside. This lot's camper is a shorter, 16 ft one, 6 x 2 squares with the drawbar.
  The long one's room does not fit it, so this one has its own.
- `NOW.md` puts new art on hold until the demo is done. This was asked for by the owner directly; it changes nothing in the game.

## Not drawn yet
- The door standing open is in the model (`door: 1`) but has no sheet.
- The camper `home` states keep their window box in flower under snow. A winter box is not drawn.

## The four key scenes (sheet 05)
- 25 x 14 m of picture at 32 pixels a metre, made only of the sheets here, the game's own people and the land plants.
- **Snow:** every piece turns white from its own `_snow` sheet, and it reads well on those in the scene. Only these were looked at, at one heading; the net rail, tool rack, work bench, selling goods and the cleared things were not. Snow on the ground and the winter plants come from the kits already in the game.
- **Dew** is a stand-in: fish and grass are made one flat step paler, the lightest tones two. No sheet holds it. The game's own wet look can take its place.
- **The selling table hides its seller:** the awning covers whoever stands behind it, so let the seller stand at its end, as in the picture: 1.45 m west of its middle and 0.35 m in front, facing east.
- **Lamplight on snow** needs to be weaker and warmer than on grass, or the snow burns out to plain white.

## Stand-ins in the review sheets
The strip of sea, the shore stones, the lane, the evening colour, the lamp pools and the smoke are drawn by the sheet, not by the game. The place itself is not a real spot on St Peters.
