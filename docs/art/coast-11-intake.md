# Coast 11 intake: cliffs, joins, floor, beach and rocks

Art source: [`docs/art/rigs/coast-11/`](rigs/coast-11/README.md). Nothing here is imported yet. **No game test was run**:
this was made without an engine or a GPU. The checks are Node checks and the light on the sheets is a port of the cliff relight.

Look first at `rigs/coast-11/review/shore-scene.png` (a 9 m headland) and `bank-scene.png` (a 2 to 3 m bank): today on the left, this on the
right, the same plan. Then `low-to-high.png`: ten places on St Peters where low ground
meets a cliff, drawn from the island's own data with its buildings, fences and boats, `north-shore.png`: a lip on
the drops that face away, `west-point.png`: a valley between two fields, and `light-head.png`: the 11 m head under the lighthouse.

`node docs/art/rigs/coast-11/bakeCoast11.js <outDir>` writes every picture named below, a `manifest.json` with sizes and hashes,
and three ready-made painter scripts.

## 0. Decided by the director, 2026-12-23 and 24

1. **The two rock colourings meet on a hard line** under a `Gully` or a `Buttress`. No 6 m block blend (section 2).
2. **The live effects that draw stripes are turned off or right down** (section 4). The numbers there are where to start. The last word on each
   is how it looks in the game.
3. **Each region loads only the join pieces it uses** (section 6). Not all 143.9 MB at once.
4. **Rock faces go in first.** The soil face is judged in the game after that, with grass and joins over it, before any more is drawn.
5. **No extra pieces for low banks yet.** Overtaken the same day by the next two.
6. **The way from low ground to high ground is redrawn** (section 3). The director found these places blurry, with no sense of height, and approved
   the direction from two before and after sketches.
7. **Banks over about 1.5 m block walking.** Paths and gentle slopes are the ways up (section 3).
8. **The light's head hides part of its shore, and that is fine.** Five beach finds move to the open beach just south. Six rock pools, a rock and a kelp plant are given up (section 3).

## 1. What replaces what

| new, from the bake | replaces | notes |
| --- | --- | --- |
| `faces/Sandstone_<dir><slope>_{index,normal,mask}` | the kit's `Art/Terrain/Cliffs/Faces/Sandstone_*` | red-brown |
| `faces/SandstoneTan_*` | `Art/Terrain/CliffStyles/Coursed/SandstoneCoursed_*` | tan |
| `faces/Till_*` | `Art/Terrain/Cliffs/Faces/Till_*` | soil |
| `lips/TurfLip`, `_Bank`, `_Edge`, `_Ledge` | `Art/Terrain/CliffStyles/TurfLip/*` | same sizes, same edge rows, same four alpha levels |
| `lips/TurfLip_{Away,Side}{Low,,High}`, `lips/RockLip_{Away,Side}{Low,}` | nothing | ten strips 2048 wide: Low 64 high with the edge on row 24, the plain ones 96 with it on 26, High 128 with it on 30. The lip of a drop whose face is hidden, section 3 |
| `lips/LipSeasons.json` | nothing | five grass colours for each of four seasons. **Nothing in the game reads it yet**: until something does, bake the strips once a season or stay on summer |
| `floor/<Name>{_Lo,,_Hi}` with four maps, `TerrainRelight.json` | the ten pass 9 grounds of those names | same format |
| `rocks/<Form>_<stone>[_barnacled\|_weeded]` with four maps | the same sheets of the rock kit, for ten forms in sandstone and granite | same cells and foot points |
| `joins/<Form>_sandstone` with four maps, `Joins.json` | nothing, these are new | laid out like the rock sheets |
| `banks/<Form>_<skin>` with four maps, `Banks.json` | the soft strip `Edges/Scarp.png` and the bank strip, where the pieces stand | laid out the same way. Section 3 |
| `packed/StPeters_<n>` with four maps, `StPeters.json` | nothing | only the bank and join pieces St Peters uses, cut out and packed. **This is what to import for the island**, section 3 |

The other rock forms (six) and stones (three) are not redrawn. Basalt cliffs are not redrawn.

### Getting the faces in

- **The texel scale has to change with the pictures.** `CliffFaceMix_StPeters.asset` has `BaseFaceTexelScale: 2`, because today's
  faces are painted two pixels to a texel. These are painted one to one. Leave it at 2 and every block is half its size. Set it to **1**.
