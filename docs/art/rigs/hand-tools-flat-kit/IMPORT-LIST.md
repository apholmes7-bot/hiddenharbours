# Import list: hand tools laid flat

These are source sheets only. No scene, prefab, C# or Def is touched. The steps below are for the
local team in the Unity editor.

## 1. Copy the sheets

Copy `docs/art/rigs/hand-tools-flat-kit/sheets/*.png` into
`Assets/_Project/Art/Fishing/Iso/LaidTools/` (a new folder). Copy the sidecar `.json` files beside
them, or keep them here; they carry the same numbers as the table below.

## 2. Texture import settings (all seven)

These match `Fishing/Iso/Shovel_ground.png`:

| Setting | Value |
|---|---|
| Texture Type | Sprite (2D and UI) |
| Sprite Mode | Multiple |
| Pixels Per Unit | 32 |
| Mesh Type | Full Rect |
| Extrude Edges | 1 |
| Filter Mode | Point (no filter) |
| Compression | None |
| Generate Mip Maps | off |
| Wrap Mode | Clamp |
| Alpha Is Transparency | on |

## 3. Slice

Use Sprite Editor → Slice → Grid By Cell Size, with offset 0, padding 0 and pivot **Custom (0.5,
0.5)**. Name the sprites `<sheet>_d0` .. `<sheet>_d7`, left to right.

| Sheet | Cell | Cells | Pivot (Unity) | Shows item |
|---|---|---|---|---|
| `LaidTool_clam_shovel.png` | 48 × 40 | 8 | 0.5, 0.5 | `tool.shovel` |
| `LaidTool_rod_cane.png` | 64 × 48 | 8 | 0.5, 0.5 | `tool.rod` |
| `LaidTool_rod_coast.png` | 64 × 48 | 8 | 0.5, 0.5 | `tool.rod_coast` |
| `LaidTool_rod_deep.png` | 64 × 48 | 8 | 0.5, 0.5 | `tool.rod_deep` |
| `LaidTool_clam_bucket_empty.png` | 32 × 32 | 8 | 0.5, 0.5 | `gear.bucket` |
| `LaidTool_clam_bucket_clams.png` | 32 × 32 | 8 | 0.5, 0.5 | `gear.bucket` |
| `LaidTool_gas_can_20.png` | 32 × 32 | 8 | 0.5, 0.5 | `fuelstore.gas_jerry_s20` |

The pivot is the ground under the middle of the tool (for the bucket and the can, the middle of the
body). Place the sprite at the world point where the tool lies, and Y-sort it by the pivot like any
other prop.

## 4. Which cell to show

Cell `d` shows the working end pointing at compass bearing `45 × d` degrees, clockwise from north
(up the screen):

| Cell | d0 | d1 | d2 | d3 | d4 | d5 | d6 | d7 |
|---|---|---|---|---|---|---|---|---|
| Bearing | N 0 | NE 45 | E 90 | SE 135 | S 180 | SW 225 | W 270 | NW 315 |

The working end is:

- the shovel: the blade
- a rod: the tip
- the bucket: the mouth
- the can: the handles

The order runs clockwise, the same as the fleet turntable, the deck crate and the baked held-tool
sheets. (The shovel rig itself turns counter-clockwise, but its baker re-maps the rows to
clockwise.)

A tool dropped by a player facing `d` can use cell `d`, and the working end points the way they
faced. This holds as long as the character's facing index is clockwise from north too.

## 5. Optional hookup (not done here)

- A Def or a field naming the laid sheet per item, for example a `LaidSprite` on the tool and gear
  Defs, keyed by the ids in the sidecars (`laidtool.*`, append-only).
- Bucket state: `laidtool.clam_bucket_clams` when the bucket holds clams, otherwise
  `laidtool.clam_bucket_empty`.

Both are integration choices for the owning lane. These sheets do not need them to be imported.

## 6. Check after import

- At 1×, the shovel lying east-west is about 34 px long, and the fisher stands about 44 px tall
  (1.8 m foreshortened by the 40° view). Every sheet is 32 px per metre.
- With Point filter there should be no blur. Each tool's tones should be flat, with no outline.
