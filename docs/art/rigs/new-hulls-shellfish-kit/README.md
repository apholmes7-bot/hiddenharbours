# New hulls: the shellfish and lease kit

Three new boat hulls as rig source, each on the hull layout contract (`docs/art/hull-layout-spec.md`), each with
its walk file, its proof sheets and its checks. Nothing outside this folder is changed. Nothing here is wired
into the game: the import list at the end says what the intake has to do.

Unity was not run. Every check below is plain Node, no packages, no network.

| Hull | Rig | Global | Hull id | Kind | LOA x beam | DWL |
|------|-----|--------|---------|------|-----------|-----|
| Mussel boat | `hull-rigs/musselBoatIsoRig.js` | `MusselBoatIso` | `mussel_boat` | cabin | 10.5 m x 4.5 m | 0.45 m |
| Oyster tonging skiff | `hull-rigs/oysterSkiffIsoRig.js` | `OysterSkiffIso` | `oyster_skiff` | open | 5.5 m x 2.0 m | 0.15 m |
| Lease work scow | `hull-rigs/leaseScowIsoRig.js` | `LeaseScowIso` | `lease_scow` | open | 8.0 m x 3.0 m | 0.30 m |

## What is here

```
README.md
hull-rigs/   musselBoatIsoRig.js  oysterSkiffIsoRig.js  leaseScowIsoRig.js
gameplay/    <rig stem>.<hull id>.walk.json   (written by checks/hull-walk.mjs, never by hand)
checks/      hull-walk.mjs          copy of tools/rig-recipes/hull-walk.mjs (diff below)
             hull-layout-check.mjs  copy of tools/rig-recipes/hull-layout-check.mjs (byte-identical)
             boat-wear.mjs          copy of tools/rig-recipes/boat-wear.mjs (diff below)
             extra-checks.mjs       tones, flat paint, isolated pixels, cell border, ramp counts, no keyline
             proofs.mjs             the proof sheets; PNG through Node zlib
proofs/      every sheet at 1x and at -4x
SHA256SUMS.txt   LF sha256 of every text file here
```

## How to run

From the repository root:

```
node docs/art/rigs/new-hulls-shellfish-kit/checks/hull-walk.mjs --write     # writes the three walk files
node docs/art/rigs/new-hulls-shellfish-kit/checks/hull-walk.mjs             # must say "same" three times
node docs/art/rigs/new-hulls-shellfish-kit/checks/hull-layout-check.mjs     # 34 + 32 + 32 checks
node docs/art/rigs/new-hulls-shellfish-kit/checks/extra-checks.mjs          # 6 checks a hull
node docs/art/rigs/new-hulls-shellfish-kit/checks/boat-wear.mjs             # the wear model (also runs the dory as the reference)
node docs/art/rigs/new-hulls-shellfish-kit/checks/proofs.mjs                # rewrites proofs/ (about two minutes)
```

`--hull <id>` narrows the first four to one hull; `--boat <id>` narrows the wear tool.

## What is met

- Hull layout checker: mussel boat 34 of 34, oyster skiff 32 of 32, lease scow 32 of 32. The flotation line
  says each hull has no row yet, as expected.
- The walk files regenerate byte for byte.
- Extra checks, 6 of 6 a hull: every tone is on the master palette or a fleet ramp (no additions); no paint
  dithers; no isolated single pixel at any heading, in any state, in any cutaway; no opaque pixel on the cell
  border at any heading, rock frame or state; ramps hull + room 12 + 9, 12 + 0, 10 + 0 at most; no keyline.
  The isolated-pixel line is true of the rig's own pictures only; see "The tidy pass" below.
- Wear on all three hulls: the shared wear block is byte-identical to the dory's; slots 16, 15, 15 of 16;
  the clean condition moves no pixel; every table tone is on the pool; every mark holds a 3 x 3 core at all
  eight headings; the silhouette does not change; every step reads at SE.
