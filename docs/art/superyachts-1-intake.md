# Superyachts 1 intake

For the game side. The art is in `docs/art/rigs/superyachts-1/`; what the yachts are for is in `docs/design/superyachts.md`. **Nothing here has been run in the game**: no editor, no graphics card and no C# were at hand. The rows below are proposals. `checks/pages.mjs` in the kit writes this file.

## Rows for the fleet table (`HullMeshFleet`)

| Key | Rig file | Global | Mesh id | Hull id |
|---|---|---|---|---|
| `superyacht58` | `superyacht58IsoRig.js` | `Superyacht58Iso` | `hullmesh.superyacht_58_iso` | `boat.superyacht_58` |
| `superyacht78` | `superyacht78IsoRig.js` | `Superyacht78Iso` | `hullmesh.superyacht_78_iso` | `boat.superyacht_78` |
| `superyacht104` | `superyacht104IsoRig.js` | `Superyacht104Iso` | `hullmesh.superyacht_104_iso` | `boat.superyacht_104` |
| `tenderTwin` | `tenderTwinIsoRig.js` | `TenderTwinIso` | `hullmesh.tender_twin_70_iso` | `boat.tender_twin_70` |
| `tenderLaunch` | `tenderLaunchIsoRig.js` | `TenderLaunchIso` | `hullmesh.tender_launch_88_iso` | `boat.tender_launch_88` |
| `tenderLanding` | `tenderLandingIsoRig.js` | `TenderLandingIso` | `hullmesh.tender_landing_11_iso` | `boat.tender_landing_11` |
| `tenderSaloon` | `tenderSaloonIsoRig.js` | `TenderSaloonIso` | `hullmesh.tender_saloon_96_iso` | `boat.tender_saloon_96` |
| `sailDinghy` | `sailDinghyIsoRig.js` | `SailDinghyIso` | `hullmesh.sail_dinghy_42_iso` | `boat.sail_dinghy_42` |

The helicopters are rigs of the same layout, but they are not boats; they need a table of their own.

## Numbers

|  | Length | Beam | Draws | Height over the sea | Berth length | Water at a berth | Preview cell | Pivot in it |
|---|---|---|---|---|---|---|---|---|
| Superyacht, 58 m | 58 | 10.2 | 3 | 17.37 | 64 | 4 | 2000 x 1480 | 1000, 880 |
| Superyacht, 78 m | 78 | 13 | 3.8 | 22.75 | 86 | 4.8 | 2720 x 1960 | 1360, 1130 |
| Great yacht, 104 m | 104 | 15.2 | 4.4 | 29.3 | 115 | 5.4 | 3456 x 2520 | 1728, 1440 |
| Twin-hulled fast boat, 7.0 m | 7 | 2.7 | 0.42 | 2.38 | - | - | 312 x 272 | 156, 156 |
| Covered launch, 8.9 m | 8.8 | 2.76 | 0.5 | 2.49 | - | - | 400 x 360 | 200, 206 |
| Landing launch, 11 m | 11 | 3.2 | 0.55 | 2.66 | - | - | 520 x 480 | 260, 268 |
| Saloon launch, 9.6 m | 9.6 | 2.8 | 0.5 | 1.59 | - | - | 384 x 352 | 192, 208 |
| Sailing dinghy, 4.2 m | 4.2 | 1.6 | 0.18 | 4.49 | - | - | 232 x 272 | 116, 190 |
| Helicopter, pilot and two, 7.0 m | 7 | 1.8 | - | 2.5 over the ground | - | - | 352 x 288 | 176, 180 |
| Helicopter, pilot and four, 9.5 m | 9.5 | 2.15 | - | 2.84 over the ground | - | - | 440 x 380 | 220, 222 |
| Helicopter, two engines, pilot and six, 11 m | 11 | 2.45 | - | 3.35 over the ground | - | - | 488 x 392 | 244, 250 |

Berth length is her length and a tenth; water at a berth is what she draws and one metre, at the lowest tide. The pivot is the same point for all: amidships at the bottom of the keel, (0, 0, 0) in the rig, and for a helicopter the ground under her mast. The preview cell is only the frame of a picture: do not bake sheets of these ships.

## Memory

