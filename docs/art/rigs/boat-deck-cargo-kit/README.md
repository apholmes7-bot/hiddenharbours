# Deck cargo · source review

Use one JSON file per hull with [fleet-cargo/1](../fleet-cargo-kit/README.md).
The 54 boat ids reference the existing definitions. Five hull ids identify
walk-only designs pending registration. Read the source gameplay file alongside
each addition. Preserve its anchors, cuts, walk and prop sockets. The new
layouts are **alternative** arrangements on the named working surface. Never
add the existing cargo stacks, pots or tubs on top of these bookings.

## Decisions recorded

1. Four tiers are the working default wherever a stack fits. Five tiers are exclusive to a separate setting-day booking on qualifying hulls. Read `cargo.extra.defaultLoad`, `stack.workingTiers`, `stack.settingDayTiers` and `loads`. An absent setting-day manifest means no fifth tier.
2. Use full-height wooden pots at 0.51 m per tier, with no nesting. Working tops are 2.04 m above the sole and setting-day tops are 2.55 m.
3. Keep existing sockets. Where a stack cannot fit, load one flat layer on the sole or unused thwarts where possible. Leave rowing, steering and boarding room.
4. On decked wheelhouse boats, use a dedicated ventilated locker. On small open boats, strap cans low and aft on the sole. Teal marks the fuel position. Use only `extra.fuel.slot`. Refuse the spare positions listed in `extra.rejected`.

## Hulls not yet registered

- `hull.sailing_dinghy`
- `hull.mussel_boat`
- `hull.lobster_carrier`
- `hull.island_landing_craft`
- `hull.banks_schooner`

## Loading limits

The proposed fifth-tier screen requires a working stack, a handling station or working cargo deck, 2.60 m headroom and an unobstructed level eye ray forward. The trap centre must lie within 20% of beam from centreline and 35% of length from amidships. These are layout review thresholds. They do not establish freeboard, deck strength, stability or restraint performance. Check `stack.settingDayCheck` for each result. The 34 four-tier hulls include 22 with a separate fifth-tier set.

The Cape Islander reserve is keyed by rig path. Keep everything aft of the house and its approach. The [Cape Islander](proof/cape_islander-n-1x.png) carries seven stacks, 28 working or 35 setting. The [dory](proof/dory-n-1x.png) and punt each take two pots in one layer. Their forward support outlines follow the flared sides at thwart height, separate from the much narrower walker-centre polygons. Removable bearers and their fixings are proposals. The aft dory rowing station and the mid punt station remain in use. The oyster skiff exchanges its loose crates and bucket for the load. The other skiffs and both inflatable builds also use single layers. The mussel boat takes one wire pot.

Six hulls take small goods only. The lease scow and lifeboat have equipment exclusions, the express cruiser and convertible have confined cockpits, and the 30-foot sloop and 84-foot yacht have only small positions outside the access lanes. Seven have no new booking. Each records `noCargoReason` and shows the empty silhouette throughout.

| Hull | Reason |
|---|---|
| Jet ski | Keep the boarding step clear for recovery |
| Sailing dinghy | Centreboard, thwart and boom sweep |
| Canoe | Only 0.20 m of centre room between seats |
| Sea kayak | Cockpit needed for feet and seat |
| Yacht tender | Only a 0.66 m boarding strip |
| Bowrider | Seat exclusions and bow access |
| Go-fast | Sloped foredeck and engine covers |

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
  with a 60 mm nominal grid setback (10 mm on fitted small-boat positions). Individual drain openings lack a uniform map.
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
* Secure upper tiers before departure. Check list and trim for offset
  bookings, especially end loading on the tanker. Confirm crew, tankage,
  ventilation, freeboard, loading limits and lashings locally.

