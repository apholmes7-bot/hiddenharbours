# Coastal trailers

Eighteen independent metric rigs with two body picks each. Everything here is a source proposal. No scene, Def or fleet registration changes. Start with [bunk](bunk/harness.html), [dump](dump/harness.html) or [reefer](reefer/harness.html). Open a family's `harness.html` locally with the PNGs present. The sliders pose the selected body. The mate selector changes the connection. The proof links show the complete combinations.

A family contains the standalone `<family>.rig.js`, a hash-linked `.gameplay.json` and `.contract.json`, a harness, two sizes of each pick sheet and two sizes of the fleet comparison. Load `globalThis[exportSymbol]`, choose the exact `bodies` key, and read the matching cell and pivot. Example for the dump body

```js
const V = globalThis.DumpTrailerIso
const opts = {body:'dump_short', tow:'dually', gear:1, tailgate:1, tip:0.5, paint:'red'}
const {faces, axes} = V.assembly(V.resolve(opts))
const points = V.anchors(1, opts)
const {W,H} = V.cellOf(opts.body)
const rgba = V.render(1, opts)
```

The road is z = 0 beneath the body centre. Metres run +x curb, +y nose, +z up. At rest each `m` anchor is in this frame. Project heading 0 north and advance clockwise in 45° steps. The camera looks north from the south at 40°, 32 px/m before projection. A 4× plate repeats each source sample 4 × 4. Lights use the existing amber and red lens ramps. No texture functions or keylines. Weather shifts whole facets down a tone.

## Body index

Prefix each pick with `vehiclemesh.trailer_` for its id. Dimensions are in metres with fixed fittings and the default tongue, empty, gear down and doors shut. Tare and payload are proposed kg. Match a dock to deck z, with the second height giving tine tops at withdrawal. The step deck also has a 3.48 m upper platform at z 1.32, reserved for structure.

GMA counts physical pallet positions. **C / T / H / L** count alternative floor positions for small containers, 65 L totes (two high with lids), large tubs and short lumber bundles. C fits the shellfish crate, fish tray, clam tote, 70 L tote, low pan, hand pail, 20 L fuel can or sack bundle, one high. H accepts gross-rated 460 and 660 L tubs where allowed in the slot. Capacities are alternatives. Enforce symmetric exclusions, height, tier, actual gross mass including carriers and the tow limit on every booking. Loose goods take the whole bay. Boat and liquid bodies use these grids only with an empty module swapped for the rack.

Mats gives empty → highest measured with dedicated loads or a whole pallet grid across the shared looks. Peak pin is the largest static tongue or kingpin reaction among the recorded example loads, rounded to kg. It is neither a rating nor a worst-case bound for arbitrary packing.

