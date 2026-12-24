# Boats ashore

Open [the inventory](harness.html) beside the LFS pictures. Each entry opens the isolated addition above a placement sheet. The controls use absolute poses. The six-boat guide is [here](winter_yard-1x.png) and [at 4×](winter_yard-4x.png).

Run `node make.cjs` from this directory with Node 24, a populated LFS working tree and a fetched origin/main. It compares every output byte, including both sheets. Use `node make.cjs --write` to rebuild. The largest sheet is the tanker. Allow several GB of free memory. The source adapters reuse the adjacent trailer kit's triangle clip, plate writer, orthographic raster and read-only rig loader.

## Decisions recorded

- The dory starts with a [hand launch on the village slip](hand_slip.html). The [trailer launch](launch_bunk_dory.html) unlocks later.
- Small craft are covered by default. A boat under repair stays open on stands beside its washer and spare gear.
- Haul-out starts as a paid village service. [The service set](village_service-1x.png) and [its placement list](service.json) keep equipment separate from the operator so the player can take it over later.
- Declared draught provisionally governs release. The visual DWL stays separate.

## Hulls not yet registered

The five identifiers below match the deck cargo records at `25991ea81`. Existing body filenames and sheet names use short picks without an id prefix.

- `hull.banks_schooner`
- `hull.island_landing_craft`
- `hull.lobster_carrier`
- `hull.mussel_boat`
- `hull.sailing_dinghy`

## Reading the release tables

All distances are metres. Depth is vertical water depth over the ramp at the aft axle. Rear and exhaust give clearance at release, positive when dry. High and Low are the required horizontal axle stations downhill from the crest at the two tides. A station over 20 falls beyond the toe. The truck approach continues uphill at the same grade. The tables assume level water, fixed trim and a rigid hitch. They describe placement only.

Length alone cannot increase tyre clearance. On the launch-grade slip the stock bowrider and Go Fast both **stop before release**. For the stock bowrider, dry tyres require over 33.60% grade and a dry exhaust requires over 38.13%. The latter exceeds the wharf builder’s 30% limit. The Go Fast needs over 28.12% and 29.61% respectively. A 30% grade is drawable but exceeds the 15° walking limit. The common profile stays below 15° and uses removable [bowrider](extension_tandem_bowrider.html) and [Go Fast](extension_tandem_go_fast.html) extensions. The extension seats at the original coupling, moving the truck uphill by the stated reach. These are unrated drawings. All couplings remain disabled.

The paid service is a placement proposal for known masses up to 12 t and lengths up to 15 m, excluding unsupported deep fins. It uses the village grade where depth at the rail foot allows it, otherwise the steeper grade. These cutoffs define the illustrations only. The compact tractor is a visual reference without a verified towing capacity.

<!-- measured -->
### village slip: hand launch and carriage only

15% grade (8.53°), 20 m horizontal run, 3 m fall, toe −0.8 m. Each stock rig reaches the tyre stop first. The long tandem also runs beyond the toe at high water.

| Hull | Trailer | Depth | Stock rear | Extension | Rear | Exhaust | High | Low | Result |
|---|---|---:|---:|---:|---:|---:|---:|---:|---|
| boat.dory | bunk_dory | 1.175 | -0.324 | 0.000 | -0.324 | -0.280 | 10.501 | 22.501 | Stop |
| boat.punt | bunk_punt | 1.382 | -0.473 | 0.000 | -0.473 | -0.429 | 11.877 | 23.877 | Stop |
| boat.oyster_skiff | roller_oyster | 1.344 | -0.409 | 0.000 | -0.409 | -0.364 | 11.625 | 23.625 | Stop |
| boat.sport_skiff | roller_sport | 1.565 | -0.411 | 0.000 | -0.411 | -0.366 | 13.101 | 25.101 | Stop |
| boat.bowrider | tandem_bowrider | 2.052 | -1.033 | 0.000 | -1.033 | -0.989 | 16.348 | 28.348 | Stop |
| boat.go_fast | tandem_go_fast | 2.665 | -1.121 | 0.000 | -1.121 | -1.077 | 20.435 | 32.435 | Stop |

### Launch-grade slip

26.5% grade (14.84°), 20 m horizontal run, 5.3 m fall, toe −3.1 m. The longest required aft axle station is 18.868 m at low water. The four smaller pairs keep their original hitch spacing. The tandem results use the extensions shown.

