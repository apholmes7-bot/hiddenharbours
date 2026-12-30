# New hulls: cargo and supply kit

Rig source for three working hulls that carry things rather than catch them. Source only: nothing here is wired
into the game, no Defs are written, and nothing outside this folder is touched.

**Unity was not run.** This kit was made on a machine with no editor, no GPU and no C#. Everything below was checked
with plain Node only. No editor test, bake or import was run, and none is claimed.

| hull id | file | global | what she is |
|---|---|---|---|
| `island_landing_craft` | `hull-rigs/landingCraftIsoRig.js` | `LandingCraftIso` | 18 m bow-ramp landing craft: open well deck, wheelhouse aft, small crane |
| `lobster_carrier` | `hull-rigs/lobsterCarrierIsoRig.js` | `LobsterCarrierIso` | 14 m lobster collector on Cape Island lines: wheelhouse forward, tank chests, scale, derrick, crates |
| `island_ferry` | `hull-rigs/islandFerryIsoRig.js` | `IslandFerryIso` | double-ended car ferry, 58 m hull (64.3 m over the lowered ramps), a ramp and a wheelhouse at each end |

## What is here

```
README.md                 this file
SHA256SUMS.txt            sha256 of every text file here, LF line ends
hull-rigs/                the three rigs
gameplay/                 <rig stem>.<hull id>.walk.json, written by checks/hull-walk.mjs --write
checks/hull-walk.mjs      copy of tools/rig-recipes/hull-walk.mjs (diff below)
checks/hull-layout-check.mjs  byte-identical copy of tools/rig-recipes/hull-layout-check.mjs
checks/boat-wear.mjs      copy of tools/rig-recipes/boat-wear.mjs (diff below)
checks/proofs.mjs         draws every sheet in proofs/
checks/extra-checks.mjs   tones, dither, ramps, lone pixels, cell fit
proofs/                   the sheets, each at 1x and -4x (Git LFS)
```

## How to run

From the repository root, plain Node, no packages:

```
node docs/art/rigs/new-hulls-cargo-kit/checks/hull-walk.mjs --write
node docs/art/rigs/new-hulls-cargo-kit/checks/hull-walk.mjs
node docs/art/rigs/new-hulls-cargo-kit/checks/hull-layout-check.mjs
node docs/art/rigs/new-hulls-cargo-kit/checks/extra-checks.mjs          (slow: several minutes, the ferry's cell is large)
node docs/art/rigs/new-hulls-cargo-kit/checks/boat-wear.mjs --boat landing
node docs/art/rigs/new-hulls-cargo-kit/checks/proofs.mjs [--hull <id>] [--only <sheet>]
```

## Met and not met

Met:

- All three hulls pass every line of the hull layout checker (A1-A9, R1-R5, B1-B20): 34 of 34 each, 102 of 102.
  The output is pasted at the end of this file.
- `hull-walk.mjs` without `--write` reports the three walk files the same as the rigs.
- Extra checks T1-T6 pass on all three (output at the end).
- One 3/4 view, 32 px per metre, flat stepped tones, every paint `dith` 0, `BAYER` still exported,
  `KEYLINE_DEFAULT = false`.
- No single isolated pixel in any checked picture (see "Changes to copied code": the painter has one addition).
- Every tone is on the master palette or is a tone a fleet rig already names. **No new tones were added.**
- Default scheme plus three more on each hull (four more on the collector).
- The landing craft carries the wear block verbatim (181 lines, identical to the lobster boat's and the dory's).
- Proof sheets for each hull at 1x and 4x: eight headings, schemes at SE, gear and load strip, deck plan drawn from
  the walk file, cutaways at every key at SE and NW plus all eight headings for the wheelhouse key, the silhouette
  line-up (colour row and solid black row), and the beaching picture for the landing craft.

Not met, or met only in part:

- **Night sheet: skipped.** None of the three rigs has a lamp or time-of-day option, so there is nothing to draw.
  Lamp positions are in each walk file (`anchors.lamps`) for whoever lights them.
- **Wear on the collector and the ferry: not done.** The block is on the landing craft only.
- **`boat-wear.mjs --base main` cannot run**: it reads the rig from `main`, and the rig is not on `main` yet. It
  throws at `git show`. Without `--base`, `--boat landing` reports all checks pass.
- **Ferry length.** The brief asked for about 65 m. Her hull is 58.0 m between the ramp hinges and 64.34 m over the
  lowered ramps. That is the longest that fits the coastal packet's 2112 x 1760 cell at every heading with the ramps
  down. A true 65 m hull needs a bigger cell. Ruled: she stays 58 m.
- **Ferry's second wheelhouse is drawn, not usable.** The layout carries one helm and one aft-facing door leaf per
  wall. The south wheelhouse is a drawn mirror (outside and in), listed in `_excluded` with where its helm would
  stand. The lounge's north door is drawn shut for the same reason.
- **Ferry's crew stair has no handrail.** A rail would stand above the car deck inside the casing, outside the
  volume the fit check allows a room.
- **Collector's cuddy headroom is 1.64 m.** Only 8 of the 30 character builds stand upright in it. Both berths fit
  all 30. It is a cuddy; a taller one would spoil her sheer.
- **Collector's foredeck and washboards are not walked** (`_excluded`): the crew works the after deck.
- Character fit lines in the checker output are information, not pass or fail.

## Changes to copied code

`checks/hull-walk.mjs` against `tools/rig-recipes/hull-walk.mjs`: only `ROOT`, the `BOATS` rows, `rigPath` and
`walkPath`. The WRITER string is unchanged.

```
29c29
< export const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
---
> export const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..', '..', '..', '..');
33,41c33,35
<   (the nine fleet rows)
---
>   { rig: 'landingCraftIsoRig.js', sym: 'LandingCraftIso', hull: 'island_landing_craft' },
>   { rig: 'lobsterCarrierIsoRig.js', sym: 'LobsterCarrierIso', hull: 'lobster_carrier' },
>   { rig: 'islandFerryIsoRig.js', sym: 'IslandFerryIso', hull: 'island_ferry' },
53,54c47,48
< export const rigPath = (boat) => path.join(ROOT, 'docs/art/rigs', boat.rig);
< export const walkPath = (boat) => path.join(ROOT, 'docs/art/rigs/gameplay', boat.rig.replace(/\.js$/, '') + '.' + boat.hull + '.walk.json');
---
> export const rigPath = (boat) => path.join(ROOT, 'docs/art/rigs/new-hulls-cargo-kit/hull-rigs', boat.rig);
> export const walkPath = (boat) => path.join(ROOT, 'docs/art/rigs/new-hulls-cargo-kit/gameplay', boat.rig.replace(/\.js$/, '') + '.' + boat.hull + '.walk.json');
```

`checks/hull-layout-check.mjs`: no difference. It imports from `./hull-walk.mjs`, so it reads this folder's rows.

`checks/boat-wear.mjs` against `tools/rig-recipes/boat-wear.mjs`:

