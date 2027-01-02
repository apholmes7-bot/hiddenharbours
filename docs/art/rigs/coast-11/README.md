# Coast rig 11: cliffs and shore

A cliff made of a few big blocks, with soil and grass hanging over the top, standing on a floor you can tell from the wall.
Painters and pieces only. It loads the kits it builds on and changes none of them. No Unity, no packages, no clock, no unseeded numbers.

```
node checks11.js               every check, about 90 s (--part joins for one)
node sheets11.js               the review sheets, into review/
node bakeCoast11.js <outDir>   every picture the game would import (--only faces,lips,floor,joins,rocks,banks,packed)
node places11.js               what stands where on a region's shore, and the pictures of it, about 20 s

--region <name>                the region places11, game11, checks11 and bakeCoast11 work on. St Peters, if none is named
```

| file | what |
| --- | --- |
| `coastRig11.js` | the loader. Global `CoastRig11` |
| `stone11.js` | part 1, the rock faces: red-brown and tan |
| `soil11.js` | part 1, the soil face |
| `lip11.js`, `LipSeasons.json` | part 2, the grass edge, the ten lips for drops whose face is hidden (turf in three depths, bare rock in two), and the four seasons |
| `block11.js` | one loose block, shared by rubble, rockfall and talus |
| `joins11.js` | part 3, the pieces that hide joins |
| `floor11.js` | part 4, ground tiles in the pass 9 format |
| `rocks11.js` | part 5, ten rock forms in sandstone and granite, on the rock kit's shapes |
| `banks11.js` | part 6, low ground to high ground: banks 2 to 9.5 m high, a path's steps, a brook's ledges, a path's steps down a drop that faces away, a boat slip that comes down sideways, and `bankLine`, which picks the pieces for a stretch |
| `region11.js`, `regions/<name>.js` | which region the tools work on, and all they know of it: its size, its files, whether it has a terrain plan, and the hand-made list of what stands where |
| `places11.js`, `StPetersBanks.json` | real places of a region, today and new, and its list: pieces, lips, stairs, walls, ground to paint again, paths and brooks that move, what stands in the way, and new places for what the light's head hides |
| `things11.js` | buildings, fences, boats and props of `StPeters.unity`, drawn into the place pictures. For looking only |
| `bank11.js` | the low bank scene. Its weed is drawn by the shore plant kit (`../plants-shore-6`), which is loaded and not copied. `PLANTS6` can name another copy of its `shorePlantRig6.js`. Without the kit the scene has no weed |
| `light11.js` | the game's cliff relight, ported, for looking |
| `today11.js`, `scene11.js`, `sheets11.js` | today's art, the test headland, the sheets |

How it goes into the game: [`docs/art/coast-11-intake.md`](../../coast-11-intake.md).

## Rules it is drawn by

- **Masses, then blocks, then a few cracks.** Six thick beds and two thin ones in 9 m, at the same heights in both skins at every left and
  right edge. Between the edges they never run level for long: at three to five cracks the stack drops or lifts, each bed by its own
  amount, thin beds pinch out, and some blocks fill two beds. A block has a side to the light, a front and a shaded side.
- **Soil is not rock.** It has no beds and no blocks: crumbling lips, the earth that came down under them, roots, small stones.
- **Grass falls, it is not a fringe.** Locks spring from the edge, bend over and hang, each its own length, width and way, lit on the bend.
  Between tufts there is bare soil, and here and there the turf folds over in one soft mat.
- **Pale means lit.** The palest tone is only on tops that would catch the sun.
- **A wall stands and a floor lies.** The floor is paler, greyer and nearly empty. Loose things on it have a lit and a shaded side.
- **Weed and shells are known by shape**, in clumps with calm ground between.
- **Every edge is a stair of whole pixels.** No dots, no dither, no outline, nothing stretched, slanted or turned.
- **Every drop has a face, and one scale.** 24.5 pixels a metre, foot on the floor, brow where the height puts it. So a cliff comes down to a
  beach in steps you can count, and a 3 m bank is half a 6 m one.
- **A bank that runs up the screen is a flight of short faces**, each standing out in front of the last. Never a smear, a slant or a ruled upright.
- **A way up looks like one.** A path climbs in visible steps, a brook comes down over ledges. Everything else is a face.
- **A drop that faces away has a lip, and the lip never breaks.** Its face cannot be seen, so one line says it all. From the high side: a roll of turf that gets paler to
  where it bends over, long grass standing on it, then flat dark, deepest right at the edge, then two flat steps of see-through shade that let the low ground show and run out.
- **Nothing pale past the dark, and no line on the near side of the turf.** Either one turns the picture round: people who had not seen it before took a lit ledge past the dark for a cliff facing
  them. No bushes on it either: they make a hedge of it.
