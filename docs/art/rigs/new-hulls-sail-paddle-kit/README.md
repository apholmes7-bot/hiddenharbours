# New hulls: paddle craft and small sail

Rig source for new hull families, each on the hull layout (`docs/art/hull-layout-spec.md`), each to proof-sheet
quality. Everything here is new and lives in this folder; nothing outside it was changed.

**Nothing here was run in the editor.** No Unity, no GPU and no C# were available where this was made: nothing was
baked, imported or tested in the engine. Every check named below ran on plain Node (v22, no packages, no network).

| hull id | rig | global | what she is | state |
|---|---|---|---|---|
| `sea_kayak` | `hull-rigs/paddleCraftIsoRig.js` | `PaddleCraftIso.byId('sea_kayak')` | 5.2 m touring sea kayak, crew 1 | finished |
| `canoe` | `hull-rigs/paddleCraftIsoRig.js` | `PaddleCraftIso.byId('canoe')` | 4.9 m open canoe, canvas over cedar, crew 2 | finished |
| `sailing_dinghy` | `hull-rigs/dinghyIsoRig.js` | `DinghyIso.byId('sailing_dinghy')` | 4.2 m una-rig sailing dinghy, crew 1 or 2 | finished |
| `banks_schooner` | `hull-rigs/bankSchoonerIsoRig.js` | `BankSchoonerIso.byId('banks_schooner')` | 40 m two-masted gaff fishing schooner, a ship with three rooms | built, **sails furled only**, scenery first: see "Hull 3" |

## Contents

```
README.md                                         this file
hull-rigs/paddleCraftIsoRig.js                    the sea kayak and the canoe (one rig, two hulls through byId)
hull-rigs/dinghyIsoRig.js                         the sailing dinghy
hull-rigs/bankSchoonerIsoRig.js                   the Banks schooner (a ship: rooms, two doors, four cut keys)
gameplay/paddleCraftIsoRig.sea_kayak.walk.json    the kayak's walk (hidden-harbours/hull-walk@1), written by the rig
gameplay/paddleCraftIsoRig.canoe.walk.json        the canoe's walk
gameplay/dinghyIsoRig.sailing_dinghy.walk.json    the dinghy's walk
gameplay/bankSchoonerIsoRig.banks_schooner.walk.json  the schooner's walk
gameplay/dinghyIsoRig.sailing.json                the dinghy's sailing sidecar (hidden-harbours/boat-sailing@1)
checks/hull-walk.mjs                              copy of tools/rig-recipes/hull-walk.mjs, pointed at this kit (diff below)
checks/hull-layout-check.mjs                      copy of tools/rig-recipes/hull-layout-check.mjs, byte for byte
checks/extra-checks.mjs                           tones, dither, isolated pixels, cell border, ramps, shared blocks, flotation, wear
checks/sailing-sidecar.mjs                        writes and re-derives the sailing sidecar
checks/sea-guard.mjs                              can the sea see the inside planking: a port of the bake's sampling
checks/proofs.mjs                                 renders every proof sheet
proofs/*.png                                      the sheets, at 1x and scaled 4x by nearest neighbour (Git LFS)
SHA256SUMS.txt                                    LF sha256 of every text file here
```

## How to run

From the repository root, plain Node 16 or later:

```
node docs/art/rigs/new-hulls-sail-paddle-kit/checks/hull-walk.mjs --write     # write the walks
node docs/art/rigs/new-hulls-sail-paddle-kit/checks/hull-walk.mjs             # derive again: every line must say "same"
node docs/art/rigs/new-hulls-sail-paddle-kit/checks/hull-layout-check.mjs     # 32 checks a hull, every line PASS
node docs/art/rigs/new-hulls-sail-paddle-kit/checks/sailing-sidecar.mjs --write
node docs/art/rigs/new-hulls-sail-paddle-kit/checks/sailing-sidecar.mjs       # must say "same"
node docs/art/rigs/new-hulls-sail-paddle-kit/checks/extra-checks.mjs          # E1 to E8 a hull, every line PASS
node docs/art/rigs/new-hulls-sail-paddle-kit/checks/sea-guard.mjs             # no lining face seen by the sea on both sides
node docs/art/rigs/new-hulls-sail-paddle-kit/checks/proofs.mjs                # the sheets
```

