# Intake: furnishing what you own, 1

**Ready to take in now, for the demo:** the dressed inside of the camper, the list of its pieces, and each of them in the hand.
**Ready, for after the demo:** the whole list, each piece by itself, for houses the player builds or buys; bath and kitchen; the catalogue.

## The pictures (`docs/art/rigs/furnishing-1/sheets/`, described in `manifest.json`)
Eight cells, four across: cell k faces 45 k degrees clockwise from north, so cell 4 faces the player.

| Place | Cell | Choices | One choice | All |
|---|---|---|---|---|
| bare room | 172 x 147 | `bare`, `bare_lit` | 0.77 MB | 1.74 MB |
| `bed` | 156 x 100 | `found`, patch, wool, star, rose | 0.48 MB | 2.38 MB |
| `curtains` | 136 x 107 | ochre, gingham, sea | 0.44 MB | 1.33 MB |
| `rug` | 70 x 46 | rag, boat, braided | 0.10 MB | 0.29 MB |
| `cloth` | 68 x 47 | stripe, oil, sail | 0.10 MB | 0.29 MB |
| `lamp` | 58 x 45 | `found`, green, ship, rose, each also `_lit` | 0.08 MB | 0.72 MB |
| `bench` | 94 x 68 | `found`, red, ticking, patch | 0.20 MB | 0.78 MB |
| `shelf` | 67 x 51 | books, floats, tins, boat | 0.10 MB | 0.42 MB |
| `picture` | 53 x 53 | dory, chart, cod | 0.09 MB | 0.26 MB |
| `counter` | 90 x 65 | sea, red, navy, butter | 0.18 MB | 0.71 MB |
| `door` | 54 x 62 | plant, oilskin, crock | 0.10 MB | 0.31 MB |

Uncompressed. One dressed camper needs the bare room and ten layers: about 2.6 MB. All ten places with every choice are 9.2 MB, and everything in the hand 0.5 MB more.

## Putting it together
1. Lay `DressRoom_bare` where `CamperRoom_swept` lay. It has the same cell and the same pivot, the camper's own.
2. Lay each chosen layer on it with the two pivots together. A layer's pivot may lie outside its cell; that is right.
3. Keep the order in `manifest.json` under `layers`. It is the same in every heading except that the thing by the door goes after the bench in headings 1 to 3 and before it in the rest.
4. Start with `bed`, `bench` and `lamp` on `found`. That is the swept-out camper exactly. An empty place has no layer.
- **Evening:** `DressRoom_bare_lit` shows the fire in the stove, the lamp's `_lit` its light. `_emit` beside them is the night light (source x 32 + strength 0 to 31; source 5). Stove and lamp can be lit apart.
- **The lamp's light pool** is the game's, at e 0.76, n 0.15, 1.6 m above the ground.
- **Walking:** only the thing by the door blocks, and only if there is one: e 0.07 to 0.31, n -0.86 to -0.56. All the working places of 2046 stay free, and one can walk to each.
- **Where the hand goes:** the `at` of each place in `lib/dress.cjs`, e, n and height above the floor.
- **From some sides a wall is cut away.** Then what hangs on it is not seen either: shelf goods are empty in headings 0, 1 and 7, the picture in 0, 1, 2 and 7, the coat on its hook in 3, 4 and 5 (its boots stay). From behind (heading 0) the counter hides the rug, the braided one wholly. `manifest.json` names the empty cells.
- **The camper from outside** (`Camper_home_*`) has ochre curtains drawn in. Other curtains do not show outside yet.
- `CamperRoom_warm` is no longer needed once this is in. Its white walls, kettle, bread board and navy chest are not among the ten places.

## The list (`data/camper-pieces.json`)
36 pieces: id, name, words, price, what it sells back for, from whom, place, picture, how it is carried, the picture in the hand, and `comesAlong`: whether it goes to a house too.
Names, words and prices were agreed to build with on 1 January 2027. They are written from one table in `lists.cjs`.
- `from`: `store` (catalogue, there the next morning), `carpenter` (Paul), `neighbour` (second-hand, now and then), `found` (in the camper from the start; costs and sells for nothing).
- Paint is used up, so it sells for nothing. Everything else sells for half, rounded down, at least 1.
- Only the lamp does anything: it gives light. The rest is for looks.

## Carrying
Every piece in the hand is a picture of its own, `Loose_*`, eight headings, pivot in the middle of its foot. It may also lie on a step or the floor like that.

