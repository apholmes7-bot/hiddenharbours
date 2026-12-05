# Nine Mile Creek: street and shore pieces

Parked vehicles, small boats (moored and hauled out) and the bluff's rock for Nine Mile Creek. Every piece is drawn as 3D
geometry in plan metres (e east, n north, z up) and rendered through the shared light pass at 32 px to the metre, 40 degrees,
three-quarter view. Node 18+, built-ins only. (The Falls' water frames this kit once drew are not needed now: the Falls stay
still pools.)

**The vehicles are reference only.** They are not game sprites: no sprite, meta, `SetPieceDef` row or identity fixture under
`Assets/`. The bake writes their pictures to `reference/vehicles/` and their numbers to `vehicles.data.json`, for whoever
builds the game's vehicles. The boats and the bluff are game pieces, as before.

```
node docs/art/rigs/nmc-street-and-shore-pieces-kit/bake.cjs                     # every sprite, meta, row, manifest, vehicle picture and the vehicle data
node docs/art/rigs/nmc-street-and-shore-pieces-kit/checks/check-kit.cjs         # re-bakes in memory and checks the look rules
node docs/art/rigs/nmc-street-and-shore-pieces-kit/review/contact-sheet.cjs     # review/contact-sheet.png
```

The bake is byte for byte: the same scripts always write the same files (GUIDs come from the asset path; a meta that already
exists keeps its GUID).

## Files

| File | What it is |
|------|------------|
| `parts.js` | The ramps every piece uses (all named `ss...`, added to `NmcStores.RAMP` at run time) and the builders the stores kit lacks: a lying cylinder, a waterline clip, a ragged rock slab |
| `vehicles.js` | Five vehicle bodies, each in any paint (`o.paint`): kinds `ssPickupCrew`, `ssPickupWork`, `ssVan`, `ssSedan`, `ssCrossover`; each body's sizes, wheels, style and era |
| `vehicles.data.json` | Written by the bake: one entry per vehicle body (sizes, wheelbase, wheel, style, era, both paints in hex, the pictures, a parked spot) |
| `reference/vehicles/*.png` | Written by the bake: the 40 vehicle pictures (five bodies, two paints, four facings); LFS, no metas |
| `boats.js` | One open-boat hull builder from an offsets table; kinds `ssBuffDory`, `ssPunt`, `ssAluSkiff`, `ssWorkSkiff`; `o.state` `moored` or `hauled` |
| `bluff.js` | The bluff's red sandstone as fractured columns and blocks: `ssBluffRock` (`o.k` A to E) and `ssBluffStairFace` |
| `bake.cjs` | The bake |
| `lib/host.cjs` | Loads the four delivered files unmodified into one vm context, then this kit's files; the PNG writer and reader |
| `lib/look.cjs` | The look pass: mode filter, narrow pieces and minor tones flattened, blob and lone-pixel removal, checker and stepped-band removal inside one face; then no one-pixel line or speck anywhere |
| `lib/meta.cjs` | The Unity metas (sprite, folder, text, asset) |
| `checks/check-kit.cjs` | The checks (below) |
| `checks/boats-and-bluff.pin.json` | sha256 of every boat and bluff file as they were before the vehicles moved, so the checks hold them unchanged |
| `review/contact-sheet.cjs` | The contact sheet |
| `sources.json` | sha256 of every script, of the four delivered files as loaded, and of every picture's pixels and bytes |

The four delivered files (`nmc-set-pieces-kit/lib/weatherSky.js`, `nmc-set-pieces-kit/lib/coastalPass.js`,
`nmc-set-pieces-kit/nmcSetPieces.js`, `plaza-stores/nmcStores.js`) are loaded as they are and never edited.

## Facings

A facing is the compass point the nose, bow or show face points to. The kit's rig dir turns counterclockwise from north
(0 N, 2 W, 4 S, 6 E); SetPieceDef's frame (boats and bluff) is clockwise, frame = (8 - rigDir) % 8.

| Facing | Rig dir | SetPieceDef frame | The camera sees |
|--------|---------|-------------------|-----------------|
| N | 0 | 0 | the back (tailgate, transom) |
| E | 6 | 2 | the right side, nose to the right |
| S | 4 | 4 | the front (nose, bow) |
| W | 2 | 6 | the left side, nose to the left |

