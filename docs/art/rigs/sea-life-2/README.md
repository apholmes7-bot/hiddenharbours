# Sea life, second pass

Lobsters in four sizes, hens carrying eggs, crabs that read as crabs, four den stones, mussel and oyster beds, a thin clam jet,
quieter shoals, paler small fish and four mended plates. The older kits are loaded and added to; none of their files is changed.

- `Art/` the drawing: `lobster2.js` and `crab2.js` hold the measured solids (the hand and the double-size deck set are drawn from
  them), `placed2.js` the hand-placed pixels at true size, then `crustDraw2.js`, `den2.js`, `beds2.js`, `fish2.js`, `plates2.js`.
- `sheets/` the pictures. A sheet that takes an old one's place has the old name and the old grid.
- `held/` the meshes for the hand, one a size, in the form the older files have. `sheets.json` lists every sheet: cell, rows,
  columns, pivot, size in millimetres and the old sheet it replaces.
- `review/` old beside new, at 4x and 1x; `shoal_before.gif` and `shoal_new.gif` show a shoal turning.

Sizes are the back shell in millimetres, as a gauge reads it: lobster 62, 83, 105, 140 (83 the least to keep); rock crab 70, 102,
130 across (102 the least to keep); green crab 80 across. 32 pixels are a metre. Sheets with `2x` in the name are drawn at 64 pixels
to the metre and are for the deck only.

    node docs/art/rigs/sea-life-2/bake.cjs            draw everything again (--check: only compare)
    node docs/art/rigs/sea-life-2/checks/check.cjs    the checks (--prove: spoil each thing and see it caught)
    node docs/art/rigs/sea-life-2/review/sheets.cjs   the review pictures

Plain Node, nothing to install. The pictures of `sea-life-shell-1`, `sea-life-finfish-1` and a few of the game's ground textures must
be on disk, not as pointers. A full check takes a few minutes.