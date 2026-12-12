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
| waterline (DWL) | 1.40 m over the keel | 1.60 m over the keel (drawn shallow, see below) |
| crew · berths | 4 · none (seats for survivors) | 3 to 4 · 4 |
| cell (W x H, pivot) | 592 x 496, (296, 290) | 864 x 720, (432, 440) |
| faces: outside · rooms · leaves | 1470 · 257 · 11 | 1712 · 599 · 22 |
| schemes (default first) | rescue-red, harbour-white, pilot-black, gulf-blue, fog-grey | harbour-red, coal-black, moss-green, gulf-blue |

**The third hull of the brief, the buoy tender, is not here**, and by the review's decision it is not to be started
in this change.

## Second pass: what the review asked for, and what was done

1. **The tug has her own house.** A low deckhouse 4.6 m wide (of the 7.0 m between her bulwarks) from 1.6 m abaft
   amidships to the break of the fo'c'sle, a high wheelhouse 3.7 m wide on its forward part glazed all round in tall
   panes (five ahead, three a side, three aft), a boat deck abaft it with a funnel 1.7 m across and 4.7 m high.
   The three rooms are laid out for this house; none of the side dragger's room values remain. In solid black
   (`proofs/lineup.png`) the funnel and the wheelhouse stand over the hull.
2. **Tug galley and head.** The `galley` interact (action `cook`) is back, at the range on the mess's forward wall.
   The head is a room in the crew cabin's starboard after corner behind an open doorway: two walk areas
   (`head_doorway`, `head`), 30 of 30 builds stand in both. Its partitions are drawn to 1.25 m so the room is seen
   into under the cutaway.
3. **Lone pixels, in the shapes.** Raw counts over the eight headings fell from 1627 to 1041 (lifeboat) and from
   1962 to 1059 (tug; 1094 after the third pass, 1092 after the fourth; lifeboat 1036 after the fourth). See "Single pixels" for what was changed, what `tidy()` reaches, and what is left.
4. **Tug underwater form.** A round bilge, a forefoot cut away and rounding up into the stem, a run rising aft from
   amidships to a counter that tucks to the waterline. 1.60 m of her is drawn under the waterline amidships (it was
   3.00 m); the 25 m side dragger draws 1.10 m. She is not drawn to a tug's true draught: see "Not met".
5. **Lifeboat colour.** The default hull is the fleet's own dull hull red (`#8a3a2b`, the tug's). The bright rescue
   red is the raked bow band alone, between two white edges. The rail cap is white. One palette ramp fewer.
6. **Small.** Tug hook: a 1.10 m arm, heavier, on a thicker post. Tyres: worn grey rubber in two tones, which show
   on the black scheme. Pudding: three rope strands laid fore and aft, seized every third of its length, a fringe
   of tails under it. Lifeboat: the upper station's windscreen, its frame and the horn are gone (a plain dodger);
   every rail on both hulls is stanchions and one top rail, no mid rail.

## Third pass: a raised wheelhouse

- **The tug's wheelhouse is raised 0.70 m** over the boat deck, with its own steps: fifteen treads up from the mess
  inside, and outside a landing at its door with four steps down to the boat deck (walk area `wheelhouse_steps`).
  The glazing is still all round, in the same tall panes. It is also 0.40 m longer aft (3.7 m wide, 3.7 m long).
  **Wheelhouse ceiling over the main deck: 4.49 m in the first pass, 4.60 m in the second, 5.30 m now; its sole
  2.53 m, 2.28 m, 2.98 m.** The profile steps up hull, deckhouse (2.26 m), wheelhouse top (5.42 m), funnel (7.36 m).
- A little more sheer forward: the stem head is 0.35 m higher, the bow shoulder 0.25 m.
- The funnel moved 0.37 m aft to clear the longer wheelhouse and is 0.40 m taller.
- Character fit, walk and checker re-run: 68 of 68, every stair and door 30 of 30. Raw lone pixels on the tug are
  now 1094 over the eight headings (61 178 118 166 132 158 101 180): the steps and their rail added a few.
- **Not done: a wash-station interact in the tug's head.** The head is a walk-in room with a basin drawn, but no
  interact was added: the walk files here use only actions the fleet already has, and a wash action is not one.