- **The style baker needs no new code for the tan skin.** That one is a style. Red-brown and soil are the kit's own `Faces/*`, which another baker makes, and that one has to be
  pointed at the new painter or handed the finished pictures. `CliffFaceStyleBaker` loads one script and asks it for `PxCliffCoursed.painter(options)`. It cannot
  pass a skin. So the bake writes `painter/coast11Painter.{red,tan,soil}.js`: one file each, that name, the skin already chosen.
  Point `CliffFaceStyleDef.PainterScriptPath` at a committed copy (`TexelPixels` stays 1). A check runs all three in an engine
  holding only the kit's two scripts and gets the same bytes. The style's own course and joint numbers are ignored.
- **Nine Mile Creek wears the same skins.** Its cliffs change with these pictures. Look at it before they go in.
- **The grass strips have no painter.** `CliffTurfLipBakeTests` asks a script for `PxCliffTurfLip.strip(options)` and holds the old strips' limits. The new ones come out of the bake as
  finished pictures, so that test needs new limits and a way to take a picture.
- **The colour table is unchanged.** The rock faces use rows 0 to 5, the soil rows 6 to 11 and row 21 for its stones. No row was added.

### Getting the join pieces in: one small list to extend

They are placed like the rocks, but the rock importer keeps its form names in code, so this is not quite "no new code":

1. Add the twelve names to `RockPxCatalog.FormKeys` (`buttress3` to `rockfall6`).
2. Add the rows of `joins/RockPx.forms.json` to `RockPx.json`, and copy `joins/sidecar/*.json` (foot point, size, height) beside the others.
3. They come bare only. The catalogue expects three dressings of every form, so it has to allow that, and the counts pinned in
   `RockPxKitContractTests` (225 sheets, 900 pictures) have to follow.

4. **No sheet may be over 1024 px on a side.** The importer caps there and would shrink the picture. `Buttress6` (1152), `Buttress9` (1344), `Gully9` (1088), `CornerOut` and `CornerIn`,
   `RunEnd` (1536), `Slump` (1312), `Rockfall4` (1184), `Rockfall6` (1696) and every bank sheet (1056) are wider or cannot be cut to fit. The packed pages of section 3 are not.
5. **There is no way to place a new one yet.** `ShoreRockDef` only swaps the picture of a rock that already stands in the scene. Something has to read `StPetersBanks.json` and put the pieces down.

After that a piece is one more shore-rock placement. The ten repainted rocks keep their names and sidecars, but the pinholes that are filled in them add 10,294 covered pixels (793,870 to 804,164),
and `RockPxKitContractTests` pins the total at 3,778,856: it becomes 3,789,150.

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
the brook mouth, the west point, the north-east cove, and all of the light's head, which is 11 m high and shows no wall today.

**What is drawn.** Every drop gets a face at the walls' own scale (24.5 px a metre), foot on the floor. All pieces are cut out of the same faces as the
walls, so the beds run on.

| piece | drop | stones | use |
| --- | --- | --- | --- |
| `Bank2`, `3`, `4`, `5`, `65` | 2, 3, 4, 5, 6.5 m | red-brown, tan, soil | the bank |
| `Bank8`, `Bank95` | 8, 9.5 m | red-brown, tan | the last steps up to a tall wall |
| `Steps2` to `Steps5` | 2 to 5 m | soil | a path climbing a bank. Lies on the ground, under people |
| `Rise2` to `Rise4` | 2 to 4 m | soil | a path that climbs toward the viewer, up through a lip. Lies on the ground. Foot point at its near, high end |
| `Slip4` | 4 m across the screen | soil | a boat slip of logs that comes down to the right, or to the left mirrored. Lies on the ground, under the boat |
| `Brook2` to `Brook5` | 2 to 5 m | red-brown, tan | the ledges a brook comes down. Lies on the ground. No water is painted |

Sheets are 8 columns and 3 rows (dry, wet, awash), foot point at the bottom centre. A and B have plain ends. C and D are open on the left. The second four
are drawn mirrored and lit for it, open on the right. **Never flip a piece.** `Banks.json` gives cell, foot point, brow row, width and open side.

