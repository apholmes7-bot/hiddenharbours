# Menu kit 1

The first screen, the last one, and the paper pages between them: title, pause, settings, "start again?", the week's end card and the clothes panel. Drawn by script from the game's own rigs and the notebook's letters.

    node bake.cjs                 title/, parts/, layout.json and review/ (about three minutes)
    node bake.cjs --game          the same without review/
    node checks/check.cjs         measures every page; last line RESULT: PASS or FAIL
    node checks/check.cjs --prove breaks each rule on purpose and shows it is seen

Node 18 or later, nothing to install. The painting uses pictures already in the repository: pull the folders listed as `PICTURES` in `lib/world.cjs` first.

| File | What it holds |
|---|---|
| `title/{dawn,dusk,rain}-{0-sea,1-far,2-point,3-near}.png` | the harbour in four layers, 1296 x 736; each may slide 8 pixels any way |
| `parts/*.png`, `parts/parts.json` | paper that stretches, slips, tape, marks, tick, keys, pad, icons, folded clothes, the title lettering |
| `layout.json` | every page as named rectangles at four sizes, and what drops on a small one or with the largest words |
| `title.cjs`, `parts.cjs`, `screens.cjs`, `proposals.cjs` | the drawing |
| `review/` | the pages to look at; begin with `00-start-here-title-dawn-1280x720.png` |

## Rules the parts keep

- One paper pixel is a whole number of screen pixels: 3 at 1280 x 720, 4 at 1920 x 1080, 6 at 3440 x 1440, 2 on an 844 x 390 phone.
- Paper stretches by repeating its middle (24 pixels) and its edges. It is never pulled.
- The chosen line lies on a torn slip with a drawn arrow beside it. Colour alone never says it.
- A dangerous choice has a red frame and a cross, is never first and is never chosen when the page opens.
- Letters are the notebook's. The title is cut larger from the same letters.

## The title, three ways

`review/01-title-three-ways.png`: (a) the painted harbour, finished; (b) paper and lettering over the running game; (c) the notebook open on the landing. Which one is used is still open; b and c are single pictures.

## Proposals

The five week lines on the end card are proposed words; the game keeps each number already. Hours at sea, money earned in all and tides seen are not kept today, so they are not on the card. Clothes names and prices are the game's own. The day, the money and the build number in the pictures are examples.