|  | Triangles outside | Rooms | Mesh, about |
|---|---|---|---|
| Superyacht, 58 m | 11,286 | 15,465 | 2.47 MB |
| Superyacht, 78 m | 18,645 | 30,003 | 4.47 MB |
| Great yacht, 104 m | 24,110 | 30,738 | 5.07 MB |
| Twin-hulled fast boat, 7.0 m | 2,093 | - | 0.2 MB |
| Covered launch, 8.9 m | 2,755 | - | 0.25 MB |
| Landing launch, 11 m | 4,530 | - | 0.42 MB |
| Saloon launch, 9.6 m | 5,063 | - | 0.47 MB |
| Sailing dinghy, 4.2 m | 2,365 | - | 0.22 MB |
| Helicopter, pilot and two, 7.0 m | 1,518 | - | 0.14 MB |
| Helicopter, pilot and four, 9.5 m | 6,193 | - | 0.58 MB |
| Helicopter, two engines, pilot and six, 11 m | 9,058 | - | 0.84 MB |

Worked out, not measured: 44 bytes a corner and 4 an index. The colourways share one mesh; each adds only its row of paints.

## Superyacht, 58 m

- **Paints:** `storm-white`, `graphite-amber`, `ice-navy`, `sand-ink`, `moss-bone`.
- **Lowest floor:** guest cabins 1 to 4, each with its own washroom; tender garage, dive and board store, changing room, beach passage, sauna, beach washroom, engine room, passage, laundry, cold store, gym, games room, boarding lobby, guest passage, crew mess, crew passage, crew cabin 1, crew cabin 2, crew washroom, bosun’s store.
- **Main deck:** saloon, washroom, passage, stair hall, dining room, galley, owner’s dressing room, owner’s bathroom, owner’s cabin.
- **Upper deck:** library, upper hall, captain’s cabin, captain’s washroom, wheelhouse.
- **Sun deck:** stair head, sun deck washroom, bar store, look-out.
- **Walking:** 111 areas; 8 of them stairs or slopes. Start at (4.2, -8.6, 6).
  - the swim platform: 3 areas, stairs `stern_port`, `stern_star`
  - the lowest floor: 59 areas, stairs `in_below_main`
  - the main deck: 26 areas, stairs `out_main_upper`, `pool_steps`, `in_main_upper`
  - the upper deck: 15 areas, stairs `out_upper_sun`, `in_upper_sun`
  - the sun deck: 8 areas
- **Points of use:** 140: 1 helm, 10 open close, 8 sleep, 16 store, 90 use, 5 tend, 1 cook, 2 swim, 5 board, 2 launch.
- **Outside doors:** Beach door (0.84 m wide), Saloon doors (2.4 m wide), Side door, port (0.9 m wide), Dining room door (0.9 m wide), Library doors (2.2 m wide), Wing door, port (0.9 m wide), Wing door, starboard (0.9 m wide), Stair head door (0.9 m wide).
- **Beds:** 15 sleeping places, each with its own id: 2 guest1, 2 guest2, 2 guest3, 2 guest4, 2 crew1, 2 crew2, 2 owner, 1 captain.
- **Seats:** 94, each with an id, a height and the way it looks.
- **Wheel:** (0, 1.52, 9.49), the seat at (0, 1.1, 9.21).
- **Lines and fenders:** bow_port (-2.35, 19.6, 6.3), spring_port (-4.36, -17.2, 6.3), spring_port_2 (-4.2, 4.6, 6.3), bow_star (2.35, 19.6, 6.3), spring_star (4.36, -17.2, 6.3), spring_star_2 (4.2, 4.6, 6.3), quarter_port (-4.42, -23.55, 6.3), quarter_star (4.42, -23.55, 6.3); 14 places for a hung fender.
- **Lamps:** 9 deck lamps, 8 pad edge lamps, 4 step lamps, 2 pad floods, 2 pool lamps, 12 sea lamps, 1 port light, 1 starboard light, 1 mast light, 1 anchor light, 1 stern light, 8 room lamps, 1 fire bowl. The ones that need a pool of light carry `pool: true`; the others only shine.
- **Water:** pool, hot tub; each a layer of its own in `waterFaces()`.
- **Smoke:** (-2.28, -10.3, 16.7), (2.28, -10.3, 16.7).
- **Twin-hulled fast boat, 7.0 m (`tender_twin_70`):** rests at (0, -20.45, 3.63), comes out to (0, -33, 2.58) through the door `tenderDoor`, floats 2.58 m over the yacht’s keel line. Stowed she is 7 x 2.7 m and 1.55 high; the opening is 3.6 x 2.12 m; to spare 0.45 and 0.45 m at her sides, 0.34 m over her, and she slides on rails.
- **Pad:** middle (0, 14.3, 6), radius 3.2, free circle: nothing as high as the blades within 5.8 m.
- **Parts that move:** `boardingSide`, `gates`, `radar`, `tenderDoor`, `covers`, `sideStairs`, `gangways`.

