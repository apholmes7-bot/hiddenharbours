# Furnishing what you own, 1

Furniture, decoration and appliances the player buys, carries home and sets down.
**Here so far:** the inside of the camper dressed by the player (step 1), the list of its pieces (step 2), how things are carried (step 3).

| Sheet | What it shows |
|---|---|
| `review/01-from-bare-to-furnished.png` | swept out, three pieces in, all ten in, the same by lamplight; all eight headings |
| `review/02-two-tastes.png` | two quite different tastes side by side, by day, by lamplight and from two other sides |
| `review/03-every-choice.png` | the 33 choices, place by place |
| `review/04-in-the-hand.png` | one hand, both hands, both arms, taken up and set down, two trips, the hand cart |

## Run it
Plain Node 18 or newer, no packages. Each command takes well under a minute.

| Command | What it does |
|---|---|
| `node sheets.cjs` | draws the numbered sheets into `review/` |
| `node lists.cjs` | writes `data/camper-pieces.json` and the same in words, `data/camper-pieces.md` |
| `node bake.cjs` | writes the pictures for the game and `manifest.json` into `sheets/` |
| `node check.cjs` | runs every check |
| `node check.cjs --spoil` | breaks each thing once on purpose; each check must notice |

## How the camper is dressed
Ten fixed places, each with three or four choices. Every choice is a picture of its own, laid over one bare room with the camper's own pivot.

- **Lifted out of the swept-out camper:** the lamp on the table, the straw bench cushions and the straw pillow. They are kept as the choice `found`, which is what the
  player starts with. Bare room and the three found things together give the swept-out picture again, pixel for pixel.
- **Repainted:** the counter front. The same faces in another colour.
- **Added:** everything else. The shelf itself, the table, bed, stove, sink and chest stay built in.
- A layer holds only what can be seen of its piece. The table hides the cushion behind it in the layer itself.

## What is reused
| From | What |
|---|---|
| `a-place-of-your-own-1` (pull request 2046, still open) | the camper and its inside. `lib/kit.cjs`, `lib/camper.cjs`, `lib/room.cjs` and `lib/scene.cjs` are unchanged copies, because that work is not in main yet. Once it is, they can go and `lib/dress.cjs` can read the originals |
| `st-peters-village-1` | the builder, the light and the lettering |
| `home-furniture-1` | the subjects and colours of the boat rug, the braided rug, the pictures and the coat on its hook, drawn again at the camper's size |
| `character/rig12` | the people, and every movement they carry with |
| `charters/hand-cart.md` | the measures of the hand cart, which had not been drawn yet |

## May share a mirrored picture
None. The room is not the same from both sides, and the light comes from the upper left.