| Pick | Overall L × W × H | Axles | Deck / tine | Tare + payload | GMA | C / T / H / L | Loose L | Mats | Peak pin kg |
|---|---|---:|---|---|---:|---|---:|---|---:|
| [bunk_dory](bunk/bunk_dory-1x.png) · [4×](bunk/bunk_dory-4x.png) | 6.377 × 2.368 × 1.615 | 1 | 0.76 / 0.84 | 245 + 650 | 3 | 6 / 20 / 4 / 9 | 1801 | 9→13 | 99 |
| [bunk_punt](bunk/bunk_punt-1x.png) · [4×](bunk/bunk_punt-4x.png) | 7.067 × 2.42 × 1.615 | 1 | 0.76 / 0.84 | 315 + 900 | 4 | 7 / 22 / 4 / 12 | 2137 | 9→13 | 135 |
| [roller_oyster](roller/roller_oyster-1x.png) · [4×](roller/roller_oyster-4x.png) | 7.387 × 2.328 × 1.615 | 1 | 0.82 / 0.9 | 390 + 900 | 4 | 16 / 24 / 5 / 16 | 2728 | 9→13 | 143 |
| [roller_sport](roller/roller_sport-1x.png) · [4×](roller/roller_sport-4x.png) | 9.247 × 2.548 × 1.615 | 2 | 0.86 / 0.94 | 525 + 1600 | 10 | 22 / 32 / 6 / 20 | 4073 | 9→13 | 236 |
| [tandem_bowrider](tandem/tandem_bowrider-1x.png) · [4×](tandem/tandem_bowrider-4x.png) | 7.587 × 2.548 × 1.615 | 2 | 0.91 / 0.99 | 535 + 1800 | 8 | 16 / 26 / 5 / 16 | 3135 | 9→13 | 259 |
| [tandem_go_fast](tandem/tandem_go_fast-1x.png) · [4×](tandem/tandem_go_fast-4x.png) | 13.807 × 2.528 × 1.616 | 2 | 0.96 / 1.04 | 1210 + 5100 | 18 | 36 / 54 / 11 / 36 | 6591 | 9→13 | 701 |
| [utility_short](utility/utility_short-1x.png) · [4×](utility/utility_short-4x.png) | 4.329 × 2.202 × 2.207 | 1 | 0.68 / 0.76 | 295 + 750 | 2 | 4 / 6 / 2 / 4 | 1794 | 9→13 | 116 |
| [utility_long](utility/utility_long-1x.png) · [4×](utility/utility_long-4x.png) | 5.469 × 2.48 × 2.247 | 1 | 0.72 / 0.8 | 385 + 1220 | 3 | 5 / 16 / 3 / 9 | 3383 | 9→13 | 178 |
| [hauler_short](hauler/hauler_short-1x.png) · [4×](hauler/hauler_short-4x.png) | 5.887 × 2.134 × 2.705 | 2 | 0.765 / 0.845 | 620 + 2140 | 3 | 12 / 18 / 3 / 9 | 1960 | 9→13 | 279 |
| [hauler_long](hauler/hauler_long-1x.png) · [4×](hauler/hauler_long-4x.png) | 6.907 × 2.313 × 2.72 | 2 | 0.78 / 0.86 | 780 + 2950 | 4 | 16 / 22 / 4 / 16 | 2680 | 9→13 | 381 |
| [enclosed_short](enclosed/enclosed_short-1x.png) · [4×](enclosed/enclosed_short-4x.png) | 5.656 × 2.233 × 2.972 | 2 | 0.71 / 0.79 | 880 + 1980 | 3 | 12 / 18 / 3 / 9 | 1925 | 9→13 | 318 |
| [enclosed_long](enclosed/enclosed_long-1x.png) · [4×](enclosed/enclosed_long-4x.png) | 6.896 × 2.393 × 3.132 | 2 | 0.73 / 0.81 | 1130 + 2520 | 8 | 16 / 24 / 4 / 16 | 2742 | 9→13 | 406 |
| [dump_short](dump/dump_short-1x.png) · [4×](dump/dump_short-4x.png) | 4.425 × 2.462 × 1.722 | 1 | 0.82 / 0.9 | 720 + 1580 | 2 | 4 / 12 / 2 / 6 | 3151 | 8→13 | 256 |
| [dump_long](dump/dump_long-1x.png) · [4×](dump/dump_long-4x.png) | 5.525 × 2.226 × 1.863 | 2 | 0.86 / 0.94 | 1030 + 3130 | 2 | 10 / 16 / 3 / 9 | 5820 | 8→13 | 462 |
| [trap_short](trap/trap_short-1x.png) · [4×](trap/trap_short-4x.png) | 5.347 × 2.554 × 2.578 | 1 | 0.91 / 0.99 | 590 + 1420 | 4 | 10 / 16 / 3 / 8 | 2135 | 9→13 | 223 |
| [trap_long](trap/trap_long-1x.png) · [4×](trap/trap_long-4x.png) | 6.807 × 2.554 × 2.628 | 2 | 0.96 / 1.04 | 845 + 2240 | 8 | 16 / 22 / 4 / 16 | 2989 | 9→13 | 343 |
| [tank_750](tank/tank_750-1x.png) · [4×](tank/tank_750-4x.png) | 4.447 × 2.212 × 1.94 | 1 | 0.74 / 0.82 | 430 + 975 | 2 | 4 / 6 / 2 / 4 | 1017 | 8→13 | 156 |
| [tank_1800](tank/tank_1800-1x.png) · [4×](tank/tank_1800-4x.png) | 5.397 × 2.548 × 2.251 | 2 | 0.82 / 0.9 | 760 + 2120 | 2 | 5 / 16 / 3 / 9 | 1646 | 8→13 | 320 |
| [dry_van_28](dry_van/dry_van_28-1x.png) · [4×](dry_van/dry_van_28-4x.png) | 8.674 × 2.474 × 4.056 | 1 | 1.3 / 1.38 | 4100 + 9500 | 12 | 26 / 38 / 7 / 24 | 4700 | 8→13 | 6110 |
| [dry_van_53](dry_van/dry_van_53-1x.png) · [4×](dry_van/dry_van_53-4x.png) | 16.294 × 2.474 × 4.056 | 2 | 1.3 / 1.38 | 6550 + 20800 | 24 | 50 / 74 / 15 / 48 | 9006 | 8→13 | 12495 |
| [reefer_36](reefer/reefer_36-1x.png) · [4×](reefer/reefer_36-4x.png) | 11.418 × 2.474 × 4.006 | 2 | 1.34 / 1.42 | 6450 + 16000 | 16 | 32 / 50 / 10 / 32 | 6079 | 8→13 | 9631 |
| [reefer_48](reefer/reefer_48-1x.png) · [4×](reefer/reefer_48-4x.png) | 15.079 × 2.474 × 4.006 | 2 | 1.34 / 1.42 | 7760 + 20900 | 22 | 44 / 66 / 13 / 44 | 8147 | 8→13 | 12933 |
| [flatbed_36](flatbed/flatbed_36-1x.png) · [4×](flatbed/flatbed_36-4x.png) | 11.051 × 2.474 × 2.62 | 2 | 1.31 / 1.39 | 4580 + 19000 | 16 | 32 / 50 / 10 / 32 | 6079 | 9→13 | 10116 |
| [flatbed_48](flatbed/flatbed_48-1x.png) · [4×](flatbed/flatbed_48-4x.png) | 14.711 × 2.474 × 2.62 | 2 | 1.31 / 1.39 | 5640 + 22800 | 22 | 44 / 66 / 13 / 44 | 8147 | 9→13 | 12833 |
| [step_deck_40](step_deck/step_deck_40-1x.png) · [4×](step_deck/step_deck_40-4x.png) | 12.271 × 2.474 × 2.63 | 2 | 0.995 / 1.075 | 5500 + 19600 | 12 | 26 / 38 / 7 / 24 | 4743 | 9→13 | 7205 |
| [step_deck_48](step_deck/step_deck_48-1x.png) · [4×](step_deck/step_deck_48-4x.png) | 14.711 × 2.474 × 2.63 | 2 | 0.995 / 1.075 | 6250 + 21800 | 16 | 34 / 50 / 10 / 32 | 6121 | 9→13 | 9315 |
| [curtain_36](curtain/curtain_36-1x.png) · [4×](curtain/curtain_36-4x.png) | 11.114 × 2.5 × 4.056 | 2 | 1.3 / 1.38 | 5290 + 17100 | 16 | 32 / 50 / 10 / 32 | 6079 | 8→13 | 9606 |
| [curtain_48](curtain/curtain_48-1x.png) · [4×](curtain/curtain_48-4x.png) | 14.774 × 2.5 × 4.056 | 2 | 1.3 / 1.38 | 6440 + 21200 | 22 | 44 / 66 / 13 / 44 | 8147 | 8→13 | 12472 |
| [tanker_16000](tanker/tanker_16000-1x.png) · [4×](tanker/tanker_16000-4x.png) | 9.661 × 2.474 × 3.516 | 2 | 1.31 / 1.39 | 5790 + 17000 | 14 | 28 / 42 / 8 / 28 | 5294 | 8→13 | 9439 |
| [tanker_22000](tanker/tanker_22000-1x.png) · [4×](tanker/tanker_22000-4x.png) | 12.261 × 2.474 × 3.596 | 2 | 1.31 / 1.39 | 7020 + 23100 | 18 | 36 / 56 / 11 / 36 | 6763 | 8→13 | 13202 |
| [live_fish_28](live_fish/live_fish_28-1x.png) · [4×](live_fish/live_fish_28-4x.png) | 8.808 × 2.474 × 2.62 | 1 | 1.31 / 1.39 | 4350 + 9750 | 12 | 26 / 38 / 7 / 24 | 4700 | 10→14 | 6335 |
| [live_fish_40](live_fish/live_fish_40-1x.png) · [4×](live_fish/live_fish_40-4x.png) | 12.468 × 2.474 × 2.62 | 2 | 1.31 / 1.39 | 5920 + 18900 | 18 | 36 / 56 / 11 / 36 | 6768 | 10→14 | 10881 |
| [wagon_single](wagon/wagon_single-1x.png) · [4×](wagon/wagon_single-4x.png) | 4.697 × 2.119 × 2.174 | 1 | 1.045 / 1.125 | 670 + 1470 | 2 | 8 / 12 / 2 / 6 | 6026 | 9→13 | 238 |
| [wagon_tandem](wagon/wagon_tandem-1x.png) · [4×](wagon/wagon_tandem-4x.png) | 5.937 × 2.379 × 2.209 | 2 | 1.08 / 1.16 | 1090 + 3100 | 6 | 12 / 18 / 3 / 12 | 9770 | 9→13 | 466 |
| [atv_short](atv/atv_short-1x.png) · [4×](atv/atv_short-4x.png) | 2.617 × 1.699 × 0.999 | 1 | 0.52 / 0.6 | 93 + 225 | 1 | 2 / 3 / 0 / 2 | 510 | 8→13 | 35 |
| [atv_long](atv/atv_long-1x.png) · [4×](atv/atv_long-4x.png) | 2.957 × 1.782 × 1.123 | 1 | 0.57 / 0.65 | 118 + 340 | 1 | 2 / 3 / 0 / 2 | 818 | 8→13 | 51 |

