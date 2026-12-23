# Road cargo · source contract 1

## Changes

- 2026-12-12 · Restored the bucket's append-only repository id in the load
  catalogue and every slot. **Bucket** is its display name. The trailer
  references already use the correct id. No schema field names changed.
- 2026-12-12 · Recorded the owner's balance, transfer, mixed booking and
  passenger rules below. Labelled proposed limits in each sidecar's `basis`.
- 2026-12-12 · Initial shared schema, version 1.

Read `<id>.json` alongside the vehicle gameplay file. These additions never replace its
`CARGO`, `BODY`, `THRESHOLD` or `INTERACT`. Use the exact body pick even if a default
looks right. All coordinates are in the **unladen rig at rest**, metres, +x curb, +y
nose, +z up, origin on the road. Apply the host's body transform once, including
suspension. A point is an object of three numbers `{x,y,z}`. Headings are clockwise
degrees from +y. Facing strings run N NE E SE S SW W NW. Dimensions include handles,
stiles and other geometry. A count is always integral.

## Fields

All fields are required unless marked optional. Empty lists mean none. New ids are
stable strings of the form `type.snake_case`. References retain their source ids.

* Root `schema` is the string `fleet-cargo/1`. `id` refers to the VehicleDef or, for
  a trailer with no such Def, the VehicleMeshDef. `rig` and `sidecar` are paths relative
  to rigs/, `pick` is the case-sensitive body string, `derivedFromRigSha256` is the
  lowercase SHA-256 of the rig bytes. `cargo` is the following object.
* `payloadKg` is the total permitted extra stowed mass, including dunnage, pallet
  tare, containers and loose goods. `basis` is a source or proposal string. `bays`
  is an array of bay objects. `axles` is an array of support groups. Each has a
  `kind` (front, rear, pin or bogie) and `y`, a list of axle or coupling stations.
  With group means F and R, mass m at y adds m(y−R)/(F−R) kg at the front or pin
  and the rest at the rear. Split equally within a group. Preserve negative deltas
  for overhang. Use the floor centroid for loose goods. This is a static estimate,
  with no individual axle ratings or dynamic transfer implied.
* Each bay has `id`, `floorType` (flat, box, pickup, boot or rack), `cover` (open,
  covered, enclosed or refrigerated), `poly` (CCW list of [x,y] pairs, including
  recesses around wheel tubs), `z` (deck above road) and `clearHeight` (above
  deck, a working cap in the open). `tieDowns` is an array of points. `loose`
  holds `litres` and `kg` numeric limits for undrawn goods. Loose space uses the
  same floor, available only while all drawn slots in that bay are empty.
* `palletSlots` and `containerSlots` are arrays of slots, ordered first in to
  last in. Unload in reverse. Each has `id`, `anchor` (point on deck under load
  centre), `heading`, `access` (interact id), `side` (rear, front, left or
  right), `width`, `depth` (reserved rectangle along local x,y **before** rotation),
  `accepts` (list of load ids), `stack` (maximum units of one type, also bounded
  by that load's own stack limit), `excludes` (symmetric list of conflicting slot
  ids, including every pallet/container intersection) and `draw` (deck or inside).
  A stack grows by the load's height on +z. Slot counts describe alternatives.
  Refuse a booking above any limit, even when space remains.
* `interact` is an array of storage points. Each has `id`, `action` (storage),
  `label`, `prompt` (strings), `area` (road), `at` (threshold point), `reach`
  (outside walker point on the ground), `side`, `kind` (tailgate, rear_doors,
  side_door, curtain_side, liftgate, roll_up, ramp, lid or open), `width` and
  `height` (clear entry), `visible_facings` (array of headings at which to offer
  hand loading), `state` (array of moving part keys to open), `clearAt` (normalised
  travel required), and `fork` (null or the approach below). Reach is for handoff
  at the opening. Deep bays need handling **inside** the body.