The grid searches both orientations in columns spaced at 40 mm candidate
offsets, scanning longitudinally in 25 mm steps with 25 mm between units.
Select the maximum count of compatible columns in each bank. The result is
a position count for this row pattern on the nominated deck only. It
excludes washboards, below-deck holds, diagonal packing and movable fixtures.
Clear area estimates sample 50 mm square cells after reserves and edge inset.
Walk polygons already allow for the walker on many designs. Narrow boats may
still have a tub socket or a hold even when no new free-standing stack fits.
A zero load is a refusal, drawn empty. The jet ski needs its boarding step,
the go-fast offers sloping foredeck and engine covers, and the oyster skiff
already has crates and a bucket in the walk exclusions.

## Contents and mass

Use the [existing catalogue](../fleet-cargo-kit/loads.json) and [deck looks](loads.json).
Keep original reference ids. Limit the bucket to 8 kg by hand.
Working, coming home and supply run are alternative bookings.
Each four-tier hull brings back catch in crates and totes, a bait box and
coiled line. Smaller decks take the subset in the manifest. Supply runs
use sacks, crates and 60 L water drums where space allows. All decks with
pallet positions take a pallet. A mixed lot combines two crates, two sacks,
one drum and the pallet, with separate mass moments. Full cans in small
boats stay strapped throughout. On larger vessels the supply booking
includes the vented locker and full can together. Reserve the vent route
and keep fuel away from ignition. No fuel locker tare is counted twice.

| Source | Outside x × y × z in metres | Booking basis |
|---|---|---|
| DeckPot, LobsterPotStack, LobsterTrap | 1.128 × 0.689 × 0.51 | 32 kg each, marked assumed by the definition. Round depth up 1 mm. Four working, five on qualifying setting runs |
| TrapIso.DIMS wood, wire | 1.06 × 0.56 × 0.44 and 1.22 × 0.54 × 0.40 | Body only. The fleet wire envelope with gear is 1.256 × 0.576 × 0.463 |
| TrapIso crabWire, crabCone | 0.80 × 0.52 × 0.31 and 0.96 × 0.96 × 1.18 | Separate designs, excluded from lobster totals |
| DeckCrate.DIMS and CarryContainers lobster crate | 0.72 × 0.56 × 0.40 and 0.90 × 0.60 × 0.35 | Different looks. Use the 45 kg example ceiling and two tiers for both pending weighing |
| FishTote closed vertex bounds | 1 × 1 × 0.965 | Existing sockets only, no inferred gross |
| Fish tray and clam tote | 0.80 × 0.50 × 0.20 and 0.56 × 0.38 × 0.28 | 25 and 29 kg |
| Research tub 460 and 660 | 1.23 × 1.03 × 0.58 and 1.23 × 1.03 × 0.75 | 500 and 700 kg examples, single tier |
| Bucket and fleet coil | 0.32 × 0.32 × 0.38 and 0.42 × 0.24 × 0.12 | Bucket 20 kg gross limit, coil 5 kg proposed |
| FuelIso cans 5 and 20 L | 0.276 × 0.146 × 0.368 and 0.356 × 0.188 × 0.546 | 4.53 and 17.1 kg full |
| DeckGear.FOOTPRINT bait box and bin | 0.78 × 0.56 × 0.48 and 0.64 × 0.64 × 0.88 | Bait box faces extend to 0.81 × 0.59 × 0.478. Use the tray gross of 25 kg as a proposal |
| Steel water drum, 60 L | 0.44 × 0.552 × 0.638 | Outer fittings included. 8 kg tare and 60 kg water |
| Ventilated locker | 0.32 × 0.24 × 0.44 | Proposed 3 kg enclosure plus full 5 L can |
| Mixed pallet | 1.016 × 1.219 × 0.94 | 228 kg including 20 kg tare |
| BuoyIso float and spindle | 0.312 diameter × 1.225 high | No separate gross established |
| supply.ice | No dimensions or mass in the definition | Weigh inside the catch gross, never infer mass from price |
| GMA bare, fish totes, groceries, wrapped cartons, propane | 1.016 × 1.219 with heights 0.14, 1.34, 1.02, 1.02, 1.06 | 20, 320, 448, 448 and 396.032 kg including tare |