## Fourth pass: three fixes from the first game bake

The first bake of both hulls failed the cabin checks. Three changes, each in the rig's own `walk()` with the drawn
fitting moved to match, and the walk files written again by `checks/hull-walk.mjs --write`:

- **Tug, the pockets at the deckhouse corners.** The two cowl vents stood just abaft the house's corners. They now
  stand at the bulwarks, hard abaft the midship bollards, so each vent and its bollard make one block against the
  deck's edge. New holes in `towing_deck`: x +/-2.577 to +/-3.457, y -4.17 to -3.23 (they were x +/-1.36 to
  +/-2.24, y -2.72 to -1.78). Nothing stands between the house's aft wall line (y -1.91) and the winch (y -3.12).
- **Lifeboat, the cabin door.** The tow reel and the towing post moved 0.40 m aft: their hole in `aft_deck` is now
  x -0.65 to 0.65, y -5.94 to -4.48 (its forward edge was y -4.08), 1.08 m abaft the door sill. The vent moved from
  beside the door to the locker's after end (hole x -1.84 to -1.04, y -6.04 to -5.24, joined to the locker's), so
  the way from the door to the port side deck is open.
- **Lifeboat, the bridge floor.** The helm chair is cut out of `bridge_sole`'s outline; the area has no hole.
  Outline: (-0.37, -0.29) (0.79, -0.29) (0.79, -0.11) (-0.18, -0.11) (-0.18, 0.79) (-0.37, 0.79). The strip abaft
  the chair is 0.18 m wide and the one to port 0.19 m (walker's centre).
- Checks re-run: walks byte for byte, 68 of 68, 14 of 14, character fit unchanged. Raw lone pixels: lifeboat 1036
  (87 184 99 181 77 159 92 157), tug 1092 (59 180 118 164 136 154 101 180). All proof sheets repainted.
- The copies of these two rigs and walk files that the local team imported elsewhere in the repository are not
  touched by this change; they need importing again from this folder.

Settled by the review and followed: the drawn draught of 1.60 m stays; sizes stay (14.6 m and 22 m); the tug is a service boat, not player-owned; the
first parts to animate are the doors and the tow line (its anchors are in each walk file under `anchors.tow`).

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
  (smallest margin 28 px lifeboat, 21 px tug, over every heading, rock frame, state end and scheme).
- The walk files are written by the rig and rewrite byte for byte.
- Character fit (rig 10.3, 30 builds): every walk, stand, door, stair, ladder, washboard, berth and seated-helm line
  is 30 of 30 on both hulls. The lines at 0 of 30 are the ones every fleet hull waits on (standing helm, coming
  aboard from the water, sitting as a passenger): clips that do not exist yet.
- One view, 32 px to the metre, flat stepped tones (every paint `dith` 0; `BAYER` is still exported), no keyline, no
  outline, no name, crest, lettering or number on either hull.
- Two to four schemes and a default on each hull.
- Every proof sheet of the brief for both hulls, at 1x and at -4x, looked at; what was fixed is listed below.

Not met, or met with a caveat:

- **The buoy tender is not made** (settled: not in this change).
- **Single pixels.** `tidy()` is the last step of this file's own painter: it reaches the pictures `render()` and
  `renderCut()` return, which is every proof sheet, and nothing else. It does not touch `faceList()`,
  `interiorFaces()` or `doorFaces()`, so a mesh baked from them, drawn by the engine, gets none of it. What was
  done in the shapes instead, on both hulls: the bottom plate and the undersides of the roofs are gone (never seen
  from above; their edges speckled every silhouette); roof and boat-deck edges are 0.16 m deep, not 0.06; the
  rubbing strake runs up to the sheer and stands 0.12 to 0.16 m off (no hair of hull paint over it); window frames
  are 0.09 m; rails have no mid rail and are two pixels thick; freeing ports are taller; the tyres are two tones,
  not eight; the pudding's strands lie flush. Raw lone pixels, N NE E SE S SW W NW, before `tidy()`:
  lifeboat 87 184 99 181 77 159 92 157 (1036; was 1627), tug 59 180 118 164 136 154 101 180 (1092; was 1962).
  What is left is of two kinds. About a quarter comes from the fleet painter's edge pass (the far pixel at a depth
  step is darkened two tones; along a stepped diagonal that leaves single pixels). The rest are where a face's
  slanted edge crosses pixel rows on the four diagonal headings. Neither can be drawn out of the shapes; the
  fleet's own rigs carry the same. Whether the engine's drawing of the mesh shows them could not be seen without
  the editor.