* A fork approach names `slot` (first stow position served), `from` (ground point
  below the incoming tip midpoint), `to` (tip midpoint at transfer, z is tine
  **top**), `visible_facings` (as above for forks) and `transfer` (direct or
  relay). Follow the line in plan at to.z. Tips are ±0.30 across this line. Relay
  means set down at the threshold then move inward with a pallet jack or equivalent.
  This prevents treating 1.07 m forks as reaching through a long box.
* `cutaway` is null for deck loads. Otherwise `ghost` and `gate` map the key
  `loading` to lists of level or level:role strings and `shows.loading` names the
  revealed level. Draw deck loads depth-tested with the host. Inside loads are
  hidden closed, depth-tested through an open door and revealed by lifting the
  specified shell in loading view. A closed box never shows through its roof.
  A closed curtain body uses `enclosed` with `inside` slots and a cutaway.
* `loads.json` maps load ids to `width`, `depth`, `height`, `kg` (gross example
  or maximum including contents), `stack` and `source` (reference string).
  Use the actual goods mass for a transaction. A pallet always uses pallet.gma.
  Bare, half and full are looks, independent of whether the booking is legal.

## Example and handoff

On the Modern 350, put one full fish-tote pallet on the first pallet anchor at
z 0.96, heading 0. Its 1.016 m width leaves 112 mm per side in the 1.24 m throat.
Offer the rear reach in N, NE and NW, lower the gate and bring the tine tops to
1.04 m. Reserve all slots in its excludes list until it comes out. A 20 kg pallet
with 300 kg of bait adds 320 kg, regardless of the picture selected by fill.

The walk contract supplies `poly`, `z`, `interact`, `at`, `reach`, `area`,
`action: storage` and the cutaway maps. See the bowrider ski locker and hull layout
§§4.8, 6.3 and 6.6. Road reaches use the road itself as their area. Older vehicle
`INTERACT` uses `reach_point`. Boat pot reserves and placement rules are separate
PotStowage assets. There is no general boat pallet-slot array to copy.

VehicleSidecarFacts needs a companion reader for this entire root, including
pick and hash checks. Join by id, import limits, floor geometry, exclusions, access
and draw data on the vehicle or trailer definition. The load presenter needs
mesh/pose selection, depth and cutaway roles. Fork handling needs a raised support
and transfer operation. The kit itself contains no runtime changes.

### Nine Mile Creek proof in save v33

The loan flatbed uses the [Banks deck pick](../road-fleet-kit-2/pickup/deck.gameplay.json).
Its VehicleDef carries one rear relay position. The blade tips meet the load at
(0, −2.42, 1.245) and a successful transfer stows it at (0, −1.4795, 1.165).
The relay moves instantly. The hand crate and the pallet exclude each other.

At the truck park, take the compact tractor behind the groceries. Hold R to lift
fully. Drive straight up to the empty, unoccupied flatbed and stop with the
tractor centre about 5.12 m behind the truck centre. Lower with F. Leave the
tractor, drive the flatbed away and park it. To retrieve the pallet, align the
empty tractor at the same rear point and raise with R. The existing world pose
and goods survive a save along with the bed assignment (ADR 0070).

Run PlayMode `RoadPalletPlayTests` with `HH_PALLET_PROOF` set to an absolute
output directory to capture eight portrait crops. The before view hides the
tractor and pallet. The test drives the approach, offsets the tractor to verify
refusal, restores the approach pose, sets down, drives and turns, then opens
the disk save in a fresh scene. It positions the tractor for the final pickup.
Each capture waits at least three frames. The load uses eight sprite directions
so a shallow turn can rotate the deck before the load changes facing.

## Shared dimensions

PalletGma and carrier.pallet_gma give 1.219 long (+y), 1.016 wide, 0.140 tall,
20 kg bare, up to 1000 kg and 1486 L of goods. Two-way entry at y ±0.6095.
The reference drawing uses 38 mm stringers. Pocket centres x ±0.2445, clear
width 0.451, z 0.016–0.105. Fork centres x ±0.30, width 0.10, length 1.07,
thickness 0.04. Lift to the pocket roof to carry. Tine tops travel 0.08–3.08
on the forklift and 0.06–1.26 on the tractor according to the implements.
Convert clockwise slot heading to the opposite sign for Pallet.HeadingDegrees.

