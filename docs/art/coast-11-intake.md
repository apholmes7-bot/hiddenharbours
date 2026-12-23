# Coast 11 intake: cliffs, joins, floor, beach and rocks

Art source: [`docs/art/rigs/coast-11/`](rigs/coast-11/README.md). Nothing here is imported yet. **No game test was run**:
this was made without an engine or a GPU. The checks are Node checks and the light on the sheets is a port of the cliff relight.

Look first at `rigs/coast-11/review/shore-scene.png` (a 9 m headland) and `bank-scene.png` (a 2 to 3 m bank): today on the left, this on the
right, the same plan. Then `low-to-high.png`: eight places on St Peters where low ground
meets a cliff, drawn from the island's own data, `north-shore.png`: a lip on
the drops that face away, `west-point.png`: a valley between two fields, and `light-head.png`: the 11 m head under the lighthouse.

`node docs/art/rigs/coast-11/bakeCoast11.js <outDir>` writes every picture named below, a `manifest.json` with sizes and hashes,
and three ready-made painter scripts.

## 0. Decided by the director, 2026-12-23

1. **The two rock colourings meet on a hard line** under a `Gully` or a `Buttress`. No 6 m block blend (section 2).
2. **The live effects that draw stripes are turned off or right down** (section 4). The numbers there are where to start. The last word on each
   is how it looks in the game.
3. **Each region loads only the join pieces it uses** (section 6). Not all 143.9 MB at once.
4. **Rock faces go in first.** The soil face is judged in the game after that, with grass and joins over it, before any more is drawn.
5. **No extra pieces for low banks yet.** Overtaken the same day by the next two.
6. **The way from low ground to high ground is redrawn** (section 3). The director found these places blurry, with no sense of height, and approved
   the direction from two before and after sketches.
7. **Banks over about 1.5 m block walking.** Paths and gentle slopes are the ways up (section 3).

## 1. What replaces what

| new, from the bake | replaces | notes |
| --- | --- | --- |
| `faces/Sandstone_<dir><slope>_{index,normal,mask}` | the kit's `Art/Terrain/Cliffs/Faces/Sandstone_*` | red-brown |
| `faces/SandstoneTan_*` | `Art/Terrain/CliffStyles/Coursed/SandstoneCoursed_*` | tan |
| `faces/Till_*` | `Art/Terrain/Cliffs/Faces/Till_*` | soil |
| `lips/TurfLip`, `_Bank`, `_Edge`, `_Ledge` | `Art/Terrain/CliffStyles/TurfLip/*` | same sizes, same edge rows, same four alpha levels |
| `lips/TurfLip_Away`, `lips/TurfLip_Side` | nothing | 2048 x 128, edge on row 26, alpha 0 or 255. The lip of a drop whose face is hidden, section 3 |
| `lips/LipSeasons.json` | nothing | five grass colours for each of four seasons |
| `floor/<Name>{_Lo,,_Hi}` with four maps, `TerrainRelight.json` | the ten pass 9 grounds of those names | same format |
| `rocks/<Form>_<stone>[_barnacled\|_weeded]` with four maps | the same sheets of the rock kit, for ten forms in sandstone and granite | same cells and foot points |
| `joins/<Form>_sandstone` with four maps, `Joins.json` | nothing, these are new | laid out like the rock sheets |
| `banks/<Form>_<skin>` with four maps, `Banks.json` | the soft strip `Edges/Scarp.png` and the bank strip, where the pieces stand | laid out the same way. Section 3 |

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
- The corners, gullies, run end and slump are 6 and 9 m pieces. Lower than that, use the bank pieces of section 3.
- `Slump` carries grass in its summer colours. `CoastRig11.join('Slump', {season: 'autumn'})` draws the other seasons. They are not in the bake.

**Ends of a wall: two things in the way.** Found on 2026-12-23 by laying the pieces on St Peters' own heights; not seen in the game.

- The game shortens a wall from its foot over the last 3 to 12 m of a run and fades the rock out (`RunEndKeep`, `RunEndTaper...` and `RunEndFade...` in
  `CliffWallGeometry`). These are constants in the code, not settings, and they stay on beside a `RunEnd`: the foot would still lift off the floor next
  to it. The wall has to keep its full height where a piece stands on its end.
- `RunEnd` is 9 m high and fits none of St Peters' open ends. **Do not place it there.** The bank pieces take the ends down (section 3).

**Change of skin.** Today two skins swap 12 x 6 pixel squares over 6 m (`BlendMetres`, `BlendBlockTexels`). These two share their bed heights at every
tile edge and step at the same places between, but their blocks differ, so they should meet on a line. **Decided: a hard change
(`BlendMetres` 0), always with a `Gully` or a `Buttress` standing over it.**