## Superyacht, 78 m

- **Paints:** `midnight-pearl`, `spruce-cream`, `oxblood-ivory`, `fog-copper`, `white-seaglass`.
- **Lowest floor:** guest cabins 1 to 4, each with its own dressing and washroom; beach club, sauna, spa lobby, showers, tender garage, passage, engine room, sea room, lower lobby, gym, guest passage, crew mess, crew passage, laundry, crew passage forward, crew cabin 1, crew cabin 2, crew cabin 3, crew cabin 4, crew washroom, bosun’s store.
- **Main deck:** saloon, library, lobby, boarding hall, dining room, galley, cold store and crew stair, owner’s bathroom, owner’s dressing room, owner’s cabin, owner’s study, rod and sail locker.
- **Upper deck:** sky lounge, upper lobby, games room, pantry, washroom, passage, observation lounge.
- **Bridge deck:** cinema lounge, bridge lobby, captain’s cabin, ship’s office, passage, wheelhouse.
- **Sun deck:** stair head, sun deck washroom, bar store.
- **Walking:** 153 areas; 11 of them stairs or slopes. Start at (5.5, -13, 6.8).
  - the swim platform: 3 areas, stairs `stern_port`, `stern_star`
  - the lowest floor: 73 areas, stairs `in_below_main`, `in_crew`
  - the main deck: 32 areas, stairs `out_main_upper`, `pool_steps`, `in_main_upper`
  - the upper deck: 21 areas, stairs `out_upper_bridge`, `in_upper_bridge`
  - the bridge deck: 17 areas, stairs `out_bridge_sun`, `in_bridge_sun`
  - the sun deck: 7 areas
- **Points of use:** 195: 1 helm, 18 open close, 10 sleep, 118 use, 32 store, 5 tend, 1 cook, 2 swim, 7 board, 1 launch.
- **Outside doors:** Beach club doors (2.6 m wide), Saloon doors (2.7 m wide), Sky lounge doors (2.7 m wide), Cinema doors (2.4 m wide), Stair head door (1 m wide), Side door, port (0.9 m wide), Upper lobby door, port (1 m wide), Wing door, port (0.95 m wide), Side door, starboard (0.9 m wide), Upper lobby door, starboard (1 m wide), Wing door, starboard (0.95 m wide), Observation lounge door (1 m wide).
- **Beds:** 19 sleeping places, each with its own id: 2 guest1, 2 guest2, 2 guest3, 2 guest4, 2 crew1, 2 crew2, 2 crew3, 2 crew4, 2 owner, 1 captain.
- **Seats:** 194, each with an id, a height and the way it looks.
- **Wheel:** (0, 9.32, 13.39), the seat at (0, 8.9, 13.11).
- **Lines and fenders:** bow_port (-2.5, 33, 10), bow_port_2 (-5.55, 21, 10), bow_star (2.5, 33, 10), bow_star_2 (5.55, 21, 10), quarter_port (-5.55, -29.6, 7.1), spring_port (-5.75, -20, 7.1), quarter_star (5.55, -29.6, 7.1), spring_star (5.75, -20, 7.1); 14 places for a hung fender.
- **Lamps:** 8 pad edge lamps, 10 deck lamps, 4 step lamps, 2 pad floods, 3 pool lamps, 14 sea lamps, 1 port light, 1 starboard light, 1 mast light, 1 anchor light, 1 stern light, 26 room lamps, 1 fire bowl. The ones that need a pool of light carry `pool: true`; the others only shine.
- **Water:** pool, hot tub; each a layer of its own in `waterFaces()`.
- **Smoke:** (-0.56, -7.22, 22.35), (-0.56, -6.52, 22.35), (0.56, -7.22, 22.35), (0.56, -6.52, 22.35).
- **Covered launch, 8.9 m (`tender_launch_88`):** rests at (-3.95, -15.7, 4.33), comes out to (-8.7, -15.7, 4.33) through the door `tenderDoor`, floats 3.3 m over the yacht’s keel line. Stowed she is 8.91 x 2.78 m and 1.99 high; the opening is 9.8 x 2.4 m; to spare 0.49 and 0.4 m at her ends, 0.2 m over her, 0.21 m under her keel. Not together with `sideStairP`, `gangwayP`.
- **Pad:** middle (0, 26.2, 9.7), radius 3.7, free circle: nothing as high as the blades within 10.8 m.
- **Parts that move:** `tenderDoor`, `terraces`, `gates`, `radar`, `covers`, `sideStairs`, `gangways`.

