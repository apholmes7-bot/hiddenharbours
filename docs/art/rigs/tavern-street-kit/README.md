# Tavern street kit

Pieces for the street in front of the St Peters tavern: a worn stone path, a rounded hedge and shrub row,
flower clumps and a wall bed, and a kept smokehouse. All are drawn by one script, `tavernStreet.js`, at 32 px
to the metre in the game's 40 degree view. Nothing in them is random from run to run. Every seed is a fixed
number and the only hashing is integer.

**Used in St Peters.** The tavern street stands the hedge, the flowers, the wall bed and the smokehouse, and cuts
Basil's stone walk from the path tile (`StPetersTavernStreetKit`, `StPetersTavernStreetBuilder`). The street's
apple tree is not a piece of this kit: it is the pass-6 tree `AppleTree` (`docs/art/rigs/treeIsoRig6.js`,
`docs/art/tree-rig-kit-v6`), drawn through the year by the season driver. The kit's own apple tree was taken out
of the rig, the bake, the check, the sidecars and the sprites; every other picture is byte for byte what it was.

## Files

| Path | What it is |
| --- | --- |
| `tavernStreet.js` | The rig. Plain script (`TavernStreet` global) and CommonJS (`render(key)`, `keepMap(key)`, `KEYS`, `MATERIALS`). |
| `bake.cjs` | Writes `sprites/*.png` and one `gameplay/<family>.gameplay.json` per family. `node bake.cjs` |
| `checks/check.cjs` | Checks the hard rules and prints their counts. `node checks/check.cjs` |
| `lib/png.cjs` | The PNG reader and writer used by the work-props kit. |
| `sprites/` | The baked pictures (stored in LFS). |
| `gameplay/` | Sizes, pivots, import hints and hashes for every picture. |

## Rules the pictures keep

- Flat, stepped tones from `MATERIALS`: 3 to 5 per surface material. Small accents (a joint, petals, a strap,
  a sill) have 1 or 2.
- No dots, dither, lone pixels or 2 x 2 checkers. No outline, and no light or shadow painted in. The game's
  lights and shadow pass supply both.
- Alpha is only 0 or 255, and every clear pixel is (0, 0, 0, 0).
- Buildings are square to the screen.

## The pieces

**Stone path** (`StonePath`, `StonePath_Lo`, `StonePath_Hi`): grey-brown beach stone set unevenly, with earth
joints and grass in the open joints.
- It is laid like a terrain material: 256 x 256 px = 8 m, tiling exactly, Repeat + Point.
- The three steps follow the terrain ladder: `_Lo` is grassed and settled, the base is worn, `_Hi` is trodden
  hardest.
- Each picture has a `_keep` map, grey 0-255. Every stone holds one value from 64 to 255; joints and turf
  sit below 64. Show the path where `keep / 255 > 1 - coverage`. As coverage falls toward an edge, the joints
  go first and then whole stones drop out, ranked by their value. The edge into grass or the dirt road is
  then a broken line of stones, with no stone cut in half.
- Stone greys are spread evenly: neighbouring stones alternate between a darker and a lighter pair, so no
  patch of the tile runs darker than another and the repeat does not show.
- Edge strips in the terrain's edge format (256 x 128, as in `Terrain/Edges`): `StonePathTurf*` runs from the
  path into grass, `StonePathDirt*` into the dirt road, each in the three steps. Row 0 lies inside the path
  and meets the tile; the strip runs outward, repeating across and clamped down. Whole stones drop out by
  their keep rank. Into turf the joints go first; into dirt the earth joints run on among the last stones.

**Hedge** (`TavernStreet_hedge100*`, `TavernStreet_hedge50*`): 1 m and 0.5 m tall. Each piece fills one ground
cell of 32 x 32 px. A rounded dark core is wrapped in small leaf clusters, 4 to 8 px across like the island's
own shrubs. Upturned leaves are a step younger and the foot a step older, so the top of the hedge reads
lighter than its face. The clusters stand loose of the core, so the top and foot are ragged, and a few are
missing, so the core shows dark through the gaps.
- The name gives the sides the hedge leaves by:
  - `RunEw` and `RunNs` are straight runs.
  - `EndE`, `EndW`, `EndN` and `EndS` stop on that side, which is how a gate gap is made.
  - `CornerNE` and the other corners turn.
  - A lone cell takes one of the island's shrubs; the kit has no single bush.
- Where two pieces meet, both draw the same leaves at the join. A run comes in four versions, A to D. The
  letter gives which of two join leaf sets it carries on each side: A (0,0), B (0,1), C (1,0), D (1,1).
  Ends and corners carry set 0. Choosing a set for each join between two runs breaks up the repeat. Away
  from its joins each run version has its own leaves, and its top rises and falls a little.
- Pivot: the cell's ground centre. Draw rows from north to south.

**Flowers** (`TavernStreet_flowerClump*`, `TavernStreet_flowerBedWall`): daisy, lupin and wild-rose clumps,
each about 0.5 m across, plus a 2 m by 0.5 m bed. The bed stands against a wall, with its pivot at the middle
of its front edge.

**Smokehouse** (`TavernStreet_smokehouse`): 4 m along the street and 3 m deep, under a cedar shingle roof
pitched 34 degrees.
- Walls of small weathered shingles (courses 4 px, shingles 3 to 6 px wide), a closed plank door with iron
  straps, a louvred vent and a brick chimney. The roof courses are close in tone.
- Pivot: the middle of the front wall's foot. The footprint runs 3 m north from there.

## Re-baking

Edit `tavernStreet.js`, then run `node bake.cjs` and `node checks/check.cjs`. The check bakes twice and
compares the bytes with each other and with the files on disk. It renders every picture again through the
plain script. It also checks that each sidecar hash matches its picture, and that the rig hash matches
`tavernStreet.js`.
