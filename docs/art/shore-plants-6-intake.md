# Shore plants, rig 6: the intake

What the game side needs to take in `docs/art/rigs/plants-shore-6/`. The art is finished as rig source, a catalog and proofs.
**Nothing here has been run in Unity**, and nothing in the game changes until the steps below are done. What the kit holds, and
how it was checked, is in its `README.md`.

## In one minute
- The 14 shore plants of rig 5.1, redrawn. Same keys, codes, stages, seasons, variants and five depths. Swappable one at a time.
- Three new plants, with codes 54 to 56 set aside for them.
- 55 pieces the game cannot place yet: beds, drapes, stands, a marram line, raked beds.
- New floating sheets with a new `DriftWeed.json`; washed-up clumps and a wrack line, which the game cannot place yet.
- 75.7 MB of texture for all of it at 11 bytes a pixel. Today's 14 plants alone take 88.2 MB. **The plants without any piece take 15.3 MB.**

## Decided
By the owner, 23 December 2026:

1. **First into the game:** the 14 redrawn plants and the kelp's colour setting (A), and the floating weed (C). They need no new system.
2. **Then the beds and stands** (D), and **the three new plants** (B). They get codes, after the land plants: 54, 55 and 56.
3. **St Peters and Nine Mile Creek are planted again** with these plants, as a job of its own, **after the owner has seen the new weed in
   the game**. Until then both keep the fifth, older look in some places (see "Which old sets this replaces").
4. **Bayberry and sweet fern** belong to the land plants, which have drawn them.

The wrack line (E) has no date yet.

**Start after the land plants are in** (pull request 1932, "meadows, ferns and flower drifts on St Peters"). It changes the importer and the
plants' assets, and takes codes 51 to 53. What is said about the importer below was read there on 23 December, before it was merged,
so look again. Its rules were repeated in Node on this kit's catalog: all 4,080 cells of the 17 plants pass, and the 14 have exactly
the cells of rig 5.1. That is not a run in Unity.

## Plant by plant
**Ground** is where the planting recipes (`Data/Plants5/Recipes`) set the plant today, by the terrain's own names. It does not change; for the
three new plants it is a proposal.

| Plant | States drawn | Pieces | Its page, px | Largest piece page, px | Ground |
|---|---|---|---|---|---|
| `SugarKelp` | dry, awash, covered | beds 1.5, 3, 5 m | 448 x 544 | 618 x 563 (`.bed5`) | Irishmoss |
| `IrishMoss` | dry, covered | beds 1.5, 3, 5 m; raked and half grown 1.5, 3, 5 m | 736 x 75 | 788 x 229 (`.bed5`) | Irishmoss |
| `Eelgrass` | dry, awash, covered | beds 1.5, 3, 5 m | 432 x 307 | 1210 x 271 (`.bed5`) | Eelgrass, Ripple |
| `KnottedWrack` | dry, awash, covered | beds 1.5, 3, 5 m; drapes 1.5, 3 m; raked and half grown 1.5, 3, 5 m | 330 x 401 | 814 x 324 (`.bed5`) | Musselbed, Rockweed |
| `Bladderwrack` | dry, awash, covered | beds 1.5, 3, 5 m; raked and half grown 1.5, 3, 5 m | 602 x 196 | 532 x 597 (`.bed5`) | Rockweed, Silt, Talus |
| `SeaLettuce` | dry, covered | none | 285 x 188 |  | Foreshore, Mud, Rockweed |
| `Cordgrass` | dry, in 0.5 m, in 1 m | stands 1.5, 3 m | 516 x 374 | 1285 x 262 (`.stand3`) | Marsh, Silt |
| `Glasswort` | one | stands 1.5, 3 m | 190 x 134 | 269 x 260 (`.stand3`) | Silt |
| `SaltmeadowHay` | one | stands 1.5, 3 m | 140 x 267 | 302 x 276 (`.stand3`) | Marsh |
| `BlackRush` | dry, in 0.5 m, in 1 m | stands 1.5, 3 m | 339 x 98 | 512 x 237 (`.stand3`) | Marsh |
| `Cattail` | dry, in 0.5 m, in 1 m | stands 1.5, 3 m | 288 x 631 | 523 x 540 (`.stand3`) | Marsh, Mud, Sedge |
| `Threesquare` | dry, in 0.5 m, in 1 m | stands 1.5, 3 m | 398 x 163 | 686 x 273 (`.stand3`) | Marsh |
| `MarramGrass` | one | stands 1.5, 3 m; line 3 m | 247 x 180 | 175 x 458 (`.stand3`) | Marram, Sand |
| `BeachPea` | one | stands 3 m | 343 x 221 | 377 x 221 (`.stand3`) | Marram |
| `HorsetailKelp` | dry, awash, covered | beds 1.5, 3 m | 985 x 177 | 845 x 193 (`.bed3`) | (new) Irishmoss, Ledge |
| `Dulse` | dry, covered | none | 266 x 135 |  | (new) Irishmoss, Rockweed |
| `SeaLavender` | one | stands 1.5, 3 m | 207 x 75 | 703 x 86 (`.stand3`) | (new) Marsh |

