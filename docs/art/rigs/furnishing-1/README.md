# Furnishing what you own, 1

Furniture, decoration and appliances the player buys, carries home and sets down.
**Here:** the inside of the camper dressed by the player; the whole furniture list, every piece a thing by itself for a house the player builds or buys; bath and kitchen; three finishes; how all of it is carried; a catalogue; key scenes.

| Sheet | What it shows |
|---|---|
| `review/01-from-bare-to-furnished.png` | swept out, three pieces in, all ten in, the same by lamplight; all eight headings |
| `review/02-two-tastes.png` | two quite different tastes side by side, by day, by lamplight and from two other sides |
| `review/03-every-choice.png` | the 33 choices, place by place |
| `review/04-in-the-hand.png` | one hand, both hands, both arms, taken up and set down, two trips, the hand cart |
| `review/05-the-whole-list.png` | a house of the building maker, furnished, from two sides; every piece by itself |
| `review/06-kitchen-and-bath.png` | bath, water closet, basin, shower, small fridge, chest freezer, washer, in every state and in use |
| `review/07-worn-plain-handsome.png` | chair, table, bed and dresser in three finishes |
| `review/08-the-catalogue.png` | 143 pictures of one size |
| `review/09-a-week-in-the-camper.png` | the player's window: the first day, the fourth day, the seventh evening |
| `review/10-a-parcel-and-a-house.png` | the player's window: a parcel in the morning, moving into a house |

## Run it
Plain Node 18 or newer, no packages. Each command takes about a minute at most. Sheets 09 and 10 need the game's ground pictures to be real files (`git lfs pull`).

| Command | What it does |
|---|---|
| `node sheets.cjs` | draws the numbered sheets into `review/` |
| `node lists.cjs` | writes `data/camper-pieces.json` and `data/house-pieces.json`, and the same two in words (`.md`). Names, words and prices are changed in `lists.cjs` and `lib/house.cjs`, never in the data files |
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

## A piece in a house
- **Pivot:** the middle of its whole 1 m squares, on the floor. A thing for a table top has it in the middle of its own foot.
- **The picture keeps its real measures** inside the squares. What belongs against a wall stands at the back of them, 13 cm in, where a wall of the building maker ends.
- **Headings:** cell 4 looks at the camera, then clockwise: 5 south-west, 6 west and so on. The building maker counts the other way round; `manifest.json` says how to turn one into the other.
- `lib/rooms.cjs` furnishes a floor and finds what stands wrong; `data/first-house.cjs` is the trial house.

## What is in it
`lib/dress.cjs` the camper's ten places. `lib/loose.cjs` things in the hand, the hand cart. `lib/house.cjs` the whole list. `lib/fittings.cjs` bath and kitchen. `lib/finish.cjs` worn, plain, handsome.
`lib/rooms.cjs` a furnished floor. `lib/catalogue.cjs` the catalogue. `lib/scenes.cjs` the key scenes.

## What is reused
| From | What |
|---|---|
| `a-place-of-your-own-1` (pull request 2046, still open) | the camper and its inside. `lib/kit.cjs`, `lib/camper.cjs`, `lib/room.cjs` and `lib/scene.cjs` are unchanged copies, because that work is not in main yet. Once it is, they can go and `lib/dress.cjs` can read the originals |
| `st-peters-village-1` | the builder, the light and the lettering |
| `home-furniture-1` | 91 of the pieces for a house, its own drawings with a new pivot; and the subjects of the camper's boat rug, braided rug, pictures and coat hook |
| `appliance-kit` | the footprints of bath, water closet, basin, shower, fridge and freezer. The drawings are new |
| `building-maker-1` (pull request 2045, still open) | the trial house. `lib/buildingMaker.js` is an unchanged copy |
| `plants-land-6` | grass and bushes in the key scenes (`lib/plants.cjs`, an unchanged copy from 2046) |
| `character/rig12` | the people, and every movement they carry with |
| `charters/hand-cart.md` | the measures of the hand cart, which had not been drawn yet |

## May share a mirrored picture
None. The light comes from the upper left, so a mirrored picture is lit from the wrong side.