- **The tug's draught is drawn, not true.** 1.60 m under the waterline, against a real tug's 3 m or so, to sit with
  a fleet whose 25 m dragger draws 1.10 m. `DWL` is 1.60; the flotation row should take that.
- **Wear** is not added to either hull. No wear layer, no wear scheme.
- **Night** sheets are skipped: the rigs paint no time of day (no option of `render` changes with the hour; the
  lamps are anchors for the engine's lights). Confirmed by reading the painter.
- **The tug's fire monitor** is fixed, trained ahead. It has no state and no interact.
- **The tug's bow pudding and tyres** are drawn; "pushing" has no state. The tow points say where she lands.
- **The lifeboat's searchlight** turns (state `searchlight`), but the head is some ten pixels across: its aim is
  hard to read at 1x.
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

Fixed in the second pass: see the section at the top.

In the line-up the boats stand on one baseline, the lowest painted row of each: the three small fleet rigs publish no
waterline, so the keels are level, not the waterlines. In the tow picture the Cape Islander's height beside the
lifeboat is set by eye for the same reason, and the line between the two boats is drawn by the sheet, not by a rig.

## Palette additions

Every tone either hull paints is on the master palette (`Assets/_Project/Art/Palette/HiddenHarbours-Master.gpl`), in
a fleet ramp (every colour written in, or mixed by, `sideDraggerIsoRig.js`, `sternTrawlerIsoRig.js` and
`cruiserIsoRig.js`), or on this list (`checks/palette-additions.json` is the same list for the check). The tug adds
none. The lifeboat adds four ramps, 25 tones, all mixed by the fleet's own ramp mixer with its chroma cap:

| ramp | tones | from | where | why |
|---|---|---|---|---|
| rescue red | `#640724 #7b2330 #8e3739 #a04a42 #b86658 #d98d7c` | master buoy red `#c0392b`, six steps | the raked bow band only (schemes rescue-red and harbour-white) | a marking: the fleet has oxide and hull reds but no bright red; kept to the band, as the review settled |
| pilot yellow | `#636007 #8b7c01 #ae9331 #cfaa50 #e6be6e #f3d08a` | `#e8b23a`, six steps | band, mast and posts of scheme pilot-black | the fleet's buff is too pale to mark a black hull |
| fog grey | `#2f3b41 #3f4a50 #4c585e #59656b #657177 #7a868b #9fabb0` | `#6e7a80`, seven steps | the topsides of scheme fog-grey | a cool mid grey between the fleet's steel and its near-black |
| signal orange | `#802918 #9b472a #b26039 #c67948 #da9360 #efaf81` | `#e07b27`, six steps | the bow band of scheme fog-grey | a marking only, on no surface |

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
  upper station (a plain dodger, a console, two seats, a low rail) on the bridge roof at 4.88 and the cabin roof at 4.58 (level `top`).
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
- Markings: one raked band on each bow, bright red between two white edges on the default scheme. No name, crest,
  lettering or number.
- Ramps: 10 to 11 on the hull by scheme, 11 in the rooms.

### Harbour tug (`harbour_tug`)

- 21.2 m on the hull, 22.0 m over all; beam 8.0 m; DWL 1.60 m. Deck 2.50 m: 0.90 m of freeboard aft behind a
  0.85 m bulwark. Round bilge, cut-away forefoot, a run rising to a tucked counter.
- Levels: main deck 2.50 (open); the mess and galley, sole 2.52, ceiling 4.64 (`house`); the raised wheelhouse,
  0.70 m over the boat deck (4.76), sole 5.48, ceiling 7.80 (`bridge`); the crew's cabin and the head under the house, sole 0.45, ceiling 2.40
  (`below`); the fo'c'sle head, 3.635 at the break (`foredeck`); the wheelhouse top 7.92 (`top`, not walked).
- The house is hers: a deckhouse 4.6 m wide and 6.3 m long whose front stands on the break, a wheelhouse 3.7 m wide
  and 2.4 m high inside, raised 0.70 m, on its forward part, the funnel on the boat deck abaft it.
- Rooms, laid out for this house: the mess and galley (a lobby between two oilskin lockers, the stair up to port,
  the stair down to starboard, the range and counters forward and to port, the table and settee to starboard);
  the wheelhouse (console across the front, wheel and chair a little to starboard, chart table, the stair's well
  to port); the crew's cabin (four berths athwartships to port, lockers, the stair's foot); the head.
