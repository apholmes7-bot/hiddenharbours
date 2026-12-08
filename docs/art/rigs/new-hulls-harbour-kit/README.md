# New hulls: the harbour kit

Rig sources for two new service hulls, each to proof-sheet quality. Nothing here is wired into the game: every file
sits in this folder until the local team moves it (the import list is below). **Unity was not run. No C# was
compiled, no asset was baked, no test ran in the engine.** Everything below was made and checked on plain Node.

| | Rescue lifeboat | Harbour tug |
|---|---|---|
| rig | `hull-rigs/lifeboatIsoRig.js` | `hull-rigs/harbourTugIsoRig.js` |
| global · hull id | `LifeboatIso` · `coast_guard_lifeboat` | `HarbourTugIso` · `harbour_tug` |
| walk file | `gameplay/lifeboatIsoRig.coast_guard_lifeboat.walk.json` | `gameplay/harbourTugIsoRig.harbour_tug.walk.json` |
| kind | cabin | ship |
| length over all · beam | 14.6 m · 4.3 m | 22.0 m · 8.0 m |
| waterline (DWL) | 1.40 m over the keel | 3.00 m over the keel |
| crew · berths | 4 · none (seats for survivors) | 3 to 4 · 4 |
| cell (W x H, pivot) | 592 x 496, (296, 290) | 864 x 720, (432, 440) |
| faces: outside · rooms · leaves | 1719 · 257 · 11 | 1844 · 558 · 22 |
| schemes (default first) | rescue-red, harbour-white, pilot-black, gulf-blue, fog-grey | harbour-red, coal-black, moss-green, gulf-blue |

**The third hull of the brief, the buoy tender, is not here.** It was not started: the first two were finished first,
as the brief orders, and the tender was left out rather than handed over half made.

## What is here

```
README.md                      this file
hull-rigs/                     the two rigs (source of record)
gameplay/                      the two walk files, written by checks/hull-walk.mjs from the rigs
checks/hull-walk.mjs           the walk writer        (a copy of tools/rig-recipes/hull-walk.mjs; diff below)
checks/hull-layout-check.mjs   the layout checker     (a copy of tools/rig-recipes/hull-layout-check.mjs; no change)
checks/extra-checks.mjs        the art rules the layout checker does not hold (palette, dither, stray pixels, cell, ramps)
checks/palette-additions.json  the tones that are on neither the master palette nor a fleet ramp, each with its reason
checks/proofs.mjs              paints every proof sheet into proofs/ (PNG through node:zlib)
proofs/                        the sheets: each at 1x and again at four times, nearest neighbour (-4x)
SHA256SUMS.txt                 LF sha256 of every text file here
```

## How to run

From the repository's root, on plain Node 16 or later (no packages, no network):

```
node docs/art/rigs/new-hulls-harbour-kit/checks/hull-walk.mjs --write     # write the walk files from the rigs
node docs/art/rigs/new-hulls-harbour-kit/checks/hull-walk.mjs             # byte for byte: prints "same" twice
node docs/art/rigs/new-hulls-harbour-kit/checks/hull-layout-check.mjs     # 34 checks a hull
node docs/art/rigs/new-hulls-harbour-kit/checks/extra-checks.mjs          # 7 checks a hull
node docs/art/rigs/new-hulls-harbour-kit/checks/proofs.mjs                # every sheet (some minutes: the -4x sheets are large)
```

The checks read three things outside this folder and change none of them: the character rig and the flotation
table (the layout checker's own reads), and the master palette and three fleet rigs (the extra checks' palette
list). The proofs read the five fleet rigs of the line-up.

## Met and not met

Met, on Node:

- Both hulls: `hull-layout-check.mjs` all 34 lines PASS (68 of 68). The flotation table has no row for either, as
  expected; the checker says so on line B5.
- Both hulls: `extra-checks.mjs` all 7 lines PASS (14 of 14): every tone on a list, no dither, hull ramps 9 to 11
  of 16 and room ramps 11 to 12 of 24, no single isolated pixel in 144 pictures, nothing on the cell's border
  (smallest margin 28 px lifeboat, 20 px tug, over every heading, rock frame, state end and scheme).
- The walk files are written by the rig and rewrite byte for byte.
- Character fit (rig 10.3, 30 builds): every walk, stand, door, stair, ladder, washboard, berth and seated-helm line
  is 30 of 30 on both hulls. The lines at 0 of 30 are the ones every fleet hull waits on (standing helm, coming
  aboard from the water, sitting as a passenger): clips that do not exist yet.
