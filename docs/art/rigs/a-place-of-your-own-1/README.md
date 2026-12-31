# A place of your own, 1

The player's own lot: an old camper, 12 x 10 squares of rough ground, and what gets built there by hand.
**Step 1 of 7 is here:** the lot over time, for the owner to judge before the rest is made. Look at `review/01-the-lot-over-time.png`.

## Run it
Plain Node 18 or newer, no packages. The game's ground pictures must be real files (`git lfs pull`).

| Command | What it does |
|---|---|
| `node sheets.cjs` | draws the numbered sheets into `review/` |
| `node check.cjs` | runs every check |
| `node check.cjs --spoil` | breaks each thing once on purpose; each check must notice |
| `node facts.cjs` | writes `pieces.json`: size, pivot, squares, standing places, hand, lamp, memory |

## What is in it
- `lib/kit.cjs`: the frame and colours every piece is built in. `lib/camper.cjs`: the camper. `lib/yard.cjs`: everything else.
- `lib/plants.cjs`: plants borrowed from `plants-land-6`. `lib/lot.cjs`: the four moments, set out on squares. `lib/scene.cjs`: the stand-in for the game's own view.

Every piece is a solid model that turns, not a flat drawing: eight headings, one pivot (the middle of its squares, on the ground), and whole squares.
In code, heading 4 is the one that faces the player.

## What is reused
| From | What |
|---|---|
| `st-peters-village-1` | the builder, the light, the scene composer, several yard pieces, the lettering |
| `island-yard-kit` | the finishing pass and the hens |
| `camper-iso-kit` | the camper's body shape (its smallest size, 16 ft) |
| `plants-land-6`, the pass 6 trees | grass, alder, raspberry, rose, lupin, daisy, fir, spruce |
| `character/rig12` | the people |
| the open work on homes that wait (pull request 2033) | some colours and small helpers, copied so nothing here leans on unmerged files |

That pull request's for-sale boards, empty lots and larger sheds are not drawn again here. The small shed on this lot is a new size, 4 x 3 squares inside.

## May share a mirrored picture
None yet. The light comes from the upper left, so a mirrored picture is lit from the wrong side. Cut stubble and the fire ring are round: one picture serves all eight headings.
