# Nine Mile Creek: street and shore pieces

Parked vehicles, small boats (moored and hauled out), the bluff's rock and the Falls' water for Nine Mile Creek. Every piece is
drawn as 3D geometry in plan metres (e east, n north, z up) and rendered through the shared light pass at 32 px to the metre,
40 degrees, three-quarter view. The Falls' water is painted pixel by pixel over the cascade rock. Node 18+, built-ins only.

```
node docs/art/rigs/nmc-street-and-shore-pieces-kit/bake.cjs                     # writes every sprite, meta, row and manifest
node docs/art/rigs/nmc-street-and-shore-pieces-kit/checks/check-kit.cjs         # re-bakes in memory and checks the look rules
node docs/art/rigs/nmc-street-and-shore-pieces-kit/review/contact-sheet.cjs     # review/contact-sheet.png
```

The bake is byte for byte: the same scripts always write the same files (GUIDs come from the asset path; a meta that already
exists keeps its GUID).

## Files

| File | What it is |
|------|------------|
| `parts.js` | The ramps every piece uses (all named `ss...`, added to `NmcStores.RAMP` at run time) and the builders the stores kit lacks: a lying cylinder, a waterline clip, a ragged rock slab |
| `vehicles.js` | Five vehicle bodies, each in any paint (`o.paint`): kinds `ssPickupCrew`, `ssPickupWork`, `ssVan`, `ssSedan`, `ssCrossover` |
| `boats.js` | One open-boat hull builder from an offsets table; kinds `ssTownDoryHauled`, `ssBuffDory`, `ssPunt`, `ssAluSkiff`, `ssWorkSkiff`; `o.state` `moored` or `hauled` |
| `bluff.js` | The bluff's red sandstone in bedded, jointed blocks: `ssBluffRock` (`o.k` A to E) and `ssBluffStairFace` |
| `falls.cjs` | The Falls' water: 8 looping frames over the cascade rock |
| `bake.cjs` | The bake |
| `lib/host.cjs` | Loads the four delivered files unmodified into one vm context, then this kit's files; the PNG writer and reader |
| `lib/look.cjs` | The look pass: mode filter, blob and lone-pixel removal, checker and stepped-band removal, all inside one face |
| `lib/meta.cjs` | The Unity metas (sprite, folder, text, asset) |
| `lib/keySceneRecord.cjs` | Reads a key scene record (copied unchanged from the main street kit's `lib/`, so nothing here depends on an unmerged PR) |
| `checks/check-kit.cjs` | The checks (below) |
| `review/contact-sheet.cjs` | The contact sheet |
| `sources.json` | sha256 of every script, of the four delivered files as loaded, and of every sprite's pixels and bytes |

The four delivered files (`nmc-set-pieces-kit/lib/weatherSky.js`, `nmc-set-pieces-kit/lib/coastalPass.js`,
`nmc-set-pieces-kit/nmcSetPieces.js`, `plaza-stores/nmcStores.js`) are loaded as they are and never edited.

## Facings

A facing is the compass point the nose, bow or show face points to. The kit's rig dir turns counterclockwise from north
(0 N, 2 W, 4 S, 6 E); SetPieceDef's frame is clockwise, frame = (8 - rigDir) % 8.

| Facing | Rig dir | SetPieceDef frame | The camera sees |
|--------|---------|-------------------|-----------------|
| N | 0 | 0 | the back (tailgate, transom) |
| E | 6 | 2 | the right side, nose to the right |
| S | 4 | 4 | the front (nose, bow) |
| W | 2 | 6 | the left side, nose to the left |

Vehicles and boats come in all four facings. The bluff pieces face south only (their show face is the sea). The Falls are at
the record's dir 0.

## The pieces

Size in metres (w across, l or d front to back, h high). Sprite size in pixels and the pivot (the foot point) in pixels from
the picture's top left. Every sprite is 32 px to the metre, pivot in its meta (alignment 9).

### Vehicles: parked, doors shut, no driver, no lamp lit

Foot point: the ground under the middle of the body (the plan centre of the four tyres, z 0). Windows dark by tone (no lit
pane, so no `_glow` picture). Folder `Assets/_Project/Art/Sprites/NineMileCreek/StreetAndShore/Vehicles/`, files
`<name>_<n|e|s|w>.png`.

| Id | Size (m) | Sprites (facing w x h @ pivot) |
|----|----------|--------------------------------|
| `prop.nmc_parked_pickup_crew_red` | w 2.0, l 5.3, h 1.90 | N 70x123 @35,78; E 171x84 @85,64; S 70x126 @35,81; W 171x84 @86,64 |
| `prop.nmc_parked_pickup_crew_silver` | w 2.0, l 5.3, h 1.90 | as above |
| `prop.nmc_parked_pickup_work_white` | w 2.0, l 5.3, h 1.94 (rack) | N 70x122 @35,78; E 171x88 @85,68; S 70x125 @35,81; W 171x88 @86,68 |
| `prop.nmc_parked_pickup_work_green` | w 2.0, l 5.3, h 1.94 | as above |
| `prop.nmc_parked_van_white` | w 2.0, l 5.2, h 2.20 | N 70x122 @35,77; E 168x94 @84,74; S 70x152 @35,107; W 168x94 @84,74 |
| `prop.nmc_parked_van_blue` | w 2.0, l 5.2, h 2.20 | as above |
| `prop.nmc_parked_sedan_tan` | w 1.8, l 4.6, h 1.44 | N 64x110 @32,67; E 150x68 @75,50; S 64x113 @32,70; W 150x68 @75,50 |
| `prop.nmc_parked_sedan_teal` | w 1.8, l 4.6, h 1.44 | as above |
| `prop.nmc_parked_crossover_copper` | w 1.84, l 4.6, h 1.70 (rails) | N 66x109 @33,69; E 150x74 @75,56; S 66x120 @33,80; W 150x74 @75,56 |
| `prop.nmc_parked_crossover_silver` | w 1.84, l 4.6, h 1.70 | as above |

The two pickups: a crew cab with a short box, and a regular cab with a long box, a ladder rack and a toolbox. The van is a cargo
van; the two cars are a four door sedan and a five door crossover.

### Small boats

Moored: the foot point is the middle of the hull on the waterline (the water surface, z 0); every outside surface under the
waterline is left out of the picture (the game's water covers that line), the inside of the boat stays. Hauled out: the foot
point is the ground under the middle of the hull (z 0). Folder `.../StreetAndShore/Boats/`, files `<name>_<n|e|s|w>.png`.

| Id | Size (m) | How it lies | Sprites (facing w x h @ pivot) |
|----|----------|-------------|--------------------------------|
| `prop.nmc_town_dory_hauled` | w 1.54, l 4.5, h 1.18 | the town dory (`boat.nmc_town_dory`), upside down on two trestles | N 62x105 @31,70; E 145x57 @72,37; S 62x112 @31,72; W 145x57 @73,37 |
| `prop.nmc_buff_dory_moored` | w 1.54, l 4.5, h 0.73 over the water | a Banks dory in buff and green, oars aboard | N 48x111 @24,65; E 145x34 @72,24; S 48x104 @24,60; W 145x34 @73,24 |
| `prop.nmc_buff_dory_hauled` | w 1.54, l 4.5, h 0.99 | upright on two skids | N 48x113 @24,72; E 145x43 @72,30; S 48x105 @24,67; W 145x43 @73,30 |
| `prop.nmc_plank_skiff_moored` | w 1.5, l 4.2, h 0.85 over the water | a flat-bottomed plank skiff, grey, oars aboard | N 48x108 @24,65; E 135x37 @67,24; S 48x92 @24,54; W 135x37 @68,24 |
| `prop.nmc_plank_skiff_hauled` | w 1.5, l 4.2, h 1.27 | upside down on two trestles (red bottom up) | N 64x92 @32,66; E 135x64 @67,44; S 64x111 @32,74; W 135x64 @68,44 |
| `prop.nmc_alu_skiff_moored` | w 1.68, l 4.3, h 1.32 over the water | an aluminium skiff, small outboard | N 54x116 @27,67; E 149x40 @80,27; S 54x110 @27,70; W 149x40 @69,27 |
| `prop.nmc_alu_skiff_hauled` | w 1.84, l 5.35 with the tongue, h 2.06 | on its trailer, motor tilted up | N 62x114 @31,85; E 181x65 @80,46; S 62x143 @31,88; W 181x65 @101,46 |
| `prop.nmc_work_skiff_moored` | w 1.88, l 4.8, h 1.38 over the water | a fibreglass work skiff, tiller outboard | N 60x127 @30,73; E 169x46 @92,31; S 60x127 @30,81; W 169x46 @77,31 |
| `prop.nmc_work_skiff_hauled` | w 1.88, l 4.8, h 1.90 | on keel blocks and four jack stands | N 74x127 @37,86; E 169x67 @92,43; S 74x127 @37,94; W 169x67 @77,43 |

Dories are 4.5 m (boats-and-navigation §1.1); the skiffs 4.2 to 4.8 m. The two dories use the dory rig's own offsets table
(`doryIsoRig.js`) and the town dory its own pine tar, oak and tar.

### The bluff

The south shore's red sandstone face, in the px cliff kit's Sandstone tones: rough AND vertical. Every face is a vertical plane;
the rock stands in horizontal beds, each split by vertical joints into blocks with ragged plans, each bed set forward or back of
the one under it, so the face reads as near-vertical rock broken by ledges and open joints. Folder `.../StreetAndShore/Bluff/`.

| Id | Size (m) | Foot point | Sprite (w x h @ pivot) |
|----|----------|------------|------------------------|
| `structure.nmc_bluff_rock_a` | w 4.0, d 0.9, h 3.3 (+0.1 turf) | the toe of the face, middle of its width | 135x103 @68,102 |
| `structure.nmc_bluff_rock_b` | w 2.6, d 0.9, h 3.3 (+0.1 turf), overhangs 0.3 at the top | as A | 92x106 @46,102 |
| `structure.nmc_bluff_rock_c` | w 1.8, d 1.3, h 3.3 (+0.1 turf), a buttress | as A (2 px under the picture: the toe is set back) | 66x109 @33,111 |
| `structure.nmc_bluff_rock_d` | w 1.8, d 1.2, h 1.2, a fallen block | as A (3 px under the picture) | 67x48 @34,51 |
| `structure.nmc_bluff_rock_e` | w 3.2, d 0.9, h 1.6, a low step | as A | 110x61 @55,59 |
| `structure.nmc_bluff_stair_face` | w 2.6, run 5.88, drop 3.87 | the lookout deck's own origin: place it at the deck's At and Z | 92x208 @46,1 |

The stair face is the rock under the lookout deck's stair (`NmcShoreEstates.bluffDeck`, its record dims: d 2, stairs
`[{side S, at 0, w 1.2, zFoot -3.75}]`, z 0.12): a spur of the face stepping down under the flight in five ledges, so the stair
stands on rock all the way to the beach. In the deck's frame: the lip at the deck's south edge (n -1), the foot 3.75 m down and
5.88 m south of the lip (anchors `deck`, `lip`, `foot` in its row).

### The Falls' water

`structure.nmc_the_falls_water` is the existing row (`Assets/_Project/Data/SetPieces/SetPiece_nmc_cascade.asset`); these frames
are its water. The rock is rendered as the key scenes bake (#1672) renders it: `NmcSetPieces.render('cascade', 0, record options)`
from `KeyScene_nmc_the_falls.asset`, 14:00, unlit, ringless; its crop is 220x244 with the pivot at 169,159.

- 8 frames, looping (frame 8 is frame 0), suggested 8 fps. Folder `.../StreetAndShore/Falls/`, `nmc_the_falls_water_f0.png` to
  `_f7.png`.
- Every frame is 362x244 with the pivot at 169,159: the same ground point (the cascade's origin) and the same height as the rock
  sprite. The rock sprite's top left falls at 0,0 in the frame; the frame runs 142 px further right, where the third foot's foam and
  the pool's lanes reach past the rock's box.
- The falling sheet over each of the three lips (streaks down the fall, a lit run sliding down each), the lip's white edge and the
  glassy tongue above it, the boil at each foot and the foam breaking up downstream, foam lanes drifting on the pool, and the rock
  the spray reaches one tone darker (the set pieces kit's own redstoneWet to redstone ratio; only the dry stone, round each foot and
  beside each curtain). Where the rock is nearer the camera than the water the frame is clear.
- Five flat water tones: `#f2f6f3`, `#d6e2e0`, `#b4c6c7`, `#91a9ae`, `#6d8b94`. Still water is left clear (the scene's own water).
- Night: no night version. The frames are day colours and take the scene's night lighting like every day sprite; the contact
  sheet's night rows only preview that by darkening them.

## Data rows

One `SetPieceDef` per piece (25 rows) in `Assets/_Project/Data/SetPieces/SetPiece_<name>.asset`, each with its identity fixture
in `Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/<guid>.json`. The rows are metadata only (the Phase A pattern of the H7
rows): `Frames: []` and `CellSize {0, 0}`, because a SetPieceDef's frames are its eight clockwise facings from the set piece
builder, and these pieces have four facings (vehicles, boats), one (the bluff) or animation frames (the Falls). Each row's
`GameplayJson` carries the piece's manifest entry: size, foot point, footprint, sort point, anchors, lights (none) and every
sprite with its facing, rig dir, SetPieceDef frame, size and pivot. The Falls have no new row: their frames belong to the
existing `structure.nmc_the_falls_water`.

The gameplay manifest for every piece is `.../StreetAndShore/StreetAndShore.bake.json`: footprints are plan metres
`[e0, e1, n0, n1]` with the piece facing south (turn them with the facing); the sort point is the foot point for vehicles,
boats and rocks, and the foot of the flight for the stair face.

## What already existed (not redrawn)

- The town dory, `boat.nmc_town_dory`: `Assets/_Project/Art/Boats/DoryIso.png` (8 facings, from the dory rig
  `docs/art/rigs/doryIsoRig.js`). Only its hauled-out picture is new here.
- Vehicles as 3D meshes for the road (not sprites): `Assets/_Project/Data/Vehicles/{HightopVan,Modern350,Modern2500,Modern3500,Dually3500}.asset`
  with their meshes, from the road fleet kits under `docs/art/rigs/road-fleet-kit/`. Parked street cars at the record facings
  are also drawn in the main street kit's open PR (#1674, `msCar`); nothing here depends on it.
- The cascade rock and its row: `structure.nmc_the_falls_water` (the set pieces kit; its sprite is baked by the key scenes bake, #1672).

## Look rules and checks

No outline, one pixel size (32 px to the metre), flat stepped tones, one view (40 degrees), alpha 0 or 255. The light pass
reads occlusion coarser than a pixel, so every light-pass picture takes `lib/look.cjs` inside each face (it never invents a
tone). `checks/check-kit.cjs` checks, on what the bake wrote:

1. the re-bake gives every committed file byte for byte;
2. every sprite meta is one sprite, whole-picture rect, PPU 32, point filter, no compression, no mips, pivot at the foot; every
   new folder has its meta;
3. alpha only 0 or 255; no keyline colour (`#1a1c22`, `#101d21`); no dark one-pixel ring round the silhouette;
4. no lone pixel, no 2 x 2 checker, no one-pixel stepped band inside a face (the water: in the whole picture);
5. each sprite's width is its footprint at that facing times 32 (-6 / +20 px for mirrors, oars, motors, turf);
6. the Falls: frame size, the rock box inside on the same ground point, the loop seamless, only the five tones or wet rock;
7. one row per piece, id shape and prefix, unique, identity fixture on the row's GUID;
8. "bucket", never "pail"; PNGs are LFS-tracked.

## Editor steps still owed

- Wire the rows' frames: these rows carry no `Frames` (see above); a builder that reads `StreetAndShore.bake.json` (four facings,
  one facing, or the Falls' 8 frames on `SetPiece_nmc_cascade.asset` as `IsAnimated`) is editor work.
- Place the pieces in the scenes (scene placement is not part of this kit).
- Look at the sprites in the editor once: import settings are in the metas, but no Unity run was made here.