- `boat-wear.mjs --base main` cannot run on these hulls: it asks git for the rig as it is on `main`, and the
  rigs are new, so it stops with "exists on disk, but not in 'main'". That is reported, not forced. Its job
  (the render without wear is unchanged from the base) has no base to compare against here.
- Proofs per hull: eight headings; every scheme at SE; gear states at both ends (the scow's sheet also
  shows her deck loaded, half laid and all laid); the deck plan drawn from the
  walk file with labels and a scale bar; wear, cleanest and worst at eight headings and one row a track at SE.
  The mussel boat also has the cutaway: every key at SE and NW, and the wheelhouse key at all eight headings.
  One silhouette line-up for all: dory, punt, console skiff, 12 m lobster boat, Cape Islander and the three
  new hulls at 1x, SE, one baseline, mid-grey ground, a colour row and a solid black row.
- Night: these rigs do not render time of day and none has a lamp option, so there is no night sheet. The
  mussel boat publishes her four nav lamp mounts (`navMounts`, `anchors.nav`).

## What the first review changed

1. **Oyster skiff, redrawn.** She read as the punt or the dory. Now: the beam is carried forward to a blunt,
   wide V and a flat stem 0.68 m across; the sheer is flat (0.54 to 0.57 m); the floor is wide and flat. The
   culling board is a board, not a thwart: it sits on chocks 0.10 m above the gunwales, with a 0.09 m lip
   on four sides, in scrubbed pine.
2. **Lone pixels, fixed in the shapes where they could be.** See "The tidy pass" below for what is left.
3. **Tongs at work** no longer stand upright. The shafts cross at the pin and lean outboard over the
   starboard side, from the hands inboard down to the water. `tongs` under 0.5 is still the racked state.
4. **Lease scow, welded plate.** No planks and no wood material: a flat plate deck, a grey painted coaming,
   schemes lease-grey, bare-alloy, oxide-red, spruce-green, safety-yellow. The bow is a tall square apron
   with two push knees and the roller; the stern is a low plumb transom with the outboard. They differ at SE.
5. **Mussel boat.** The bulk bags are soft white bags with four lifting loops. The knuckle boom carries two
   rams (dark barrel, bright rod). The wheelhouse door moved to the port end of the aft wall, hinged on the
   port jamb, painted the rail's colour, swinging 170 degrees to lie back along the house; a dark doorway
   shows when it is open. Open against shut, the picture moves 791 px at SE and 1468 px at NW.
6. **Skiff crates** are wooden oyster crates in pine, not tote tones.
7. **Lease scow cargo is stateful.** `anchorsLaid`, `buoysLaid`, `socksLaid`, each 0..1: the share already
   laid. 0 is the loaded deck (four anchors, two bundles, two full reels); 1 is none left, the reel drums
   bare. The skiff's cargo stays fixed.

## What the first bake changed

The first bake of the oyster skiff found 16 vertices of her inside planking under the waterline baked as
outside surface, so the sea would draw inside her as she rocks. The cause was in the rig: her bottom was
drawn in 3 cm under the chine (a lone-pixel fix from the review), which left a slot along each chine. Through
it the inside planking could be seen from below, and under the bow deck, where there are no bottom boards,
its inboard face too. Fixed in `oysterSkiffIsoRig.js`:

- the bottom runs out to the chine again, with no slot (her lone-pixel count rose a little; the table below
  has the new numbers);
- the inside planking stops at the bow deck's bulkhead: nothing under that deck is ever seen;
- its after edge stands 6 mm off the transom's plane, as the punt's does.

Not verified in the bake: the bake was not run here. A ray test in plain Node, written for this fix, finds no
inside-planking face on any of the three hulls that can be seen from below the horizon (before the fix it
found 42 on the skiff). It is a stand-in, not the game's classifier; the skiff has to be baked again to
confirm. The mussel boat and the scow keep their 3 cm bottom inset: they have a deck over the bilge, and the
scow baked clean.

## The tidy pass: what it does and what it does not reach

Each rig ends its own painter with a pass that gives a lone pixel (an opaque pixel no neighbour of which has
its tone) the tone most of its neighbours have. `render(dir, { tidy: false })` turns it off.

