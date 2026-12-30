# New hulls, fishing kit 1: purse seiner and scallop dragger

Two new working hulls as rig **source**, each to proof-sheet quality. Nothing here is imported: no Def, no bake,
no row in any fleet tool. Everything a later intake needs is in the import list below.

Unity was **not** run. No C#, no GPU, no bake. Every check here is plain Node (v22) on the rig source.

## What is here

| Path | What |
|---|---|
| `hull-rigs/purseSeinerIsoRig.js` | global `PurseSeinerIso`, hull id `purse_seiner` (27 m purse seiner) |
| `hull-rigs/scallopDraggerIsoRig.js` | global `ScallopDraggerIso`, hull id `scallop_dragger` (22 m scallop dragger) |
| `gameplay/purseSeinerIsoRig.purse_seiner.walk.json` | the seiner's walk file, written by the rig |
| `gameplay/scallopDraggerIsoRig.scallop_dragger.walk.json` | the dragger's walk file, written by the rig |
| `checks/hull-walk.mjs` | copy of `tools/rig-recipes/hull-walk.mjs` (diff below) |
| `checks/hull-layout-check.mjs` | copy of `tools/rig-recipes/hull-layout-check.mjs` (byte-identical, see below) |
| `checks/boat-wear.mjs` | copy of `tools/rig-recipes/boat-wear.mjs` (diff below) |
| `checks/extra-checks.mjs` | palette, dither, isolated pixels, cell fit, ramp counts |
| `checks/proofs.mjs` | the proof sheets (plain Node, PNG through zlib) |
| `proofs/*.png` | every sheet at 1x and `-4x` (nearest neighbour) |
| `SHA256SUMS.txt` | LF sha256 of every text file here |

## How to run

From the repository root:

```
node docs/art/rigs/new-hulls-fishing-kit/checks/hull-walk.mjs --write     # write both walk files
node docs/art/rigs/new-hulls-fishing-kit/checks/hull-walk.mjs             # again: must say "same" (byte for byte)
node docs/art/rigs/new-hulls-fishing-kit/checks/hull-layout-check.mjs     # 34 checks a hull, every line PASS
node docs/art/rigs/new-hulls-fishing-kit/checks/extra-checks.mjs          # 6 checks a hull
node docs/art/rigs/new-hulls-fishing-kit/checks/boat-wear.mjs             # wear: the two fleet rigs and these two
node docs/art/rigs/new-hulls-fishing-kit/checks/proofs.mjs                # every sheet (--hull <id>, --only <name>)
```

The layout check takes about half a minute a hull, the wear check several minutes for all four boats.

## The two hulls

| | Purse seiner | Scallop dragger |
|---|---|---|
| Hull id / proposed Def id | `purse_seiner` / `boat.purse_seiner` | `scallop_dragger` / `boat.scallop_dragger` |
| LOA x beam | 27.0 m x 8.0 m | 22.0 m x 7.0 m |
| DWL (keel at 0) | 1.15 m | 0.95 m |
| How the DWL was set | fleet draft / LOA band 0.041 to 0.044 (`docs/design/fleet-flotation.md`): 27 x 0.0426 | the same band: 22 x 0.0432 |
| Deck (cockpitZ) | 2.45 m | 2.10 m |
| Sheer amidships / freeboard to the rail | 3.30 m / 2.15 m | 2.80 m / 1.85 m (the 25 m side dragger: 2.60 m / 1.50 m) |
| Crew / berths | 7 / 7 berths, each with a sleep interact | 6 / 6 berths, each with a sleep interact |
| Levels | main_deck, house, bridge, below, foredeck, top | the same |
| Rooms (cut keys) | mess and galley (`house`), wheelhouse (`bridge`), crew's deck with berths, head and dry stores (`below`); `deck` lifts nothing | the same arrangement, six berths |
| Doors | `house_door` (aft wall, hinged to port, 0.9 x 2 m clear, 110 deg), `wheelhouse_door` (aft wall, hinged to starboard, 0.65 x 1.89 m, 105 deg); both are `doorFaces(t)` | the same |
| Faces | 2597 exterior (default state), 738 room | 2187 exterior, 716 room |
| Ramps | hull 12 (limit 16), room 6 (limit 24) | hull 11, room 6 |
| Cell | 1024 x 880, pivot (512, 546), 32 px/m | 864 x 768, pivot (432, 476), 32 px/m |
| Schemes | `spruce-green` (default), `fundy-blue`, `tar-black`, `black-buff`, `oxide-red` | the same five, default `fundy-blue` |
| Moving parts (states) | `skiff` (aboard / launched), `net` 0..1, `boom` 0..1, `winch` deg, `hatch` 0..1 (four tank lids), `doorOpen` 0..1 | `dredgePort`, `dredgeStar` 0..1, `blocks` 0..1, `winch` deg, `hatch` 0..1 (hold lid), `doorOpen` 0..1 |
| Part layers | `renderSkiff`, `renderNet`, `renderBoom`, `renderWinch`, `renderHatch`; `partFaces(id, state)` | `renderDredgePort`, `renderDredgeStar`, `renderBlocks`, `renderWinch`, `renderHatch`; `partFaces(id, state)` |
| Walk | 17 areas, 33 interacts, 5 cleats | 16 areas, 33 interacts, 5 cleats |
| Wear | shared wear block, 2 marks (`scuff`, `grime`), 14 slots + 2 = 16 | the same |

