# Island yards: import list

Source art for small things in the island's yards:
- a henhouse with a wire run and four hens;
- a fuel shed with a hand pump and cans;
- a kitchen garden bed, 4 m by 3 m, in four stages for potatoes, carrots and cabbage.

Everything here is drawn by one script and can be re-drawn exactly:

```bash
node docs/art/rigs/island-yard-kit/bake.cjs
```

- The script needs Node 18 or later and nothing else. A second run writes the same bytes.
- It draws through the same rasteriser, camera and light as main's shore pieces (`docs/art/rigs/nmc-shore-kit`). It loads that kit's scripts read only and changes none of them.

**Not checked in Unity.** There was no Unity editor, GPU or C# toolchain where this was made, so nothing has been imported, sliced, sorted or placed, and no game test was run. The sizes, pivots and sort lines below come from the script, not from the editor.

## 1. The look

| Rule | How it is met |
|---|---|
| One three-quarter view | One facing, dir 4: the camera looks north at 40 degrees and a box shows its top and its south side. It is the same camera as the shore pieces. Hens turn under the fixed camera (8 headings); the camera never turns. |
| 32 pixels per metre, real sizes | PPU 32. See the sizes in section 5. |
| Flat stepped tones, no dither, no dots | Tones come from 6-step ramps. The frame is lit in the light pass's flat mode (`fr.flatLight`, as the St Peters set pieces), so a shadow is a solid shape. After the light, the script folds small specks into the tones round them. It then breaks any 2-by-2 checker and folds any pixel left with no neighbour of its own colour (`bake.cjs`, `finish`). |
| No dark outline | There is no keyline. A silhouette pixel is one tone darker (`EDGE_STEP 0.86`), and only where the form is 5 pixels thick or more, so a wire, a leg or a picket keeps its tone. Neither retired outline colour (`#1a1c22`, `#101d21`) is used. |
| No painted light | Nothing glows. There is no night sprite and no lamp. |

**Pixel scan of the 18 sheets** (`IslandYard_*.png` and `Hen_*.png`):
- no pixel without a neighbour of its own colour;
- no 2-by-2 checker;
- no one-pixel hole;
- no part-transparent pixel;
- no old outline colour.

**4x crop checked** for every piece in `contact_4x_*.png`, `contact_2x_garden.png` and `compare_4x_hen_gull.png`.

**Beside main** (`compare_1x.png`): the shed, the coop and the garden at 1x next to main's `NmcShore_gardenShed`, `NmcShore_raisedBeds_1`, `NmcShore_woodpile` and `NmcShore_gardenBed_1`. `compare_4x_hen_gull.png` puts two hens beside the gull's standing frame.

## 2. Files

| File | What it is | Import as |
|---|---|---|
| `IslandYard_henHouse.png` | the coop on legs | single sprite |
| `IslandYard_henRunBack.png` | the run's north side and both ends | single sprite |
| `IslandYard_henRunFront.png` | the run's south side and its gate, shut | single sprite |
| `IslandYard_fuelShed.png` | the open-front fuel shed and what is in it | single sprite |
| `IslandYard_garden_bare.png` | the bed dug and raked, any crop | single sprite |
| `IslandYard_garden_<crop>_<stage>.png` | crop `potato`, `carrot`, `cabbage`; stage `seedlings`, `grown`, `ready` (9 files) | single sprite |
| `Hen_red.png`, `Hen_white.png`, `Hen_black.png`, `Hen_buff.png` | one sheet per hen | multiple, grid 32 by 32 |
| `gameplay/<Sprite>.gameplay.json` | each piece's sidecar: size, pivot, bounds, colliders, sort line, stations | text, beside the sprite |
| `gameplay/Hen.contract.json` | the hen sheets' cell, pivot, order, clips and sprite names | text, beside the sheets |
| `islandYards.json` | the manifest: script hashes, every PNG's size, pivot and sha256 | not imported |
| `contact_*.png`, `compare_*.png`, `preview_yard_2x.png` | review sheets | **never imported** |

**Suggested folders:**
- the pieces: `Assets/_Project/Art/Sprites/StPeters/Yards/`;
- the hen sheets and `Hen.contract.json`: `Assets/_Project/Art/Sprites/Creatures/`, beside the gull.

The `IslandYard_` prefix keeps these apart from the existing `Yard_` sprites.

## 3. Import settings

All sheets use the asset manifest's settings: Pixels Per Unit **32**, Filter **Point**, Compression **None**, no mipmaps, sRGB on, Alpha Is Transparency on.

