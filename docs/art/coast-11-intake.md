# Coast 11 intake: cliffs, joins, floor, beach and rocks

Art source: [`docs/art/rigs/coast-11/`](rigs/coast-11/README.md). Nothing here is imported yet. **No game test was run**:
this was made without an engine or a GPU. The checks are Node checks and the light on the sheets is a port of the cliff relight.

Look first at `rigs/coast-11/review/shore-scene.png` (a 9 m headland) and `bank-scene.png` (a 2 to 3 m bank): today on the left, this on the
right, the same plan.

`node docs/art/rigs/coast-11/bakeCoast11.js <outDir>` writes every picture named below, a `manifest.json` with sizes and hashes,
and three ready-made painter scripts.

## 0. Decided by the director, 2026-12-23

1. **The two rock colourings meet on a hard line** under a `Gully` or a `Buttress`. No 6 m block blend (section 2).
2. **The live effects that draw stripes are turned off or right down** (section 3). The numbers there are where to start. The last word on each
   is how it looks in the game.
3. **Each region loads only the join pieces it uses** (section 5). Not all 143.9 MB at once.
4. **Rock faces go in first.** The soil face is judged in the game after that, with grass and joins over it, before any more is drawn.
5. **No extra pieces for low banks yet.** `Buttress3` and the rockfalls do that work until the low banks have been seen in the game.

## 1. What replaces what

| new, from the bake | replaces | notes |
| --- | --- | --- |
| `faces/Sandstone_<dir><slope>_{index,normal,mask}` | the kit's `Art/Terrain/Cliffs/Faces/Sandstone_*` | red-brown |
| `faces/SandstoneTan_*` | `Art/Terrain/CliffStyles/Coursed/SandstoneCoursed_*` | tan |
| `faces/Till_*` | `Art/Terrain/Cliffs/Faces/Till_*` | soil |
| `lips/TurfLip`, `_Bank`, `_Edge`, `_Ledge` | `Art/Terrain/CliffStyles/TurfLip/*` | same sizes, same edge rows, same four alpha levels |
| `lips/LipSeasons.json` | nothing | five grass colours for each of four seasons |
| `floor/<Name>{_Lo,,_Hi}` with four maps, `TerrainRelight.json` | the ten pass 9 grounds of those names | same format |
| `rocks/<Form>_<stone>[_barnacled\|_weeded]` with four maps | the same sheets of the rock kit, for ten forms in sandstone and granite | same cells and foot points |
| `joins/<Form>_sandstone` with four maps, `Joins.json` | nothing, these are new | laid out like the rock sheets |

The other rock forms (six) and stones (three) are not redrawn. Basalt cliffs are not redrawn.

### Getting the faces in

- **The texel scale has to change with the pictures.** `CliffFaceMix_StPeters.asset` has `BaseFaceTexelScale: 2`, because today's
  faces are painted two pixels to a texel. These are painted one to one. Leave it at 2 and every block is half its size. Set it to **1**.
- **The style baker needs no new code.** `CliffFaceStyleBaker` loads one script and asks it for `PxCliffCoursed.painter(options)`. It cannot
  pass a skin. So the bake writes `painter/coast11Painter.{red,tan,soil}.js`: one file each, that name, the skin already chosen.
  Point `CliffFaceStyleDef.PainterScriptPath` at a committed copy (`TexelPixels` stays 1). A check runs all three in an engine
  holding only the kit's two scripts and gets the same bytes. The style's own course and joint numbers are ignored.
- **The colour table is unchanged.** The rock faces use rows 0 to 5, the soil rows 6 to 11 and row 21 for its stones. No row was added.

### Getting the join pieces in: one small list to extend

They are placed like the rocks, but the rock importer keeps its form names in code, so this is not quite "no new code":

1. Add the twelve names to `RockPxCatalog.FormKeys` (`buttress3` to `rockfall6`).
2. Add the rows of `joins/RockPx.forms.json` to `RockPx.json`, and copy `joins/sidecar/*.json` (foot point, size, height) beside the others.
3. They come bare only. The catalogue expects three dressings of every form, so it has to allow that, and the counts pinned in
   `RockPxKitContractTests` (225 sheets, 900 pictures) have to follow.

After that a piece is one more shore-rock placement. The ten repainted rocks need none of this: same names, same sidecars.

