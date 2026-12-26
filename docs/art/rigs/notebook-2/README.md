# Notebook 2: the pages a player opens for pleasure

Field guide, tide, album, how-to, an empty spread for the island map, and ten tabs in four families. It extends `../notebook-kit` and
changes nothing in it: paper, face, colours and page formula (5c + 29 by 10L + 24) are that kit's. Plain Node, nothing to install.

    node build.cjs            layouts.json and pieces/
    node build.cjs review     the pictures in review/ too
    node checks/check.cjs     last line RESULT: PASS or RESULT: FAIL
    node checks/check.cjs --prove   breaks each check once; all must be caught

The animal pictures are pulled from `../sea-life-finfish-1`, `../sea-life-shell-1` and `../sea-mammals-1` by file name.

| File | What it is |
|---|---|
| `layouts.json` | every page as named places in letters and lines at six book sizes, the tab places, and the rules for the curve, the stick and the choice of picture |
| `data/animals.json` | 31 animals: picture name, measures, notes. **The notes and the shell and crab measures are proposals** |
| `data/howto.json` | the words of the five how-to pages, a **proposal** |
| `data/samples.json` | made-up records, for the pictures only |
| `pieces/` | what the game needs that it did not have: 15 how-to drawings, tape, photo corner, the ribbon for a picture that was asked for, the mark for now, a middle-sized grey seal, and the page pictures of the fox, the hare and the five birds, drawn by `lib/animals.cjs` from their own rigs (`lib/large.cjs` gives a rig more pixels to the metre) |
| `notebook2.js`, `howto.js`, `pages.cjs` | the pages, the drawings, the pages with their samples |

What the game must do is in `docs/art/notebook-2-intake.md`.
