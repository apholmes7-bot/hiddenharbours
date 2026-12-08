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
| `banks_schooner` | (none) | (none) | 40 m two-masted fishing schooner | **not built**: see "Hull 3" |

## Contents

```
README.md                                         this file
hull-rigs/paddleCraftIsoRig.js                    the sea kayak and the canoe (one rig, two hulls through byId)
hull-rigs/dinghyIsoRig.js                         the sailing dinghy
gameplay/paddleCraftIsoRig.sea_kayak.walk.json    the kayak's walk (hidden-harbours/hull-walk@1), written by the rig
gameplay/paddleCraftIsoRig.canoe.walk.json        the canoe's walk
gameplay/dinghyIsoRig.sailing_dinghy.walk.json    the dinghy's walk
gameplay/dinghyIsoRig.sailing.json                the dinghy's sailing sidecar (hidden-harbours/boat-sailing@1)
checks/hull-walk.mjs                              copy of tools/rig-recipes/hull-walk.mjs, pointed at this kit (diff below)
checks/hull-layout-check.mjs                      copy of tools/rig-recipes/hull-layout-check.mjs, byte for byte
checks/extra-checks.mjs                           tones, dither, isolated pixels, cell border, ramps, shared blocks, flotation, wear
checks/sailing-sidecar.mjs                        writes and re-derives the sailing sidecar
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
node docs/art/rigs/new-hulls-sail-paddle-kit/checks/proofs.mjs                # the sheets
```

`SHA256SUMS.txt` is regenerated last (the command is at the foot of this file).

## What ran, and what it said

| check | sea_kayak | canoe | sailing_dinghy |
|---|---|---|---|
| walk written, then derived again byte for byte | same | same | same |
| `hull-layout-check.mjs` | all 32 pass | all 32 pass | all 32 pass |
| flotation table row (B5) | no row, as expected | no row | no row |
| sailing sidecar derived again byte for byte | n/a | n/a | same |
| `extra-checks.mjs` E1 to E8 | all pass | all pass | all pass |

The checker's own header line names `tools/rig-recipes/hull-layout-check.mjs` and the walks' `authoring` names
`tools/rig-recipes/hull-walk.mjs`: the `WRITER` and `CHECKER` strings were kept as the brief asked, so a walk
written here is the same bytes the repo's own writer gives once the rigs and the `BOATS` rows move.

The character fit (rig 10.3, 30 builds), from each walk's `qa.character`:

- every hull: `walk_areas` 30/30.
- every hull waits on `ladderOn` (none has a ladder: a swimmer comes aboard over the side) and on `sit`
  (every seat; rig 10.3 has no sit clip).
- the kayak and the canoe also wait on `paddle`: there is no paddle clip and no paddle propulsion.

### Not met, or met only in part

- **Hull 3, the Banks schooner, is not built.** See below.
- **Night proof: skipped.** The rigs do not render time of day and none has a lamp option; none of these three
  hulls carries a fixed lamp (the walks say so in `_excluded`).
- **Cutaway proof: none.** It is asked of the schooner only. The three hulls here are open boats: one cut key,
  `deck`, which lifts nothing.
- **Isolated pixels.** The published pictures have none (E3: 0 over every heading, scheme and state). That is
  after the painter's tidy pass, which gives a lone pixel its neighbours' majority tone and never changes the
  silhouette. With the tidy off, the faces alone leave about 3 500 lone pixels over the kayak's 128 test
  renders, 3 500 over the canoe's 112 and 12 700 over the dinghy's 288: thin parts (straps, ribs, sheets) crossing
  tone steps. If the bake paints from `faceList()` with its own painter rather than calling `render()`, it will
  see those and should run the same pass (`despeckle` in the shared block).
- **Wear** follows `docs/art/boat-wear-and-upkeep.md` with the shared block copied verbatim from `doryIsoRig.js`
  (E6 compares the bytes). Each hull has three marks; none is smaller than 3 x 3 px where it shows largest (E8).
  The marks are whole faces of deck, sole or planking: they are flat patches, not shaped stains.

## The hulls

Numbers are the rigs' own. "Ramps" counts distinct ramps in the default scheme's paint table.

