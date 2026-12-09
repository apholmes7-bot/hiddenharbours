# Nine Mile Creek: the missing buildings and three fix-ups

The buildings the main street and plaza records name but nothing drew, and new pictures for three campground pieces whose
first pictures broke the look rules. Every picture is drawn at 32 px a metre from the fixed 40 degree camera, in flat stepped
tones, with no keyline, and re-bakes byte for byte from this folder.

## Run

```
node docs/art/rigs/nmc-missing-buildings-kit/bake.cjs                    # write every picture, meta, sidecar, data row (about 30 s)
node docs/art/rigs/nmc-missing-buildings-kit/bake.cjs --check            # write nothing; exit 1 if any file would change
node docs/art/rigs/nmc-missing-buildings-kit/checks/check-kit.cjs        # the look rules and contracts, the re-bake included
node docs/art/rigs/nmc-missing-buildings-kit/review/contact-sheet.cjs    # review/contact-sheet.png
```

Node 18 or later, built-ins only. No Unity needed.

## The pieces

Sizes are the picture's, at 32 px a metre (metres = pixels / 32). The pivot is the foot point: the record row's `At` on the
ground. Each piece's gameplay sidecar (`gameplay/<key>.gameplay.json`) gives its size in metres, footprint blocks, sort line,
lights, doors, words and panes, in metres from the pivot (+x east, +y north, as the row shows it).

| Piece | Record id | Picture | Metres | Pivot (px) | Foot point |
|---|---|---|---|---|---|
| Restaurant and bar (main street) | `structure.nmc_restaurant_bar` | 448 x 688 | 14.00 x 21.50 | 224, 685 | the row's At on Water Street; the front wall 3.25 m north of it |
| Cannery loft block (plaza) | `structure.nmc_plaza_cannery` | 994 x 738 | 31.06 x 23.06 | 497, 735 | the row's At; the front 1.85 m north |
| Walk-up (plaza) | `structure.nmc_plaza_walkup` | 832 x 598 | 26.00 x 18.69 | 367, 595 | the row's At; the front 1.54 m north |
| Coastal terrace (plaza) | `structure.nmc_plaza_terrace` | 910 x 573 | 28.44 x 17.91 | 455, 570 | the row's At; the front 1.54 m north |
| Comfort station, loop A (replacement) | `structure.nmc_camp_comfort_a` | 274 x 224 | 8.56 x 7.00 | 137, 135 | the building's centre on the ground |
| Tennis court (replacement) | `structure.nmc_camp_tennis` | 567 x 737 | 17.72 x 23.03 | 265, 405 | the court's centre on the ground |
| Teal bantam trailer (replacement) | `camper.nmc_camp_a6` | 185 x 122 | 5.78 x 3.81 | 75, 75 | the body's centre on the ground |
| Bare clipper trailer (replacement) | `camper.nmc_camp_a10` | 281 x 139 | 8.78 x 4.34 | 120, 81 | the body's centre on the ground |
| Cream clipper trailer (replacement) | `camper.nmc_camp_a24` | 281 x 127 | 8.78 x 3.97 | 161, 105 | the body's centre on the ground |

