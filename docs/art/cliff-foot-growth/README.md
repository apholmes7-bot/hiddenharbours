# Cliff-foot growth: source art

What the ebb uncovers at the foot of the St Peters cliffs: **rockweed and green weed / moss** (olive and greens),
**mussel beds** (blue-black clusters) and **barnacle crust** (pale plates). P1 The Sea Has Moods: the tide shows you the
rock it covers. P3 Living Working Coast. This folder is the **source** (the drawing scripts and the contact sheets).

**Where it landed.** The 68 pictures and `CliffFootGrowth.json` live in
`Assets/_Project/Art/Sprites/Shore/CliffFootGrowth/` (the drawing script's `out/` copies are not kept here; re-run the
script and copy them across to change a picture). One `ShoreGrowthDef` record per piece is in
`Assets/_Project/Data/Decor/CliffFootGrowth/` (written from the contract by `ShoreGrowthDefBuilder`), and the scatter's
tunables are `ShoreGrowthScatter_StPetersCliffFoot.asset` beside them. The St Peters layer-refresh step `ShoreGrowth`
plans where the decals lie along the live cliff toes, and it is applied to `StPeters.unity` (root `StPetersShoreGrowth`).

**How the scatter is tuned (all in the scatter asset).** The kinds are zoned by the tide in bands that do not overlap:
mussels lowest, rockweed above them, barnacles from neap low water up, moss at the top. Each band names the painted
grounds it may lie on (`Grounds`, the terrain's material names); the ground is checked under the picture's centre and
four inset corners (`GroundCheckInset`), so no piece lies on sand, dune or the flats. Rockweed and mussels are kept off
the painted rockweed canopy, where an olive frond on olive weed does not read; barnacles may lie on bare rock alone (Shelf,
Shingle, Talus, Ledge), never on a painted weed, where a pale crust reads as a blotch lying on the weed. **Barnacles are
not planted at St Peters** (their band's weight is 0): the dressed toes there show weed in game at the barnacle band's
height, so even the low grey strips read as grey pieces lying on weed. The band, its grounds and the decals' weights are
kept, so raising the band's weight plants them where rock shows. No piece stands
within `ShorePlantClearanceMetres` of the region's own shore plants. Variant weights favour the large rockweed
pictures and the barnacle crust strip; the smallest ones read as dots at 1x.

## The look, and how it matches the floor

- **Same scale and view as the shore floor**: 32 px a metre, plan view, one texel a pixel (`Terrain/Ledge.png`,
  `Rockweed.png`, `Musselbed.png` are 256 px for 8 m).
- **Flat shapes, no dots** (the owner's rule of 12-05). Every piece is built from whole shapes: a frond, a cushion, a
  shell, a barnacle. Each is lit on its upper-left side and shaded on its lower right in a few flat tones. **No opaque
  texel lacks a 4-neighbour of its own colour, and no clear texel is a lone hole inside the growth**: the script checks
  every piece and refuses to write one that fails. No ramps, no dither, 1-bit alpha, every texel a palette entry.
- **No keyline and no cast shadow**, like the terrain tiles: the growth lies in the floor, not on it like a prop.
  Shapes part from the rock and from each other by tone alone.
- **Reads off the brown rock by hue and value.** Olive and green against red-brown, blue-black, and pale grey.
- **Every colour already exists in the repo**:

| Kind | Tones | From |
|---|---|---|
| rockweed | `#252920 #343220 #463d20 #5e5122 #7d6a3a #968049` | the Rockweed terrain tile's frond ramp, topped with the two lit olives of `Sprites/Shore/SeaweedClump.png` |
| moss / green weed | `#243a2e #3f5e30 #577a39 #7fa87e` | the art bible's kelp green and lichen/moss (4.1), and the two moss greens of `Sprites/Shore/TidePoolRock.png` |
| mussel | `#1c2730 #28303b #363b49 #49536b #8b97ac` + `#a29686` dead valve | the Musselbed terrain tile's shells, two blues of `Sprites/Shore/Finds/Mussel.png`, the terrain's shell speckle colour |
| barnacle | `#61615e #7d7b76 #8a837c #98928a` | `Irishmoss.png`'s dark and pale greys, `Shingle.png`'s grey, the terrain tiles' barnacle speckle colour: only a step paler than the rock grounds (luminance about 97 to 147 against the rock's 85 to 100) |

(The byssus brown `#443927` of the earlier draft is gone: it only ever appeared as scattered specks.)

## What is here

Per kind, **13 tiles of 64x64 (2 m)** that lay a patch of any shape on a tilemap, and **four scatter decals**. 68 PNGs in
all, each one file named by its stable id, pivoted at its centre. `out/CliffFootGrowth.json` lists every piece's id
(`decor.cliff_foot_<kind>_<piece>`), size in px and metres, coverage, colours, and for a tile its corners.

| Piece | Corners inside the patch [NW, NE, SE, SW] | What it is |
|---|---|---|
| `fill` | 1 1 1 1 | growth all over; wraps on both axes |
| `edge_n` / `edge_e` / `edge_s` / `edge_w` | 0 0 1 1 / 1 0 0 1 / 1 1 0 0 / 0 1 1 0 | the patch's north / east / south / west edge runs through the tile |
| `outer_ne` / `outer_nw` / `outer_se` / `outer_sw` | 0 0 0 1 / 0 0 1 0 / 1 0 0 0 / 0 1 0 0 | a convex corner of the patch, rounded |
| `inner_ne` / `inner_nw` / `inner_se` / `inner_sw` | 1 0 1 1 / 0 1 1 1 / 1 1 0 1 / 1 1 1 0 | a concave corner: growth everywhere but that corner |

They are **marching-squares tiles**: mark the tile corners that lie inside the patch; each tile is then the piece whose
corners match. A tile with no corner inside is bare rock. The two diagonal cases (NW+SE only, NE+SW only) have no
piece, so lay patches without them. The patch's boundary runs through the middle of its edge tiles, ragged.

**Why the joins hold.** The edges and corners are the fill with whole shapes taken away beyond a ragged boundary,
so every join between any two pieces is a join the fill makes with itself. All 13 tiles of a kind come from one set of
shapes laid on a 64 px torus. A shape is kept or dropped whole:
- a shape inside the tile goes by the piece's boundary;
- a shape across a tile edge goes by a rule that depends only on that edge's two corners and a crossing point the kind
  shares;
- a shape over a tile corner goes by whether that corner is inside.

So a shape on a seam is drawn in both tiles or in neither, and no run ends in a straight cut.

| Kind | fill cover | decals (px) |
|---|---|---|
| rockweed | 0.85 | `_drape` 44x34, `_clump` 30x24, `_tuft` 18x16, `_sprig` 10x12 |
| moss | 0.94 | `_mat` 40x28, `_cushion` 24x18, `_tuft` 14x11, `_fleck` 8x7 |
| mussel | 0.79 | `_bed` 40x28, `_cluster` 24x17, `_clump` 13x10, `_few` 9x8 |
| barnacle | 0.54 | `_crust` 40x14, `_patch` 26x12, `_spot` 14x10, `_speck` 9x8 (low strips) |

The ids of the fills and decals are unchanged from the first draft. Two decal canvases grew by a row or column
(`rockweed_sprig` 10x10 to 10x12, `mussel_few` 8x7 to 9x8) to fit a whole shape. The 52 tile ids for edges and corners
are new.

The shapes:
- **Rockweed**: holdfasts with two to four fronds hanging seaward (down the picture). Each frond is a ribbon 2 to 4
  texels wide in the Rockweed tile's dark olives, lit along its left side, with air bladders in 3x3 lit olive.
- **Moss**: uneven domes in three greens, with a pale cap only on the bigger cushions; a quarter of them are flatter
  sheets of gutweed.
- **Mussel**: teardrop shells any way round. Each has a lit flank, two body tones and a shaded side; some are worn to the
  pale nacre at the hinge (a two-texel patch) and a few are dead, bleached valves.
- **Barnacle**: acorn barnacles 3 to 6 texels across, with lit plates up and left and a dark opening on the bigger ones.
  In the tiles they crowd in clusters over flat scars of old plates, with bare rock between the clusters. The decals are
  low strips of crust instead: crowded young barnacles on a body of the shaded plates' grey along a wandering centre
  line, thickest in the middle and tapering at the ends, the crust strip broken once by bare rock, so a decal reads as
  a crust along the rock and never as an oval clump.

`contact_cliff_foot_growth_1x.png` (572x1324) and `_4x.png` (2288x5296) show:
- the existing Ledge, Rockweed, Musselbed and Talus tiles;
- per kind, a 4x3-tile patch laid from its tiles over Ledge (outer corners, edges, the fill and an inner corner), its
  fill alone 2x2 on grey, and its decals on grey and on Talus;
- a mock-up of the foot of the cliff (the Sandstone face, the `Toe_S` decal, Ledge floor) with all four laid from their
  tiles and decals past their edges.

```bash
git lfs pull --include="Assets/_Project/Art/Terrain/Ledge.png,Assets/_Project/Art/Terrain/Rockweed.png,Assets/_Project/Art/Terrain/Musselbed.png,Assets/_Project/Art/Terrain/Talus.png,Assets/_Project/Art/Terrain/Sandstone.png,Assets/_Project/Art/Terrain/Cliffs/Decals/Toe_S.png"
```

```bash
python3 docs/art/cliff-foot-growth/make_cliff_foot_growth.py
```

```bash
python3 docs/art/cliff-foot-growth/make_contact_sheet.py
```

Python 3 with Pillow. The drawing is seeded from each kind and piece name, so a re-run writes the same bytes.

## Where each grows (so they are laid true)

Barnacles highest, as a crust along the toe; rockweed below them, draped seaward over the exposed ledge; mussels in the
**sheltered** hollows and cracks, not on open rock (the terrain README: "Musselbed and Rockweed do not belong on the
same rock"); green weed and moss where fresh water seeps out at the cliff foot.

## Import steps (for the local team, in the editor)

1. Copy `out/CliffFootGrowth_*.png` into a new `Assets/_Project/Art/Sprites/Shore/CliffFootGrowth/` folder.
2. Import settings, all of them: Sprite (Single), 32 px per unit, **Point** filter, no mipmaps, no compression
   (DXT blocks show on alpha decals; see the terrain README), alpha is transparency, pivot centre, wrap Clamp.
3. **Tiles**: one Tile per piece at 2x2 m (64 px at 32 px per unit) on a ground-decal tilemap layer above the terrain
   and below every prop. A Rule Tile (2D Tilemap Extras) or a corner-based auto-tiler can choose the piece from its
   corners as `CliffFootGrowth.json` records them. Or paint by hand: corners first, then edges, then fill.
   **Decals**: scatter past a patch's edge and over bare rock.
4. Draw them **under the water surface**, so the tide covers them at high water and they show at low tide, as the
   terrain's beds do. Exactly how depends on the layer order of the St Peters scene, which was not checkable here.
5. If they are to be Def-driven decor later (seeded placement, like `SeaweedDef`), the ids in `CliffFootGrowth.json`
   are the stable ids to use. No Def is created here.

## What could not be verified here

This container has no Unity, no GPU and no C# toolchain, so the game and its tests were not run, and no test result
is claimed. Nothing here was seen in-engine. Unverified:

- how the pieces look under the game's lighting, wet/tide shading and water;
- the sorting layer they need against the terrain and the water;
- whether a Rule Tile or the project's own tilemap tooling is the better way to pick the pieces;
- the joins in an editor tilemap. They are right by construction and look right in the contact sheet's patches, which
  lay the PNGs edge to edge exactly as a 64 px grid would.

## What still reads wrong

- **A 64 px tile repeats visibly over a long run.** The rockweed and barnacle bands in the mock-up show the same
  arrangement every 2 m. The terrain tiles are 256 px. A second fill per kind (and edges to match) would break it;
  for now, break long runs with decals.
- **Rockweed reads more regular than the existing Rockweed tile**: holdfasts set a hand apart give it a combed look,
  where the floor tile's fronds tangle. It matches that tile's olives and frond width.
- **Rockweed is the lowest-contrast of the four on Talus.** Its olive is close in value to the brown, as is the existing
  Rockweed tile's: it reads by mass.
- **Barnacles at St Peters' dressed toes.** The toes there carry little bare rock in the barnacle band, and where the
  painted ground is rock the ground can still show as weed in game (the east cliff foot), so even the low grey strips
  read as small grey pieces on weed; the first, near-white oval decals read as clouds on it. They are not planted there.
- **The terrain tiles themselves carry single-pixel speckle** (the white dots on Ledge, Rockweed and Musselbed in the
  contact sheet's top row). That is committed terrain art outside this delivery, and was not changed.
