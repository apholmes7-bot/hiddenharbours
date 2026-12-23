# Land plants 6: what the game side needs

For whoever takes `docs/art/rigs/plants-land-6/` into the game. The art session had no Unity, no graphics card and no C#: nothing
below has been run in the game, and the code notes come from reading main at `5bd701df67`.

## In short

- 36 land species redrawn under the same keys, stages, seasons and variants. **They can go in one at a time.**
- 24 **group pieces** (thickets, mats, drifts, meadow, wet stands). The game cannot place these yet.
- 3 new species: `Bracken`, `Bunchberry`, `BogCranberry`. They have no code yet.
- 52.1 MB for everything, against 73.4 MB for the 36 alone today.

## What it replaces

The land half of plant rig 5.1: the pages and cells of the 36 keys in the table below. The 14 shore and water species of rig 5.1
stay as they are, or come from the shore kit. Garden beds, hedges, planters and painted ground grass are not touched. No file
under `docs/art/rigs/plants/` changes, and its hashes still hold.

## Taking in the 36 species

`node docs/art/rigs/plants-land-6/bake.cjs <folder> [key ...]` writes `<Key>_0_<unlit|normal|light|detail>.png`, the names the
importer already looks for. `catalog.json` has the fields `PlantRig5Baker.Import` reads.

What has to change on the C# side:

1. **The count.** `PlantRig5Baker.Import` stops unless a catalog holds exactly 50 species. The land catalog holds 39 species and
   24 pieces. Let the importer read two catalogs: rig 5.1 for the shore keys, this one for the land keys. Entries with a
   `main` field are pieces and have no Def of their own yet.
2. **Tests that pin rig 5.1's numbers:** `PlantRig5CatalogTests` (50 keys, 5448 cells and page sizes), and, once new Defs are
   added, `PlantSpeciesDefValidationTests` (50 files, codes 1 to 50) and `PlantYearTests` (50 Defs). `PlantRig5PlatePlayTests`
   also names 50.
3. **Nothing in the shader.** The maps mean what they meant.

Things that differ and are meant to:

- **Cells are cut to their pixels.** Rig 5.1's cells carried empty room for wind frames. The game bends the mesh and bakes no
  wind frame, so the room is gone. Pivots are given for the cut cell; they can lie on its lowest row.
- **Bayberry and sweet fern** still list five depths, and all five name the same rectangle. The field looks up
  (code, stage, season, variant, tide), so this works as it is. Later their `TideLadder` can be emptied and the depths dropped.
- **Winter's dry stems, heads and brown leaves** carry the stem part number in the detail map, so the shader puts no snow on
  them and they stay readable. Evergreen leaves take snow. Bog cranberry's winter leaves are marked dry too.
- **No seedling in winter** for Lupin, LadySlipper, Fireweed, QueenAnne, Goldenrod and BlueFlag, as in `dormant-states.json`.
- **Light through the leaf** (`light`, green) is lower on shrubs than in rig 5.1, so a shrub keeps a shaded side.

## Three new species

Codes 51 to 63 are free and shared with the shore kit. This kit asks for three. Which numbers is for the game side to say, once
both kits are in.

| key | suggested id | habitat | height | elevation band | where |
|---|---|---|---|---|---|
| `Bracken` | `plant.bracken` | edge | 1.0 m | 2 to 100 | open ground, old pasture, the edge of the wood |
| `Bunchberry` | `plant.bunchberry` | woods | 0.2 m | 2 to 100 | under spruce and birch |
| `BogCranberry` | `plant.bog_cranberry` | bog | 0.2 m | -100 to 100 | wet hollows, with leatherleaf and sweet gale |

## Group pieces

### In the catalog

A piece is an entry of its own: `key` (`Lupin.drift`), `main` (`Lupin`), `widthM`, `depthM`, cells for the stage `mature` only,
one page. `widthM` is the four looks' planned widths; leaves reach a little further. No species code is needed or used.

The pivot is on the **front** foot line, and the piece runs `depthM` back from there. That makes the snow line and the sorting
work with the present rules: the near edge decides whether a person stands before it or behind it. A person deep inside a
piece is hidden to the height of the grass, which is why no meadow stands over the waist.