```
38c38
< import { encodePng } from './lib/png.mjs';
---
> import { encodePng } from '../../../../../tools/rig-recipes/lib/png.mjs';
40c40
< const REPO = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
---
> const REPO = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../../../..');
46a47,48
>   { key: 'landing', rig: 'new-hulls-cargo-kit/hull-rigs/landingCraftIsoRig.js', global: 'LandingCraftIso', schemeKey: 'scheme', builds: [{}],
>     gridSchemes: ['gulf-blue', 'rust-red'] },
```

The rigs themselves. Each was built on `docs/art/rigs/sideDraggerIsoRig.js`, with these blocks taken from it
unchanged: the colour mixer and ramp builder, the Bayer table, the painter (projection, depth sort, fill), the
room helpers (walls, boxes, tubes, stairs), the walk-file helpers (`nl*`), the door leaf code and the fit check's
frame. The wear block is the fleet's, verbatim. Hull shape, decks, houses, gear, rooms, schemes and walk data are
new for each hull.

**One addition to the copied painter: `_tidy`.** After a picture is filled, a pixel with no neighbour of its own
tone (eight neighbours) takes the most common tone among its neighbours. Pixels are recoloured in place and never
removed, so the outline does not move. It is skipped for single-part layers and for raw output. **It only cleans pictures the
painter draws (the proof sheets and any sprite export). The baked mesh never passes through it.** It is there
because the rule is no isolated pixels, and thin faces at shallow angles make them. For scale: the side dragger's
eight plain headings hold about 5,360 such pixels by the same count; these rigs hold none. Whoever imports the
rigs should know the pictures are not the fleet painter's output pixel for pixel. The bake path does not use the
painter, so this only matters to sprite export.

## Tones

No additions. `extra-checks.mjs` T1 names every base tone in every scheme as either a master palette colour or a
hex a fleet rig already uses, and T3 checks that every pixel of every checked picture lies on a ramp built from
them.

## Schemes

| hull | default | others |
|---|---|---|
| landing craft | `gulf-blue` | `moss-green`, `coal-black`, `rust-red` |
| collector | `buyer-red` | `buyer-white`, `harbour-blue`, `bottle-green`, `herring-gull` |
| ferry | `coal-black` | `harbour-blue`, `bank-green`, `north-grey` |

## The hulls

### Island landing craft (`island_landing_craft`)

- 18.0 m over all (17.7 m hull), 6.2 m beam, flat-floored, kind `cabin`.
- DWL 0.95 m above the keel line: her loaded waterline, set so the ramp's toe hangs 0.17 m under the water at its
  lowest and the forefoot (0.85 m above the keel line) draws only 0.10 m.
- Draught: 0.95 m loaded, about 0.65 m light (an estimate), 0.10 m at the forefoot loaded.
- Payload: about 20 tonnes (an estimate: 16.6 x 6.2 m on the water, 0.30 m between light and loaded draught,
  block coefficient 0.75). Draught limits it, not deck room: deeper than 0.95 m and the forefoot and ramp no
  longer reach a beach. The well would hold more than she can float.
- 2 berths; worked by two or three on day runs.
- Levels: well deck (1.40), side decks, wheelhouse (sole 2.62), below (sole 0.50: mess, two berths, galley corner,
  head), top. Cut keys: deck, bridge, below.
- Doors: one (`wheelhouse_door`, hinged). Stairs: well to after deck, and down below.
- Bow ramp 3.62 m wide, 3.00 m long, 78° up to 12° down at its lowest. On a beach the toe rests on the sand near
  the waterline and the ramp lies at about 9° (1 in 6.5). A light truck, a tractor, a rough-terrain forklift and
  a hand pallet truck with two people can climb that; an ordinary warehouse forklift cannot (they are held to
  about 1 in 8 loaded), so pallets come off with the crane or a tractor where there is no better machine. Small crane abaft the well. Kedge anchor aft for hauling
  off the beach.
- 363 room faces. 6 cleats. Ramps: 10-11 hull, 6 room.
- Cell 800 x 640, pivot (400, 368).
- States: ramp, crane, load, doorOpen. Wear: the fleet block, verbatim; every mark 3 x 3 px or larger.

### Lobster collector boat (`lobster_carrier`)

- 14.0 m over all (13.7 m hull), 5.0 m beam, Cape Island sheer and flare, kind `cabin`.
- DWL 0.80 m above the keel line: the lobster boat's draught scaled to her length, then lowered until the boot-top
  showed evenly with the tanks drawn full.
- Crew 2; 2 berths.
- Derrick: a 5.6 m boom on the mast, slewing 90° to either side; the hook plumbs 2.69 m outside the rail, over a
  boat lying alongside on the fenders. The state draws it to port; the walk file gives the starboard hook too.
- Default scheme `buyer-red`: red hull, white stripe, cream house, yellow tank chests and derrick. The chests
  take the scheme's gear colour in every scheme. With no load she still carries five empty crates aft.
- Levels: after deck (1.25), foredeck (2.45), wheelhouse forward (sole 1.27), cuddy below (sole 0.75), top.
  Cut keys: deck, bridge, below.
- Doors: one (`wheelhouse_door`). Companion of three steps down to the cuddy.
- What makes her not a lobster boat: no hauler, no trap rail, no traps. Instead two tank chests with four lids, a
  circulating pump and hoses, a weighing bench under a gallows with a hanging scale, a derrick on a mast at the
  house's after end, nine stacks of crates (26), and big ball fenders for lying alongside other boats.
- 262 room faces. 5 cleats.
- Cell 512 x 448, pivot (256, 284): 32 px taller than first drawn, for the longer boom swung out.
- States: lids, derrick, hook, load, doorOpen. Wear: none.

### Island car ferry (`island_ferry`)

- 58.0 m hull, between the ramp hinges (`loa_m` and `loh_m` in the walk file); 64.34 m over the lowered ramps
  (`lengthOverRamps_m`); 15.0 m beam; kind `ship`.
- DWL 2.50 m above the keel line, set to leave 1.50 m of freeboard to the car deck (4.00).
- Crew 8 in the brief; 4 berths drawn (one watch sleeps aboard). Ruled: four are enough.
- Levels: car deck (4.00) running end to end between two side casings; passenger deck (9.00) bridging the middle
  26 m; the lounge on it (about 110 seats, a canteen counter); bridge deck (11.70) on the lounge with a wheelhouse
  at each end, two funnels and the mast; crew quarters under the car deck to starboard (sole 1.30: mess, galley,
  four berths). Cut keys: deck, car, lounge, bridge, below.
- Doors: two (`lounge_door`, `wheelhouse_door`). Stairs: port casing up to the promenade (25 treads), starboard
  casing down to the crew (12), one athwartships to the bridge deck at each end.
- Car deck 11.4 m clear between casings, 4.8 m clear under the passenger deck, four lanes of 2.7 m at a
  5.2 m pitch: 9 slots in each centre lane, 8 in each outer lane, **34 cars** (`anchors.cargo.lanes`). The centre
  pair lead straight onto the 6.8 m ramps; the outer lanes stop where the deck narrows and merge into the centre
  pair over the last 8 m. The painted lines open from 2.7 m to the ramp's 3.4 m at each end.
