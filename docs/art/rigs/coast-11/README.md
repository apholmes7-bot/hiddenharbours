# Coast rig 11: cliffs and shore

A cliff made of a few big blocks, with soil and grass hanging over the top, standing on a floor you can tell from the wall.
Painters and pieces only. It loads the kits it builds on and changes none of them. No Unity, no packages, no clock, no unseeded numbers.

```
node checks11.js               every check, about 15 s
node sheets11.js               the review sheets, into review/
node bakeCoast11.js <outDir>   every picture the game would import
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
| `light11.js` | the game's cliff relight, ported, for looking |
| `today11.js`, `scene11.js`, `sheets11.js` | today's art, the test headland, the sheets |

## What today's art does wrong (measured on main, S and SE walls)

- **Red-brown face.** The tone changes every 2 pixels going down, and 16 % of the face is a thin dark line. It repeats every 4.5 m
  both ways, so a 9 m wall shows the same picture twice, one above the other. From a step back it is brown noise.
- **Tan face.** Straight dark lines run up to 381 pixels, nearly the whole 12 m. Over half the face is in its palest tones, so
  nothing looks lit. One blue-grey band rules a line along the whole coast. It reads as planks.
- **Soil face.** The calmest of the three. It already passes the thick-bed and thin-line limits. What fails is that every square
  metre is alike, and the same gullies come round every 6 m.
- **Skin change.** Six metres of 12 x 6 pixel squares swapping between two pictures that share no bed.
- **Grass edge.** Single blades one pixel wide. 12 to 17 % of its pixels match none of their neighbours. The bank strip has ruled lines.
- **Floor.** Ledge is 14 away from the red-brown wall in colour, so floor and wall are one surface. Bundles of scratches everywhere.
  Talus is crazy paving. Shingle lies on near black. Rockweed, mussels, oysters and moss are grain.
- **Rocks.** 13 to 23 % lone pixels. The shapes are good and the noise hides them.
