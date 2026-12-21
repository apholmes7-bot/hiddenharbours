# Road vehicles at 20ef4c77 (before integration)

Scene counts are serialized ParkedVehicle/ParkedTrailer placements, checked separately from builder recipes. NMC = Nine Mile Creek, SPI = St Peters. Player means a door/controller in a scene, subject to occupancy. All powered bakes can use VehicleController and ScheduledTrip when configured. No general access check distinguishes private from lent in the base. NPC entries marked builder are authored but absent in the checked-in scene. Fittings omit wheels and steering. All bakes below have the common sun-shadow and rear-axle print path when skinned and moving on eligible ground. None has working night head and tail lights or an approved road engine recording. Cargo means physical freight, not a reference layout.

|Mesh stem|Scene (drivable / scenery)|Player|NPC|Cargo|Door or implement fittings|
|---|---|---|---|---|---|
|AeroSemi|NMC 0 / 1|No|No|No|DoorL DoorR Hood|
|CaboverBox|None|No|Fuel run builder|No|DoorL DoorR CabTilt Rollup Liftgate|
|ClassicSemi|None|No|No|No|DoorL DoorR Hood|
|CompactTractor|None|No|No|Fork pallet|Forks|
|ConvBox|None|No|No|No|DoorL DoorR Hood Rollup Liftgate|
|Dually3500|NMC 1 / 0|Yes|No|No|None|
|Enduro250|SPI 1 / 0|Yes|No|No|ForkF|
|FamilyVan|None|No|No|No|DoorFL DoorFR SlideDoor Liftgate Hood|
|Forklift|None|No|No|Fork pallet|MastInner Forks|
|HightopVan|NMC 0 / 2|No|Fuel run builder|No|DoorFL DoorFR BarnL BarnR SlideDoor Hood|
|Modern2500|NMC 2 / 0|Yes|Buyer|No|DoorFL DoorFR DoorRL DoorRR Hood Gate|
|Modern3500|NMC 3 / 0|Yes|No|No|DoorFL DoorFR DoorRL DoorRR Hood Gate|
|Modern350|NMC 3 / 0|Yes|No|No|DoorFL DoorFR DoorRL DoorRR Hood Gate|
|Otter8x8|NMC 1 / 0|Yes|No|No|None|
|Sedan4Door|None|No|No|No|DoorFL DoorFR DoorRL DoorRR Hood|
|Suv4Door|None|No|No|No|DoorFL DoorFR DoorRL DoorRR RearGate Hood|
|TrailerFlatbed28|None|Tow only|No|No|LandingGearShoes LandingGearLegs|
|TrailerFlatbed53|None|Tow only|No|No|LandingGearShoes LandingGearLegs|
|TrailerReefer28|None|Tow only|No|No|LandingGearShoes LandingGearLegs BarnL BarnR|
|TrailerReefer53|NMC 0 / 1|Tow only|No|No|LandingGearShoes LandingGearLegs BarnL BarnR|
|Trike200|SPI 1 / 0|Yes|No|No|ForkF|
|UtilityQuad|SPI 1 / 0|Yes|No|No|Bars|

Source and individual mesh mappings are in VehicleRigFleet and Data/Vehicles/Meshes. The ATV, old trailer and modern truck families use separate bakes per model.

## Source only

Every pick below has NO Unity bake, placement, player or NPC driving, functional cargo, shadows, tracks, working doors, lights or audio. Drawn states and geometry are source evidence only.

### docs/art/rigs/road-fleet-kit-2/

- crane - bolsters, boom
- cube - moving, parcel
- fish - coastal, overnight
- freight - barn, curtain, dock, long, short
- highroof - cold, crew, ladder
- oil - oil, split
- panel - blind, glazed
- pickup - crew_long, crew_short, deck, extended_long, extended_short, plate, regular_long, regular_short, topper
- service - pipe, rack
- stake - flat, stake
- tipper - gravel, high
- tractor - day, sleeper

### docs/art/rigs/trailer-kit-2/

- atv - atv_short, atv_long
- bunk - bunk_dory, bunk_punt
- curtain - curtain_36, curtain_48
- dry_van - dry_van_28, dry_van_53
- dump - dump_short, dump_long
- enclosed - enclosed_short, enclosed_long
- flatbed - flatbed_36, flatbed_48
- hauler - hauler_short, hauler_long
- live_fish - live_fish_28, live_fish_40
- reefer - reefer_36, reefer_48
- roller - roller_oyster, roller_sport
- step_deck - step_deck_40, step_deck_48
- tandem - tandem_bowrider, tandem_go_fast
- tank - tank_750, tank_1800
- tanker - tanker_16000, tanker_22000
- trap - trap_short, trap_long
- utility - utility_short, utility_long
- wagon - wagon_single, wagon_tandem

The NMC street and shore vehicles.js crossover, crew pickup, work pickup, sedan and van are parked reference only, same all-no status. fleet-cargo-kit/fleetCargoIsoRig.js describes loads and bays, no additional driveable chassis.

## Gaps in play order

1. Lend a receiver-equipped working flatbed at the yard, keep other trucks private, use sidecar doors, steering, lamps and existing control. No land fuel.
2. Transfer a carried container and a fork pallet. GH-08 (M2 proposal) also asks for reload, securement and an ATV rack. No new save format here.
3. Couple a small compatible trailer. Never tow the camper or enable the display pickup plate.
4. Show a timed delivery. Validate marks and occlusion at different headings.
5. Later decisions include NMC dealer keys, industrial seller site, pricing, persistence and the open bench golf cart. Tractor and forklift were pulled forward Dec 5. Leave GH-09/10 industrial handling beyond that ruling, M3 hires and M4 freight contracts and fleet command for later.
