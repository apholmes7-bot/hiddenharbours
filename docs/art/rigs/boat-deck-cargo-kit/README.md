# Deck cargo · source review

Use one JSON file per hull with [fleet-cargo/1](../fleet-cargo-kit/README.md).
The 54 boat ids reference the existing definitions. Five hull ids identify
walk-only designs pending registration. Read the source gameplay file alongside
each addition. Preserve its anchors, cuts, walk and prop sockets. The new
layouts are **alternative** arrangements on the named working surface. Never
add the existing cargo stacks, pots or tubs on top of these bookings.

## Must stay clear

* Rig metres from keel bottom at midships. Positive x goes to starboard, y
  forward and z up. The bay stands at deck z. The centre in each manifest
  gives x and y in that frame and **height above that deck**. Add deckZ once
  for the absolute height. Use the loaded body transform once.
* The deck plan runs stern left, bow right. Green positions accept wooden
  traps. Blue positions take other loads. Crosses mark the handoff for that
  step. Red reserves protect the helm, sight corridor, seats, working rail,
  door apron, hatches and obstacles. Orange marks the protected passage.
  Grey shows the remaining surface before edge clearance. Keep drains open
  with a 60 mm nominal setback. Individual drain openings lack a uniform map.
* Use the source walk holes, conservatively bounded in plan. Retain all
  19 published pot reserves including the door approach, starboard passage,
  hauling station and bait corner. A closed flush lid can take a foot but
  never a stack. Read the lobster hatch frames directly from the 8 mm
  mounting faces. Keep the Cape engine box clear. The boat with a through-house
  route to the aft mooring deck still needs that route. Keep the packet's
  folding covers clear and use its midship gap. No berth length limit here.
* On the other working decks reserve a 520 mm nominal lane and the helm's
  forward strip. Protect seat and console stations and door approaches where
  supplied. Use the original walk network beyond the selected surface.
  These are planar reservations. Pinch points around holes, door sweeps,
  roof overhangs, standing reach and end-to-end walking need a moving crew review.
* The numbered rows give the order within each list. Book pallets before
  hand cargo. Load outboard positions before occupying their walker points.
  Work back toward the hauling point, or the starboard stern on boats without
  one. Unload in reverse, top first. Use lifting assistance above shoulder
  height and for heavy goods. Every physical unit has a slot and tier.
  Overlapping or reach-blocking alternatives exclude one another. The plans
  split conflicting footprints into separate panels. A numbered overlay does
  not grant a second floor.
* Treat every five-high example as **unsafe to sail**. Tall unrestrained
  rows catch wind, obscure the near deck and raise the centre. Even on a
  freighter the stern moments need review. No deck strength, stability or
  lashing capacity is implied. Reject fuel bookings pending segregation and
  venting review. Check crew, tankage and freeboard separately.

The grid searches both orientations in columns spaced at 40 mm candidate
offsets, scanning longitudinally in 25 mm steps with 25 mm between units.
Select the maximum count of compatible columns in each bank. The result is
a five-tier capacity for this row pattern on the nominated deck only. It
excludes washboards, below-deck holds, diagonal packing and movable fixtures.
Clear area estimates sample 50 mm square cells after reserves and edge inset.
Walk polygons already allow for the walker on many designs. Narrow boats may
still have a tub socket or a hold even when no new free-standing stack fits.
A zero load is a refusal, drawn empty. The jet ski needs its boarding step,
the go-fast offers sloping foredeck and engine covers, and the oyster skiff
already has crates and a bucket in the walk exclusions.

## Contents and mass

Use the [existing catalogue](../fleet-cargo-kit/loads.json) plus [two deck
looks](loads.json). Preserve original reference ids, including the bucket.
The bucket examples use the 8 kg hand limit. A supply tray carries bait.
Coming home uses the slatted crate or smaller catch container first, then
two traps if space permits. Read the actual items list for curtailed runs.
Supply mixes use groceries on a pallet where possible, a tray, a 5 L can,
line and small containers in available positions.

