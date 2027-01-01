# A larger lot: 40 x 30 m in the north wood, with its own dock

The second piece of ground a player can have on St Peters, after the camper lot. Drawn in code, plain Node, no packages. It extends the camper
lot's kit (`../a-place-of-your-own-1/`): same scale, camera, light, colours and sheet layout. Design: `docs/design/big-lot-art.md`.

| Sheet | What it shows |
|---|---|
| `review/01-the-lot-as-you-find-it.png` | the whole lot as found, and the player standing in the clearing |
| `review/02-the-lot-over-time.png` | the same ground and camera four times: as found, cleared with a landing stage, a house and a small shed, a working yard |
| `review/03-clearing-step-by-step.png` | wood, stumps, open ground; stump, logs, planks, fallen trees, boulder, corner stake, empty board |
| `review/04-the-dock-at-both-tides.png` | landing stage and pier at the highest and the lowest tide, and every dock piece |
| `review/05-the-yard-in-the-evening.png` | the yard and the pier in the player's window, lamps lit |

| File | What it does |
|---|---|
| `lib/wood.cjs` | fallen tree, boulder, large stump, log pile, plank pile, empty board, corner stake |
| `lib/dock.cjs` | the dock pieces, and how they join into the two stages |
| `lib/lot.cjs` | the lot: every tree's place, the clearing, the four pictures |
| `lib/ground.cjs` | the ground and shore in the pictures. A stand-in |
| `sheets.cjs`, `bake.cjs`, `facts.cjs` | draw `review/`, `sheets/` with `manifest.json`, and `pieces.json` |
| `check.cjs` | 12 checks; `--spoil` breaks each thing once to see that its check notices |

Trees take long to draw, so they are kept in the system's temporary folder; `HH_FRESH=1` draws them again.
