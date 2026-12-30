# Helm dashes: what the game side has to do

The art is in `docs/art/rigs/ui/helm-dashes-1/`. Its README says how a dash is put together, and
`page/compose.js` is that order in code. Nothing here has been run in the game.

## Decided (the director, 2026-12-24)

- **The small sloop gets her own card.** Place `small_sloop` bottom centre, as a tiller is; she has no strip.
- **No second stations yet.** Leave `lifeboat_upper` and `expedition_yacht_fly` out of the import. One helm to a boat.
- **The sonar comes first** of the proposed deck and fishing gear: it should show fish round the purse seiner. Until it
  works, its place stays a blank plate. The tow hook waits until towing is a job.

## 1. Files and import settings

| From | To |
|---|---|
| `sheets/pieces/*.png` | `Assets/_Project/Art/UI/Helm/Instruments/<Piece>/`, beside the shared ones |
| `sheets/dashes/<no>_<id>_*.png` | `Assets/_Project/Art/UI/Helm/Dashes/<Id>/` (new) |
| `data/pieces/*.json` | one `HelmPieceDef` each, in `Data/Boats/HelmPieces/` |
| `data/dashes/*.json` | one `HelmBandLayoutDef` each, in `Data/Resources/Boats/HelmBands/`, and one new dash asset (section 3) |

Import as the shared sheets are: point filter, no mip maps, no compression, sRGB, max size 2048, Read/Write
on for pieces (the strip copies their cells). Panels, tiles and caps can stay off Read/Write if drawn as
images. PNGs go through LFS.

A `_bare` record names the shared piece's own part sheets where they are unchanged. Do not import those twice.

## 2. A layout for each dash

Take the `now` list. It uses only today's thirteen kinds, at most 512 px a side and eleven pieces. The checks
hold it to two limits read from `HelmBandGeometry.SlotFits`: a `Drive` place under 120 or a `Compass` place under
96 is refused, and the boat falls back to the shared strip.

Four things in the lists need code before they show as drawn:

- **Levers.** The drive place always draws the rig's own lever; its art field is only the gear lamps. Let the
  place name a lever piece. A lever with its own `gear` part needs no gear column.
- **The twin tach.** The tach kind looks for a part called `needle`. The twin has `needle_port` and `needle_stbd`.
- **Sounder, radar and plotter** are plates with words today. Draw `sounder_bare`, `radar_bare` and `plotter_bare`
  in their places. Until then the words stay on the new dashes.
- **Two radars** on the car ferry. The layout accepts the second place; both would show the same picture.

Wheels need no new code. `WheelStamp` already turns with the king strip's frame count, so 96 works like 192.

## 3. The panel picture

The strip's panel is one flat colour today (`HelmBandPlateRender.PanelDay` and `PanelNight`), and so are the
caps when they have no art. Each dash needs:

- a new data asset holding the panel, tile, caps, plates, trim, sill, wheel and paint table;
- the panel drawn under the pieces in its state row, the tile repeated past 1280, the caps at the edges;
- `seat` and `blank` plates drawn under a piece, or in its place;
- the paint's four trim colours swapped in once, when the boat is boarded.

Load one dash at a time and drop it when she is left. Night uses the same switch as the instruments.
`wet` rows are for rain or spray on open boats; without a signal for that, leave them unused.

Open boats are clear above the rail. Check that the strip's own background is not drawn behind them.

## 4. Tiller cards

The game still draws its old tiller (`TillerRigRender`) and not the nine-lean pieces already imported. Draw the
arm by its own pivot, and put `stern` behind it: a 384 x 256 card, the stern at `at`, the clamp at `pivot`.
The oyster skiff uses the dory's tiller and the lease scow the punt's.

## 5. The ten hulls with no helm

These have `Helm: 0` or none and fall back to a tiller: purse seiner, scallop dragger, side dragger, both stern
trawlers, harbour tug, lifeboat, coastal packet, tanker, expedition yacht. Each needs a `HelmConsoleDef` pointing
at its layout. They also need a rig kind for the pieces still cut from a rig's dash; `Novi` is the nearest fit.
The Cape's helm asset is shared today by the go-fast, the express cruiser, both sport fishers and the motor
yacht. Those five need helms of their own.