The main branch has the review sheet and sprites. The dimensions below come
from the matching pallet drawing in draft #1734 at 6f05499b, with the deck
included. The wrapped fallback shares the grocery frames. Masses are examples.

| Look | Half m / kg | Full m / kg |
|---|---|---|
| Grocery and wrapped | 0.58 / 234 | 1.02 / 448 |
| Propane including cage | 1.06 / 226 | 1.06 / 396 |
| Bait totes | 0.74 / 170 | 1.34 / 320 |

Use existing ids as footprint references. `accepts` uses `pallet.gma` and
`palletload.*` for pallet looks, `container.lobster_crate` (0.90 × 0.60),
`container.fish_tray` (0.80 × 0.50), `container.clam_tote` (0.56 × 0.38)
for the carried set. The latter three use carry-shellfish-kit and the matching
grips. The boat Defs have no shared footprint enum. GoodsModelResearch gives
Outside (mm) for the 65 and 70 L totes (750 × 400 / 500), low pan (650 × 450),
bucket (320 × 320) and tubs 460 and 660 (1230 × 1030). Fuel uses fuelstore ids,
trap.lobster uses the pot mesh. Keep extra clearance for projecting parts.
Look keys describe drawings, never new container classes.

Use the id in the [bucket definition](../../../../Assets/_Project/Data/GoodsModelResearch/HandPailResearch.asset)
directly. The proposed limits are 20 kg gross and 8 kg by hand.

Retain TOW.hitch, TOW.fifth_wheel.coupling_point and KINGPIN on the host.
Aero and classic plates are [0,−2.4,1.18] and [0,−2.3,1.18]. Pin y is 3.365
or 7.175. Bed z is 0.95 dually, 0.96 Modern 350, 1.02 Modern 2500, 1.04
Modern 3500. High-top 0.55, cabover 0.92, conventional 1.10, flatbeds 1.18,
reefers 1.30. Match the floor at the dock, independent of coupling height.
Reuse host paint and wheels. Limit composites to 14 used materials, export the
full shading and geometry contract, discard texture callbacks and verify each
rigid part over all its vertices. Reserve `extra` (optional object under cargo)
for pending extensions only. A new rig may embed just the cargo object using
its own root metadata. Use the same field names and units.

## Fleet index

Read the [load plate at 1×](proof/loads-1x.png) or [at 4×](proof/loads-4x.png)
alongside [the metric catalogue](loads.json). The links below open the additive
sidecar and its two proof sheets. Each count fills the floor with one alternative.
Crates are 45 kg lobster crates, two high where allowed. Zero permanent capacity
leaves implements and articulated trailers free to carry their own loads.