The young have the same states, except that a marsh plant too short to stand out of the water keeps its dry picture. Loose weed: one page of its own, and four floating sheets.

## A. The 14 plants
The catalog has the form of `docs/art/rigs/plants/catalog.json`. What differs for a reader:

1. **States share a picture.** Several cells give the same `x, y, w, h`. `PlantRig5Baker.Import` gives each cell its own rect
   from the catalog, so it already works. Do not add a check that rects differ.
2. **`heightM` is the height to compare with the water, not the drawn height.** `PlantField.RefreshSite` draws a plant under the
   water when the water over its root is at least `heightM`, and on top of it otherwise. Each picture serves a span of depths (up
   to 0.25 m, to 0.75, to 1.5, over). A picture with its wet part painted is told a height just above its span, a whole one a
   height just below it. So no painted wet part is drawn under the sea, and no covered plant stands dry on top of it. Two states can
   share a picture and still have different heights, so **read `heightM` per cell**, as the baker does now.
3. **One line brings them in.** `docs/art/plant-catalogs.json` says which kit draws which plant. The 14 keys left in the row of
   `docs/art/rigs/plants` are exactly these 14: change that row's `source` to `docs/art/rigs/plants-shore-6` and run *Bake Plant Catalogs*. The
   page names match (`<key>_0_<channel>.png`). To try one plant first, give it a row of its own.
   **A test to extend:** `PlantRig5CatalogTests.CatalogDimensionsAndStates` wants a line for this kit: 17 single plants, no pieces in
   `species`, 4,080 cells. It also expects 24 dormant states of every kit, and this one has none, so that number has to become part of the line.
4. Pages are single, at most 2048 px, one plant a page.

Two shore keys of rig 5.1 are **not** here: `Bayberry` and `SweetFern`. They are dry-ground shrubs, though they carry `shoreplant.*` ids and
five depths each. `docs/art/rigs/plants-land-6/` draws them.

### What will look different, and the settings to turn
| Setting | Now | Set to | Why |
|---|---|---|---|
| `Plant_SugarKelp.asset` `UnderWaterTintAmount` | 1 | 0 | it paints blue kelp back to brown. The new kelp is never blue |
| the same, `UnderWaterShade` | 0.8 | 1 | the darkening made up for the old bright blue. Lower it again only if the kelp looks too light |
| `UnderWaterTint` on the others | off | off | nothing to do |

**A test holds the old kelp setting.** `PlantFieldUnderWaterTests` wants the kelp's `UnderWaterTintAmount` above 0 and its `UnderWaterShade` below 1.
Both were right for the blue kelp. Change the two lines together with the setting, and say why in the pull request. If the kelp
then looks too light over the bottom, a shade of 0.9 keeps the second line as it is.

