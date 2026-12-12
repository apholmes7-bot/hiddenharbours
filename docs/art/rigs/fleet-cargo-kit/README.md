# Road cargo · source contract 1

## Changes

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
and transfer operation. Storage and pallet saves need vehicle, bay, slot and tier
ownership before a load can follow a vehicle across saves. Today's pallet rows
restore on the ground. No runtime changes are included.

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
pail (320 × 320) and tubs 460 and 660 (1230 × 1030). Fuel uses fuelstore ids,
trap.lobster uses the pot mesh. Keep extra clearance for projecting parts.
Look keys describe drawings, never new container classes.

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