- **It reaches** every picture the rig paints itself: `render`, `renderCut`, and so every proof sheet here and
  check X3.
- **It does not reach the game.** The game draws a mesh baked from the rig's faces and rasterises it itself.
  That path never runs the rig's painter, so it never runs this pass. The proofs are cleaner than the baked
  hull will be.
- **What was done at the source.** Thin tubes (half-width 3.6 cm or less) take one tone all round; totes and
  crates are one plain block each, without a 2 cm rim; on the mussel boat and the scow the bottom's faces
  are drawn in 3 cm under the chine so they do not peep past the topsides (not on the skiff: see "What the
  first bake changed"); the scow's planks are gone.
- **What is left, tidy off, default scheme, lone pixels per heading N..NW** (`extra-checks.mjs` prints this as
  the line `INFO X3b`; it is a count, not a pass):

  | Hull | Now | At review |
  |------|-----|-----------|
  | Mussel boat | 16 104 28 82 96 99 38 115 | 20 to 141 |
  | Oyster skiff | 25 54 11 65 22 72 13 49 | 13 to 87 |
  | Lease scow | 13 33 23 53 23 52 40 49 | 19 to 101 |

  What is left is mostly the corner tips of boxes and the ends of thin parts, where a face covers one pixel
  at that heading. For scale, the same count on fleet rigs on `main`, which have no such pass: dory 148 to
  217, punt 144 to 413, express cruiser 105 to 312, side dragger 468 to 898, 12 m lobster boat 1328 to 2741.
- The depth-edge darkening can be turned off the same way (`{ edge: false }`) to see the faces' own tones.

## What is not met, or reads wrong

- Lone pixels are not zero at the source (the section above). Zero in the baked hull would need the bake to
  run a like pass, or more redrawing.
- The oyster skiff's tongs, at work, are drawn down to the water. The heads are on the bottom, under the
  water, and are not drawn. If the game wants them seen through the water, that is new art.
- At SE the skiff's working tongs lean away from the camera (they work over the starboard side; SE shows
  the port side), so they read as shafts rising behind the boat. They read best from N round to SW.
- The oyster skiff's topsides are low, so her scum line and scuffs are 3 to 4 px tall. They pass the 3 x 3
  rule but they are small.
- The scow's rope coils and the mussel boat's bags, totes and backbone socks are fixed, not stateful.
- The scow's walk does not follow her cargo: the holes stay where the loaded cargo stands even when it is
  laid (`_excluded.deck_cargo` waits on `cargoWalk`).
- Wheel, boom, davit, tongs and outboard poses are states at their two ends (and in between for the 0..1
  states). No animation frames are baked.

## Template rigs and copied blocks

- `doryIsoRig.js`: the shared BOAT WEAR block (verbatim, checked by `boat-wear.mjs`), the open-boat contract
  (`interiorFaces()` empty, `house: null`, `fitCheck` note, `_excluded` washboards), the walk file's shape,
  ramps RAMP (wood), ROPE and the scheme ramps (oxide red, ochre, green, buff, grey, tar black).
- `lobsterBoatIsoRig.js`: ramps HULL, CREAM, DECKF, GRIP, GLAS, BLUE, STEEL; the paint axis shape.
- `cruiserIsoRig.js` and `sideDraggerIsoRig.js`: the cabin-boat contract (room faces, `renderCut` with the
  room moved toward the camera, the hinged door and its `keepClear`, the seated helm set).
- `doryMotorRig.js` MOTO, `skiffMotorRig.js` ORNG, `fishToteRig.js` RUST, TEAL, NAVY, PLAST, GRAPH,
  `bucketRig.js` STEEL (the oyster shell): ramps, value for value.
- The three rigs share their painter, paint table, face builders and layout helpers text for text.

## Palette

Every tone is from `Assets/_Project/Art/Palette/HiddenHarbours-Master.gpl` or from a fleet ramp copied value
for value; each ramp's source rig is named beside it in the rig. Tones added off the palette: none.

## Diff of each copied tool against its original

