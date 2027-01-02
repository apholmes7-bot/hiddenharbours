# Lots for sale in every region

Fourteen approved lots in four regions: the ground as you find it, the sign, what lies there to be cleared, the drive, two piers, a low bank, and `lots.json` for the game side. What was decided and what is open: `docs/design/lots-all-regions-art.md`.

## Look at it, in `review/`
| Sheet | What it shows |
|---|---|
| `01` to `04` | all fourteen lots as you find them, each in its real place, 32 px per metre |
| `05-the-sign-and-the-pieces` | four signs, each for sale, sold and waiting; every piece whole, half cleared and gone |
| `06-the-drive` | the drive at Ox Field, its pieces, the bend at eight headings |
| `07-the-two-piers` | the small and the deep pier at the highest and the lowest tide |
| `08-the-low-bank` | Marina Bank in stone, Stream House lot in timber |
| `09-four-key-scenes` | a shop, a works, an evening at the pier, a home at night, in the player's window |
| `10-the-city-lights` | Point Landing and the city across the water, at a third of the size |

## Make it again
Node only, no packages. The pictures it reads come through Git LFS.
```
node sheets.cjs                 every sheet (a few minutes; each can run by its number)
node sheets.cjs 01 wharf_hill   one lot alone, into the temp folder
node lib/city-cells.cjs 0/4     for sheet 10: a share of the city's pictures, four can run at once
node lib/keys.cjs 0/4           for sheet 10: a share of its bands, after that
node bake.cjs                   sheets/ and manifest.json
node lots-json.cjs              lots.json
node check.cjs                  twelve checks
node check.cjs --spoil          each check spoilt once, to see that it notices
```

## For the game
- `lots.json`: one entry a lot: id, middle, size on the map, squares, height, road side, drive, pier, bank, sign (office, words, place, states), when it opens.
- `sheets/` and `sheets/manifest.json`: 45 pieces at eight headings. Cell k faces 45 k degrees clockwise from north, four across; one pivot for all headings and states. Each entry has squares, pivot, what blocks walking, where a person stands, memory.
- All states together take 45 MB uncompressed. Load only the pieces a region uses.

| Piece | Squares | States |
|---|---|---|
| `sign_wharf`, `sign_farm`, `sign_village`, `sign_city` | 2 x 1 | sale, sold, waiting; read from 0.9 m in front |
| `oldTraps`, `rockPile`, `brickHeap`, `doorStep` | 3 x 2 | whole, half, gone |
| `hayRake`, `wallStub` | 4 x 2 | whole, half, gone |
| `rustRail` | 6 x 2 | whole, half, gone |
| `hayCock`, `oldBoxes`, `shellHeap`, `leafHeap`, `ironScrap` | 2 x 2 | whole, half, gone |
| `driftLog`, `wrack` | 4 x 1 | whole, half, gone |
| `oldPicket`, `oldTrough`, `oldSleepers` | 3 x 1 | whole, half, gone |
| `oldFloats`, `oldBench`, `golfBalls` | 2 x 1 | whole, half, gone |
| `birdBath` | 1 x 1 | whole, half, gone |
| `driveStraight`, `driveShort`, `driveEnd` | 3 x 3, 3 x 1, 3 x 3 | flat on the ground, one picture each |
| `driveBend`, `driveMouth`, `parkSquare` | 9 x 9, 7 x 3, 3 x 5 | flat on the ground, one picture each |
| `pierStair`, `dockOne` | 3 x 3, 3 x 1 | one; the pivot is on top of the deck |
| `dockBayDeep`, `dockEndDeep` | 5 x 4 | piles to 6.8 m or 10.3 m below mean water |
| `bankStone`, `bankTimber`, `bankOne...`, `bankCorner...`, `bankStep...` | 3 x 1, 1 x 1, 1 x 1, 3 x 2 | low (0.5 m), high (1 m) |
| `bankEnd...` | 3 x 1 | low, high, and both running out the other way |

Rules that go with them:
- "Gone" is a bare place in the grass and blocks nothing, whatever the manifest lists for the piece.
- A road lies over the drive's mouth: leave out the part of the drive that reaches under the hard top.
- A truck with 4.4 m between its axles gets round the bend with 5 cm to spare; one with 5.2 m does not.
- Water is not drawn on the piers. The game hides what is under it.
- No picture may be mirrored: the light comes from the upper left.

## Used again as it is
String, stakes, rotten fence, rust barrel, old net, lamp post, tables, beds and fences from `a-place-of-your-own-1`; corner stake, boulder and dock pieces from `big-lot-1`; plants of `plants-land-6`; the game's own grass tufts; boats of `new-scotland-1`; buildings, vehicles and people of `main-port-city-kit`.

`data/buildings/` holds four pictures made from open drafts, so that sheet 9 can be drawn: the shop and the home from the building maker (pull request 2045), the Plant from the working floor (2043). `tools/borrow.cjs` made them. They are for the sheets only, not for the game.