- One view, 32 px to the metre, flat stepped tones (every paint `dith` 0; `BAYER` is still exported), no keyline, no
  outline, no name, crest, lettering or number on either hull.
- Two to four schemes and a default on each hull.
- Every proof sheet of the brief for both hulls, at 1x and at -4x, looked at; what was fixed is listed below.

Not met, or met with a caveat:

- **The buoy tender is not made.**
- **Single pixels.** The rasterizer the fleet shares leaves lone pixels (1627 over the lifeboat's eight headings,
  1962 over the tug's, before any cleaning; the fleet's own rigs are the same). These two rigs end their painter with
  `tidy()`, which gives a lone pixel its neighbours' colour, so their pictures have none. That cleans `render()` and
  `renderCut()` only. If the engine draws the mesh rather than these pictures, it will not get `tidy()`; whether
  lone pixels appear there could not be seen without the editor.
- **Wear** is not added to either hull. No wear layer, no wear scheme.
- **Night** sheets are skipped: the rigs paint no time of day (no option of `render` changes with the hour; the
  lamps are anchors for the engine's lights). Confirmed by reading the painter.
- **The tug's rooms are the side dragger's**, value for value, moved 8.6 m forward and to the tug's deck height,
  with the crew cabin's sole 0.30 m lower and a head added. They fit and read, but the mess, the wheelhouse and the
  berths are not new drawing.
- **The tug's head** is a closed cubicle with a door drawn on it. Nobody walks in; it is in `_excluded`.
- **The tug's fire monitor** is fixed, trained ahead. It has no state and no interact.
- **The tug's bow pudding and tyres** are drawn; "pushing" has no state. The tow points say where she lands.
- **The lifeboat's searchlight** turns (state `searchlight`), but the head is some ten pixels across: its aim is
  hard to read at 1x beside the dark seats of the upper station.
- **The underwater hull** shows in every sheet, the tow pictures too: the rigs paint no water.

## Proof sheets

| sheet | lifeboat | tug |
|---|---|---|
| eight headings, default scheme | `proofs/lifeboat-headings.png` | `proofs/tug-headings.png` |
| every scheme at SE | `proofs/lifeboat-schemes.png` | `proofs/tug-schemes.png` |
| gear states, each moving part at both ends | `proofs/lifeboat-gear.png` | `proofs/tug-gear.png` |
| deck plan in metres, from the walk file | `proofs/lifeboat-deckplan.png` | `proofs/tug-deckplan.png` |
| cutaway: every key at SE and NW, the main room at eight headings | `proofs/lifeboat-cutaway.png` | `proofs/tug-cutaway.png` |
| silhouette line-up, colour and solid black | `proofs/lineup.png` | (the same sheet) |
| tow picture | `proofs/tow.png` (left: towing the Cape Islander) | `proofs/tow.png` (right: alongside the side dragger) |

Each has a `-4x` twin. Fixed after looking at them at 1x:

- lifeboat: the archway between cabin and bridge was 1.48 m high and only 3 of 30 builds passed it; the bridge sole
  was lowered and the cabin roof raised (now 1.90 m, 30 of 30);
- lifeboat: the lifering vanished into the white house (it was half white): it is all orange now, in two shades;
- lifeboat: a red speck where the bow band and the topsides fought for the same depth: the band stands further off;
- lifeboat: the searchlight was a pale round drum whose turning could not be seen: a dark barrel with a bright lens;
- both: two lone pixels could trade colours for ever in `tidy()`; it works in place now and ends;
- tug: 12 of 30 builds could stand in the crew cabin (1.65 m); the sole was lowered to give 1.95 m (30 of 30);
- tug: the funnel read as a stovepipe: wider, taller, more rake, a deeper band;
- tug: the towing hook's swing could not be seen: a longer, lighter arm;
- tug: two of the first schemes mixed to tones the fleet does not carry; they were replaced by fleet colours;
- sheets: the tow line and the hook are shown from NW and the searchlight from SW, where they can be seen.

In the line-up the boats stand on one baseline, the lowest painted row of each: the three small fleet rigs publish no
waterline, so the keels are level, not the waterlines. In the tow picture the Cape Islander's height beside the
lifeboat is set by eye for the same reason, and the line between the two boats is drawn by the sheet, not by a rig.

## Palette additions

Every tone either hull paints is on the master palette (`Assets/_Project/Art/Palette/HiddenHarbours-Master.gpl`), in
a fleet ramp (every colour written in, or mixed by, `sideDraggerIsoRig.js`, `sternTrawlerIsoRig.js` and
`cruiserIsoRig.js`), or on this list (`checks/palette-additions.json` is the same list for the check). The tug adds
none. The lifeboat adds five ramps, 32 tones, all mixed by the fleet's own ramp mixer with its chroma cap:

| ramp | tones | from | where | why |
|---|---|---|---|---|
| rescue red | `#640624 #761d2f #852d36 #933b3c #a04942 #b56053 #db8c7b` | master buoy red `#c0392b`, seven steps | the red topsides (scheme rescue-red) | the fleet has oxide reds and no topside red that reads as a service boat; the capped mix is duller than the buoy red, which stays for markings |
| rescue red, short | `#640724 #7b2330 #8e3739 #a04a42 #b86658 #d98d7c` | `#c0392b`, six steps | the bow band and rail cap of scheme harbour-white | a marking, the same red at the band's length |
| pilot yellow | `#636007 #8b7c01 #ae9331 #cfaa50 #e6be6e #f3d08a` | `#e8b23a`, six steps | band, mast and posts of scheme pilot-black | the fleet's buff is too pale to mark a black hull |
| fog grey | `#2f3b41 #3f4a50 #4c585e #59656b #657177 #7a868b #9fabb0` | `#6e7a80`, seven steps | the topsides of scheme fog-grey | a cool mid grey between the fleet's steel and its near-black |
| signal orange | `#802918 #9b472a #b26039 #c67948 #da9360 #efaf81` | `#e07b27`, six steps | the bow band and rail cap of scheme fog-grey | a marking only, on no surface |

## The copied tools, against their originals

`checks/hull-layout-check.mjs` is `tools/rig-recipes/hull-layout-check.mjs` byte for byte (it imports
`./hull-walk.mjs`, so it reads this folder's copy).

`checks/hull-walk.mjs` against `tools/rig-recipes/hull-walk.mjs` (`diff original copy`); `WRITER` and `CHECKER` are
unchanged:

```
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
>   { rig: 'lifeboatIsoRig.js', sym: 'LifeboatIso', hull: 'coast_guard_lifeboat' },
>   { rig: 'harbourTugIsoRig.js', sym: 'HarbourTugIso', hull: 'harbour_tug' },
53,54c46,47
< export const rigPath = (boat) => path.join(ROOT, 'docs/art/rigs', boat.rig);
< export const walkPath = (boat) => path.join(ROOT, 'docs/art/rigs/gameplay', boat.rig.replace(/\.js$/, '') + '.' + boat.hull + '.walk.json');
---
> export const rigPath = (boat) => path.join(ROOT, 'docs/art/rigs/new-hulls-harbour-kit/hull-rigs', boat.rig);
> export const walkPath = (boat) => path.join(ROOT, 'docs/art/rigs/new-hulls-harbour-kit/gameplay', boat.rig.replace(/\.js$/, '') + '.' + boat.hull + '.walk.json');
```

## The hulls

Both are built from `docs/art/rigs/sideDraggerIsoRig.js`. Copied value for value into each: the paint mixer, the
hull loft, the solids, the tags, the leaf, the rasterizer and painter, the cut renderer and the walk helpers. Two
things differ from the template on purpose: every paint's `dith` is 0, and the painter ends with `tidy()`.

### Rescue lifeboat (`coast_guard_lifeboat`)

- 14.0 m on the hull, 14.6 m over all with the raked stem; beam 4.3 m; DWL 1.40 m, set to the brief's draught (the
  keel is z 0, so the waterline is 1.40 m up). The boot top is painted to 0.14 m over it.
- Levels: main deck 2.35 m (open); survivors' cabin, sole 2.37, ceiling 4.46 (level `house`); enclosed bridge, sole
  2.55, ceiling 4.76 (level `bridge`); raised foredeck, 2.757 at the break, on the sheer (level `foredeck`); the open
  upper station on the bridge roof at 4.88 and the cabin roof at 4.58 (level `top`).
- Rooms: the survivors' cabin (a bench down each side, blankets, a stretcher, the first-aid locker) and the bridge
  (console, wheel, helm chair, a settee for two). One step up between them through an open archway.
- Doors: `cabin_door`, 0.80 x 1.87 m, in the cabin's aft wall, hinged to port, swinging aft.
- Cutaway keys: `deck`, `house`, `bridge`. Level `top` lifts under both rooms' keys.
- Moving parts: `tow` 0..1 (the line on its reel, or over the towing post, through the stern lead and astern),
  `searchlight` in degrees, `doorOpen` 0..1.
- Fourteen walk areas: after deck, the recovery well (0.30 m down, 0.65 m over the water, open to the sea), both
  side decks, three steps up each to the foredeck, the foredeck, the doorway, the cabin, the step to the bridge, the
  bridge, the ladder to the cabin roof, the roof, the upper station.
- Interacts: helm, upper helm, cabin door, towing post, recovery well, searchlight, towing bitt. Seven cleats.
- Markings: one raked band on each bow and a narrow stripe behind it. No name, crest, lettering or number.
- Ramps: 9 to 11 on the hull by scheme, 11 in the rooms.

### Harbour tug (`harbour_tug`)

- 21.2 m on the hull, 22.0 m over all; beam 8.0 m; DWL 3.00 m, set to the brief's draught. Deck 3.90 m: 0.90 m of
  freeboard aft behind a 0.95 m bulwark.
- Levels: main deck 3.90 (open); the mess and galley, sole 3.92, ceiling 6.29 (`house`); the wheelhouse on the boat
  deck, sole 6.43, ceiling 8.39 (`bridge`); the crew's cabin and the head under the house, sole 1.85, ceiling 3.80
  (`below`); the fo'c'sle head, 5.034 at the break (`foredeck`); the wheelhouse top 8.51 (`top`, not walked).
- Rooms: mess and galley, wheelhouse (glazed front, both sides and aft), crew's cabin with four berths, the head.
- Doors: `house_door` 0.90 x 1.95 m in the house's aft wall; `wheelhouse_door` 0.65 x 1.84 m in the wheelhouse's
  aft wall onto the boat deck. Both hinge and swing aft. Stairs inside: thirteen treads up, ten down.
- Cutaway keys: `deck`, `house`, `bridge`, `below`.
- Moving parts: `tow` 0..1 (the line on the winch, or over the towing bow, through the stern lead and astern),
  `hook` -1..1 (the towing hook swings 50 degrees either way on its post), `doorOpen` 0..1 (both leaves).
- Fifteen walk areas: the towing deck, both side decks, the passage before the house, six steps up each side to the
  fo'c'sle head, the fo'c'sle head, the house doorway, the mess, both stairs, the wheelhouse, its doorway, the boat
  deck, the crew's cabin.
- Interacts: helm, both doors, four berths, towing winch, towing hook, capstan, windlass. Six double bollards and
  the capstan in `cleats`.
- On deck: the rope pudding round the stem, six tyres a side, the towing winch, the hook on its post, the towing
  bow from rail to rail (2.05 m clear, walked under), the capstan, two cowl vents, the funnel on the boat deck, the
  fire monitor, the searchlight and the radar on the wheelhouse top, the windlass forward.
- Ramps: 10 to 11 on the hull by scheme, 12 in the rooms.

## Import list (for the local team; nothing below has been done)

1. Move the rigs: `hull-rigs/lifeboatIsoRig.js` and `hull-rigs/harbourTugIsoRig.js` to `docs/art/rigs/`.
2. Add one row each to `BOATS` in `tools/rig-recipes/hull-walk.mjs`:
   ```
   { rig: 'lifeboatIsoRig.js', sym: 'LifeboatIso', hull: 'coast_guard_lifeboat' },
   { rig: 'harbourTugIsoRig.js', sym: 'HarbourTugIso', hull: 'harbour_tug' },
   ```
   then run `node tools/rig-recipes/hull-walk.mjs --write`. It writes the walk files into
   `docs/art/rigs/gameplay/`; they should come out byte for byte the ones in `gameplay/` here (the rig's sha is in
   them, and the rig does not change by moving). Then `node tools/rig-recipes/hull-layout-check.mjs`.
3. Flotation table (`Assets/Tests/EditMode/RigBaking/FleetFlotationTableTests.cs`): one row each,
   `coast_guard_lifeboat` at DWL 1.40 and `harbour_tug` at DWL 3.00. The checker's line B5 names this.
4. Defs to make, one file each, ids not yet used anywhere in the repository:
   - `boat.coast_guard_lifeboat`: a BoatDef, with its hull mesh asset baked from `LifeboatIso`
     (`coast_guard_lifeboat`), resting draught 1.40 m, crew 4, no berths.
   - `boat.harbour_tug`: a BoatDef, with its hull mesh asset baked from `HarbourTugIso` (`harbour_tug`), resting
     draught 3.00 m, crew 3 to 4, four berths.
   - `boat.buoy_tender` is not needed yet: there is no rig for it.
5. Tow points, in each walk file under `anchors.tow`, with a note in the file saying how the line leads:
   - lifeboat: `post` (made fast), `reel`, `sternLead`, `streamEnd` (where the rig's own streamed line meets the
     water), and `bitt` with `bowLead` for when she is the one towed;
   - tug: `winch`, `hook`, `bow` (the towing bow's crown), `sternLead`, `streamEnd`, `bowLead`, `pudding`; her
     fenders are under `anchors.fenders`.
   What a tow needs that neither rig gives: the line between two boats. Each rig only streams its own line to the
   water at `streamEnd` (state `tow`). A rope from the tug's or the lifeboat's `sternLead` to the other boat's bow
   point has to be drawn by the game, and the towed boat needs a bow point of its own (the fleet rigs have a
   painter or stem anchor; it was not checked for every hull).
6. Helm consoles: both helms are the cruiser's seated fit, 30 of 30. The lifeboat has two (`helm` on the bridge and
   `upper_helm` in the open, `anchors.upperStation`); only the lower wheel is a part. Wishes: a steer state for the
   wheels, engine levers that move, and for the tug a standing helm once the standing clip exists.
7. Nothing in `Assets/`, `tools/`, `.gitattributes` or any existing rig or kit was touched. The PNGs are under the
   `*.png` Git LFS rule.

## What still reads wrong

- Lifeboat: the searchlight's aim (small, and dark against dark). The upper station is busy at 1x: two seats, a
  console, a dodger and a rail in some forty pixels.
- Lifeboat: the recovery well is a notch in the starboard side; from port headings nothing shows it.
- Tug: the hook is a small dark shape between the winch and the towing bow; its swing reads at NW, less elsewhere.
- Tug: the tyres are dark rings on a dark strake; on the coal-black scheme they nearly vanish.
- Tug: the pudding reads as pale blocks, more a buff collar than laid rope.
- Tug: her rooms are the dragger's, so her wheelhouse is the dragger's size on a beamier boat; the house looks
  narrow on an 8 m deck from above.
- Both: with the whole underwater hull drawn, the tug looks deeper than she is long. That is the draught the brief
  asks for; afloat only 0.9 to 1.8 m of side shows.

## Questions for the project lead

1. **Rescue colours and markings.** (a) red hull, white band, white house, as drawn (recommended: it reads as a
   rescue boat at a glance and uses no real agency's livery); (b) white hull with a red band (scheme
   harbour-white); (c) a house colour of the game's own. No name, crest or number is on her in any case.
2. **The lifeboat's size.** (a) 14.6 m as drawn (recommended: a little longer than the Cape Islander, clearly
   smaller than the dragger); (b) a 10 m inshore boat instead; (c) 17 m.
3. **The tug's size.** (a) 22 m by 8 m as drawn (recommended); (b) a 16 m harbour launch-tug, which would sit
   better beside the 12 m boats in a small harbour.
4. **Is the tug ownable later?** (a) a service boat only, crewed by the harbour (recommended for now: she has no
   hold and no fishing gear, so nothing to balance); (b) ownable late, for towing contracts.
5. **Is the buoy tender wanted before late game?** (a) no: make her when buoy work is on the roadmap
   (recommended; she is not started); (b) yes: she is the next hull to draw.
6. **Which moving parts animate in the game?** (a) doors and the tow line only (recommended first step); (b) also
   the tug's hook and the lifeboat's searchlight; (c) also a trainable fire monitor, which needs a new state.

## What could not be verified without the editor

- That either rig bakes: the mesh bake, the atlas, the import settings, the hull mesh asset.
- That the cutaway behaves in the engine as `renderCut` shows it (which levels lift, and when).
- That the walk areas, doors, stairs and ladder walk in play as the checker's ramp model says.
- Whether lone pixels show in the engine's own drawing of the mesh (see "Single pixels").
- The flotation rows: the DWLs are the brief's draughts, not a measured float.
- Frame rate and draw calls with either hull in a scene.
