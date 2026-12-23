# The village kit: Cumberland's own village buildings and its two farms, baked

Round 11's next group, the one the key-scene plan's question 13 asked for (`docs/design/cmb-key-scenes/README.md`): the
buildings on Cumberland's ground plan that no earlier group draws.
- The store at the fork, `structure.cmb_store`, a row of `keyscene.cmb_fork`.
- The hall and the church, `structure.cmb_hall` and `structure.cmb_church`, rows of `keyscene.cmb_village`.
- The two farmhouses and the two barns (the north one with its silo), lots of the ground plan
  (`Assets/_Project/Data/Terrain/CumberlandGround/plan.json`, `lots.farms`). No key-scene record has a row for them yet.

They are drawn in node. There is no editor and no browser here, and no new pipeline:
- Every building is Nine Mile Creek's own house builder (`north-creek/nmcCreekHouses.js`, `creekHouse`), given a recipe
  here, through the houses kit's own call (`cmb-houses-kit/cmbHousesPieces.js`, `lib.house`). The roof slopes are laid in
  the resort's flat courses and the floor stands on its foundation, as the houses' do.
- The silo is the plaza-stores cylinder (`plaza-stores/nmcStores.js`, `lib.cyl`) under a cone.
- The bake is the houses kit's picture step (`cmb-houses-kit/bake.cjs`, `picture`), read through `require`, not copied. It
  uses the marina's crop, edge step, despeckle and meta writer, the resort's dash clean-up and pivot padding, and main's flat
  light.

## The second pass

Every building here now wears the shared finish ([`cmb-finish/`](../cmb-finish/README.md)): roofs of single shingles and sheets, walls
that have aged, windows with something behind them, rooms that light differently at night. Where the text below says a roof is one flat
tone in courses, or a wall is freshly painted, this section is the newer word. No footprint, door, ground point or facing moved.

- **The store**: cream clapboard and green trim, a full shop window on its side, dormers, an old painted panel with its words gone, a hoist
  hook; an ice box, a bench and a barrel on the porch. (Its pumps are rows of the record, reused art, and are not drawn on it.)
- **The hall**: a cupola and vane, a notice board, a stage door of its own with a hood and steps, a patched green roof.
- **The church**: the belfry stands open on four posts, so the bell is seen; coloured glass by day, coloured light by night; a slate roof.
- **The farmhouses**: the south one tired white with a hung bay and a sagging cedar roof; the north one brown shingle, shutters, a green
  metal roof with lightning rods.
- **The barns**: taller. The south one has a hay gable with its door, beam and block over big sliding doors, a ramp, three
  ventilators, a mended tin roof, and at its east end a low cow house in the same footprint (its collider is now two boxes that cover
  the same ground). The north one is whitewashed with red doors, a cupola and a ventilator; its silo shows its staves and hoops.

## What is here

