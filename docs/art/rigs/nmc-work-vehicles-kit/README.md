# Nine Mile Creek work vehicles (reference)

Reference pictures and numbers for four more bodies and a pallet. They are **not game sprites**: no sprite, `SetPieceDef` row,
identity fixture or meta goes under `Assets/`. They are for whoever builds these machines in the game.

- a 1990s family minivan (a sliding side door on the right, a rear liftgate)
- a 1990s boxy four-door sport utility
- a compact utility tractor with a front loader carrying pallet forks
- a counterbalance warehouse forklift
- a standard 48 x 40 in (1219 x 1016 mm) stringer pallet, with its fork pockets

This is the same form as the parked-vehicle reference in the street and shore pieces kit
(`docs/art/rigs/nmc-street-and-shore-pieces-kit/`: `reference/vehicles/` and `vehicles.data.json`). The folder layout, the picture
names and the data's field names are the same, so the two vehicle lists can be joined into one when both land. The tractor and forklift
add fields of their own (below). The pallet is a separate `pallet` object.

## Run

```
node docs/art/rigs/nmc-work-vehicles-kit/bake.cjs                    # writes the pictures, vehicles.data.json, sources.json
node docs/art/rigs/nmc-work-vehicles-kit/checks/check-kit.cjs        # 19 checks; exits 1 on any FAIL
node docs/art/rigs/nmc-work-vehicles-kit/review/contact-sheet.cjs    # review/contact-sheet.png
```

Node 18+, built-ins only. The bake is byte for byte: the same scripts always write the same files. The first check re-bakes in memory
and compares every committed file.

## Files

| File | What |
|------|------|
| `parts.js` | the colour ramps (the `ss...` ramps copied unchanged from the street and shore kit, the `wv...` ramps new here), two shape helpers |
| `vehicles.js` | the minivan and sport utility, on the street and shore kit's body builder (copied here) with one more back, a liftgate |
| `work.js` | the tractor, the forklift and the pallet, with every number in two tables (`WORK`, `PALLET`) |
| `bake.cjs` | renders every picture and writes the data |
| `lib/host.cjs` | loads the four shared rig files unmodified, then this kit |
| `lib/look.cjs` | the flat-tone clean-up pass (copied from the street and shore kit, with steps 6 and 7 added) |
| `reference/vehicles/` | 32 pictures: 4 bodies x 2 paints x 4 facings |
| `reference/pallet/` | 8 pictures: 2 woods x 4 facings |
| `vehicles.data.json` | every body's numbers and the pallet's |
| `sources.json` | sha256 of the scripts, the shared files and every picture |
| `review/contact-sheet.png` | all 40 pictures at 1 px = 1 px on green and grey |

Pictures are named `<name>_<facing>.png`: 32 px to the metre, the shared 40 degree camera, 14:00. The facing (`n`, `e`, `s` or `w`)
is the compass point the nose points to: for the tractor and forklift the forks, for the pallet a 40 in end. `pivotPx` in the data is
the ground centre.

## The bodies

| Body | Length x width x height (m) | Wheelbase | Wheels (diameter) | Paints | Parked |
|------|-----------------------------|-----------|-------------------|--------|--------|
| minivan | 4.75 x 1.92 x 1.72 | 2.88 | 0.66 | maroon, teal | proposed: the empty lot stall between `vehicle.nmc_lot_car_s4` and `_s6` (-252.87, 259.25), Dir 4 |
| sport_utility | 4.60 x 1.78 x 1.78 (roof 1.72) | 2.72 | 0.74 | green, white | `vehicle.nmc_lot_car_s8` (-244.62, 259.25), Dir 4: its row already parks "a small SUV" |
| tractor | 4.42 x 1.61 x 2.35 | 1.80 | front 0.66, rear 1.05 | orange, red | proposed: the building supply yard (-279.5, 92.0), Dir 2, forks toward the pavers on pallets |
| forklift | 3.40 x 1.07 x 2.10 | 1.37 | front 0.534, rear 0.406 | yellow, red | `prop.nmc_yard_forklift` (-269.6, 106.5), Dir 4: the yard forklift row on main |

The check reads each parked spot that is on main back from its key scene, with the same At, Z and Dir. Lengths for the tractor and
forklift run from the fork tips to the rearmost part.

## Tractor and forklift: the extra fields

Points are `{ forwardM, rightM, upM }` from the pivot, which is the ground centre half way between the axles. Forward is toward the
forks.