Vehicles and boats come in all four facings. The bluff pieces face south only (their show face is the sea).

## The pieces

Size in metres (w across, l or d front to back, h high). Sprite size in pixels and the pivot (the foot point) in pixels from
the picture's top left. Every sprite is 32 px to the metre, pivot in its meta (alignment 9).

### Vehicles: reference only (parked, doors shut, no driver, no lamp lit)

Pictures in `docs/art/rigs/nmc-street-and-shore-pieces-kit/reference/vehicles/`, files `<name>_<n|e|s|w>.png`, pivot (the
ground under the middle of the body, the plan centre of the four tyres) in pixels from the picture's top left. Windows dark by
tone (no lit pane, so no `_glow` picture). Every number below is in `vehicles.data.json`, which the bake writes from the numbers
`vehicles.js` draws with. Metres; height is overall (the rack or rails included), the roof given where it differs. Paint hex is
the fourth of the ramp's six steps (dark to light), the colour the model is painted; the data has all six, and the pictures carry
the light pass on top (a sunlit roof reads about two steps lighter). The era says what each drawing reads as: the game's period
is not ruled.

| Body | Length | Width | Height | Wheelbase | Wheel dia. | Style | Era (reads as) | Paints (body hex) | Parked spot (scene, row, x, y, z, facing) |
|------|-------:|------:|-------:|----------:|-----------:|-------|----------------|-------------------|--------------------|
| crew pickup | 5.30 | 2.00 | 1.90 | 3.46 | 0.78 | full-size pickup, crew cab (four doors), short box | late 1990s to 2000s: square cab, flat hood, chrome bumpers | red `#8b3230`, silver `#939a9e`; trim `#969b9e`, glass `#41535b` | north creek, `vehicle.nmc_waterfront_7_truck`, (2.8, 207.1) z 5.27, facing S |
| work pickup | 5.30 | 2.00 | 1.94 (roof 1.88) | 3.40 | 0.78 | full-size pickup, regular cab (two doors), long box, headache rack, cross toolbox | late 1990s to 2000s: square cab, flat hood, chrome bumpers | white `#c1c6c4`, green `#33573f`; trim `#969b9e`, glass `#41535b` | south shore, `vehicle.nmc_south_shore_6_truck`, (-289, -100.3) z 6, facing S |
| cargo van | 5.20 | 2.00 | 2.20 | 3.30 | 0.74 | full-size cargo van, high roof, glass only in the front doors and the rear doors | 2010s: short sloped hood, tall square box | white `#c1c6c4`, blue `#38638b`; trim `#43494e`, glass `#41535b` | main street, `vehicle.nmc_bakery_van`, (-195.6, 256.95) z 6, facing S |
| sedan | 4.60 | 1.80 | 1.44 | 2.82 | 0.64 | mid-size four door sedan, three-box | 2000s: raked windscreen, short deck, body-colour roof | tan `#9e8c6d`, teal `#3b6f70`; trim `#43494e`, glass `#41535b` | main street, `vehicle.nmc_lot_car_s0`, (-266.62, 259.25) z 6, facing S |
| crossover | 4.60 | 1.84 | 1.70 (roof 1.64) | 2.74 | 0.72 | compact five door crossover, roof rails | 2010s: short hood, tall glasshouse, roof rails | copper `#8d4f2e`, silver `#939a9e`; trim `#43494e`, glass `#41535b` | main street, `vehicle.nmc_lot_car_s3`, (-258.37, 259.25) z 6, facing S |

| Pictures | Facing w x h @ pivot (px) |
|----------|---------------------------|
| `nmc_parked_pickup_crew_{red,silver}_<facing>.png` | N 70x122 @35,78; E 168x84 @84,64; S 70x125 @35,81; W 168x84 @84,64 |
| `nmc_parked_pickup_work_{white,green}_<facing>.png` | N 70x122 @35,78; E 168x88 @84,68; S 70x125 @35,81; W 168x88 @84,68 |
| `nmc_parked_van_{white,blue}_<facing>.png` | N 70x121 @35,77; E 166x94 @83,74; S 70x151 @35,107; W 166x94 @83,74 |
| `nmc_parked_sedan_{tan,teal}_<facing>.png` | N 64x109 @32,67; E 148x68 @74,50; S 64x112 @32,70; W 148x68 @74,50 |
| `nmc_parked_crossover_{copper,silver}_<facing>.png` | N 66x108 @33,69; E 148x74 @74,56; S 66x119 @33,80; W 148x74 @74,56 |

