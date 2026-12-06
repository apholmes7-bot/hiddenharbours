# Pallet loads kit: the 48 x 40 inch pallet, bare and loaded, for the pallet forks

The standard 48 x 40 inch wooden pallet main's data calls `pallet.gma`, bare and with three loads a pallet fork carries
(shrink-wrapped grocery cartons; 20 lb propane cylinders in a steel cage; stacked fish totes), each full and half loaded,
in eight facings, with real sizes, weights, the load's height above the deck and its centre of mass in data, and both fork
pockets of each end left open and clear. 32 px to the metre, scale 1, the true 3/4 view at 40 degrees at all eight facings,
flat stepped tones in patches of four pixels or more (no dots, no specks), no outline, binary alpha, pivot on the ground.
Day only: nothing here carries a light.

## Run it

```
node docs/art/rigs/pallet-loads-kit/bake.cjs                  # pictures, metas, sidecars, contract, set-piece rows, fixtures
node docs/art/rigs/pallet-loads-kit/checks/check-kit.cjs      # every look rule and every wiring fact; exit 0 = pass
node docs/art/rigs/pallet-loads-kit/review/contact-sheet.cjs  # review/contact-sheet.png
```

Node 18 or later, built-ins only. Two bakes give the same bytes. A new meta takes its GUID from its path (this kit's own
seed); a meta that exists keeps its GUID.

| File | What |
|---|---|
| `solid.js` | the solid renderer, copied from the carry and shellfish kit (#1724, not on main): the true 40 degree view at every facing, and a new upright cylinder shape |
| `pallets.js` | the pallet and its three loads |
| `lib/plan.cjs` | every picture and piece, for the bake, the checks and the sheet; the numbers of main's tractor forks |
| `gameplay/<piece>.gameplay.json` | per piece: the pallet, each state's load facts, anchors, footprints, and every picture's pivot and pocket mouths in pixels |
| `Assets/_Project/Art/Sprites/Wharf/Pallets/palletLoadsKit.contract.json` | every picture's size, pivot and metres |

## The pallet is main's

Every number comes from `pallet.gma` (`Data/Vehicles/Pallets/PalletGma.asset`) and `carrier.pallet_gma`. The checks read
both assets and fail if either moves.

| | |
|---|---|
| Depth (along the stringers, the way the forks go in) | 1.219 m |
| Width (the entry face) | 1.016 m |
| Pocket floor / roof / deck | 0.016 / 0.105 / 0.140 m |
| Entry | two-way: from the two 40 inch ends only (`FourWay` false) |
| Tare | 20 kg |
| Capacity | 1000 kg and 1486 litres of goods |

The pallet is drawn as a GMA stringer pallet:
- three 38 mm stringers, so each end has two pockets 451 mm wide and 89 mm high;
- five bottom boards;
- a seven-board top deck, with the gaps drawn as one-pixel lines.

The stringers' side notches are not drawn: main records the pallet as two-way and has no notch data.

Main's own wharf pallet (`Wharf/Decor/pallet.png`, `wharfDecorRig.js`) is a stack of 1.10 x 0.85 m decor pallets with no
fork pockets, so it was not used as the base.

## The pockets

Every load stands on the deck inside the pallet's footprint, and nothing hangs below the deck. Each end's two pockets
therefore show as two dark openings in every facing that sees an end. The exceptions are the two side-on facings (rig dir 2
and 6), where the ends are edge-on.

- Under the deck the wood takes one tone darker than the ramp's darkest step (`#2e251c`), so the openings read. This is
  the inside's own tone, not a shadow.
- A stringer's side in the first 5 cm of the mouth keeps its wood tone. This keeps the middle stringer at least a pixel
  wide between the two openings, even at a diagonal.

The check proves three things for every facing:
- each seen mouth is mostly pocket tone;
- nothing but the pallet lies in a mouth;
- the middle stringer shows between the two mouths.

The sidecar gives each mouth's middle in each picture's pixels, with whether it is seen.

## Facings

Rig dir d turns the pallet d x 45 degrees counterclockwise from north (`SetPieceDef.ToWorld`). The pallet's +y (its
heading, along the stringers) points to the facing's name: N, NW, W and so on.

A `Pallet` at `HeadingDegrees` h shows rig dir `round(h / 45) mod 8`. The diagonals are the true 40 degree view, as main's
vehicle rigs and its wharf pallet draw them, so a load on a machine's forks lines up with the machine.

## The loads

Gross = pallet tare + goods (+ anything that is not a good). The goods are rows of main's island goods table, in its units,
so a `Pallet` loaded with these lines weighs what is drawn. Lift = what main's only forks (`implement.tractor_forks`, 600 kg
at a 0.5 m load centre) make of it, with the pallet pushed fully on (load centre 0.61 m): 490 kg at pick-up, 394 kg at full
lift (2.2 m).