**Where they stand: `rigs/coast-11/StPetersBanks.json`**, made by `places11.js` from the height map, the ground weights, the walls in `StPeters.unity` and the
island plan's brooks and head. 88 pieces in eight stretches, 37 lips and 7 ways up through them (six stairs and the slip), in metres. A check fails if the island has changed and the list has not. For each stretch:

- `pieces`: form, skin, variant, mirror, foot point. `join: true` is a rockfall from `joins/`, at a change of stone. `ground: true` lies under people.
- `brow` and `foot`: the edge on top and the line on the floor.
- `wallStops`: where the wall beside it has to end.
- `top` on a piece: the height of the grass on it. The sea's line on a piece that stands in water is counted from there, 24.5 px a metre, as the walls do it.

And for the island: `lips` and `rises` (next paragraph), `walls` (two new walls), `stands` (a join piece on a wall), `repaint` (ground, half width, line, in order), `pathsMoved`, `brooksMoved`,
`inTheWay` (what stands today where a new face, lip or path is drawn over it), `thingsMoved` and `thingsDropped` (what happens to those that the light's head hides), and `plantsInTheWay` (hand-set plants by id, from `StPetersPlantField.asset`: 218 of them).

**The drops that face away** (485 m: the north shore and the Alder Fall, the light's head and the hollow under it, the neck, the cove's far side, the brook mouth, the marsh). Seen from here such a
drop has no face. Today it is a soft brown strip, or a thin fringe where turf ends. It now has one unbroken lip: turf that gets paler to the edge, then flat dark, then two flat steps of see-through shade
over the low ground. How wide the dark is says how deep the drop is: `TurfLip_AwayLow` for 1 to 3 m, `TurfLip_Away` for 3 to 7 m, `TurfLip_AwayHigh` for more, and `RockLip_Away` and `RockLip_AwayLow`
where the edge is bare rock. The `Side` ones are for an edge that runs up the screen. The game already lays a strip this way (`ShoreBrowLipMath`, `Facing.Up` turned over, `Facing.Right` a quarter
round, `Facing.Left` its mirror) and all are kept for that: laid so, grass and stones stand upright. **The two shades are alpha 190 and 110**, which has to survive the import: no alpha clip on these.
Each entry of `lips` has the strip, the way it faces, the line, `thin` (metres over which each end thins out, left or lower end first; 0 is a clean stop against something) and `foot`, where the drawn
bank ends. The ground past it goes on down, gently, and stays open. `rises` are the ways through them. A check walks every path of the island plan and fails if one goes between line and foot,
through a bank or through a wall anywhere but on a stair, or if a stretch that moves is left without a way round.

A lip may lie on ground gentler than a bank would: it is what tells the player that the ground goes down at all. So the list has lips on drops down to about 1 m. Those under 1.5 m do not block walking.

**The brook mouth.** The Gap Brook drops from 4.9 to 0.3 m while it drifts 6 m to the right, so one tall ledge never sat on it. It now falls twice, with a grass shelf
at 2.9 m between: `Brook2` and `Brook3`, each on the brook's own line. The path goes down beside it in two flights of `Steps2`, and the shelf has a lip on the side that faces the
sand. `brooksMoved` has the new line of the last metres, `repaint` the bed and path to match. In the game that is `Stream_GapBrook` (points and bed from (161.1, -48.1) down) and `Path_EastGapPath`,
with the bed kept level on the shelf. The Heath Brook on the main beach only straightens by up to 1 m, to come down in the middle of its ledge.
The still water that is baked for both brooks has to be baked again. The falling water itself is not drawn here.

**The Alder Fall** (106, 61). The brook goes over the north shore away from us, so its fall cannot be seen from the front. The two lips stop beside the water, short, and two bare-rock lips stand in the wet
on either side of it. The game has falling water there, but no rock. The crest, shade and foam in the picture are laid in for the picture only.

**The west point and the marsh behind it** (x -57 to -34, y -20 to -8). The Storm Brook runs out through a valley 3 m deep between two fields at 6 m, and nothing said so: the
marsh, both fields and the clifftop read as one flat piece. Its north side now has a soil bank with `Steps3` where the cliff walk goes down. Its south side faces away, so it gets
a lip, and the walk comes up through it by `Rise3`. `repaint` matters as much as the pieces: wet peat lay on the high side of both edges. Peat and mud stay low, grass
runs to both brows. The brook keeps its line. The cliff on the point shows 6 m of dry rock, because the sea covers the rest.

**The light's head** (x 169 to 218). The island plan has its outline at +11 m (`Form_NeHead.asset`). **Its ring of walls already exists**, `Wall_079` to `Wall_146`, with status Held, so nothing is
drawn of it. Bring those live and give them the red-brown face; do not add a second ring. `walls` has the same face as it should look: 42 m of brow, 170
stations a quarter metre apart, right to left, each `brow x, y, toe x, y, drop`, in the order and sense of `CliffWallDef`. Its line is smoother than theirs, and its drops come from the height map as it
is now. The held walls were measured before the rock pools were cut: 28 of their 290 toe points are more than 2 cm off the ground, by up to 0.9 m at the pools, and `StPetersWallsAgreeWithGroundTests` refuses that once
they are live. **Measure `ToeElevations` and `DropMetres` again on the height map.** Both ends of the ring keep their full height. One red-brown `Buttress9` (`stands`) covers the seam at x 203. The neck beside it is nine bank pieces and a
rockfall: 2 m high at the west, where the neck is a ramp people walk up, and growing to the wall's own height. Pieces were not used for the head itself: a wall is what the game already knows how to build, block and wet.
**An 11 m face covers 8.4 m of the shore below it, as every wall on the island does.** That hides six of the fourteen rock pools (01 to 06), five of the six beach finds (`prop.stp_ne_find_0`,
`_1`, `_3`, `_4`, `_5`), a rock and a kelp plant. **Decided:**

- **The five finds move to the open beach just south.** `thingsMoved` has each new place and the height of the ground there. They lie along the line of the highest tide (2.2 m), because the game draws the sea
  under a find: one that lies lower shows on top of the water. Two are turned to lie along the beach (`dir`). To move them: `At`, `Z` and `Dir` in `KeyScene_stp_ne_light.asset`, the same five rows in `StPetersKeyScenesRecord.cs`, then
  `StPetersLayerRefresh.ApplyKeyScenesPatchBatch`. A test wants `Z` within 5 cm of the ground. Taking the pinned package in again would put them back.
- **The rest is given up, and nothing has to be taken out.** `thingsDropped` names the six pools, `Shoreline/Rock_bs` at (189.8, 35.8) and `ShorePlants/SugarKelp` at (210, 42.3). The wall in `walls` covers them and sorts
  in front of them (`CliffWallGeometry.SortY`, read in the code, not run). **Leave their data alone**: a guard counts 24 rock pools on the island, and tests count its rocks and its shore plants.
  The foot of the held ring lies up to 1.2 m higher up the shore, and the ring ends sooner. Laid as it is, a quarter of pool 06 and the bottom of the kelp stay in view. Kelp at the foot of a cliff in the sea is right.
  For the pool, carry the end of the ring out to x 219, as `walls` has it. The eight pools round the north and east stay.

The back of the head has the High lip, and the neck behind it has two low steps, an outer edge, and one more by the shore path, so the climb from 6 to 11 m can be seen. The track to the lighthouse keeps its
line and no lip crosses it.

**The cove and the slip** (183 to 190, -7 to 0). Basil's dory lies on the slip and stays there. `Slip4` is drawn under it and comes down to the shingle to the right. The lip stops at the wharf: no bank
and no lip crosses the lane to the wharf head.

**The slit at (124, -61).** `walls` has the 0.9 m piece that joins the two runs, from the last station of one to the first of the other, so they become one wall. `stands` puts a tan `Gully9`
over the corner, its top under the grass strip.

**What the game has to do.** Read in the code, not run:

1. **End the wall at `wallStops`, at full height, and the light's head at both its ends.** The taper and the fade must be off there. They are constants (`RunEndKeep`, `RunEndTaperPerDropMetre`,
   `RunEndFadeMetres` in `CliffWallGeometry`), so this needs a switch for each end. Without it the wall still melts away beside the new piece.