| Hull | Trailer | Depth | Stock rear | Extension | Rear | Exhaust | High | Low | Result |
|---|---|---:|---:|---:|---:|---:|---:|---:|---|
| boat.dory | bunk_dory | 1.317 | 0.152 | 0.000 | 0.152 | 0.064 | 6.479 | 13.271 | Release |
| boat.punt | bunk_punt | 1.422 | 0.146 | 0.000 | 0.146 | 0.059 | 6.875 | 13.668 | Release |
| boat.oyster_skiff | roller_oyster | 1.385 | 0.229 | 0.000 | 0.229 | 0.142 | 6.736 | 13.529 | Release |
| boat.sport_skiff | roller_sport | 1.724 | 0.269 | 0.000 | 0.269 | 0.182 | 8.017 | 14.809 | Release |
| boat.bowrider | tandem_bowrider | 2.142 | -0.382 | 2.250 | 0.194 | 0.107 | 9.592 | 16.384 | Release |
| boat.go_fast | tandem_go_fast | 2.800 | -0.134 | 1.250 | 0.187 | 0.099 | 12.075 | 18.868 | Release |

## Ways ashore and winter placement

The paid sets pair a fitted rail carriage and fixed capstan with the matching hydraulic trailer and a shared tractor. Every repair uses the matching stand set, a washer and spare gear alongside. The winter column gives the default scene.

