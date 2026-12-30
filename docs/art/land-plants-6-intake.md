# Land plants 6: what the game side needs

For whoever takes `docs/art/rigs/plants-land-6/` into the game. The art session had no Unity, no graphics card and no C#: nothing
below has been run in the game, and the code notes come from reading main at `5bd701df67`.

## In short

- 36 land species redrawn under the same keys, stages, seasons and variants. **They can go in one at a time.**
- 28 **group pieces** (thickets, mats, drifts, meadow with its rims, wet stands). The game cannot place these yet.
- 3 new species: `Bracken`, `Bunchberry`, `BogCranberry`. They have no code yet.
- 53.3 MB for everything, against 73.4 MB for the 36 alone today.

## Changed after the first import

The plants went into the game with pages made before this change. To take it in, bake and import these nine keys again. Keys, looks,
widths (`widthM`), root points and the number of cells are the same.

| key | page before | page now | what changed |
|---|---|---|---|
| `MeadowGrass.short` | 368 x 86 | 336 x 107 | outline, all four maps |
| `MeadowGrass.shortflowers` | 368 x 89 | 128 x 307 | outline, all four maps |
| `MeadowGrass.middle` | 352 x 78 | 320 x 117 | outline, all four maps, `depthM` 0.58 to 0.95 |
| `MeadowGrass.middleflowers` | 272 x 104 | 128 x 273 | outline, all four maps, `depthM` 0.58 to 0.95 |
| `Timothy.tall` | 336 x 87 | 272 x 144 | outline, all four maps, `depthM` 0.42 to 0.95 |
| `RedOsierDogwood`, `RedOsierDogwood.thicket` | same | same | autumn colour, `unlit` only |
| `BogCranberry`, `BogCranberry.mat` | same | same | autumn colour, `unlit` only |

The counts that `PlantRig5CatalogTests` holds do not move: 39 plants, 28 pieces, 2680 cells, 24 dormant. Every height stays on its side
of the 0.5 m line (short under it, middle and tall over it, all under 1 m), and the footprints grow by 3 px at most to the sides and
not at all upward beyond 1 px. The spill reaches 11 px below the root; the rim rule keeps such pieces at least 1.2 of the map away from a
path, so it does not run over one. `depthM` is read for patches only, so the new depth moves no meadow piece.

## What it replaces

The land half of plant rig 5.1: the pages and cells of the 36 keys in the table below. The 14 shore and water species of rig 5.1
stay as they are, or come from the shore kit. Garden beds, hedges, planters and painted ground grass are not touched. No file
under `docs/art/rigs/plants/` changes, and its hashes still hold.

## Taking in the 36 species

`node docs/art/rigs/plants-land-6/bake.cjs <folder> [key ...]` writes `<Key>_0_<unlit|normal|light|detail>.png`, the names the
importer already looks for. `catalog.json` has the fields `PlantRig5Baker.Import` reads.

What has to change on the C# side:

1. **The count.** `PlantRig5Baker.Import` stops unless a catalog holds exactly 50 species. The land catalog holds 39 species and
   28 pieces. Let the importer read two catalogs: rig 5.1 for the shore keys, this one for the land keys. Entries with a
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
piece is covered by its height and its depth together; the meadow pieces are cut so that a villager is seen from the belt up.
The low grass of the short, middle and tall meadow pieces spills 0.36 m (7 px) **before** the pivot, except in winter. Those pixels lie on
the ground: they need no bend and no snow line. `depthM` does not count them. The rim pieces do not spill, so they are still the ones
to set beside a path.
Drifts and thickets are not made to be walked through.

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

Meadow has to cover, not gather. A steady grid does that better than patches.

| grass | step across | step deep, on the ground | **row step in the map** | pieces on 100 m² | covers | the same look again |
|---|---:|---:|---:|---:|---:|---|
| `MeadowGrass.short` and `.shortflowers` | 1.81 m | 0.78 m | **0.50** | 71 | 92 % | not within 3 m |
| `MeadowGrass.middle` and `.middleflowers` | 1.81 m | 0.78 m | **0.50** | 71 | 92 % | not within 3 m |
| `Timothy.tall` | 1.81 m | 0.78 m | **0.50** | 71 | 94 % | not within 1.5 m |