Read in the code, not run: `CliffFaceMixMath.VariantWeight` handles 0 and then gives each wall station all of one skin or all of the other. Between the two
stations where it changes a strip of the old patchwork is left, as wide as the gap between them, so the piece has to cover that gap (not measured here). The change
points come from the seed alone: walk the toe and note where `CliffFaceMixDef.VariantWeightAt` flips between 0 and 1. Those are the places to stand the
pieces, and they move if `Seed`, `RunMetres` or `VariantShare` is changed. Below the grass a
`Gully9` is at least 2.2 m wide, a `Buttress9` 1.9 m, a `Gully6` 2.0 m, a `Buttress6` 1.8 m and a `Buttress3` 2.2 m.

## 3. From low ground to high ground

**What was wrong.** Between a beach and a clifftop the ground rises 3 to 7 m, and most of that rise has no face. A soft brown strip lies along it, the
walls beside it are cut from the foot and faded out, and nothing says how high it is. Measured on St Peters: about 75 m of the main beach, both sides of
the brook mouth, the west point, the north-east cove, and all of the light's head, which is 11 m high with no wall.

**What is drawn.** Every drop gets a face at the walls' own scale (24.5 px a metre), foot on the floor. All pieces are cut out of the same faces as the
walls, so the beds run on.

| piece | drop | stones | use |
| --- | --- | --- | --- |
| `Bank2`, `3`, `4`, `5`, `65` | 2, 3, 4, 5, 6.5 m | red-brown, tan, soil | the bank |
| `Bank8`, `Bank95` | 8, 9.5 m | red-brown, tan | the last steps up to a tall wall |
| `Steps2` to `Steps5` | 2 to 5 m | soil | a path climbing a bank. Lies on the ground, under people |
| `Rise2` to `Rise4` | 2 to 4 m | soil | a path that climbs toward the viewer, up through a lip. Lies on the ground. Foot point at its near, high end |
| `Brook2` to `Brook5` | 2 to 5 m | red-brown, tan | the ledges a brook comes down. Lies on the ground. No water is painted |

Sheets are 8 columns and 3 rows (dry, wet, awash), foot point at the bottom centre. A and B have plain ends. C and D are open on the left. The second four
are drawn mirrored and lit for it, open on the right. **Never flip a piece.** `Banks.json` gives cell, foot point, brow row, width and open side.

**Where they stand: `rigs/coast-11/StPetersBanks.json`**, made by `places11.js` from the height map, the ground weights, the walls in `StPeters.unity` and the
island plan's brooks and head. 94 pieces in nine stretches, 16 lips and 5 stairs, in metres. A check fails if the island has changed and the list has not. For each stretch:

- `pieces`: form, skin, variant, mirror, foot point. `join: true` is a rockfall from `joins/`, at a change of stone. `ground: true` lies under people.
- `brow` and `foot`: the edge on top and the line on the floor.
- `wallStops`: where the wall beside it has to end.
- `top` on a piece: the height of the grass on it. The sea's line on a piece that stands in water is counted from there, 24.5 px a metre, as the walls do it.

And for the island: `lips` and `rises` (next paragraph), `walls` (two new walls), `stands` (a join piece on a wall), `repaint` (ground, half width, line, in order) and `inTheWay` (what stands today where a
new face is drawn over it).

**The drops that face away** (340 m: the north shore, the back of the light's head, the hollow under it, the cove's far side, the marsh). Seen from here such a drop has no face. Today it
is a soft brown strip, or a thin fringe where turf ends. It now has one unbroken lip, `TurfLip_Away`, and `TurfLip_Side` where the edge runs up the screen. The game already lays
a strip this way (`ShoreBrowLipMath`, `Facing.Up` turned over, `Facing.Right` a quarter round, `Facing.Left` its mirror) and both are kept for that: laid so, grass and stones stand upright.
Each entry of `lips` has the strip, the way it faces, the line, `thin` (metres over which each end thins out, left or lower end first) and `foot`, where the drawn
bank ends: 2 m out, 1.7 m at the sides, running out at the ends. The ground past it goes on down, gently, and stays open. `rises` are the five stairs through them. A check walks
every path of the island plan and fails if one goes between line and foot anywhere but on a stair.