`checks/hull-layout-check.mjs`: byte-identical to `tools/rig-recipes/hull-layout-check.mjs`.

`checks/hull-walk.mjs` against `tools/rig-recipes/hull-walk.mjs` (ROOT, the BOATS rows, rigPath, walkPath):

```
29c29
< export const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
---
> export const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..', '..', '..', '..');
33,41c33,35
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
>   { rig: 'musselBoatIsoRig.js', sym: 'MusselBoatIso', hull: 'mussel_boat' },
>   { rig: 'oysterSkiffIsoRig.js', sym: 'OysterSkiffIso', hull: 'oyster_skiff' },
>   { rig: 'leaseScowIsoRig.js', sym: 'LeaseScowIso', hull: 'lease_scow' },
53,54c47,48
< export const rigPath = (boat) => path.join(ROOT, 'docs/art/rigs', boat.rig);
< export const walkPath = (boat) => path.join(ROOT, 'docs/art/rigs/gameplay', boat.rig.replace(/\.js$/, '') + '.' + boat.hull + '.walk.json');
---
> export const rigPath = (boat) => path.join(ROOT, 'docs/art/rigs/new-hulls-shellfish-kit/hull-rigs', boat.rig);
> export const walkPath = (boat) => path.join(ROOT, 'docs/art/rigs/new-hulls-shellfish-kit/gameplay', boat.rig.replace(/\.js$/, '') + '.' + boat.hull + '.walk.json');
```

`checks/boat-wear.mjs` against `tools/rig-recipes/boat-wear.mjs` (the PNG encoder's import, REPO, the BOATS
rows; the dory row is kept as the reference the shared block is compared with, the lobster row is dropped):

```
38c38
< import { encodePng } from './lib/png.mjs';
---
> import { encodePng } from './proofs.mjs';
40c40
< const REPO = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
---
> const REPO = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../../../..');
43,44d42
<   { key: 'lobster', rig: 'lobsterBoatIsoRig.js', global: 'LobsterBoatIso', schemeKey: 'paint', builds: [{}],
<     gridSchemes: ['gelcoat', 'harbour'] },
46a45,50
>   { key: 'mussel_boat', rig: 'new-hulls-shellfish-kit/hull-rigs/musselBoatIsoRig.js', global: 'MusselBoatIso', schemeKey: 'scheme', builds: [{}],
>     gridSchemes: ['island-white', 'strait-blue'] },
>   { key: 'oyster_skiff', rig: 'new-hulls-shellfish-kit/hull-rigs/oysterSkiffIsoRig.js', global: 'OysterSkiffIso', schemeKey: 'scheme', builds: [{}],
>     gridSchemes: ['shore-white', 'bay-green'] },
>   { key: 'lease_scow', rig: 'new-hulls-shellfish-kit/hull-rigs/leaseScowIsoRig.js', global: 'LeaseScowIso', schemeKey: 'scheme', builds: [{}],
>     gridSchemes: ['lease-grey', 'oxide-red'] },
```

## The hulls

| | Mussel boat | Oyster skiff | Lease scow |
|---|---|---|---|
| LOA x beam | 10.5 x 4.5 m | 5.5 x 2.0 m | 8.0 x 3.0 m |
| DWL (draught) | 0.45 m | 0.15 m | 0.30 m |
| Working floor | deck 0.80 m | boards 0.05 m | deck 0.55 m |
| Freeboard amidships | 0.88 m | 0.40 m | 0.56 m |
| Crew places | helm chair, bench (2) | stern thwart | helm box |
| Levels | main_deck, house, foredeck, top | main_deck, foredeck | main_deck |
| Rooms / doors | wheelhouse / 1 hinged | none | none |
| Faces (hull + room + leaf) | 1696 + 72 + 6 | 602 | 1155 (deck loaded) |
| Ramps (hull + room) | 12 + 9 | 10 to 12 | 8 to 10 |
| Cell, pivot | 380 x 300, (190,180) | 250 x 176, (125,96) | 340 x 234, (170,132) |
| Schemes (first is default) | island-white, strait-blue, island-red, spruce-green, squall-grey, buoy-teal | shore-white, oyster-grey, bay-green, river-blue, barn-red | lease-grey, bare-alloy, oxide-red, spruce-green, safety-yellow |
| States | boom 0..1, backbone, doorOpen 0..1 | tongs 0..1, tilt 0..1 | davit 0..1, anchorsLaid, buoysLaid, socksLaid 0..1, tilt 0..1 |
| Cut keys | deck, house | deck | deck |
| Material | painted hull, grey deck | wood | welded plate, painted |
| Wear slots | 12 -> 16 | 12 -> 15 | 12 -> 15 |

