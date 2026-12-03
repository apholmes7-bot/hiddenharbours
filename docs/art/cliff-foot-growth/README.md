# Cliff-foot growth: source art

What the ebb uncovers at the foot of the St Peters cliffs: **rockweed and green weed / moss** (olive and greens),
**mussel beds** (blue-black clusters) and **barnacle crust** (pale speckle). P1 The Sea Has Moods: the tide shows you
the rock it covers. P3 Living Working Coast. This folder is **source art for the local team to import**. Nothing here
touches a scene, prefab, Def asset or C#.

## The look, and how it matches the floor

- **Same scale and view as the shore floor**: 32 px a metre, plan view, one texel a pixel (`Terrain/Ledge.png`,
  `Rockweed.png`, `Musselbed.png` are 256 px for 8 m).
- **Flat stepped tones**: 4 to 7 per kind, 1-bit alpha, no ramps, no dither, no partial alpha. The script refuses to
  write a piece with an off-palette texel or a partial alpha.
- **No keyline**, like the terrain tiles: the growth lies in the floor, not on it like a prop.
- **Upper-left key.** Each frond, cushion and shell is lit on its upper-left side and shaded on its lower right. The
  thicker growth casts a one-texel shadow on the rock to its lower right.
- **Reads off the brown rock by hue and value.** Olive and green against red-brown, blue-black, and pale grey.
- **Every colour already exists in the repo**:

| Kind | Tones | From |
|---|---|---|
| rockweed | `#252920 #343220 #463d20 #5e5122 #7d6a3a #968049` | the Rockweed terrain tile's frond ramp, topped with the two lit olives of `Sprites/Shore/SeaweedClump.png` |
| moss / green weed | `#243a2e #3f5e30 #577a39 #7fa87e` | the art bible's kelp green and lichen/moss (4.1), and the two moss greens of `Sprites/Shore/TidePoolRock.png` |
| mussel | `#1c2730 #28303b #363b49 #49536b #8b97ac` + `#443927` byssus + `#a29686` dead valve | the Musselbed terrain tile's shells and mud, two blues of `Sprites/Shore/Finds/Mussel.png`, the terrain's shell speckle |
| barnacle | `#6f6e6b #98928a #a29686 #b8b09c #d9d2c0` | the terrain tiles' barnacle speckle, `TidePoolRock.png`'s pale greys, `Ledge.png`'s neutral dark grey |

## What is here

Per kind: one **seamless 64x64 fill** (2 m; it wraps on both axes, its gaps clear so the rock shows) to tile over a run
of ledge, and **four scatter decals**, largest to smallest, to break the fill's edge and dot the rock beyond it. Each
piece is one file named by its stable id, pivoted at its centre. `out/CliffFootGrowth.json` lists every piece's id
(`decor.cliff_foot_<kind>_<piece>`), size in px and metres, coverage and colours.

| Kind | fill | decals (px) |
|---|---|---|
| rockweed | `CliffFootGrowth_rockweed_fill.png` 64x64 | `_drape` 44x34, `_clump` 30x24, `_tuft` 18x16, `_sprig` 10x10 |
| moss | `CliffFootGrowth_moss_fill.png` 64x64 | `_mat` 40x28, `_cushion` 24x18, `_tuft` 14x11, `_fleck` 8x7 |
| mussel | `CliffFootGrowth_mussel_fill.png` 64x64 | `_bed` 40x28, `_cluster` 24x17, `_clump` 13x10, `_few` 8x7 |
| barnacle | `CliffFootGrowth_barnacle_fill.png` 64x64 | `_crust` 40x28, `_patch` 24x18, `_spot` 14x11, `_speck` 9x8 |

`contact_cliff_foot_growth_1x.png` (552x1000) and `_4x.png` (2208x4000) show:
- the existing Ledge, Rockweed, Musselbed and Talus tiles;
- each kind's fill tiled over Ledge and alone;
- its decals on grey and on Talus;
- a mock-up of the foot of the cliff (the Sandstone face tile, the `Toe_S` decal, Ledge floor) dressed with all four.

```bash
git lfs pull --include="Assets/_Project/Art/Terrain/Ledge.png,Assets/_Project/Art/Terrain/Rockweed.png,Assets/_Project/Art/Terrain/Musselbed.png,Assets/_Project/Art/Terrain/Talus.png,Assets/_Project/Art/Terrain/Sandstone.png,Assets/_Project/Art/Terrain/Cliffs/Decals/Toe_S.png"
```

```bash
python3 docs/art/cliff-foot-growth/make_cliff_foot_growth.py
```

```bash
python3 docs/art/cliff-foot-growth/make_contact_sheet.py
```

Python 3 with Pillow. The drawing is seeded from each piece's id, so a re-run writes the same pixels.

## Where each grows (so they are laid true)

Barnacles highest, as a crust along the toe; rockweed below them, draped seaward over the exposed ledge; mussels in the
**sheltered** hollows and cracks, not on open rock (the terrain README: "Musselbed and Rockweed do not belong on the
same rock"); green weed and moss where fresh water seeps out at the cliff foot.

## Import steps (for the local team, in the editor)

1. Copy `out/CliffFootGrowth_*.png` into a new `Assets/_Project/Art/Sprites/Shore/CliffFootGrowth/` folder.
2. Import settings, all of them: Sprite (Single), 32 px per unit, **Point** filter, no mipmaps, no compression
   (DXT blocks show on alpha decals; see the terrain README), alpha is transparency, pivot centre. Fills: wrap mode
   Repeat if they are used as a tiling texture; leave Clamp if they are placed as tilemap tiles.
3. **Fills**: a Tile per fill at 2x2 m (64 px at 32 px per unit) on a ground-decal tilemap layer above the terrain and
   below every prop. Paint runs along the foot of the cliffs. **Decals**: scatter along a run's edge and beyond it
   (the four sizes are there to break the straight edge of a run).
4. Draw them **under the water surface**, so the tide covers them at high water and they show at low tide, as the
   terrain's beds do. Exactly how depends on the layer order of the St Peters scene, which was not checkable here.
5. If they are to be Def-driven decor later (seeded placement, like `SeaweedDef`), the ids in `CliffFootGrowth.json`
   are the stable ids to use. No Def is created here.

## What could not be verified here

This container has no Unity, no GPU and no C# toolchain, so the game and its tests were not run. Nothing here was
seen in-engine. Unverified:

- how the pieces look under the game's lighting, wet/tide shading and water;
- the sorting layer they need against the terrain and the water;
- whether the tilemap or the terrain splat is the better carrier for the fills.

## What still reads wrong

- **Rockweed is the lowest-contrast of the four on Talus.** Its olive is close in value to the brown. That is true of
  the existing Rockweed tile too: it reads by mass. Lay it as fill runs; the sprig alone almost disappears.
- **A run of fill ends in a straight cut.** There are no edge or corner pieces; the decals have to break the edge.
  Edge strips (like the terrain kit's 256x128 transitions) would be the next piece of work.
- **A 64 px fill repeats visibly** over a large area (the terrain tiles are 256 px). Mix in decals, or use the fill
  only in short runs.
- **The moss cushions read a little "broccoli"**: round, even domes with a pale lichen cap. It reads as moss, and
  clearly not rock, but it is the least natural of the four.
- **The barnacle crust's core reads as flat pale cut-outs** with the speckle round them; up close it is more paint
  splash than texture.
