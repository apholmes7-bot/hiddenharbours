# Coast rig 11: cliffs and shore

A cliff made of a few big blocks, with soil and grass hanging over the top, standing on a floor you can tell from the wall.
Painters and pieces only. It loads the kits it builds on and changes none of them. No Unity, no packages, no clock, no unseeded numbers.

```
node checks11.js               every check, about 30 s (--part joins for one)
node sheets11.js               the review sheets, into review/
node bakeCoast11.js <outDir>   every picture the game would import (--only faces,lips,floor,joins,rocks)
```

| file | what |
| --- | --- |
| `coastRig11.js` | the loader. Global `CoastRig11` |
| `stone11.js` | part 1, the rock faces: red-brown and tan |
| `soil11.js` | part 1, the soil face |
| `lip11.js`, `LipSeasons.json` | part 2, the grass edge and its four seasons |
| `block11.js` | one loose block, shared by rubble, rockfall and talus |
| `joins11.js` | part 3, the pieces that hide joins |
| `floor11.js` | part 4, ground tiles in the pass 9 format |
| `rocks11.js` | part 5, ten rock forms in sandstone and granite, on the rock kit's shapes |
| `light11.js` | the game's cliff relight, ported, for looking |
| `today11.js`, `scene11.js`, `sheets11.js` | today's art, the test headland, the sheets |

How it goes into the game: [`docs/art/coast-11-intake.md`](../../coast-11-intake.md).

## Rules it is drawn by

- **Masses, then blocks, then a few cracks.** Five main beds in 9 m, at the same heights in both skins and at every edge, cut into blocks one
  to three metres wide. A block has a side to the light, a front and a shaded side. Two thin beds, no more.
- **Pale means lit.** The palest tone is only on tops that would catch the sun.
- **A wall stands and a floor lies.** The floor is paler, greyer and nearly empty. Loose things on it have a lit and a shaded side.
- **Weed and shells are known by shape**, in clumps with calm ground between.
- **Every edge is a stair of whole pixels.** No dots, no dither, no outline, nothing stretched, slanted or turned.
- **What the game does live is not painted in**: shadow, wet foot, tide marks, foam, snow.

## The sheets, all at 1x

| sheet | shows |
| --- | --- |
| `gate-scene` | the headland, today and new, at noon, sunset and night |
| `shore-scene` | the same with weed, shellfish, rocks, a slump and a rockfall |
| `faces-24m` | a 24 m run of each skin, and a change of skin |
| `faces-red-all`, `-tan-all`, `-soil-all` | five directions, three slopes |
| `grass-edge`, `grass-edge-seasons` | the four strips, the four seasons |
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

- The tallest buttress is plain and a little tower-like. The outside corner still looks like two columns side by side.
- The soil face is soft patches more than form: in a bare run it can look like camouflage.
- A bare 24 m run shows its 12 m repeat to someone looking for it.
- Full rockweed (`_Hi`) hangs in rows like a curtain. Full eelgrass is the busiest ground of the ten (4.9 % lone pixels, limit 5).
- The tan and the red-brown now sit close together. They read as one coast, but the change of skin is quieter than it was.