Night follows the owner's rule: a `_glow` picture (same size and pivot) holds window glass only, the lit panes in three flat
warm steps (two where a pane is too small), transparent elsewhere; show it over the day picture from dusk. No lamp head, lens or
light pool is painted in any picture, and no sign is lit. The tennis court has no glass and the bare clipper trailer's lit panes are all under its
awning in this facing, so those two have no `_glow`. Every lamp (goosenecks, wall lanterns, the court's floodlights, the
trailers' porch lights) is recorded in the sidecar's `lights`: its id (`lamp_n`), its fixture, its kind of light and that
kind's colour as `hex`, position in metres from the pivot, height, its pixel on the picture, its reach, and for a floodlight the
point it throws to. The data rows carry the same lamps as anchors `lamp_n`, so the game lights each one.

Each building's era (round 7 of 12-05) is judged from its own age and look and recorded in its sidecar as `era` (with `eraWhy`);
its signs and lamps follow it (round 6's kinds). A rustic building keeps painted boards and warm lamps; a mid one may have one
modest lit sign and sodium or fluorescent lamps; neon, backlit boxes, LED and metal halide belong to contemporary ones.

| Piece | Era | Lamps | Kind | Hex |
|---|---|---|---|---|
| Restaurant and bar | rustic (a converted Second Empire manor) | two wall lanterns at the door; two goosenecks over THE TIDE TABLE and two over BAR | incandescent | `#ffc774`, `#ffd9a0` |
| Cannery lofts | rustic (the old works in reclaimed brick, its name painted) | two bronze portal lanterns, two goosenecks over CANNERY | incandescent | `#ffc774`, `#ffd9a0` |
| Walk-up | mid (a 1960s to 1970s buff brick walk-up) | three wall lanterns (the door, the stair) | fluorescent (compact fluorescents) | `#e2f5df` |
| Coastal terrace | contemporary (a new block in standing seam, cedar and glass) | a wall lantern at each of the four doors | LED | `#f3f1ea` |
| Comfort station | mid (a mid-century park washroom) | a wall lantern over each door | fluorescent (compact fluorescents) | `#e2f5df` |
| Tennis court | contemporary (a modern court) | four floodlights | metal halide (sports floods) | `#e4edff` |
| The three trailers | mid (vintage aluminium trailers) | a porch light at the door | incandescent (the trailers' own 12 V porch lamps) | `#ffcf86` |

No piece carries string or patio lights, so there is no string to record.

Lit signs: none. Round 5 made the restaurant's BAR a neon sign; round 7 ruled the restaurant rustic, so BAR is a painted board
again under its two goosenecks, exactly as in round 4. The kit can still bake a lit sign: `sign(..., { neon })` in the rig gives
a `_sign` picture (the day picture's size and pivot, the tubes alone in full colour, flat) and a sidecar `litSigns` entry with
an anchor `sign_n` on the data row; no piece uses it now, and every sidecar's `litSigns` is empty.

Signs: letters are one art pixel per pixel, in faces drawn at their own size (`lib/fonts.cjs`: NmcStores' 5 x 7 for the door
plates, 7 x 11 for THE TIDE TABLE and BAR, 11 x 19 for CANNERY), never a smaller face grown. The restaurant's name, THE TIDE
TABLE (decided 12-05), is painted on its name board in BAR's style under its two goosenecks; the board keeps its corners in the
sidecar's `words` (metres and pixels) and on the data row as the words anchor `words.nmc_restaurant_bar`. CANNERY is painted on
a raised name panel on the parapet, with two goosenecks over it (recorded like every lamp). Every word is painted; none is lit.

Trailers (round 8 of 12-05): the three trailers stay sprites (campers are not on the reference-only list), and each sidecar's
`trailer` block carries them as towable data. It records:
- body and overall length, width, height, hitch height and tongue, axles and wheel diameter (the rig's own numbers);
- body style and model era;
- paint as hex (body, aluminium stripe, window frames, awning, chassis, tyres);
- where it stands: its row in `Assets/_Project/Data/KeyScenes/KeyScene_nmc_campground.asset`, with its pitch, position, height and
  facing;
- `moves`: none of the three is Ginny's camper (hers is on her back lot in St Peters), so each is `towable_later`.

| Trailer | Body / overall (m) | Width x height (m) | Hitch (m) | Axles, wheel (m) | Body paint | Stands (campground row) | Moves |
|---|---|---|---|---|---|---|---|
| a6, teal bantam | 4.34 / 5.52 | 1.98 x 2.68 | 0.42 high, tongue 1.18 | 1, 0.68 | `#367d78` | (-1.38, -36), hitch east, door south | towable_later |
| a10, bare clipper | 7.16 / 8.52 | 2.20 x 3.00 | 0.42 high, tongue 1.36 | 1, 0.68 | `#848e94` | (8.25, -80.98), hitch east, door south | towable_later |
| a24, cream clipper | 7.16 / 8.52 | 2.20 x 3.00 | 0.42 high, tongue 1.36 | 1, 0.68 | `#d9be80` | (-19.02, -36.38), hitch west, door north | towable_later |

The five replacements keep the size, pivot and id of the pictures they replace (open PR #1673's `NmcCamp_comfortStation_d4_4f53cda1.png`,
`NmcCamp_tennisCourt_d4_4f53cda1.png`, `NmcCamp_CamperIso_d6_6bc915c2.png`, `NmcCamp_CamperIso_d6_2843d0ac.png`,
`NmcCamp_CamperIso_d2_0d892f39.png`) and take their place: the bake writes them into the campground's folder under those names,
keeping each picture's .meta, GUID and sprite ids, so the campground scene's references hold. `campground/bake.cjs` reads them
there (its `drawnElsewhere` list) instead of drawing its own, and takes the tennis court's four floodlights from this kit's sidecar,
so the lights stand where the drawn heads are. Run this bake before the campground's.

## How it is drawn

- `nmcMissingBuildings.js` builds each piece as plan-metre geometry on NmcStores' builder (`plaza-stores/nmcStores.js`), lit by
  the shared light pass (`nmc-set-pieces-kit/lib/coastalPass.js`). The four kit files load unmodified (`lib/host.cjs`); no texture of
  the light pass is used, so nothing aliases into stipple.
- `lib/look.cjs` is the look pass on each render: flatten (the light pass's coarse occlusion speckle, inside a face only), an
  in-face opening (each tone keeps only shapes a 7 px disc fits in, so the light pass's ragged blotches and streaks on walls and
  roofs become flat shapes with clean edges), one tone per trim and roofing face, one tone per ring of a trailer's lofted skin,
  courses and seams laid on whole pixels by face tag (clapboard, brick, cedar, battens, standing seams, slate), sign words in the
  faces of `lib/fonts.cjs`, the warm-glass rule on every lit pane (a warm centre, a middle step and a darker warm edge against
  frame and bars, the steps widening with the pane; curtains, blinds and cafe curtains as flat darker warm shapes), the tennis
  fence's chain-link as a flat pale tint over the court rendered without it, and a last despeckle that leaves no island of three
  pixels or fewer on any face (sign letters and the thin parts it keeps, such as lamp lenses, fence and stairs, aside).
- `lib/render.cjs` renders a piece by day (`WeatherSky.at({ time: 14, cloud: 0.1, wind: 0.3 })`) and by night
  (`WeatherSky.at({ time: 22.5, cloud: 0.05 })`, lights off and on), runs the look pass and fits the canvas.
- `pieces.cjs` lists the pieces, their record rows, options, canvases and courses.

## Data rows

`bake.cjs` writes a `SetPieceDef` (`Assets/_Project/Data/SetPieces/SetPiece_nmc_<key>.asset`) and its identity fixture
(`Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/<guid>.json`) for the six `structure.*` pieces: one frame, rig dir 4 (the
only facing the records use), the sprite referenced by its meta's GUID and internal id, colliders from the footprint blocks, door
and lamp anchors, the restaurant's name board as a words anchor, the lamp rule, and the sidecar as `GameplayJson`. The record types the restaurant and the plaza blocks as buildings
(`BuildingDef`, a rig preset with no asset class), so their art rows are set pieces. The three trailers' ids are `camper.*`, which
`SetPieceDef`'s identity policy does not take and no vehicle Def holds, so they get no data row; their sidecars and the manifest
carry everything a row would.

## Files written

- `Assets/_Project/Art/Sprites/NineMileCreek/MissingBuildings/NmcMissing_<key>.png`, `..._glow.png`, `..._sign.png` (a lit sign; none at present), their metas, the folder meta,
  and `NmcMissingBuildings.sprites.json` (every picture, its folder, size, pivot and pixels' sha256)
- for the five replacements: `Assets/_Project/Art/Sprites/NineMileCreek/Campground/<the replaced name>.png` and its `_glow.png`
  (the comfort station, a6 and a24; the court and a10 show no lit glass), their metas kept
- `gameplay/<key>.gameplay.json`, `sources.json` (the sha256 of every script loaded and every picture's pixels)
- the six set piece rows and fixtures above; `review/contact-sheet.png`