## Moving parts and sheet review

All picks have independent wheel turns by axle and side. A fixed sleeve takes a rigid leg and shoe travelling 0.215 m on the tongue or 0.42 m on the semi pair. Gear 1 parks, 0 couples. The following additional movements are rigid throughout. Angles are in degrees from shut. Paired figures follow pick order.

| Family | Additional movement | What to look at on both sheets |
|---|---|---|
| Bunk | Fixed pads | The punt motor crowds the stern guides. The dory's low sides partly hide the post. |
| Roller | Fixed cradles | Individual dark rollers merge into the keel at 1×. |
| Tandem | Fixed pads | The long bow projects far past the forward pads. Check retrieval and breakover on a slip. |
| Utility | Drop sides ±65, gate 117.0 / 118.7 | The open lattice loses a few bars edge-on. Check the partial side drop at the fenders. |
| Hauler | Twin ramps 113.2 / 113.7 | The stowed ladders can read as one gate. No driven car or suspension study. |
| Enclosed | Curb leaf 109, rear door 110.6 / 109.8 | The curb seam is weak on white. Check the latch and sill at the ramp heel. |
| Dump | Independent tailgate 108, then box 42 | The raised box lacks an exposed powered ram. Open the gate first, tip empty or loose only, lower before latching. |
| Trap | Fixed pockets, stakes and headboard | A full stack hides the middle stakes. Lines and lashings need a close view. |
| Tank | Fixed shell, level by colour | Gauge marks merge on the smaller shell. The section is a volume indicator. |
| Dry van | Barn leaves ±255 | Blank roof dominates the long body. Lock bars are clearest from the rear. |
| Reefer | Barn leaves ±255 | Condenser slots compress to a band on the diagonal. |
| Flatbed | Fixed headboard | Side winches can merge with the rub rail. |
| Step deck | Fixed gooseneck structure, standard kingpin | The two floors almost coincide from the nose. Check fork and dock clearance at the riser. |
| Curtain | Barn leaves ±255, fixed fabric | Straps read better than the folds. No animated side gathering or side loading. |
| Tanker | Fixed vessel and ladder | The top rail disappears on some facets. No slosh model. |
| Live fish | Fixed circulation manifold | Full stacks obscure the returns. The tote look alone cannot communicate live contents. |
| Wagon | Tailgate 95 | The far-side slats merge. This is a centre-axle wagon without a steering bolster. |
| ATV | Tailgate 103 | A pallet dwarfs the tub. Check rider sightlines and enforce its low mass cap. |

