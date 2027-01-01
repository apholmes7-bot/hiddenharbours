# Intake: furnishing what you own, 1

**Ready to take in:** the dressed inside of the camper, the list of its pieces, and each of them in the hand.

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

Uncompressed. One dressed camper needs the bare room and ten layers: about 2.6 MB. All of it is 9.2 MB, and everything in the hand 0.5 MB more.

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
36 pieces: id, name, words, price, what it sells back for, from whom, place, picture, how it is carried, the picture in the hand, and its `twin`: the home furniture piece that can stand for it in a house.
**Names, words and prices are proposals.** They are written from one table in `lists.cjs`.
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