Lamp positions are in each walk file under `anchors`: `nav` (port, star, stern, mast), `searchlights` (two a hull) and
`workLights` (two on the mast's crosstree, aimed aft over the working deck).

## Templates and blocks copied

- **`docs/art/rigs/sideDraggerIsoRig.js`** is the template for the seiner. Copied value for value, by line range of
  that file: 62-111 (OKLCH paint mixer), 155-157 (`GAIN`, `BIAS`, `LN`, `BAYER`), 178-275 (station / skin helpers and
  solids), 352-380 (face helpers, `LV` / `RO` tags, `stampTags`, `TAG`), 738-757 (door leaf hinge), 781-891
  (rasterizer), 928-1106 (layout helpers, `nlSurfaceAreas`, `renderCut`, house decks), 1107-1118 (room ramps; `dith`
  set to 0), 1119-1156 (room box / wall / stair / wheel helpers), 1322-1336 (`rmExcess`, `fitCheck`), 1338-1346
  (`doorSpec`). The helm, wheel and pilot offsets are the side dragger's (30 of 30 builds seated).
- **BOAT WEAR shared block, v2**: `docs/art/rigs/lobsterBoatIsoRig.js` lines 182-362 (the same text as
  `doryIsoRig.js` 136-316), verbatim, in both rigs. `checks/boat-wear.mjs` reports the four copies identical (181
  lines).
- **The scallop dragger** is built from the seiner's file: same helpers, same accommodation with six berths; its
  lines, gear, moving parts and the deck's walk are its own.

## One thing added to the painter: the despeckle pass (the rig's own pictures only)

The rule is "no single isolated pixels". The fleet painter darkens depth edges, and thin gear (rails, wires) leaves
single pixels of a tone with no neighbour of the same tone. Both rigs therefore end `_paint` with `_despeckle`: one
pass, in scan order, in place. A pixel with no neighbour of its own tone among the eight round it takes the tone
most of its neighbours have, or goes clear if it stands alone; a one-pixel hole ringed by eight painted pixels is
filled the same way. It writes only tones already beside the pixel, so it adds no colour.

**What "0 isolated pixels" does and does not mean.** Check E4 counts 0 at every heading, gear state and cut key,
and that is true of the pictures the rig paints itself: the proof sheets here. It is **not** a claim about the
game. The game draws the baked mesh, and the despeckle pass never reaches that: it is a step in the rig's own
painter, not in the faces. What the bake gets is the raw face list.

Raw counts, the same E4 measure with the pass switched off (`render(dir, { despeckle:false })`), default state,
headings N to NW:

| Hull | Per heading | Total |
|---|---|---|
| purse seiner | 181 586 146 493 276 453 170 538 | 2843 |
| scallop dragger | 119 436 141 366 210 348 135 482 | 2237 |
| side dragger (fleet, no pass) | 500 760 469 901 570 744 628 805 | 5377 |
| stern trawler (fleet, no pass) | 725 1509 853 1316 728 1872 543 953 | 8499 |

So the raw pictures are about half as speckled as the fleet's two nearest hulls, but they are not clean. Fixed in
the shapes where it was cheap: wires are 0.04 m (were 0.025 m and broke into dots), the draft marks and the name's
letters are gone, the dredge's bag is four broad flat bands. Not fixed: the rails'
stanchions and the depth-edge darkening on thin gear, which make most of what is left; that is the fleet painter's
behaviour and the same on every hull.

## Checks: met / not met

| Check | Seiner | Dragger |
|---|---|---|
| `hull-walk.mjs --write`, then again without | `same`, byte for byte | `same`, byte for byte |
| `hull-layout-check.mjs` (A1-A9, R1-R5, B1-B20) | all 34 PASS | all 34 PASS |
| B5 flotation | PASS with the expected note: no row in the flotation table yet | the same |
| Character fit (rig 10.3, 30 builds) | helm seated 30/30, 7 berths 30/30, every area, door and stair 30/30 | helm 30/30, 6 berths 30/30, the rest 30/30 |
| Waits on clips not on the character rig | `helm_idle.wheelOpts`, `ladderOn`, `sit`, `stairDown`, `stairUp` (the fleet's own waits) | the same |
| E1 tones on the master palette or a fleet ramp | PASS, 0 additions | PASS, 0 additions |
| E2 no `dith` > 0, `KEYLINE_DEFAULT` false, `BAYER` exported | PASS | PASS |
| E3 every colour in every picture on the list | PASS | PASS |
| E4 no isolated pixel, no one-pixel hole (the rig's own pictures, after the despeckle pass; raw counts above) | PASS, 0 | PASS, 0 |
| E5 fits the cell, 8 headings x 8 rock frames, no opaque border pixel | PASS, margins L 45 T 32 R 45 B 54 | PASS, margins L 29 T 79 R 29 B 52 |
| E6 ramps | hull 12, room 6 | hull 11, room 6 |
| `boat-wear.mjs` block / clean / tables / shapes / outline / steps | all pass | all pass |
| `boat-wear.mjs --base main` | cannot compare: the rig is not on `main` (see below) | the same |

**Not met / not done**

- **Unity**: not run. No bake, no importer, no EditMode or PlayMode test. Nothing here says the rigs bake.
- **`--base main`**: the tool does `git show main:<rig>` and stops with `fatal: path ... exists on disk, but not in
  'main'` for the first new rig. For a new rig there is no earlier picture to be identical to; the `clean` check
  (wear at every clean step draws what no wear draws: 0 px move on both) is the part that applies.
- **Night (proof 8)**: skipped. Neither rig renders a time of day (no night, dusk or time-of-day option in either
  file); lamps are positions only (`anchors.nav`, `searchlights`, `workLights`).
- **Dredge in between**: the dredge is one rigid piece. It now goes over the taffrail as a see-saw on the rail and
  does not pass through it (looked at, at 0.25, 0.4, 0.5, 0.6, 0.62 and 0.75); from 0.75 to 1 it hangs outside the
  transom and is lowered, gone at 1. The bag does not sag or swing: that still wants an animation pass.
- **The seiner's walk does not change with the net**: the walk file is one fixed plan. The stern strip abaft the
  pile is walkable in it at every `net` value, though the net's tail lies across it while the net is paid out.
- **The dragger's accommodation is the seiner's**, one berth fewer, and her house is the seiner's design (accepted
  in review). One visible thing differs: her wheelhouse roof is the hull's colour with a deep visor over the front
  glass; the seiner's is cream with a narrow brow.
- **Wear has two marks a hull**, not more: the paint table has 14 slots and the limit is 16.

## Palette additions

None. Every scheme's base colours are ones the side dragger's schemes already mix, through the same mixer with the
same arguments, so every ramp is one the fleet already paints with (`extra-checks.mjs` E1 and E3: 0 additions). The
wear tones are snapped by the shared block to the rig's own tones plus the master palette.

## Proof sheets (`proofs/`, each at 1x and `-4x`)

| Sheet | What |
|---|---|
| `<hull>-01-headings` | eight headings in one row |
| `<hull>-02-schemes` | every scheme at SE |
| `<hull>-03-gear-states` | every moving part at both ends, SE and NW |
| `<hull>-04-deck-plan` | from the walk file: areas, holes, climbs, interact reach, berths, helm, cleats, lamps, labels, scale bar |
| `<hull>-05-cutaway` | `renderCut` at every key at SE and NW (doors shut and open), all eight headings for `house` and `below` |
| `fleet-06-lineup` | Cape Islander, side dragger, stern trawler, seiner, scallop dragger at SE on one baseline: colour, then solid black |
| `<hull>-07-wear` | cleanest and worst at eight headings, each track's steps at SE |
| proof 8, night | not made: the rigs render no time of day |

Looked at, at 1x, and fixed:

- seiner: the net mound was flat and as bright as the deck: made taller and darker with a forward face; wires at
  0.025 m broke into dots: now 0.04 m; draft marks and name letters did not read: draft marks removed, the name is
  three black blocks on a board; hatch lids were brighter than the house: darkened, an orange wheel dog on each
- seiner walk: a tank hatch's reach point fell inside the hose coil's hole: the after hatches are now reached from
  aft; berths were 2.06 m and one build (deckboss) did not fit: now 2.12 m, 30 of 30
- wear: scuffs were cut into slivers by the rubbing strake and the tyres: they now sit under the strake and between
  the tyres, set by height so they stay level along the sheer; the scum starts a pixel clear of the boot top; no mark
  on the twisted bow faces (they leaked a few pixels at the bow-on heading)
- dragger: the bag's ring rows were black and white stripes: now two near tones of iron; the shelter's back was a
  blank box from the port side: a window over the rail
- deck plan: the title said port up; starboard is up

Fixed after the first review of the draft:

- seiner, the stern could not be walked: the working deck now runs to the taffrail with the net pile as a hole in
  it (pile narrowed from 4.9 m to 4.1 m and ended 1.6 m short of the taffrail, was 0.45 m), so there is a lane each side of the
  pile and a strip across the stern; the `stern_quarters` exclusion is gone
- seiner, the net read as a tarp-covered hatch: now an uneven slumped heap in net tones, flaked in rows, with the
  cork line as a string of cream floats (every fourth orange) down the port shoulder and the purse rings on their
  ring bar down the starboard one; with `net` >= 0.5 the skiff is away (not drawn), and the white stubs on the
  transom are gone
- dragger, the dredges were near black and read as hatch covers: still two, now 2.5 m wide (were 2.1 m), a light
  steel bail in a triangle to the tow eye, a bright cutting bar and pressure plate, and a ring bag in two steel
  tones (first as a chequer, redrawn as flat bands in the second review); the gallows' legs now stand on the rail cap so the wider dredges lie clear inside the bulwark
- dragger, the dredge clipped the rail between 0.5 and 1: new path (see "Dredge in between")
- dragger, she looked as big as the 25 m side dragger: deck lowered 0.35 m (2.45 to 2.10) and the sheer 0.50 m
  (bulwark 0.70 m amidships, was 0.85 m), house, mast and lamps with them; headroom below fell to 1.65 m with it, which was
  wrong: standing on the crew's deck and in the head then fitted only 12 of the 30 character builds (the berths, the
  helm, the doors and the stairs still fitted 30 of 30). Put right in the second review, below
- both, the mess table was 0.46 m wide: now 0.58 m x 1.48 m;
  wider than that closes the gap to the inboard bench
- wear on the dragger: the scuffs were re-set for the lower topsides (scum to 0.39 m over the boot top, scuffs from
  0.45 m to just under the strake)

Fixed after the second review:

- dragger, the ring bag was a chequer of small cells and read as dither at 1x: now four flat bands in two steel
  tones, no chequer
- dragger, headroom below: the crew's deck sole is lowered 0.25 m (0.35 to 0.10 over the keel), so the headroom is
  1.90 m again under the lower deck. The hull's depth allows it: the room fit check finds 0 of 2978 room vertices
  outside the plating. Standing on the crew's deck and in the head is 30 of 30 builds again (layout check, lines
  `stand_below_sole` and `stand_head_sole`); the stair below now climbs 0.10 to 2.12 m in ten treads