Each parked spot is the key scene row on main that already parks this kind of vehicle there (another kit's vehicle stands in it
today: `VehicleIso`, `VanIso` or the main street kit's `msCar`); the open scene drafts leave these rows as they are. At is ground
metres (x east, y north), z metres above datum, facing the row's `Dir` (all five face S, the kit's dir 4). The checks read each
row back from its key scene, so a spot that moves there fails them until the data follows.

The two pickups: a crew cab with a short box, and a regular cab with a long box, a headache rack and a cross toolbox. The van is
a cargo van; the two cars are a four door sedan and a five door crossover.

Every facing shows the roof and the near side or end, as the 40 degree camera sees it. In the side facings (E, W) the body comes
down over the wheels: the wheel arch is shallower than the tyre (its crown at 1.3 tyre radii), so each tyre shows only its lower
part (at most 64% of its height; the checks hold it under 80%), never a full round wheel under a flat side. The bumpers stand 2 cm
past the body's end and wrap 14 cm round each corner, so a side view shows each as a small block at the foot of the end, not a
pale line; grille, lamps and plates sit flush and show only in the end views.

### Small boats

Moored: the foot point is the middle of the hull on the waterline (the water surface, z 0); every outside surface under the
waterline is left out of the picture (the game's water covers that line), the inside of the boat stays. Hauled out: the foot
point is the ground under the middle of the hull (z 0). Folder `.../StreetAndShore/Boats/`, files `<name>_<n|e|s|w>.png`.

| Id | Size (m) | How it lies | Sprites (facing w x h @ pivot) |
|----|----------|-------------|--------------------------------|
| `prop.nmc_buff_dory_moored` | w 1.54, l 4.5, h 0.73 over the water | a Banks dory, buff with a green bottom and an oak rail, oars aboard | N 50x111 @25,65; E 146x34 @73,24; S 50x105 @25,61; W 146x34 @73,24 |
| `prop.nmc_buff_dory_hauled` | w 1.54, l 4.5, h 0.99 | upright on two skids | N 50x113 @25,72; E 146x43 @73,30; S 50x105 @25,67; W 146x43 @73,30 |
| `prop.nmc_plank_skiff_moored` | w 1.5, l 4.2, h 0.85 over the water | a flat-bottomed plank skiff, grey, oars aboard | N 48x108 @24,65; E 136x37 @68,24; S 48x92 @24,54; W 136x37 @68,24 |
| `prop.nmc_plank_skiff_hauled` | w 1.5, l 4.2, h 1.27 | upside down on two trestles (red bottom up) | N 64x92 @32,66; E 136x65 @68,44; S 64x111 @32,74; W 136x65 @68,44 |
| `prop.nmc_alu_skiff_moored` | w 1.68, l 4.3, h 1.32 over the water | an aluminium skiff, small outboard | N 54x116 @27,67; E 149x41 @80,28; S 54x110 @27,70; W 149x41 @69,28 |
| `prop.nmc_alu_skiff_hauled` | w 1.84, l 5.35 with the tongue, h 2.06 | on its trailer, motor tilted up | N 62x114 @31,85; E 181x65 @80,46; S 62x143 @31,88; W 181x65 @101,46 |
| `prop.nmc_work_skiff_moored` | w 1.88, l 4.8, h 1.38 over the water | a fibreglass work skiff, tiller outboard | N 60x127 @30,73; E 169x46 @92,31; S 60x127 @30,81; W 169x46 @77,31 |
| `prop.nmc_work_skiff_hauled` | w 1.88, l 4.8, h 1.90 | on keel blocks and four jack stands | N 74x127 @37,86; E 169x68 @92,44; S 74x127 @37,94; W 169x68 @77,44 |

Dories are 4.5 m (boats-and-navigation §1.1); the skiffs 4.2 to 4.8 m. The dory uses the dory rig's own offsets table
(`doryIsoRig.js`). Every facing shows the inside of the boat (the deck) and the near side or end; the keel-up plank skiff shows
its bottom and near side. Parts that would come out one pixel wide are drawn wide enough to stay two pixels or more from the
camera (`W2` in `boats.js`): the rail cap 11 cm, the keel shoe 14 cm, the stem 10 cm, oars and legs 7 cm. No foam is drawn round
a moored hull: the scene's own water meets it.

The keel-up town dory this kit first drew is dropped in favour of #1666's keel-up dory: no picture, meta, row or identity
fixture for it here.

### The bluff

The south shore's red face as natural fractured sandstone, in the shore rock sheets' sandstone tones
(`Assets/_Project/Art/Sprites/Shore/RockPx/tex/*_sandstone.png`): rough AND vertical, never coursed like a wall. Every rock face
is a vertical plane.
- **Columns:** the face stands in upright columns of varied width (0.3 to 1.3 m). Vertical cracks part them: some shut, some open (7 cm or more, two pixels)
  to the dark rock behind, some open to the sky at the top.
- **Blocks:** each column parts at a few wavy bedding planes, by its own choice, so the ledges are irregular and break off. A
  block may split again by a short vertical joint, so the joints run one, two or all the beds.
- **Fractured faces:** each block's face is broken to a prow (two or three planes, one lit and one in shadow), and its top is
  tipped, so no ledge or top edge runs level.
- **Silhouette:** the top edge is jagged and notched. Columns end at their own heights, some carry a narrower tooth, and the end
  columns stand lower, so the sides step down.
- **Turf:** a thin mat on each column top, each overhanging by its own amount (some not at all). Its edge is a light turf tone,
  so turf and rock part by tone alone, with no dark line between.

| Id | Size (m) | Foot point | Sprite (w x h @ pivot) |
|----|----------|------------|------------------------|
| `structure.nmc_bluff_rock_a` | w 4.0, d 0.9, h 3.3 (+0.1 turf) | the toe of the face, middle of its width | 133x114 @66,106 |
| `structure.nmc_bluff_rock_b` | w 2.6, d 0.9, h 3.3 (+0.1 turf), overhangs 0.3 at the top | as A | 87x114 @43,109 |
| `structure.nmc_bluff_rock_c` | w 1.8, d 1.3, h 3.3 (+0.1 turf), a buttress (its shoulders set back 0.45 and 0.4 lower) | as A | 59x116 @28,110 |
| `structure.nmc_bluff_rock_d` | w 1.8, d 1.2, h 1.2, a fallen block (a few big fractured pieces and a chip in front) | as A | 58x58 @29,50 |
| `structure.nmc_bluff_rock_e` | w 3.2, d 0.9, h 1.6, a low step | as A | 105x71 @53,64 |
| `structure.nmc_bluff_stair_face` | w 2.6, run 5.88, drop 3.87 | the lookout deck's own origin: place it at the deck's At and Z (2 px above the picture) | 87x215 @44,-2 |

The stair face is the rock under the lookout deck's stair (`NmcShoreEstates.bluffDeck`, its record dims: d 2, stairs
`[{side S, at 0, w 1.2, zFoot -3.75}]`, z 0.12). It is a spur of the face stepping down under the flight in five fractured
ledges, each kept under the stringers, so the stair stands on rock all the way to the beach. In the deck's frame the lip is at
the deck's south edge (n -1), and the foot is 3.75 m down and 5.88 m south of the lip (anchors `deck`, `lip`, `foot` in its row).