2. **No soft strip where pieces stand.** `Scarp` in `StPetersShoreLines.asset` is one switch for the whole island. Off is the simple choice: every
   drop it lies on now has a wall, a bank or a lip. `TurfLip_Bank` must not hang over the pieces either: they carry their own grass.
3. **Paint grass out to the `brow` line and a third of a metre past it**, over sand, marram, shingle and talus. Leave paths and brook beds as they are.
   Without this a strip of sand shows on top of the bank.
4. **Block walking between `brow` and `foot`** where the drop is over about 1.5 m. Walls already do this: `CliffWallSurface.BuildFaceBlocker` fills the drawn
   face from brow to foot. The same shape fits here. Leave it open at every `ground` piece, which are the ways up. A drop
   under 1.5 m, or one up to 4 m that falls less than 0.6 m for each metre along, gets no piece and stays open.
5. **Lay the lips.** The code takes only brows it has traced itself, has one strip slot for every facing (`ShoreBrowEdgeTurfLip`) and lays them Up, Right, Left. Five things have to change:
   - **Take the lines from `lips`.** By itself the game finds a brow only where turf ends at it, and on most of these grass lies on both sides. One column for each texel, as `Runs` makes them.
   - **A slot for each of the eight strips the island uses**, with its own `LineRow` (24, 26 or 30). A test pins `ShoreBrowEdgeAcross` off; it has to be on.
   - **Sides first, the others over them.**
   - **Thin an end from the middle of the strip, not from its far side.** Over `thin` metres, leave out more and more rows just past the turf (from the fifth row over the line), and move the rest in.
     Then the two steps of shade run to the very end. Cut from the far side, as the game does now, the shade goes first and a raw black edge with teeth is left. `layLip` in `places11.js` does it.
   - **No crumble in the run.** The game's own crumble leaves columns out everywhere, and on these strips that cuts black posts into the edge.

   Block walking from the line to `foot`, open at the `rises` for their whole length. No lip needs an inset or a jag: the line is where the turf bends.