- **Deep weed may show where it was hidden before.** Rig 5.1 cut away the lower part at 2 m, and wrack and lettuce vanished. Rig 6
  is whole at every depth, and only the water hides it. If the deep bottom gets busy, turn that species' `UnderWaterShade` down,
  or its scatter weight on the deep bands. Do not go back to cutting the picture.
- Weed that lies dry is drawn downhill of its root (down the screen, a little east). The root is still the pivot.
- All plants near one depth change picture at the same moment, as today, but the change is larger now: weed lies down. A few
  centimetres of offset per plant, from the hash of its place, added to `over` before `StateFor` would make a bed go down in a ripple.
  Use the same offset in `IsSubmerged`, or a plant can be on the wrong side of the water for a moment.

## B. The new plants
The land plants take 51 to 53. These three get the next ones. **No code is written anywhere yet.** 57 to 63 stay free.

| Code | Key | Id | Habitat | Height, m | Elevation band, as its neighbours in `species-ids.json` |
|---|---|---|---|---|---|
| 54 | `HorsetailKelp` | `shoreplant.horsetail_kelp` | fringe | 2.38 | -3.45 to -2.2, below the lowest tide, among the deepest sugar kelp |
| 55 | `Dulse` | `shoreplant.dulse` | fringe | 0.38 | -3.45 to -1.07, as Irish moss, on rock only |
| 56 | `SeaLavender` | `shoreplant.sea_lavender` | highmarsh | 0.44 | 0.85 to 2.4, as saltmeadow hay, thin |

## C. The floating weed
Copy `loose/DriftWeed.json` and its four sheets over `Assets/_Project/Art/Sprites/Shore/Drift/`, then run *Slice Drift Weed Sheets* and
*Build Drift Weed Kit*. The four kinds, 14 drawings, cells and three rows are the old ones; every point is new.

- `y_foreshorten` is 0.643, the true 40 degree camera. The old file had 0.72. `DriftWeedKitBuilder` reads it from the file.
- `sizeM` keeps the old kit's 14 numbers, because `DriftWeedKitContentTests` pins them and the merging reads them. The drawings are
  within about 12 % of that size, except the largest torn mat: it is drawn 1.6 m and told 2.0, to leave a clear edge in its cell.
- `ramps` holds six tones a row, not named steps. The builder does not read them.
- The owner's four rulings of 23 July 2026 stand in the new file word for word (`_ruled`). A test looks for them.
- **Tests that pin the old drawing**, all in `DriftWeedSheetSliceTests`: the float points in `Sheets`, and `RigPath`, which has to be
  `docs/art/rigs/plants-shore-6/shorePlantRig6.js`, the rig whose sha256 the file gives. The new float points, in cell order:

| Kind | Float point of each drawing, px |
|---|---|
| `Bladderwrack` | (24, 17), (22, 17), (24, 17), (22, 18) |
| `SugarKelp` | (30, 18), (28, 18), (32, 17) |
| `Eelgrass` | (16, 10), (15, 12), (15, 11), (15, 12) |
| `TornMat` | (32, 24), (32, 23), (32, 23) |

  Sizes, points and metres meet the rules of `DriftWeedKitContentTests`; `checks/check.cjs kept` looks at the same things.

## D. Beds, drapes and stands
**The land plants bring a way to place groups** (`PlantGroupDef`, `PlantField.Groups.cs`): one asset a piece, `Group_<key>.asset`, with the
role `Patch`, set in the strong middle of a clump in place of the single plants there. It has the wind setting that pieces need
(`WindScale`; 0 for a dry bed). Build on that. Three things it does not do yet, and the shore needs:

- **It always draws depth 0.** `RefreshSite` looks a group up with tide 0, so a bed would lie dry on the bottom at high tide. It has to use the
  depth, as single plants do. The pieces here have cells for all five.