- seiner, the cork line read as a straight striped pipe: the floats now wander in and out over the folds and sag
  down the heap's side, each sitting on the web under it

Fixed after the first game bake (cabin checks):

- both, the berths' "Turn in" reach points stood 0.14 m apart across the aisle: each facing pair is now staggered
  along the aisle, port at x -0.16 and 0.18 m aft of its berth's middle, starboard at x +0.16 and 0.18 m forward.
  The nearest two on one deck are 0.48 m apart (a facing pair); the next nearest 0.63 m
- both, the deckhouse door opened onto the winch 0.72 m aft of its sill: the winch is moved 0.40 m aft (y -0.85 to
  -1.25), so its walk hole's forward edge is at y -0.52 and there is 1.12 m of clear deck straight aft of the sill and
  1.19 m along a line 20 degrees to starboard of that; the mast is where it was. The winch's reach point moved from
  abaft it (now closed by the hatch's hole) to its port end, x -1.81, y -1.25

## Diffs of the copied tools

`checks/hull-layout-check.mjs` is **byte-identical** to `tools/rig-recipes/hull-layout-check.mjs`. It holds no
`BOATS`, `rigPath`, `walkPath` or `ROOT` of its own: it imports them from `./hull-walk.mjs`, which here is the kit's
copy. Its header line still prints `tools/rig-recipes/hull-layout-check.mjs` (the `CHECKER` string, kept).

`checks/hull-walk.mjs` against `tools/rig-recipes/hull-walk.mjs` (`WRITER` kept, so the walk files carry the fleet
writer's name and regenerate byte for byte under either copy once the rows move):

```diff
29c29
< export const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
---
> export const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..', '..', '..', '..');
33,41c33,34
<   { rig: 'goFastIsoRig.js', sym: 'GoFastIso', hull: 'go_fast' },
<   { rig: 'bowriderIsoRig.js', sym: 'BowriderIso', hull: 'bowrider' },
<   { rig: 'cruiserIsoRig.js', sym: 'CruiserIso', hull: 'express_cruiser' },
<   { rig: 'jetSkiIsoRig.js', sym: 'JetSkiIso', hull: 'jet_ski' },
<   { rig: 'sternTrawlerIsoRig.js', sym: 'SternTrawlerIso', hull: 'stern_trawler' },
<   { rig: 'sternTrawlerMk2IsoRig.js', sym: 'SternTrawlerMk2Iso', hull: 'stern_trawler_mk2' },
<   { rig: 'sideDraggerIsoRig.js', sym: 'SideDraggerIso', hull: 'side_dragger' },
<   { rig: 'sportSkiffIsoRig.js', sym: 'SportSkiffIso', hull: 'sport_skiff_iso' },
<   { rig: 'doryIsoRig.js', sym: 'DoryIso', hull: 'dory_iso' },
---
>   { rig: 'purseSeinerIsoRig.js', sym: 'PurseSeinerIso', hull: 'purse_seiner' },
>   { rig: 'scallopDraggerIsoRig.js', sym: 'ScallopDraggerIso', hull: 'scallop_dragger' },
53,54c46,47
< export const rigPath = (boat) => path.join(ROOT, 'docs/art/rigs', boat.rig);
< export const walkPath = (boat) => path.join(ROOT, 'docs/art/rigs/gameplay', boat.rig.replace(/\.js$/, '') + '.' + boat.hull + '.walk.json');
---
> export const rigPath = (boat) => path.join(ROOT, 'docs/art/rigs/new-hulls-fishing-kit/hull-rigs', boat.rig);
> export const walkPath = (boat) => path.join(ROOT, 'docs/art/rigs/new-hulls-fishing-kit/gameplay', boat.rig.replace(/\.js$/, '') + '.' + boat.hull + '.walk.json');
```

`checks/boat-wear.mjs` against `tools/rig-recipes/boat-wear.mjs` (two rows added, the repo root, and the PNG
encoder's path, which the copy needs to load at all; the two fleet rows are kept so the block check compares all
four copies):

```diff
38c38
< import { encodePng } from './lib/png.mjs';
---
> import { encodePng } from '../../../../../tools/rig-recipes/lib/png.mjs';
40c40
< const REPO = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
---
> const REPO = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../../../..');
46a47,50
>   { key: 'purse_seiner', rig: 'new-hulls-fishing-kit/hull-rigs/purseSeinerIsoRig.js', global: 'PurseSeinerIso', schemeKey: 'scheme', builds: [{}],
>     gridSchemes: ['spruce-green', 'tar-black'] },
>   { key: 'scallop_dragger', rig: 'new-hulls-fishing-kit/hull-rigs/scallopDraggerIsoRig.js', global: 'ScallopDraggerIso', schemeKey: 'scheme', builds: [{}],
>     gridSchemes: ['fundy-blue', 'tar-black'] },
```

## Import list (nothing below was done here)

**Files to move**

| From (this kit) | To |
|---|---|
| `hull-rigs/purseSeinerIsoRig.js` | `docs/art/rigs/purseSeinerIsoRig.js` |
| `hull-rigs/scallopDraggerIsoRig.js` | `docs/art/rigs/scallopDraggerIsoRig.js` |
| `gameplay/purseSeinerIsoRig.purse_seiner.walk.json` | `docs/art/rigs/gameplay/` (then regenerate with the fleet tool: the rig's sha does not change with a move) |
| `gameplay/scallopDraggerIsoRig.scallop_dragger.walk.json` | `docs/art/rigs/gameplay/` |

**The one `BOATS` row each** in `tools/rig-recipes/hull-walk.mjs`:

```js
  { rig: 'purseSeinerIsoRig.js', sym: 'PurseSeinerIso', hull: 'purse_seiner' },
  { rig: 'scallopDraggerIsoRig.js', sym: 'ScallopDraggerIso', hull: 'scallop_dragger' },
```

and, for wear, in `tools/rig-recipes/boat-wear.mjs`:

```js
  { key: 'purse_seiner', rig: 'purseSeinerIsoRig.js', global: 'PurseSeinerIso', schemeKey: 'scheme', builds: [{}], gridSchemes: ['spruce-green', 'tar-black'] },
  { key: 'scallop_dragger', rig: 'scallopDraggerIsoRig.js', global: 'ScallopDraggerIso', schemeKey: 'scheme', builds: [{}], gridSchemes: ['fundy-blue', 'tar-black'] },
```

**Defs** (ids are append-only; neither existed on `main` when this was written): `boat.purse_seiner`,
`boat.scallop_dragger`. One BoatDef each, with LOA, beam, crew and berths from the table above. None is written here.

**Flotation rows** (`Assets/Tests/EditMode/RigBaking/FleetFlotationTableTests.cs`): `purse_seiner` DWL 1.15,
`scallop_dragger` DWL 0.95. Check B5 passes today only with its "no row yet" note.

**Deck gear mounts** (all in each walk file under `anchors`, metres, hull frame):

- seiner: `mast`, `boom` (heel, head, lo / hi degrees, rest), `powerBlock`, `purseWinch` (two drums), `purseDavit`
  (foot, two blocks, rail point), `fishPump` (pump, box, chute foot, over-rail point, hose coil), `tankHatches` (four,
  with hinges), `netStack` (extent, height, cork line port, purse rings starboard, where the net leaves the stern),
  `skiff` (seat, length, beam, `launch`: where she takes the water astern), `windlass`
- dragger: `mast`, `towWinch` (two drums), `gallows` (feet, apex, head, block at both ends of `blocks`), `dredges`
  (stowed eye / bar / end, hung point, `over`: where each takes the water), `cullingTable`, `shucking` (three
  stations), `bagStacks`, `holdHatch`, `windlass`

**Helm console wishes**: both wheelhouses carry a console with the wheel to starboard of the centreline, a sounder
interact on the console (`sounder`, action `use`) and a chart table (`chart_table`). The seiner wants the sounder to
become a sonar / fish-finder screen (where the school is found). `rodRack` is an anchor only, not drawn. Standing at
the wheel waits on `helm_idle.wheelOpts`, as on the fleet.

**Fishery needs**

- seiner: a purse-seine set as a sequence over the states: `skiff` 1 (skiff away with the net's end), `net` 0 -> 1
  (shoot), `winch` (purse), `boom` (dry up through the power block), fish pump, `hatch` 1 (tanks open). A refrigerated
  seawater tank store (four hatches, one state). Herring / mackerel as schooling targets found on the sounder.
- dragger: a tow per dredge: `dredgePort` / `dredgeStar` 0 -> 1 (shoot), `winch` (tow and haul), `blocks`, dump on
  deck, `culling_table`, three `shucking_station_n`, `scallop_bags` (store `scallop_bags`), `hold_hatch`.
- provisional interact actions, as on the fleet's rig edit lists: `wash` with `station` `sink` / `shower` (head).
  `shoot_haul`, `haul`, `use`, `storage`, `open_close`, `sleep`, `cook`, `wash_dishes`, `toilet`, `anchor`, `helm`
  are the fleet's existing words.

## What still reads wrong

- Seiner, heading N and S (bow or stern on): the boom, the mast and the skiff stack on one line and the deck gear
  is hard to tell apart; the same is true of the fleet's other long hulls at those headings.
- Seiner: the purse davit is small next to the boom; at 1x it reads as "a yellow frame at the rail", not clearly a
  davit.
- Dragger: from the port side (SE, SW) the shucking shelter shows its back; the bench and knife stations are seen
  only from the starboard headings.
- Dragger: the tow wires from the winch to the gallows heads cross the whole working deck in the air. True to the
  boat, but they cross the hatch and the table in the picture.
- Both: the deckhouse is one design (accepted). The dragger's roof colour and visor are the only house difference.
- Seiner: the lanes beside the net pile are 1.0 to 1.3 m of deck a side (0.5 to 0.8 m for the walker's centre) and
  the strip across the stern is 1.0 m; enough to walk, tight for two to pass.
- Dragger: the aisle between the two stowed dredges is 0.8 m of deck; the dredge reach points stand in it.
- Dragger: she still carries 0.35 m more freeboard to the rail than the side dragger (1.85 m against 1.50 m).
- Both: below the waterline is a plain boot; there is no propeller, rudder or keel detail.

## Settled in review (were questions)

1. **Sizes stay**: seiner 27 m x 8 m, scallop dragger 22 m x 7 m.
2. **Default paints stay**: seiner dark green, dragger deep blue.
3. **Shared house design accepted**, with one visible difference on the dragger (her wheelhouse roof and visor).
4. **The seine skiff becomes her own drivable hull later.** For now she stays a part; `anchors.skiff.launch` says
   where she takes the water.
5. **Animate the signature parts first**: skiff, net and boom on the seiner; dredges and gallows blocks on the
   dragger.
6. **Two dredges stay**, 2.5 m wide.

7. **Crew and berths stay as built** (7 and 6, one berth each). The 0.58 m mess table is accepted.

Nothing is open.

## What could not be verified here

- Anything in Unity: the bake, the importer, sorting, the cutaway in the game, the walk in the game.
- That the game's water plane hides what hangs below the waterline (the net's tail, the lowered dredge).
- The wear tables in the game's shader (16 slots are counted here, not drawn there).
- Real-boat accuracy beyond general arrangement: the gear is placed to read at 1x, not from a builder's plan.
