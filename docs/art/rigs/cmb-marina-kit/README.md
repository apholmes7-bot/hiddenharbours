# The marina kit: Cumberland's marina, Group A, baked

The pictures for the marina's two key scenes, `keyscene.cmb_marina` (112 rows) and `keyscene.cmb_marina_ashore`
(30 rows), drawn in node from the two records (`Assets/_Project/Data/KeyScenes/KeyScene_cmb_marina.asset`,
`KeyScene_cmb_marina_ashore.asset`). There is no editor and no browser here, and no new pipeline. The water side is
the wharf rig pass 2 and the marina kit, re-baked at Cumberland's sizes, the same scripts Nine Mile Creek's water side
came from. The shore side is the Nine Mile Creek shore bake (`nmc-shore-kit/bake.cjs`), with new builders on the
plaza-stores rasteriser for the pieces no kit draws.

## The second pass

Every building here now wears the shared finish ([`cmb-finish/`](../cmb-finish/README.md)): roofs of single shingles and sheets, walls
that have aged, windows with something behind them, rooms that light differently at night. Where the text below says a roof is one flat
tone in courses, or a wall is freshly painted, this section is the newer word. No footprint, door, ground point or facing moved.

- **The office and chandlery**: shelves of goods in its windows, buoys under the eave, a barrel of oars, an aerial, a mended roof.
- **The boat shed**: its two doors run back, a hull on props in the light of them; skylights, ventilators, rusted sheets.
- **The washroom block** is plain, as it should be; the fuel locker has a tin roof.
- **The water side** keeps its shapes; its piles already carried their wet and weed lines, and the bulkhead's sea face now does too (`seaWall` in `bakeWater.cjs`). What a dock is used for (hoses, a dock box, a sail, the
  cleaning table) is the yard kit's (`cmb-yard-kit`).

## What is here

| Path | What |
|---|---|
| `bakeWater.cjs` | The water side. It defines each module on the wharf rig and marina kit at Cumberland's heights: the floats and fingers, the fixed pier, the bulkhead, the breakwater and jetty, the ramp, and the gangway in nine tide steps. It bakes them in 8 facings, cuts the fixtures out of a carrier float by their parts, and writes sheets, `_glow` sheets, multi-sprite metas, the manifest and `pins/water.tsv`. |
| `bake.cjs` | The shore side. It reads the two records and draws one sprite per distinct piece (piece, facing, options). It draws the sign rows onto their buildings as boards, then writes PNG, `_glow`, `.meta`, sidecar, manifest and pin tables. |
| `cmbMarinaPieces.js` | The new builders: the office and chandlery, the washroom block, the boat shed, the fuel locker, the two pumps, the dock cart, the NO WAKE sign, the travel lift, the flagpole, the cradle and the jack stands. Shared parts: the marine window (one pane, no cross frame), the glazed door, the board with its gooseneck pair, and letters snapped to the pixel grid. |
| `lib/meta.cjs` | Unity `.meta` writer: one sprite or a sheet of named sprites. On a re-bake it keeps the GUID and every sprite's ids. |
| `checks/check-kit.cjs` | Draws the shore side again, reads the water sheets back, and holds both against what is committed. |
| `contact-sheet.cjs` | Writes the review sheets under `review/`. |
| `gameplay/*.gameplay.json` | One sidecar per shore sprite: foot, colliders, sort, walk, layer, stations, lights. Each board has its corners and words (or what it waits for). Each building has its door and glowing windows. |
| `pins/*.tsv` | Both bakes' pins as plain tables, read by `CumberlandMarinaBakeTests`. |
| `review/` | Contact sheets, 1x and 4x, day and night, on mid-grey and mid-green, beside Nine Mile Creek's garden cape. |

The shore sprites land in `Assets/_Project/Art/Sprites/Cumberland/Marina/` with `cmbMarina.today.json`. The water sheets
land in `.../Cumberland/MarinaWater/` with `cmbMarinaWater.today.json`. The two manifests between them account for
every row of both records: each row's sprite or parts, its place, every file's size and sha256. They also say who
draws the rest.

## Bake, check, sheets

    node docs/art/rigs/cmb-marina-kit/bakeWater.cjs        (about two minutes)
    node docs/art/rigs/cmb-marina-kit/bake.cjs
    node docs/art/rigs/cmb-marina-kit/checks/check-kit.cjs
    node docs/art/rigs/cmb-marina-kit/contact-sheet.cjs

Give either bake a folder to bake into scratch: that writes no metas, sidecars or pins. A second bake over an unchanged
tree changes no byte and keeps every `.meta` GUID. If a record, a kit script or a shared rig library changes, bake
again; the check names what moved.

## Sizes, anchors and sort lines

Everything is at 32 px a metre, in the camera's 40 degree three-quarter view.

- **Shore sprites.** The pivot is the record's ground point, the plan origin on the ground. Sort by the row's
  `sortY` where the record gives one, else by its `y`. Each sidecar's `foot` and `colliders` are the walk-blocking
  outline, in metres about that point.