## Great yacht, 104 m

- **Paints:** `white-azure`, `white-ember`, `pearl-jade`, `ink-gold`, `silver-plum`.
- **Lowest floor:** guest cabins 1 to 4, each with its own dressing and washroom; beach club, sauna, treatment room, spa lobby, showers, dive and toy store, gym, boat hall, engine control room, passage, engine room, wine store, lower lobby, sick bay, guest passage, crew mess, crew passage, laundry, crew passage forward, crew cabin 1, crew cabin 2, crew cabin 3, crew cabin 4, crew cabin 5, crew cabin 6, crew washroom, bosun’s store.
- **Main deck:** guest cabins 5 to 6, each with its own dressing and washroom; saloon, dining room, gallery, boarding hall, day washroom, cloak room, card room, lobby, pantry, passage, linen store, galley, cold store, crew stair, crew lounge, forward store.
- **Upper deck:** sky lounge, library, games room, upper lobby, upper pantry, passage, washroom, observation lounge.
- **Bridge deck:** bridge saloon, cinema, bridge lobby, bridge lobby, port side, bridge lobby, starboard side, captain’s washroom, washroom, captain’s cabin, ship’s office, passage, wheelhouse.
- **Owner’s deck:** owner’s sitting room, owner’s lobby, owner’s dressing room, passage, owner’s bathroom, owner’s cabin.
- **Sun deck:** stair head, sun deck washroom, bar store.
- **Walking:** 220 areas; 15 of them stairs or slopes. Start at (6.4, -27.1, 8).
  - the swim platform: 3 areas, stairs `stern_port`, `stern_star`
  - the lowest floor: 84 areas, stairs `in_below_main`, `in_crew`
  - the main deck: 54 areas, stairs `out_main_upper`, `pool_steps`, `in_main_upper`
  - the upper deck: 28 areas, stairs `out_upper_bridge`, `pad_steps_aft`, `pad_steps_fore`, `in_upper_bridge`
  - the bridge deck: 28 areas, stairs `out_bridge_owner`, `in_bridge_owner`
  - the owner’s deck: 16 areas, stairs `out_owner_sun`, `in_owner_sun`
  - the sun deck: 7 areas