**Ground and map are not the same measure.** The ground is seen from 40 degrees, so a metre of depth is 20.6 px on the screen, while
one unit of the map is 32 px both ways. A row step on the ground times 0.643 is the row step in the map. An earlier form of this
table gave the ground figure alone, and `Meadow.Step.y` stands at 0.71 in the map, which is 1.10 m of ground. At that step the field
is 79 % covered (it was 67 % before the pieces got their spill); at 0.50 it is 91 %, for 42 % more meadow pieces. The pieces are now
drawn so that both work. Which one is worth its frame time is for the game side to measure.

Every second row is shifted by half a step and each piece moves at random by up to 15 % of a step. Of the looks that keep the
distance, take the one whose twin is nearest; if none is free, move the piece a little and try again. Draw from back to front.

- **Heights drift over the field**, in patches 3 to 6 m wide, and do not change from piece to piece. Low patches lie in the
  middle of a field too. A field of one height reads as carpet.
- **Tone:** `PlantClumpLaw.ToneFor` already gives neighbours one tint and changes it over about 11 m. Let the pieces wear it like
  any other plant. In winter the driest step warms the grey straw to tan; half its strength would do.
- **The rim:** where a field meets bare ground, set one row of `MeadowGrass.edgeback`, `.edgefront`, `.edgeleft` or `.edgeright` with
  the thin side outward, let the line wander by a metre, and leave a gap here and there. Go down from tall to short before it.
- **Winter** needs nothing: the pieces themselves are thinner then. The short field above is 71 % open snow. Looks 2 and 4 of every
  meadow piece are nearly buried on purpose: they make the clear patches. Do not take them for an error, and keep all four in the mix.

The ground under the meadow should be the painted grass. The part that is not covered shows it.

### Beside a path

**Greatest height beside a path: 0.5 m.** Within 1 m of its edge only `MeadowGrass.short`, `.shortflowers` and the rim pieces stand
(grass 0.35 m, flowers 0.5 m). On the near side, toward the camera, grass hides about 1.2 times its height of the ground
behind it, so its back row stays 0.5 m off the path. On the far side it may touch the edge. A path 1 m wide then stays open.

## How much may be planted

"Most on 100 m²" is for the thickest part of a patch. The meadow rows are measured. All others are worked out from the footprint
(seven tenths of the ground covered, more depth for tall ones) and are a suggestion to start from. Heights are the true size of
a single and the highest tip of a piece in summer.