- **Water parts.** The pivot is the module origin on the mean waterline (z 0). A float's deck stands 0.5 m above
  the tide; the fixed parts stand at their deck height (apron +3.4, breakwater crest +3.6, jetty +3.3). A fixture's
  pivot is the deck point it stands on. Each part's walk polygon is in the manifest.
- **The gangway.** Its pivot is the hinge at the apron's edge (+3.4). Step 0 is high water (a drop of 0.7 m) and
  step 8 is low water (5.1 m), over the 4.4 m range.

Sizes and pivots for every sprite and frame are in the two manifests and `pins/`.

## Look rules the bakes hold

- No keyline. The rasteriser's outline is off; a shore sprite's silhouette edge is the fill one step darker
  (`EDGE_STEP`, the Nine Mile Creek rule).
- One texel size: 32 px a metre, point filter, no mipmaps, uncompressed, no half-transparent pixel.
- Flat stepped tones from the rig ramps.
- **Flat stepped tones** (main's flat-tone pass, #1713, after the owner's ruling of 2026-12-05): the shore bake asks the shared
  lighting pass to light each frame flat (`fr.flatLight`), as main's buildings do. A shadow is a solid shape with a stepped edge, sky
  light is even across a face, and dots, checker fields and specks join their surround. The signs keep the plain light
  (`keepSigns`): every board, its trim and border, and every letter are copied back from the same frame lit without the cleanup,
  which would otherwise take a letter's one-pixel strokes for specks where a shadow crosses it. The resort's, course's, shore's
  and houses' bakes draw through this one, so they light the same way. The water side is flat by the wharf rig's own default.
- The shore bake asks the lighting pass for its sun's shadow map at 64 texels a metre (`SUN_RES`, the owner's word of
  2026-12-05). The pass's default (24) is coarser than the pixel and left rows of short dashes along the office's eave and on
  long roofs. The shared pass is not changed. The water side's shadow map is fixed at 24 inside the shared wharf rig, so it
  keeps the default until the shared lighting fix.
- No scattered single pixel. A dot (an opaque pixel none of whose eight neighbours has its colour) takes its neighbours'
  colour in both bakes (`lib/despeckle.cjs`). The dots come from the shared lighting pass (its sky-occlusion bands flicker on a
  face) and from texture lines finer than a pixel; fixing them there would re-bake every Nine Mile Creek sheet, so it is a job of
  its own.
- The night picture (`_glow`) carries the window and door glass only, warm in three flat steps: the lower third one tone down,
  the glint one up. Lamps, bulbs, displays and the boards under their goosenecks are not painted into it. The game lights
  each lamp from the sidecar's lights (and the water manifest's).
- Marine windows are one pane, with no cross frame; glazed doors are one pane a leaf.
- Signs sit on the building: a board with two gooseneck lamps over it, the bulb showing below each shade.
  - The game lights the goosenecks after dark; each is a light in the sidecar.
  - Letters are the 5 x 7 font at one art pixel a pixel, never grown, snapped so each stroke is one pixel.
  - Boards carry plain working words (FUEL, OFFICE, CHANDLERY, WASHROOMS / SHOWERS, BOAT SHED, NO WAKE).
  - The marina's name board carries the name the owner gave on 2026-12-05, CUMBERLAND COVE / MARINA, on two lines: one
    line is 131 px, wider than the gable. Two lines need the board a little taller than the gable shows between its
    rakes, so it stands proud on the gable's fascia, 0.42 m out, in front of the rakes. Its sidecar still gives its corners.
- Every light in a sidecar says `castsShadows: true`, with a pixel anchor, a height and a reach.
- Every light names its kind and that kind's colour (`lampKind`, `colour`), from `lib/lampKinds.cjs`, after the owner's
  rulings of 2026-12-05. The marina's fittings are new, so every lamp here is an LED, cool white (`#f2f5ff`). The
  boards are painted, lit from outside by their goosenecks, so none has a glow picture of its own.
- The water side's lit fixtures name their lamp in the water manifest (`lamp`: which part is the lamp, `lampKind`, `colour`):
  the pedestal's light dome, the dock light's lens, the lamp post's lantern and the lamp on the gate post. All LED, lit by the game.
- Every building, and every piece with a lamp or a board, records its era in its sidecar (`era`), after the owner's round 7: signs
  and lamps follow the building's age and look. The marina is new, so every piece here is `contemporary`, and so is each lit water
  fixture. The era table and its rule (rustic: painted boards and warm lamps; contemporary: LED, metal halide, neon or backlit boxes)
  are in `lib/lampKinds.cjs`, which stops a bake whose lamps do not fit their piece's era.

## What these bakes do not do

- They place nothing. Both records stay unplaced, and no scene file is touched.
- The bar float, its bar and its stage wait for the owner's answer to Q9. The water manifest lists them under
  `notBakedHere`.
- Rows the records reuse from existing art (the yard's hulls on the hard, benches, picnic tables, the nav mark) are
  listed under the shore manifest's `notBakedHere` with what they reuse. The travel lift and the flagpole were reused
  pictures; both had speckle, so they are drawn new here (the owner's word of 2026-12-05). So are rows
  later groups draw.
- No interiors: exteriors only. The office's sidecar repeats the record's room list.
- No boats, no characters, no lighting code.