6. **Sort by the foot point**, as the rocks do: someone on the beach is in front, someone on top is behind. `ground` pieces go under everybody.
7. **Import the packed pages**, or import like the join pieces (section 1), with the new names and a stones list that has `red`, `tan` and `soil` in it. The catalogue has none of the three.
8. **Clear the plants** in `plantsInTheWay`: they stand on a new face, lip or stair, or on a path's new line.

**Memory.** `node bakeCoast11.js <outDir> --only packed` cuts out the 121 cells the island uses (wet and awash only where the tide reaches the foot) and packs them on two pages of
at most 1024 x 1024: **29.6 MB** as RGBA32 with four maps. `StPeters.json` says where each one is, and its foot point. As whole sheets everything in `banks/` would be over 300 MB and should never
be loaded together. The two new walls use the red-brown and tan faces that are loaded anyway.

**Not solved by these pieces:**

- **The west point** has room for three steps only, so they are big ones.
- **Paths to move in the island plan.** `pathsMoved` says from where to where, `repaint` has the new lines. `Path_ShorePath` moves in five short stretches (x -36, -9 to 3, 88 to 98, 108 to 110, and 157 to 159),
  `Path_EastGapPath` beside the lower fall, and the last 2 m of the slip road, which the code draws.
- **Things to move**: a black rush (170.1, -50.1), a glasswort (155, -53.7), a knotted wrack (168.7, -43.5), the plants, and the five finds (above). `inTheWay` has them all.
- **Pieces taller than their drop, on purpose**, where the last step has to reach a wall that stands beside it: the main beach at x -4 to 6 and at 57 and 68, the brook mouth's
  east side, and the last two steps up to the light's head. They are up to 3 m taller than the ground says.
- **A slanting brow makes a wall's grass strip lean.** The game moves the strip a column at a time along the brow, so where the brow runs up the screen its stones and hanging grass lean with it. That is
  how every wall is drawn today. At the seaward end of the light's head (x 217 to 218), where it is worst, a `TurfLip_SideHigh` takes over: leave the wall's own strip off there.
- **The shore behind the lighthouse becomes a low-tide walk.** Today people can walk straight down the 11 m slope to the rock pools `Pool_StpNePlatform07` to `10`. With the lip and the wall there is no way down, and the way round
  from the south is dry only when the sea is below about -0.15 m.
- **The low steps on the neck** are under 1.5 m and must not block walking.
- **`prop.stp_beach_steps`** in the main beach scene is replaced by `Steps4`, and the two weed drapes `Growth_0057` and `Growth_0058` hang where the new gully stands.
- Square patches of rock in the meadows are the ground kit's own and are left to ground pass 10.
- Other islands and the mainland were not looked at. `bankLine` in `banks11.js` picks the pieces for any edge, given its brow, its floor and its crossings.

