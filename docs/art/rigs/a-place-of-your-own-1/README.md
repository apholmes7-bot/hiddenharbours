# A place of your own, 1

The player's own lot: an old camper, 12 x 10 squares of rough ground, and what gets built there by hand.
**Here so far:** the lot over time (step 1, approved), the camper outside and inside (step 2), what is cleared away (step 3), and the pieces that are set down (step 4).

| Sheet | What it shows |
|---|---|
| `review/01-the-lot-over-time.png` | the same ground on the first morning, after days, after weeks, a year on |
| `review/02-the-camper-in-four-states.png` | run down, cleaned, painted in four colours, at home; at night; all eight headings |
| `review/03-inside-the-camper.png` | musty, swept, warm, and warm in the evening; all eight headings |
| `review/04-work-garden-and-hearth.png` | drying rack, wood pile, bench, block, crate, rain barrel, garden beds, hen house, washing line, net rail, table, fire ring, pots, tub |
| `review/05-four-key-scenes.png` | the player's window: the second morning, an evening, a neighbour buying, the first snow |
| `review/06-fences-path-gate-and-shed.png` | fences, gate, path, lamp post, selling table, tool rack, boat trestle, small shed |
| `review/07-what-you-clear-away.png` | stump, stones, barrel, fence, net, alder, bramble and grass, whole to gone; a morning's work |
| `review/08-grass-that-grows-back.png` | how cleared ground grows back, the push mower, saw buck and chopping block at work |
| `review/09-laying-it-out.png` | the squares, a piece in hand that fits and one that does not, the lot turned, stakes and string |
| `review/10-inside-the-shed.png` | the small shed filling up, each store from empty to full, the stores in the 8 x 6 shed, evening |

## Run it
Plain Node 18 or newer, no packages. The game's ground pictures must be real files (`git lfs pull`).

| Command | What it does |
|---|---|
| `node sheets.cjs` | draws the numbered sheets into `review/` |
| `node bake.cjs` | writes the picture sheets for the game and `manifest.json` into `sheets/` |
| `node check.cjs` | runs every check |
| `node check.cjs --spoil` | breaks each thing once on purpose; each check must notice |
| `node facts.cjs` | writes `pieces.json`: size, pivot, squares, standing places, hand, lamp, memory |

## What is in it
- `lib/kit.cjs`: the frame and colours every piece is built in. `lib/camper.cjs`: the camper. `lib/room.cjs`: the camper's inside. `lib/clear.cjs`: what is cleared away. `lib/keep.cjs`: the mower and the saw buck. `lib/laying.cjs`: the marks, the ghost, stakes and string. `lib/store.cjs`: the inside of the shed and the stores. `lib/keys.cjs`: the four key scenes. `lib/yard.cjs`: everything else.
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