- **One `Patch` for each plant.** With `.bed5`, `.bed3` and `.bed2` in the list the last one wins. Beds of three sizes are what keeps
  the flats from repeating. Until there is a choice by size, take `.bed3`.
- **Pieces are read from `species`**, with `main`, four `widthM` and `depthM`. Here they stand in a list of their own, `pieces`, with `species` and `metres`.
  It is a small change to this kit's `bakeShore.js`, best made when the beds are taken in.

What follows was written before that and is the longer way: what a bed layer for the shore should do.

The scatter gives each half-metre cell one plant, and a 63-code byte to say which. **A bed needs no code**: it is a second way to
draw a plant that is already there. One way to do it, all derived at load, nothing saved:

1. `PlantSpeciesDef` gets a list of pieces: name, kind, metres, and cells like today's with a page index. Append the pieces' pages to
   `Pages`, so a chunk's (species, page) key still separates them.
2. After the scatter, walk the field on a coarse grid (about 2.5 m), in a fixed order. At each point take the clump field
   (`PlantClumpLaw.Field`) and the species that most plants within 1.5 m have.
3. Where `Core` is 1 at the point and at four points 1.6 m round it, set a `.bed5`. Where it is 1 at the point and at four points
   1 m round it, a `.bed3`. Where `Core` is over 0.6, a `.bed2`. Skip a point closer than about two thirds of the two radii to a bed
   that is set: beds should overlap at their thin rims, not stack.
4. Pick the variant from the hash of the point. If the same picture lies within 4 m, take the next variant; if all four do, set none.
   (`checks/check.cjs repeat` does this over 30 x 30 m: no twin within 4 m.)
5. Remove the single full-grown plants of that species inside about 0.6 of the bed's radius. Leave the young ones and the rim: they
   hide the edge.
6. A bed takes the water depth at its own middle. On steep ground use `.bed2` only, or one end will lie dry while the other should float.

The same steps with `.stand3` and `.stand2` make a marsh. Set seedling and young cordgrass out in front of the first stands, thinning onto
the mud, or the marsh starts as a wall (`sheets.cjs`, `shorePlants`). Marram: `.line3` along the dune's foot and crest, `.stand3` behind, bare sand
between. `KnottedWrack.drape3` and `.drape2` want a ledge: the pivot goes **on the lip**, the weed hangs down the screen from it. The cliff
and rock kits know where their lips are; hand-placed is fine to begin with.

- **Season:** beds have two looks. Spring and summer give one picture, autumn and winter the other. All four are in the catalog, sharing rects.
- **Sorting:** beds are of the `fringe` and `mid` habitats, which already lie flat under hulls and people. **A stand is one picture with
  one pivot**, so a person inside a 3 m stand is in front of all of it or behind all of it. Use `.stand2` where people walk.
- **Shellfish picking beds** stay drawn above the weed. Nothing here changes that.
- **Wind needs a change for pieces.** `PlantField.BuildChunk` bends a picture from nothing at the pivot to the full sway at its top.
  For one plant the top is its tips. For a bed the top is its far rim, so in wind the far half would slide over the mud by up to 0.16 m
  while the near half stood still. For a dry bed or a drape write 0 for the bend (`roots`, third number). A covered bed can keep the 0.12 m
  underwater sway. For a stand, start with a third of the bend and judge it by eye. Set the foot-bend flag off for every piece, or a whole
  bed leans when someone passes its middle. The snow still reads the `detail` map's part number, and that is as in 5.1.

### Raking, later
`.cut3` is `.bed3` just raked, `.half3` the same bed half grown back, same patch for the same variant. Swap the piece in place. If the
day of the raking is saved, the look follows from the date, so nothing else is saved.

## E. The wrack line and the washed-up weed
`loose` in `catalog.json` places 26 drawings on one page, in two looks a year: 12 washed-up clumps, 8 lengths of line, 6 scraps.