Not in the game yet, so their hull ids in the records are suggestions: the mussel boat, car ferry, landing craft,
lobster collector, schooner and the six sister ships.

## 6. The phone

`HelmBandLayout.K` is never below 1, so on an 844 x 390 phone one art pixel is one page pixel. The strip is then
cut to its middle 844 and takes 144 of 390. The art asks for three art pixels to two page pixels: 96 page px
tall, 1266 art px across. That is a change to `K`, from a whole number to a half step for phones.

Use the `phone` list there. Everything marked `touch` is at least 66 art px, which is 44 page px. The rest is
read only. `switches_phone` replaces the eight rockers with four 72 px keys. `phone_drops` gives the order to
drop things in if there is less room.

At one to one, as the vehicles do it, the outer pieces fall off an 844 wide screen.
`contact/01` to `04` show both.

## 7. New kinds, and the value each reads

Add these at the end of `HelmBandPieceKind`; it is append-only.

| Kind | Piece | Reads | In the game today |
|---|---|---|---|
| Loran | `loran_bare` | `LoranReading`, `LoranSteer` | yes |
| PaperChart | `paper_chart_bare` | nothing | yes, still picture |
| Tanks | `tanks_bare` | fuel, water | fuel only |
| WarnLamps | `warn_lamps_bare` | low fuel, oil, heat, charge | low fuel only |
| Telegraph | `telegraph_bare` | the lever, on seven stops | yes |
| Autopilot, Radio | `autopilot_bare`, `vhf_bare` | course held; channel | no |
| Hauler, Winch | `hauler_bare`, `winch_bare` | the hauler or trawl winch | no |
| PortableTank | `portable_tank_bare` | fuel | yes |
| Sonar | `sonar` | schools round the boat | no |
| RadarRound, RadioOrange | `radar_round`, `radio_orange` | as radar and radio | radar only |
| DredgeWinch, TowHook, BowRamp | `dredge_winch`, `tow_hook`, `bow_ramp` | haul, hold or let go | no |
| CargoLamps, TankPumps, PanelLamps | `cargo_lamps`, `tank_pumps`, `panel_lamps` | which tanks or lights are on | no |

The water scooter's bars are still a proposal. They would be placed bottom centre, as a tiller and the small
sloop's card are.

An instrument a player already owns needs a place on her new dash. These `now` lists have none for it:

- sounder: console skiff, second sport skiff, inflatables, lifeboat, tender, bowrider, go-fast, express cruiser,
  large sloop, schooner;
- compass: the tender;
- fuel: purse seiner, expedition yacht, express cruiser, open-bridge sport fisher, large sloop, schooner;
- radar or plotter: most of the small boats, as you would expect.

The fuel gaps matter most, since the gauge is how a player sees the tank. Decide for each whether to swap a gauge or refuse the fit.

## 8. Tests

- Every layout passes `HelmBandGeometry.CanDraw`, and no hull but the listed ones falls back.
- Every `HelmPieceDef` passes `HelmPieceBlit.TryPrepare`.
- `HelmBandLayoutTests` and `HelmBandControllerTests` name today's two strips; they need the new ones.
- The anchor switch is live on every dash but the schooner's, which has no switches: her anchor needs a key.
- Boarding a second boat frees the first one's panel.
- A phone-sized window gives the half step and the `phone` list.
- Play mode: day to night, no power, and one paint swap.

## 9. Saved games

Nothing here should change one. Layouts, panels and pieces are data the game looks up from the hull. Two things
would, so avoid them: renumbering `HelmBandPieceKind`, and changing the id of a hull or of an owned instrument.

## 10. What still reads wrong

- The posts are only eight rows tall, so two panes or three is hard to tell at a glance.
- The shared lever is as tall as the strip and its knob touches the sill, most of all on the Cape boat.
- At night the lamp's light stops at a hard step. It is flat on purpose, but it shows on white dashes.
- The end caps are plain wall. At exactly 1280 they cut the edge of a chart table or bench.
- Red lever knobs go nearly black at night away from the lamp.
- The tug's "big radar" is the shared radar in a bigger brass-bound box, not a bigger screen.
- The two dashes nearest in shape are printed by `tools/check.cjs`.