## Import list (for the intake; nothing here does it)

1. **Move the files.** `hull-rigs/*.js` to `docs/art/rigs/`; `gameplay/*.walk.json` to `docs/art/rigs/gameplay/`.
   The walk files carry the rig's path-free name and regenerate from the fleet writer once the rows are in.
2. **One BOATS row each** in `tools/rig-recipes/hull-walk.mjs`:
   `{ rig: 'musselBoatIsoRig.js', sym: 'MusselBoatIso', hull: 'mussel_boat' }`,
   `{ rig: 'oysterSkiffIsoRig.js', sym: 'OysterSkiffIso', hull: 'oyster_skiff' }`,
   `{ rig: 'leaseScowIsoRig.js', sym: 'LeaseScowIso', hull: 'lease_scow' }`.
   And one row each in `tools/rig-recipes/boat-wear.mjs` (`schemeKey: 'scheme'`, `builds: [{}]`), as in the copy.
3. **Defs to write** (none is written here; ids are new, searched, and append-only):
   `boat.mussel_boat`, `boat.oyster_skiff`, `boat.lease_scow`. Each needs its hull mesh, visual, deck (from the
   walk file), fuel and speed, voyage and paint assets; the mussel boat also needs her interior (the
   wheelhouse room and the door).
4. **Deck gear mounts** from each walk file's `anchors`: mussel boat `boom`, `hauler`, `rollers`,
   `workingRail`, `declumper`, `totes`, `tubs`, `bags`, `hose`, `nav`; oyster skiff `tongs`, `cullingBoard`,
   `crates`, `bucket`, `tiller`, `driveMounts`; lease scow `davit`, `capstan`, `bowRoller`, `mooringAnchors`,
   `buoyBundles`, `ropeCoils`, `sockReels`, `tiller`, `driveMounts`.
5. **Fleet table rows on `main`** (read there, not touched here; three new hulls means three new rows in
   each, and each table has a test that fails when a hull is missing from it):
   - `Assets/_Project/Code/Tools/Editor/RigBaking/HullMeshFleet.cs`: one `FleetHull` row each (keys
     `musselBoat`, `oysterSkiff`, `leaseScow`; the rig path, the global, the hull mesh asset and id
     `hullmesh.mussel_boat_iso`, `hullmesh.oyster_skiff_iso`, `hullmesh.lease_scow_iso`, the visual asset and
     id, and `extraction: new RigHullExtraction { HullScope = "byId('<hull id>')" }` as the side dragger has).
     `HullMeshFleetTests` then bakes and compares each.
   - `Assets/Tests/EditMode/RigBaking/FleetFlotationTableTests.cs`, `Authored`: one `Flotation` row each,
     keyed by the hull mesh id. The numbers are in the next item.
   - `Assets/Tests/EditMode/RigBaking/FleetDeckOccupancyTableTests.cs`, `BuildTable()`: one `Occupancy` row
     each. From the walk files: one pilot each; seats mussel boat 3 (helm chair, bench for two), skiff 1
     (stern thwart), scow 1 (helm box). Stack surfaces and item counts are the deck desk's call.
   - `Assets/Tests/EditMode/WakeSternOffsetRigTests.cs`, `Fleet`: one row each, `("<Name>IsoHullMesh",
     "<rig>.js", @"\bconst L\s*=\s*([0-9.]+)")`. Each rig has `const L = 10.5` / `5.5` / `8.0` and its
     origin amidships, so the def's `WakeSternOffsetMeters` is 5.25, 2.75 and 4.0.
   - Also keyed by boat or hull id, and likely to want a row: `FleetSpeedTableTests.cs` (the speed rule a
     hull), `HullTrimRuleTests.cs` (form: suggested SemiDisplacement for the mussel boat, SmallOpen for the
     skiff and the scow), `BoardingRuleTests.cs`, `HullLevelTagBakeTests.cs`,
     `RigMeshVariantExtractionTests.cs` (the key to hull id map), `HullMaterialDitherTests.cs`,
     `NoHullReadsBothLayoutsTests.cs`, and `HullPaintSchemeBaker.cs` (one `PaintedHull` row each for the
     schemes).