## Coupling matrix

All points have x = 0. Positions are y / z in the tow body's rest frame. Fit means matching the indicated hardware and plane. All original tow and vertical ratings are **unpublished** in the checked sidecars. The modern pickup interactions remain inert. No combination here authorizes towing in play.

| Source | Connection | y / z m | Eligible picks |
|---|---|---|---|
| Dually | ball | −3.36 / 0.55 | A, B, C |
| Modern 350 | ball | −3.48 / 0.62 | A, B, C |
| Modern 3500 | ball | −3.59 / 0.62 | A, B, C with anchor caveat |
| Modern 2500 | ball | −3.30 / 0.66 | A, B, C |
| High-top van | ball | −3.08 / 0.52 | A, C |
| Compact tractor | drawbar pin and eye | −1.44 / 0.40 | A, wagon, ATV |
| Utility quad | ball | −1.06 / 0.47 | ATV |
| Aero / classic | fifth wheel | −2.40 / 1.18 and −2.30 / 1.18 | S |

- **A** includes bunk, roller, utility, dump, trap and service tank. **B** includes deep-V tandem and car hauler. **C** is enclosed cargo. **S** covers all seven semi families. Use both picks of each.
- Select the tongue for the listed mate. Its centre is half the rail length plus 1.72 m on boat trailers, 0.88 on ATV and 1.38 on the other light bodies. Semis set the pin 0.90 m behind the nose. Translate in plan only. The 2.44 m semi nose sweeps about 1.516 m inside the original 1.52 m clearance. Keep the few millimetres left for tolerance review. See `KINGPIN.off_tracking_inputs` for distances to the axle group and tail.
- The 3500 sidecar and physical head give z 0.62. Its exported anchor gives **0.59**, a 30 mm conflict. Use the sidecar here and resolve the discrepancy before enabling that pair. All other listed original anchor comparisons are within 10 mm.
- No published rear mate on the SUV, family van, sedan, amphibious carrier, either original straight box truck, trike or motorcycle. The forklift slot is uncoupled. No matching pintle or raised gooseneck ball was found. No inferred SUV, front-hook or bumper towing.

