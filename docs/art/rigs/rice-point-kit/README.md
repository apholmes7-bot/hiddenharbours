# The Rice Point kit: group A, the wharf and the harbour works, baked

The pictures for the Rice Point key-scene rows drawn by this kit's first library, `RptHarbour`
(group A in `docs/design/rpt-key-scenes/`): the bollards and wire reels, the gear store, the ice
house and its chute, the harbour office, the net loft and the weigh shed. They are drawn in node from
the key scene records themselves (`Assets/_Project/Data/KeyScenes/KeyScene_rpt_*.asset`), through the
same builder and rasteriser as the Nine Mile Creek buildings (`plaza-stores/nmcStores.js` on
`nmc-set-pieces-kit/lib/coastalPass.js`), the same way `nmc-shore-kit/` bakes its two scenes. No
editor and no browser.

## What is here

| Path | What |
|---|---|
| `rptHarbour.js` | The eight pieces, drawn in the wharf's own frame and turned onto the region grid by the row's `rpt.rotDeg`. Ramps, textures, the marine window, the plank door, the word board and its gooseneck lamps. Sizes, feet, anchors and sign words in `KINDS`. |
| `bake.cjs` | Reads the seven Rice Point records, draws one sprite per distinct piece (piece, turn, options), writes PNG, night overlay, `.meta`, sidecar, manifest and pin tables. |
| `lib/host.cjs` | The node host for the rig scripts, and a PNG writer and reader. Records are read with `nmc-shore-kit/lib/keyScene.cjs`. |
| `checks/check-kit.cjs` | Draws everything again and holds it against what is committed, and against the look rules. |
| `contact-sheet.cjs` | Writes the review sheets under `review/`. |
| `gameplay/*.gameplay.json` | One sidecar per sprite: bounds, foot, colliders, sort (with the south boundary), walk, layer, mount, anchors, the door, the sign words, lights. |
| `pins/*.tsv` | The bake's pins as plain tables. |
| `review/` | Every piece at 1x four ways (day and night, on mid-green and mid-grey) beside a Nine Mile Creek house; each at 4x the same four ways; the two scenes laid out by day and by night. |

Sprites land in `Assets/_Project/Art/Sprites/RicePoint/Harbour/` with `rptHarbour.today.json`, the
manifest (every row, its sprite, its place, its sort offset, every file's size and sha256, and the rows
of the same scenes that other kits draw).

## Bake, check, sheets

    node docs/art/rigs/rice-point-kit/bake.cjs
    node docs/art/rigs/rice-point-kit/checks/check-kit.cjs
    node docs/art/rigs/rice-point-kit/contact-sheet.cjs

A second bake over an unchanged tree changes no byte and keeps every `.meta` GUID. If a record, a kit
script or a shared rig library changes, bake again; the check names what moved.

## The pieces

Sizes are in the wharf frame (along the wharf's u, across it along v, high). The walk outline and the
sort line are in region metres about the piece's ground point (the sprite's pivot): the pieces stand
square to the wharf, 27.9 degrees clockwise off the grid.