BoatLoadAboard sums positive source kilograms, adding tank fuel only when
configured. BoatLoadMath uses hull mass and power for handling, waterplane
area and density for bounded sink and sink for trim. BoatLoadMathTests cover
neutral and bounded responses. PlayerPotStacksTests check count times trap
mass. The current interface takes no position or roll moment. Sum each gross
once, including contents. Never count a pot already on the ledger again.
Centres use uniform unit masses at full tier spacing and include the height of each support. Cargo
alone cannot establish vessel stability.

## Asks of the cargo schema

* Give vessels a deck area and an explicit surface frame. Until then the
  required road token is a placeholder. Resolve cargo.extra.area and deckZ.
  Axles are empty. Payload is the highest illustrated gross for review only.
* Support hold access through a hatch, hoist handoffs, rail lashings and
  rated tie points. No fork path or invented socket. Read extra.handling,
  keep and rejected. Blocked examples never enter bookable lists.
* Support tier limits by host and load set. The road pot remains single.
  The deck look uses the entire pot height for each unit.
* Carry gross moments, waterline, safe loading limits and eye position.
  Read extra.loads, helm, eye, sight and stack. Eye estimates add 0.78 m
  seated or 1.55 m upright to the helm reference. Sight describes added
  occlusion by cargo only. The level forward strip is protected.

## Check results

Both checks completed without failures for this revision. The source check
covered 59 hulls, 1,657 identifiers against the base, footprints, access,
exclusions, tiers, masses, centres and rendered height. The maximum was
12 materials per assembled view. All 212 pairs (424 pictures) matched
the indexed palette and exact 4× enlargement, with the expected heading
and load rows. All named loads cleared the overhead screen against tagged
roof and house faces. The checks compare vertical clearance in rig space,
so a foreground stack can still obscure part of the house in projection.

No editor bake, moving crew, structural fit, ventilation or stability check
was run. Inspect the three source pin discrepancies below. The estimates
for support outlines, bearer fit, locker dimensions and fifth-tier limits
remain open for local review.

## Reproduce

Run in this directory with Node 24. Use the original main revision as the
argument after merge. The checks read the source files and the proof pixels.

```sh
node check.cjs d3e841dfecbe7aa6f2c3cabfc606a1858f83977d
node check-pictures.cjs
```

