# The yard kit: what stands around Cumberland's buildings

One group of things for each building, and five for the docks: a woodpile and a doghouse, the widow's hens under her wash
line, a hay wagon half unloaded, a sail drying. Each group is one standing picture (`CmbYard_<group>.png`) and, where people
walk, the ground they have worn (`CmbYard_<group>_ground.png`, flat, under everything). All are drawn facing the camera: a
yard does not turn. Nothing here is lit, so there are no night pictures.

| File | What it is |
|---|---|
| `cmbYardGroups.js` | Data: which things, beside which building, at which place on the map. Start here to change a yard. |
| `cmbYardPieces.js` | The things no other kit draws: doghouse, bean poles, milk cans, hay wagon, hay rake, mower, roller, picnic table, hammock, tyre swing, sawhorses and paint, barrow, a dory keel up, a boat under a tarpaulin, trough, gas bottles, hose, dock box, sail, fenders, cleaning table, gulls. |
| `bake.cjs` | Pictures, metas, sidecars, manifest and pins. Also the canteen shut for the season, a second state of the shore kit's canteen on the same ground point (`CmbYard_CanteenShut`). |
| `rows.cjs` | Writes each picture into its key-scene record as a new, unplaced row `prop.cmb_yard_<group>`. A second run changes nothing. |
| `checks/check-kit.cjs` | Bytes, sidecars and records; and that no thing stands on a road, drive, path, dock walkway or door, in a building, in another row's piece or in another group. |
| `review/map_<scene>.png` | Each scene's box: buildings grey, ways tan, every group as its real footprints. |
| `review/scenes.cjs` | Six pieces of Cumberland as the game's camera frames them, before and after. |

Loaded, not drawn again: the wash line, woodpile, raised beds, compost, bird bath, trap stack, skiff on its trailer, lawn
chairs, bicycles and kayak rack (`nmc-shore-kit`, `south-shore`), and the henhouse, hens and dug beds (`island-yard-kit`).
`Wharf/Decor` was looked at too: in a sample of its sheets 11 to 51 % of the pixels stand alone, against the no-dots rule, so nothing
here uses them. `Sprites/Yard` is clean, but it is baked pictures, not builders, and could not be composed into a group; its
swing set, sawhorses and vegetable rows would sit well beside these.

    node docs/art/rigs/cmb-yard-kit/bake.cjs
    node docs/art/rigs/cmb-yard-kit/checks/check-kit.cjs
    node docs/art/rigs/cmb-yard-kit/rows.cjs            after moving a group; then bake every kit (they carry the records' hashes)
