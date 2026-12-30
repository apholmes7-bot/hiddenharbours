# Cargo fleet 1

Eight working ships: the coastal packet and the gas tanker redrawn, six new ones, their rooms, moving parts and walks, and the cargo they carry. Art only. **No game test has been run on any of this**; every check here is plain Node.

Sizes in metres. Frame: +x starboard, +y bow, +z up, origin amidships at the keel bottom. 32 pixels a metre. `node checks/pages.mjs --write` writes this page.

| Ship | Size | Resting / game draught | Crew | Tonnes | Page |
|---|---|---|---|---|---|
| Coastal packet | 60 x 10.4 | 1.90 / 5.0 | 10 | 620 | [coastal_packet](#coastal-packet) |
| Gas tanker | 110 x 17.4 | 2.47 / 6.5 | 14 | 2,050 | [tanker](#gas-tanker) |
| Cargo ship | 108 x 16.4 | 2.40 / 6.3 | 14 | 2,200 | [cargo_ship](#cargo-ship) |
| Oil products ship | 92 x 14.4 | 2.24 / 5.9 | 13 | 1,800 | [oil_products_ship](#oil-products-ship) |
| Island coaster | 36 x 7.6 | 1.10 / 2.9 | 5 | 115 | [island_coaster](#island-coaster) |
| Container coaster | 90 x 14.2 | 2.13 / 5.6 | 11 | 1,900 | [container_coaster](#container-coaster) |
| Refrigerated ship | 74 x 11.8 | 1.86 / 4.9 | 11 | 200 | [reefer_ship](#refrigerated-ship) |
| Fuel coaster | 42 x 8.2 | 1.22 / 3.2 | 5 | 260 | [fuel_coaster](#fuel-coaster) |

## What is in the folder

- `hull-rigs/`: one rig a ship. Each stands alone with one global. They are built from `src/`; edit there, then `node checks/build.mjs`.
- `gameplay/`: the walk of each ship, written by `checks/hull-walk.mjs`, never by hand.
- `cargo/`: `shipCargoIsoRig.js` (the loose pieces) and `loadings.json` (a half and a full load for each ship).
- `proofs/`: the sheets. `checks/`: the tools.

## Checks

`sh checks/all.sh <ship>` does everything for one ship. `node checks/ship-checks.mjs --today` shows the same checks failing on the ships in the game now, and `--break` shows each one catching a fault made on purpose. `checks/hull-walk.mjs` and `checks/hull-layout-check.mjs` are copies of the new-hulls kit's tools; only the boat list and folders of the first were changed.

**How to read the numbers.** The resting waterline is where the sea is drawn on her. The game draught is the depth she needs to float, set by the fleet's usual ratio. The loaded waterline is worked out from the drawn hull with her rated cargo aboard. Tonnes are what the drawn holds and tanks can carry; they are a proposal, not the game's hold units.

## Coastal packet

![Coastal packet](proofs/coastal_packet-headings.png)

Low blue hull with a lime line, white rail cap, seven mint covers, blue crane, foremast with a derrick.

| | |
|---|---|
| Length x beam | 60 x 10.4 m |
| Resting waterline | 1.90 m over the keel |
| Game draught | 5.0 m (ratio 2.63) |
| Loaded waterline, as drawn | 3.03 m, 1.13 m deeper than drawn |
| Deck heights | main deck 5.00, boat deck 7.62, bridge wheelhouse 10.03 |
| Air draught | 17.10 m over the resting water |
| Berth length | 66 m (her length and a tenth) |
| Water depth at the berth | 6.0 m (game draught and 1 m) |
| Holds | 2, 811 m³, rated 620 t |
| Example loads | half 143 t, full 195 t |
| Crew | 10, a bunk each |
| Paint | Gulf Blue, Moss Green, Coal Black, Ice White, Slate and Ochre, Gulf Blue, tired |

**Loading.** The seven covers run forward and tip on edge. The crane at the house front reaches the after two thirds of the hold and the derrick the rest. Lift crane and derrick off their rests before the covers move.

**Still reads wrong.** With the house cut away, the open stair tower still stands up behind the rooms. The beam of 10.4 m now counts the rubbing strake.

## Gas tanker

![Gas tanker](proofs/tanker-headings.png)

Signal orange, two grey tank covers under a long catwalk, white house aft with a raked bridge front, navy funnel, yellow gear. Her sides carry a white flame over a wave; the letters are gone at the owner’s wish.

| | |
|---|---|
| Length x beam | 110 x 17.4 m |
| Resting waterline | 2.47 m over the keel |
| Game draught | 6.5 m (ratio 2.63) |
| Loaded waterline, as drawn | 3.68 m, 1.21 m deeper than drawn |
| Deck heights | main deck 8.60, poop 11.60, catwalk 13.87, boat deck 17.12, deck door port doorway 8.60, deck door star doorway 8.60, bridge wheelhouse 19.73 |
| Air draught | 27.11 m over the resting water |
| Berth length | 122 m (her length and a tenth) |
| Water depth at the berth | 7.5 m (game draught and 1 m) |
| Tanks | 2, 5,812 m³, rated 2,050 t |
| Example loads | half 1,025 t, full 2,009 t |
| Crew | 14, a bunk each |
| Paint | Signal Orange, Gulf Blue, Coal Black, Moss Green, Slate and Ochre, Signal Orange, tired |

**Loading.** Four pipes each side at the manifold, one hose crane to starboard. The tank covers do not open.

**Still reads wrong.** Her manifold keeps its published height, 8.43 m over the resting water. The port study’s loading arms want 5.3 to 6.0 m, so the port is to get one taller arm for her. She is over the weight aim.

## Cargo ship

![Cargo ship](proofs/cargo_ship-headings.png)

New. House amidships, two pairs of masts, eight derricks, four holds.

| | |
|---|---|
| Length x beam | 108 x 16.4 m |
| Resting waterline | 2.40 m over the keel |
| Game draught | 6.3 m (ratio 2.63) |
| Loaded waterline, as drawn | 3.80 m, 1.40 m deeper than drawn |
| Deck heights | main deck 7.20, poop 9.40, boat deck 12.72, boat deck fwd 12.72, bridge wheelhouse 15.33 |
| Air draught | 23.58 m over the resting water |
| Berth length | 119 m (her length and a tenth) |
| Water depth at the berth | 7.3 m (game draught and 1 m) |
| Holds | 4, 1,938 m³, rated 2,200 t |
| Example loads | half 211 t, full 543 t |
| Crew | 14, a bunk each |
| Paint | Coal Black, Gulf Blue, Moss Green, Signal Orange, Slate and Ochre, Coal Black, tired |

**Loading.** Each hatch has two derricks. Its covers run to one end and tip on edge. Swing the derricks clear first.

**Still reads wrong.** She is the heaviest over the weight aim. At half size her derrick wires thin to a dotted line.

## Oil products ship

![Oil products ship](proofs/oil_products_ship-headings.png)

New. Harbour red, open pipe deck, catwalk from poop to forecastle, ten tank hatches, two small hose cranes.

| | |
|---|---|
| Length x beam | 92 x 14.4 m |
| Resting waterline | 2.24 m over the keel |
| Game draught | 5.9 m (ratio 2.63) |
| Loaded waterline, as drawn | 3.78 m, 1.54 m deeper than drawn |
| Deck heights | main deck 6.20, poop 8.90, boat deck 11.62, deck door port doorway 6.20, deck door star doorway 6.20, bridge wheelhouse 14.23 |
| Air draught | 21.64 m over the resting water |
| Berth length | 102 m (her length and a tenth) |
| Water depth at the berth | 6.9 m (game draught and 1 m) |
| Tanks | 5, 2,424 m³, rated 1,800 t |
| Example loads | half 900 t, full 1,764 t |
| Crew | 13, a bunk each |
| Paint | Harbour Red, Signal Orange, Moss Green, Coal Black, Ice White, Harbour Red, tired |

**Loading.** A manifold amidships on both sides, with a hose crane each side.

**Still reads wrong.** Her outline is the closest in the fleet to the container coaster’s (they differ by 15.6 %, and 15 % is the limit). She is a little over the weight aim.

## Island coaster

![Island coaster](proofs/island_coaster-headings.png)

New. Small green ship, one hold, one derrick, house aft.

| | |
|---|---|
| Length x beam | 36 x 7.6 m |
| Resting waterline | 1.10 m over the keel |
| Game draught | 2.9 m (ratio 2.64) |
| Loaded waterline, as drawn | 1.61 m, 0.51 m deeper than drawn |
| Deck heights | main deck 3.05, bridge deck 5.67, bridge wheelhouse 5.68 |
| Air draught | 12.10 m over the resting water |
| Berth length | 40 m (her length and a tenth) |
| Water depth at the berth | 3.9 m (game draught and 1 m) |
| Holds | 1, 122 m³, rated 115 t |
| Example loads | half 15 t, full 35 t |
| Crew | 5, a bunk each |
| Paint | Moss Green, Gulf Blue, Ice White, Coal Black, Mustard Yellow, Moss Green, tired |

**Loading.** One derrick on the foremast serves the whole hold. Covers run to one end and tip on edge.

**Still reads wrong.** Her hold floor is high for so small a ship, because the sea would show through a deeper one.

## Container coaster

![Container coaster](proofs/container_coaster-headings.png)

New. Teal, tall tower house aft, two deck cranes, four hatches, boxes four across.

| | |
|---|---|
| Length x beam | 90 x 14.2 m |
| Resting waterline | 2.13 m over the keel |
| Game draught | 5.6 m (ratio 2.63) |
| Loaded waterline, as drawn | 3.80 m, 1.67 m deeper than drawn |
| Deck heights | main deck 6.00, boat deck 8.72, bridge wheelhouse 16.48 |
| Air draught | 23.55 m over the resting water |
| Berth length | 100 m (her length and a tenth) |
| Water depth at the berth | 6.6 m (game draught and 1 m) |
| Holds | 4, 2,146 m³, rated 1,900 t |
| Example loads | half 312 t, full 1,180 t |
| Crew | 11, a bunk each |
| Paint | Lake Teal, Gulf Blue, Signal Orange, Ice White, Slate and Ochre, Ice White, tired |

**Loading.** Two cranes on the port side pass over three tiers of boxes and reach 15.5 m past the starboard rail.

**Still reads wrong.** Without boxes aboard she looks bare; show her loaded. Her weight stands exactly at the aim, so nothing can be added.

## Refrigerated ship

![Refrigerated ship](proofs/reefer_ship-headings.png)

New. White with a green boot top, three small deep hatches, fan houses, a cold store you can walk into.

| | |
|---|---|
| Length x beam | 74 x 11.8 m |
| Resting waterline | 1.86 m over the keel |
| Game draught | 4.9 m (ratio 2.63) |
| Loaded waterline, as drawn | 2.15 m, 0.29 m deeper than drawn |
| Deck heights | main deck 5.60, boat deck 8.32, bridge wheelhouse 10.93 |
| Air draught | 18.27 m over the resting water |
| Berth length | 82 m (her length and a tenth) |
| Water depth at the berth | 5.9 m (game draught and 1 m) |
| Holds | 3, 383 m³, rated 200 t |
| Example loads | half 22 t, full 86 t |
| Crew | 11, a bunk each |
| Paint | Ice White, Moss Green, Gulf Blue, Slate and Ochre, Plum and Cream, Plum and Cream, tired |

**Loading.** A derrick to each hatch. Covers run to one end and tip on edge.

**Still reads wrong.** The fans are still: they are drawn as parts but no turning was asked for.

## Fuel coaster

![Fuel coaster](proofs/fuel_coaster-headings.png)

New. Violet, raised trunk deck, hose reel, one boom.

| | |
|---|---|
| Length x beam | 42 x 8.2 m |
| Resting waterline | 1.22 m over the keel |
| Game draught | 3.2 m (ratio 2.62) |
| Loaded waterline, as drawn | 2.11 m, 0.89 m deeper than drawn |
| Deck heights | main deck 2.95, trunk top 3.85, bridge deck 5.62, bridge wheelhouse 5.63 |
| Air draught | 11.51 m over the resting water |
| Berth length | 47 m (her length and a tenth) |
| Water depth at the berth | 4.2 m (game draught and 1 m) |
| Tanks | 4, 328 m³, rated 260 t |
| Example loads | half 130 t, full 255 t |
| Crew | 5, a bunk each |
| Paint | Storm Violet, Signal Orange, Slate and Ochre, Coal Black, Ice White, Signal Orange, tired |

**Loading.** A manifold both sides on the trunk, a hose reel and a boom to lift the hose.

**Still reads wrong.** With a full cargo her side deck is only 0.85 m above the water. That is right for such a ship, but it will look low beside the others.

## The cargo

`ShipCargoIso.build(key, options)` returns faces; `place(faces, {x, y, z}, heading)` turns and sets them. Pallet loads for the refrigerated ship come from `fleet-cargo-kit` and are not copied here.

| Piece | Size (across, along, high) | Weight |
|---|---|---|
| a shipping box, 6.06 m, closed (`freight.box_6m`) | 2.44 x 6.06 x 2.58 | 13,000 kg |
| a shipping box, 12.19 m, closed (`freight.box_12m`) | 2.44 x 12.19 x 2.58 | 21,000 kg |
| the 6.06 m box with its doors open, some crates inside (`freight.box_6m_open`) | 2.44 x 6.76 x 2.58 | 4,000 kg |
| a refrigerated box: white, its cooler in the blind end (`freight.box_6m_cold`) | 2.44 x 6.06 x 2.58 | 15,000 kg |
| a tank in a box-sized frame (`freight.tank_6m`) | 2.44 x 6.06 x 2.58 | 18,000 kg |
| a heap of salt or grain in a hold: give w, l, fill (salt | grain) and level 1, 2 or 3 (`freight.heap`) | 6 x 10.00 x 2.4 | by volume |
| twenty-five sacks on a board in a rope sling (`freight.sling_sacks`) | 1.2 x 1.50 x 1.22 | 1,250 kg |
| sawn timber in two wire slings (`freight.sling_timber`) | 1.2 x 4.80 x 1 | 2,700 kg |
| a bundle of steel pipe, strapped, on bearers (`freight.pipes`) | 1.3 x 6.00 x 1.05 | 3,200 kg |
| a machine wrapped in sheet and rope on a timber cradle (`freight.machine`) | 2.2 x 3.40 x 2.3 | 7,500 kg |
| a deck stack of timber under chains with their tighteners (`freight.timber_deck`) | 2.4 x 4.80 x 2 | 11,000 kg |
| a heap of lashing chain with its tightener (`freight.chain`) | 0.7 x 0.70 x 0.34 | 60 kg |
| a rack of lashing bars (`freight.lash_bars`) | 0.6 x 2.60 x 0.3 | 90 kg |

"Full" in the examples means her cargo places are well used, not that she is down to her rating: light cargo fills a hold before it is heavy.