| Sprite | Size (px) | Pivot (px from top left) | Pivot (Unity, from bottom left) | Sort line (m north of pivot) | SortPivotYOffset (units) |
|---|---|---|---|---|---|
| IslandYard_henHouse | 59 x 74 | 34, 48 | 0.576271, 0.351351 | -0.45 (its south wall) | -0.289 |
| IslandYard_henRunBack | 108 x 85 | 54, 59 | 0.5, 0.305882 | +1.15 (its north side) | 0.739 |
| IslandYard_henRunFront | 108 x 36 | 54, 9 | 0.5, 0.75 | -1.2 (its south side) | -0.771 |
| IslandYard_fuelShed | 78 x 84 | 39, 66 | 0.5, 0.214286 | -0.7 (its open front) | -0.45 |
| IslandYard_garden_* (all 10) | 130 x 75 | 65, 43 | 0.5, 0.426667 | -1.5 (its south edge) | -0.964 |
| Hen_* (each cell) | 32 x 32 | 16, 24 | 0.5, 0.25 | the pivot (her feet) | 0 |

Each pivot is the ground point under the piece's centre, so the sprites can be placed by the plan positions in the sidecars:
- the coop's pivot is the middle of its main body, not counting the nest box;
- both run sprites share the run's centre as their pivot.

The garden's ten sprites are one size with one pivot, so a sprite swap changes the picture without moving it.

**Hen sheets:** 8 rows by 10 columns of 32 by 32 cells. Slice by grid with the custom pivot (0.5, 0.25) and name each cell `hen_<anim>_<frame>_d<row>`.
- **Rows:** row r is heading r. Row 0 is north (walking away from the camera), and each row turns 45 degrees clockwise: 2 is east, 4 is south, 6 is west. This is the gull sheet's convention.
- **Columns:** stand 0 to 1, then peck 0 to 3, then walk 0 to 3.

| Clip | Frames | Per frame | Loops | Walk speed |
|---|---|---|---|---|
| stand | 2 | 480 ms | yes | 0 |
| peck | 4 | 110 ms | no (play once, return to stand) | 0 |
| walk | 4 | 140 ms | yes | 0.42 m/s |

These timings are suggestions, kept in `Hen.contract.json`.

## 4. Placing them

**The henhouse and run** (one unit, three sprites):
- Place `IslandYard_henRunBack` and `IslandYard_henRunFront` at the same point.
- Place `IslandYard_henHouse` at (-0.95, +0.75) metres from that point. That is the run's north-west corner: the coop's west end is on the run's west line, its north wall is on the run's north line, and the nest box sticks out through the west fence so the eggs are taken from outside the run.
- **Sorting:** the back sorts on its north line, so a hen anywhere inside draws over it. The front sorts on its south line, so a hen inside draws behind its wire. The coop sorts on its own south wall.
- **Colliders:** the run's sides, the gate (marked `gate: true`, blocking while shut) and the coop's footprint keep hens in and walkers out.
- **The ramp** from the pop hole is for hens only and has no collider.
- **Stations:**
  - `eggs` (collect), at the nest box lid, worked from the west;
  - `popHole` (roost), where hens go in at dusk;
  - `cleanOut` (clean), the coop's door, worked from inside the run;
  - `gate` (open), on the run's south side.

**Four hens:** one sheet each (red, white, black, buff).

**The fuel shed:**
- Its footprint, 2.2 m by 1.4 m, is solid. It is worked from the open south front.
- **Stations:** `pump` (fill), at the spout over the drip tray; `cans` (take), at the red cans.
- **Fuel colours** follow the fuel brief: gas is red (the drum with the pump and two cans), diesel is yellow (the second drum and one can).

**The kitchen garden** (`plot.ginny_kitchen` and other 4 by 3 plots):
- The bed is solid and is worked from its two long sides (stations `tendSouth`, `tendNorth`). Each 1 m cell of a 4 by 3 plot is within 1.5 m of one of them.
- The crop ids match the CropDefs: `crop.potato` → `potato`, `crop.carrot` → `carrot`, `crop.cabbage` → `cabbage`.
- Which picture each `FarmStage` shows:

| FarmStage | Sprite |
|---|---|
| Fallow (0) | `IslandYard_garden_bare` |
| Tilled (1) | `IslandYard_garden_bare` |
| Planted (2) | `IslandYard_garden_bare` |
| Sprouting (3) | `IslandYard_garden_<crop>_seedlings` |
| Growing (4) | `IslandYard_garden_<crop>_grown` |
| Ready (5) | `IslandYard_garden_<crop>_ready` |
| Stubble (6) | `IslandYard_garden_bare` |

## 5. Real sizes

| Piece | Size |
|---|---|
| Coop | body 1.3 m by 0.9 m; floor 0.45 m up on four legs; walls 1.2 m at the front and 1.4 m at the back; tin roof falling south with a 0.1 m overhang. The nest box is 0.33 m out from the west end and 0.6 m wide. The pop hole is 0.26 m by 0.3 m; the ramp is 0.8 m long. |
| Run | 3.2 m by 2.4 m, 1.25 m high. Posts are 0.09 m. A 0.2 m kick board, wire every 0.2 m, three wires across. The gate is 0.8 m wide. |
| Hen | about 0.45 m from beak to tail and 0.46 m to the top of her tail; legs 0.15 m. About 15 px long side on. |
| Fuel shed | 2.2 m by 1.4 m on a 0.12 m concrete pad; 2.25 m at the front, 1.95 m at the back. |
| Drums | 205 litres: 0.58 m across, 0.88 m tall. |
| Hand pump | rotary, 0.16 m across, on a 0.2 m tube. |
| Jerry cans | 20 litres: 0.34 m by 0.17 m by 0.47 m. |
| Garden | 4 m by 3 m inside a 0.05 m board edge, 0.18 m high. Potatoes: 4 ridges 0.7 m apart, a plant every 0.35 m. Carrots: 9 rows 0.4 m apart. Cabbage: 5 rows 0.6 m apart, a plant every 0.6 m. |

## 6. Choices I made (no one was asked; each is my own recommendation)

1. **The run is two sprites and the coop a third.** This lets a hen inside sort between the back and front wire, and lets the coop stand alone where there is no run.
2. **The coop stands in the run's north-west corner, with its nest box out through the west fence.** Eggs are collected from outside the run, as on a real island coop.
3. **Eight headings, as the gull.** Clips: stand (2 frames), peck (4) and walk (4). "A few frames each" was read as 2 to 4.
4. **Four different plumages, one per hen:** a red, a white, a black and a buff, so the four can be told apart. No barred or speckled hens, because a barred or speckled pattern would be dots at this size.
5. **No eye on the hens.** At 32 px per metre an eye is one pixel, which is a dot. The comb (3 by 2 px) is drawn a little larger than life so the head reads.
6. **The pump is on the gas drum.** St Peters sells gas, and the dory's outboard burns it. The diesel drum stands beside it without a pump, so both fuels and the colour split show.
7. **The shed's roof is high at the front.** If it were high at the back, the roof would hide the pump at this camera.
8. **Carrot rows run north to south; potato and cabbage rows run east to west.** With east-to-west carrot rows, the leaves of each row hide the orange crowns of the row behind. North-to-south rows let the crowns show in the `ready` stage.
9. **Ready crops:**
   - potato tops dying back yellow;
   - carrots fuller and darker at the base, with orange crowns at the soil;
   - cabbages hearted, with pale heads.
10. **One bare picture for Fallow, Tilled, Planted and Stubble.** The brief asked for four stages, and rough ground and stubble were not asked for. They can be drawn later from the same script.
11. **The garden bed is solid,** like main's `gardenBed`, so a walker is never drawn wrongly in the middle of tall plants.
12. **Flat light and the 5-pixel edge step** follow the St Peters set pieces and the later edge-step ruling.

## 7. Weak spots

- **The run's side fences are seen edge-on** at this camera, so each reads as a thin upright line. This is true of every side fence drawn square to the grid.
- **A hen behind the front wire** is partly hidden by it, as through real wire.
- **Hens facing straight north or south** are narrow (about 8 px), because that is a hen’s real width.
- **The pump's crank is small** (2 px).
- **The soil between carrot rows is dark,** because it is in the rows' shade.
- **The ready potatoes are busy,** with yellow and green mixed.
- **No ground shadow** is drawn under any piece, the same as the shore pieces.

## 8. Not done

- **Not imported, sliced, sorted or tested in Unity:** there was no editor here.
- **Not placed in a scene or prefab.** No `.meta` files are written; Unity makes them on import.
- **No SetPieceDef, CropDef or FarmPlotDef was added or changed.** The sidecars name what a Def would need.
- **No night version.** Nothing in these pieces glows.