6. **Flotation numbers** for those rows: `mussel_boat` DWL 0.45 (deck 0.80, so the resting draught
   is under the watertight deck); `oyster_skiff` DWL 0.15 (open boat); `lease_scow`
   DWL 0.30 (deck 0.55).
7. **A helm console wish for the mussel boat.** Her console is a plain block with one screen. A drawn
   console prop (plotter, sounder, engine panel, throttle, the boom's joystick) would make the room read as
   the place the boat is run from.
8. **What the lease loop needs from each hull.**
   - Mussel boat: `working_rail` (lift the backbone, state `backbone`), `boom` (state `boom`), `declumper`,
     `grader`, `totes`, `hose`. The loop needs the backbone's sock count and the bag's fill as states if
     they are to show.
   - Oyster skiff: `tongs` (state `tongs`), `culling_board`, `crates`, `bucket`, `outboard` (state `tilt`,
     for taking the ground). The loop needs the heap on the culling board and the crates' fill as states if
     they are to show; today the heap and one full crate are fixed.
   - Lease scow: `davit` (state `davit`), `capstan`, `bow_roller`, `anchors`, `buoys`, `sock_reels`. Her cargo
     is three states, `anchorsLaid`, `buoysLaid`, `socksLaid` (0..1 each, 0 is loaded): the game sets them
     from what is left aboard. The walk's holes do not follow the cargo yet.

## Questions for the project lead

Settled at the first review, and built that way:

- The mussel boat stays 10.5 x 4.5 m; the skiff 5.5 x 2.0 m; the scow 8.0 x 3.0 m.
- The mussel boat has no room below; she is a day boat.
- The lease scow is player-owned. She needs a Def with fuel, speed and voyage assets like any hull.
- Cargo is stateful on the scow and fixed on the skiff.
- Animate first: the boom, the tongs, the davit.

Still open:

1. **Mussel boat freeboard.** Deck 0.80 m, rail 1.33 m, waterline 0.45 m: low for hauling socks over the
   rail. Lower still (deck 0.70), keep, or raise for sea-keeping? Recommendation: keep.
2. **Paint.** Defaults are island-white (mussel boat), shore-white (skiff), lease-grey (scow). Are the
   defaults and the scheme lists right? Recommendation: keep; the scow should stay drab.
3. **Lone pixels in the bake.** Should the bake run a lone-pixel pass of its own, or should the rigs be
   redrawn further? Recommendation: decide after the first bake is seen; these hulls already score under
   every fleet hull measured.
4. **Should the scow's walk follow her cargo?** Today a laid anchor still leaves its hole in the deck.
   Recommendation: yes, when the lease loop is built, as a walk variant per cargo step.

## What could not be verified without the editor

- The bake: atlas packing, the palette-index shader, the cutaway shader's ghosting of roles, the wear slots
  in the shader's 16-slot table.
- The walk in play: the walker on the areas, the door's `keepClear` as a collider, the seated helm fit in
  motion (the checker's static fit passes).
- Flotation in the buoyancy model: the DWL values are drawn, not simulated.
- How many lone pixels the baked hull shows in the game: the counts above are from the rig's painter with the
  pass off, not from the bake.
- How the depth-edge darkening sits under the game's water, shadow and lighting.