| | sea_kayak | canoe | sailing_dinghy |
|---|---|---|---|
| LOA / beam | 5.2 m / 0.55 m | 4.9 m / 0.90 m | 4.2 m / 1.40 m |
| DWL (above keel bottom) | 0.125 m | 0.14 m | 0.14 m |
| how DWL was set | loft under DWL carries 117 kg; design 115 (boat 25, paddler 80, gear 10) | 208 kg; design 212 (boat 32, two paddlers 160, gear 20) | 248 kg; design 250 (boat 85, two aboard 150, gear 15) |
| crew | 1 | 2 | 1 or 2 |
| levels, rooms, doors | open boat: `main_deck` sole, no room, no door | same | same |
| walk area | `cockpit` (the paddler's feet) | `bottom`, a centre strip 2.67 m long | `cockpit`, between the tanks |
| faces (clean / worst wear) | 473 / 483 | 471 / 481 | 403 (sail lowered), 443 (set) / +13 |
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
angle), `board` 0..1, `rudder` -1..1, `rudderUp` 0..1, `heelDeg` (held to 25), `underbody`, `frame`. The sail is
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
| `-4-plan` | the deck plan drawn from the walk file alone, with a numbered key and a 1 m bar |
| `kit-6-lineup` | 1x only: dory, punt, sloop 30 (set and stowed), side dragger, each from its own rig, then these hulls; a colour row and a solid black row on one baseline |
| `-7-wear` | cleanest and worst wear at eight headings |

Faults found on the sheets and fixed:

- kayak: the stowed paddle along the side deck rendered as fragments (moved to the foredeck centreline); the
  cockpit read pale (darker well and sole); the kicked-up rudder blade floated off the stern (angle corrected);
  the blue scheme's palest tone made one jarring facet (ramp limited to the four darker sea tones).
- canoe: the painter coil and the stowed paddles sank through the bottom (raised); the stems read as trim, not
  hull (repainted); both hulls floated too high for their weight (DWL set from the loft's displacement).
- dinghy: the mast broke into dashes (thickened); the lobster-red scheme's white sail head vanished on the sail
  (made red); the underbody rudder ran off the cell (blade shortened to 0.72 m, cell made 8 px taller); the
  scheme sheet's sail hid the hull (shown on the other tack).

What still reads wrong:

- **At 1x the kayak is a sliver**: 0.55 m of beam is 17 px, and at N and S she is a few pixels wide. She is
  right to scale beside the dory, but her deck detail (straps, hatches) is at the limit of what reads.
- **The dinghy's sail is plain.** Flat cloth with a coloured head: no battens, no seams, no window. It reads as
  a sail at every heading but is the least worked surface here.
- **The dinghy heels with nobody aboard.** The pose law leans her to leeward as the sloops lean; a real dinghy is
  held up by her crew sitting out, which a rig does not draw. Empty and heeled she looks close to going over.
- **Edge-on sails.** With the wind abeam and the boat heading E or W the sail is nearly edge-on to the camera
  and reads as a line. That is the camera, not a fault, but a player will see it.
- **Wear marks are rectangles** of deck or sole, as said above.
- On the line-up the punt and the sloop 30 keep the dark edge line their own painters always draw (they take no
  option to drop it); the dory, the side dragger and this kit's hulls are drawn without one. The sheet says so.

## Hull 3: the Banks schooner was not built

The brief makes her conditional on hulls 1 and 2 being finished first. They are, but she is a ship in the layout's
sense (rooms, door leaves, stairs, a cutaway key per level, interior faces that must lie inside the exterior at
every heading) and was not started in this pass. Her `BOATS` row is left out of `checks/hull-walk.mjs` so the
checker runs clean. Nothing of her is in this folder; `boat.banks_schooner` is not used anywhere.

## Import list

Plain words, for whoever lands this. Nothing below was done.

1. **Move the rigs** to `docs/art/rigs/`: `paddleCraftIsoRig.js`, `dinghyIsoRig.js`.
2. **Move the walks** to `docs/art/rigs/gameplay/`: the three `*.walk.json`. Do not edit them: after step 3 run
   `node tools/rig-recipes/hull-walk.mjs` and they must come out `same`, since the rig's LF sha256 is stamped in
   and the writer string is already the repo's.
3. **Add one row each to `BOATS` in `tools/rig-recipes/hull-walk.mjs`:**
   ```
   { rig: 'paddleCraftIsoRig.js', sym: 'PaddleCraftIso', hull: 'sea_kayak' },
   { rig: 'paddleCraftIsoRig.js', sym: 'PaddleCraftIso', hull: 'canoe' },
   { rig: 'dinghyIsoRig.js', sym: 'DinghyIso', hull: 'sailing_dinghy' },
   ```
4. **Move the sailing sidecar** to `docs/art/rigs/gameplay/sail/dinghyIsoRig.sailing.json`, and decide who owns
   its writer: either `checks/sailing-sidecar.mjs` moves to `tools/rig-recipes/`, or `_sailKit.js` learns a una
   rig (a `headsail: false` flag on a `HULLS` row, guarding the jib, forestay, wheel, winch and door lines).
5. **Flotation table** (`FleetFlotationTableTests.cs`): three new rows, from each walk's `DWL` and
   `qa.flotation`: `sea_kayak` 0.125 m, `canoe` 0.14 m, `sailing_dinghy` 0.14 m.
6. **Defs to make** (ids are append-only; none exists yet, searched): `boat.sea_kayak`, `boat.canoe`,
   `boat.sailing_dinghy`. Each needs its hull mesh and visual from the bake, its deck from the walk, no interior,
   a fuel/speed block (no engine: zero fuel), a voyage block, and paint entries for the schemes listed above.
   The dinghy also needs a sail polar asset: `POLAR_REFERENCE` in her sidecar is a starting point, not a claim.
7. **New work the hulls wait on:**
   - **paddling**: a propulsion mode (or a ruling that it rides on rowing), and paddle clips for rig 10.3, double
     (kayak) and single (canoe, either side). Grips and arcs are published.
   - **the sit clip**: every seat on all three hulls; without it the helm stands (`stand` in each `helm` interact).
   - **`ladderOn`** or its like for coming aboard from the water over a gunwale or side deck.
   - **the dinghy's crew**: changing sides on a tack, ducking the boom (1.06 m over the sole), hiking.
8. **`docs/art/rigs/README.md` and `RIG-EDIT-LISTS.md`**: add the two rigs to their lists (not touched here).
9. Nothing under `Assets/` and no `.gitattributes` change is needed for these files: `*.png` is already LFS.

## Questions for the project lead

1. **Paddling: its own propulsion, or on rowing?** (a) a new Paddle mode with its own speed and feel; (b) reuse
   Oars with paddle clips. *Recommend (b) first*: it puts both hulls on the water with only clips to make, and
   (a) can follow if they need to feel different.
2. **Who sails the dinghy?** (a) the player; (b) club racers and scenery only. *Recommend (a)*: she is the
   cheapest way to teach the sail controls before a sloop, and the walk and sidecar are already player-grade.
3. **The schooner: scenery or sailable?** Not built here. *Recommend scenery first* (furled, at anchor or
   alongside), sailable later: a gaff schooner's sail handling is a system of its own.
4. **Sail sidecar form: use the sloops' current form now, or wait?** The dinghy's is in that form today.
   *Recommend use it*, and fold a una rig into `_sailKit.js` at intake (import list 4).
5. **Colours.** The schemes reuse fleet ramps only. Is the dinghy's default (white hull, red stripe, buff
   decks) right, and should the kayak's blue stay on the master sea tones or get a ramp of its own?