- **Points of use:** 279: 1 helm, 19 open close, 14 sleep, 187 use, 38 store, 7 tend, 1 cook, 3 swim, 6 board, 3 launch.
- **Outside doors:** Beach club doors (2.86 m wide), Saloon doors (2.7 m wide), Sky lounge doors (2.7 m wide), Bridge saloon doors (2.4 m wide), Owner’s terrace doors (2.4 m wide), Stair head door (0.95 m wide), Side door, port (1 m wide), Upper lobby door, port (1 m wide), Observation lounge door, port (1 m wide), Wing door, port (0.95 m wide), Side door, starboard (1 m wide), Upper lobby door, starboard (1 m wide), Observation lounge door, starboard (1 m wide), Wing door, starboard (0.95 m wide).
- **Beds:** 27 sleeping places, each with its own id: 2 guest1, 2 guest2, 2 guest3, 2 guest4, 2 crew1, 2 crew2, 2 crew3, 2 crew4, 2 crew5, 2 crew6, 2 guest5, 2 guest6, 1 captain, 2 owner.
- **Seats:** 271, each with an id, a height and the way it looks.
- **Wheel:** (0, 19.9, 14.79), the seat at (0, 19.48, 14.51).
- **Lines and fenders:** bow_port (-2.7, 46.6, 11.3), spring_port (-6, 26.4, 11.3), bow_star (2.7, 46.6, 11.3), spring_star (6, 26.4, 11.3), spring_port_2 (-6.75, -30.4, 8.3), spring_port_3 (-6.75, -12.6, 8.3), spring_star_2 (6.75, -30.4, 8.3), spring_star_3 (6.75, -12.6, 8.3), quarter_port (-6.7, -43.2, 8.3), quarter_star (6.7, -43.2, 8.3); 14 places for a hung fender.
- **Lamps:** 12 pad edge lamps, 18 deck lamps, 6 step lamps, 2 pad floods, 4 pool lamps, 16 sea lamps, 1 port light, 1 starboard light, 1 mast light, 1 anchor light, 1 stern light, 22 room lamps, 1 fire bowl. The ones that need a pool of light carry `pool: true`; the others only shine.
- **Water:** pool, hot tub, plunge pool; each a layer of its own in `waterFaces()`.
- **Smoke:** (-1.75, -1.3, 26.6), (-1.75, -0.6, 27), (1.75, -1.3, 26.6), (1.75, -0.6, 27).
- **Landing launch, 11 m (`tender_landing_11`):** rests at (-5, -15.3, 4.92), comes out to (-9.9, -15.3, 4.92) through the door `landingDoor`, floats 3.85 m over the yacht’s keel line. Stowed she is 10.99 x 3.2 m and 2.33 high; the opening is 12.2 x 2.8 m; to spare 0.6 and 0.61 m at her ends, 0.25 m over her, 0.22 m under her keel.
- **Saloon launch, 9.6 m (`tender_saloon_96`):** rests at (5.2, -15.3, 4.92), comes out to (9.7, -15.3, 4.92) through the door `saloonDoor`, floats 3.9 m over the yacht’s keel line. Stowed she is 9.6 x 2.8 m and 2.08 high; the opening is 10.8 x 2.55 m; to spare 0.6 and 0.6 m at her ends, 0.24 m over her, 0.22 m under her keel.
- **Sailing dinghy, 4.2 m (`sail_dinghy_42`):** rests at (0, -15.3, 4.92), comes out to (9.1, -15.3, 4.92) through the door `saloonDoor`, floats 4.22 m over the yacht’s keel line. Stowed she is 4.05 x 1.59 m and 0.86 high; the opening is 10.8 x 2.55 m; to spare 3.44 and 3.31 m at her ends, 1.47 m over her, 0.22 m under her keel.
- **Pad:** middle (0, 35.2, 11.75), radius 5, free circle: nothing as high as the blades within 9.1 m.
- **Parts that move:** `landingDoor`, `saloonDoor`, `terraces`, `gates`, `radar`, `covers`, `sideStairs`, `gangways`.

## Which helicopter may land on which yacht

|  | Helicopter, pilot and two, 7.0 m | Helicopter, pilot and four, 9.5 m | Helicopter, two engines, pilot and six, 11 m |
|---|---|---|---|
| Superyacht, 58 m | any way but straight across the ship | not at all | not at all |
| Superyacht, 78 m | any way round | any way but straight across the ship | any way round |
| Great yacht, 104 m | any way round | any way round | any way round |

Worked out from every part of each machine with her blades turning, in eight directions, by `checks/pad-check.mjs`. **Straight across the ship** the 58’s own machine and the 78’s own machine would meet the rail with the tail, so each comes down on her yacht with her nose forward or aft. On the 78 that is only so for her own: the ring round the fan in her tail hangs lower than the tail of the large one, which clears the rail. All three may land on every place ashore.

## The boats