## Fit with the other sessions

I read draft #1809 at `279c9d5ae7fd2462a764c2abaea1780243b8a383` and draft #1810 at `c1872dcd1a71fe9178b8b1f5298925c5717095ac`. The Changes list still names the initial 2026-12-12 schema. Each pick carries `fleet-cargo/1` with the source path, sidecar, pick, hash, id and `cargo`. All 36 records conform to the published structure. Extensions live under `cargo.extra`.

The two drafts and the bare pallet in #1734 at `6f05499b4b5b14eb006064d6d0980a599799fbe9` agree with the GMA dimensions in the Def. Length 1.219 along y, width 1.016, deck height 0.140 m, bare 20 kg, goods up to 1000 kg and 1486 L. The drawing gives end entry at y ±0.6095, pocket centres x ±0.2445, clear width 0.451 and z 0.016–0.105. Main has the review sheet in the pallet kit. The actual fork centres are ±0.30, blades 0.10 wide, 0.04 thick and 1.07 long. Travel to the sill at deck +0.08 for withdrawal and lift at the pocket roof. A relay assumes support at the opening and an inside mover. The tractor's published 1.26 m tip ceiling rules out the high semi floors.

No shared container footprint enum surfaced. Slot references use existing ids and external dimensions. Small items use 0.91 × 0.61 m reserves, 65 L totes 0.75 × 0.40, tubs 1.23 × 1.03, short lumber 0.48 × 1.20. No new container classes. The original flatbed's 1.18 m datum and #1809's 1.195 m contact differ by the 15 mm plank top. Here each cargo z is the actual contact plane. No numerical disagreement on the shared pallet, container sizes or hitch planes.

### New truck matches

Apply the letters in the matrix above. These are proposed maxima in **kg of whole trailer**, so cap cargo at the smaller of payload and tow limit less tare. Check vertical reaction separately. The draft supplies no vertical ratings. All y positions below have x = 0. Exact per-pair errors and reduced cargo ceilings are in `partners.json`. The fleet sheets also show the rejected plate alignment for review.

| Draft #1810 picks | y m | z m | Tow kg | Fit |
|---|---|---|---:|---|
| Pickup crew long, deck, topper / crew short | −3.327 / −2.807 | 0.55 | 3280 | A B C |
| Pickup extended long / short | −2.613 / −2.093 | 0.55 | 3280 | A B C |
| Pickup regular long / short | −1.995 / −1.475 | 0.55 | 3280 | A B C |
| Pickup plate, rear receiver only | −3.327 | 0.55 | 5650 | A B C |
| Boom, bolsters | −4.393 | 0.55 | 2400 | A B C |
| Wharf service rack, pipe | −3.267 | 0.55 | 2800 | A B C |
| Wharf stake, flat | −4.137 | 0.55 | 3000 | A B C |
| Cube moving, parcel | −4.137 | 0.52 | 1800 | A C |
| Panel blind, glazed | −2.727 | 0.52 | 1900 | A C |
| High roof crew, ladder, cold | −2.987 | 0.52 | 2200 | A C |
| Road tractor day, sleeper | −2.30 | 1.18 | 29500 | S |
| Pickup plate, fifth wheel | −2.40 | 1.18 | 5650 | Reject all S. Bed rails reach 1.466 m through the forward deck. |
| Both fish, all five freight, both oil and both tipper bodies | — | — | 0 | No hitch |
| All new trucks with wagon or ATV | — | — | — | No 0.40 m drawbar or 0.47 m ball |