To re-author, run build.cjs, proof.cjs, plans.cjs and index.cjs in order. The heading
sheets use the south camera at 40 degrees, 32 pixels per metre and the fleet
palette. Larger hulls split across more sheets. Read the first heading from
the filename. Rows run empty, working, setting day where eligible, coming home and supply run.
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
| [boat.dory](boat.dory.json) · [plan](proof/dory-plan-1x.png) · [views](proof/dory-n-1x.png) | 4.5 | 1.5 | floor | 1.9125 | 6 HU, deck container, oarStow 2, tubs 1 |
| [boat.dory_outboard](boat.dory_outboard.json) · [plan](proof/dory_outboard-plan-1x.png) · [views](proof/dory_outboard-n-1x.png) | 4.5 | 1.5 | floor | 1.9125 | 6 HU, deck container, oarStow 2, tubs 1 |
| [boat.canoe](boat.canoe.json) · [plan](proof/canoe-plan-1x.png) · [views](proof/canoe-n-1x.png) | 4.9 | 0.9 | bottom | 0 | 2 HU |
| [boat.sea_kayak](boat.sea_kayak.json) · [plan](proof/sea_kayak-plan-1x.png) · [views](proof/sea_kayak-n-1x.png) | 5.2 | 0.55 | cockpit | 0 | 1 HU, hatches 3 |
| [boat.punt](boat.punt.json) · [plan](proof/punt-plan-1x.png) · [views](proof/punt-n-1x.png) | 5.2 | 1.58 | floor | 2.2975 | 14 HU, deck container, tubs 2 |
| [boat.punt_upgraded](boat.punt_upgraded.json) · [plan](proof/punt_upgraded-plan-1x.png) · [views](proof/punt_upgraded-n-1x.png) | 5.2 | 1.58 | floor | 2.2975 | 14 HU, deck container, tubs 2 |
| [boat.oyster_skiff](boat.oyster_skiff.json) · [plan](proof/oyster_skiff-plan-1x.png) · [views](proof/oyster_skiff-n-1x.png) | 5.5 | 2 | floor | 1.6 | 8 HU, crates 3 |
| [boat.yacht_tender](boat.yacht_tender.json) · [plan](proof/yacht_tender-plan-1x.png) · [views](proof/yacht_tender-n-1x.png) | 5.817 | 2.2 | cockpit | 0 | 6 HU |
| [boat.bowrider](boat.bowrider.json) · [plan](proof/bowrider-plan-1x.png) · [views](proof/bowrider-n-1x.png) | 5.98 | 2.29 | cockpit | 0.065 | 8 HU |
| [boat.zodiac_frc](boat.zodiac_frc.json) · [plan](proof/zodiac_frc-plan-1x.png) · [views](proof/zodiac_frc-n-1x.png) | 6.66 | 2.8 | cockpit | 3.725 | 6 HU |
| [boat.console_skiff](boat.console_skiff.json) · [plan](proof/console_skiff-plan-1x.png) · [views](proof/console_skiff-n-1x.png) | 7 | 2.3 | cockpit | 5.29 | 20 HU, tubs 3 |
| [boat.sport_skiff](boat.sport_skiff.json) · [plan](proof/sport_skiff-plan-1x.png) · [views](proof/sport_skiff-n-1x.png) | 7 | 2.3 | cockpit | 1.235 | 8 HU, tubs 3 |
| [boat.sport_skiff_twin](boat.sport_skiff_twin.json) · [plan](proof/sport_skiff_twin-plan-1x.png) · [views](proof/sport_skiff_twin-n-1x.png) | 7 | 2.3 | cockpit | 1.235 | 8 HU, tubs 3 |
| [boat.sport_skiff_mk2](boat.sport_skiff_mk2.json) · [plan](proof/sport_skiff_mk2-plan-1x.png) · [views](proof/sport_skiff_mk2-n-1x.png) | 7 | 2.54 | cockpit | 4.5625 | 10 HU, tubs 3 |
| [boat.zodiac_hurricane](boat.zodiac_hurricane.json) · [plan](proof/zodiac_hurricane-plan-1x.png) · [views](proof/zodiac_hurricane-n-1x.png) | 7.28 | 2.96 | cockpit | 4.6325 | 8 HU |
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
| [boat.cape_islander](boat.cape_islander.json) · [plan](proof/cape_islander-plan-1x.png) · [views](proof/cape_islander-n-1x.png) | 12.8 | 4.2 | cockpit_sole | 10.745 | 60 HU, pot reserves, tubs 5 |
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

## Loads by hull

Gross kg followed by (starboard, forward, above deck) metres. A dash means no fifth tier. Eye z is keel-relative. The last column reports the smallest visible change against empty for equal-height silhouettes at native scale, omitting labels. A hidden run matches empty from that heading. The full manifest still applies.