- **Twin-hulled fast boat, 7.0 m (`tender_twin_70`):** draws 0.42 m. 11 seats; the wheel at (0.26, 0.54, 1.28), the seat at (0.26, 0.12, 1). Boarded at: starboard, port, side starboard, side port, bow. 6 places for a line. Lamps: 1 port light, 1 starboard light, 1 stern light, 1 mast light, 2 deck lamps, 5 step lamps. Parts that move: `roof`. Stowed with `roof` 1, 1.55 m high instead of 2.8.
- **Covered launch, 8.9 m (`tender_launch_88`):** draws 0.5 m. 12 seats; the wheel at (0.52, 1.04, 1.42), the seat at (0.52, 0.62, 1.13). Boarded at: platform, bow. 5 places for a line. Lamps: 1 port light, 1 starboard light, 1 mast light, 1 stern light, 4 step lamps. Parts that move: `roof`. Stowed with `roof` 1, 1.99 m high instead of 2.99.
- **Landing launch, 11 m (`tender_landing_11`):** draws 0.55 m. 16 seats; the wheel at (0.34, -2.58, 1.7), the seat at (0.34, -3, 1.41). Boarded at: platform, bow. 6 places for a line. Lamps: 2 floods, 1 deck lamp, 1 port light, 1 starboard light, 1 mast light, 1 stern light, 5 step lamps. Parts that move: `bowDoor`, `benches`, `roof`. Other points of use: `bow_door`, `fold_benches`. Stowed with `roof` 1, 2.33 m high instead of 3.21.
- **Saloon launch, 9.6 m (`tender_saloon_96`):** draws 0.5 m. 13 seats; the wheel at (0, 0.52, 1.32), the seat at (0, 0.1, 1.03). Boarded at: step, port, starboard, bow. 5 places for a line. Lamps: 1 port light, 1 starboard light, 1 stern light, 1 mast light, 4 step lamps, 2 deck lamps. Parts that move: `roof`. Stowed with `roof` 0, as high as she runs: there is nothing to fold.
- **Sailing dinghy, 4.2 m (`sail_dinghy_42`):** draws 0.18 m. 2 seats; the tiller at (0.53, -1.02, 0.56), the seat at (0.53, -1.02, 0.56). Boarded at: starboard, port. 3 places for a line. Lamps: 1 port light, 1 starboard light, 1 stern light, 1 step lamp. Parts that move: `rig`, `boom`, `sails`, `rudder`. Other points of use: `sails`. Stowed with `rig` 1, 0.86 m high instead of 4.68.

## The helicopters

- **Helicopter, pilot and two, 7.0 m (`heli_light`):** 3 seats, the pilot’s at (0, 0.98, 0.72). Rotor radius 3.9 m, tail 4.7 m from the mast, skids inside 1.9 m; the blades at their lowest 2.35 m over the ground. Boarded at: port, starboard. Lamps: 1 room lamp, 2 landing lights, 1 port light, 1 starboard light, 1 stern light, 1 mast light. Parts that move: `doors`, `rotor`, `tailRotor`, `unlit`, `cover`; the state `spin` (still, slow, fast) with `frame` picks the rotor’s layer. Lashed at 4 points.
- **Helicopter, pilot and four, 9.5 m (`heli_shroud`):** 5 seats, the pilot’s at (0.36, 1.62, 0.74). Rotor radius 5 m, tail 6.2 m from the mast, skids inside 2.55 m; the blades at their lowest 2.6 m over the ground. Boarded at: fore port, back port, fore starboard, back starboard. Lamps: 1 room lamp, 2 landing lights, 1 port light, 1 starboard light, 1 stern light, 1 mast light. Parts that move: `doors`, `rotor`, `tailRotor`, `unlit`, `cover`; the state `spin` (still, slow, fast) with `frame` picks the rotor’s layer. Lashed at 4 points.
- **Helicopter, two engines, pilot and six, 11 m (`heli_twin`):** 7 seats, the pilot’s at (0.44, 1.98, 1.02). Rotor radius 5.6 m, tail 7 m from the mast, skids inside 2.84 m; the blades at their lowest 2.9 m over the ground. Boarded at: pilot port, cabin port, pilot starboard, cabin starboard. Lamps: 1 room lamp, 2 landing lights, 1 port light, 1 starboard light, 1 stern light, 1 mast light. Parts that move: `doors`, `wheels`, `rotor`, `tailRotor`, `unlit`, `cover`; the state `spin` (still, slow, fast) with `frame` picks the rotor’s layer. Lashed at 4 points.

## Do this before anything floats

**What she draws.** Every other ship of the fleet is drawn with a shallow resting waterline, and the game takes her draught as that number divided by 0.38 (`docs/design/fleet-flotation.md`). The yachts are drawn at their true depth: 3.0, 3.8 and 4.4 m. Put through the same rule they would draw 7.9, 10.0 and 11.6 m, and no quay in the game or on any plan could take one with a metre of water under her. The owner has settled that they float as drawn: **give the three yachts a ratio of 1**, as the ferry already needs, and `FleetHullDefLadderTests` a line that says so. Their five boats are drawn at their true depth too and get a ratio of 1 as well.

## Things to know before you bake