**The brook mouth.** The Gap Brook drops from 4.9 to 0.3 m while it drifts 6 m to the right, so one tall ledge never sat on it. It now falls twice, with a grass shelf
at 2.9 m between: `Brook2` and `Brook4`, each within 0.4 m of the brook's own line. The path goes down beside it in two flights, `Steps2` and `Steps4`. `repaint` moves the last few
metres of bed and path to match. In the game that is `Stream_GapBrook` (points and bed from (161.1, -48.1) down) and `Path_EastGapPath`, with the bed kept level on the shelf. The falling
water itself is not drawn here.

**The west point and the marsh behind it** (x -57 to -34, y -20 to -8). The Storm Brook runs out through a valley 3 m deep between two fields at 6 m, and nothing said so: the
marsh, both fields and the clifftop read as one flat piece. Its north side now has a soil bank with `Steps3` where the cliff walk goes down. Its south side faces away, so it gets
a lip, and the walk comes up through it by `Rise3`. `repaint` matters as much as the pieces: wet peat lay on the high side of both edges. Peat and mud stay low, grass
runs to both brows. The brook keeps its line. The cliff on the point shows 6 m of dry rock, because the sea covers the rest.

**The light's head** (x 169 to 218). The island plan has its outline at +11 m (`Form_NeHead.asset`) and says its face is still to come. `walls` has that face: 42 m of brow, 170
stations a quarter metre apart, right to left, each `brow x, y, toe x, y, drop`, in the order and sense of `CliffWallDef`. Red-brown. The neck beside it is nine bank pieces and a
rockfall: 2 m high at the west, where the neck is a ramp people walk up, and growing to the wall's own height. Pieces were not used for the head itself: a wall is what the game already knows how to build, block and wet.
**An 11 m face covers 8.4 m of the shore below it, as every wall on the island does.** That hides six of the fourteen rock pools (01 to 06), five of the six beach finds (`prop.stp_ne_find_0`,
`_1`, `_3`, `_4`, `_5`), a rock and a kelp plant. They need new places before the wall goes in. **Not decided.** The lean: the finds go to the open beach just south (x 190 to 197, y 28 to
33), and those six pools are dropped, leaving the eight round the north and east.

**The slit at (124, -61).** `walls` has the 0.9 m piece that joins the two runs, from the last station of one to the first of the other, so they become one wall. `stands` puts a tan `Gully9`
over the corner, its top under the grass strip.

**What the game has to do.** Read in the code, not run:

1. **End the wall at `wallStops`, at full height.** The taper and the fade must be off at that end. They are constants (`RunEndKeep`, `RunEndTaperPerDropMetre`,
   `RunEndFadeMetres` in `CliffWallGeometry`), so this needs a switch for each end. Without it the wall still melts away beside the new piece.
2. **No soft strip where pieces stand.** `Scarp` in `StPetersShoreLines.asset` is one switch for the whole island. Off is the simple choice: every
   drop it lies on now has a wall, a bank or a lip. `TurfLip_Bank` must not hang over the pieces either: they carry their own grass.
3. **Paint grass out to the `brow` line and a third of a metre past it**, over sand, marram, shingle and talus. Leave paths and brook beds as they are.
   Without this a strip of sand shows on top of the bank.
4. **Block walking between `brow` and `foot`** where the drop is over about 1.5 m. Walls already do this: `CliffWallSurface.BuildFaceBlocker` fills the drawn
   face from brow to foot. The same shape fits here. Leave it open at every `ground` piece, which are the ways up. A drop
   under 1.5 m, or one up to 4 m that falls less than 0.6 m for each metre along, gets no piece and stays open.
5. **Lay the lips.** `TurfLip_Away` goes in as the region's `ShoreBrowEdgeTurfLip` (2048 x 128, `LineRow` 26). By itself the game finds a brow only where turf ends at it. On the north
   shore grass lies on both sides, so it has to take the line from `lips`: one column for each texel, as `Runs` makes them. `TurfLip_Side` needs a place of its own beside it, and
   `ShoreBrowEdgeAcross` on. Lay the sides first and the others over them. At an end, keep fewer rows column by column over `thin` metres. The game's own crumble leaves loose columns there.
   Block walking from the line to `foot`, open at the `rises` for their whole length. No lip needs an inset or a jag: the line is where the crest goes.
6. **Sort by the foot point**, as the rocks do: someone on the beach is in front, someone on top is behind. `ground` pieces go under everybody.
7. **Import like the join pieces** (section 1), with the new names and a stones list that has `soil` in it.

**Memory.** The pieces are 64 different cells, 25.7 MB as RGBA32 with four maps, if only those are packed. As whole sheets they are 206.9 MB, or 69.0 MB with
the dry row alone. **Pack the used cells.** Everything in the bake is 308.2 MB and should never be loaded together. The two new walls use the red-brown and tan faces that are loaded anyway.