| Sidecar | Contact z, m | Payload, kg | GMA | Crates | Loose L | Sheets |
|---|---:|---:|---:|---:|---:|---|
| [vehicle.dually_3500](vehicle.dually_3500.json) | 0.95 | 1500 | 1 | 4 | 1250 | [1×](proof/vehicle.dually_3500-1x.png) · [4×](proof/vehicle.dually_3500-4x.png) |
| [vehicle.modern_350](vehicle.modern_350.json) | 0.96 | 1400 | 1 | 6 | 1400 | [1×](proof/vehicle.modern_350-1x.png) · [4×](proof/vehicle.modern_350-4x.png) |
| [vehicle.modern_2500](vehicle.modern_2500.json) | 1.02 | 1000 | 1 | 6 | 1700 | [1×](proof/vehicle.modern_2500-1x.png) · [4×](proof/vehicle.modern_2500-4x.png) |
| [vehicle.modern_3500](vehicle.modern_3500.json) | 1.04 | 1800 | 1 | 4 | 1350 | [1×](proof/vehicle.modern_3500-1x.png) · [4×](proof/vehicle.modern_3500-4x.png) |
| [vehicle.cabover_box](vehicle.cabover_box.json) | 0.92 | 3400 | 3 | 28 | 9000 | [1×](proof/vehicle.cabover_box-1x.png) · [4×](proof/vehicle.cabover_box-4x.png) |
| [vehicle.conv_box](vehicle.conv_box.json) | 1.1 | 8200 | 8 | 36 | 16800 | [1×](proof/vehicle.conv_box-1x.png) · [4×](proof/vehicle.conv_box-4x.png) |
| [vehicle.hightop_van](vehicle.hightop_van.json) | 0.55 | 1500 | 2 | 10 | 3600 | [1×](proof/vehicle.hightop_van-1x.png) · [4×](proof/vehicle.hightop_van-4x.png) |
| [vehicle.aero_semi](vehicle.aero_semi.json) | — | 0 | 0 | 0 | 0 | [1×](proof/vehicle.aero_semi-1x.png) · [4×](proof/vehicle.aero_semi-4x.png) |
| [vehicle.classic_semi](vehicle.classic_semi.json) | — | 0 | 0 | 0 | 0 | [1×](proof/vehicle.classic_semi-1x.png) · [4×](proof/vehicle.classic_semi-4x.png) |
| [vehicle.family_van](vehicle.family_van.json) | 0.36 | 75 | 0 | 0 | 95 | [1×](proof/vehicle.family_van-1x.png) · [4×](proof/vehicle.family_van-4x.png) |
| [vehicle.sedan_4door](vehicle.sedan_4door.json) | 0.46 | 110 | 0 | 0 | 180 | [1×](proof/vehicle.sedan_4door-1x.png) · [4×](proof/vehicle.sedan_4door-4x.png) |
| [vehicle.suv_4door](vehicle.suv_4door.json) | 0.52 | 200 | 0 | 2 | 310 | [1×](proof/vehicle.suv_4door-1x.png) · [4×](proof/vehicle.suv_4door-4x.png) |
| [vehicle.compact_tractor](vehicle.compact_tractor.json) | — | 0 | 0 | 0 | 0 | [1×](proof/vehicle.compact_tractor-1x.png) · [4×](proof/vehicle.compact_tractor-4x.png) |
| [vehicle.forklift](vehicle.forklift.json) | — | 0 | 0 | 0 | 0 | [1×](proof/vehicle.forklift-1x.png) · [4×](proof/vehicle.forklift-4x.png) |
| [vehicle.otter_8x8](vehicle.otter_8x8.json) | 1.324 | 25 | 0 | 0 | 0 | [1×](proof/vehicle.otter_8x8-1x.png) · [4×](proof/vehicle.otter_8x8-4x.png) |
| [vehicle.enduro_250](vehicle.enduro_250.json) | — | 0 | 0 | 0 | 0 | [1×](proof/vehicle.enduro_250-1x.png) · [4×](proof/vehicle.enduro_250-4x.png) |
| [vehicle.trike_200](vehicle.trike_200.json) | 0.714 | 10 | 0 | 0 | 0 | [1×](proof/vehicle.trike_200-1x.png) · [4×](proof/vehicle.trike_200-4x.png) |
| [vehicle.utility_quad](vehicle.utility_quad.json) | 0.814 / 0.834 | 135 | 0 | 0 | 0 | [1×](proof/vehicle.utility_quad-1x.png) · [4×](proof/vehicle.utility_quad-4x.png) |
| [vehiclemesh.trailer_flatbed_28](vehiclemesh.trailer_flatbed_28.json) | 1.195 | 11000 | 12 | 52 | 12000 | [1×](proof/vehiclemesh.trailer_flatbed_28-1x.png) · [4×](proof/vehiclemesh.trailer_flatbed_28-4x.png) |
| [vehiclemesh.trailer_flatbed_53](vehiclemesh.trailer_flatbed_53.json) | 1.195 | 23000 | 26 | 102 | 25000 | [1×](proof/vehiclemesh.trailer_flatbed_53-1x.png) · [4×](proof/vehiclemesh.trailer_flatbed_53-4x.png) |
| [vehiclemesh.trailer_reefer_28](vehiclemesh.trailer_reefer_28.json) | 1.3 | 10000 | 12 | 50 | 26000 | [1×](proof/vehiclemesh.trailer_reefer_28-1x.png) · [4×](proof/vehiclemesh.trailer_reefer_28-4x.png) |
| [vehiclemesh.trailer_reefer_53](vehiclemesh.trailer_reefer_53.json) | 1.3 | 21500 | 25 | 102 | 49000 | [1×](proof/vehiclemesh.trailer_reefer_53-1x.png) · [4×](proof/vehiclemesh.trailer_reefer_53-4x.png) |