The biggest tanker's 30,120 kg gross exceeds either new tractor by 620 kg. Cap cargo at 22,480 kg. Its 22,000 L water example fits that mass ceiling. The long tandem plus its 4,500 kg hull weighs 5,710 kg before extra gear, **60 kg over even the plate pickup's stated limit**. Keep it off that truck. Please confirm whether the plate pickup's single rating covers both hitches. Also align the curtain convention locally. The truck uses `covered` with inside loads, while #1809's cutaway check expects `enclosed` or `refrigerated`. This kit uses `enclosed` for the closed curtain.

## Asks of the cargo schema

- Give a dedicated module exclusive ownership of a floor until removed. For the six boat picks, store a hull id, transform and eight contacts. The original Dory, Punt, Oyster Skiff, Sport Skiff, Bowrider and Go Fast weigh 400, 700, 600, 950, 800 and 4500 kg respectively in their Defs. The longest choice uses the 12.36 m layout within a proposed 2.44 m beam screen. Its complete drawing spans 12.48 × 2.20 m. There is no trailerability flag. Add motor, stores and fuel mass where separate.
- Represent 750 / 1800 L service shells and 16,000 / 22,000 L bulk vessels by liquid id, density, volume, port and centre. Water examples use 1 kg/L. The cut section shows rated fraction along the cylinder, without simulating a free surface.
- Bind loose contents to the dump's 42° pivot after the 108° gate opens. Allow a non-bookable upper level at 1.32 above the step deck's 0.995 m floor.
- Keep `trap.lobster` single-tier in normal slots. A proposed restrained rack permits three tiers at 0.51 m pitch including rope, avoiding the drawing's 0.44 m nested step. Ten or fourteen footprints give 30 or 42 pots, 1.53 m high and 960 or 1344 kg. This needs a dedicated stacking rule.
- Add cold set point and circulation requirements. Both reefers suggest 2 °C. The live carriers take 12 / 18 pallets of twelve trays each, 3840 / 5760 kg at 320 kg per pallet. The drawn manifold has no simulated flow.

## Source checks and export contract

I checked 36 bodies, 188 moving groups, 3,188 candidate positions, 132 original hitch pairings and 48 hull contacts. The 410 draft-truck comparisons include 271 within the proposed gross limit, 125 needing less cargo and 14 rejected for rail conflict. The body contracts record the individual measurements, material counts and example reactions.

- Each standalone global exports `F MATS GAIN BIAS LN BAYER KEY PX W H pivot defaultElev` plus `resolve build mesh makeMats anchors render cellOf`. Check `contract.exports` and the required names per pick. The extractor can widen private symbols or supply fallbacks. Its required set includes F for the static route, MATS and shading inputs. A variant can supply faces separately and BAYER has a fallback. Missing unresolved inputs still fail. The existing trailer uses `build(resolve(...))` and `cellOf`. Packed faces retain vertices, material and biases. Texture callbacks disappear. The recognised kind is `towed_bodies`.
- The hard ceiling is 16 used ramps. Each palette here has 14 keys. Counts span all nine finishes, both weather states, both lighting states and each applicable module. Empty rigs use 8–10, dedicated loads up to 12 and shared pallet grids up to 14 including the closed host. The tow vehicle is its own mesh. Count the combined geometry again if changing any palette mapping.
- Measure one motion at a time at 0.237, 0.63 and 1 against an independent axis rotation or translation. Check face membership, topology, material and every vertex, stationary ones included. Largest residual **1.85 × 10⁻¹⁵ m or less**. The old landing legs stretch from a pinned top. Its shared left and right roll controls span a whole side. These rigs add individual axle controls to those side phases.
- Check ground contact at zero roll and raised shoe clearance, level mating, the complete forward semi sweep, wheel pair and fore-aft pair at eight headings, crop bounds, slot height and footprint against body faces, conflicts, mass, ids and source reproducibility. Hull triangles are clipped to each rubber pad or roller facet. Maximum absolute contact residual was below 0.000000001 m. This says nothing about moving a hull over the guides.
- The load checks include tare at the body origin, equal axle sharing within a group, a centred hull or vessel and loose goods at the floor centroid. Preserve the signed moment of each occupied slot about the bogie. Check rated mass and individual reactions for the actual manifest. No dynamic transfer, braking, unrestricted turn, road legality or continuous collision claim.