`SHA256SUMS.txt` is regenerated last (the command is at the foot of this file).

## What ran, and what it said

| check | sea_kayak | canoe | sailing_dinghy | banks_schooner |
|---|---|---|---|---|
| walk written, then derived again byte for byte | same | same | same | same |
| `hull-layout-check.mjs` | all 32 pass | all 32 pass | all 32 pass | all 34 pass |
| flotation table row (B5) | no row, as expected | no row | no row | no row |
| sailing sidecar derived again byte for byte | n/a | n/a | same | none written (furled only) |
| `extra-checks.mjs` | all pass | all pass | all pass | all pass (E8 wear does not apply: no wear model) |
| `sea-guard.mjs` (a port of the bake's sampling, not the bake) | pass | pass | pass | pass |

130 layout checks in all, 0 failing.

The checker's own header line names `tools/rig-recipes/hull-layout-check.mjs` and the walks' `authoring` names
`tools/rig-recipes/hull-walk.mjs`: the `WRITER` and `CHECKER` strings were kept as the brief asked, so a walk
written here is the same bytes the repo's own writer gives once the rigs and the `BOATS` rows move.

The character fit (rig 10.3, 30 builds), from each walk's `qa.character`:

- every hull: `walk_areas` 30/30.
- every hull waits on `ladderOn` (none has a ladder: a swimmer comes aboard over the side) and on `sit`
  (every seat; rig 10.3 has no sit clip).
- the kayak and the canoe also wait on `paddle`: there is no paddle clip and no paddle propulsion.
- the schooner: standing in the after cabin, the fo'c'sle and the hold 30/30; both flights of steps and both
  ladders 30/30 as ramps (they wait on `stairUp`, `stairDown`, `ladderOn`); **both entrances 30/30 upright,
  nobody ducks** (see "Hull 3"); the two cabin berths 30/30.
- **the schooner's twelve fo'c'sle bunks score 0/30.** They lie fore and aft along the ship's side in two tiers,
  as a banker's do. The writer's berth fit knows an athwartships berth and a centreline V-berth only. The
  berth type for these is to be added to the walk writer by the local team; they are kept as drawn.

### Not met, or met only in part

- **Hull 3, the Banks schooner: sails furled only.** No set-sail state, no sail pose, no sailing sidecar, no wear
  model. See "Hull 3" below.
- **Night proof: skipped.** The rigs do not render time of day and none has a lamp option; none of these three
  hulls carries a fixed lamp (the walks say so in `_excluded`). The schooner carries three lamps as boxes and
  as `anchors.navLamps`; they do not light.
- **Cutaway proof: the schooner only** (`banks_schooner-5-cutaway`). The other three are open boats: one cut
  key, `deck`, which lifts nothing.
- **Isolated pixels: the "0" is true of these pictures only.** E3 reads the pictures `render()` makes, after the
  painter's tidy pass (a lone pixel takes its neighbours' majority tone; the silhouette never changes). The game
  does not draw those pictures: it draws the baked mesh, so the tidy pass is not in the game, and a result of 0
  here says nothing about the bake. What the bake will meet is the count with the tidy off, the faces alone:
  kayak 3 515 over 128 test renders, canoe 3 558 over 112, dinghy 13 350 over 304, schooner 4 479 over
  28 (fewer renders on her big cell). They come from thin parts crossing tone steps. Two cheap cuts were made
  in the shapes: a bar about a pixel thick now carries one tone on all four sides (wires, ratlines, sheets,
  straps), and the dinghy's sail is one flat tone. What is left is mostly pixel-wide parts lying across deck
  planks and ribs.
- **Wear** follows `docs/art/boat-wear-and-upkeep.md` with the shared block copied verbatim from `doryIsoRig.js`
  (E6 compares the bytes). The schooner has no wear model. Each of the other hulls has three marks; none is smaller than 3 x 3 px where it shows largest (E8).
  The marks are whole faces of deck, sole or planking: they are flat patches, not shaped stains.

## The hulls

Numbers are the rigs' own. "Ramps" counts distinct ramps in the default scheme's paint table.