## 4. Live effects that would put the stripes back

The old faces needed lines added to show their beds. These have beds. **Decided: these go off or right down.**
The names and the "today" numbers are from `CliffFaceMix_StPeters.asset`. The "start at" column is where to begin, not measured in the game:

| setting | today | start at | why |
| --- | --- | --- | --- |
| `LedgeTierCount` | 3 | 0 | adds level lit and dark lines at heights the beds do not have |
| `LedgeTierShadeRows`, `LedgeTierShadeTiers` | 4, 2 | 2, 1 | only if the wall needs one ledge line back (`LedgeTierCount` 1) |
| `TideMarkTexels`, `TideZoneShare` | 2, .35 | 1, .2 | level lines every 9 px over the lowest third |
| `ButtressPitchTexels` | 112 | 0 (off) | whole shaded columns, on a wall that now has shaded sides of its own. A test refuses 0 today and has to allow it |
| `FaultCrackShare` | .35 | 0 | broken upright lines between fault blocks |
| `FaultThrowTexels`, `FaultSlideTexels` | 1, 2 | 0, 0 | they shift the picture in 12 x 30 blocks, which chips the edges of large stones |
| `JointSpacingTexels` | 0 (off) | leave at 0 | |
| `FaceRampFootShare`, `FaceRampDeepShare` | .35, .25 | keep | the darker foot helps the wall leave the floor |
| `LedgeSaturationKeep`, `LedgeContrastKeep` | .8, .85 | keep | tests hold them, and they do no harm here |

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
| lips for hidden drops, new | 5.75 MB for the eight strips St Peters uses, 7.00 MB for all ten | nothing |
| ten grounds, three steps, four maps | 30.00 MB | 30.00 MB |
| ten rock forms, two stones, three dressings, four maps | 72.77 MB | 72.77 MB |
| **join pieces, all new** | **143.9 MB** | nothing |
| **bank pieces, and the join pieces beside them, all new** | **29.6 MB** for St Peters, packed | nothing |

For the bank pieces see section 3. The join pieces are the larger new cost, and it is large if everything is loaded at once. Biggest: `RunEnd` 20.8, `Buttress9` 20.5, `Slump` 19.2, `Gully9` 15.5.
**Decided: a region loads only the sheets it uses.** If that is still too much: drop the wet and awash rows for pieces that stand above the tide
(a third each), then compress the mask and normal maps.

## 7. For `docs/art/rigs/README.md`

Not edited here, so the art branches do not collide. The line to add:

> | `coast-11/` | `CoastRig11` | cliff faces (red-brown, tan, soil), grass edge and seasons, lips for drops that face away, twelve join pieces, banks and path steps from 2 to 9.5 m, ten grounds, ten rocks. Loads `px-cliff-face-kit`, `px-cliff-styles`, `rock-px-kit` and the pass 9 terrain light and changes none. **Unbaked.** Intake: `docs/art/coast-11-intake.md` |

## 8. With the shore plants (kit 6) and the ground (pass 10)

The weed of that kit sits on these ledges without a change to either: `bank-scene` has its wrack drapes over the step of a ledge, two beds on the flat
and one patch of Irish moss. The `Rockweed`, `Eelgrass` and `Irishmoss` grounds and the weed on the rocks use tones close to its own, a step quieter, so
a standing plant stands out from the ground of its own kind. A drape is drawn level: put it where a lip runs level for its length.

Ground pass 10 redraws none of these ten grounds, so the two do not collide. Its import changes the same terrain importer tests and byte fixtures
that these ten need changed, so bring these grounds in after it.

## 9. Not checked, or still open

- Nothing has been seen in the game: scale, live effects, sorting of the pieces against the player, walking against the banks, or frame time.
- The new brook line at the Gap Brook moves points that `StPetersBrookRunOutTests` pins. Those tests change with it, or the line stays and the ledges move.
- A bare 24 m run shows its 12 m repeat to someone looking for it.
- `TurfLip_Ledge` is redrawn, but St Peters does not use it (`ShearedTurfLip` is empty there).
- Rocks: the kit's shapes had pinholes that its grain hid. They are filled. No rock reaches further than before, so colliders need no change.
