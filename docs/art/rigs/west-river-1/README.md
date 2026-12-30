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

| `whole.cjs`, `all.sh` | The whole region at one tenth; `all.sh <workDir> day` (or `dusk`, `winter`) makes every sheet of a set |
| `scenes/write.cjs` | Writes `scenes/wsr-key-scenes.json`, `rows.tsv`, `lists.md` and `maps/` from the rows |
| `checks/pictures.cjs` | `node checks/pictures.cjs --prove`: tide, joins, the city's edge, paint, pieces, two runs, memory |

## The sheets

| In `proofs/` | What |
|---|---|
| `gate-overview.png` | Start here: bridge and landing at both tides, day and dusk, with the plan and both seams |
| `whole-day.png`, `whole-dusk.png`, `whole-winter.png` | The region at 3.2 px a metre. The city's `whole-day.png` goes on from the right edge |
| `cut-mill`, `cut-landing`, `cut-bend`, `cut-marsh` | Four that touch, full size, by day, at dusk and in winter |
| `cut-bridge` | A fifth, by day and at dusk |
| `bridge`, `landing`, `leases`, `leases-2` | Key scenes at the highest and lowest tide |
| `mill-brook` | At tide +0.9 |
| `landing-mean-day-new-ground.png` | The one sheet on the new ground and cliff set; all others are on today's |

`node prep.cjs 0/1` lights tiles and roads ahead (run four shares at once). Results are kept in the system's temporary folder.
Lamp pools in the dusk sheets stand in for the game's own lights. They are in no piece.

## Kits used, loaded and never edited

`terrain/pass9`, `ground-10`, `coast-11`, `px-cliff-face-kit`, `road-path-kit-v4`; hulls `musselBoatIsoRig.js`, `leaseScowIsoRig.js`, `oysterSkiffIsoRig.js`,
`paddleCraftIsoRig.js`, `doryIsoRig.js`, `puntIsoRig.js`, `dinghyIsoRig.js`; `treeIsoRig6.js`, `treeIsoRig7.js`, `plants-shore-6`, `plants-land-6`; people from
`character/rig13`; `road-fleet-kit-2`, `sedan-kit`, `suv-kit`, `modern2500-kit`, `tractor-kit`; `cmb-village-kit`, `cmb-houses-kit`, `cmb-yard-kit`,
`campground` (their baked pictures), `cmb-finish` (snow masks), `island-yard-kit`, `village-return`, `nmc-set-pieces-kit`, `nmc-shore-kit`,
`nmc-street-and-shore-pieces-kit`, `iso-rig-pack`, `plaza-stores`, `fleet-cargo-kit`, `pot-float-kit`.

`wharf-rig-kit-v2` was not used for the pier: its deck lengths are drawn at 0.643 and this pier has to cover 18 m of map.
