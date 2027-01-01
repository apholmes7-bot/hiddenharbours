# Working floor 1: the first line, its shelter, moving things, the fish line, the can line, Marks 2 and 3, power, Plant and Works

Six pieces of a small clam line that the player lays out square by square: wash trough, belt, packing table, crate stand, crank with its weight, and a
nail for the clipboard. With them the trays, the packed layer and the clam crate. Drawn at all eight headings. Then the open shelter
the line stands in, and what shows while the player moves a piece. Then the first fish line and the can line, every
machine by hand and as Mark 1. Then Marks 2 and 3 of three machines, and what wear does. Then power. Then two larger buildings, Plant and Works, and last four key scenes. These are all eight steps of the working floor; the
plan is in `docs/design/working-floor-art.md`, the game side's list in `docs/art/working-floor-1-intake.md`. Nothing here has been run in the game.

![The first line, working](review/01-the-first-line.png)

| In `review/` | |
|---|---|
| `01-the-first-line` | the line beside two people, straight and at 45 degrees, at true size, and how belts join |
| `02-the-pieces` | the six pieces, large, then every piece of the first line at every heading |
| `03-every-state` | trough, crate, crank, what rides on the belt, and the clipboard on its nail and in the hand |
| `04-plant-and-works` | both buildings in both lengths, from the front and from behind, being built, at night, in the snow. Inside: sheet 10 |
| `05-power` | generators outside the wall, the town's cable, the motor at work, every part, the dial |
| `06-marks-and-wear` | Marks 2 and 3 at work, all three Marks side by side, every machine worn, stopped, being mended |
| `07-running.gif` | the line running |
| `08-shelter-and-moving` | the shelter in the cannery's yard, roof on, lifted, at night, turned; then a piece that fits, one that does not, both without colour, where to push |
| `09-fish-and-cans` | both lines in the shelter, straight and turned, and each machine by hand beside its Mark 1 |
| `10-four-key-scenes` | the player's window, 25 x 14 m: the first belt at the old cannery, a night shift in the shed, a Plant with six people, a jam |

## Run it

Node 18 or newer, nothing to install. Pull the ground picture the sheets use first: `git lfs pull --include="Assets/_Project/Art/Terrain/Grass.png,Assets/_Project/Art/Sprites/Buildings/Village/Village_stPetersCannery.png"`.

```
node bake.cjs            # sprites/, data/pieces.json and data/shelter.json, about 20 seconds; before sheets and checks
node bake.cjs buildings plant12    # one building; also plant16, works20, works28. Up to 40 seconds each: run them side by side
node sheets.cjs          # review/, all of them; node sheets.cjs 03 for one, 07 for the moving picture
node checks.cjs          # seventeen checks, about a minute; or side by side: 1/4, 2/4, 3/4, 4/4
node checks.cjs spoil    # spoils the work once for each check and shows that it notices
node checks-buildings.cjs plant12  # eleven more checks for a building; with spoil as above
```

## What is reused

| From | What |
|---|---|
| `shop-fittings-1`, and through it the tavern and home furniture kits | camera, the tone each side gets, small goods that always face the camera, all colour ramps and the slight cool tint |
| `carry-shellfish-kit` | the lobster crate's length, width, weathered wood and rope handles; the clam tote's clam colours; the rule that no patch is under a few pixels |
| the first shed of pull request 2033 | for Plant and Works its colours (read from its finished picture), battened boards, white trim, braced doors, tin roof, stone footing, green small door with its lantern, and its way of being built; its floor of 1 m squares; its lettering for the sheets, copied as `lib/letters.cjs`; its 12 m room on sheet 10, copied as `borrowed/shed-12m-room.png`, for the sheet only |
| `wharf-building-kit-v2` | the ruined cannery on sheets 08 and 10, its baked picture as the game has it; the shelter takes its colours from it |
| `catch-storage-1` | the cod and the fillets, the game's own, laid on tables and in trays by the way they point |
| `character/rig13` with its people and clips | the people on the sheets. It is rig 12's own body and clips, taken further, and what the newest rooms use |

Those kits are loaded, never changed. New: turning by 45 degrees (the shop fittings turn by quarters only), and the pieces.

## How it is built

- `lib/pieces.cjs` holds the pieces in metres, with their places to stand, hands, goods in and out. `lib/draw.cjs` turns and paints them. `lib/ramps.cjs` has the colours.
- One sheet a piece: a column is the way the show face looks (N NE E SE S SW W NW), a row is a state. Every cell of a sheet has the same size and the same pivot.
- Every working top is 0.72 m high, so a tray slides from trough to belt to table.
- The belt has no raised sides. Goods can be drawn on top of it at any heading.
- `lib/lines.cjs` holds the machines of step 4 and their goods. `lib/scene.cjs` has the two lines laid out (`FISH`, `CANS`) and one each of Marks 2 and 3 (`TWO`, `THREE`), and the Mark 2 line with its motor and cable (`POWERED`, `LEAD`) and reads the finished sheets.
- `lib/marks.cjs` holds Marks 2 and 3 and wear. Wear is drawn on the machine, then only the pixels it changed are kept.
- `lib/power.cjs` holds the generator, its pad and can, the cable, motor, switch box and dial.
- `lib/buildings.cjs` is Plant and Works: one table of sizes, one set of parts. A picture a layer, cut to what it shows. `sprites/buildings/`, `data/building_<key>.json`.
- `lib/snow.cjs` says where snow lies on Plant and Works and in what order, in the game's own form and by the law of its roofs (`tools/rig-recipes/house-snow.cjs`, and the kit of pull request 2033).
- `lib/shelter.cjs` is the shelter: one sheet a heading, six layers in a column. `lib/moving.cjs` has the chalk marks, the ghosts and the push places; a ghost is made from the piece's own picture, so it always has its shape.
- Nothing is random: a repeat run gives the same bytes.