| sprite | rows | size m (along x across x high) | sprite px | pivot px | foot / anchor | walk outline (region metres about the pivot) | sort | night |
|---|---|---|---|---|---|---|---|---|
| RptHarbour_bollard | 7 | 0.4 x 0.4 x 0.7 | 18 x 28 | 9, 23 | ground point; wharf-frame foot [-0.2, 0.2, -0.2, 0.2] | (-0.27, -0.083) (0.083, -0.27) (0.27, 0.083) (-0.083, 0.27) | south edge -0.27 m (pivot offset -0.174) | no |
| RptHarbour_gearStore | 1 | 6 x 5 x 4.6 | 268 x 242 | 134, 165 | ground point; wharf-frame foot [-3, 3, -2.5, 2.5] | (-3.821, -0.806) (1.481, -3.613) (3.821, 0.806) (-1.481, 3.613) | south edge -3.613 m (pivot offset -2.322) | yes, 2 lamps |
| RptHarbour_iceHouse | 1 | 7 x 7 x 8.1 | 330 x 355 | 165, 255 | ground point; wharf-frame foot [-3.5, 3.5, -3.5, 3.5]; anchor chute at (3.093, -1.638, 4.5) | (-4.731, -1.455) (1.455, -4.731) (4.731, 1.455) (-1.455, 4.731) | south edge -4.731 m (pivot offset -3.041) | yes, 2 lamps |
| RptHarbour_iceChute | 1 | 5.3 x 0.6 x 2 | 160 x 107 | 7, 10 | hangs from the ice house anchor `chute`, 4.5 m up its face-side wall; pivot = the hinge | none (overhead) | with its host, just in front | no |
| RptHarbour_harbourOffice | 1 | 12 x 8 x 6.9 | 487 x 368 | 244, 235 | ground point; wharf-frame foot [-6, 6, -4, 4] | (-7.174, -0.727) (3.431, -6.343) (7.174, 0.727) (-3.431, 6.343) | south edge -6.343 m (pivot offset -4.077) | yes, 3 lamps |
| RptHarbour_netLoft | 1 | 8 x 14 x 8.5 | 464 x 513 | 232, 344 | ground point; wharf-frame foot [-4, 4, -7, 7] | (-6.811, -4.315) (0.26, -8.058) (6.811, 4.315) (-0.26, 8.058) | south edge -8.058 m (pivot offset -5.18) | yes, 2 lamps |
| RptHarbour_weighShed | 1 | 3.6 x 4.4 x 4.3 | 190 x 213 | 95, 153 | ground point; wharf-frame foot [-1.8, 1.8, -2.2, 2.2] | (-2.62, -1.102) (0.561, -2.787) (2.62, 1.102) (-0.561, 2.787) | south edge -2.787 m (pivot offset -1.791) | yes, 1 lamp |
| RptHarbour_wireReel | 2 | 1.4 x 1.1 x 1.4 | 54 x 61 | 27, 44 | ground point; wharf-frame foot [-0.62, 0.62, -0.55, 0.55] | (-0.805, -0.196) (0.291, -0.776) (0.805, 0.196) (-0.291, 0.776) | south edge -0.776 m (pivot offset -0.499) | no |

## Look rules the bake holds

- No keyline. A silhouette edge is the fill beside it one step darker (`EDGE_STEP`, only where the form
  is at least three pixels thick), as the Nine Mile Creek bakes. ADR 0031.
- One texel size: 32 px a metre, point filter, no compression, no half-transparent pixel, shown at
  scale 1. The fixed 40 degree camera, facing 4: the turn is in the drawing, not in the camera.
- Flat stepped tones from the kit's ramps, no dither (the check fails a dithered fill), no gradient.
- Windows are single panes with no cross frame. By night each pane shows three warm steps: the blind's
  shadow across its head, the room, the lamp-lit middle.
- Each building's words are painted on a board on its wall, under gooseneck lamps (two; one on the
  weigh shed). By night the board and its letters show as the lamps light them, and each lamp is in the
  sidecar's light list with `castsShadows: true`.
- Every building with windows has its night overlay, the same size and pivot as its day picture.

## What this bake does not do

- It places nothing. Every record stays `Placed: 0`, and no scene file is touched.
- The rows that name existing pieces (the cribs, ladders, lamp poles, the crane, deck clutter, the fuel
  bowser, the standpipe, gulls) and the trawler are other kits' pictures: the manifest lists them under
  `notBakedHere` with where each is.
- One sort line per sprite. These buildings are turned off the grid, so the southmost corner is right
  only at that corner; the sidecar gives the whole south boundary for a line sort.
- No interiors. None of these is a residence.

## Why some things are drawn the way they are

- The trim board under an east eave is left off: so close under the roof it printed a row of dark specks
  on the roof through the sun's shadow map.
- The ice chute is covered and held by a knee brace from below, not an open trough on a wire: the
  trough's floor and the wire's shadow both came out as ragged patches.
- The weigh shed's board says SCALE: WEIGH SCALE would not fit its 3.6 m face in letters big enough to
  read.
