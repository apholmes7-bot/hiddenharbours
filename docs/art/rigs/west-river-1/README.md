# West River, first drawing

One plan, and everything drawn from it. Design: `docs/design/west-river.md`.

| File | What it does |
|---|---|
| `lib/land.cjs` | The plan: river, banks, marsh, brooks, ponds, roads, fields, houses, and what the ground is at any point |
| `plan.cjs` | `node plan.cjs`: writes `ground/` (heights, still water, paint, `plan.json`, `seam-east.json`) |
| `checks/ground.cjs` | `node checks/ground.cjs --prove`: twelve checks, each also shown to fail on a broken copy |
| `pieces.cjs`, `lib/solid.cjs` | The new pieces and the small modeller that draws them |
| `lib/paint.cjs`, `lib/tiles.cjs` | The ground and water of any window, at any tide, on today's ground set or the new one |
| `lib/compose.cjs`, `lib/cells.cjs`, `city/` | Lays kit pieces on that ground |
| `scenes/` | The key scenes as rows, and the country round them |
| `sheet.cjs` | `node sheet.cjs landing dusk -2.2`: one picture into `proofs/` |
| `overview.cjs` | `node overview.cjs gate`: the gate page |

`node prep.cjs 0/1` lights tiles and roads ahead (run four shares at once). Results are kept in the system's temporary folder.
Lamp pools in the dusk sheets stand in for the game's own lights. They are in no piece.