The two open trailers have a 1.18 m deck datum with 15 mm raised woodwork,
hence 1.195 m contact. The front 115 mm are reserved for the headboard.
Keep clear of the air line at the nose. The long flatbed moves the front
right pallet outboard. The narrower long reefer loses that position. The
cabover's 2.00 m box takes a single file of pallets. Its 1.90 m opening
is narrower still. The high-top's 1.24 m wheel-well passage governs both rows.

Use the body floor, deck or bay polygon, clipped at the wheel tubs. For racks
use the top of the bars and avoid the seat and grips. The passenger bodies
have no freight floor polygon. The family van retains the last seat row, leaving
240 mm behind it. Only the narrow can footprints fit. The SUV keeps the central
1.20 m between arches. Their sills require a hand lift. The sedan has a proposed
liner at 0.46 m over the pan, with 0.88 m of depth under the lid and shelf.
All three are too short for a pallet in either orientation. A footprint records
physical fit only. Apply handling, contents, restraint and passenger restrictions
separately before offering storage.

## Owner decisions for balance review

- Use the proposed payloads for balance review. Require sign-off on real ratings
  before release. Each `basis` distinguishes proposed values from carrier data.
- Deep loading uses a supported relay and an internal mover. Never place a load
  at a deep anchor in a single fork reach.
- Mix pallets and containers in non-conflicting positions. Check both directions
  of each exclusion on every change. Loose goods require an empty bay and
  reserve that whole bay until removed.
- Retain four sedan positions. Check the current gross mass on every change.
  Passenger fuel remains restricted pending a ruling. Keep the can footprints
  available for empty cans only. The family van plate shows four empty 20 L
  cans weighing 2.2 kg each, 8.8 kg in total.

Payload and loose limits are proposed except where the basis cites a carrier.
Keep the quad's front and rear limits at 45 and 90 kg respectively. The two
carrier records allow 50 L each. For now the bare racks take strapped items
only, with zero allowance for undrawn loose goods. The loose kg
allowance is capped at the lesser of payload and 0.65 kg/L rounded down. Open
height caps, rack limits without carriers, restraint anchors without sockets,
walker offsets missing from the original and proposed loads remain provisional.
Four full clam totes in the sedan weigh **116 kg against 110 kg**. Refuse that
combination. The full plate uses three and a 5 kg coil. A rated GMA could weigh
1020 kg gross, which exceeds even some one-pallet bookings. The cage examples
are 225.516 and 396.032 kg including 35 kg of cage hardware. Account for the
hardware once when reconciling with the current goods-only calculation.

The fork path ends at withdrawal height, 80 mm above the receiving surface.
Carry at 105 mm above it plus clearance. A supported bridge at the tail and
an internal mover are required for every relay. Keep the heel outside the bumper
or lowered gate. The transfer from that support to the first anchor is a
separate move. Match load centre, gross mass, lift and insertion to the actual
implement. At 0.50 m centre the base ratings are 1500 and 600 kg, reducing to
80% at full lift. The tractor cannot set a pallet on the raised flatbed or
reefer. Its drawn tine top runs 0.10–1.30 m, 40 mm above its implement values.

## Moving parts

Read travel as 0 closed to 1 fully open. For an X hinge the pair below is
(y,z). For Z it is (x,y). Rotations follow the right-hand rule in the rig.

