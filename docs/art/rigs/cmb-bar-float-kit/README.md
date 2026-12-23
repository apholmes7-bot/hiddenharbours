# Cumberland's bar float, its bar and its stage

The bar float the owner asked for (question 9 in [`docs/design/cmb-key-scenes/README.md`](../../../design/cmb-key-scenes/README.md)),
held back from Group A for a later group and drawn here in round 11. Pillars: P3 (a living coast: the well-off shore's evening out
on the water) and P5 (cozy).

Nothing here was run in the game. There is no Unity in the box this was made in. The EditMode test has not been compiled or run.
The pictures were baked and checked with Node only (`checks/check-kit.cjs`, 25 of 25).

## The second pass

- **The bar's roof** is felt laid in strips, one of them mended, with a vent; it was one flat grey sheet from every side. Nothing else changed.

## What it draws

The plan's three rows in the marina's record, unplaced:

| Row | Where | Size | Part |
|---|---|---|---|
| `dock.cmb_bar_float` | (258.4, −137), alongside the east pier's east side | 10 × 18 m, deck 0.6 m over the tide | `barFloat_deck`: the concrete pontoon, six tables of four, the dance floor, festoon strings on six poles, rails, two guide piles at its shore end, cleats on the visitors' berth |
| `structure.cmb_float_bar` | across the float's north end | 8 × 4 m, faces south | `barFloat_bar`: a pavilion over the counter (0.95 m) and work shelf (0.80 m), the taps, a back bar, six stools, three pendants |
| `structure.cmb_float_stage` | across the float's south end | 7 × 4.5 m, faces north | `barFloat_stage`: the stage 0.45 m up three treads, a lit truss with six cans, a banner on the rear beam, speakers, monitors, the mic, the keys and a conga |

The float is reached from the east pier through a 3.2 m gap in its west rail. Its east side, between the bar and the stage, is a
berth for visitors' boats, with four cleats and room for the plan's pedestal (`prop.cmb_pedestal_17`, a Group A fixture).

## How it is drawn

- **No new pipeline.** `cmbBarFloat.js` is the marina kit's venue family (`nmc-marina-kit/marinaRig.js`: the bar under a pavilion,
  festoons over the tables, a stage with a lit truss, a dance floor) set out at Cumberland's plan, registered on the wharf rig
  pass 2 as one more float family. It uses the rig's and the venue's own builders and materials; the venue family itself is
  unchanged. Nine Mile Creek's venue is 18 × 12 m with the bar and the stage side by side, so it could not be reused as it is.
- `bake.cjs` is the marina kit's water-side bake (`cmb-marina-kit/bakeWater.cjs`): the same scripts and bake sky, the wharf rig's
  flat tones, no outline, 8 facings at 32 px a metre, cells packed under the 4096 cap.
- **Three parts, one picture.** Each facing is drawn once, cleaned, then cut by the rig's own part buffer into the deck, the bar
  and the stage. The three never share a pixel and together are the whole picture, so a figure can sort behind the bar or stand on
  the stage and the pieces still meet exactly. All three share one pivot, the float's centre on the mean waterline: place all
  three at the float row's point.
- **Clean.** The kit's despeckle (no scattered single pixel) and then main's flat-light rule for checker dots, in turn, on the
  whole picture before the cut. No part keeps a pixel whose like-coloured neighbours all went to another part. No dot by either
  rule in any sheet.
- **Night.** Nothing on the float is window glass, so there is no `_glow` picture. The lamps are the game's to light; the
  manifest gives each one's place in the float's frame, its pixel in each facing, its fitting, kind and colour.
- **Lamps and era** (rounds 5 to 7): the marina is new, so all 42 lamps are LED (three pendants, six stage cans that keep the
  venue's colour cycle as `cycle`, 33 festoon lamps) and the float's era is `contemporary`, checked by
  `cmb-marina-kit/lib/lampKinds.cjs`.
- **Figures** (`stations` in the manifest): two bartenders' places, three at the counter, six stools, six tables of four, the
  singer, the keys, the drums and four dance spots, each with its verb and its pixel in each facing. The band faces the bar.

## Choices made here (recommended answers, in Status)

1. **The stage faces north, as the plan has it**, so at the row's facing the camera sees its back. It gets no backdrop wall (the
   venue's has one), only a banner along the rear truss beam, so the band is seen under it.
2. **The bar has no name**, so it has no name board, as the store.
3. **One drawing cut in three**, rather than three separate drawings, so the parts always meet.
4. **The facing.** At the wharf rig's facing 4 the module's +x points west and +y south, which puts the bar at the north end and the
   stage at the south end, as the row's facing 4 asks.
5. **Concrete hull, 0.6 m freeboard**, as the record's z (0.1 m above the east pier's floats).

## Files

| File | What it is |
|---|---|
| `cmbBarFloat.js` | The float family (`globalThis.CmbBarFloat`): the layout, the parts each row draws, the preset |
| `bake.cjs` | Draws, cleans, cuts, packs; writes the sheets, metas, the manifest `cmbBarFloat.today.json` and `pins/sheets.tsv` |
| `contact-sheet.cjs` | `review/barFloat_1x.png` (the eight facings put back together, then the row's facing part by part) and `review/barFloat_4x.png` (the row's facing at four times) |
| `checks/check-kit.cjs` | Plan, rows, pins, PNGs, LFS, metas, facings, pivot, dots, outlines, parts, lamps, era, stations, and a second bake to the same bytes |
| `Assets/_Project/Art/Sprites/Cumberland/BarFloat/` | `CmbWater_barFloat_{deck,bar,stage}_0.png`, their metas, the manifest |
| `Assets/Tests/EditMode/RigBaking/CumberlandBarFloatBakeTests.cs` | Rows, pins, metas, no night picture, LED lamps, contemporary |

```
node docs/art/rigs/cmb-bar-float-kit/bake.cjs
node docs/art/rigs/cmb-bar-float-kit/contact-sheet.cjs
node docs/art/rigs/cmb-bar-float-kit/checks/check-kit.cjs
```

## What it does not do

It places nothing: the rows stay unplaced, and no scene is touched. It leaves the marina kit's files as they are, so its water
manifest still lists these three rows under `notBakedHere`; this kit draws them. No boats, no figures, no lighting code.