### How the game could place them

The ground map keeps one byte a cell (6 bits species, 2 bits stage), and all 8 are used. A piece can be derived from what is
already there, with nothing new saved:

1. After the scatter has chosen species and stage, look at each **mature** plant whose species has pieces and where
   `PlantClumpLaw.Core(field)` is near 1 (say 0.8 and up). That is the thick middle of a patch.
2. Among such plants of one species, let the one with the highest `PlantFieldScatter.Hash(x, y, seed, <new salt>)` within half a
   piece's width win. The winner is drawn as the piece, its variant from the same hash.
3. Singles whose root falls inside the winner's footprint (`widthM` x `depthM`, from the pivot back) are not drawn. This keeps
   the count of quads down as well.
4. Turn a winner back into a single where the middle of a path, a building or a shore lies nearer than half the piece's width,
   or where the ground is another material at either end. This keeps worn paths narrow and open.
5. Rims, young plants and seedlings stay singles. A patch then goes from thick middle to loose edge by itself.

The threshold, the salt and the share of winners belong in `PlantClumpDef`, where the owner can tune them.

Cells need one more key. Today's table is (code, stage, season, variant, tide). Either give `PlantSpeciesDef` a list of pieces,
each with its own cells and pages, or make a small `PlantGroupDef` that names its main species. The second keeps one entity in
one file.

### Meadow

Meadow has to cover, not gather. A steady grid does that better than patches. The check fills 20 x 20 m to 91 % with:

- `MeadowGrass.short` and `.shortflowers` together (8 looks), a piece every **1.81 m across and 0.78 m deep**, every second row
  shifted by half a step, each piece moved at random by up to 15 % of a step;
- of the looks that do not stand within 3 m, the one whose twin is nearest; if none is free, the piece is moved a little and
  tried again;
- pieces drawn from back to front.

That is about 0.9 pieces a square metre. Heights should drift over the field, not change from piece to piece: short by lanes
and houses, middle beyond, tall where nobody goes. In winter every second piece is enough.

The ground under the meadow should be the painted grass. The 9 % that is not covered shows it.

## Memory

11 bytes a pixel (`unlit` 4, `normal` 4, `light` 2, `detail` 1), MB = 1 000 000 bytes, mipmaps not counted. The 36 species take
33.6 MB (73.4 today), the three new ones 1.8, the 24 pieces 16.8. **Together 52.1 MB.** No look had to be dropped. Pieces add 24
page sets; if that costs too many material changes, a piece can share its main species' page, at the price that the two are
then swapped together.