6. **The dinghy's heel with nobody aboard** (above): keep the sloops' law, cap it lower, or tie it to crew?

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
>   { rig: 'paddleCraftIsoRig.js', sym: 'PaddleCraftIso', hull: 'sea_kayak' },
>   { rig: 'paddleCraftIsoRig.js', sym: 'PaddleCraftIso', hull: 'canoe' },
>   { rig: 'dinghyIsoRig.js', sym: 'DinghyIso', hull: 'sailing_dinghy' },
53,54c47,48
< export const rigPath = (boat) => path.join(ROOT, 'docs/art/rigs', boat.rig);
< export const walkPath = (boat) => path.join(ROOT, 'docs/art/rigs/gameplay', boat.rig.replace(/\.js$/, '') + '.' + boat.hull + '.walk.json');
---
> export const rigPath = (boat) => path.join(ROOT, 'docs/art/rigs/new-hulls-sail-paddle-kit/hull-rigs', boat.rig);
> export const walkPath = (boat) => path.join(ROOT, 'docs/art/rigs/new-hulls-sail-paddle-kit/gameplay', boat.rig.replace(/\.js$/, '') + '.' + boat.hull + '.walk.json');
```

## Blocks copied

- the camera, the painter and the tone arithmetic: `doryIsoRig.js`'s, restated in the shared "HULL KIT" block that
  both rigs carry word for word (E6 compares them);
- the BOAT WEAR block: `doryIsoRig.js`'s, verbatim between its markers (E6 compares the bytes);
- the ramps: `doryIsoRig.js` and `sloopIsoRig.js`, value for value;
- the pose law, the trim law and the polar's shape: the sail kit's.

## Checksums

`SHA256SUMS.txt` holds the LF sha256 of every text file in this folder but itself, written last by:

```
cd docs/art/rigs/new-hulls-sail-paddle-kit && node -e "const fs=require('fs'),c=require('crypto');const w=(d)=>fs.readdirSync(d,{withFileTypes:true}).flatMap(e=>e.isDirectory()?w(d+'/'+e.name):[d+'/'+e.name]);fs.writeFileSync('SHA256SUMS.txt',w('.').map(f=>f.slice(2)).filter(f=>/\.(js|mjs|json|md)$/.test(f)).sort().map(f=>c.createHash('sha256').update(fs.readFileSync(f,'utf8').replace(/\r\n/g,'\n')).digest('hex')+'  '+f).join('\n')+'\n')"
```