## 2. Where the join pieces stand

Same sheet layout as the rocks: 8 columns, 3 rows (dry, wet, awash), foot point at the bottom centre. Columns A and B are two shapes in
red-brown, C and D the same two in tan, then the same four again facing the other way. The second four are *drawn* that way, not flipped,
so their light is right. **Never flip a piece.**

"Forward" is how far below the wall's foot line, on screen, the foot point goes.

| piece | cell | forward | put it |
| --- | --- | --- | --- |
| `Buttress3`, `6`, `9` | 116x128, 144x220, 168x334 | 21, 29, 38 px | on any bend or change of skin, by wall height. 3 and 6 also stand against a taller wall |
| `Gully6`, `Gully9` | 124x214, 136x312 | 22 px | on a change of skin, or in a long straight run |
| `CornerOut` | 116x320 | 20 px | where the wall turns away from you |
| `CornerIn` | 116x310 | 14 px | where the wall turns toward you |
| `RunEnd` | 192x296 | 6 px | at an end: the wall stops 66 px (2 m) before the foot point. Mirrored columns are for left ends |
| `Slump` | 164x320 | 24 px | on a join under the grass, now and then |
| `Rockfall2`, `4`, `6` | 84x64, 148x84, 212x100 | 24 px | at the foot of any join, or where there is none |

- `Gully`, `CornerOut`, `CornerIn`, `RunEnd`, `Slump` and `Buttress9` belong to a 9 m wall (`Gully6` to a 6 m one). Their beds are counted **down from
  the brow**, as the game counts a face's rows. Where the foot is cut short, line the piece up with the brow and let the floor cover its foot.
- The grass strip goes over the pieces, as it goes over the wall.
- One about every 10 to 14 m is enough. A face repeats every 12 m, and a piece on every second repeat hides it.
- **A low bank has only `Buttress3` and the rockfalls.** The corners, gullies, run end and slump are 6 and 9 m pieces. In `bank-scene` a `Buttress3`
  stands on the corner and that is enough there. Decided: no low corner is drawn until the low banks have been seen in the game.
- `Slump` carries grass in its summer colours. `CoastRig11.join('Slump', {season: 'autumn'})` draws the other seasons. They are not in the bake.

**Ends of a wall: two things in the way.** Found on 2026-12-23 by laying the pieces on St Peters' own heights; not seen in the game.

- The game shortens a wall from its foot over the last 3 to 12 m of a run and fades the rock out (`RunEndKeep`, `RunEndTaper...` and `RunEndFade...` in
  `CliffWallGeometry`). These are constants in the code, not settings, and they stay on beside a `RunEnd`: the foot would still lift off the floor next
  to it. The wall has to keep its full height where a piece stands on its end.
- `RunEnd` is 9 m high. St Peters' six open ends drop 1.4, 3.1, 3.5, 4.0, 4.5 and 6.6 m, so it fits none of them. **Do not place it there.** Lower
  ends are still to be drawn.

**Change of skin.** Today two skins swap 12 x 6 pixel squares over 6 m (`BlendMetres`, `BlendBlockTexels`). These two share their bed heights at every
tile edge and step at the same places between, but their blocks differ, so they should meet on a line. **Decided: a hard change
(`BlendMetres` 0), always with a `Gully` or a `Buttress` standing over it.**

Read in the code, not run: `CliffFaceMixMath.VariantWeight` handles 0 and then gives each wall station all of one skin or all of the other. Between the two
stations where it changes a strip of the old patchwork is left, as wide as the gap between them, so the piece has to cover that gap (not measured here). The change
points come from the seed alone: walk the toe and note where `CliffFaceMixDef.VariantWeightAt` flips between 0 and 1. Those are the places to stand the
pieces, and they move if `Seed`, `RunMetres` or `VariantShare` is changed. Below the grass a
`Gully9` is at least 2.2 m wide, a `Buttress9` 1.9 m, a `Gully6` 2.0 m, a `Buttress6` 1.8 m and a `Buttress3` 2.2 m.

## 3. Live effects that would put the stripes back

The old faces needed lines added to show their beds. These have beds. **Decided: these go off or right down.**
The names and the "today" numbers are from `CliffFaceMix_StPeters.asset`. The "start at" column is where to begin, not measured in the game:

| setting | today | start at | why |
| --- | --- | --- | --- |
| `LedgeTierCount` | 3 | 0 | adds level lit and dark lines at heights the beds do not have |
| `LedgeTierShadeRows`, `LedgeTierShadeTiers` | 4, 2 | 2, 1 | only if the wall needs one ledge line back (`LedgeTierCount` 1) |
| `TideMarkTexels`, `TideZoneShare` | 2, .35 | 1, .2 | level lines every 9 px over the lowest third |
| `ButtressPitchTexels` | 112 | 0 (off) | whole shaded columns, on a wall that now has shaded sides of its own |
| `FaultCrackShare` | .35 | 0 | broken upright lines between fault blocks |
| `FaultThrowTexels`, `FaultSlideTexels` | 1, 2 | 0, 0 | they shift the picture in 12 x 30 blocks, which chips the edges of large stones |
| `JointSpacingTexels` | 0 (off) | leave at 0 | |
| `FaceRampFootShare`, `FaceRampDeepShare` | .35, .25 | keep | the darker foot helps the wall leave the floor |
| `LedgeSaturationKeep`, `LedgeContrastKeep` | .8, .85 | 1, 1 | they soften a loud face. This one is not |

Keep as they are: sun and shadow, the wet foot, weed on the foot, foam, the rough outline of brow and foot.

## 4. Snow on the ledges

The flat tops can be found from the normal map alone. A pixel of a face is a ledge top where **`_normal` green is over 136** (of 255). Measured on the
S and E faces at wall and ramp slope, that finds every top pixel in all three skins and wrongly takes about one in a hundred on rock and none on soil.
Tops are 3.5 to 5.6 % of a rock face and about 1 % of a soil face, so on their own they give thin white lines. One or two pixels up from each reads
as lying snow. The join pieces and rocks use the same rule. Nothing white is painted in.

## 5. Memory

As RGBA32 with no compression, 1 MB = 1,048,576 bytes.

| part | new | what it replaces |
| --- | --- | --- |
| faces, each skin | 18.98 MB | 18.98 MB |
| grass strips | 2.75 MB | 2.75 MB |
| ten grounds, three steps, four maps | 30.00 MB | 30.00 MB |
| ten rock forms, two stones, three dressings, four maps | 72.77 MB | 72.77 MB |
| **join pieces, all new** | **143.9 MB** | nothing |

The join pieces are the only new cost, and it is large if everything is loaded at once. Biggest: `RunEnd` 20.8, `Buttress9` 20.5, `Slump` 19.2, `Gully9` 15.5.
**Decided: a region loads only the sheets it uses.** If that is still too much: drop the wet and awash rows for pieces that stand above the tide
(a third each), then compress the mask and normal maps.

## 6. For `docs/art/rigs/README.md`

Not edited here, so the art branches do not collide. The line to add:

> | `coast-11/` | `CoastRig11` | cliff faces (red-brown, tan, soil), grass edge and seasons, twelve join pieces, ten grounds, ten rocks. Loads `px-cliff-face-kit`, `px-cliff-styles`, `rock-px-kit` and the pass 9 terrain light and changes none. **Unbaked.** Intake: `docs/art/coast-11-intake.md` |

## 7. With the shore plants (kit 6) and the ground (pass 10)

The weed of that kit sits on these ledges without a change to either: `bank-scene` has its wrack drapes over the step of a ledge, two beds on the flat
and one patch of Irish moss. The `Rockweed`, `Eelgrass` and `Irishmoss` grounds and the weed on the rocks use tones close to its own, a step quieter, so
a standing plant stands out from the ground of its own kind. A drape is drawn level: put it where a lip runs level for its length.

Ground pass 10 redraws none of these ten grounds, so the two do not collide. Its import changes the same terrain importer tests and byte fixtures
that these ten need changed, so bring these grounds in after it.

## 8. Not checked, or still open

- Nothing has been seen in the game: scale, live effects, sorting of the pieces against the player, or frame time.
- A bare 24 m run shows its 12 m repeat to someone looking for it.
- `TurfLip_Ledge` is redrawn, but St Peters does not use it (`ShearedTurfLip` is empty there).
- Rocks: the kit's shapes had pinholes that its grain hid. They are filled. No rock reaches further than before, so colliders need no change.