| Piece (id) | State | Load | Size on the deck (m) | Above the deck | Goods | Gross | Centre of mass (m) | Lift |
|---|---|---|---|---|---|---|---|---|
| Pallet (`prop.pallet_gma_bare`) | bare | nothing | | 0 | | 20 kg | (0, 0, 0.07) | to 2.2 m |
| Groceries (`prop.pallet_gma_groceries`) | full | 36 cartons 0.30 x 0.40 x 0.22, four layers of nine | 0.90 x 1.20 x 0.88 | 0.88 m | 428 `islandgood.groceries` | 448 kg | (0, 0, 0.557) | to 1.02 m |
| | half | 18 cartons, two layers | 0.90 x 1.20 x 0.44 | 0.44 m | 214 | 234 kg | (0, 0, 0.335) | to 2.2 m |
| Propane (`prop.pallet_gma_propane`) | full | 20 cylinders of 20 lb (0.305 x 0.46 m, 17.05 kg full), two tiers of ten, in a 35 kg cage | 1.016 x 1.219 x 0.92 (the cage) | 0.92 m | 181.4 `islandgood.propane` | 396 kg | (0, -0.023, 0.539) | to 2.15 m |
| | half | 10 cylinders, one tier, same cage | the same | 0.92 m | 90.7 | 226 kg | (0, -0.020, 0.349) | to 2.2 m |
| Fish totes (`prop.pallet_gma_fish_totes`) | full | 12 fish totes 0.80 x 0.50 x 0.20 (25 kg full), six high, two to a layer | 0.80 x 1.00 x 1.20 | 1.20 m | 300 `islandgood.bait` | 320 kg | (0, 0, 0.698) | to 2.2 m |
| | half | 6 totes, three high | 0.80 x 1.00 x 0.60 | 0.60 m | 150 | 170 kg | (0, 0, 0.397) | to 2.2 m |

- **Groceries.** Kraft and white printed cartons.
  - Each carton is 26.4 litres, which is 11.9 kg at main's grocery figures (1 kg and 2.22 litres a unit, packaging
    included).
  - The sides are under stretch film: the carton tones are mixed toward the film's milky grey-blue, and mixed further in
    a band round the base and the top, where the film is wound twice. The top is bare. No shine is painted.
  - The full pallet is what the shipped forks can lift (448 of 490 kg). A taller grocery pallet would need a forklift.
- **Propane.** The island's delivery size is the 20 lb cylinder (`islandgood.propane`: "20 lb cylinder, about 17 kg
  full").
  - Each tier holds ten cylinders, in rows of 3, 2, 3, 2 nested into each other. The upper tier stands on the lower
    tier's collars.
  - Each top reads as a white disc round a darker valve guard. The guard (the collar) is one flat tone, top and side, and
    the shoulder takes the top's tone, so the top is two patches, not rings of specks.
  - The cage is 50 mm square tube: posts at the corners and the middle of each long side, four rails round.
  - **The cage's 35 kg is not a good and is not in the pallet's tare.** `Pallet.GrossMassKg` will read 361 / 191 kg for
    396 / 226 kg drawn. The sidecar records both figures (`forkCodeGrossKg`).
- **Fish totes.** The stack-nest fish tote is the carry kit's fish tray (#1724), redrawn here: 0.80 x 0.50 x 0.20 m,
  3.5 kg empty, 25 kg full.
  - The totes are stacked full on their rims. Totes (layer 1, first) and (layer 3, second) are orange; the rest are
    blue.
  - The top layer is open: herring on ice. The goods are bait (`islandgood.bait`), the only fish in main's goods table.
  - Each tote's top holds three rows of two herring laid along the tote. Each fish is one flat silver shape,
    0.32 x 0.09 m, on one flat ice tone, with no back-and-belly split and no tail.
  - #1724's clam tote is a different object (a bushel clam tote), so it is not used here.

## Set-piece rows

Each piece has one `SetPieceDef` row:
- `Wharf/Pallets/<Stem>[_<Full|Half>]_<facing>.png`;
- layer raised, walk solid, on the ground, the footprint as its collider;
- variants by state (the bare pallet has one state).

The anchors are in piece metres, in every state:
- `pocketFrontL`, `pocketFrontR`, `pocketBackL`, `pocketBackR` (the middle of each pocket's mouth; front = the +y end,
  L = -x);
- `deckTop`;
- `loadTop`;
- `centreOfMass`.

Each state's `GameplayJson` carries:
- the pallet id;
- the goods lines (good id and units, ready for a `Pallet`'s goods list);
- the load's size and height above the deck;
- tare, gross and the gross the fork code will read;
- the centre of mass;
- the liftability.

Ids are `prop.pallet_gma_*`: the set-piece prefix, then the pallet kind as main names it in `carrier.pallet_gma`, then
the goods.

## Wiring owed (not done here)

- A picture field or table for a `Pallet`: today `Pallet` and `PalletDef` draw nothing. These rows give the frames, and
  the pivot is the pallet's own position.
- A way to count the propane cage's weight: a pallet kind with a cage tare, or a cage good.
- A goods row for landed catch, if fish totes are to carry catch to the buyer rather than bait to the wharf.
- Placing pallets on the wharves and at the store doors.

## No specks

Every patch of one colour is at least four pixels (8-connected, so a diagonal one-pixel line counts as one long patch).
The renderer ends with a pass that gives any smaller patch the colour it shares the most edge with (`solid.js`
`unspeck`), and the check fails on any patch under four pixels in any picture. No detail is excepted.

Before this rule the loads had 1144 such patches (2594 pixels, 3.0% of all pixels): the herring and their ice, the
cylinders' shoulder and collar rings, and short seam ends. Now there are none.

## Look doubts

- At 32 px/m the pallet's end is three or four pixels high, so the pockets are two pixels high. They read, but they are
  small.
- Herring are about ten pixels long and two or three wide, so the open top totes read as rows of silver fish on ice
  rather than as detailed fish.
- The true 40 degree diagonals make lines that step one and two pixels (as main's vehicles do), not the even 2:1 steps of
  the container kits.