| Hull | Way ashore and reason | Winter |
|---|---|---|
| boat.bowrider | Paid service on village slip, [rail](ways_bowrider.html) and [yard trailer](hydraulic_bowrider.html) | [Covered](cover_bowrider.html) |
| boat.canoe | hand carry — Light paddle craft, crew carry | [Covered](cover_canoe.html) |
| boat.cape_islander | Paid service on launch slip, [rail](ways_cape_islander.html) and [yard trailer](hydraulic_cape_islander.html) | [Open under repair](stand_cape_islander.html) |
| boat.coast_guard_lifeboat | regional dock — Over 12 t village study range | [Open under repair](stand_coast_guard_lifeboat.html) |
| boat.coastal_packet | regional dock — Over 15 m village set length | [Open under repair](stand_coastal_packet.html) |
| boat.console_skiff | Paid service on village slip, [rail](ways_console_skiff.html) and [yard trailer](hydraulic_console_skiff.html) | [Covered](cover_console_skiff.html) |
| boat.dory | hand slip — Hand line and timber rollers from the start | [Covered](cover_dory.html) |
| boat.dory_outboard | hand slip — Hand line and timber rollers from the start | [Covered](cover_dory_outboard.html) |
| boat.expedition_yacht_120 | regional dock — Over 15 m village set length | [Open under repair](stand_expedition_yacht_120.html) |
| boat.express_cruiser | Paid service on launch slip, [rail](ways_express_cruiser.html) and [yard trailer](hydraulic_express_cruiser.html) | [Open under repair](stand_express_cruiser.html) |
| boat.go_fast | Paid service on launch slip, [rail](ways_go_fast.html) and [yard trailer](hydraulic_go_fast.html) | [Covered](cover_go_fast.html) |
| boat.harbour_tug | regional dock — Over 15 m village set length | [Open under repair](stand_harbour_tug.html) |
| boat.jet_ski | hand cart — Small craft, crew cart on village slip | [Covered](cover_jet_ski.html) |
| boat.lease_scow | Paid service on village slip, [rail](ways_lease_scow.html) and [yard trailer](hydraulic_lease_scow.html) | [Covered](cover_lease_scow.html) |
| boat.lobster_boat | Paid service on village slip, [rail](ways_lobster_boat.html) and [yard trailer](hydraulic_lobster_boat.html) | [Covered](wrap_lobster_boat.html) |
| boat.lobster_inshore_hardtop_fundy | Paid service on village slip, [rail](ways_lobster_inshore_hardtop_fundy.html) and [yard trailer](hydraulic_lobster_inshore_hardtop_fundy.html) | [Open under repair](stand_lobster_inshore_hardtop_fundy.html) |
| boat.lobster_inshore_hardtop_newfoundland | Paid service on village slip, [rail](ways_lobster_inshore_hardtop_newfoundland.html) and [yard trailer](hydraulic_lobster_inshore_hardtop_newfoundland.html) | [Open under repair](stand_lobster_inshore_hardtop_newfoundland.html) |
| boat.lobster_inshore_hardtop_northumberland | Paid service on village slip, [rail](ways_lobster_inshore_hardtop_northumberland.html) and [yard trailer](hydraulic_lobster_inshore_hardtop_northumberland.html) | [Open under repair](stand_lobster_inshore_hardtop_northumberland.html) |
| boat.lobster_inshore_open_fundy | Paid service on village slip, [rail](ways_lobster_inshore_open_fundy.html) and [yard trailer](hydraulic_lobster_inshore_open_fundy.html) | [Open under repair](stand_lobster_inshore_open_fundy.html) |
| boat.lobster_inshore_open_newfoundland | Paid service on village slip, [rail](ways_lobster_inshore_open_newfoundland.html) and [yard trailer](hydraulic_lobster_inshore_open_newfoundland.html) | [Open under repair](stand_lobster_inshore_open_newfoundland.html) |
| boat.lobster_inshore_open_northumberland | Paid service on village slip, [rail](ways_lobster_inshore_open_northumberland.html) and [yard trailer](hydraulic_lobster_inshore_open_northumberland.html) | [Open under repair](stand_lobster_inshore_open_northumberland.html) |
| boat.lobster_offshore_hardtop_fundy | Paid service on launch slip, [rail](ways_lobster_offshore_hardtop_fundy.html) and [yard trailer](hydraulic_lobster_offshore_hardtop_fundy.html) | [Open under repair](stand_lobster_offshore_hardtop_fundy.html) |
| boat.lobster_offshore_hardtop_newfoundland | regional dock — Over 12 t village study range | [Open under repair](stand_lobster_offshore_hardtop_newfoundland.html) |
| boat.lobster_offshore_hardtop_northumberland | regional dock — Over 12 t village study range | [Open under repair](stand_lobster_offshore_hardtop_northumberland.html) |
| boat.lobster_offshore_open_fundy | Paid service on launch slip, [rail](ways_lobster_offshore_open_fundy.html) and [yard trailer](hydraulic_lobster_offshore_open_fundy.html) | [Open under repair](stand_lobster_offshore_open_fundy.html) |
| boat.lobster_offshore_open_newfoundland | regional dock — Over 12 t village study range | [Open under repair](stand_lobster_offshore_open_newfoundland.html) |
| boat.lobster_offshore_open_northumberland | regional dock — Over 12 t village study range | [Open under repair](stand_lobster_offshore_open_northumberland.html) |
| boat.lobster_standard_hardtop_fundy | Paid service on village slip, [rail](ways_lobster_standard_hardtop_fundy.html) and [yard trailer](hydraulic_lobster_standard_hardtop_fundy.html) | [Open under repair](stand_lobster_standard_hardtop_fundy.html) |
| boat.lobster_standard_hardtop_newfoundland | Paid service on village slip, [rail](ways_lobster_standard_hardtop_newfoundland.html) and [yard trailer](hydraulic_lobster_standard_hardtop_newfoundland.html) | [Open under repair](stand_lobster_standard_hardtop_newfoundland.html) |
| boat.lobster_standard_hardtop_northumberland | Paid service on village slip, [rail](ways_lobster_standard_hardtop_northumberland.html) and [yard trailer](hydraulic_lobster_standard_hardtop_northumberland.html) | [Open under repair](stand_lobster_standard_hardtop_northumberland.html) |
| boat.lobster_standard_open_fundy | Paid service on village slip, [rail](ways_lobster_standard_open_fundy.html) and [yard trailer](hydraulic_lobster_standard_open_fundy.html) | [Open under repair](stand_lobster_standard_open_fundy.html) |
| boat.lobster_standard_open_newfoundland | Paid service on village slip, [rail](ways_lobster_standard_open_newfoundland.html) and [yard trailer](hydraulic_lobster_standard_open_newfoundland.html) | [Open under repair](stand_lobster_standard_open_newfoundland.html) |
| boat.lobster_standard_open_northumberland | Paid service on village slip, [rail](ways_lobster_standard_open_northumberland.html) and [yard trailer](hydraulic_lobster_standard_open_northumberland.html) | [Open under repair](stand_lobster_standard_open_northumberland.html) |
| boat.motor_yacht_84 | regional dock — Over 15 m village set length | [Open under repair](stand_motor_yacht_84.html) |
| boat.oyster_skiff | Paid service on village slip, [rail](ways_oyster_skiff.html) and [yard trailer](hydraulic_oyster_skiff.html) | [Covered](cover_oyster_skiff.html) |
| boat.punt | Paid service on village slip, [rail](ways_punt.html) and [yard trailer](hydraulic_punt.html) | [Covered](cover_punt.html) |
| boat.punt_upgraded | Paid service on village slip, [rail](ways_punt_upgraded.html) and [yard trailer](hydraulic_punt_upgraded.html) | [Covered](cover_punt_upgraded.html) |
| boat.purse_seiner | regional dock — Over 15 m village set length | [Open under repair](stand_purse_seiner.html) |
| boat.scallop_dragger | regional dock — Over 15 m village set length | [Open under repair](stand_scallop_dragger.html) |
| boat.sea_kayak | hand carry — Light paddle craft, crew carry | [Covered](cover_sea_kayak.html) |
| boat.side_dragger | regional dock — Over 15 m village set length | [Open under repair](stand_side_dragger.html) |
| boat.sloop_30 | specialist lift — Deep fin needs a keel slot and slings | [Open under repair](stand_sloop_30.html) |
| boat.sloop_88 | regional dock — Over 15 m village set length | [Open under repair](stand_sloop_88.html) |
| boat.sport_fisher_convertible | regional dock — Over 15 m village set length | [Open under repair](stand_sport_fisher_convertible.html) |
| boat.sport_fisher_skybridge | regional dock — Over 15 m village set length | [Open under repair](stand_sport_fisher_skybridge.html) |
| boat.sport_skiff | Paid service on village slip, [rail](ways_sport_skiff.html) and [yard trailer](hydraulic_sport_skiff.html) | [Covered](cover_sport_skiff.html) |
| boat.sport_skiff_mk2 | Paid service on village slip, [rail](ways_sport_skiff_mk2.html) and [yard trailer](hydraulic_sport_skiff_mk2.html) | [Covered](cover_sport_skiff_mk2.html) |
| boat.sport_skiff_twin | Paid service on village slip, [rail](ways_sport_skiff_twin.html) and [yard trailer](hydraulic_sport_skiff_twin.html) | [Covered](cover_sport_skiff_twin.html) |
| boat.stern_trawler | regional dock — Over 15 m village set length | [Open under repair](stand_stern_trawler.html) |
| boat.stern_trawler_mk2 | regional dock — Over 15 m village set length | [Open under repair](stand_stern_trawler_mk2.html) |
| boat.tanker | regional dock — Over 15 m village set length | [Open under repair](stand_tanker.html) |
| boat.yacht_tender | Paid service on village slip, [rail](ways_yacht_tender.html) and [yard trailer](hydraulic_yacht_tender.html) | [Covered](cover_yacht_tender.html) |
| boat.zodiac_frc | Paid service on village slip, [rail](ways_zodiac_frc.html) and [yard trailer](hydraulic_zodiac_frc.html) | [Covered](cover_zodiac_frc.html) |
| boat.zodiac_hurricane | Paid service on village slip, [rail](ways_zodiac_hurricane.html) and [yard trailer](hydraulic_zodiac_hurricane.html) | [Covered](cover_zodiac_hurricane.html) |
| hull.banks_schooner | regional dock — Over 15 m village set length | [Open under repair](stand_banks_schooner.html) |
| hull.sailing_dinghy | hand cart — Small craft, crew cart on village slip | [Covered](cover_sailing_dinghy.html) |
| hull.mussel_boat | specialist lift — No declared mass for village equipment | [Open under repair](stand_mussel_boat.html) |
| hull.lobster_carrier | specialist lift — No declared mass for village equipment | [Open under repair](stand_lobster_carrier.html) |
| hull.island_landing_craft | specialist lift — No declared mass for village equipment | [Open under repair](stand_island_landing_craft.html) |
<!-- /measured -->