| | sea_kayak | canoe | sailing_dinghy |
|---|---|---|---|
| LOA / beam | 5.2 m / 0.55 m | 4.9 m / 0.90 m | 4.2 m / 1.40 m |
| DWL (above keel bottom) | 0.125 m | 0.13 m | 0.14 m |
| how DWL was set | loft under DWL carries 117 kg; design 115 (boat 25, paddler 80, gear 10) | 216 kg; design 212 (boat 32, two paddlers 160, gear 20) | 248 kg; design 250 (boat 85, two aboard 150, gear 15) |
| crew | 1 | 2 | 1 or 2 |
| levels, rooms, doors | open boat: `main_deck` sole, no room, no door | same | same |
| walk area | `cockpit` (the paddler's feet) | `bottom`, a centre strip 2.67 m long | `cockpit`, between the tanks |
| faces (clean / worst wear) | 473 / 483 | 539 / 549 | 439 (sail lowered), 607 (set, with its seams and battens) / +13 |
| hull ramps (limit 16) | 5 to 6 by scheme | 5 to 6 | 8 to 9 |
| room ramps (limit 24) | no room | no room | no room |
| cell | 192 x 164, pivot (96, 94) | same cell | 256 x 288, pivot (128, 214) |
| schemes | lobster-red (default), oilskin-yellow, sea-glass, atlantic-blue, harbour-white, squall-grey | canvas-green (default), canvas-red, cedar-strip, dory-buff, harbour-white, squall-grey | harbour-white (default), lobster-red, atlantic-blue, sea-glass, oilskin-yellow, squall-grey, tar-black |
| sail area | none | none | 7.38 m2 (P 4.78, E 2.60), SA/D 19.0 |
| rock | 5.0 deg roll, 2.2 s | same | 4.0 deg roll, 2.4 s |

**Sea kayak.** A closed deck peaked forward of one real cockpit hole (oval, coaming, inner well, seat and back
band), three hatches, three deck straps, carry toggles, a flip-up rudder (`rudder` -1..1, `rudderUp` 0..1, tag 7),
a 2.2 m double paddle (tag 6: stowed on the foredeck, or in hand at `stroke` 0..1).

**Canoe.** Symmetric, canvas outside and varnished cedar inside, ash gunwales, end decks, ribs every 0.30 m, two
caned seats, a carrying yoke and a thwart, painter ring and coil, a spare paddle (a fit), and the stern paddler's
paddle (tag 6: stowed, or in hand at `stroke` 0..1 on `paddleSide`).

**Sailing dinghy.** Foredeck over a bow tank, side decks over side tanks, aft deck over a stern tank, an open
cockpit with a false floor, a centreboard trunk under a thwart, a transom-hung rudder with a kick-up blade, tiller
and extension, toe straps, an unstayed tapered mast through the foredeck, one sail. States: `hoist` 0..1 (0, the
default, is lowered and rolled on the boom), `main` (sheet), `awa` / `aws` (apparent wind), `boom` (an explicit
angle), `board` 0..1, `rudder` -1..1, `rudderUp` 0..1, `crew` (how many aboard, 0 by default), `heelDeg` (held to 25 with crew aboard, to 6 with none), `underbody`, `frame`. The sail is
pose by the law the sloops use, cut to one sail. No class, no insignia, no sail number: the scheme colours the
sail's head panel and nothing else.

### The paddle has no propulsion behind it

`BoatHullDef` drives a hull by Oars, Engine or Sail. So the paddle is published as a part group (tag 6,
`partFaces('paddle', { stroke })`), with its grips and its stroke arc in `geometry().parts` and `anchors.paddle`
in the walk, and nothing here pretends it moves the boat. "Paddling" is on the import list as new work.

### The dinghy's sailing sidecar is not written by the sail kit's own writer

`sail-rig-kit/_sailKit.js` writes that file for the two sloops: its `HULLS` table is those two and its `sailing()`
reads a headsail, a forestay, a wheel, winches and a companionway door on every line. It cannot be pointed at a
una rig without editing it, and the kit may not be edited. `checks/sailing-sidecar.mjs` therefore:

- loads `_sailKit.js` where it lies, untouched, and calls its `hullForm()`, `autoTrim()` and `G_SHAPE`;
- copies the polar's light-air cap `R` (private to the kit) value for value, and the kit's formulae;
- writes the same sections under the same names, with the headsail rows left out, `SAIL_PLAN.headsail: "none"`,
  and `I_m` / `J_m` null (no foretriangle; the mast is unstayed).

Every field `SailingSidecarReader.cs` reads by name is present. The reader itself was not run.

## Art rules, and where a line was thickened

- 32 px a metre, the fleet's 40 degree camera and upper-left key, eight headings. `KEYLINE_DEFAULT = false`: no
  outline. Every paint's `dith` is 0; `BAYER` is still exported. Shading comes from `GAIN`, `BIAS`, `LN` only.
- **Palette: nothing was added.** Every tone is on the master `.gpl` or is a ramp copied value for value from
  `doryIsoRig.js` or `sloopIsoRig.js` (each ramp's source is beside it in the rig). The one built ramp is `BLUE`,
  made of the master palette's sea tones in order. E1 reads every paint table and every painted pixel back.
- **Thickened to one fleet pixel or more** (1 px = 31 mm), because a thinner part breaks into single pixels:
  - paddle shafts: 36 mm square (a real shaft is about 30 mm round);
  - kayak deck straps: 60 mm wide (real bungee about 6 mm); carry toggles likewise oversize;
  - canoe ribs: 56 mm wide (real about 45 mm);
  - dinghy mainsheet and kicker: 32 mm square (real rope about 8 mm);
  - dinghy tiller extension: 34 mm square (real about 20 mm); toe straps 60 mm (real 50 mm);
  - dinghy mast: 92 mm at the deck to 68 mm at the head (a real one is about 60 to 35 mm): it reads at every
    heading and is the most overdrawn part in the kit.

## Proofs

`proofs/<hull>-<n>-<sheet>.png` at 1x, and `...-4x.png` scaled by nearest neighbour. All were looked at, at 1x.

| sheet | what it shows |
|---|---|
| `-1-headings` | eight headings, default scheme. The dinghy: a lowered row and a row set on a beam reach |
| `-2-schemes` | every scheme at SE (the dinghy with her sail set on the port tack, so the hull shows) |
| `-3-states` | the state strip at SE. The dinghy: two more rows through the points of sail, both tacks |
| `-4-plan` | the deck plan drawn from the walk file alone, with a numbered key and a 1 m bar; the schooner has a panel per cut key that has areas |
| `-5-cutaway` | the schooner only: all four cut keys at SE and NW |
| `kit-6-lineup` | 1x only: dory, punt, sloop 30 (set and stowed), side dragger, each from its own rig, then these hulls; a colour row and a solid black row on one baseline |
| `-7-wear` | cleanest and worst wear at eight headings (not the schooner) |

The schooner's cell is 1920 x 1376. On her sheets every cell is trimmed to the painted box of that sheet (the
same box for each cell) and laid four to a row; the 4x sheets are cut into `-4x-a`, `-4x-b` pieces no wider than
16 000 px.

Faults found on the sheets and fixed:

- kayak: the stowed paddle along the side deck rendered as fragments (moved to the foredeck centreline); the
  cockpit read pale (darker well and sole); the kicked-up rudder blade floated off the stern (angle corrected);
  the blue scheme's palest tone made one jarring facet (ramp limited to the four darker sea tones).
- canoe: the painter coil and the stowed paddles sank through the bottom (raised); the stems read as trim, not
  hull (repainted); both hulls floated too high for their weight (DWL set from the loft's displacement).
- dinghy: the mast broke into dashes (thickened); the lobster-red scheme's white sail head vanished on the sail
  (made red); the underbody rudder ran off the cell (blade shortened to 0.72 m, cell made 8 px taller); the
  scheme sheet's sail hid the hull (shown on the other tack).
- schooner: a ladder's foot went through the cabin sole (shortened); the fo'c'sle was too low to stand in for
  five builds (sole lowered to 1.93 m clear); the cabin berths were too short for five builds (lengthened);
  the salt in the hold pens was the brightest thing on the sheet (one tone down); the dory that swings out did so
  on the side away from the SE camera (now the port nest's top dory).

Changed after review (same order as the review):

1. schooner hull: new lines. Raked curved stem, long counter, 32.0 m on the waterline, a sheer rising 1.9 m to
   the bow (was a plumb stem, a near-straight sheer and 39.3 m on the waterline).
2. schooner dress: deadeyes, lanyards, channels and ratlines; mast hoops; booms with jaws and gaffs lowered on
   the rolls; fife rails, gurry kids, barrels, coils, a planked deck, a wale. Furled sails round and two tones
   down. The dory's falls now hang from the spring stay, clear of both sets of shrouds.
3. schooner fo'c'sle: the galley stove and twelve bunks in two tiers (was four berths and no stove).
4. schooner entrances: two companions with no lintel under slides, each with a ladder; nobody ducks.
5. dinghy: with nobody aboard she leans 6 degrees at most (`crew`, `HEEL.empty`); the sail has seams, a reef band
   and battens and is one flat tone, so it no longer patches on a close reach. The sidecar is written with crew
   aboard and carries `empty_max_deg`.
6. canoe: the sheer sweeps up 0.26 m to recurved stems and her sides stand near plumb, so her canvas shows from
   SE and NW. Fuller in the bilge, she floats at 0.13 m (was 0.14) with the same 212 kg.
7. schooner sprite cost and her spars as a part: under "Hull 3".
8. lone pixels: said plainly above; thin bars carry one tone. The counts with the tidy off hardly moved
   (kayak 3 500 to 3 515, canoe 3 500 to 3 201, dinghy 12 700 to 13 039 with the new seams, schooner 3 100 to
   4 485 with the new rigging): the cheap cut was not enough to matter, and the rest is pixel-wide parts over
   stepped tones.

Changed after the first bake:

- canoe lining. The bake found lining vertices under her waterline baked as outside surface: 13 at first, 3 after
  a first correction that only lifted the lining's foot. The cause was in the segments by the stems, where the
  bottom twists: the planking there was cut on the other diagonal from the outer face under it, so it dipped
  through the canvas, and it also ran into the stems. Now her planking's bottom is the outer bottom itself, drawn
  in to 0.88 of its breadth and lifted 0.048 m (`LINING_FOOT`, the dory's figure), cut corner for corner as the
  outer faces are; up the sides it runs to 0.02 m inside the sheer; and it stops two segments short of each stem,
  where a face closes it under the end deck. Her ribs follow it and her sole is 0.05 m (was 0.03). Lines,
  flotation, seats, paddles and schemes are unchanged.
- sailing dinghy sole (not yet baked; found by the new check below). Her flat sole ran out to the tanks
  everywhere, and forward of amidships the bottom rises above it, so the sole's corners and the tanks' feet came
  through the bottom. The sole now stops 0.03 m over the outer skin, a bilge panel climbs from its edge to the
  tank's foot, and the bulkheads are cut to match. Her walk is unchanged: at the forward corners a figure's feet
  are on the bilge panel, up to 0.08 m over the sole's height.
- schooner taffrail. The inside of her bulwark met the transom's plane at the counter, 1.45 m over her
  waterline. It now stops 0.03 m short of it.
- `checks/sea-guard.mjs` is new: a Node port of the sampling in the bake's interior classifier (the C# is read,
  not changed). Run on the rigs as first pushed it reports the fault the bake reported on the canoe, on the same
  face; it now passes on all four hulls, every lining face unseen by the sea. It is the same arithmetic in
  doubles, not the bake, so a pass here still has to be confirmed by a bake.
- The sea kayak's faces are unchanged; her walk is restamped only because the two hulls share a rig file. The
  lone-pixel counts with the tidy off moved with the new faces: canoe 3 201 to 3 558, dinghy 13 039 to 13 350,
  schooner 4 485 to 4 479.

What still reads wrong:

- **At 1x the kayak is a sliver**: 0.55 m of beam is 17 px, and at N and S she is a few pixels wide. She is
  right to scale beside the dory, but her deck detail (straps, hatches) is at the limit of what reads.
- **The dinghy's sail is one flat tone** with panel seams, a reef band and three battens. It no longer breaks
  into patches, but it also no longer answers the light: both sides and every heading are the same cloth tone.
- **Edge-on sails.** With the wind abeam and the boat heading E or W the sail is nearly edge-on to the camera
  and reads as a line. That is the camera, not a fault, but a player will see it.
- **Wear marks are rectangles** of deck or sole, as said above.
- **The schooner's hull is hard-chined.** The loft has one chine a side, so her bilge is a knuckle, not a round;
  her counter ends in a small flat transom, not an ellipse; her sternpost is a slope between two stations.
- **Her deck planks are wide**: eight strakes a side, every other one a tone apart, where a real deck has thirty.
- **Her decks are flat** (the walk wants one height an area) while her rail sweeps up 1.9 m: the bulwark is
  0.65 m high amidships and 1.3 m at the break of the fo'c'sle.
- **Her standing rigging is one pixel wide** and long. The ratlines are one pixel too, 0.42 m apart.
- **Her cutaway draws a room over the ship**, not inside a cut hull, and under `focsle` the space left by the
  lifted deck is the hull's dark inside.
- **The dory over the side hangs on two straight falls** from blocks on pendants under the spring stay: clear of
  both sets of shrouds, but no davit or tackle detail. From some headings it still crosses the shrouds on screen.
- **Her wheel does not turn** and her rudder is not drawn (it is under the counter, below the waterline).
- **The canoe's recurved stems are three facets** at 0.2 m stations: they read as upswept ends, less as a curve.
- On the line-up the punt and the sloop 30 keep the dark edge line their own painters always draw (they take no
  option to drop it); the dory, the side dragger and this kit's hulls are drawn without one. The sheet says so.

## Hull 3: the Banks schooner

Scenery first, rooms second (settled). Built to the brief's required state: sails furled.

- **What she is.** 40 m on deck, 8 m of beam, 4.5 m of draught, 359 t under her waterline, **32.0 m on the
  waterline**: a raked stem curving up out of a cut-away forefoot, 2.4 m of overhang forward, a counter 5.2 m
  long aft, a sheer lowest abaft amidships that rises 1.9 m to the stem head. Two masts with topmasts and hoops,
  a bowsprit 9 m beyond the stem, a black hull with a wale and a sheer stripe, a fo'c'sle head 1.05 m above the
  main deck, a fish hatch with two gurry kids abaft it, eight dories in two nests of four (the dory rig's own
  lines), fife rails, barrels, coils of line, a windlass, bitts, catheads, a wheel and a binnacle abaft a cabin
  trunk with a skylight. Shrouds with deadeyes, lanyards, channels and ratlines. No name.
- **Furled sails.** Fore and main rolled on their booms, round in section, two tones below white, gasketed, each
  with its gaff lowered on the roll and its jaws at the mast; the jumbo on its boom; the jib on the bowsprit.
- **Levels and cut keys.** `deck` lifts nothing. `cabin` lifts the trunk's top and shows the after cabin (two
  berths, settee lockers, a table, a stove, the companion ladder). `focsle` lifts the fo'c'sle head and shows the
  fo'c'sle: **the galley stove and the cook's dresser at its after end, twelve bunks in two tiers** down the
  sides, the scuttle ladder. `hold` lifts the hatch and the dories and shows the fish hold.
- **Entrances: nobody ducks.** `cabin_companion` is an opening in the trunk's aft wall with no lintel, under a
  slot in the trunk's top shut by a slide. `focsle_scuttle` is a box on the fo'c'sle head, open aft with no
  lintel, whose whole top is a slide. Slide forward and drop boards out, a figure walks in upright with its
  head in the open slot and goes down a ladder; the head is below the deckhead before the slot ends, and there
  is 2.25 m clear at the cabin ladder's foot and 2.18 m at the fo'c'sle's. Each door's `z1` is not a lintel:
  it is the sill plus the 2.0 m published clear, and `wallTopZ` says where the wall really stops. The fit
  reports both 30/30 upright.
- **States.** `dory` 0..1: the port nest's top dory lifts, swings out and lowers to just over the water.
  `doorOpen` 0..1 runs both slides.
- **Schemes.** `banker-black` (default), `white-stripe`, `squall-grey`, `spruce-green`. No new tone.
- **Walked:** the main deck, the fo'c'sle head, the two flights of steps, both entrances, both ladders, the cabin
  sole, the fo'c'sle sole. **Not walked** (`_excluded`): the fish hold (drawn only), the trunk top, the bows
  forward of the windlass, the counter, the bowsprit, aloft.
- **Not done.** Sails set, any sail pose, a sailing sidecar, wear, a turning wheel, a drawn rudder.

### What her sprite costs, and her spars as a part

Her cell is 1920 x 1376. Uncompressed RGBA that is 10.1 MiB a heading and **80.6 MiB for eight headings**; each
cut key or state baked as its own set costs the same again. Most of the cell is empty air round the rigging.
Trimmed to the painted box of each heading:

| eight headings, RGBA, trimmed | MiB | largest box |
|---|---|---|
| whole ship | 33.0 | 1616 x 896 (E, W) |
| hull and deck only (`render(dir, { only: 'hull' })`) | 13.4 | 1280 x 248 (E, W) |
| spars only (`render(dir, { only: 'spars' })`) | 31.7 | 1616 x 825 (E, W) |

**Yes, her masts can be a separate part.** Everything aloft is one level (`rigging`): masts, topmasts, booms,
gaffs, furled sails, bowsprit, standing rigging, lamps. `partFaces('spars')` returns it (1 414 of her 5 164
faces) and none of it moves, so the hull can be baked without it at 13.4 MiB. The spars as a second sprite save
nothing (31.7 MiB: a tall thin box of mostly air); as mesh they cost only their faces. *Recommend:* hull and deck
as the sprite, spars as mesh or as a strip atlas of the two masts and the bowsprit. Sheet 3 shows both halves.

## Import list

Plain words, for whoever lands this. Nothing below was done.

1. **Move the rigs** to `docs/art/rigs/`: `paddleCraftIsoRig.js`, `dinghyIsoRig.js`, `bankSchoonerIsoRig.js`.
2. **Move the walks** to `docs/art/rigs/gameplay/`: the four `*.walk.json`. Do not edit them: after step 3 run
   `node tools/rig-recipes/hull-walk.mjs` and they must come out `same`, since the rig's LF sha256 is stamped in
   and the writer string is already the repo's.
3. **Add one row each to `BOATS` in `tools/rig-recipes/hull-walk.mjs`:**
   ```
   { rig: 'paddleCraftIsoRig.js', sym: 'PaddleCraftIso', hull: 'sea_kayak' },
   { rig: 'paddleCraftIsoRig.js', sym: 'PaddleCraftIso', hull: 'canoe' },
   { rig: 'dinghyIsoRig.js', sym: 'DinghyIso', hull: 'sailing_dinghy' },
   { rig: 'bankSchoonerIsoRig.js', sym: 'BankSchoonerIso', hull: 'banks_schooner' },
   ```
4. **Move the sailing sidecar** to `docs/art/rigs/gameplay/sail/dinghyIsoRig.sailing.json`, and decide who owns
   its writer: either `checks/sailing-sidecar.mjs` moves to `tools/rig-recipes/`, or `_sailKit.js` learns a una
   rig (a `headsail: false` flag on a `HULLS` row, guarding the jib, forestay, wheel, winch and door lines).
5. **Flotation table** (`FleetFlotationTableTests.cs`): four new rows, from each walk's `DWL` and
   `qa.flotation`: `sea_kayak` 0.125 m, `canoe` 0.13 m, `sailing_dinghy` 0.14 m, `banks_schooner` 4.5 m.
6. **Defs to make** (ids are append-only; none exists yet, searched): `boat.sea_kayak`, `boat.canoe`,
   `boat.sailing_dinghy`, `boat.banks_schooner`. Each needs its hull mesh and visual from the bake, its deck from the walk, no interior (the schooner: three rooms, two doors, four cut keys),
   a fuel/speed block (no engine: zero fuel), a voyage block, and paint entries for the schemes listed above.
   The dinghy also needs a sail polar asset: `POLAR_REFERENCE` in her sidecar is a starting point, not a claim.
7. **New work the hulls wait on:**
   - **paddling**: a propulsion mode (or a ruling that it rides on rowing), and paddle clips for rig 10.3, double
     (kayak) and single (canoe, either side). Grips and arcs are published.
   - **the sit clip**: every seat on the three small hulls; without it the helm stands (`stand` in each `helm` interact).
   - **`ladderOn`** or its like for coming aboard from the water over a gunwale or side deck.
   - **the schooner**: the fore-and-aft berth type in the walk writer (the local team's); the dory leaving the ship as its own boat once it is over the side; her sails, if she is to sail.
   - **the dinghy's crew**: changing sides on a tack, ducking the boom (1.06 m over the sole), hiking.
8. **`docs/art/rigs/README.md` and `RIG-EDIT-LISTS.md`**: add the three rigs to their lists (not touched here).
9. Nothing under `Assets/` and no `.gitattributes` change is needed for these files: `*.png` is already LFS.

## Settled by review

- Paddling rides on the game's rowing system first; the published grips and stroke arc stay.
- The dinghy is a player boat and uses the sloops' sidecar form for now; the local team gives the sail kit a
  one-sail option.
- Fore-and-aft berths: the local team adds that berth type to the walk writer; the schooner's are kept as drawn.
- The schooner is scenery first, rooms second.
- Sizes and default colours stay.

## Questions for the project lead

1. **The schooner's spars**: mesh, or a strip atlas of the two masts and the bowsprit? (Costs above.)
   *Recommend mesh.*
2. **The dinghy's empty heel cap is 6 degrees** (`HEEL.empty`). Is that the right look, and should the game
   pass `crew` or its own `heelDeg`?
3. **The schooner's flat decks under a rising rail** (above): accept, or should the walk carry a deck that
   follows the sheer? That is a change to the layout, not to this rig.

## Could not be verified without the editor

- the bake itself: mesh, atlas, pivots, the facing measurement, the waterline cut at DWL;
- `SailingSidecarReader` and the deck reader on these files;
- how the water shader meets a hull this small and this low (0.2 to 0.4 m of freeboard);
- the character on the boats: the fit is computed from rig 10.3's numbers, never seen;
- performance and atlas size (the dinghy's cell is 256 x 288 at eight headings, times her sail states).

## Tool diffs

`checks/hull-layout-check.mjs` is identical to `tools/rig-recipes/hull-layout-check.mjs`.

`diff tools/rig-recipes/hull-walk.mjs checks/hull-walk.mjs`:

```
29c29
< export const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
---
> export const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..', '..', '..', '..');
33,41c33,36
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
>   { rig: 'paddleCraftIsoRig.js', sym: 'PaddleCraftIso', hull: 'sea_kayak' },
>   { rig: 'paddleCraftIsoRig.js', sym: 'PaddleCraftIso', hull: 'canoe' },
>   { rig: 'dinghyIsoRig.js', sym: 'DinghyIso', hull: 'sailing_dinghy' },
>   { rig: 'bankSchoonerIsoRig.js', sym: 'BankSchoonerIso', hull: 'banks_schooner' },
53,54c48,49
< export const rigPath = (boat) => path.join(ROOT, 'docs/art/rigs', boat.rig);
< export const walkPath = (boat) => path.join(ROOT, 'docs/art/rigs/gameplay', boat.rig.replace(/\.js$/, '') + '.' + boat.hull + '.walk.json');
---
> export const rigPath = (boat) => path.join(ROOT, 'docs/art/rigs/new-hulls-sail-paddle-kit/hull-rigs', boat.rig);
> export const walkPath = (boat) => path.join(ROOT, 'docs/art/rigs/new-hulls-sail-paddle-kit/gameplay', boat.rig.replace(/\.js$/, '') + '.' + boat.hull + '.walk.json');
```

## Blocks copied

- the camera, the painter and the tone arithmetic: `doryIsoRig.js`'s, restated in the shared "HULL KIT" block that
  all three rigs carry word for word (E6 compares them);
- the BOAT WEAR block: `doryIsoRig.js`'s, verbatim between its markers (E6 compares the bytes);
- the ramps: `doryIsoRig.js` and `sloopIsoRig.js`, value for value;
- the pose law, the trim law and the polar's shape: the sail kit's.
- the schooner's dories: `doryIsoRig.js`'s offsets table, value for value (`DORY_T` in her rig); the dory rig
  is read, not loaded or changed.

## Checksums

`SHA256SUMS.txt` holds the LF sha256 of every text file in this folder but itself, written last by:

```
cd docs/art/rigs/new-hulls-sail-paddle-kit && node -e "const fs=require('fs'),c=require('crypto');const w=(d)=>fs.readdirSync(d,{withFileTypes:true}).flatMap(e=>e.isDirectory()?w(d+'/'+e.name):[d+'/'+e.name]);fs.writeFileSync('SHA256SUMS.txt',w('.').map(f=>f.slice(2)).filter(f=>/\.(js|mjs|json|md)$/.test(f)).sort().map(f=>c.createHash('sha256').update(fs.readFileSync(f,'utf8').replace(/\r\n/g,'\n')).digest('hex')+'  '+f).join('\n')+'\n')"
```
