# Ground pass 10: what the game needs to take it in

The art is in `docs/art/rigs/ground-10/`. Nothing in the game has been changed, and **nothing here has been run in the game**: it was
drawn and checked in Node, on a machine without Unity. Line numbers are from `main` at `5bd701df` and will drift.

## Decide these first

1. **St Peters is painted at full strength.** In `StPetersSplatA.png` every grass cell but three holds 255, and the shader reads 255 as
   the full step. Take this pass in as it is and the whole island becomes rank meadow. The fields have to be repainted: 128 for ordinary
   grass, 255 only where nobody goes. **Thin turf beside paths needs a change in the shader first**, because no painted value can show it
   today: see "Which painted value gives which step".
2. **No lawn is painted** on St Peters or Nine Mile Creek. The lawn's place (`SplatE`, blue) is empty there and on Rice Point; only
   Cumberland uses it. The new lawn will not be seen in the village until yards are painted with it.
3. **Mowing stripes are not drawn anywhere yet.** The brief says that the game draws them live. `YardStyles.cs` names a striped style,
   but no shader draws a stripe. The lawn tiles are plain, so stripes can go over them when that is built.
4. **Neighbouring steps are cross-faded.** `TSA_SampleMat` mixes two steps by the painted strength, so a strength of 0.25 shows half of
   each picture on top of the other: soft doubled marks, and colours outside the palettes. Choosing one step per texel, with the ragged
   edge that kinds already use against each other, would keep the drawing whole. Until then paint grass at 128 and 255 only.

## Which painted value gives which step

With the cross-fade gone, the strength picks the nearest step: under a quarter is sparse, a quarter to three quarters is middle, more is
full. But the strength is not the painted value alone. `TSA_GroundWeights` mixes the paint with the ground that the height gives, and that
ground always counts as middle. Worked out from the shader's own sums and its default blend settings, not seen in the game:

| Painted value (0 to 255) | Grass, where the height gives grass too | Any other kind, painted over grass |
|---|---|---|
| 0 | middle: nothing is painted | not there |
| 1 to 37 | middle | not there |
| 38 to 63 | middle | sparse, in scattered clumps on up to a tenth of the ground |
| 64 to 191 | middle | middle, on a tenth of the ground rising to nine tenths; half of it at 128 |
| 192 to 206 | middle | full, on nearly all of it |
| 207 to 217 | full | full, on nearly all of it |
| 218 to 255 | full | full, on all of it |

So as the shader stands:

- **Thin turf never shows** on ground that the height calls grass. The lowest strength that any value gives there is 0.44.
- **A kept lawn, a sparse woods floor or a middle heath can never cover the ground.** By the time a kind is solid it is at its full step.

Two rules would put all three steps in the painter's hands:

1. Where a kind is painted at all, its painted value alone picks the step.
2. A kind takes the whole of the ground from 32 upwards, and only the values below that make its ragged edge.

| Painted value, with both rules | What shows |
|---|---|
| 0 | what the height gives, at its middle step |
| 1 to 31 | the ragged edge, in the sparse step |
| 32 to 63 | sparse, solid. Paint 48 |
| 64 to 191 | middle, solid. Paint 128 |
| 192 to 255 | full, solid. Paint 255 |

**Keep rule 2 to Grass, Lawn, Woodsfloor, Heath and Tilled.** Nine Mile Creek's weed beds are painted mostly below 72 so that they lie
thin over the bottom, and rule 2 would make them solid. St Peters holds 255 nearly everywhere, so neither rule changes it. Cumberland's
golf course is the one to look at, because its lawn is painted from 72 to 255.

## Names, and places on the map

A material's name and step make the file name: `Woodsfloor_Lo.png`, `Woodsfloor.png`, `Woodsfloor_Hi.png`, each with `_normal`, `_light`
and `_detail`.

| New kind | Number | Splat channel | Slices | Takes over from |
|---|---|---|---|---|
| Woodsfloor | 21 | F green | 63 to 65 | Grass under trees |
| Heath | 22 | F blue | 66 to 68 | Grass and some Sedge on the barrens |
| Tilled | 23 | F alpha | 69 to 71 | Dirt rectangles in gardens |