## Data rows

One `SetPieceDef` per boat and bluff piece (14 rows) in `Assets/_Project/Data/SetPieces/SetPiece_<name>.asset`, each with its
identity fixture in `Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/<guid>.json`. The vehicles have none (reference only).
The rows are metadata only (the Phase A pattern of the H7 rows): `Frames: []` and `CellSize {0, 0}`, because a SetPieceDef's
frames are its eight clockwise facings from the set piece builder, and these pieces have four facings (boats) or one (the
bluff). Each row's
`GameplayJson` carries the piece's manifest entry: size, foot point, footprint, sort point, anchors, lights (none) and every
sprite with its facing, rig dir, SetPieceDef frame, size and pivot.

The gameplay manifest for the boats and the bluff is `.../StreetAndShore/StreetAndShore.bake.json`: footprints are plan metres
`[e0, e1, n0, n1]` with the piece facing south (turn them with the facing); the sort point is the foot point for boats and
rocks, and the foot of the flight for the stair face.

## What already existed (not redrawn)

- The town dory, `boat.nmc_town_dory`: `Assets/_Project/Art/Boats/DoryIso.png` (8 facings, from the dory rig
  `docs/art/rigs/doryIsoRig.js`). Its keel-up picture comes from #1666 (keel-up dory and stow clips), not from this kit.