| Source | Outside x × y × z in metres | Booking basis |
|---|---|---|
| DeckPot, LobsterPotStack, LobsterTrap | 1.128 × 0.689 × 0.51 | 32 kg each, marked assumed by the definition. Round depth up 1 mm. Five on deck, two on washboards only |
| TrapIso.DIMS wood, wire | 1.06 × 0.56 × 0.44 and 1.22 × 0.54 × 0.40 | Body only. The fleet wire envelope with gear is 1.256 × 0.576 × 0.463 |
| TrapIso crabWire, crabCone | 0.80 × 0.52 × 0.31 and 0.96 × 0.96 × 1.18 | Separate designs, excluded from lobster totals |
| DeckCrate.DIMS and CarryContainers lobster crate | 0.72 × 0.56 × 0.40 and 0.90 × 0.60 × 0.35 | Different looks. Use the 45 kg example ceiling and two tiers for both pending weighing |
| FishTote closed vertex bounds | 1 × 1 × 0.965 | Existing sockets only, no inferred gross |
| Fish tray and clam tote | 0.80 × 0.50 × 0.20 and 0.56 × 0.38 × 0.28 | 25 and 29 kg |
| Research tub 460 and 660 | 1.23 × 1.03 × 0.58 and 1.23 × 1.03 × 0.75 | 500 and 700 kg examples, single tier |
| Bucket and fleet coil | 0.32 × 0.32 × 0.38 and 0.42 × 0.24 × 0.12 | Bucket 20 kg gross limit, coil 5 kg proposed |
| FuelIso cans 5 and 20 L | 0.276 × 0.146 × 0.368 and 0.356 × 0.188 × 0.546 | 4.53 and 17.1 kg full |
| DeckGear.FOOTPRINT bait box and bin | 0.78 × 0.56 × 0.48 and 0.64 × 0.64 × 0.88 | No separate gross established. Use the measured tray booking for bait |
| BuoyIso float and spindle | 0.312 diameter × 1.225 high | No separate gross established |
| supply.ice | No dimensions or mass in the definition | Weigh inside the catch gross, never infer mass from price |
| GMA bare, fish totes, groceries, wrapped cartons, propane | 1.016 × 1.219 with heights 0.14, 1.34, 1.02, 1.02, 1.06 | 20, 320, 448, 448 and 396.032 kg including tare |

BoatLoadAboard sums positive source kilograms, adding tank fuel only when
configured. BoatLoadMath uses hull mass and power for handling, waterplane
area and density for bounded sink and sink for trim. BoatLoadMathTests cover
neutral and bounded responses. PlayerPotStacksTests check count times trap
mass. The current interface takes no position or roll moment. Sum each gross
once, including contents. Never count a pot already on the ledger again.
Centres assume uniform rectangular loads with evenly spaced tiers. Cargo
alone cannot establish vessel stability.

## Asks of the cargo schema

* Give vessels a deck area and an explicit surface frame. Until then the
  required road token is a placeholder. Resolve cargo.extra.area and deckZ.
  Axles are empty. Payload is the highest illustrated gross for review only.
* Support hold access through a hatch, hoist handoffs, rail lashings and
  rated tie points. No fork path or invented socket. Read extra.handling,
  keep and rejected. Blocked examples never enter bookable lists.
* Support nested tier pitch and slew per host. The road pot remains single.
  The deck look uses full 0.51 m pitch as version 1 requires, giving 2.55 m.
  The existing 0.44 m deck step would give 2.27 m plus lateral slew.
* Carry gross moments, waterline, safe loading limits and eye position.
  Read extra.loads, helm, eye, sight and stack. Eye estimates add 0.78 m
  seated or 1.55 m upright to the helm reference. Sight describes added
  occlusion by cargo only. The level forward strip is protected.

## Review

Run in this directory with Node 24. Use the original main revision as the
argument after merge. The checks read the source files and the proof pixels.

```sh
node check.cjs d3e841dfecbe7aa6f2c3cabfc606a1858f83977d
node check-pictures.cjs
```

To re-author, run build.cjs, proof.cjs and plans.cjs in order. The heading
sheets use the south camera at 40 degrees, 32 pixels per metre and the fleet
palette. Larger hulls split across more sheets. Read the first heading from
the filename. Rows run empty, setting day, coming home and supply run.
The [helm profile](proof/helm-1x.png) projects the inshore open Fundy stacks
onto the longitudinal plane. Proofs use static hull faces and shared material
bindings. Separate motor layers, moving fittings, crew, weather and water are
outside the composite. Related builds can look identical. The gameplay pins
on Cape Islander, lobster boat and coastal packet differ from current rig
bytes. Inspect those pairs locally before import.

## Hull index

