# Hand tools, laid flat

The clam shovel, the three fishing rods, the clam bucket (empty, and with clams) and the 20 L gas
can, each lying on a deck or the ground at the eight compass bearings. They are drawn at the same
scale as the player: 32 px = 1 m, on the same three-quarter turntable (elevation 40°). The pivot is
the middle of each tool.

| Sheet (`sheets/`) | Id | Shows item | Cell | Pivot (px from top-left) | True size, m (length × width × height) |
|---|---|---|---|---|---|
| `LaidTool_clam_shovel.png` | `laidtool.clam_shovel` | `tool.shovel` | 48 × 40 | 24, 20 | 1.054 × 0.176 × 0.044 |
| `LaidTool_rod_cane.png` | `laidtool.rod_cane` | `tool.rod` | 64 × 48 | 32, 24 | 1.121 × 0.072 × 0.072 |
| `LaidTool_rod_coast.png` | `laidtool.rod_coast` | `tool.rod_coast` | 64 × 48 | 32, 24 | 1.421 × 0.144 × 0.096 |
| `LaidTool_rod_deep.png` | `laidtool.rod_deep` | `tool.rod_deep` | 64 × 48 | 32, 24 | 1.721 × 0.148 × 0.104 |
| `LaidTool_clam_bucket_empty.png` | `laidtool.clam_bucket_empty` | `gear.bucket` | 32 × 32 | 16, 16 | 0.28 × 0.30 × 0.30 |
| `LaidTool_clam_bucket_clams.png` | `laidtool.clam_bucket_clams` | `gear.bucket` | 32 × 32 | 16, 16 | 0.28 × 0.30 × 0.30 |
| `LaidTool_gas_can_20.png` | `laidtool.gas_can_20` | `fuelstore.gas_jerry_s20` | 32 × 32 | 16, 16 | 0.470 × 0.348 × 0.168 |

Each sheet is one row of eight cells. Left to right, dir 0..7 is the compass bearing 0, 45, 90, 135,
180, 225, 270, 315 of the tool's working end, clockwise from north (up the screen):

- the shovel: the blade
- a rod: the tip
- the bucket: the mouth
- the can: the handles

Each sheet has a sidecar `sheets/<name>.json` holding the id, the item it shows, the cell, the pivot
(in pixels and as a Unity normalised pivot), the facing order and the true size. Import steps are in
[`IMPORT-LIST.md`](IMPORT-LIST.md).

## The pivot is the middle

The pivot is the ground (z = 0, the deck sole or the beach) under the middle of the tool. It sits at
the exact centre of every cell, so it is (0.5, 0.5) in Unity.

- **Shovel and rods.** The middle is half way between the two ends: the D-grip and the blade tip,
  or the butt cap and the rod tip.
- **Bucket and can.** The middle is the middle of the body. The bail, the spilled clams, the handles
  and the spout are left out, so the empty bucket and the bucket with clams share one pivot, and
  swapping one for the other does not jump.

## How each tool lies

- **Clam shovel.** It lies blade face up, on its shaft and D-grip. The worn steel edge is the last
  4 cm of the blade.
- **Rods.** Each rod lies on its side, its reel rolled flat onto the ground beside the seat. The
  blank sags to the deck at the tip. The cane has no reel.
- **Clam bucket.** It lies on its side. The taper tilts its axis up toward the mouth, so the lowest
  line of the wall lies on the ground. Tipped over, the bail swings up and rests against the wall:
  a hoop round the body at the ears, with the wooden grip lying across the top.
  - *With clams:* five clams heap in the mouth and four have rolled out onto the deck.
  - *Why not fallen forward:* laid forward past the mouth, the wire hugs the rim and reads as an
    outline of the mouth.
- **Gas can.** It lies on one broad face, with the three handles and the spout at the leading end.
  It is drawn full: the wall with fuel behind, as the standing can looks at fill 1.

The bucket and the can are already drawn standing up (`Bucket_pail_*.png`,
`jerry_s20_gas.png`). These sheets add them lying down.

## Sizes and colours come from the held tools

Nothing is invented. Each tool is measured and coloured from the rig that draws it in the hand or
standing up, so a dropped tool is the tool the player was holding:

| Tool | Source rig | What is taken |
|---|---|---|
| clam shovel | `shovelIsoRig.js` | `SPEC` (0.375 m above the grip, 0.665 m below), the shaft, D-grip, collar and blade, the WOOD, GRAPH and STEEL ramps |
| rods | `rodIsoRig.js` | `TIERS` (0.95, 1.25, 1.55 m), the butt cap, grip, reel seat and reel, the blank's tones along its length, the deepwater's teal wraps |
| clam bucket | `bucketRig.js` | tier 1 steel pail: rB 0.115, rT 0.150, h 0.28, bail 0.13, wood grip |
| gas can | `fuel-storage-kit/fuelRig.js` | `geoJerry` at s20: 0.348 × 0.168 × 0.470 m; the gas grade's `code` and `deep` ramps |
| clams | `catch-pass-2-kit/Art/shellfishRig2.js` | the soft-shell clam ramp |

## Look

The tools follow the flat-tone rules: flat stepped tones, no dots, no dark outlines, one
three-quarter view, no painted light, real sizes.

- **One tone per face.** Each face takes one tone from the fixed upper-left key, rounded to the
  nearest ramp step at the facing being drawn, so the ordered dither never fires.
- **Thin parts are drawn as lines.** Faces cannot hold the rod blank, the shovel shaft or the bail
  wire, so these are drawn as unbroken lines, one tone per stretch:
  - 2 px: the shaft, the grip roller and the inner part of the blank
  - 1 px: the outer blank and the bail
- **Nothing added on top.** There is:
  - no outline
  - no rim ring (the held tools' flat look adds one; these do not)
  - no depth-edge darkening
  - no painted highlight
  - no painted shadow
- **Clean-up pass.** A last pass removes dots and checkers:
  - a pixel unlike all eight of its neighbours takes the tone around it;
  - a 2×2 checker takes the tone most of its neighbours share.

  `node tools/flat-tones/dots.cjs docs/art/rigs/hand-tools-flat-kit/sheets/*.png` reports `iso8 0
  chk 0` on every sheet.

**Contact sheets** (`contact/`) show the sheets beside the standing fisher (`Fisher_idle`, facing the
camera) for scale. The backdrops are for review only and are not shipped: the deck uses the cape
islander's sole tones, and the ground is dry flat sand.

| File | What it shows |
|---|---|
| `laid_tools_1x.png` | true size, on the deck and on the ground |
| `laid_tools_deck_4x.png`, `laid_tools_ground_4x.png` | the same sheets at 4×, on the deck and on the ground |
| `laid_tools_pivots_4x.png` | the 4× deck sheet with each cell framed in blue and its pivot marked with a magenta cross |

## Rebuild

```bash
node docs/art/rigs/hand-tools-flat-kit/bake.cjs
```

```bash
node docs/art/rigs/hand-tools-flat-kit/bake.cjs --check
```

The first command writes the sheets, sidecars and contact sheets. The second writes nothing and
exits 1 if a committed sheet or sidecar differs from what the rig draws. Nothing is random, so the
same rig always gives the same bytes. The contact sheets need `Fisher_idle.png` pulled from Git LFS;
without it they are drawn without the fisher.

The rig is `handToolsFlatRig.js` (global `HandToolsFlat`, on `deck-loop-kit/Art/isoSolid.js`). It is
a new rig and edits no existing one.
