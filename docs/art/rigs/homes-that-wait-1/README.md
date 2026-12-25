# Homes that wait 1

Every kind of house in St Peters, Nine Mile Creek, Cumberland and Rice Point, from boarded up to lived in with a grown garden, in summer and in snow; a shed of the player's own, from a bought lot to its first
working day; and empty lots in three sizes. Nothing here is imported yet. The idea and the places: `docs/design/homes-that-wait.md`. For the game side:
`docs/art/homes-that-wait-1-intake.md` and `LISTS.md`.

![The same lane, asleep, on moving day and a year later](review/01-six-key-scenes.png)

## Look first

| Sheet in `review/` | |
|---|---|
| `01-six-key-scenes` | The lane asleep, moving day, a year later; first evening light; a frame going up; first working morning |
| `02-two-homes-every-step` | The two new small homes of St Peters, all nine warm-month pictures each |
| `03-st-peters-asleep` | The twelve houses of St Peters asleep |
| `04-other-villages-asleep` | The other 35, half size |
| `05-by-night` | Asleep, first light, lived in |
| `06-households` | Eight households |
| `07-a-shed-of-your-own` | Six stages, three paints, two lengths, two facings, goods waiting; roof lifted, wall lifted |
| `08-in-the-snow` | The lane in two winters, a house whitening over, houses and shed in deep snow |
| `09-empty-lots` | Three sizes, three places |
| `10-where-homes-wait` | The plans of the four villages |

## Run it

Node 18 or newer, no packages. The houses are drawn by the scripts of the kits they come from, and scenes and plans read the game's own pictures, so pull those first:

```
git lfs pull --include="Assets/_Project/Art/**"
node bake.cjs homes 0/4      # a quarter of the houses; run up to three parts side by side, about ten minutes; more needs over 16 GB of memory
node bake.cjs yard           # carts, washing, nets, hives, goods
node bake.cjs shed
node bake.cjs lots
node bake.cjs manifest       # manifest.json and LISTS.md
node scenes.cjs              # scenes/, eight at 800 x 448, the player's window
node sheets.cjs              # review/, ten sheets
node checks.cjs              # every check, about a minute
node checks.cjs spoil        # shows each check spoiled work once
node checks.cjs redraw 0/4   # draws every house again and compares; run up to three parts side by side
```

## How it is made

- `lib/houses.cjs` lists the 47 houses and which script draws each. `lib/families.cjs` runs that script and hands back its solid model with the light and tones it had. Undressed, a house
  comes out the same as the game's picture, pixel for pixel.
- `lib/find.cjs` finds windows, doors, chimneys and free wall in the model. So every house gets its own boards, cut to its own windows, and its own free places for a bench or a bed.
- `lib/parts.cjs` has the solid things: boards, shutter, flower box, grass, ladder, crate, bikes, beds, blinds. They go into the model and are lit and sorted with it, so nothing is pasted on.
- `lib/snow.cjs` says where snow lies and in what order, in the game's own form. Where a house still shows a part it has in the game, the game's own snow is kept.
- `lib/homes.cjs` says what each step and household has. `lib/yard.cjs` draws what stands away from the wall, as pictures of their own.
- `lib/shed.cjs`, `lib/lots.cjs`: the shed and the lots. `lib/village.cjs`, `lib/plans.cjs`: the game's painted ground, and the places.
- The seed is the house's own name. Nothing reads the clock or a random number.

## Size

2192 pictures, 785 of them snow masks, 52 MB on disk. In memory everything together would be 433 MB packed, but a village only needs the houses that wait there: 3.1 to 11.9 MB packed with one household each. See `LISTS.md`.