| Hull | Length m | Beam m | Surface | Clear m² | Existing stowage |
|---|---:|---:|---|---:|---|
| [boat.jet_ski](boat.jet_ski.json) · [plan](proof/jet_ski-plan-1x.png) · [views](proof/jet_ski-n-1x.png) | 3.3 | 1.2 | aft_deck | 0 | 1 HU |
| [hull.sailing_dinghy](hull.sailing_dinghy.json) · [plan](proof/sailing_dinghy-plan-1x.png) · [views](proof/sailing_dinghy-n-1x.png) | 4.2 | 1.4 | cockpit | 0 | no Def |
| [boat.dory](boat.dory.json) · [plan](proof/dory-plan-1x.png) · [views](proof/dory-n-1x.png) | 4.5 | 1.5 | floor | 0 | 6 HU, deck container, oarStow 2, tubs 1 |
| [boat.dory_outboard](boat.dory_outboard.json) · [plan](proof/dory_outboard-plan-1x.png) · [views](proof/dory_outboard-n-1x.png) | 4.5 | 1.5 | floor | 0 | 6 HU, deck container, oarStow 2, tubs 1 |
| [boat.canoe](boat.canoe.json) · [plan](proof/canoe-plan-1x.png) · [views](proof/canoe-n-1x.png) | 4.9 | 0.9 | bottom | 0 | 2 HU |
| [boat.sea_kayak](boat.sea_kayak.json) · [plan](proof/sea_kayak-plan-1x.png) · [views](proof/sea_kayak-n-1x.png) | 5.2 | 0.55 | cockpit | 0 | 1 HU, hatches 3 |
| [boat.punt](boat.punt.json) · [plan](proof/punt-plan-1x.png) · [views](proof/punt-n-1x.png) | 5.2 | 1.58 | floor | 0.4125 | 14 HU, deck container, tubs 2 |
| [boat.punt_upgraded](boat.punt_upgraded.json) · [plan](proof/punt_upgraded-plan-1x.png) · [views](proof/punt_upgraded-n-1x.png) | 5.2 | 1.58 | floor | 0.4125 | 14 HU, deck container, tubs 2 |
| [boat.oyster_skiff](boat.oyster_skiff.json) · [plan](proof/oyster_skiff-plan-1x.png) · [views](proof/oyster_skiff-n-1x.png) | 5.5 | 2 | floor | 0.1 | 8 HU, crates 3 |
| [boat.yacht_tender](boat.yacht_tender.json) · [plan](proof/yacht_tender-plan-1x.png) · [views](proof/yacht_tender-n-1x.png) | 5.817 | 2.2 | cockpit | 0 | 6 HU |
| [boat.bowrider](boat.bowrider.json) · [plan](proof/bowrider-plan-1x.png) · [views](proof/bowrider-n-1x.png) | 5.98 | 2.29 | cockpit | 0.065 | 8 HU |
| [boat.zodiac_frc](boat.zodiac_frc.json) · [plan](proof/zodiac_frc-plan-1x.png) · [views](proof/zodiac_frc-n-1x.png) | 6.66 | 2.8 | cockpit | 3.175 | 6 HU |
| [boat.console_skiff](boat.console_skiff.json) · [plan](proof/console_skiff-plan-1x.png) · [views](proof/console_skiff-n-1x.png) | 7 | 2.3 | cockpit | 2.885 | 20 HU, tubs 3 |
| [boat.sport_skiff](boat.sport_skiff.json) · [plan](proof/sport_skiff-plan-1x.png) · [views](proof/sport_skiff-n-1x.png) | 7 | 2.3 | cockpit | 1.005 | 8 HU, tubs 3 |
| [boat.sport_skiff_twin](boat.sport_skiff_twin.json) · [plan](proof/sport_skiff_twin-plan-1x.png) · [views](proof/sport_skiff_twin-n-1x.png) | 7 | 2.3 | cockpit | 1.005 | 8 HU, tubs 3 |
| [boat.sport_skiff_mk2](boat.sport_skiff_mk2.json) · [plan](proof/sport_skiff_mk2-plan-1x.png) · [views](proof/sport_skiff_mk2-n-1x.png) | 7 | 2.54 | cockpit | 2.5125 | 10 HU, tubs 3 |
| [boat.zodiac_hurricane](boat.zodiac_hurricane.json) · [plan](proof/zodiac_hurricane-plan-1x.png) · [views](proof/zodiac_hurricane-n-1x.png) | 7.28 | 2.96 | cockpit | 3.85 | 8 HU |
| [boat.lease_scow](boat.lease_scow.json) · [plan](proof/lease_scow-plan-1x.png) · [views](proof/lease_scow-n-1x.png) | 8 | 3 | deck | 1.37 | 30 HU |
| [boat.lobster_inshore_hardtop_fundy](boat.lobster_inshore_hardtop_fundy.json) · [plan](proof/lobster_inshore_hardtop_fundy-plan-1x.png) · [views](proof/lobster_inshore_hardtop_fundy-n-1x.png) | 8.6 | 3.46 | cockpit | 5.6775 | 26 HU, pot reserves, tubs 5 |
| [boat.lobster_inshore_hardtop_newfoundland](boat.lobster_inshore_hardtop_newfoundland.json) · [plan](proof/lobster_inshore_hardtop_newfoundland-plan-1x.png) · [views](proof/lobster_inshore_hardtop_newfoundland-n-1x.png) | 8.6 | 3.58 | cockpit | 5.9975 | 26 HU, pot reserves, tubs 5 |
| [boat.lobster_inshore_hardtop_northumberland](boat.lobster_inshore_hardtop_northumberland.json) · [plan](proof/lobster_inshore_hardtop_northumberland-plan-1x.png) · [views](proof/lobster_inshore_hardtop_northumberland-n-1x.png) | 8.6 | 3.52 | cockpit | 4.7875 | 26 HU, pot reserves, tubs 5 |
| [boat.lobster_inshore_open_fundy](boat.lobster_inshore_open_fundy.json) · [plan](proof/lobster_inshore_open_fundy-plan-1x.png) · [views](proof/lobster_inshore_open_fundy-n-1x.png) | 8.6 | 3.46 | cockpit | 5.6775 | 26 HU, pot reserves, tubs 5 |
| [boat.lobster_inshore_open_newfoundland](boat.lobster_inshore_open_newfoundland.json) · [plan](proof/lobster_inshore_open_newfoundland-plan-1x.png) · [views](proof/lobster_inshore_open_newfoundland-n-1x.png) | 8.6 | 3.58 | cockpit | 5.9975 | 26 HU, pot reserves, tubs 5 |
| [boat.lobster_inshore_open_northumberland](boat.lobster_inshore_open_northumberland.json) · [plan](proof/lobster_inshore_open_northumberland-plan-1x.png) · [views](proof/lobster_inshore_open_northumberland-n-1x.png) | 8.6 | 3.52 | cockpit | 4.7875 | 26 HU, pot reserves, tubs 5 |
| [boat.sloop_30](boat.sloop_30.json) · [plan](proof/sloop_30-plan-1x.png) · [views](proof/sloop_30-n-1x.png) | 9.4 | 2.98 | cockpit_sole | 2.3025 | 8 HU |
| [boat.express_cruiser](boat.express_cruiser.json) · [plan](proof/express_cruiser-plan-1x.png) · [views](proof/express_cruiser-n-1x.png) | 10.2 | 3.05 | aft_cockpit | 1.17 | 8 HU |
| [hull.mussel_boat](hull.mussel_boat.json) · [plan](proof/mussel_boat-plan-1x.png) · [views](proof/mussel_boat-n-1x.png) | 10.5 | 4.5 | deck | 6.8375 | no Def, tubs 2 |
| [boat.lobster_boat](boat.lobster_boat.json) · [plan](proof/lobster_boat-plan-1x.png) · [views](proof/lobster_boat-n-1x.png) | 12 | 4.4 | cockpit_sole | 10.4925 | 70 HU, tubs 5 |
| [boat.lobster_standard_hardtop_fundy](boat.lobster_standard_hardtop_fundy.json) · [plan](proof/lobster_standard_hardtop_fundy-plan-1x.png) · [views](proof/lobster_standard_hardtop_fundy-n-1x.png) | 12 | 4.32 | cockpit | 11.345 | 70 HU, pot reserves, tubs 5 |
| [boat.lobster_standard_hardtop_newfoundland](boat.lobster_standard_hardtop_newfoundland.json) · [plan](proof/lobster_standard_hardtop_newfoundland-plan-1x.png) · [views](proof/lobster_standard_hardtop_newfoundland-n-1x.png) | 12 | 4.48 | cockpit | 11.3625 | 70 HU, pot reserves, tubs 5 |
| [boat.lobster_standard_hardtop_northumberland](boat.lobster_standard_hardtop_northumberland.json) · [plan](proof/lobster_standard_hardtop_northumberland-plan-1x.png) · [views](proof/lobster_standard_hardtop_northumberland-n-1x.png) | 12 | 4.4 | cockpit | 9.375 | 70 HU, pot reserves, tubs 5 |
| [boat.lobster_standard_open_fundy](boat.lobster_standard_open_fundy.json) · [plan](proof/lobster_standard_open_fundy-plan-1x.png) · [views](proof/lobster_standard_open_fundy-n-1x.png) | 12 | 4.32 | cockpit | 11.345 | 70 HU, pot reserves, tubs 5 |
| [boat.lobster_standard_open_newfoundland](boat.lobster_standard_open_newfoundland.json) · [plan](proof/lobster_standard_open_newfoundland-plan-1x.png) · [views](proof/lobster_standard_open_newfoundland-n-1x.png) | 12 | 4.48 | cockpit | 11.3625 | 70 HU, pot reserves, tubs 5 |
| [boat.lobster_standard_open_northumberland](boat.lobster_standard_open_northumberland.json) · [plan](proof/lobster_standard_open_northumberland-plan-1x.png) · [views](proof/lobster_standard_open_northumberland-n-1x.png) | 12 | 4.4 | cockpit | 9.375 | 70 HU, pot reserves, tubs 5 |
| [boat.go_fast](boat.go_fast.json) · [plan](proof/go_fast-plan-1x.png) · [views](proof/go_fast-n-1x.png) | 12.36 | 2.2 | foredeck_1c | 0 | 8 HU |
| [boat.cape_islander](boat.cape_islander.json) · [plan](proof/cape_islander-plan-1x.png) · [views](proof/cape_islander-n-1x.png) | 12.8 | 4.2 | cockpit_sole | 15.605 | 60 HU, tubs 5 |
| [hull.lobster_carrier](hull.lobster_carrier.json) · [plan](proof/lobster_carrier-plan-1x.png) · [views](proof/lobster_carrier-n-1x.png) | 14 | 5 | working_deck | 8.2775 | no Def, cargo 9 |
| [boat.coast_guard_lifeboat](boat.coast_guard_lifeboat.json) · [plan](proof/coast_guard_lifeboat-plan-1x.png) · [views](proof/coast_guard_lifeboat-n-1x.png) | 14.6 | 4.3 | aft_deck | 3.07 | 6 HU |
| [boat.lobster_offshore_hardtop_fundy](boat.lobster_offshore_hardtop_fundy.json) · [plan](proof/lobster_offshore_hardtop_fundy-plan-1x.png) · [views](proof/lobster_offshore_hardtop_fundy-n-1x.png) | 14.6 | 4.92 | cockpit | 17.485 | 126 HU, pot reserves, tubs 5 |
| [boat.lobster_offshore_hardtop_newfoundland](boat.lobster_offshore_hardtop_newfoundland.json) · [plan](proof/lobster_offshore_hardtop_newfoundland-plan-1x.png) · [views](proof/lobster_offshore_hardtop_newfoundland-n-1x.png) | 14.6 | 5.11 | cockpit | 17.8825 | 126 HU, pot reserves, tubs 5 |
| [boat.lobster_offshore_hardtop_northumberland](boat.lobster_offshore_hardtop_northumberland.json) · [plan](proof/lobster_offshore_hardtop_northumberland-plan-1x.png) · [views](proof/lobster_offshore_hardtop_northumberland-n-1x.png) | 14.6 | 5.02 | cockpit | 14.7075 | 126 HU, pot reserves, tubs 5 |
| [boat.lobster_offshore_open_fundy](boat.lobster_offshore_open_fundy.json) · [plan](proof/lobster_offshore_open_fundy-plan-1x.png) · [views](proof/lobster_offshore_open_fundy-n-1x.png) | 14.6 | 4.92 | cockpit | 17.485 | 126 HU, pot reserves, tubs 5 |
| [boat.lobster_offshore_open_newfoundland](boat.lobster_offshore_open_newfoundland.json) · [plan](proof/lobster_offshore_open_newfoundland-plan-1x.png) · [views](proof/lobster_offshore_open_newfoundland-n-1x.png) | 14.6 | 5.11 | cockpit | 17.8825 | 126 HU, pot reserves, tubs 5 |
| [boat.lobster_offshore_open_northumberland](boat.lobster_offshore_open_northumberland.json) · [plan](proof/lobster_offshore_open_northumberland-plan-1x.png) · [views](proof/lobster_offshore_open_northumberland-n-1x.png) | 14.6 | 5.02 | cockpit | 14.7075 | 126 HU, pot reserves, tubs 5 |
| [boat.sport_fisher_convertible](boat.sport_fisher_convertible.json) · [plan](proof/sport_fisher_convertible-plan-1x.png) · [views](proof/sport_fisher_convertible-n-1x.png) | 16.2 | 5.22 | cockpit | 4.0375 | 100 HU, tubs 2 |
| [hull.island_landing_craft](hull.island_landing_craft.json) · [plan](proof/island_landing_craft-plan-1x.png) · [views](proof/island_landing_craft-n-1x.png) | 18 | 6.2 | well_deck | 30.3125 | no Def, cargo 11 |
| [boat.harbour_tug](boat.harbour_tug.json) · [plan](proof/harbour_tug-plan-1x.png) · [views](proof/harbour_tug-n-1x.png) | 22 | 8 | towing_deck | 21.5325 | 10 HU |
| [boat.scallop_dragger](boat.scallop_dragger.json) · [plan](proof/scallop_dragger-plan-1x.png) · [views](proof/scallop_dragger-n-1x.png) | 22 | 7 | work_deck | 10.455 | 300 HU, holdHatch 1 |
| [boat.side_dragger](boat.side_dragger.json) · [plan](proof/side_dragger-plan-1x.png) · [views](proof/side_dragger-n-1x.png) | 25 | 7 | trawl_deck | 20.3475 | 400 HU, holdHatch 1, holdHatches 2, tubs 5, netStow 1 |
| [boat.motor_yacht_84](boat.motor_yacht_84.json) · [plan](proof/motor_yacht_84-plan-1x.png) · [views](proof/motor_yacht_84-n-1x.png) | 25.5 | 6.139 | aft_deck_aft | 0.8925 | 300 HU |
| [boat.purse_seiner](boat.purse_seiner.json) · [plan](proof/purse_seiner-plan-1x.png) · [views](proof/purse_seiner-n-1x.png) | 27 | 8 | work_deck | 19.1375 | 500 HU, tankHatches 4 |
| [boat.sloop_88](boat.sloop_88.json) · [plan](proof/sloop_88-plan-1x.png) · [views](proof/sloop_88-n-1x.png) | 27 | 6.7 | cockpit_sole | 5.67 | 40 HU |
| [boat.sport_fisher_skybridge](boat.sport_fisher_skybridge.json) · [plan](proof/sport_fisher_skybridge-plan-1x.png) · [views](proof/sport_fisher_skybridge-n-1x.png) | 27.4 | 7.04 | cockpit | 11.24 | 300 HU, tubs 2 |
| [boat.expedition_yacht_120](boat.expedition_yacht_120.json) · [plan](proof/expedition_yacht_120-plan-1x.png) · [views](proof/expedition_yacht_120-n-1x.png) | 36.75 | 8.51 | aft_deck | 19.395 | 1400 HU |
| [boat.stern_trawler](boat.stern_trawler.json) · [plan](proof/stern_trawler-plan-1x.png) · [views](proof/stern_trawler-n-1x.png) | 38 | 9 | trawl_deck | 31.72 | 1400 HU, holdHatch 1, tubs 5 |
| [boat.stern_trawler_mk2](boat.stern_trawler_mk2.json) · [plan](proof/stern_trawler_mk2-plan-1x.png) · [views](proof/stern_trawler_mk2-n-1x.png) | 38 | 9 | trawl_deck | 41.2175 | 1500 HU, holdHatch 1, holdHatches 2, tubs 5 |
| [hull.banks_schooner](hull.banks_schooner.json) · [plan](proof/banks_schooner-plan-1x.png) · [views](proof/banks_schooner-n-1x.png) | 40 | 8 | main_deck | 11.635 | no Def |
| [boat.coastal_packet](boat.coastal_packet.json) · [plan](proof/coastal_packet-plan-1x.png) · [views](proof/coastal_packet-n-1x.png) | 60 | 10.4 | midship_gap | 16.58 | 5500 HU, tubs 5, hold hatch |
| [boat.tanker](boat.tanker.json) · [plan](proof/tanker-plan-1x.png) · [views](proof/tanker-n-1x.png) | 110 | 17.4 | poop_aft | 61.0825 | 34000 HU, tubs 5 |