- Vehicles as 3D meshes for the road (not sprites): `Assets/_Project/Data/Vehicles/{HightopVan,Modern350,Modern2500,Modern3500,Dually3500}.asset`
  with their meshes, from the road fleet kits under `docs/art/rigs/road-fleet-kit/`. Parked street cars at the record facings
  are also drawn in the main street kit's open PR (#1674, `msCar`); nothing here depends on it.
- The cascade rock and its row: `structure.nmc_the_falls_water` (the set pieces kit; its sprite is baked by the key scenes bake, #1672).
  The Falls stay still pools for now, so this kit draws no water frames for them.

## Look rules and checks

No outline, one pixel size (32 px to the metre), flat stepped tones, one view (40 degrees), alpha 0 or 255. The owner's settled
look rules of 12-05 apply: no dots of any kind (texture only as flat shapes two pixels or larger), no dark outline, vehicles and
boats seen from the side still show the roof or deck and the near side with the wheels partly hidden. The light pass reads
occlusion coarser than a pixel, so every picture takes `lib/look.cjs`: inside each face a mode filter, narrow pieces of a face (a
rail, a tailgate's top) in one tone, minor tones merged (vehicles and boats: a tone under 40% of a piece of a face, the soft
occlusion along a body's foot), blobs, lone pixels, checkers and stepped bands; then no one-pixel line or speck anywhere (a pixel
of a one-pixel line takes a neighbour's colour across it). It never invents a tone. `checks/check-kit.cjs` checks, on what the
bake wrote (the pixel and noise rules on the vehicle pictures too):

1. the re-bake gives every committed file byte for byte;
2. every sprite meta is one sprite, whole-picture rect, PPU 32, point filter, no compression, no mips, pivot at the foot; every
   new folder has its meta;
3. alpha only 0 or 255; no keyline colour (`#1a1c22`, `#101d21`); no dark outline (under 5% of any picture's edge pixels darker
   than the pixel inside them);
4. no lone pixel, no 2 x 2 checker, no one-pixel stepped band inside a face; no one-pixel line or speck anywhere, inside the
   silhouette or along it, and no one-pixel limb;
5. each picture's width is its footprint at that facing times 32 (-6 / +20 px for mirrors, oars, motors, turf);
6. in every side facing the body hides the top of each wheel (a tyre shows at most 80% of its height);
7. one row per piece, id shape and prefix, unique, identity fixture on the row's GUID;
8. "bucket", never "pail"; PNGs are LFS-tracked, and `git check-attr filter` gives `lfs` for every vehicle picture;
9. no vehicle picture, meta, row or fixture anywhere under `Assets/`; every vehicle body has a full entry in
   `vehicles.data.json` (sizes, wheelbase, wheel, style, era, two paints in hex, four pictures each, a parked spot), its numbers
   `vehicles.js`'s, each parked spot's row read back from its key scene with the same At, Z and Dir (or marked proposed);
10. the boats and the bluff unchanged: every boat and bluff sprite, meta, row and fixture, and their entries in the manifest, match
   `checks/boats-and-bluff.pin.json`.

## Editor steps still owed

- Wire the rows' frames: these rows carry no `Frames` (see above); a builder that reads `StreetAndShore.bake.json` (four facings
  or one facing) is editor work.
- Place the boats and the bluff in the scenes (scene placement is not part of this kit). The vehicles are not placed from here:
  they are a reference for the game's own vehicles.
- Look at the sprites in the editor once: import settings are in the metas, but no Unity run was made here.