| Body | Path in metres and degrees |
|---|---|
| Dually, 350, 2500, 3500 | X (−3.03,1.00), (−3.16,0.97), (−2.98,1.03), (−3.285,1.055), all +92° |
| High-top | Z (±0.98,−2.92) ±96°. Curb slider travels +0.085 x over the first sixth, −1.16 y from 0.10 to 1 |
| Reefers | Z (±1.19,−L/2+0.02) ±255°, L from the body pick |
| SUV | Z (0.74,−2.06) +90°, spare included |
| Family van | X (−2.16,1.66) −80° |
| Sedan | X (−1.58,0.92) −78°, replacing the static lid face on the composite |
| Cabover and conventional shutters | 12 and 15 individual slats at 0.16 pitch. Rise at y −3.03 and −5.03, turn on a 0.10 radius, then run forward at z 2.88 and 3.52 |
| Both box lifts | Follow the original stow and dock points through 0.45, unfold the second plate through 0.70 and lower to ground by 1. Two telescoping rams have four rigid sections each, with sockets 0.50 forward of the short original pivots |

The box composite omits the original changing shutter and lift faces before
adding these parts. Use separate transforms for each slat, plate and ram stage.
No existing host in this roster needs a curtain or a ramp. The proof cutaway
classifies upper shell faces by position on a copy. Assign explicit shell and
hold groups at import. The open-door view keeps the real occlusion.

## Reproduce and reuse

Run from this directory with Node 24 and the LFS pictures available. No packages
are needed. The first two commands inspect the files as supplied.

```sh
node check.cjs
node check-proof.cjs
node proof.cjs hightop_van loads
```

Run `node proof.cjs` without arguments to redraw all plates. Use `node layout.cjs`
only to re-author the JSON after reviewing a source change. `check.cjs` compares
the files with their source hashes, deterministic layouts and the actual host
faces. It also checks vehicle, carrier and load references against the identity
ledger, additions and current assets. The four `load.fleet_*` drawings, bays,
access points and slots have local definitions in this kit. The check reports
each example's support reactions, maximum used materials, moving vertex count
and worst rigid residual in metres. It prints overloads
for homogeneous fills and a separate maximum-gross pallet scenario. Evaluate
actual mixed bookings at transaction time.

`bookingKg(doc, plan, loose)` in `booking.cjs` checks a complete candidate
manifest for this source review. Each plan entry carries `slot`, `key`, unit
count `n` and actual `grossKg` across all its tiers. Mark an empty can with
`empty: true` and use its tare. A loose entry gives `bayId`, `litres` and
`kg`. Mark fuel in either kind with `containsFuel: true`. The check rejects
blocked slots, excessive stacks, mixed loose and drawn freight in one bay,
passenger fuel and gross weight over payload. It does not change the game.

```js
const {hosts, prepare, mesh, art, manifest, aboard} = require('./compose.cjs')
const van = prepare(hosts.find(([name]) => name === 'hightop_van'))
const first = van.doc.cargo.bays[0].palletSlots[0]
const single = art.place(mesh('palletload.fish_totes'), first.anchor, first.heading)
const open = van.body(true, false).concat(single)
const cutaway = van.body(true, true).concat(aboard(manifest(van.doc)))
```

`mesh(key, half)` supplies original pot, wire and can geometry and carry dimensions
through `source.cjs`. Keep donor globals available for those looks. `FleetCargoIso`
and `CargoDoors` expose the geometry and shading symbols. Load the former first.
The host adapter evaluates private builders in memory, preserves the wheel faces
and binds the existing body colours to the shared stepped palette. The 14-key
table covers the entire assembly. No new livery or painted lettering is used.

On plans the nose points right. Amber crosses mark walkers and teal lines mark
tines. Numbers follow the pallet or small-container sequence. Tub, pot and
board alternatives are in the JSON. Half fills round up by position, using a
half look for a lone pallet and one unit for a lone stack. An opaque single
can keeps its silhouette. The tractors with fifth wheels show a coupled 28 ft
flatbed. The lifting machines show a temporary bait load. The enduro has no rack.