| Carried | Movements of rig 12 | Where the thing is |
|---|---|---|
| one hand | `carryBucketIdle`, `carryBucketWalk`, `reach`, `place` | hangs from `carry_R` |
| both hands, narrow things | `twoHandIdle`, `twoHandWalk`, `twoHandLift`, `twoHandSet` | between the palms, 0.34 m apart |
| both arms, wide things | `carryCrateIdle`, `carryCrateWalk`, `crateLift`, `crateSetDown` | between the palms, 0.55 m apart |
| two trips (beds) | as both arms: first `Loose_boards`, then `Loose_mattress` | |
| parcel from the store | as both arms: `Loose_flatpack` | |
| hand cart | `twoHandIdle`, `twoHandWalk` | `Hand_cart`: 2 x 1 squares, bed 1.06 x 0.68 m at 0.3 m; the person stands 1.02 m behind its middle |

`lib/loose.cjs` holds the height of the hands on each thing (`grip`). Draw the thing before the person when they look away from the camera, after them otherwise; when they look straight east or west a thing in front goes after.
**Missing movements:** a walk that pushes a cart (the two-handed walk stands in, and its hands are a little low), setting something on a table rather than the floor, hanging something on a wall, and spreading a cloth or cover. `reach` and `place` can stand in for the last three.

## Pieces for a house (`data/house-pieces.json`, pictures `House_*`)
126 pieces for sale and 37 that are not, with the reason. Tried in the Cottage of the building maker's twelve: nothing in the way, every piece reached on foot.

| Field | What it says |
|---|---|
| `id`, `name`, `words`, `price`, `sells`, `class`, `from` | as for the camper; `class` is small, middling or dear; `secondHand`, `season` where they apply |
| `squares` | `length` along the arrow, `depth` toward the front, whole squares. None for a thing that stands on a top |
| `pass` | `Blocks`, `Open` (rugs, mats, what hangs on a wall), `StepOver` (boot tray), `Squeeze` (chairs and stools, which slide under a table) |
| `free` | the squares round it, each with `Use`, `Along`, `Side`, `AnyOf`, `Looks`, `Foot`, as agreed: the piece's arrow points RIGHT, before a 2 x 1 piece is (0, 1), behind it (0, -1) |
| `standsOn`, `layer` | floor, wall, top, ceiling; and the order to draw in: `rug`, `wall`, `floor`, `top`. Rugs are a floor layer of their own, so a chair on a rug can be allowed later |
| `wallOnly`, `atWindow` | needs a wall behind it; needs a window |
| `top` | for a table or chest: its height, and the places something can stand, in metres from the middle of its squares |
| `small` | could share a square one day |
| `sitAt`, `lieAt`, `standIn`, `lamp` | points in metres: along the arrow, toward the back, up |
| `states`, `colours` | appliances; a picture is called `House_<piece>_<colour>_<state>` |
| `alsoInCamper` | the camper's place it came from: the same id, a second picture |

- **`Looks`** is given on the same drawing: `Up` is toward the back wall, `Down` toward the front. **`Foot`** is metres from the middle of that square toward the piece. If the code counts them otherwise, this is the one thing to turn round.
- **A chair** may be reached from any free side, so it can stand with its front at a table.
- **A hanging lamp** hangs over a table: put its foot on the table top.
- **Kitchen and bath:** placed like furniture, against a wall, no pipes. Shower and bath have a `near` picture: lay it over somebody who stands or lies in it.
- **Lamps** have a `_lit` picture and a night picture beside it.
- **From behind** a thing on a wall is an empty picture. A wall lifted away takes what hangs on it along.
- **Long beds** reach 15 cm past their squares at the foot, because the wall takes 13 cm at the head.
- **A fridge door** swings 0.6 m into the free square before it.
- **Memory:** 21 MB with every colour and state; a middle-sized piece in one colour at all eight headings is about 0.05 MB. Load only what stands in the house.

## The catalogue (`Catalogue.png`)
143 pictures of 96 x 96, twelve across; `manifest.json` gives each id its cell. A thing is drawn at one, two or three whole times its size (`times`). Prices are not on the pictures.

## Not checked, and stand-ins
- Nothing has been tried in the game. Sorting, light and ground on the sheets are stand-ins.
- The pine chair, table, bed and dresser stand in for the furniture kit's own pine ones, which are not sold. The kit's painted chairs and dressers and its tables with a cloth stay.
- `lib/buildingMaker.js`, `kit.cjs`, `camper.cjs`, `room.cjs`, `scene.cjs` and `plants.cjs` are copies from open pull requests and can go once those are in main.

## Wanted outside these folders
- A walk that pushes a cart, in the character rig.
- The camper from outside with other curtains than ochre, in `a-place-of-your-own-1`.