| | Tractor | Forklift |
|-|---------|----------|
| front axle | 0.90 forward, wheel radius 0.33, steers, drives | 0.685 forward, wheel radius 0.267, drives, does not steer |
| rear axle | 0.90 back, wheel radius 0.525, drives, does not steer | 0.685 back, wheel radius 0.203, steers, does not drive |
| mast | loader arms on side towers (the forks ride an arc) | two-stage mast, 2.00 m lowered, 4.45 m extended |
| fork travel (blade top at the heel) | 0.045 to 2.40 m (2.355) | 0.045 to 3.30 m (3.255) |
| fork heel point | 1.80 forward, 0.045 up | 1.21 forward, 0.045 up |
| blade | 1.07 long (42 in), 0.10 wide, 0.045 thick, centres 0.60 | 1.07 long (42 in), 0.10 wide, 0.045 thick, centres 0.58 |
| seat (cushion meets backrest) | 0.88 back, 1.12 up | 0.34 back, 1.08 up |
| capacity | 550 kg at 0.5 m | 2,500 kg at 0.5 m |

The heel is where the blade's top meets the front face of the shank, on the centreline between the two forks, with the forks down.
`tipM` gives the blade tips. The data also gives each axle's tyre width and track.

## The pallet

A 48 x 40 in (1219 x 1016 mm) stringer pallet, 127 mm high, about 20 kg, rated 1,000 kg. This is the same pallet as main's
`carrier.pallet_gma`.

- **Stringers:** three, 38 x 89 mm, along the 48 in length, at -0.489, 0 and 0.489 m across.
- **Deck boards:** 19 mm thick, running across the 40 in width. Seven on top: the end boards are 140 mm, the five inner boards
  89 mm. Five on the bottom: the two end boards, and three in the middle placed so a fork through a notch passes between them.
- **Fork pockets, ends:** full openings from the two 40 in ends. Two pockets, each 451 x 89 mm, with their bottom at 19 mm and
  their centres 245 mm either side of the middle.
- **Fork pockets, sides:** through notches from the two 48 in sides, cut up from the foot of all three stringers. Two notches,
  each 229 mm long and 38 mm deep, with their centres 292 mm either side of the middle. They take forks only: a pallet jack's
  wheels cannot pass.

In the pictures, the 40 in ends face n and s, and the 48 in sides face e and w.

## Look

- Flat stepped tones: no dither, no keyline, no dark outline.
- One pixel size and one three-quarter view: each body shows its top and its near side.
- Real sizes at 32 px to the metre, with the pivot on the ground. Nothing is lit, so there is no night picture.
- In the side views the body hides the top of every wheel. The tractor has a fender valance over the top third of each rear tyre
  and small front mudguards. Every check passes; the tyre that shows the most shows 76% of its height.

`lib/look.cjs` adds two steps to the street and shore kit's pass. Step 6 closes any one-pixel crack and widens any one-pixel limb by a
pixel. Step 7 merges a speck of one material's tones into the tone around it.

At 32 px to the metre the pallet's deck boards and gaps (89 and 82 mm) come out under two pixels in the end views (n, s). The
two-pixel rule closes the one-pixel gaps there, so those views show two of the six gaps. The side views (e, w) show all seven top
boards. The pallet's end pockets come out the same tone as the end faces, and the side notches show as a dent one pixel high along
the foot. Every pocket number is in the data.

## Answers taken

- **Form:** the street and shore kit's parked-vehicle reference. LFS PNGs outside the game's art, no Def rows, one data file.
- **Location:** a new kit folder with the same layout and field names, so it can be joined to the street and shore kit's data
  later.
- **Views:** n, e, s, w, as there.
- **Era:** the minivan and sport utility read as 1990s. The tractor and forklift read as 1990s to 2000s. The fleet is mostly
  1980s to 2000s.
- **Real sizes:** a compact utility tractor of about 35 hp, with a loader carrying pallet forks. A 2,500 kg counterbalance
  forklift. Both have 1.07 m (42 in) forks.
- **Pallet:** kept as reference, with no new Def row. If the game wants it as a placeable prop, a Def row should tie to the existing
  `carrier.pallet_gma` and the wharf decor `pallet.png`, not add a second pallet.
- **Parked spots:** these reuse rows already on main where one parks this kind of machine. The minivan and tractor have spots
  proposed here (`proposed: true`, row `null`).