## Import order

1. Load ashore.rig.js once. Each contract selects a body on BoatsAshoreIso. Read its own cell and pivot. Call assembly(resolve({body,weather:false})) for faces and axes, anchors(heading,{body}) for work positions and render(heading,{body}) for a preview. Every body has a matching gameplay file and harness. Units are metres and kg. Sizes are bounding spans in x, y and z at rest. Equipment masses are design estimates.
2. The shipyard part list supplies haulout for supports and rail machinery and yard for loose gear, access and covers. The vehicle kind table supplies towed_bodies for the unpowered hydraulic carrier and trailer additions. Resolve additions by parent id. Never register the strap as a second trailer. All proposed couplings stay disabled. The service views align the existing tractor pin at 0.40 m. Its rating remains unverified.
3. Stand, wood and steel picks are alternative fitted sets. Place the named hull at origin with no scale change. Each contact records pad centre x,y,z, full width and length, slope m, angle in degrees and least gap. The top is z + m times the transverse distance from centre. A zero x denotes a keel stack. The screw retracts 10 cm with its pad. Hydraulic controls retract each whole side outward 24 cm and down 14 cm. Fit at zero. Use weather true for rust and grey timber. Mount covers in hull coordinates. Select frameOnly for bows without cloth. The ladder is fitted in the supported hull's ground frame.
4. Both slips have a crest 2.2 m above datum and tide 0 to 1.8 m. Use the slope g of the selected profile. The vertical water depth at horizontal distance u downhill is tide − 2.2 + g × u. Use +y uphill in the kit and rotate by atan(g) about x. The aft axle's ground point is the depth reference. For every launch state, local water z at y is atCentre − g × y. AboveKeel uses the hull origin. Axles, rear tyre contact and exhaust lip report signed immersion in metres, positive when submerged. Stop at first rear tyre or exhaust contact. A depth beyond the toe requires more tide or a different site. These are placement proposals, never driving instructions.
5. On the marine railway, set the local origin at the top carriage centre on the ramp, offset from the crest by topFromCrest along the slope. Match the rail head at 0.10 m. Apply the same rotation as above. Travel 0 to 1 moves all faces tagged travel and the hull together. Payout is a changing span between the fixed capstan and the moving eye. The head, mid and foot sheets reuse the shipyard slip builder.