- Doors: `house_door` 0.90 x 1.93 m in the house's aft wall; `wheelhouse_door` 0.70 x 1.87 m in the wheelhouse's
  aft wall onto its landing. Both hinge and swing aft. Stairs inside: fifteen treads up, ten down; four steps
  outside from the landing to the boat deck.
- Cutaway keys: `deck`, `house`, `bridge`, `below`.
- Moving parts: `tow` 0..1 (the line on the winch, or over the towing bow, through the stern lead and astern),
  `hook` -1..1 (the towing hook swings 50 degrees either way on its post), `doorOpen` 0..1 (both leaves).
- Nineteen walk areas (the fo'c'sle head is three pieces on the sheer): the towing deck, both side decks (each ends at its stair; the house's front is on the break,
  so there is no way across before it), six steps up each side to the fo'c'sle head, the fo'c'sle head, the house
  doorway, the mess, both stairs, the wheelhouse, its doorway, its steps, the boat deck, the crew's cabin, the head's doorway,
  the head.
- Interacts: helm, both doors, `galley` (cook), four berths, towing winch, towing hook, capstan, windlass. Six
  double bollards and the capstan in `cleats`.
- On deck: the rope pudding round the stem, six tyres a side, the towing winch, the hook on its post, the towing
  bow from rail to rail (2.05 m clear, walked under), the capstan, two cowl vents at the bulwarks abaft the midship bollards, the funnel on the boat deck, the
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
   `coast_guard_lifeboat` at DWL 1.40 and `harbour_tug` at DWL 1.60. The checker's line B5 names this.
4. Defs to make, one file each, ids not yet used anywhere in the repository:
   - `boat.coast_guard_lifeboat`: a BoatDef, with its hull mesh asset baked from `LifeboatIso`
     (`coast_guard_lifeboat`), resting draught 1.40 m, crew 4, no berths.
   - `boat.harbour_tug`: a BoatDef, with its hull mesh asset baked from `HarbourTugIso` (`harbour_tug`), resting
     draught 1.60 m, crew 3 to 4, four berths. A service boat: not for sale to the player.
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

- Lifeboat: the searchlight's aim (small). The recovery well is a notch in the starboard side; from port headings
  nothing shows it.
- Lifeboat: red band on red hull is a quieter marking than the white band was; the two white edges carry it.
- Tug: the side decks are 0.76 m wide beside the house and end at the fo'c'sle stairs; the walker's strip up each
  stair is narrow (0.14 m of centre line travel across).
- Tug: from SE and SW the low deckhouse hides behind the bulwark; the wheelhouse and funnel carry the read.
- Both: the whole underwater hull is drawn; the rigs paint no water.

## Questions still open

1. **Is the buoy tender wanted before late game?** (a) no: make her when buoy work is on the roadmap
   (recommended); (b) yes: she is the next hull to draw, in a change of her own.
2. **After doors and the tow line, which parts animate?** (a) the tug's hook and the lifeboat's searchlight
   (recommended: both already have states); (b) also a trainable fire monitor, which needs a new state.
3. **The tug's drawn draught.** (a) 1.60 m as drawn (recommended: it sits with the fleet); (b) deeper, if the game
   masks the underbody at the waterline and a truer side is wanted in dry dock or aground.

## What could not be verified without the editor

- That either rig bakes: the mesh bake, the atlas, the import settings, the hull mesh asset.
- That the cutaway behaves in the engine as `renderCut` shows it (which levels lift, and when).
- That the walk areas, doors, stairs and ladder walk in play as the checker's ramp model says.
- Whether lone pixels show in the engine's own drawing of the mesh (see "Single pixels").
- The flotation rows: the lifeboat's DWL is the brief's draught and the tug's is a drawn one; neither is a measured float.
- Frame rate and draw calls with either hull in a scene.
