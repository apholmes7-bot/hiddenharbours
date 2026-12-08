# Nine Mile Creek: main street and the plaza, baked

Sprites for `keyscene.nmc_main_street` and `keyscene.nmc_plaza`, drawn from the two scenes' own records
(`Assets/_Project/Data/KeyScenes/KeyScene_nmc_main_street.asset`, `KeyScene_nmc_plaza.asset`). This folder bakes
pictures and writes their gameplay facts. It writes no prefab, no Def and no scene, and it does not switch either
record on.

## Why this folder exists

The four delivered kits (`plaza-stores/nmcStores.js`, `north-creek/nmcCreekHouses.js`,
`south-shore/nmcShoreEstates.js`, `main-street/nmcMainStreet.js`) are unchanged and still pinned by
`NmcFourKitsIntakeTests`. Three of them refuse to load without `shore-lane/nmcShoreLane.js`, and the records name
three props files (`nmcStoresProps.js`, `nmcCreekProps.js`, `nmcShoreLaneProps.js`). None of those four files was
ever delivered, so before this folder neither scene could draw a single piece.

| File | What it is |
|---|---|
| `lib/shoreLaneLib.js` | The builders the delivered kits take from the Shore Lane kit (`wallX`, `roofQ`, `rail`, `hcyl`, `chairD`, `rtable`, `umbrella`, ...), by the same names and call shapes, and the ramps and textures their models name. Written here from how the kits call them. No other Shore Lane file is coming (ruled 12-05), so this is the source. The house parts (`sash`, `doorX`, ...) are not drawn and throw by name. |
| `lib/lookRules.js` | The look rules settled on 12-05, applied to the builders these scenes draw from, without editing a delivered file. Large sign letters are drawn at their size, one art pixel per pixel, in the box the grown 5 x 7 font filled. `flatTones()` replaces every texture that put single texels on a face with courses and patches two pixels or larger. |
| `nmcTownProps.js` | The 37 prop kinds the records name and no delivered file draws (the lot, the stores' walks, the yard, the square's and the flats' garden things), and goosenecks over the grocery's and the lumber store's signs. It also takes the two stores' grown letter boxes out and puts the same words back at the same place, drawn at their size. Each prop is registered as `tp_<piece>`. |
| `lib/keySceneRecord.cjs` | Reads a `KeySceneDef` asset into plain objects. |
| `lib/plan.cjs` | Turns the two records into bake variants. A variant is a kind, its options and its facing; rows that share all three share a sprite. It also sets `goose` on every shop bay, so every shop sign sits under two gooseneck lamps. |
| `lib/draw.cjs`, `lib/host.cjs`, `lib/meta.cjs` | Rendering (with the flat-tone pass and the night picture), the vm host and PNG codec, and the `.meta` writer (the one `nmc-buildings-bake` uses). |
| `lib/look.cjs` | Counts dots in a picture, for measuring by hand. |
| `bake.cjs` | Writes the sprites, their metas, the two scene manifests, the sidecars and `sources.json`. |
| `checks/check-kit.cjs` | Holds the bake to its sources. |
| `review/contact-sheet.cjs` | Writes the review sheets in `review/`. |

Run from the repository root (Node 18+, built-ins only, no browser):

```
node docs/art/rigs/nmc-main-street-plaza-kit/bake.cjs
node docs/art/rigs/nmc-main-street-plaza-kit/checks/check-kit.cjs
node docs/art/rigs/nmc-main-street-plaza-kit/review/contact-sheet.cjs
```

## Output

In `Assets/_Project/Art/Sprites/NineMileCreek/Town/`:

- `<piece>_<hash>.png`: one picture per variant, by day, under the sky every Nine Mile Creek sheet uses (14:00,
  cloud 0.1, wind 0.3). 32 px to the metre, point filter, no compression. The pivot is the piece's ground point, so
  a row's `At` is the sprite's position. The six-digit hash is of the kind, options and facing, so a name is stable
  until one of those changes.
- `<piece>_<hash>_night.png`: for every piece with windows, its lit panes as warm glass in two or three flat steps
  and nothing else (every other pixel is clear). Same size and pivot as the day picture, so it lies straight over
  it. No lamp, sign light or pool of light is painted in: the game lights each lamp.
- `<piece>_<hash>_glow.png`: for every piece with a lit sign, the glowing letters, box or screen in flat bright
  colour and nothing else: no halo and no light on the wall. Same size and pivot as the day picture. The game adds
  the bloom and the cast light.
- `nmcMainStreet.today.json`, `nmcPlaza.today.json`: one row per piece of the record, in the record's order: id,
  sprite, place, facing, sort line, blocks. `sprite` is null for the rows another route draws (`drawnBy` says which).

Beside this file:

- `gameplay/<variant>.gameplay.json`: size, pivot, the rows that use it, footprint blocks, the south edge it sorts
  on, doors (`stations`), lights, how many windows light, and any blank board (`words`).
- `sources.json`: the sha256 (at LF) of every script the bake loads and of both records, and the sha256 of every
  picture's pixels.

## Night data (in each sidecar)

- `signs`: one entry per lit sign: id, glow sprite, kind, colours, a suggested cast light (colour, radius, strength)
  and when it is on. The kinds and colours are in `sign-styles.json`, so no two businesses share a design: the
  grocery's is a backlit box, the lumber store's lit channel letters.
- `era`: `rustic`, `mid` or `contemporary`. Main street is rustic: its shop signs are painted boards under warm
  goosenecks, with no glow picture, and its lamps are incandescent or sodium. The plaza is contemporary: lit signs,
  metal halide on the lot, LED under the stores' canopies. The bus shelter is mid; the car charger is contemporary.
- `strings`: one entry per string of lights: two end points, a bulb count, and the colours that repeat along it. No
  bulb is in any picture; the delivered builders' bulbs are taken out of the models when they load.
- `lights`: every lamp with its kind (high-pressure sodium, metal halide, fluorescent, LED, incandescent, by the
  building's era) and a colour for that kind, beside the rig's own colour. No lamp's light is painted.

## Vehicles

Vehicles are built as driveable meshes, not sprites. The fifteen car pictures and the forklift's are reference only
and are marked `referenceOnly` in their sidecars and manifest rows. `vehicles.json` (written by the bake from
`vehicle-specs.json` and the records) gives, for each of the eighteen rows (seventeen cars and the forklift): length, width, height, wheelbase, wheel
diameter, body style, model era, paint as hex, and where it is parked (place and facing). Length, width and height
are the rig models' own; wheelbase, wheel diameter and era are suggestions.

## Look rules, and how each is held

- No keyline: the light pass draws none unless asked, and nothing here asks. The check and the EditMode test fail on
  any silhouette pixel in `#1a1c22` or the light pass's `#101d21`.
- One texel size: every rig draws at 32 px to the metre through one rasteriser, and every meta says 32.
- Flat stepped tones: six-step ramps, no dither, every pixel clear or solid, and no dots. Textures are courses and
  patches two pixels or larger (`lib/lookRules.js`). After the light pass a flat-tone pass (`flatten` in
  `lib/draw.cjs`) removes what the pass itself leaves: a lone pixel takes its neighbours' colour, and a small
  fragment inside one surface takes that surface's colour. Lettering is left as drawn. The check fails on any
  pixel, lettering aside, with none of its own colour beside it.
- Sign letters: one art pixel per pixel. Size 1 is the 5 x 7 font. Larger words (shop fascias, GROCERY, LUMBER,
  HARDWARE, the plaza sign, the stores' plates) are drawn from strokes at their own size, 1 px strokes at size 2,
  2 px at size 3 and 3 px at size 5. The check fails if any large letter equals the small font grown.
- Signs sit on the building under gooseneck lamps: every shop bay, the post office's frieze, the grocery, the lumber store, the yard office and
  the plaza's sign. The check counts two per shop sign.
- Side and chamfer signs read whole: on a corner block's east face the blade signs stand over the awning and their goosenecks north
  of them; a chamfer's word is on a board facing the street, not squeezed onto the slanted fascia (`nmcTownProps.js`).
- Seam roofs: a roof's standing seams are drawn four texels wide at a metre's pitch (`seamRoof` in `lib/lookRules.js`), so on
  the slant each is one unbroken stepped line, not dashes.
- Porches: under a porch roof every pixel of the deck and the house front takes the commonest tone of its own material, texture
  step and facing (`porchShade` in `lib/draw.cjs`), so the shade is one flat shape; the rails and columns keep their light.
- Lights cast shadows: the game's to do. No lamp's light is baked. Each sidecar lists its lamps (place, height,
  colour, reach) so the placement step can stand a shadow-casting light at each one. That step is still owed.
- Words: only what a row or a delivered kit gives. Nothing was named here. The yard office's board and each block's
  parapet plaque are blank.

## The sort line: an open question for the placement step (not decided here)

Each manifest row carries two sort lines. `sortY` is the row's ground point, which for a block is its front wall line (the
foot of its picture, where its footprint starts). `recordSortY` is the record's own `SortY`. For the fifteen blocks the record's
line lies south of the wall by 0.1 m (the east row, which has nothing in front of it) up to 3.3 m and 3.5 m (the porch houses
and the visitor centre, porch and steps included). It is therefore the south edge of everything the piece puts in front of its
wall: awnings, porches, steps, the sidewalk things.

Recommendation: place each block on `sortY`, the wall line, and keep `recordSortY` as data. Reason: the game sorts each
picture as one piece. On the record's line, anyone standing on the walk under an awning or on a porch deck sorts behind the
whole two- or three-storey picture and disappears behind its front. On the wall line they draw in front of the building, which is
right for the walk and the porch and only wrong for the thin porch roof and awning edge over their head. If those have to cover
the player, the better fix is to bake each porch roof and awning as its own picture sorted on its own south edge, not to move
the whole building's line.
## Known limits

- The footprint blocks are boxes from each model's own dimensions, turned to the row's facing. They have not been
  walked in the game. A storefront's door is a station, not a gap in its block.
- A yard fence that runs north to south (dir 2) is seen end on. It shows its rail's top going away and its first
  post's face, about six pixels wide. A hedge shows its top and its near end.
- The flat-tone pass cannot tell a drawn one-pixel detail from a dot, so a part that came out as one lone pixel is
  gone.
- Copings, sills, awnings and the plain bands, fascias, canopies, plinths, sign panels and blank boards of a front
  hold one tone per face (`oneTone` in `lib/draw.cjs`; the check fails on a second tone). A shadow that falls across
  one of those faces is therefore not drawn on it. Brick walls and paving keep their shadows and their patches.
- The delivered kits and the shared light pass still draw the old way for any other bake. The fixes here are applied
  on top of them at load, so nothing another open change pins had to move.
- The Shore Lane builders here were written from how the kits call them. Railings, umbrellas, chairs, shingles and clapboard may
  differ from what a Shore Lane kit of its own would have drawn.
- Rows that belong to other routes and are not drawn here: the four road-fleet vehicles on main street and the two at
  the plaza's dock, the restaurant (ManorIso), the plaza's three blocks of flats (WalkupIso, RowhouseIso), and the
  shared set pieces (benches, boardwalk lamps, picnic tables, the chandlery), which keep the shared kit's one copy.
- No interiors. The two stores' section views (`cutaway: 'section'`) are in the delivered kit and are not baked here.