## What the measurements establish

Fleet entries use authored length, draught and mass when available. DWL is a separate visual reference. Walk beams or variant beams take precedence over mesh width, which can include fittings. Unregistered walk hulls use the deck cargo identifiers. Missing mass is null. The dinghy and schooner use design displacement. Outboard dory and upgraded punt use the parent shell. The twin uses the Mk II shell. Keel categories are working support classifications. No lift is inferred from a cleat.

The support solver clips the actual triangle fans to each footprint. It tilts the pad using two transverse samples, translates to the minimum, then backs off 1 mm. A second measurement subtracts the pad plane from each hull vertex before clipping. The trailer check recomputes the pinned rests including the six upper roller facets. With weight assumed on the centreline at midships, the rectangle between the extreme pairs, reduced by half the pad dimensions, bounds the reported conservative plan margin. Unknown loading, wind, material strength and overturning under motion are outside this check. Large ships illustrate spacing only.

Float-off uses a constant effective area calibrated to the reference displacement at the declared draught in 1025 kg/m³ water. Use the deeper of the amidships buoyancy estimate and immersion of the highest support for the proposed release cue. This cannot resolve trim, stern lift, last roller release or engine clearance. The band clips only the subjects. No water surface is supplied. The dually wheel centre and radius define ground contact. Its original faceted tyre silhouette sits about 11 mm above that plane at rest. All donor meshes remain unchanged.

The numerical checks cover the exported parts in five positions and both finishes, material slots, fitted gaps, static margins, mass balance at reference draught, rail path, wheel ground and identifiers. They do not establish editor import, runtime articulation, player reach, loaded buoyancy or a safe working load.

## Check results

After regenerating the sheets, `node make.cjs` completed a read-only comparison with no mismatches across 194 bodies and 392 PNGs (196 pairs). The numerical checks reported no assertion failures for export names, materials, rigid poses, pad and bunk fit, support margins, rail movement, wheel contact, launch geometry or id collisions. `node tables.cjs` reproduced both tables and all 59 placement rows. Use `node tables.cjs --write` after a changed build to refresh them.

The five study ids and rig filenames also matched their deck cargo records directly. There are 30 paid service sets, 29 other routes and 20 default covers. All 59 hulls have a repair placement.

**Remaining limits.** All six stock pairings fail the dry stop criterion on the village slip. Two stock tandems still fail on the launch-grade slip. The drawn extensions give positive clearance on that profile in the provisional calculation. No editor import, live release, towing capacity, extension strength or player interaction was verified.