- **The sea light is a drawn layer.** `WaterLightBridge.MaxLights` is 4 and each yacht has 12 or more lamps under water. Bake one light picture for each yacht from the lamps of kind `under`; do not feed them to the water one by one.
- **Pools of light.** Lamps with `pool: true` need one; the rest only shine. A lamp of kind `down` hangs under one deck and lights the one below: `on` names the deck it lights. Keep it burning when the deck above is lifted off. `checks/night-check.mjs` counts what a 25 x 14 m window needs, in all eight headings, from outside and on every deck: 19 at most, without the lamps under water. Keep it so: with those fed in one by one it would be 25.
- **People on deck.** `DeckOccupantSlots` is 12 for one hull. A party of guests and crew fills it.
- **Showing only the deck one is on.** `geometry().cutaway.gate` lists what is lifted for each deck; `shows` names the rooms that are then seen. A name with a part after it (`hull:roof`, `upper:shell`) lifts only that part of its level. A reader that knows whole levels only would leave the coloured scales of the 104 standing and hide whoever walks beside her windows. `outside` lifts nothing.
- **People in a helicopter.** A figure is a flat upright picture and taller on the screen than the room under a helicopter's roof. While the roof is on, draw people behind it: seen only through a door that stands open, cut to the opening. Draw them whole only in the cut `cabin`. The same rule stands in each walk under `anchors.aboard`. The saloon launch has the same need: sort whoever sits in her behind her roof while it is shut.
- **An empty helicopter is dark.** Set her state `unlit` to 1 when nobody is aboard; otherwise her side panes glow at night. Never cover her with the blades turning or the doors open.
- **What cannot be out with a tender door:** the 78’s port side stairs and port gangway both hang in front of hers. `notWith` at `anchors.garage` names the two. On the 58 and the 104 nothing overlaps.
- **The stern stairs, seen from the swim platform.** With the pool deck lifted off they are drawn four steps high, with a low block ahead of them, so that nobody beside them is lost behind them. The pool deck comes back once a person is 0.6 m up (`zMid`).
- **Side stairs or gangway, not both.** On each yacht the side stairs and the gangway of one side hang at the same gate. Put out one or the other.
- **The name on her stern.** There is a plain place on each transom and no lettering anywhere.
- **Clips that are missing:** eating at a table, showering, sitting in water, lying on a paddle board, holding a wheel while standing (the whole fleet waits on that one), climbing into a helicopter, and flying one. The dinghy's two seats ask for a pose with the legs out (`pose: 'legs_out'`, and `feet` where the shoes go); the ordinary sitting clip will do if it is set 0.38 m below the cushion.
- **The helicopters** are rigs with the same faces, paints and walk as a boat, but they are not boats: the origin is on the ground under the mast. The rotor is three layers, `layerFaces('rotor', 'still' | 'slow' | 'fast', frame)`, and the tail rotor has its own. The game has nothing that flies yet, so flight, height over the sea and its shadow are all new.

## Landing places ashore

Everything is in `landing/`: `landing-places.json` (sizes, clear circle, lamps, foot boxes, sorting lines), `sites.json` (seven spots, with what each was read from; Harbour Mouth is still to choose, and the six far ports have none yet) and the pictures. Three kinds, 16 x 16 m each, one mark. Nine pools of light at night. None of the spots has been walked in the game, and only Finnigan’s Landing, New Scotland and West River had a height sheet to read, so each needs a look at its ground first.

## What would have to change outside this folder

Written down only; none of it is done.

- The fleet table, flotation table, hull records and the tests that count them, for each boat taken in.
- The draught rule above.
- A record for aircraft, with how far each may fly (2.5, 3.8 and 6 km, settled by the owner, and only to places already reached by sea; the reasons are in `docs/design/superyachts.md`), and a list of landing places.
- The save: which yachts are owned, their paint and name, where each lies, where each boat and helicopter is.
- World records: an anchorage for each region a yacht can visit, from the table in `docs/design/superyachts.md`.

## What the checks do and do not say

They say that a figure of 1.8 m can walk everywhere, that nothing hangs outside a hull, that each boat goes through its door and floats off, that every stair joins both its floors, that nothing near a pad is as high as the blades and which way round each helicopter may land, that every light has a fitting, and that the same seed draws the same picture. They do not say how she looks in the game’s light, how she steers, or whether she is pleasant to live in.