**Not solved by these pieces:**

- **The west point** has room for three steps only, so they are big ones.
- **Paths to move in the island plan.** `pathsMoved` says which parts, `repaint` has the new lines. `Path_ShorePath` runs on the slope itself in three places: x -38 to -33 (now down a stair),
  x -10 to 3 (about 1 m further out, along the foot) and x 86 to 98 (1 to 2 m inland, above the lip). `Path_CliffWalk` shifts under a metre at the foot of the marsh stair.
- **Two things stand on a lip**: a fence corner at (-25.5, 45.5) and a bollard at (185, 3). The fence can come a metre inland. The bollard needs a look in the game.
- **How deep.** A lip is the same width over a 2 m bank and over the 11 m head.
- About 10 m2 of steep ground in three small spots has nothing: a corner of the north-east cove, and beside the ways up at the woods track and at x 6 on the shore path. `checks11.js` names them and
  fails on any other.
- Other islands and the mainland were not looked at. `bankLine` in `banks11.js` picks the pieces for any edge, given its brow, its floor and its crossings.

## 4. Live effects that would put the stripes back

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

## 5. Snow on the ledges

The flat tops can be found from the normal map alone. A pixel of a face is a ledge top where **`_normal` green is over 136** (of 255). Measured on the
S and E faces at wall and ramp slope, that finds every top pixel in all three skins and wrongly takes about one in a hundred on rock and none on soil.
Tops are 3.5 to 5.6 % of a rock face and about 1 % of a soil face, so on their own they give thin white lines. One or two pixels up from each reads
as lying snow. The join pieces, bank pieces and rocks use the same rule. Nothing white is painted in.

## 6. Memory

As RGBA32 with no compression, 1 MB = 1,048,576 bytes.

| part | new | what it replaces |
| --- | --- | --- |
| faces, each skin | 18.98 MB | 18.98 MB |
| grass strips | 2.75 MB | 2.75 MB |
| two lips for hidden drops, new | 2.00 MB | nothing |
| ten grounds, three steps, four maps | 30.00 MB | 30.00 MB |
| ten rock forms, two stones, three dressings, four maps | 72.77 MB | 72.77 MB |
| **join pieces, all new** | **143.9 MB** | nothing |
| **bank pieces, all new** | **25.7 MB** for St Peters, packed (308.2 MB for every one) | nothing |

For the bank pieces see section 3. The join pieces are the larger new cost, and it is large if everything is loaded at once. Biggest: `RunEnd` 20.8, `Buttress9` 20.5, `Slump` 19.2, `Gully9` 15.5.
**Decided: a region loads only the sheets it uses.** If that is still too much: drop the wet and awash rows for pieces that stand above the tide
(a third each), then compress the mask and normal maps.

## 7. For `docs/art/rigs/README.md`

Not edited here, so the art branches do not collide. The line to add:

> | `coast-11/` | `CoastRig11` | cliff faces (red-brown, tan, soil), grass edge and seasons, twelve join pieces, banks and path steps from 2 to 9.5 m, ten grounds, ten rocks. Loads `px-cliff-face-kit`, `px-cliff-styles`, `rock-px-kit` and the pass 9 terrain light and changes none. **Unbaked.** Intake: `docs/art/coast-11-intake.md` |

## 8. With the shore plants (kit 6) and the ground (pass 10)

The weed of that kit sits on these ledges without a change to either: `bank-scene` has its wrack drapes over the step of a ledge, two beds on the flat
and one patch of Irish moss. The `Rockweed`, `Eelgrass` and `Irishmoss` grounds and the weed on the rocks use tones close to its own, a step quieter, so
a standing plant stands out from the ground of its own kind. A drape is drawn level: put it where a lip runs level for its length.

Ground pass 10 redraws none of these ten grounds, so the two do not collide. Its import changes the same terrain importer tests and byte fixtures
that these ten need changed, so bring these grounds in after it.

## 9. Not checked, or still open

- Nothing has been seen in the game: scale, live effects, sorting of the pieces against the player, walking against the banks, or frame time.
- Open for the director: what happens to the pools and beach finds that the light's head would hide (section 3).
- The new brook line at the Gap Brook moves points that `StPetersBrookRunOutTests` pins. Those tests change with it, or the line stays and the ledges move.
- A bare 24 m run shows its 12 m repeat to someone looking for it.
- `TurfLip_Ledge` is redrawn, but St Peters does not use it (`ShearedTurfLip` is empty there).
- Rocks: the kit's shapes had pinholes that its grain hid. They are filled. No rock reaches further than before, so colliders need no change.