| Hull | Pots working / setting | Working | Setting day | Coming home | Supply run | Eye z / hidden | Sheet issue |
|---|---|---|---|---|---|---|---|
| jet_ski | 0 / — | 0 | — | 0 | 0 | 1.54 / none | Empty by design |
| sailing_dinghy | 0 / — | 0 | — | 0 | 0 | 1.284 / none | Empty by design |
| dory | 2 / — | 68.53 (-0.0112, 0.2394, 0.5494) | — | 74.53 (-0.0103, 0.344, 0.5129) | 74.53 (-0.0103, 0.1534, 0.4696) | 1.0856 / near deck | N supply run changes 667 px |
| dory_outboard | 2 / — | 68.53 (-0.0112, 0.2394, 0.5494) | — | 74.53 (-0.0103, 0.344, 0.5129) | 74.53 (-0.0103, 0.1534, 0.4696) | 1.0856 / near deck | N supply run changes 642 px |
| canoe | 0 / — | 0 | — | 0 | 0 | 1.03 / none | Empty by design |
| sea_kayak | 0 / — | 0 | — | 0 | 0 | 0.88 / none | Empty by design |
| punt | 2 / — | 68.53 (-0.0169, 0.6293, 0.5632) | — | 74.53 (-0.0155, 0.7347, 0.5267) | 74.53 (-0.0155, 0.5441, 0.4835) | 1.096 / near deck | N supply run changes 683 px |
| punt_upgraded | 2 / — | 68.53 (-0.0169, 0.6293, 0.5632) | — | 74.53 (-0.0155, 0.7347, 0.5267) | 74.53 (-0.0155, 0.5441, 0.4835) | 1.096 / near deck | N supply run changes 683 px |
| oyster_skiff | 1 / — | 36.53 (-0.2898, -0.2501, 0.2462) | — | 49.53 (-0.2846, -0.2133, 0.1985) | 29.53 (-0.2945, -0.2833, 0.1214) | 1.16 / near deck | NW supply run changes 17 px |
| yacht_tender | 0 / — | 0 | — | 0 | 0 | 1.83 / none | Empty by design |
| bowrider | 0 / — | 0 | — | 0 | 0 | 1.48 / none | Empty by design |
| zodiac_frc | 2 / — | 68.53 (-0.0168, -2.0607, 0.2503) | — | 74.53 (-0.0137, -1.901, 0.2121) | 128.53 (-0.1196, -1.8647, 0.1937) | 1.698 / aft quarters | S coming home changes 338 px |
| console_skiff | 1 / — | 36.53 (-0.0632, 0.3286, 0.2462) | — | 112.53 (-0.2166, -0.1057, 0.1622) | 112.53 (-0.3234, -0.7297, 0.1773) | 1.46 / near deck | N working changes 76 px |
| sport_skiff | 1 / — | 36.53 (-0.2306, -1.9956, 0.2462) | — | 49.53 (-0.2273, -1.9731, 0.1985) | 29.53 (-0.2336, -2.0158, 0.1214) | 1.65 / aft quarters | S coming home hidden |
| sport_skiff_twin | 1 / — | 36.53 (-0.2306, -1.9956, 0.2462) | — | 49.53 (-0.2273, -1.9731, 0.1985) | 29.53 (-0.2336, -2.0158, 0.1214) | 1.65 / aft quarters | S coming home hidden |
| sport_skiff_mk2 | 1 / — | 36.53 (-0.0632, 0.1587, 0.2462) | — | 57.53 (-0.1211, -0.0131, 0.1973) | 37.53 (-0.1856, -0.3595, 0.136) | 1.8 / near deck | S coming home changes 44 px |
| zodiac_hurricane | 3 / — | 100.53 (-0.1528, -2.4146, 0.2518) | — | 79.53 (-0.1612, -2.0644, 0.2025) | 99.53 (-0.3159, -2.3118, 0.2093) | 1.815 / aft quarters | W supply run changes 206 px |
| lease_scow | 0 / — | 34 (-0.6318, -0.7315, 0.1282) | — | 95 (-0.6958, 2.6018, 0.3821) | 36.53 (-0.6365, -0.4855, 0.1565) | 2.55 / none | W working changes 230 px |
| lobster_inshore_hardtop_fundy | 12 / 15 | 384 (-0.2503, -2.9907, 1.02) | 480 (-0.2503, -2.9907, 1.275) | 329 (-0.6124, -1.7181, 0.3597) | 240.53 (-0.6248, -1.8776, 0.3173) | 2.01 / aft quarters | S supply run changes 668 px |
| lobster_inshore_hardtop_newfoundland | 16 / — | 512 (-0.3382, -3.078, 1.02) | — | 358 (-0.4324, -2.3919, 0.3419) | 308.53 (-0.5495, -1.9102, 0.3177) | 2.01 / aft quarters | S supply run changes 373 px |
| lobster_inshore_hardtop_northumberland | 12 / 15 | 384 (-0.5367, -2.6137, 1.02) | 480 (-0.5367, -2.6137, 1.275) | 239 (-0.5898, -3.1976, 0.3445) | 147.53 (-0.8822, -2.33, 0.3298) | 2.01 / aft quarters | S supply run changes 61 px |
| lobster_inshore_open_fundy | 12 / 15 | 384 (-0.2503, -2.9907, 1.02) | 480 (-0.2503, -2.9907, 1.275) | 329 (-0.6124, -1.7181, 0.3597) | 240.53 (-0.6248, -1.8776, 0.3173) | 2.01 / aft quarters | S supply run changes 943 px |
| lobster_inshore_open_newfoundland | 16 / — | 512 (-0.3382, -3.078, 1.02) | — | 358 (-0.4324, -2.3919, 0.3419) | 308.53 (-0.5495, -1.9102, 0.3177) | 2.01 / aft quarters | S supply run changes 908 px |
| lobster_inshore_open_northumberland | 12 / 15 | 384 (-0.5367, -2.6137, 1.02) | 480 (-0.5367, -2.6137, 1.275) | 239 (-0.5898, -3.1976, 0.3445) | 147.53 (-0.8822, -2.33, 0.3298) | 2.01 / aft quarters | S supply run changes 149 px |
| sloop_30 | 0 / — | 8 (-0.86, -3.304, 0.19) | — | 24 (-0.1667, -3.2957, 0.19) | 23.53 (-0.1528, -3.2955, 0.1996) | 2.7 / none | S working changes 8 px |
| express_cruiser | 0 / — | 34 (0.4376, -3.499, 0.1282) | — | 95 (-0.5547, -3.499, 0.3821) | 97.53 (0.5243, -3.499, 0.3861) | 3.23 / none | S working hidden |
| mussel_boat | 1 / — | 32 (1.428, -3.196, 0.2315) | — | 272 (1.3038, -2.3072, 0.3106) | 205.53 (1.2332, -1.9751, 0.2762) | 2.86 / aft quarters | N working changes 364 px |
| lobster_boat | 24 / — | 768 (0, -4.222, 1.02) | — | 387 (-0.2824, -3.9356, 0.3268) | 692.53 (0.357, -4.5223, 0.4374) | 2.07 / aft quarters | S coming home changes 1013 px |
| lobster_standard_hardtop_fundy | 24 / 30 | 768 (-0.5177, -2.4675, 1.02) | 960 (-0.5177, -2.4675, 1.275) | 538 (-0.5758, -3.0543, 0.3613) | 688.53 (-0.5048, -4.0568, 0.4427) | 2.07 / aft quarters | W coming home changes 1698 px |
| lobster_standard_hardtop_newfoundland | 24 / 30 | 768 (-0.8453, -3.9758, 1.02) | 960 (-0.8453, -3.9758, 1.275) | 538 (-0.5087, -3.4128, 0.3613) | 688.53 (-0.7877, -2.9053, 0.4427) | 2.07 / aft quarters | S supply run changes 684 px |
| lobster_standard_hardtop_northumberland | 20 / 25 | 640 (-0.814, -3.8164, 1.02) | 800 (-0.814, -3.8164, 1.275) | 387 (-0.6333, -3.5126, 0.3268) | 433.53 (-0.3184, -3.9289, 0.3598) | 2.07 / aft quarters | S supply run changes 1272 px |
| lobster_standard_open_fundy | 24 / 30 | 768 (-0.5177, -2.4675, 1.02) | 960 (-0.5177, -2.4675, 1.275) | 538 (-0.5758, -3.0543, 0.3613) | 688.53 (-0.5048, -4.0568, 0.4427) | 2.07 / aft quarters | W coming home changes 1698 px |
| lobster_standard_open_newfoundland | 24 / 30 | 768 (-0.8453, -3.9758, 1.02) | 960 (-0.8453, -3.9758, 1.275) | 538 (-0.5087, -3.4128, 0.3613) | 688.53 (-0.7877, -2.9053, 0.4427) | 2.07 / aft quarters | S supply run changes 1372 px |
| lobster_standard_open_northumberland | 20 / 25 | 640 (-0.814, -3.8164, 1.02) | 800 (-0.814, -3.8164, 1.275) | 387 (-0.6333, -3.5126, 0.3268) | 433.53 (-0.3184, -3.9289, 0.3598) | 2.07 / aft quarters | N supply run changes 1487 px |
| go_fast | 0 / — | 0 | — | 0 | 0 | 1.96 / none | Empty by design |
| cape_islander | 28 / 35 | 896 (-0.2414, -4.302, 1.02) | 1120 (-0.2414, -4.302, 1.275) | 567 (-0.1075, -4.0559, 0.35) | 785.53 (-0.4333, -4.3098, 0.4208) | 2.29 / aft quarters | W supply run changes 2108 px |
| lobster_carrier | 16 / — | 512 (0, -5.7365, 1.02) | — | 165 (-0.4438, -5.1917, 0.2992) | 301.53 (0.3915, -5.4909, 0.3811) | 3.33 / aft quarters | N coming home changes 924 px |
| coast_guard_lifeboat | 0 / — | 34 (-0.3788, -6.0039, 0.1282) | — | 132 (0.8845, -4.8452, 0.3173) | 155.53 (0.6512, -5.0694, 0.2943) | 4.61 / none | S working changes 119 px |
| lobster_offshore_hardtop_fundy | 48 / 60 | 1536 (-0.4672, -3.9445, 1.02) | 1920 (-0.4672, -3.9445, 1.275) | 866 (-0.4253, -3.7077, 0.3586) | 1172.53 (0.0866, -1.772, 0.3956) | 2.12 / aft quarters | S supply run changes 1713 px |
| lobster_offshore_hardtop_newfoundland | 56 / 70 | 1792 (-0.4919, -4.2507, 1.02) | 2240 (-0.4919, -4.2507, 1.275) | 985 (-0.4965, -3.7679, 0.3559) | 1022.53 (-0.6926, -2.3342, 0.3944) | 2.12 / aft quarters | S supply run changes 1618 px |
| lobster_offshore_hardtop_northumberland | 36 / 45 | 1152 (-0.5664, -4.163, 1.02) | 1440 (-0.5664, -4.163, 1.275) | 747 (-0.2402, -4.06, 0.3621) | 896.53 (-0.4289, -4.1277, 0.4166) | 2.12 / aft quarters | S supply run changes 1009 px |
| lobster_offshore_open_fundy | 48 / 60 | 1536 (-0.4672, -3.9445, 1.02) | 1920 (-0.4672, -3.9445, 1.275) | 866 (-0.4253, -3.7077, 0.3586) | 1172.53 (0.0866, -1.772, 0.3956) | 2.12 / aft quarters | S supply run changes 2328 px |
| lobster_offshore_open_newfoundland | 56 / 70 | 1792 (-0.4919, -4.2507, 1.02) | 2240 (-0.4919, -4.2507, 1.275) | 985 (-0.4965, -3.7679, 0.3559) | 1022.53 (-0.6926, -2.3342, 0.3944) | 2.12 / aft quarters | S supply run changes 2490 px |
| lobster_offshore_open_northumberland | 36 / 45 | 1152 (-0.5664, -4.163, 1.02) | 1440 (-0.5664, -4.163, 1.275) | 747 (-0.2402, -4.06, 0.3621) | 896.53 (-0.4289, -4.1277, 0.4166) | 2.12 / aft quarters | S supply run changes 1836 px |
| sport_fisher_convertible | 0 / — | 34 (-0.7259, -5.8547, 0.1282) | — | 182 (-0.2365, -6.4324, 0.2664) | 262.53 (-0.1851, -6.336, 0.3242) | 5.95 / none | SE working hidden |
| island_landing_craft | 128 / 160 | 4096 (0.1282, 2.6974, 1.02) | 5120 (0.1282, 2.6974, 1.275) | 2239 (0.1625, 2.6216, 0.3604) | 2410.53 (0.1238, 2.5893, 0.3578) | 4.68 / near deck | N coming home changes 5324 px |
| harbour_tug | 28 / — | 896 (0.1779, -6.2893, 1.02) | — | 567 (0.1679, -5.772, 0.35) | 964.53 (-0.2496, -6.745, 0.4097) | 7.54 / aft quarters | S coming home changes 1949 px |
| scallop_dragger | 8 / 10 | 256 (-0.1095, -4.6405, 1.02) | 320 (-0.1095, -4.6405, 1.275) | 239 (0.4209, -2.2601, 0.3445) | 215.53 (0.1192, -3.4194, 0.3264) | 6.69 / aft quarters | SW supply run changes 462 px |
| side_dragger | 32 / 40 | 1024 (0.4444, 0.4923, 1.02) | 1280 (0.4444, 0.4922, 1.275) | 567 (0.8188, 0.566, 0.35) | 846.53 (0.4121, 0.3948, 0.4282) | 6.64 / near deck | N coming home changes 1966 px |
| motor_yacht_84 | 0 / — | 8 (-1.58, -11.121, 0.19) | — | 24 (-1.22, -11.121, 0.19) | 23.53 (-1.2272, -11.121, 0.1996) | 4.7 / none | S working hidden |
| purse_seiner | 16 / — | 512 (-1.6378, -2.0048, 1.02) | — | 416 (-1.1124, -4.2008, 0.3137) | 366.53 (-0.9388, -4.5182, 0.2896) | 7.04 / aft quarters | NE supply run changes 1041 px |
| sloop_88 | 20 / — | 640 (0.369, -7.1442, 1.02) | — | 239 (0.0537, -7.1313, 0.3445) | 235.53 (0.79, -7.1447, 0.4283) | 4.1 / forward quarters | S supply run changes 728 px |
| sport_fisher_skybridge | 24 / — | 768 (0, -11.6323, 1.02) | — | 329 (0.2288, -11.9009, 0.3597) | 375.53 (0.4285, -11.9679, 0.3938) | 7.75 / aft quarters | S working hidden |
| expedition_yacht_120 | 60 / — | 1920 (0.8043, -13.6578, 1.02) | — | 985 (0.8205, -13.4702, 0.3559) | 1104.53 (1.785, -13.724, 0.4003) | 9.17 / aft quarters | S working hidden |
| stern_trawler | 80 / 100 | 2560 (-0.5414, -3.7054, 1.02) | 3200 (-0.5414, -3.7054, 1.275) | 1493 (-0.1481, -3.5978, 0.3608) | 1728.53 (-0.7401, -4.2198, 0.375) | 8.64 / aft quarters | S coming home changes 4015 px |
| stern_trawler_mk2 | 116 / 145 | 3712 (-0.4918, -6.4601, 1.02) | 4640 (-0.4918, -6.4601, 1.275) | 2178 (-0.2742, -6.0636, 0.3558) | 2299.53 (-0.2795, -5.8412, 0.3564) | 8.64 / aft quarters | N coming home changes 4147 px |
| banks_schooner | 16 / — | 512 (-0.4925, -14.2493, 1.02) | — | 329 (0.0259, -14.8987, 0.3597) | 663.53 (-0.486, -14.6672, 0.4504) | 7.5 / forward quarters | S coming home changes 1453 px |
| coastal_packet | 56 / — | 1792 (0.6652, -16.5199, 1.02) | — | 911 (0.0404, -16.6085, 0.3507) | 1172.53 (-0.6157, -16.8178, 0.3956) | 12.15 / near deck | N coming home changes 16 px |
| tanker | 248 / — | 7936 (0, -51.4403, 1.02) | — | 4329 (0.1094, -51.4636, 0.3621) | 4500.53 (0.2042, -51.2661, 0.3473) | 22.45 / aft quarters | S working hidden |