## Local import sequence

1. Register one fleet entry per pick using the script path, global, exact body string, paint, tongue or rack choice, cell, pivot, sidecar path and hash. Build from the resolved pick. Keep the original fleet entries intact.
2. Bake the body and independent face ranges, then inspect normals, lamp groups, lettering face, wheel phases, collision envelope and draw budget in all headings. The zero-based ranges start at `first` and span `count` faces. Bake module changes as separate assemblies. Only the marked gate, leg, wheel, door or tip groups move.
3. Populate the mesh and trailer definitions with id, kind, bounds, tare, payload, axle stations, wheel radius, coupling, gear, articulation limits, lights and storage. Use the declared deck separately from the coupling plane. Confirm the tow, vertical and axle ratings before authorizing a pairing.
4. The current reader can use body bounds and the kingpin and fifth-wheel fields. Teach the importer to match ball and drawbar hardware and read the per-pick cargo record, hash, metre frame, bays, reserved slots, exclusions, tier limits, loose goods, ties and approach states. Persist bay, slot and tier ownership. Refuse overweight combinations including pallets, containers and dunnage.
5. Attach shared load looks at the anchors, apply the host transform once, depth-sort and reveal interiors at the named cutaway groups. Reconcile clockwise angles with pallet heading. Gate transfers on clearance, grade, lift and door state. Check loading, hitching, save and restore, ramp sweeps and dock turns locally before enabling anything.

## Reproducing the plates

Run from this directory in a checkout with the original LFS art available. Node 22.15 or later supplies the built-in CRC routine. The main comparison needs no sibling checkout. It reads existing art and checks every emitted file byte for byte.

```sh
node write.cjs
node write.cjs roller
git fetch origin refs/pull/1809/head:refs/remotes/draft/cargo refs/pull/1810/head:refs/remotes/draft/trucks
node partners.cjs
```

Add `--write` to either script to rebuild inside this kit. The second comparison reads only the pinned objects named in [partners.json](partners.json) and needs those revisions in local history. If reviewing a newer pair, change the two revision constants in [partners.cjs](partners.cjs) together with the review notes and run both comparisons again. Keep the generated standalone scripts in sync with [models.cjs](models.cjs), [chassis.cjs](chassis.cjs), body builders, cargo and projection code.

- The family plates start with parked N through NW and the original tow rigs. The paint row ends in worn red. The night pair looks toward tail and nose. Next come empty, half and full appearances, shellfish crates, plans and any dedicated load. The plans have nose left, numbered stow order, red hand point and yellow fork path. Unload in reverse. The half look uses half-filled pallets at the same positions. Gross limits still apply. The small ATV allows only 225 kg including pallet, even when the full picture is selected.
- Original sources include the shipped PalletGmaGroceries and PalletGmaFishTotes frames, the shellfish kit's lobster crate, DeckPot and the actual boat and motor faces. These frames are overlaid in depth order. Use the additional `fleet-1x.png` and `fleet-4x.png` views for the shared three-dimensional cargo with actual occlusion and every matching new truck. Match their status labels to the per-pair records. An over-gross label refers to the trailer at its proposed maximum.
- The blank curb-side `LETTERING` face takes data later. Base ramps come from the conventional box body. Use `white blue greyShingle red` or #1810's `fish chandler fuel supply movers`. Wheel faces come from the existing trailer wheel, mirrored by side and rephased for road contact. Choose `wL`, `wR` and `wheelL1` through `wheelR2` in revolutions, additive to `roll`. Use `rack:true` on a removable body to choose the cargo deck. The tank's fill is a stepped status gauge. The section view is for review only.