These are the last three places. F green, blue and alpha are zero in all four painted regions today: St Peters, Nine Mile Creek, Cumberland
and Rice Point.

To add, always at the end of the list:

- `TerrainSplatBrush.cs`: `MaterialNames` and `MaterialCount`.
- `TerrainTexArrayBuilder.cs`: `Order256`.
- `HiddenHarboursTerrainSplat.shader` and `TerrainSplatAlbedo.hlsl`: `HH_MAT_COUNT`, `MAT_SLICE`, `MAT_METRES` (8), `MAT_OFFSET` (1), the
  reading of the sixth map, and the fallback colours.
- `TerrainPlanTypes.cs` and `TerrainPlanMaps.cs`, which stop at Path.
- `materials.json`, with `chunkOffset` true for all three.

## What each new tile replaces

Every tile is 256 x 256 px, 8 m across, and comes as four maps. `*` stands for the three steps `_Lo`, none, `_Hi`. The season rows are
the kind's rows in `GroundSeasons.json`; that file is all that a change of season needs.

| Kind | Tiles | In place of | Season rows | Memory |
|---|---|---|---|---|
| Grass | `Grass*`, `Grass_v2*`, `Grass_v3*` (9) | `Grass*`; `v2` and `v3` are new, slices 72 to 77 | 42 | 9 MB, was 3 |
| Lawn | `Lawn*` (3) | `Lawn*`, which had a colour map and no other | 12 | 3 MB, as now |
| Marsh | `Marsh*` (3) | `Marsh*` | 21 | 3 MB, as now |
| Ripple | `Ripple*` (3) | `Ripple*` | 9 | 3 MB, as now |
| Foreshore | `Foreshore*` (3) | `Foreshore*` | 9 | 3 MB, as now |
| Woodsfloor | `Woodsfloor*` (3) | nothing; painted where Grass is now, under trees | 24 | 3 MB, new |
| Heath | `Heath*` (3) | nothing; painted where Grass and Sedge are now, on the barrens | 17 | 3 MB, new |
| Tilled | `Tilled*` (3) | nothing; painted where Dirt is now, in gardens | 10 | 3 MB, new |

Ripple and Foreshore are the same in all four seasons. Two things change more than the look:

- **The sparse marsh is now open mud with a few clumps**, where today's is as green as the other two steps.
- Ripple and Foreshore hold no painted water: the live wetness has to do it.

Everything else in pass 9 stays as it is.

## Picking between the three grass tiles

For each 8 m square of the world, choose tile 1, 2 or 3 from a hash of the square's whole-number position, with no clock and no frame
count in it. Within a step, any of the three fits beside any other, any way round. Between steps the usual blend applies.

**Set `MAT_OFFSET` to 0 for Grass.** Today each 32 m block slides its tiles by a random part of a tile, which makes a straight cut along
the block's edge. Three tiles do the same job without the cut, but only while the squares line up.

The palette rows, heights and checksums differ between the three, so the choice must pick the slice for all four maps together.

## Colour by season

`GroundSeasons.json` has one row for every palette in `TerrainRelight.json`, in the same order, tile by tile. A row holds `spring`,
`summer`, `autumn` and `winter`, each five colours from dark to light, and its surface class.

- The light map already says which palette and band a texel is. Changing season is a change of the ramp texture and of nothing else.
- `summer` is the bake. The colour map is only right in summer; in other seasons the colour has to come from the ramp.
- The ramp is 81 wide with one row a slice. Four seasons are four sets of rows, or one set filled again when the season turns.
- To pass slowly from one season to the next, mix the two ramps, not two pictures.
- Kinds that this pass did not draw have no seasons. They keep the ramp they have.
- **`nightOption`, at the end of the file, is optional.** At night the three grasses come out nearly one colour. It holds grass's 42 rows
  again, thin turf 15 % lighter and rank meadow 24 % darker, to be worn at night only. In the kit's own night that takes thin and middle
  from 4 to 9 apart to 11 to 15, and middle and rank from 3 to 5 apart to 7 to 15. Fade it in with dusk. Leave it out and nothing else changes.
