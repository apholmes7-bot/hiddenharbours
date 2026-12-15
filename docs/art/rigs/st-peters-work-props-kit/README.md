# St Peters Island · Junior’s barrel and Uncle Ned’s letter

Two transparent RGBA sprites, one fixed ¾ view each, drawn by the rig below.

![Daylight and dusk comparisons of the open seawater barrel, the existing bait barrel and the existing mailbox with and without Ned’s letter](review/comparison-4x.png)

## Import and anchors

The [pixel rig](stPetersWorkProps.js) draws on the Yard and Lane grid at **32 px/m, elevation 40°**. One metre projects to 32 px east, 20.57 px north or 24.51 px up. The sidecars use continuous cell corners from the top left, right and down positive. The Unity column measures from the bottom left per ADR 0026.

| Transparent PNG | Placement sidecar | Cell | Pivot in px | Normalized Unity pivot |
|---|---|---|---|---|
| [seawaterBarrel.png](sprites/seawaterBarrel.png) | [seawaterBarrel.gameplay.json](gameplay/seawaterBarrel.gameplay.json) | 26 × 35 | (13, 28) | (0.5, 0.2) |
| [nedsLetter.png](sprites/nedsLetter.png) | [nedsLetter.gameplay.json](gameplay/nedsLetter.gameplay.json) | 10 × 8 | (3, 4) | (0.3, 0.5) |

Use a single full-image rect in Sprite mode Multiple, custom pivot, 32 PPU, Point, compression None and mipmaps off. **Use white tint and unit scale.** The old squares carry blue at (0.9, 0.9) and brown at (0.6, 0.8). Inheriting either transform or tint changes the art. The PNGs contain no ground, cast shadow, lettering, marker or glow.

### Junior’s seawater barrel

Place the ground pivot at the dry working spot and sort at that point. The mouth spans 0.75 m, the widest staves span 0.8125 m and the barrel stands 0.82 m high. Its rim centre is (13, 8) and the water centre is (13, 10) in the cell. A shaded inner wall shows the water sitting below the lip. Two iron hoops, pale stave ends and a seven-pixel reflection distinguish it from the narrower bait barrel.

Keep `WetBucketSpot`, `WetBucketPoint`, `fixture.st_peters.wet_bucket`, the 4 m reach and the seawater action intact. The study records the existing point at (−59, 0) and Junior’s station relative to it. No new world coordinate or collider is prescribed here.

### Uncle Ned’s letter

Use the existing **east-facing black YardLane box** (`proppiece.yard_mailbox_east_black`). Its sprite is `Assets/_Project/Art/Sprites/Yard/YardAndLane/YardLane_mailboxEastBlack.png`, 16 × 39 px, with the post foot at (8, 38). The letter is a separate overlay. Its seven-row paper shape steps down a pixel across the fold, giving an eight-row transparent cell.

- Align the letter pivot to **(16, 14)** in the box cell. Its top left lands at **(13, 10)**. Sixteen opaque paper pixels overlap the box and the rest project past the door.
- Equivalently, use **(+0.25, +0.75)** in Unity XY relative to the post foot, or 8 px right and 24 px up. This offset is already projected. Keep the letter in front within the post’s ground sort, with no second ground shadow.
- Keep `NedsLetter` wired to `npc.ned_letter`. Reading still sets `read_logbook`, the first flag of `quest.the_letter`. The bare-box panel demonstrates removal of the art layer only. Neither preview dictates when it is visible, changes the red flag, or adds a gameplay state.

**In the game.** The two pictures are imported as `Assets/_Project/Art/Sprites/StPeters/WorkProps/seawaterBarrel.png` and `nedsLetter.png` (spriteMode 2, one full rect, 32 PPU, the pivots above, Point, no compression, no mipmaps). `StPetersBuilder` and the St Peters layer refresh step `flats-head` place them: the barrel is `WetBucketSpot`'s own sprite, and the letter is a child of `NedsLetter`'s east-facing black box at (+0.25, +0.75), drawn one order in front of the box and only while `read_logbook` is unset.

## Review and checks

| Light | Native | Enlarged by nearest neighbour |
|---|---|---|
| Daylight | [1×](review/daylight-1x.png) | [5×](review/daylight-5x.png) |
| Dusk | [1×](review/dusk-1x.png) | [5×](review/dusk-5x.png) |
| Both | | [4× comparison](review/comparison-4x.png) |
| Dusk at the low intensity key | | [5× visibility check](review/dusk-low-light-5x.png) |

I inspected the native and enlarged boards. The glint and V-fold survive the dusk tint. At the lowest intensity the wood and iron separate less clearly. The [offline previews](review/plates.cjs) use illustrative flats and lane backdrops, with the current mailbox, picket and landing bait-barrel frame 4 for context. Daylight and dusk apply the project’s `DayNightProfile.asset` sky keys 4 and 6 in linear light at fixed exposure. The darker check also applies the 0.18 intensity key. These are lighting studies. Actual visibility under scene lighting, weather, occlusion and sorting remains unverified.

From this folder with Node.js (tested on 24.19.0, built-ins only) run

```powershell
node bake.cjs
node checks/check.cjs
node checks/check.cjs ../../../..
```

The [baker](bake.cjs) writes only the two sprites, two generated sidecars and review boards in this folder. The [checks](checks/check.cjs) passed, including repeatable bytes, rig SHA-256, embedded-script parity, binary alpha, connected silhouettes, no isolated same-tone pixels, retired keyline colours or checkerboards, anchor math and integer enlargement. Only the 70 paper pixels change between the two mailbox panels in all three light settings. The optional last call also verified the current project reference images, mailbox pivot, NPC and first quest flag read-only.

The source exports `StPetersWorkProps` and CommonJS with `render(key, 4)`, `anchors(key)` and `gameplay(key)`. The sidecars describe art placement for handoff. They require no runtime code. The two small utilities in `lib/` come from `docs/art/rigs/yard-and-lane-kit/lib/` in the same checkout. The existing PNGs in `review/refs/` are comparison inputs only. The two new images in `sprites/` are drawn entirely by the rig.