- Under cut key below: the tank top end to end, bulkhead stubs, an engine room (two engines, gearboxes, a
  generator, a switchboard) and a propulsion room at each end, tanks and voids amidships round the crew's
  quarters. Drawn, not walked.
- 1,117 room faces. 8 bollards.
- Cell 2112 x 1760 (the coastal packet's), pivot (1056, 1000).
- States: rampBow, rampStern, vehicles, doorOpen. Wear: none.

## Proofs, and what was fixed after looking

Landing craft: `island_landing_craft-headings`, `-schemes`, `-gear`, `-deckplan`, `-cutaway`, `-cutaway-bridge`,
`-beached`; wear: `landing-headings`, `landing-grid-gulf-blue`, `landing-grid-rust-red`.
Collector: `lobster_carrier-headings`, `-schemes`, `-gear`, `-deckplan`, `-cutaway`, `-cutaway-bridge`.
Ferry: `island_ferry-headings`, `-schemes`, `-gear`, `-deckplan`, `-cutaway`, `-cutaway-bridge`.
All: `lineup-silhouettes`. Each has a `-4x` twin. The ferry's 4x sheets are very large.

Fixed after looking at them at 1x:

- Speckle of single pixels on thin faces, all hulls: the `_tidy` step.
- Landing craft: grime marks overdrew the boot-top (their feet now start above it); wear pieces sat on the tyre
  fenders and the ports (moved); the beach picture had the sand at the wrong end.
- Deck plans were too small to read and the legend was clipped (drawn at 40 px/m, wider sheet); the cutaway sheet
  was missing the `deck` key.
- Collector: a companion panel stood outside the raked house front; both berths were too short for the tallest
  builds (cuddy lengthened).
- After review: the collector's derrick was too short to reach a boat alongside (boom 4.3 m to 5.6 m); she read
  as a plain white workboat when empty (new default colours, coloured chests, empties kept aboard); the ferry's
  lanes overran the deck (recounted, 40 to 34); her below cutaway was an empty red shell (machinery and tanks
  drawn); the promenade stairwell showed as a black slot (given a trunk); the landing craft's raised ramp was a
  flat plate from the bow (stiffeners and a wearing plate); her ramp was steep (2.5 m at 16° to 3.0 m at 12°);
  deck-plan labels overprinted each other (now moved clear); the template's trawl net ramp and comments removed.
- Ferry: the crew stair's handrail stood above the car deck; the south wheelhouse's shut door was drawn beside its
  doorway instead of in it, so the room showed through from the north.

## What still reads wrong

- Ferry at 1x: the vehicles are plain blocks with glass, right for scale and no more. Her bulwarks at the ends are low for a real ferry.
- Ferry in black silhouette at the cardinal headings is a long slab; the funnels and the two houses carry her.

- Collector: her lines were left as drawn. The review allowed them a little finer; that is not done.
- Ferry below: the machinery is blocks at the right size and place, no more.

## Import list

Nothing here is done. This is what whoever imports the kit has to do, outside this folder.

**Ids to append** (append-only): `boat.island_landing_craft`, `boat.lobster_carrier`, `boat.island_ferry`.

**Files to move**

- `hull-rigs/*.js` to `docs/art/rigs/`
- `gameplay/*.walk.json` to `docs/art/rigs/gameplay/` (then rerun the writer there: the walk files record the rig's
  sha, which does not change with the move, so they should come out the same)

**One row each in `BOATS` of `tools/rig-recipes/hull-walk.mjs`**

```
{ rig: 'landingCraftIsoRig.js', sym: 'LandingCraftIso', hull: 'island_landing_craft' },
{ rig: 'lobsterCarrierIsoRig.js', sym: 'LobsterCarrierIso', hull: 'lobster_carrier' },
{ rig: 'islandFerryIsoRig.js', sym: 'IslandFerryIso', hull: 'island_ferry' },
```

and for wear, in `tools/rig-recipes/boat-wear.mjs`:

```
{ key: 'landing', rig: 'landingCraftIsoRig.js', global: 'LandingCraftIso', schemeKey: 'scheme', builds: [{}], gridSchemes: ['gulf-blue', 'rust-red'] },
```

**Defs to make**, each beside its nearest sibling in `Assets/_Project/Data/Boats/` with that sibling's set of
companion assets (hull mesh, deck, interior, helm):

| new Def | nearest sibling |
|---|---|
| `boat.island_landing_craft` | `CoastalPacket.asset` (cargo, wheelhouse aft) |
| `boat.lobster_carrier` | a `LobsterOffshoreHardtop*.asset` (lines), with the packet's cargo fields |
| `boat.island_ferry` | `CoastalPacket.asset` (ship kind, same cell) |

**Cargo stack bases and capacities.** Positions are in each walk file under `anchors.cargo`. Capacities below are
my estimates in island-supply units, taking one unit as one standard pallet (about 1.2 x 1.0 m, one tonne):

| hull | where | capacity |
|---|---|---|
| landing craft | well 4.3 x 11.85 m, floor 1.40, ramp 3.7 m | about 20 tonnes, limited by draught: 16 pallets in two rows of eight (16 t), or one light truck and 6 pallets, or the fuel tank skid and 8; crane lifts one pallet |
| collector | after deck stacks at floor 1.25 | 26 crates on deck as drawn (about 45 kg each, about 1.2 tonnes); two tanks of 1.67 cubic metres each, about 1 tonne of live lobster together (1 unit). She is a buyer, so her real number is weight bought per trip |
| ferry | four lanes: 9 + 9 slots in the centre pair, 8 + 8 outside | 34 cars, or 4 trucks in the centre lanes (two slots each) and 26 cars; about 110 passengers seated. As freight, one truck is about 12 units |

**Ramp beaching geometry** (landing craft, `anchors.ramp`): hinge at (0, 9.006, 1.40); 3.62 m wide, 3.00 m long;
78° up, 12° down at its lowest; toe down at (0, 11.94, 0.776), which is 0.17 m under her waterline and 2.93 m ahead
of the hinge; resting on sand at the waterline it lies at about 9°; forefoot 0.85 m above the keel line, so she grounds on her flat floor and the ramp bridges to the sand.
Ferry (`anchors.ramps`): one each end, 6.8 m wide, 3.2 m long, hinged at y ±29.0 on the car deck, 70° up to 8°
down; the toe, down, is 1.06 m over her waterline. They land on a linkspan, not a beach.

**Flotation row** each (the buoyancy table the other hulls have): waterline lengths 16.6 / 12.9 / 56 m, beams
6.2 / 5.0 / 15.0 m, draughts below. The landing craft and the ferry are box-like (block coefficient about 0.75
and 0.65); the collector is fine-lined (about 0.40). Estimates, to be tuned in the editor.

**Helm console wishes.** Landing craft: wheel, one engine lever pair, ramp up/down, kedge winch in/out, crane is
worked from the deck. Collector: wheel, one lever, pump on/off, deck floods. Ferry: wheel, two lever pairs (one
propulsion unit each end), ramp bow and ramp stern, and the same again in the other wheelhouse if the second one
becomes usable.

**Ports and berths** (asked for by the project lead)

| | landing craft | collector | ferry |
|---|---|---|---|
| minimum berth length | 20 m alongside; or 7 m of beach or slip, bows on | 16 m alongside; often rafted on another boat | 70 m, end on to a linkspan; she cannot lie at a plain wharf to load |
| draught | 0.95 m loaded (about 0.65 m light), 0.10 m at the forefoot | 0.80 m | 2.50 m |
| water needed | 1.5 m alongside; none at the bow | 1.5 m | 4 m in the berth and its approach |
| cargo on and off | own bow ramp for wheels and pallets; own crane for one pallet over the side | own derrick and crates by hand; lobster by scale basket | ramp to a shore linkspan only; drive on, drive off |
| today's harbours | any that takes the coastal packet, and any beach or slip | any that takes a lobster boat | none as built: no harbour today has a linkspan or 70 m of berth. Rice Point's trawler face is the only berth of that order and has no ramp |

I could not open the scenes, so water depths in today's harbours were not measured. The last row is from the
berth assets and the hull sizes only.

## Rulings received (were questions)

- Landing craft stays 18 m, a small-harbour boat, and becomes a player boat later.
- Ferry stays 58 m, art only, held out of the import until the crossing is ruled. Two wheelhouses drawn, one
  usable. Four crew berths are enough.
- Collector's cuddy headroom (1.64 m) is accepted.
- Animate only ramps and doors for now.

Still open: whether the ferry wears a company livery shared with the coastal packet.

## Not verified without the editor

- That the rigs bake: mesh export, UVs, the depth bias in UV0.z, the room gate in the shader.
- That the walk files import: nav areas, stairs, doors, interacts, the berth fit in engine.
- Draw order against water, wake and other boats; the cell and pivot under the engine's rock and heave.
- Flotation, handling and every number in the import list marked as an estimate.
- Water depth and berth room in today's harbours.
- No EditMode or PlayMode test was run. The content validator was not run. No Defs exist to validate.

## Checker output

`hull-walk.mjs` (no `--write`):

```
same    docs/art/rigs/new-hulls-cargo-kit/gameplay/landingCraftIsoRig.island_landing_craft.walk.json  (34074 B, rig 222bd9d95c9e)
same    docs/art/rigs/new-hulls-cargo-kit/gameplay/lobsterCarrierIsoRig.lobster_carrier.walk.json  (28458 B, rig 80b1772ce3f8)
same    docs/art/rigs/new-hulls-cargo-kit/gameplay/islandFerryIsoRig.island_ferry.walk.json  (49151 B, rig 88cd6bc3b418)
```

`hull-layout-check.mjs`:

```
# tools/rig-recipes/hull-layout-check.mjs: ADR 0048 §8 A and B, on plain Node v22.23.5 (linux), no network
# character rig 10.3 (docs/art/rigs/character/rig10/Art/characterIsoRig10.js, LF sha256 b6538bdc01a0); flotation table: Assets/Tests/EditMode/RigBaking/FleetFlotationTableTests.cs, 29 rows
# landingCraftIsoRig.js LF sha256 222bd9d95c9e2e7e41ef9c912c2718224c928e7547b1a1d3763b4903cdd33b71
# lobsterCarrierIsoRig.js LF sha256 80b1772ce3f8852a27587478550a6182720c806dbbab060ca65d1ffd161069b5
# islandFerryIsoRig.js LF sha256 88cd6bc3b4189b31e2b6167670b7f16980064b9cefdd33a0e2d44e021a375fca

# landingCraftIsoRig.js · LandingCraftIso.byId('island_landing_craft')
PASS A1 global LandingCraftIso, byId(island_landing_craft) — hullIds [island_landing_craft], Island landing craft · 18 m (cabin)
PASS A2 faceList(state): every face tagged v, mat, b, db, lv, ro, it:false — 1411 faces; 10219 over 7 states (ramp 0, ramp 1, crane 0, crane 1, load 0, load 1)
PASS A3 interiorFaces(): the room, tagged it:true, inside the shell (fitCheck <= 0.01 m) — 363 faces; fitCheck 363 faces, 1470 vertices, 0 outside, worst 0 m
PASS A4 doorFaces(t): the leaf, tagged like the exterior; t 0 and 1 differ — 11 faces at 0, 11 at 1, moved; lv bridge (geometry: bridge)
PASS A5 geometry(): hidden-harbours/hull-geometry@1, ids, roles, ghostRoles, dwlZ, levels — dwlZ 0.95; levels main_deck (well_deck, open, sole 1.4), house (poop_deck, open, sole 2.6), bridge (bridge, hard, sole 2.62, ceil 4.74), below (below, hard, sole 0.5, ceil 2.5), top (wheelhouse_top, open, sole 4.86)
PASS A6 geometry().cutaway: ghost and gate, each gate list complete (§6.4) — deck: gate [] ⊇ ghost []; bridge: gate [top] ⊇ ghost [top], shows bridge; below: gate [house, bridge, top] ⊇ ghost [house, bridge, top], shows below
PASS A7 paints: every scheme, every mat named; hull <= 16 ramps, room <= 24 — 4 schemes, default gulf-blue; ramps hull+room: gulf-blue 10+11, moss-green 11+11, coal-black 11+11, rust-red 10+11
PASS A8 shade: GAIN, BIAS, LN, BAYER — GAIN 3, BIAS 2.7, LN unit, the same on the global
PASS A9 cell: PX, W, H, pivot, defaultElev — 32 px/m, 800 x 640, pivot (400, 368), elevation 40°
PASS R1 render(dir): the eight facings draw — opaque px 91201 110300 112296 104609 84754 104134 111394 109827
PASS R2 qa.leakPx: room pixels in the closed, uncut picture (render vs renderCut at deck) — perHeading N..NW: 0 0 0 0 0 0 0 0
PASS R3 the room inside the exterior's silhouette, every room face, eight facings — room px outside the exterior, N..NW: 0 0 0 0 0 0 0 0
PASS R4 the gate off, true depth: no room face in front of the closed exterior (> 0.01 m) — room px seen, N..NW: 0 1 0 0 0 0 0 1; through 1-px cracks of the exterior 0 1 0 0 0 0 0 1, the rest ties at the shell; in front: 0 0 0 0 0 0 0 0
PASS R5 renderCut(dir, key): nothing drawn outside the uncut render, 3 keys x 8 facings — px outside, N..NW: deck 0 0 0 0 0 0 0 0; bridge 0 0 0 0 0 0 0 0; below 0 0 0 0 0 0 0 0
PASS B1 walk docs/art/rigs/new-hulls-cargo-kit/gameplay/landingCraftIsoRig.island_landing_craft.walk.json: hidden-harbours/hull-walk@1, rig, exportSymbol, hull — 34074 B; hidden-harbours/hull-walk@1 · landingCraftIsoRig.js · LandingCraftIso · island_landing_craft
PASS B2 derivedFromRigSha256: the rig's LF sha256 — 222bd9d95c9e2e7e41ef9c912c2718224c928e7547b1a1d3763b4903cdd33b71
PASS B3 written by the rig: regenerated byte for byte by tools/rig-recipes/hull-walk.mjs — identical (34074 B, LF)
PASS B4 units, frame, loa_m, label, kind, authoring — loa_m 18 (rig 18), beam_m 6.2, "Island landing craft · 18 m", cabin
PASS B5 DWL: the waterline the rig floats at; the flotation table — DWL 0.95 = geometry().dwlZ = byId().DWL; the flotation table has no row for island_landing_craft: this DWL becomes its row at the intake (note §6.7)
PASS B6 cockpitZ: the cockpit sole — cockpitZ 1.4 = level main_deck sole
PASS B7 tags {lv, ro, ghostRoles}: equal to the rig's — 8 lv, 10 ro, ghostRoles shell wall roof lining part tall trim
PASS B8 cell: the rig's — W, H, pivot, pxPerM, defaultElev, order N..NW
PASS B9 house: door, levels, decks (a cabin boat) — hinge door wheelhouse_door (aft, 0.7 x 1.95 m clear, 105°, swept arc of 10 points); levels bridge, below; decks main_deck, house, bridge, below, top
PASS B10 walk.radius, walk.stepTol; walk.areas: id, cut, CCW poly and holes, z or ramp — radius 0.23, stepTol 0.34; 9 areas (7 flat, 2 ramps), 6 holes, cuts deck bridge below
PASS B11 climbs: kind stair or ladder, zMid, cutHi / cutLo, a ramp — well_stair (stair, 2.6 → 1.4, zMid 2, deck / deck); stair_below (stair, 2.62 → 0.5, zMid 1.56, bridge / below)
PASS B12 every standing surface: an area, or an _excluded entry with its reason — main_deck 1.4: well_deck; excluded bow_ramp_down | house 2.6: poop_deck, side_deck_star …(5); excluded ramp_posts | bridge 2.62: poop_deck, side_deck_star …(5) | below 0.5: below_sole | top 4.86: excluded wheelhouse_top. _excluded: 3 area, 2 room, 2 seat, 1 cleat
PASS B13 walk.spawn: on its area — (0, -2.87) on well_deck
PASS B14 interact[]: id, action, reach on its floor (an area, or offWalk an _excluded floor) — 13 points (13 on areas, 0 offWalk), incl. helm, wheelhouse_door, berth_aft, berth_fwd
PASS B15 anchors: helm {x, y, z}; berths — helm (-0.3, -5.65, 3.13); 2 berths (berth_aft top 1.05, deckhead 2.5; berth_fwd top 1.05, deckhead 2.5); also wheel, pilot, nav, lamps, galley, head, ramp, crane, cargo, kedge, liferaft, mast, wellStair
PASS B16 cleats[]: id, type, pos [x, y, z] — 6 (6 bollard): bow_port, bow_star, mid_port, mid_star, quarter_port, quarter_star
PASS B17 washboards[], or an _excluded entry — starboard 0.95 m (pinch 0.645), 7 points; port 0.95 m (pinch 0.645), 7 points
PASS B18 rock {frames, rollA, pitchA, heaveA, period}: the rig's — {"frames":8,"rollA":2.4,"pitchA":1.4,"heaveA":1,"period":3.4}
PASS B19 qa: fitCheck as the rig computes it; character 10.3 — fitCheck 0 outside, worst 0; character 10.3, 30 builds, 13 fixtures, rig b6538bdc01a0
PASS B20 no @1 sidecar and no separate cutaway rig for this hull — the walk is the only sidecar; the room is interiorFaces()
RESULT: all 34 checks pass (landingCraftIsoRig)

# lobsterCarrierIsoRig.js · LobsterCarrierIso.byId('lobster_carrier')
PASS A1 global LobsterCarrierIso, byId(lobster_carrier) — hullIds [lobster_carrier], Lobster collector boat · 14 m (cabin)
PASS A2 faceList(state): every face tagged v, mat, b, db, lv, ro, it:false — 1165 faces; 10721 over 9 states (lids 0, lids 1, derrick 0, derrick 1, hook 0, hook 1, load 0, load 1)
PASS A3 interiorFaces(): the room, tagged it:true, inside the shell (fitCheck <= 0.01 m) — 262 faces; fitCheck 262 faces, 1060 vertices, 0 outside, worst 0 m
PASS A4 doorFaces(t): the leaf, tagged like the exterior; t 0 and 1 differ — 11 faces at 0, 11 at 1, moved; lv bridge (geometry: bridge)
PASS A5 geometry(): hidden-harbours/hull-geometry@1, ids, roles, ghostRoles, dwlZ, levels — dwlZ 0.8; levels main_deck (working_deck, open, sole 1.25), foredeck (foredeck, open, sole 2.45), bridge (bridge, hard, sole 1.27, ceil 3.49), below (below, hard, sole 0.75, ceil 2.39), top (wheelhouse_top, open, sole 3.61)
PASS A6 geometry().cutaway: ghost and gate, each gate list complete (§6.4) — deck: gate [] ⊇ ghost []; bridge: gate [top] ⊇ ghost [top], shows bridge; below: gate [foredeck, bridge, top] ⊇ ghost [foredeck, bridge, top], shows below
PASS A7 paints: every scheme, every mat named; hull <= 16 ramps, room <= 24 — 5 schemes, default buyer-red; ramps hull+room: buyer-red 11+11, buyer-white 12+11, harbour-blue 11+11, bottle-green 10+11, herring-gull 11+11
PASS A8 shade: GAIN, BIAS, LN, BAYER — GAIN 3, BIAS 2.7, LN unit, the same on the global
PASS A9 cell: PX, W, H, pivot, defaultElev — 32 px/m, 512 x 448, pivot (256, 284), elevation 40°
PASS R1 render(dir): the eight facings draw — opaque px 49123 57763 63628 56517 42069 56494 63543 57698
PASS R2 qa.leakPx: room pixels in the closed, uncut picture (render vs renderCut at deck) — perHeading N..NW: 0 0 0 0 0 0 0 0
PASS R3 the room inside the exterior's silhouette, every room face, eight facings — room px outside the exterior, N..NW: 0 0 0 0 0 0 0 0
PASS R4 the gate off, true depth: no room face in front of the closed exterior (> 0.01 m) — room px seen, N..NW: 0 11 0 0 0 0 0 11; through 1-px cracks of the exterior 0 11 0 0 0 0 0 11, the rest ties at the shell; in front: 0 0 0 0 0 0 0 0
PASS R5 renderCut(dir, key): nothing drawn outside the uncut render, 3 keys x 8 facings — px outside, N..NW: deck 0 0 0 0 0 0 0 0; bridge 0 0 0 0 0 0 0 0; below 0 0 0 0 0 0 0 0
PASS B1 walk docs/art/rigs/new-hulls-cargo-kit/gameplay/lobsterCarrierIsoRig.lobster_carrier.walk.json: hidden-harbours/hull-walk@1, rig, exportSymbol, hull — 28458 B; hidden-harbours/hull-walk@1 · lobsterCarrierIsoRig.js · LobsterCarrierIso · lobster_carrier
PASS B2 derivedFromRigSha256: the rig's LF sha256 — 80b1772ce3f8852a27587478550a6182720c806dbbab060ca65d1ffd161069b5
PASS B3 written by the rig: regenerated byte for byte by tools/rig-recipes/hull-walk.mjs — identical (28458 B, LF)
PASS B4 units, frame, loa_m, label, kind, authoring — loa_m 14 (rig 14), beam_m 5, "Lobster collector boat · 14 m", cabin
PASS B5 DWL: the waterline the rig floats at; the flotation table — DWL 0.8 = geometry().dwlZ = byId().DWL; the flotation table has no row for lobster_carrier: this DWL becomes its row at the intake (note §6.7)
PASS B6 cockpitZ: the cockpit sole — cockpitZ 1.25 = level main_deck sole
PASS B7 tags {lv, ro, ghostRoles}: equal to the rig's — 8 lv, 10 ro, ghostRoles shell wall roof lining part tall trim
PASS B8 cell: the rig's — W, H, pivot, pxPerM, defaultElev, order N..NW
PASS B9 house: door, levels, decks (a cabin boat) — hinge door wheelhouse_door (aft, 0.7 x 1.95 m clear, 105°, swept arc of 10 points); levels bridge, below; decks main_deck, foredeck, bridge, below, top
PASS B10 walk.radius, walk.stepTol; walk.areas: id, cut, CCW poly and holes, z or ramp — radius 0.23, stepTol 0.34; 5 areas (4 flat, 1 ramps), 4 holes, cuts deck bridge below
PASS B11 climbs: kind stair or ladder, zMid, cutHi / cutLo, a ramp — companion (stair, 1.27 → 0.75, zMid 1.01, bridge / below)
PASS B12 every standing surface: an area, or an _excluded entry with its reason — main_deck 1.25: working_deck, wheelhouse_doorway …(3) | foredeck 2.45: excluded foredeck | bridge 1.27: working_deck, wheelhouse_doorway …(3) | below 0.75: cuddy_sole | top 3.61: excluded wheelhouse_top. _excluded: 3 area, 2 room, 1 seat, 1 cleat
PASS B13 walk.spawn: on its area — (0, -0.63) on working_deck
PASS B14 interact[]: id, action, reach on its floor (an area, or offWalk an _excluded floor) — 12 points (12 on areas, 0 offWalk), incl. helm, wheelhouse_door, berth_aft, berth_v
PASS B15 anchors: helm {x, y, z}; berths — helm (-0.35, 1.6, 1.78); 2 berths (berth_aft top 1.3, deckhead 2.39; berth_v top 1.3, deckhead 2.39); also wheel, pilot, nav, lamps, tanks, pump, scale, derrick, cargo, fenders, alongside
PASS B16 cleats[]: id, type, pos [x, y, z] — 5 (1 samson_post, 4 cleat): bow, quarter_port, quarter_star, mid_port, mid_star
PASS B17 washboards[], or an _excluded entry — starboard 0.708 m (pinch 0.426), 6 points; port 0.708 m (pinch 0.426), 6 points
PASS B18 rock {frames, rollA, pitchA, heaveA, period}: the rig's — {"frames":8,"rollA":3.4,"pitchA":2,"heaveA":1.4,"period":2.9}
PASS B19 qa: fitCheck as the rig computes it; character 10.3 — fitCheck 0 outside, worst 0; character 10.3, 30 builds, 11 fixtures, rig b6538bdc01a0
PASS B20 no @1 sidecar and no separate cutaway rig for this hull — the walk is the only sidecar; the room is interiorFaces()
RESULT: all 34 checks pass (lobsterCarrierIsoRig)

# islandFerryIsoRig.js · IslandFerryIso.byId('island_ferry')
PASS A1 global IslandFerryIso, byId(island_ferry) — hullIds [island_ferry], Island car ferry · 58 m (ship)
PASS A2 faceList(state): every face tagged v, mat, b, db, lv, ro, it:false — 2995 faces; 22379 over 7 states (rampBow 0, rampBow 1, rampStern 0, rampStern 1, vehicles 0, vehicles 1)
PASS A3 interiorFaces(): the room, tagged it:true, inside the shell (fitCheck <= 0.01 m) — 1117 faces; fitCheck 1117 faces, 4515 vertices, 0 outside, worst 0 m
PASS A4 doorFaces(t): the leaf, tagged like the exterior; t 0 and 1 differ — 22 faces at 0, 22 at 1, moved; lv house, bridge (geometry: house)
PASS A5 geometry(): hidden-harbours/hull-geometry@1, ids, roles, ghostRoles, dwlZ, levels — dwlZ 2.5; levels main_deck (car_deck, open, sole 4), house (passenger_deck, hard, sole 9.02, ceil 11.5), foredeck (bridge_deck, open, sole 11.7), bridge (bridge, hard, sole 11.72, ceil 14.04), below (below, hard, sole 1.3, ceil 3.85), top (wheelhouse_tops, open, sole 14.16)
PASS A6 geometry().cutaway: ghost and gate, each gate list complete (§6.4) — deck: gate [] ⊇ ghost []; car: gate [house, foredeck, bridge, top] ⊇ ghost [house, foredeck, bridge, top]; lounge: gate [foredeck, bridge, top] ⊇ ghost [foredeck, bridge, top], shows house; bridge: gate [top] ⊇ ghost [top], shows bridge; below: gate [main_deck, house, foredeck, bridge, top] ⊇ ghost [main_deck, house, fore
PASS A7 paints: every scheme, every mat named; hull <= 16 ramps, room <= 24 — 4 schemes, default coal-black; ramps hull+room: coal-black 11+12, harbour-blue 11+12, bank-green 11+12, north-grey 10+12
PASS A8 shade: GAIN, BIAS, LN, BAYER — GAIN 3, BIAS 2.7, LN unit, the same on the global
PASS A9 cell: PX, W, H, pivot, defaultElev — 32 px/m, 2112 x 1760, pivot (1056, 1000), elevation 40°
PASS R1 render(dir): the eight facings draw — opaque px 602627 800946 882495 800933 602627 800887 882579 800909
PASS R2 qa.leakPx: room pixels in the closed, uncut picture (render vs renderCut at deck) — perHeading N..NW: 0 0 0 0 0 0 0 0
PASS R3 the room inside the exterior's silhouette, every room face, eight facings — room px outside the exterior, N..NW: 0 0 0 0 0 0 0 0
PASS R4 the gate off, true depth: no room face in front of the closed exterior (> 0.01 m) — room px seen, N..NW: 0 0 0 15 22 7 0 0; through 1-px cracks of the exterior 0 0 0 15 22 7 0 0, the rest ties at the shell; in front: 0 0 0 0 0 0 0 0
PASS R5 renderCut(dir, key): nothing drawn outside the uncut render, 5 keys x 8 facings — px outside, N..NW: deck 0 0 0 0 0 0 0 0; car 0 0 0 0 0 0 0 0; lounge 0 0 0 0 0 0 0 0; bridge 0 0 0 0 0 0 0 0; below 0 0 0 0 0 0 0 0
PASS B1 walk docs/art/rigs/new-hulls-cargo-kit/gameplay/islandFerryIsoRig.island_ferry.walk.json: hidden-harbours/hull-walk@1, rig, exportSymbol, hull — 49151 B; hidden-harbours/hull-walk@1 · islandFerryIsoRig.js · IslandFerryIso · island_ferry
PASS B2 derivedFromRigSha256: the rig's LF sha256 — 88cd6bc3b4189b31e2b6167670b7f16980064b9cefdd33a0e2d44e021a375fca
PASS B3 written by the rig: regenerated byte for byte by tools/rig-recipes/hull-walk.mjs — identical (49151 B, LF)
PASS B4 units, frame, loa_m, label, kind, authoring — loa_m 58 (rig 58), beam_m 15, "Island car ferry · 58 m", ship
PASS B5 DWL: the waterline the rig floats at; the flotation table — DWL 2.5 = geometry().dwlZ = byId().DWL; the flotation table has no row for island_ferry: this DWL becomes its row at the intake (note §6.7)
PASS B6 cockpitZ: the cockpit sole — cockpitZ 4 = level main_deck sole
PASS B7 tags {lv, ro, ghostRoles}: equal to the rig's — 8 lv, 10 ro, ghostRoles shell wall roof lining part tall trim
PASS B8 cell: the rig's — W, H, pivot, pxPerM, defaultElev, order N..NW
PASS B9 house: door, levels, decks (a cabin boat) — hinge door lounge_door (aft, 0.9 x 2 m clear, 105°, swept arc of 10 points); levels house, bridge, below; decks main_deck, house, foredeck, bridge, below, top
PASS B10 walk.radius, walk.stepTol; walk.areas: id, cut, CCW poly and holes, z or ramp — radius 0.23, stepTol 0.34; 14 areas (10 flat, 4 ramps), 21 holes, cuts car deck lounge bridge below
PASS B11 climbs: kind stair or ladder, zMid, cutHi / cutLo, a ramp — crew_stair (stair, 4 → 1.3, zMid 2.65, car / below); passenger_stair (stair, 4 → 9, zMid 6.5, deck / car); bridge_stair_bow (stair, 9 → 11.7, zMid 10.35, deck / deck); bridge_stair_stern (stair, 9 → 11.7, zMid 10.35, deck / deck)
PASS B12 every standing surface: an area, or an _excluded entry with its reason — main_deck 4: car_deck, casing_door_star …(3) | house 9.02: promenade, lounge_doorway …(3) | foredeck 11.7: bridge_deck, wheelhouse_doorway …(3) | bridge 11.72: bridge_deck, wheelhouse_doorway …(3) | below 1.3: crew_quarters | top 14.16: excluded wheelhouse_tops. _excluded: 1 washboards, 1 area, 4 room, 3 seat, 1 clea
PASS B13 walk.spawn: on its area — (0, -9.83) on promenade
PASS B14 interact[]: id, action, reach on its floor (an area, or offWalk an _excluded floor) — 15 points (15 on areas, 0 offWalk), incl. helm, lounge_door, berth_1, berth_2, berth_3, berth_4
PASS B15 anchors: helm {x, y, z}; berths — helm (0, 7, 12.23); 4 berths (berth_1 top 1.85, deckhead 3.85; berth_2 top 1.85, deckhead 3.85; berth_3 top 1.85, deckhead 3.85; berth_4 top 1.85, deckhead 3.85); also wheel, pilot, helmReverse, nav, navReverse, lamps, ramps, cargo, counter, benches, galley, funnels, mast, liferafts
PASS B16 cleats[]: id, type, pos [x, y, z] — 8 (8 bollard): bow_port, bow_star, fore_quarter_port, fore_quarter_star, aft_quarter_port, aft_quarter_star, stern_port, stern_star
PASS B17 washboards[], or an _excluded entry — _excluded washboards: she has none: her sides are plated bulwarks and casings, and the car deck runs wall to wal
PASS B18 rock {frames, rollA, pitchA, heaveA, period}: the rig's — {"frames":8,"rollA":1,"pitchA":0.35,"heaveA":0.9,"period":6.5}
PASS B19 qa: fitCheck as the rig computes it; character 10.3 — fitCheck 0 outside, worst 0; character 10.3, 30 builds, 17 fixtures, rig b6538bdc01a0
PASS B20 no @1 sidecar and no separate cutaway rig for this hull — the walk is the only sidecar; the room is interiorFaces()
RESULT: all 34 checks pass (islandFerryIsoRig)

## island_landing_craft: the fit to character rig 10.3 (30 builds), from the walk's qa.character
   30/30  helm_seated                        drive       seated at the wheel
    0/30  helm_standing                      helm_idle   standing at the wheel · waits on helm_idle.wheelOpts
   30/30  berth_aft                          sleep       the mid-cabin berth, asleep
   30/30  berth_fwd                          sleep       the mid-cabin berth, asleep
   30/30  walk_areas                         walk        walk every area (9 of them) at the walker’s radius 0.23 m
   30/30  stand_wheelhouse                   idle        stand up on wheelhouse
   30/30  stand_below_sole                   idle        stand up on below_sole
   30/30  through_wheelhouse_door            walk        through the wheelhouse_door doorway upright (hinge door, 0.7 x 1.95 m)
   30/30  washboard_starboard                walk        along the starboard washboard, at its pinch
   30/30  washboard_port                     walk        along the port washboard, at its pinch
   30/30  climb_well_stair                   walk        well_stair (a stair), walked as its ramp 2.6 → 1.4 m, upright · waits on stairDown, stairUp
   30/30  climb_stair_below                  walk        stair_below (a stair), walked as its ramp 2.62 → 0.5 m, upright · waits on stairDown, stairUp
    0/30  seats                              -           sit as a passenger (mess_settee) · waits on sit
   the clips this hull waits on: helm_idle.wheelOpts, sit, stairDown, stairUp

## lobster_carrier: the fit to character rig 10.3 (30 builds), from the walk's qa.character
   30/30  helm_seated                        drive       seated at the wheel
    0/30  helm_standing                      helm_idle   standing at the wheel · waits on helm_idle.wheelOpts
   30/30  berth_aft                          sleep       the mid-cabin berth, asleep
   30/30  berth_v                            sleep       the V-berth, asleep
   30/30  walk_areas                         walk        walk every area (5 of them) at the walker’s radius 0.23 m
   30/30  stand_wheelhouse                   idle        stand up on wheelhouse
    8/30  stand_cuddy_sole                   idle        stand up on cuddy_sole
   30/30  through_wheelhouse_door            walk        through the wheelhouse_door doorway upright (hinge door, 0.7 x 1.95 m)
   29/30  washboard_starboard                walk        along the starboard washboard, at its pinch · failing: deckboss
   29/30  washboard_port                     walk        along the port washboard, at its pinch · failing: deckboss
   30/30  climb_companion                    walk        companion (a stair), walked as its ramp 1.27 → 0.75 m, upright · waits on stairDown, stairUp
   the clips this hull waits on: helm_idle.wheelOpts, stairDown, stairUp

## island_ferry: the fit to character rig 10.3 (30 builds), from the walk's qa.character
   30/30  helm_seated                        drive       seated at the wheel
    0/30  helm_standing                      helm_idle   standing at the wheel · waits on helm_idle.wheelOpts
   30/30  berth_1                            sleep       the mid-cabin berth, asleep
   30/30  berth_2                            sleep       the mid-cabin berth, asleep
   30/30  berth_3                            sleep       the mid-cabin berth, asleep
   30/30  berth_4                            sleep       the mid-cabin berth, asleep
   30/30  walk_areas                         walk        walk every area (14 of them) at the walker’s radius 0.23 m
   30/30  stand_lounge                       idle        stand up on lounge
   30/30  stand_wheelhouse                   idle        stand up on wheelhouse
   30/30  stand_crew_quarters                idle        stand up on crew_quarters
   30/30  through_lounge_door                walk        through the lounge_door doorway upright (hinge door, 0.9 x 2 m)
   30/30  through_wheelhouse_door            walk        through the wheelhouse_door doorway upright (hinge door, 0.7 x 2 m)
   30/30  climb_crew_stair                   walk        crew_stair (a stair), walked as its ramp 4 → 1.3 m, upright · waits on stairDown, stairUp
   30/30  climb_passenger_stair              walk        passenger_stair (a stair), walked as its ramp 4 → 9 m, upright · waits on stairDown, stairUp
   30/30  climb_bridge_stair_bow             walk        bridge_stair_bow (a stair), walked as its ramp 9 → 11.7 m, upright · waits on stairDown, stairUp
   30/30  climb_bridge_stair_stern           walk        bridge_stair_stern (a stair), walked as its ramp 9 → 11.7 m, upright · waits on stairDown, stairUp
    0/30  seats                              -           sit as a passenger (lounge_benches, mess_settee) · waits on sit
   the clips this hull waits on: helm_idle.wheelOpts, sit, stairDown, stairUp

RESULT: all 102 checks pass (3 hulls)
```

`extra-checks.mjs`:

```

island_landing_craft  (landingCraftIsoRig.js, cell 800 x 640, pivot 400,368)
PASS  T1  117 base tones named: 22 on the master palette, 95 fleet tones, 0 listed additions
PASS  T2  dith 0 on every paint in 4 schemes; BAYER exported: true
PASS  T6  ramps hull+room per scheme: gulf-blue 10+6, moss-green 11+6, coal-black 11+6, rust-red 10+6 (limits 16 + 24)
PASS  T3  104 pictures (schemes x headings; states, cutaways and worst wear on the default): 0 pixels off the ramps
PASS  T4  0 lone pixels in those 104 pictures
PASS  T5  384 frames (8 headings x 8 rock frames x 6 states): ink spans x 16..783, y 42..604 of 800 x 640; margin 16 px

lobster_carrier  (lobsterCarrierIsoRig.js, cell 512 x 448, pivot 256,284)
PASS  T1  98 base tones named: 0 on the master palette, 98 fleet tones, 0 listed additions
PASS  T2  dith 0 on every paint in 5 schemes; BAYER exported: true
PASS  T6  ramps hull+room per scheme: buyer-red 11+6, buyer-white 12+6, harbour-blue 11+6, bottle-green 10+6, herring-gull 11+6 (limits 16 + 24)
PASS  T3  112 pictures (schemes x headings; states, cutaways and worst wear on the default): 0 pixels off the ramps
PASS  T4  0 lone pixels in those 112 pictures
PASS  T5  448 frames (8 headings x 8 rock frames x 7 states): ink spans x 24..487, y 22..426 of 512 x 448; margin 21 px

island_ferry  (islandFerryIsoRig.js, cell 2112 x 1760, pivot 1056,1000)
PASS  T1  97 base tones named: 0 on the master palette, 97 fleet tones, 0 listed additions
PASS  T2  dith 0 on every paint in 4 schemes; BAYER exported: true
PASS  T6  ramps hull+room per scheme: coal-black 11+6, harbour-blue 11+6, bank-green 11+6, north-grey 10+6 (limits 16 + 24)
PASS  T3  112 pictures (schemes x headings; states, cutaways and worst wear on the default): 0 pixels off the ramps
PASS  T4  0 lone pixels in those 112 pictures
PASS  T5  384 frames (8 headings x 8 rock frames x 6 states): ink spans x 24..2087, y 203..1582 of 2112 x 1760; margin 24 px

RESULT: all extra checks pass (3 hulls)
```

`boat-wear.mjs --boat landing`:

```
block   identical across lobsterBoatIsoRig.js, doryIsoRig.js, new-hulls-cargo-kit/hull-rigs/landingCraftIsoRig.js (181 lines)

== landing (new-hulls-cargo-kit/hull-rigs/landingCraftIsoRig.js)
slots   13 -> 16 of 16: hull boot cream cove deck wood glas buff steel iron blk dark safe scuff grime crust
clean   32 renders: 0 px move
tables  144 tables (4 schemes x 36 conditions): slots in order, lengths kept, dark->light, every tone on the 140-tone pool
shapes  scuff  px per heading 304 522 463 313 0 312 463 527; pieces without a 3x3 core: 0
shapes  grime  px per heading 0 541 795 536 0 536 796 543; pieces without a 3x3 core: 0
shapes  crust  px per heading 0 173 252 174 0 173 251 172; pieces without a 3x3 core: 0
outline 32 renders, clean vs worst alpha: 0 px differ
steps   grime  clean -> used: at SE at least 45845 px move, mean dE >= 0.043
steps   grime  used -> dirty: at SE at least 24640 px move, mean dE >= 0.033
steps   grime  dirty -> filthy: at SE at least 42486 px move, mean dE >= 0.068
steps   finish polished -> dull: at SE at least 19626 px move, mean dE >= 0.051
steps   finish dull -> chalked: at SE at least 23433 px move, mean dE >= 0.087
steps   paint  fresh -> worn: at SE at least 313 px move, mean dE >= 0.066
steps   paint  worn -> peeling: at SE at least 313 px move, mean dE >= 0.178

all checks pass
```