| key | page | MB | MB today |
|---|---|---:|---:|
| LowbushBlueberry | 208 x 200 | 0.46 | 1.14 |
| SheepLaurel | 368 x 121 | 0.49 | 0.69 |
| Rhodora | 432 x 112 | 0.53 | 0.85 |
| BlackHuckleberry | 256 x 193 | 0.54 | 0.83 |
| CommonJuniper | 240 x 290 | 0.77 | 1.44 |
| Leatherleaf | 320 x 170 | 0.60 | 0.70 |
| SweetGale | 544 x 132 | 0.79 | 0.89 |
| WinterberryHolly | 352 x 337 | 1.30 | 2.30 |
| SpeckledAlder | 432 x 615 | 2.92 | 5.01 |
| PussyWillow | 560 x 373 | 2.30 | 3.92 |
| RedOsierDogwood | 640 x 216 | 1.52 | 2.36 |
| Meadowsweet | 272 x 194 | 0.58 | 1.06 |
| Steeplebush | 368 x 111 | 0.45 | 0.89 |
| Raspberry | 352 x 285 | 1.10 | 1.41 |
| WildRose | 352 x 219 | 0.85 | 1.16 |
| StaghornSumac | 464 x 422 | 2.15 | 5.22 |
| Serviceberry | 704 x 289 | 2.24 | 4.22 |
| BeakedHazelnut | 752 x 276 | 2.28 | 3.38 |
| WildRaisin | 512 x 296 | 1.67 | 2.51 |
| RedElderberry | 688 x 273 | 2.07 | 2.97 |
| Bayberry | 352 x 600 | 2.32 | 12.71 |
| SweetFern | 512 x 186 | 1.05 | 4.97 |
| Lupin | 240 x 100 | 0.26 | 0.78 |
| LadySlipper | 128 x 102 | 0.14 | 0.56 |
| Fireweed | 352 x 83 | 0.32 | 0.75 |
| QueenAnne | 240 x 101 | 0.27 | 0.75 |
| Goldenrod | 352 x 88 | 0.34 | 0.78 |
| OxeyeDaisy | 256 x 59 | 0.17 | 0.63 |
| BlueFlag | 288 x 107 | 0.34 | 0.82 |
| Buttercup | 224 x 82 | 0.20 | 0.59 |
| MeadowGrass | 192 x 144 | 0.30 | 0.99 |
| Timothy | 272 x 129 | 0.39 | 1.37 |
| SoftRush | 272 x 137 | 0.41 | 1.26 |
| TussockSedge | 432 x 140 | 0.67 | 1.66 |
| OstrichFern | 416 x 132 | 0.60 | 1.30 |
| MarshMarigold | 112 x 126 | 0.16 | 0.52 |
| Bracken | 496 x 173 | 0.94 | new |
| Bunchberry | 256 x 89 | 0.25 | new |
| BogCranberry | 384 x 136 | 0.57 | new |
| SpeckledAlder.thicket | 576 x 353 | 2.24 | new piece |
| RedOsierDogwood.thicket | 544 x 235 | 1.41 | new piece |
| WildRose.thicket | 560 x 160 | 0.99 | new piece |
| Raspberry.thicket | 224 x 425 | 1.05 | new piece |
| Bayberry.thicket | 480 x 324 | 1.71 | new piece |
| LowbushBlueberry.mat | 320 x 114 | 0.40 | new piece |
| CommonJuniper.mat | 272 x 151 | 0.45 | new piece |
| OstrichFern.bed | 256 x 189 | 0.53 | new piece |
| Lupin.drift | 464 x 125 | 0.64 | new piece |
| Fireweed.drift | 176 x 360 | 0.70 | new piece |
| Goldenrod.drift | 352 x 177 | 0.69 | new piece |
| OxeyeDaisy.drift | 288 x 171 | 0.54 | new piece |
| Buttercup.drift | 240 x 162 | 0.43 | new piece |
| QueenAnne.drift | 336 x 170 | 0.63 | new piece |
| MeadowGrass.short | 352 x 83 | 0.32 | new piece |
| MeadowGrass.shortflowers | 144 x 228 | 0.36 | new piece |
| MeadowGrass.middle | 352 x 93 | 0.36 | new piece |
| MeadowGrass.middleflowers | 208 x 156 | 0.36 | new piece |
| Timothy.tall | 272 x 146 | 0.44 | new piece |
| Bracken.bed | 352 x 149 | 0.58 | new piece |
| Bunchberry.carpet | 272 x 102 | 0.31 | new piece |
| BogCranberry.mat | 368 x 83 | 0.34 | new piece |
| SoftRush.stand | 400 x 137 | 0.60 | new piece |
| TussockSedge.stand | 496 x 130 | 0.71 | new piece |

## The line for `docs/art/rigs/README.md`

> **`plants-land-6/`**: land plants, rig 6 (`LandPlantRig6`). Redraws the 36 land species of plant rig 5.1 under the same keys, and
> adds 24 group pieces (thickets, mats, drifts, meadow, wet stands) and three new species. Same light, maps and catalog format as
> `plants/`. Not yet in the game; see [`../land-plants-6-intake.md`](../land-plants-6-intake.md).

## To look at first in the game

1. One species, `WildRose`: does the crop and pivot stand right, does the wind bend it from the foot, does snow lie on top?
2. The brightness of the meadow beside pass 6 trees and the painted ground. From here it looks a little too bright.
3. The bend of wide pieces. The wind shears a quad by height, so a 3 m thicket moves as one body. If it looks like a board, give
   pieces less wind than singles.
4. Frame time in a meadow filled as above. This was not measured.
