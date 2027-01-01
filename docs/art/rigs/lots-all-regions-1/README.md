# Lots for sale in every region

Fourteen approved lots in four regions. This folder draws the ground as you find it, the sign, and later the drives, piers and banks. What was decided and what is open: `docs/design/lots-all-regions-art.md`.

**State: step 1 only.** One sheet, four lots as found. The pieces are drawn whole; half cleared and gone, and the signs "sold" and "waiting", come later.

## Look at it
- `review/01-four-lots-as-you-find-them.png`: Village Corner (Cumberland), Wharf Hill (Rice Point), Landing stand (Nine Mile Creek), Back Lane (the city). 32 px per metre, so 1:1 with the game.

## Make it again
Node only, no packages. The pictures it reads come through Git LFS.
```
node sheets.cjs                 the sheet
node sheets.cjs 01 wharf_hill   one lot alone, into the temp folder
node check.cjs                  the checks
node check.cjs --spoil          each check spoilt once, to see that it notices
```

## Files
| File | What it holds |
|---|---|
| `lib/lots.cjs` | the 14 lots: id, region, middle, size on the map, height |
| `lib/place.cjs` | the game's own ground, heights, water, roads and standing things for a window of a region |
| `lib/rough.cjs` | the sign in four looks and the 12 new pieces that lie on the lots |
| `lib/found.cjs` | the four lots of the sheet |
| `tools/extract.cjs`, `data/today/` | what stands near the lots in the scenes today, read from the scene files |

## Pieces (pivot in the middle of the squares, cell 4 faces the player, all eight headings)
| Piece | Squares | Blocks walking |
|---|---|---|
| `sign_wharf`, `sign_farm`, `sign_village`, `sign_city` | 2 x 1 | the board; read it from 0.9 m in front, facing it |
| `oldTraps`, `rockPile`, `brickHeap`, `doorStep` | 3 x 2 | yes |
| `oldFloats` | 2 x 1 | no |
| `driftLog` | 4 x 1 | yes |
| `hayCock` | 2 x 2 | yes |
| `hayRake` | 4 x 2 | yes |
| `oldPicket` | 3 x 1 | yes |
| `birdBath` | 1 x 1 | yes |
| `wallStub` | 4 x 2 | the two walls, not the corner between them |
| `rustRail` | 6 x 2 | no |

Used again as they are: string, string stakes, rotten fence, rust barrel and old net from `a-place-of-your-own-1`; the tall corner stake and the boulder from `big-lot-1`; the plants of `plants-land-6`; the game's own grass tufts; the apple tree; the city's buildings and street things from `main-port-city-kit`.