- **The dark is as wide as the drop is deep.** Low for 1 to 3 m, the plain one for 3 to 7 m, High for more. Bare rock has a lip of its own, a broken stone edge without turf.
- **A lip is whole in its middle and thins only at an end.** It thins by losing rows just past the turf, so its two steps of shade run to the very end. Cut from the far side it ends in black teeth.
- **What lies past the dark is paler than the dark, and not the lawn again.** Dune grass, shingle or rock. Wet peat merges with the dark, and the same lawn on both sides makes a ditch of it.
- **A lip that runs up the screen is drawn for it.** Its grass and stones stand upright. It is not the other one laid on its side.
- **Steps down a drop that faces away are black under the brow and paler with every tread toward the foot.** The logs are pale with their shade behind them. No dark line on a step's near side: that is
  a riser, and the stair climbs. It gets a little narrower toward the foot.
- **A slip that comes down sideways** is the same stair a quarter round: palest crest on the high side, darkest tread under it, paler to the foot.
- **Wet ground stays low.** Peat and mud at the foot, grass to the brow.
- **A brook that runs slantwise falls twice.** Each ledge is square to you and stands on the brook's own line, with a shelf between.
- **What the game does live is not painted in**: shadow, wet foot, tide marks, foam, snow.

## The sheets, all at 1x

| sheet | shows |
| --- | --- |
| `gate-scene` | the headland, today and new, at noon, sunset and night |
| `shore-scene` | the same with weed, shellfish, rocks, a slump and a rockfall |
| `bank-scene` | a low bank, 2 to 3 m, whose corner comes toward the camera, with a stepped ledge and the shore plant kit's weed on it |
| `faces-24m` | a 24 m run of each skin, and a change of skin |
| `faces-red-all`, `-tan-all`, `-soil-all` | five directions, three slopes |
| `grass-edge`, `grass-edge-seasons` | the four strips, the four seasons |
| `north-shore` | the point on the north shore, today and new: a lip round three sides, a lower edge under it, the fall, and the stairs through them |
| `lip-hidden-drop` | the lips of a hidden drop: four seasons, three depths, bare rock, along a slope, round a point, up both sides |
| `west-point` | the west point and the marsh valley behind it, today and new: a bank that faces you, a lip that faces away, and a path over both |
| `low-to-high` | ten real places on St Peters where low ground meets high, today and new. The brooks' water is laid flat, and the sea is drawn up the rock, for the picture only |
| `light-head` | the 11 m head the lighthouse stands on, today and new, with the tower and the keeper's house |
| `bank-pieces` | every bank, path step and brook piece, the stairs through a lip, and the slip |
| `join-pieces` | the bare join, then each piece standing over it |
| `ground-tiles`, `rocks` | today and new |

## What today's art does wrong (measured on main, S and SE walls)

- **Red-brown face.** The tone changes every 2 pixels going down, and 16 % of the face is a thin dark line. It repeats every 6 m
  along and every 4.5 m up, so a 9 m wall shows the same picture twice, one above the other. From a step back it is brown noise.
- **Tan face.** Straight dark lines run up to 381 pixels, nearly the whole 12 m. Over half the face is in its palest tones, so
  nothing looks lit. One blue-grey band rules a line along the whole coast. It reads as planks.
- **Soil face.** The calmest of the three. It already passes the thick-bed and thin-line limits. What fails is that every square
  metre is alike, and the same gullies come round every 6 m.
- **Skin change.** Six metres of 12 x 6 pixel squares swapping between two pictures that share no bed.
- **Grass edge.** Single blades one pixel wide. 12 to 17 % of its pixels match none of their neighbours. The bank strip has ruled lines.
- **Floor.** Ledge is 14 away from the red-brown wall in colour, so floor and wall are one surface. Bundles of scratches everywhere.
  Talus is crazy paving. Shingle lies on near black. Rockweed, mussels, oysters and moss are grain.
- **Rocks.** 13 to 23 % lone pixels. The shapes are good and the noise hides them.

## What still reads wrong

- The soil face's slow light and dark patches have clear edges. In a bare 24 m run they look a little like a map.
- A bare 24 m run of rock still shows its 12 m repeat to someone looking for it. It is harder to find than before, but the light's head is one such run.
- The slimmer tall buttress (B and D) is still rather upright. The outside corner is plain for its height.
- A bank that turns away from you is steps of 1.7 to 3.5 m. Close up you can tell that they are pieces.
- The west point's cliff has room for three steps only, so they are big ones.
- The dark of a lip can still pass for a trench at first glance. People who had not seen it before said so, and then read it right from the turf.
- A wall's grass strip leans where its brow runs slantwise up the screen. That is how the game lays it on every wall.
- Close up, with nothing beside it, a stair that goes down away from you still takes a second look. With its bank and lip around it, it does not.
- A lip has three depths. Between two of them the change is a step in the dark, hidden at a bend or a stair where the place allows it.
- The foot of the light's head is a clean line in the picture. The rough outline of a foot is the game's work.
- Full eelgrass is the busiest ground of the ten (4.9 % lone pixels, limit 5).
- The tan and the red-brown sit close together. They read as one coast, but the change of skin is quieter than it was.
