# Harbour Mouth 1: intake

For the game side. Everything lies in `docs/art/rigs/harbour-mouth-1/`. Nothing under `Assets/` was touched and no game test was run.

## Proposals to rule on

| What | From | To |
|---|---|---|
| The region | not there | `region.harbour_mouth`, origin (1330, 279), 1900 x 438 m |
| The city's place | not in the frame | origin (1020, 858) |
| The East Water | (1520, -160) | (1520, -200); the scripted opening from St Peters needs a look |

`seams.json` holds the rows for `docs/architecture/world-frame.md` and, as a fallback, doors and arrivals in the form of `docs/design/region-seam-audit.md`.

## The ground

| File | Size | Form |
|---|---|---|
| `HarbourMouthSeabed_HeightTex_plan.png` | 3800 x 876 | 16 bit grey, height = -13 + 25 x code / 65535, as at St Peters |
| `HarbourMouthSeabed_StillTex_plan.png` | 3800 x 876 | the same form; every code 0, there is no pond |
| `HarbourMouthSplatA.png` to `F.png` | 3800 x 876 | RGBA, one kind a channel, order of `TerrainSplatSurface.cs` |

Pixel (col, row) lies at x = -950 + (col + 0.5) / 2, y = 219 - (row + 0.5) / 2. Roads and the yard are not painted in the splats.