| plant | seasons | clump sizes, m wide | height, m | sheet, px | most on 100 m² |
|---|---|---|---|---|---|
| LowbushBlueberry | 4 | single | 0.4 | 208 x 200 | 57 |
| SheepLaurel | 4 | single | 0.8 | 368 x 121 | 84 |
| Rhodora | 4 | single | 1.0 | 432 x 112 | 80 |
| BlackHuckleberry | 4 | single | 0.9 | 256 x 193 | 76 |
| CommonJuniper | 4 | single | 0.6 | 240 x 290 | 38 |
| Leatherleaf | 4 | single | 0.8 | 320 x 170 | 56 |
| SweetGale | 4 | single | 1.1 | 544 x 132 | 52 |
| WinterberryHolly | 4 | single | 2.4 | 352 x 337 | 54 |
| SpeckledAlder | 4 | single | 4.0 | 432 x 615 | 23 |
| PussyWillow | 4 | single | 3.4 | 560 x 373 | 30 |
| RedOsierDogwood | 4 | single | 2.2 | 640 x 216 | 39 |
| Meadowsweet | 4 | single | 1.3 | 272 x 194 | 98 |
| Steeplebush | 4 | single | 1.1 | 368 x 111 | 125 |
| Raspberry | 4 | single | 1.4 | 352 x 285 | 26 |
| WildRose | 4 | single | 1.3 | 352 x 219 | 42 |
| StaghornSumac | 4 | single | 3.4 | 464 x 422 | 20 |
| Serviceberry | 4 | single | 3.7 | 704 x 289 | 29 |
| BeakedHazelnut | 4 | single | 2.9 | 752 x 276 | 28 |
| WildRaisin | 4 | single | 2.6 | 512 x 296 | 43 |
| RedElderberry | 4 | single | 3.0 | 688 x 273 | 34 |
| Bayberry | 4 | single | 1.8 | 352 x 600 | 19 |
| SweetFern | 4 | single | 1.2 | 512 x 186 | 26 |
| Lupin | 4, no seedling in winter | single | 1.3 | 240 x 100 | 136 |
| LadySlipper | 4, no seedling in winter | single | 0.8 | 128 x 102 | 193 |
| Fireweed | 4, no seedling in winter | single | 1.3 | 352 x 83 | 163 |
| QueenAnne | 4, no seedling in winter | single | 1.2 | 240 x 101 | 140 |
| Goldenrod | 4, no seedling in winter | single | 1.3 | 352 x 88 | 145 |
| OxeyeDaisy | 4 | single | 1.0 | 256 x 59 | 263 |
| BlueFlag | 4, no seedling in winter | single | 1.2 | 288 x 107 | 142 |
| Buttercup | 4 | single | 0.7 | 224 x 82 | 123 |
| MeadowGrass | 4 | single | 0.9 | 192 x 144 | 101 |
| Timothy | 4 | single | 1.4 | 272 x 129 | 114 |
| SoftRush | 4 | single | 1.3 | 272 x 137 | 113 |
| TussockSedge | 4 | single | 1.3 | 432 x 140 | 44 |
| OstrichFern | 4 | single | 1.1 | 416 x 132 | 46 |
| MarshMarigold | 4 | single | 0.5 | 112 x 126 | 172 |
| Bracken | 4 | single | 1.0 | 496 x 173 | 27 |
| Bunchberry | 4 | single | 0.2 | 256 x 89 | 69 |
| BogCranberry | 4 | single | 0.2 | 384 x 136 | 51 |
| `SpeckledAlder.thicket` | 4 | 2.5 / 3.0 / 3.5 / 3.8 | 4.1 | 576 x 353 | 17 |
| `RedOsierDogwood.thicket` | 4 | 2.3 / 2.4 / 3.3 / 3.8 | 2.3 | 544 x 235 | 26 |
| `WildRose.thicket` | 4 | 2.4 / 2.8 / 3.3 / 3.8 | 1.3 | 560 x 160 | 28 |
| `Raspberry.thicket` | 4 | 2.9 / 3.1 / 3.6 / 3.8 | 1.3 | 224 x 425 | 27 |
| `Bayberry.thicket` | 4 | 2.7 / 3.3 / 3.3 / 3.9 | 1.9 | 480 x 324 | 23 |
| `LowbushBlueberry.mat` | 4 | 1.8 / 2.0 / 2.3 / 2.8 | 0.5 | 320 x 114 | 33 |
| `CommonJuniper.mat` | 4 | 1.6 / 2.3 / 2.6 / 2.8 | 0.7 | 272 x 151 | 32 |
| `OstrichFern.bed` | 4 | 1.8 / 2.2 / 2.4 / 3.0 | 1.0 | 256 x 189 | 34 |
| `Lupin.drift` | 4 | 1.8 / 2.3 / 2.6 / 2.8 | 1.4 | 304 x 175 | 35 |
| `Fireweed.drift` | 4 | 1.8 / 2.3 / 2.7 / 3.0 | 1.5 | 272 x 229 | 39 |
| `Goldenrod.drift` | 4 | 1.9 / 2.3 / 2.8 / 3.0 | 1.4 | 496 x 130 | 37 |
| `OxeyeDaisy.drift` | 4 | 1.6 / 2.0 / 2.4 / 2.8 | 1.1 | 224 x 211 | 41 |
| `Buttercup.drift` | 4 | 1.7 / 1.9 / 2.3 / 2.6 | 0.8 | 304 x 128 | 42 |
| `QueenAnne.drift` | 4 | 1.9 / 2.3 / 2.7 / 2.9 | 1.4 | 320 x 170 | 39 |
| `MeadowGrass.short` | 4 | 1.4 / 1.8 / 2.1 / 2.2 | 0.4 | 336 x 107 | 71 |
| `MeadowGrass.shortflowers` | 4 | 1.6 / 1.8 / 2.0 / 2.3 | 0.5 | 128 x 307 | 71 |
| `MeadowGrass.middle` | 4 | 1.4 / 1.8 / 2.1 / 2.5 | 0.7 | 320 x 117 | 71 |
| `MeadowGrass.middleflowers` | 4 | 1.4 / 1.8 / 1.8 / 2.2 | 0.7 | 128 x 273 | 71 |
| `Timothy.tall` | 4 | 1.4 / 1.8 / 2.1 / 2.4 | 0.9 | 272 x 144 | 71 |
| `MeadowGrass.edgeback` | 4 | 1.4 / 1.7 / 1.8 / 2.3 | 0.3 | 336 x 75 | one row, 55 on 100 m of rim |
| `MeadowGrass.edgefront` | 4 | 1.4 / 1.8 / 2.0 / 2.5 | 0.3 | 352 x 83 | one row, 55 on 100 m of rim |
| `MeadowGrass.edgeleft` | 4 | 1.0 / 1.5 / 1.8 / 2.0 | 0.3 | 288 x 81 | one row, 55 on 100 m of rim |
| `MeadowGrass.edgeright` | 4 | 1.4 / 1.4 / 1.7 / 2.2 | 0.3 | 304 x 83 | one row, 55 on 100 m of rim |
| `Bracken.bed` | 4 | 2.0 / 2.4 / 2.7 / 3.0 | 1.0 | 352 x 149 | 31 |
| `Bunchberry.carpet` | 4 | 1.4 / 1.8 / 2.1 / 2.3 | 0.3 | 272 x 102 | 40 |
| `BogCranberry.mat` | 4 | 1.6 / 1.6 / 2.0 / 2.5 | 0.3 | 368 x 83 | 38 |
| `SoftRush.stand` | 4 | 1.6 / 2.2 / 2.5 / 2.8 | 1.3 | 400 x 137 | 37 |
| `TussockSedge.stand` | 4 | 2.2 / 2.3 / 2.4 / 3.0 | 1.2 | 496 x 130 | 38 |

