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
  border at any heading, rock frame or state; ramps hull + room 12 + 9, 12 + 0, 11 + 0; no keyline.
- Wear on all three hulls: the shared wear block is byte-identical to the dory's; slots 16, 15, 15 of 16;
  the clean condition moves no pixel; every table tone is on the pool; every mark holds a 3 x 3 core at all
  eight headings; the silhouette does not change; every step reads at SE.
- `boat-wear.mjs --base main` cannot run on these hulls: it asks git for the rig as it is on `main`, and the
  rigs are new, so it stops with "exists on disk, but not in 'main'". That is reported, not forced. Its job
  (the render without wear is unchanged from the base) has no base to compare against here.
- Proofs per hull: eight headings; every scheme at SE; gear states at both ends; the deck plan drawn from the
  walk file with labels and a scale bar; wear, cleanest and worst at eight headings and one row a track at SE.
  The mussel boat also has the cutaway: every key at SE and NW, and the wheelhouse key at all eight headings.
  One silhouette line-up for all: dory, punt, console skiff, 12 m lobster boat, Cape Islander and the three
  new hulls at 1x, SE, one baseline, mid-grey ground, a colour row and a solid black row.
- Night: these rigs do not render time of day and none has a lamp option, so there is no night sheet. The
  mussel boat publishes her four nav lamp mounts (`navMounts`, `anchors.nav`).

## What is not met, or reads wrong

- The mussel boat's door is in the aft wall of the wheelhouse. Open or shut, it is hard to tell apart at 1x
  from SE and NW (the two headings on the gear sheet): the house hides most of the leaf.
- The oyster skiff's tongs, at work, are drawn only down to the keel's depth. The heads are on the bottom,
  under the water, and are not drawn. If the game wants them seen through the water, that is new art.
- The oyster skiff's topsides are low (0.27 m of topsides band), so her scum line and scuffs are 3 to 4 px
  tall. They pass the 3 x 3 rule but they are small.
- The lease scow's deck cargo (anchors, buoys, coils, reels) is fixed. An emptied deck, or cargo that leaves
  as it is laid on the lease, is not modelled; see the questions.
- The tidy pass: each rig ends its painter with a pass that gives a lone pixel (no neighbour of its tone) the
  tone most of its neighbours have. Fleet rigs do not have this pass. It is what holds the no-isolated-pixel
  rule on thin rails, shafts and tubes; `render(dir, { tidy: false })` is the A/B.
- Wheel, crane, davit, tongs and outboard poses are states at their two ends (and in between for the 0..1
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
| Freeboard amidships | 0.88 m | 0.38 m | 0.55 m |
| Crew places | helm chair, bench (2) | stern thwart | helm box |
| Levels | main_deck, house, foredeck, top | main_deck, foredeck | main_deck |
| Rooms / doors | wheelhouse / 1 hinged | none | none |
| Faces (hull + room + leaf) | 1713 + 72 + 6 | 616 | 1127 |
| Ramps (hull + room) | 12 + 9 | 12 | 11 |
| Cell, pivot | 380 x 300, (190,180) | 250 x 192, (125,112) | 340 x 234, (170,132) |
| Schemes (first is default) | island-white, strait-blue, island-red, spruce-green, squall-grey, buoy-teal | shore-white, oyster-grey, bay-green, river-blue, barn-red | lease-grey, tar-black, oxide-red, spruce-green, harbour-white |
| States | boom 0..1, backbone, doorOpen 0..1 | tongs 0..1, tilt 0..1 | davit 0..1, tilt 0..1 |
| Cut keys | deck, house | deck | deck |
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
5. **Flotation rows** in the fleet flotation table: `mussel_boat` DWL 0.45 (deck 0.80, so the resting draught
   is under the watertight deck); `oyster_skiff` DWL 0.15 (open boat, 0.38 m of freeboard); `lease_scow`
   DWL 0.30 (deck 0.55).
6. **A helm console wish for the mussel boat.** Her console is a plain block with one screen. A drawn
   console prop (plotter, sounder, engine panel, throttle, the boom's joystick) would make the room read as
   the place the boat is run from.
7. **What the lease loop needs from each hull.**
   - Mussel boat: `working_rail` (lift the backbone, state `backbone`), `boom` (state `boom`), `declumper`,
     `grader`, `totes`, `hose`. The loop needs the backbone's sock count and the bag's fill as states if
     they are to show.
   - Oyster skiff: `tongs` (state `tongs`), `culling_board`, `crates`, `bucket`, `outboard` (state `tilt`,
     for taking the ground). The loop needs the heap on the culling board and the crates' fill as states if
     they are to show; today the heap and one full crate are fixed.
   - Lease scow: `davit` (state `davit`), `capstan`, `bow_roller`, `anchors`, `buoys`, `sock_reels`. The loop
     needs the cargo as states (anchors 0..4, bundles 0..2, coils, reels) so the deck empties as the lease is
     laid; the walk's holes would then follow the cargo.

## Questions for the project lead

1. **Lengths and beams.** The mussel boat is 10.5 x 4.5 m (the brief had about 12 x 5; the smaller size was
   chosen so she stays under the 12 m lobster boat). The skiff is 5.5 x 2.0 and the scow 8.0 x 3.0 as briefed.
   Keep, or change? Recommendation: keep all three.
2. **Mussel boat freeboard.** Deck 0.80 m, rail 1.33 m, waterline 0.45 m: low for hauling socks over the
   rail. Lower still (deck 0.70), keep, or raise for sea-keeping? Recommendation: keep.
3. **A room below.** The mussel boat has only a 0.65 m locker under the foredeck, drawn as a hatch.
   Add a cuddy below (two berths), or leave her a day boat? Recommendation: leave her a day boat.
4. **Paint.** Defaults are island-white (mussel boat), shore-white (skiff), lease-grey (scow). Are the
   defaults and the scheme lists right? Recommendation: keep; the scow should stay drab.
5. **Is the scow player-owned,** or lease furniture that the player borrows? It decides whether she needs a
   Def with fuel, speed and voyage assets, or only a prop bake. Recommendation: player-owned, slow and cheap.
6. **Which parts animate.** Candidates: the boom, the backbone coming up, the declumper's drum, the tongs'
   lick, the davit and its fall, the outboards' tilt. Recommendation: the boom, the tongs and the davit
   first; they are the three verbs of the loop.
7. **Fixed or stateful cargo** on the scow and catch on the skiff (see the import list, item 7).
   Recommendation: stateful on the scow, fixed on the skiff.

## What could not be verified without the editor

- The bake: atlas packing, the palette-index shader, the cutaway shader's ghosting of roles, the wear slots
  in the shader's 16-slot table.
- The walk in play: the walker on the areas, the door's `keepClear` as a collider, the seated helm fit in
  motion (the checker's static fit passes).
- Flotation in the buoyancy model: the DWL values are drawn, not simulated.
- How the tidy pass and the depth-edge darkening sit under the game's water, shadow and lighting.