| Path | What |
|---|---|
| `cmbVillagePieces.js` | The recipes and kinds: `cmbStore`, `cmbHall`, `cmbChurch`, `cmbFarmhouse { v }`, `cmbBarn { v }`, the silo and the barns' yard lights. |
| `bake.cjs` | Reads the two records and the ground plan and draws one sprite a building, at its row's facing or, for a farm building, its lot's. Writes the PNG, `_glow`, `.meta`, the manifest, the sidecars and the pins. |
| `checks/check-kit.cjs` | Draws every picture again and holds it against what is committed. Also checks each building against its lot (facing, footprint inside the lot's size and filling it), its door against its lot's way, the lamps' kinds and era, the barns dark by night, the silo, and the look rules (22 checks). |
| `contact-sheet.cjs` | Writes the review sheets under `review/`. |
| `gameplay/*.gameplay.json` | One sidecar a building: size, foot, walled extent, colliders, decks, sort, stations, lights, era, its lot, its door and glowing windows. |
| `pins/*.tsv` | The bake's pins as plain tables, read by `CumberlandVillageBakeTests`. |
| `review/` | `groupV_village_1x.png` (all seven, day and night, on mid-grey and mid-green, beside Nine Mile Creek's garden cape), `groupV_4x.png` (each door or ground floor, the church's belfry and spire, the silo's head, at 4x), `groupV_places_review.png` (each building at its lot over flat turf, the plan's roads, lanes and drives painted from their lines; for review only, it places nothing). |

The sprites land in `Assets/_Project/Art/Sprites/Cumberland/Village/` with `cmbVillage.today.json`. The manifest names
each building's record or lot, its sprite, and every file's size and sha256.

## Bake, check, sheets

    node docs/art/rigs/cmb-village-kit/bake.cjs              (about twenty seconds)
    node docs/art/rigs/cmb-village-kit/checks/check-kit.cjs
    node docs/art/rigs/cmb-village-kit/contact-sheet.cjs

Give the bake a folder to bake into scratch: that writes no metas, sidecars or pins. A second bake over an unchanged tree
changes no byte and keeps every `.meta` GUID. If a record, the ground plan, a kit script or a shared rig library changes,
bake again; the check names what moved. The houses kit's builders and picture step are among this bake's sources, so a
change there needs this bake too.

## The buildings

Everything is at 32 px a metre, in the camera's 40 degree three-quarter view. Sizes are width (east-west) by depth
(north-south) by height, in metres, in the building's own frame before its facing; the height takes in the chimney or the
spire. The front (the door to its road or yard) is the south face of that frame; facing 2 turns it west, 4 south, 6 east.
The pivot is the record's or the lot's ground point. The sort line is the foot of the building's south wall
(`sort.southEdgeM`, metres south of the pivot in its own frame), with porches and steps in front of it. A row's own `SortY`
overrides it.

| Sprite | Building | From | Size (m) | Picture (px) | Pivot (px) | Facing | Sort line | Blocks walking | Decks | Lamps |
|---|---|---|---|---|---|---|---|---|---|---|
| `CmbVillage_Store` | structure.cmb_store | row | 16 x 10 x 10.85 | 358 x 564 | 179, 395 | 2 | -3 | body's walls | porch 0.5 m | 4 |
| `CmbVillage_Hall` | structure.cmb_hall | row | 20 x 11.8 x 8.85 | 672 x 437 | 336, 280 | 4 | -6.8 | body's and entry's walls | - | 3 |
| `CmbVillage_Church` | structure.cmb_church | row | 9 x 17.6 x 18.57 | 314 x 639 | 157, 445 | 4 | -8.6 | nave's and tower's walls | - | 3 |
| `CmbVillage_Farmhouse_South` | structure.cmb_south_farmhouse | lot | 11 x 8 x 10.45 | 294 x 446 | 147, 329 | 6 | -2.5 | body's walls | porch 0.5 m | 4 |
| `CmbVillage_Farmhouse_North` | structure.cmb_north_farmhouse | lot | 11 x 8 x 10.05 | 290 x 406 | 143, 289 | 6 | -2.9 | body's, gable's and wing's walls | porch 0.5 m | 4 |
| `CmbVillage_Barn_South` | structure.cmb_south_farm_barn | lot | 26 x 13 x 10.72 | 863 x 481 | 433, 312 | 4 | -6.5 | body's walls | - | 2 |
| `CmbVillage_Barn_North` | structure.cmb_north_farm_barn | lot | 19.5 x 12 x 11.35, the silo besides | 786 x 521 | 401, 365 | 4 | -6 | body's walls; the silo | - | 2 |

- **The store**: two storeys of white clapboard under a gable, shop windows either side of double doors, a porch across its
  front. Its front faces Route 91 (west), so at its row's facing the camera sees its south side and the porch's end.
- **The hall**: one tall storey of white clapboard, tall windows, double doors under a gabled entry.
- **The church**: the nave under a steep gable with two tiers of tall windows, the tower at the road end with the red door,
  a belfry and a spire.
- **The south farmhouse**: two storeys of white clapboard under a slate gable, a porch at its door.
- **The north farmhouse**: two storeys of cedar shingle with a steep centre gable over the door, and a kitchen wing.
- **The south barn**: a gambrel barn in barn-red vertical boards, three board doors on its front and a people door on its
  east end.
- **The north barn**: whitewashed vertical boards under a steep standing-seam gable, two board doors, a people door on its
  west end, and a concrete stave silo at its east end, 4.2 m across, 12.5 m to its eave.

Each building's door is its `frontDoor` station (verb `enter`). The stand point is on its lot's way, or within a metre of it:
the forecourt, the hall's drive, the church walk, the farm lanes and the barn tracks.

## Light and night

Every building is old and rustic (the owner's round 7: signs and lamps follow the building's age and look).
- The lamps by the doors are incandescent (#ffc774).
- Each barn has one high-pressure sodium yard light (#ff9a3c) over its front doors.
- No lamp is painted. Each lamp's place is in the sidecar, and the game lights it.

The night picture (`_glow`) is window glass only, as the owner ruled. The store, the hall, the church and the farmhouses
have one. A barn is not lived in: it has no night picture, and its windows stay unlit after dark.

## The choices made here (the recommended answers, taken)

1. The branch is current `main` with the houses draft merged, which carries the earlier groups the houses kit builds on.
2. The buildings are recipes for Nine Mile Creek's house builder, through the houses kit's call. No new builder.
3. No name boards: the plan gives none of these buildings a name.
4. All seven are rustic: incandescent door lamps, and a sodium yard light on each barn. The barns stay dark by night.
5. The farm buildings have no record rows. Their sidecars carry the plan's structure and lot ids. No record is changed.
6. The store's front faces Route 91 (west), as its lot says, so at its row's facing the camera sees its side.
7. The barn doors are the house builder's 2.6 x 2.2 m door in vertical boards, without lights.

## What it does not do

- It places nothing: no scene is edited and no row is added to a record. The farm buildings wait for a row of their own.
- It draws exteriors only. No interior is drawn.
- It draws no yard props: no fences, gates, hay or machinery. The south farm's gate is the houses kit's.
- Nothing was run in Unity. `CumberlandVillageBakeTests` is written and pinned, but has not been compiled or run.