- **The line** is eight pieces. `from` and `to` are the pixels where each joins its neighbours. Walk the high-tide contour; set the next
  piece's `from` on the last one's `to`; of the pieces not used in the last four, take the one whose heading fits the contour best.
  `sheets.cjs` (`wrackLine`) does exactly this. Leave a gap now and then and put a `scrap` near it. Never stop it
  dead: end on the thinnest length (piece 5), then three or four scraps further and further apart.
- **Washed-up clumps**: `wisp`, `clump` and `mat`, four of each, in the old cell sizes. The old ones are in
  the game as `Sprites/Shore/SeaweedWisp.png`, `SeaweedClump.png` and `SeaweedMat.png`, but no scene or asset uses them, and
  `SeaweedLibrary.TierSprites` is empty. When a floating clump strands, the game keeps its floating picture. So these need a place to be
  drawn: scattered along the wrack line is the natural one.

## Which old sets this replaces
| Old | Replaced by |
|---|---|
| the 14 shore plants of `plants/plantIsoRig5.js` | the same 14 keys here |
| `driftWeedRig.js` and `Sprites/Shore/Drift/` | `loose/` |
| `seaweedRig.js` and `Sprites/Shore/Seaweed*.png` (nothing draws them now) | `washed` in `loose` in the catalog |
| `shorePlantRig.js`, `Sprites/Shore/Plants/`, `ShorePlantDef`, `ShorePlantTideView` | the same keys here. **The brief does not mention this fifth set.** Both `StPeters.unity` (30 references) and `NineMileCreek.unity` (1,374) still use it, so those places will keep the old look until they are planted again |
| the cliff-foot growth | not replaced. Its rockweed tones are the ones used here |

The old rig files stay: their bytes are checked.

## Texture memory
Per plant and per piece in the kit's `README.md`. In steps, at 11 bytes a pixel:

| Taken in | MB |
|---|---|
| today, the 14 plants | 88.2 |
| A: the 14 plants redrawn | 15.3 |
| and the three new ones | 17.8 |
| and the beds, drapes, stands and the line, without raking | 68.3 |
| and the raked beds | 74.6 |
| and the loose weed | 75.7 |

Nothing had to be dropped to fit under 85 MB. Beds and drapes have two looks a year, as asked, and raked beds have one.

## Where the brief was wrong or short
Its facts held when measured again, with these notes:
- There are five looks for shore plants in the game, not four: see `shorePlantRig.js` above.
- Speckle on the **dry** drawings is a little higher than the brief's 4 to 26 % (up to 31 %, knotted wrack). Its figures are averages over the depths.
- 5.1 has 16 shore plants, not 14: also `Bayberry` and `SweetFern`.
- `DriftWeed.json` squashes by 0.72, but a 40 degree camera squashes by 0.643.

## For `docs/art/rigs/README.md`
One line, to be added when the art branches are in:

> **`plants-shore-6/`** → `ShorePlantRig6`: everything that grows in or beside the sea, and the weed that comes loose. 17 plants, 55 bed,
> drape, stand and raked pieces, floating weed, washed-up clumps and the wrack line. Replaces the 14 shore plants of `plants/`,
> `driftWeedRig.js`, `seaweedRig.js` and `shorePlantRig.js` once taken in. Intake: `docs/art/shore-plants-6-intake.md`.

## To look at in the game
- [ ] Weed through the real water at 0.3, 1 and 2.5 m, noon and night: can it be seen, and is any of it too bright?
- [ ] The wet part of awash weed against the real water. The game draws a half-covered plant on top of the water, so the water does not darken
      it: the picture does, by one tone. Is that enough?
- [ ] The moment the tide turns weed over: does it jump?
- [ ] Beds under boats, and shellfish beds over weed.
- [ ] Frame time with beds in place of many single plants. It should be cheaper: one 5 m bed is one
      picture and holds as much weed as 10 to 17 single plants.
