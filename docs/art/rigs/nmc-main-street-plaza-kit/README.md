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
| `lib/shoreLaneLib.js` | The builders the delivered kits take from the Shore Lane kit (`wallX`, `roofQ`, `rail`, `hcyl`, `chairD`, `rtable`, `umbrella`, ...), by the same names and call shapes, and the ramps and textures their models name. Written here from how the kits call them. It is a stand-in: when the real file arrives, load it instead and re-bake. The house parts (`sash`, `doorX`, ...) are not drawn and throw by name. |
| `nmcTownProps.js` | The 37 prop kinds the records name and no delivered file draws (the lot, the stores' walks, the yard, the square's and the flats' garden things), and goosenecks over the grocery's and the lumber store's signs. Each is registered as `tp_<piece>`. |
| `lib/keySceneRecord.cjs` | Reads a `KeySceneDef` asset into plain objects. |
| `lib/plan.cjs` | Turns the two records into bake variants. A variant is a kind, its options and its facing; rows that share all three share a sprite. It also sets `goose` on every shop bay, so every shop sign sits under two gooseneck lamps. |
| `lib/draw.cjs`, `lib/host.cjs`, `lib/meta.cjs` | Rendering, the vm host and PNG codec, and the `.meta` writer (the one `nmc-buildings-bake` uses). |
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
- `<piece>_<hash>_night.png`: the same piece lit (windows, signs, lamps, 22:30), for every piece that carries a
  light. Same size and pivot as the day picture.
- `nmcMainStreet.today.json`, `nmcPlaza.today.json`: one row per piece of the record, in the record's order: id,
  sprite, place, facing, sort line, blocks. `sprite` is null for the ten rows another route draws.

Beside this file:

- `gameplay/<variant>.gameplay.json`: size, pivot, the rows that use it, footprint blocks, the south edge it sorts
  on, doors (`stations`), lights, how many windows light, and any blank board (`words`).
- `sources.json`: the sha256 (at LF) of every script the bake loads and of both records, and the sha256 of every
  picture's pixels.

## Look rules, and how each is held

- No keyline: the light pass draws none unless asked, and nothing here asks. The check and the EditMode test fail on
  any silhouette pixel in `#1a1c22` or the light pass's `#101d21`.
- One texel size: every rig draws at 32 px to the metre through one rasteriser, and every meta says 32.
- Flat stepped tones: six-step ramps, no dither, every pixel clear or solid.
- Signs sit on the building under gooseneck lamps: every shop bay, the post office's frieze, the grocery, the lumber store, the yard office and
  the plaza's sign. The check counts two per shop sign.
- Lights cast shadows: not held here. The baked night pictures light by distance and facing only; the light pass does
  not shadow a lamp. Each sidecar lists its lamps (place, height, colour, reach) so the placement step can stand a
  shadow-casting light at each one. That step is still owed.
- Words: only what a row or a delivered kit gives. Nothing was named here. The yard office's board and each block's
  parapet plaque are blank.

## Known limits

- The footprint blocks are boxes from each model's own dimensions, turned to the row's facing. They have not been
  walked in the game. A storefront's door is a station, not a gap in its block.
- A yard fence or hedge that runs north to south (dir 2) is seen end on at this camera and draws as a thin line.
- The stand-in builders are not the concept director's. Railings, umbrellas, chairs, shingles and clapboard may
  differ from the Shore Lane kit's own when it arrives.
- Ten rows belong to other routes and are not drawn here: the four road-fleet vehicles on main street and the two at
  the plaza's dock, the restaurant (ManorIso), and the plaza's three blocks of flats (WalkupIso, RowhouseIso).
- No interiors. The two stores' section views (`cutaway: 'section'`) are in the delivered kit and are not baked here.