## Memory

11 bytes a pixel (`unlit` 4, `normal` 4, `light` 2, `detail` 1), MB = 1 000 000 bytes, mipmaps not counted. The 36 species take
33.6 MB (73.4 today), the three new ones 1.8, the 28 pieces 18.0. **Together 53.3 MB.** No look had to be dropped. Pieces add 28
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
| Lupin.drift | 304 x 175 | 0.59 | new piece |
| Fireweed.drift | 272 x 229 | 0.69 | new piece |
| Goldenrod.drift | 496 x 130 | 0.71 | new piece |
| OxeyeDaisy.drift | 224 x 211 | 0.52 | new piece |
| Buttercup.drift | 304 x 128 | 0.43 | new piece |
| QueenAnne.drift | 320 x 170 | 0.60 | new piece |
| MeadowGrass.short | 336 x 107 | 0.40 | new piece |
| MeadowGrass.shortflowers | 128 x 307 | 0.43 | new piece |
| MeadowGrass.middle | 320 x 117 | 0.41 | new piece |
| MeadowGrass.middleflowers | 128 x 273 | 0.38 | new piece |
| Timothy.tall | 272 x 144 | 0.43 | new piece |
| MeadowGrass.edgeback | 336 x 75 | 0.28 | new piece |
| MeadowGrass.edgefront | 352 x 83 | 0.32 | new piece |
| MeadowGrass.edgeleft | 288 x 81 | 0.26 | new piece |
| MeadowGrass.edgeright | 304 x 83 | 0.28 | new piece |
| Bracken.bed | 352 x 149 | 0.58 | new piece |
| Bunchberry.carpet | 272 x 102 | 0.31 | new piece |
| BogCranberry.mat | 368 x 83 | 0.34 | new piece |
| SoftRush.stand | 400 x 137 | 0.60 | new piece |
| TussockSedge.stand | 496 x 130 | 0.71 | new piece |

## The line for `docs/art/rigs/README.md`

> **`plants-land-6/`**: land plants, rig 6 (`LandPlantRig6`). Redraws the 36 land species of plant rig 5.1 under the same keys, and
> adds 28 group pieces (thickets, mats, drifts, meadow and its rims, wet stands) and three new species. Same light, maps and catalog format as
> `plants/`. Not yet in the game; see [`../land-plants-6-intake.md`](../land-plants-6-intake.md).

## To look at first in the game

1. One species, `WildRose`: does the crop and pivot stand right, does the wind bend it from the foot, does snow lie on top?
2. The brightness of the meadow in the game's light. It was toned to the grass of ground pass 10 at summer noon (short 123 on ground
   of 95). On today's ground it stands out a little more.
3. The bend of wide pieces. The wind shears a quad by height, so a 3 m thicket moves as one body. If it looks like a board, give
   pieces less wind than singles.
4. Frame time in a meadow filled as above. This was not measured.