- **Switch off the winter browning** (about line 680 of the terrain shader) for Grass, Lawn and Marsh once they have a winter set. It
  multiplies them by a warm brown, and over straw that would be done twice.

## Snow

The terrain shader names its snowy kinds by number (about line 672), so the three new kinds get none until they are added.

| Kind | Snow |
|---|---|
| Woodsfloor | in full, but thinner under trees if that is ever wanted |
| Heath | in full |
| Tilled | in full: the winter colour is the bare soil between falls |

Paving comes through the road kit, which decides snow by route class. A walk is worn clear down the middle. A cobbled street on the lane class
should ask for `snow: 'trodden'`, as the review scene does, or it gets two wheel tracks.

## The lawn's new maps

The slices for the lawn's normal, light and detail maps exist already and are blank, so they cost nothing more. The importer and
`TerrainKitPass9BytesTests` expect the lawn to have none; both need a deliberate change.

## Memory

One step with four maps is 1 MB unpacked. Per kind it is in the table above.

By the brief's count that is 81 steps of the 84 allowed. The count includes Bank, which the game does not load; the game itself goes
from 63 slices to 78. With mipmaps, by the figure in ADR 0047, that is about 72 MB to about 89 MB on the graphics card, and the same again
if the readable copies are kept. This is worked out, not measured.

If that is too much, drop `Grass_v3_*` first: two tiles already break most of the repeat, and it saves 3 slices.

## Tests that will need a deliberate change

`TerrainKitAlbedoBytesTests`, `TerrainKitPass9BytesTests`, `TerrainArrayImporterTests` (counts 63), `TerrainArrayReferenceTests`,
`TerrainSplatBrushTests`, `TerrainSplatBandPinTests`, `ShallowsFloorShaderTests`, `TerrainPxFlipPlatePlayTests`, `ShoreGrowthTests`, and the
fixtures `TerrainArrayByteBaseline.json` and `DemoContentBudget.json`. Found by reading; none was run.

## Rows in a garden

Tilled has no furrows, so that a plot can run any way. Three ways to add rows, best first:

1. **A drill as a thin strip along a curve**, as the road kit lays a path: a low rounded ridge about 0.35 m wide, in the tilled soil's own
   colours, repeated every 0.7 to 0.9 m and turned to follow the plot. It has height, so the evening sun picks it out.
2. The yard kit's `potatoDrills` and `vegRows`, set on the soil. They exist now and suit a kitchen garden.
3. A second tile with the rows baked in. Not advised: it runs one way only, and costs a place.

## Village paths

`VillagePaths10` adds two values for a road kit route's `surf`: `cobble` and `flag`. A route may also carry `sills` (metres along it where a
row of long stones lies across: gates, changes of kind) and `fray` (metres over which each end comes apart). They take none of the 24 places.

- St Peters has no road layer today: its paths are Path at full strength on the map. Nine Mile Creek has one. The village needs the same.
- School Lane is the one to pave. Paving belongs in the village only; beyond the last house the lane should fray into earth.
- Which of the kit's own surfaces are ready is in `rigs/ground-10/README.md`.

## Three more kinds, if there were room

1. **Working yard.** Packed grit and broken shell, then ruts and oily dark earth, then loose gravel and scrap: the ground of wharves, boat
   sheds, driveways and the fish plant. The places where people work have no ground of their own.
2. **Hayfield.** Close stubble, then mown swathes, then grass standing ready to cut. It would give August its own look and mark a farm
   from a wild field.
3. **Bog.** Wet moss in low red and green hummocks, dark between. It would let Sedge give up its two painted ponds.

## The line for `docs/art/rigs/README.md`

> - **ground-10/** → `GroundRig10`, `VillagePaths10`: the painted ground, pass 10. Grass, lawn, marsh and flats redrawn; woods floor, heath
>   and tilled soil; four seasons; beach cobble and flagstone through road kit v4. Loads `terrain/pass9` and edits nothing in it. Not wired in:
>   see [`../ground-10-intake.md`](../ground-10-intake.md).
