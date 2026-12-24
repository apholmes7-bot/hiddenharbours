# Boats in play

Baseline 20ef4c77. The yard already sells the 5.2 m Punt. The next unlisted inshore option is the same hull with the upgraded outboard. It has an authored 2,300 offer, tiller, engine and fuel curve. Resolve its grant and reload before listing it. The Dory and basic Punt remain the cheaper routes.

## Reading the fleet

Each row is one BoatHullDef under Assets/_Project/Data/Boats. All 57 have a Visual and baked HullMeshes/<mesh>IsoHullMesh.asset. The table has 56 of them. The lobster carrier and the mussel boat joined after the baseline. The harbour deck barge (boat.deck_barge), an unpowered scow with no helm, has no row yet. The source column abbreviates docs/art/rigs/<name>IsoRig.js unless the extension is shown. Shared geometry accounts for the three extra definitions. Kit copies and alternate paints do not add hulls.

* Play means the player can buy, own, board and helm the active version, by price. The 400 dory needs repair. The outboard is a variant. A dash denies all four in normal progression, including when a developer swap works. The active boat swaps in place. Neither a paid fleet selector nor commandeering residents is implied.
* Place names identify a separate berthed resident and skipper unless marked empty. Stars have pot or trawl days. Arrival is scripted. Other rows have no resident crew or placed hull found. The starter is the player object. NMC means Nine Mile Creek.
* Rings counts deck cleats for the shared mooring system, independent of a placed berth. Deck indicates geometry for walking and item set-down, Pots a stack plan, HU the hold capacity, Lights the number of lamp records on the mesh, Cabin an interior asset. These are wiring checks, not per-hull sea trials. Multiple lamp modes may share a fitting. HullLampFittings and BoatLamps supply hardware and light at runtime. A cabin asset alone does not prove accessible stairs.

| Stable id | Source | Mesh | Place / crew | Play | Rings | Deck | Pots | HU | Lights | Cabin |
|---|---|---|---|---:|---:|---|---|---:|---:|---|
| boat.bowrider | bowrider | Bowrider | - | - | 4 | Y | - | 8 | 4 | - |
| boat.canoe | paddleCraft | Canoe | - | - | 2 | Y | - | 2 | 0 | - |
| boat.cape_islander | capeIslander | CapeIslander | NMC Marie* + arrival | - | 3 | Y | Y | 60 | 7 | Y |
| boat.coastal_packet | coastalPacket | CoastalPacket | - | - | 4 | Y | - | 5500 | 6 | Y |
| boat.coast_guard_lifeboat | lifeboat | CoastGuardLifeboat | - | - | 7 | Y | - | 6 | 7 | Y |
| boat.console_skiff | console | Console | NMC Alma | - | 1 | Y | - | 20 | 4 | - |
| boat.dory | dory | Dory | St Peters starter | 400 | 2 | Y | - | 6 | 2 | - |
| boat.dory_outboard | dory | Dory | NMC Celeste | 900 | 2 | Y | - | 6 | 2 | - |
| boat.expedition_yacht_120 | expeditionYacht120 | ExpeditionYacht120 | - | - | 4 | Y | - | 1400 | 4 | Y |
| boat.express_cruiser | cruiser | ExpressCruiser | - | - | 6 | Y | - | 8 | 4 | Y |
| boat.go_fast | goFast | GoFast | - | - | 4 | Y | - | 8 | 4 | Y |
| boat.harbour_tug | harbourTug | HarbourTug | - | - | 7 | Y | - | 10 | 7 | Y |
| boat.jet_ski | jetSki | JetSki | - | - | 2 | Y | - | 1 | 0 | - |
| boat.lease_scow | leaseScow | LeaseScow | - | - | 4 | Y | - | 30 | 4 | - |
| boat.lobster_boat | lobsterBoat | LobsterBoat | - | - | 3 | Y | - | 70 | 7 | Y |
| boat.lobster_carrier | lobsterCarrier | LobsterCarrier | - | - | 5 | Y | - | 126 | 7 | Y |
| boat.lobster_inshore_hardtop_fundy | lobsterBoatVariants | LobsterInshoreHardtopFundy | - | - | 3 | Y | Y | 26 | 7 | Y |
| boat.lobster_inshore_hardtop_newfoundland | lobsterBoatVariants | LobsterInshoreHardtopNewfoundland | NMC Ross | - | 3 | Y | Y | 26 | 7 | Y |
| boat.lobster_inshore_hardtop_northumberland | lobsterBoatVariants | LobsterInshoreHardtopNorthumberland | St Peters Monique* | - | 3 | Y | Y | 26 | 7 | Y |
| boat.lobster_inshore_open_fundy | lobsterBoatVariants | LobsterInshoreOpenFundy | - | - | 3 | Y | Y | 26 | 7 | Y |
| boat.lobster_inshore_open_newfoundland | lobsterBoatVariants | LobsterInshoreOpenNewfoundland | - | - | 3 | Y | Y | 26 | 7 | Y |
| boat.lobster_inshore_open_northumberland | lobsterBoatVariants | LobsterInshoreOpenNorthumberland | NMC Hughie (empty) | - | 3 | Y | Y | 26 | 7 | Y |
| boat.lobster_offshore_hardtop_fundy | lobsterBoatVariants | LobsterOffshoreHardtopFundy | - | - | 3 | Y | Y | 126 | 7 | Y |
| boat.lobster_offshore_hardtop_newfoundland | lobsterBoatVariants | LobsterOffshoreHardtopNewfoundland | - | - | 3 | Y | Y | 126 | 7 | Y |
| boat.lobster_offshore_hardtop_northumberland | lobsterBoatVariants | LobsterOffshoreHardtopNorthumberland | - | - | 3 | Y | Y | 126 | 7 | Y |
| boat.lobster_offshore_open_fundy | lobsterBoatVariants | LobsterOffshoreOpenFundy | - | - | 3 | Y | Y | 126 | 7 | Y |
| boat.lobster_offshore_open_newfoundland | lobsterBoatVariants | LobsterOffshoreOpenNewfoundland | - | - | 3 | Y | Y | 126 | 7 | Y |
| boat.lobster_offshore_open_northumberland | lobsterBoatVariants | LobsterOffshoreOpenNorthumberland | - | - | 3 | Y | Y | 126 | 7 | Y |
| boat.lobster_standard_hardtop_fundy | lobsterBoatVariants | LobsterStandardHardtopFundy | - | - | 3 | Y | Y | 70 | 7 | Y |
| boat.lobster_standard_hardtop_newfoundland | lobsterBoatVariants | LobsterStandardHardtopNewfoundland | - | - | 3 | Y | Y | 70 | 7 | Y |
| boat.lobster_standard_hardtop_northumberland | lobsterBoatVariants | LobsterStandardHardtopNorthumberland | NMC Leo* | - | 3 | Y | Y | 70 | 7 | Y |
| boat.lobster_standard_open_fundy | lobsterBoatVariants | LobsterStandardOpenFundy | NMC Yvette* | - | 3 | Y | Y | 70 | 7 | Y |
| boat.lobster_standard_open_newfoundland | lobsterBoatVariants | LobsterStandardOpenNewfoundland | - | - | 3 | Y | Y | 70 | 7 | Y |
| boat.lobster_standard_open_northumberland | lobsterBoatVariants | LobsterStandardOpenNorthumberland | - | - | 3 | Y | Y | 70 | 7 | Y |
| boat.motor_yacht_84 | motorYacht84 | MotorYacht84 | - | - | 6 | Y | - | 300 | 4 | Y |
| boat.mussel_boat | musselBoat | MusselBoat | - | - | 5 | Y | - | 50 | 6 | Y |
| boat.oyster_skiff | oysterSkiff | OysterSkiff | - | - | 3 | Y | - | 8 | 4 | - |
| boat.punt | punt | Punt | NMC Dan | 1800 | 2 | Y | - | 14 | 4 | - |
| boat.punt_upgraded | punt | Punt | - | - | 2 | Y | - | 14 | 4 | - |
| boat.purse_seiner | purseSeiner | PurseSeiner | - | - | 5 | Y | - | 500 | 7 | Y |
| boat.scallop_dragger | scallopDragger | ScallopDragger | - | - | 5 | Y | - | 300 | 7 | Y |
| boat.sea_kayak | paddleCraft | SeaKayak | - | - | 2 | Y | - | 1 | 0 | - |
| boat.side_dragger | sideDragger | SideDragger | - | - | 5 | Y | - | 400 | 6 | Y |
| boat.sloop_30 | sloop | Sloop | - | - | 0 | - | - | 8 | 5 | - |
| boat.sloop_88 | sloop88 | Sloop88 | - | - | 0 | - | - | 40 | 5 | - |
| boat.sport_fisher_convertible | sportFisherIsoRig2.js | SportFisherConvertible | - | - | 5 | Y | - | 100 | 7 | Y |
| boat.sport_fisher_skybridge | sportFisherIsoRig2.js | SportFisherSkybridge | - | - | 5 | Y | - | 300 | 6 | Y |
| boat.sport_skiff | sportSkiff | SportSkiff | - | - | 1 | Y | - | 8 | 4 | - |
| boat.sport_skiff_mk2 | sportSkiffMk2 | SportSkiffMk2 | - | - | 5 | Y | - | 10 | 4 | - |
| boat.sport_skiff_twin | sportSkiff | SportSkiff | - | - | 1 | Y | - | 8 | 4 | - |
| boat.stern_trawler | sternTrawler | SternTrawler | Rice Point trawl* + wreck | - | 5 | Y | - | 1400 | 6 | Y |
| boat.stern_trawler_mk2 | sternTrawlerMk2 | SternTrawlerMk2 | - | - | 5 | Y | - | 1500 | 6 | Y |
| boat.tanker | tanker | Tanker | - | - | 7 | Y | - | 34000 | 7 | Y |
| boat.yacht_tender | yachtTender | YachtTender | - | - | 3 | Y | - | 6 | 4 | - |
| boat.zodiac_frc | zodiac | ZodiacFrc | - | - | 5 | Y | - | 6 | 4 | - |
| boat.zodiac_hurricane | zodiac | ZodiacHurricane | - | - | 5 | Y | - | 8 | 4 | - |

## Other art

* bankSchoonerIsoRig, dinghyIsoRig and landingCraftIsoRig have source but no matching playable mesh/Def chain. No berth, player access, hold, deck service, crew, runtime lamps or interior grant for these. FishingSkiff is retired. fleetCargoIsoRig is load art.
* Nine Mile Creek's nmc-street-and-shore-pieces-kit/boats.js supplies ssAluSkiff and ssWorkSkiff. Each has moored and hauled SetPiece assets with four compass PNGs per state. Neither the four Def GUIDs nor the sixteen sprite GUIDs appear in NineMileCreek.unity. The same source defines ssPunt and ssBuffDory without matching set-piece bakes. All four lack playable hulls, berthing, control, ownership, gear, hold, lamp, room and crew bindings of their own. The separate full Punt and Dory above are the working rigs.
* Nine Mile Creek has baked shore and yard sprites including canoe, kayak rack and skiff trailer. The upturned St Peters dory and planter are props too. No control, berth, hold, deck items, pot stacks, lights, rooms or crew for the props. The marina JS previews reuse sloops, sport fishers, Bowrider and GoFast. They are not additional Unity residents. The St Peters ambient fleet data uses a shared hull sprite and abstract schedules.

## Gaps in order

1. M1 late rung per plan-to-m1 §§2,7 and VS-16. List the upgraded Punt through the existing yard only when OwnedFleet can resolve it. Verify the real grant, deck, ladder, tiller, berth and fitted lamps. Demonstrate capacity over the dory. Check the narrow floor for one fore-and-aft pot footprint. Scene-load-only stack binding misses hull swaps.
2. Check the other three purchasable hulls for small faults. Preserve the earned starter, repair, and motor purchase. A multi-boat selector with physical storage for inactive hulls needs a separate decision.
3. Later M2-15/17 covers the Cape, lobster specialists and component swaps. Other skiffs and leisure, service and sail hulls have no earlier purchase mandate. Resolve sloop decks, cabin transitions, berth dimensions and unlit craft before unlocking them.
4. Later M3 covers offshore draggers, trawlers, seiners and hired skippers. M4 covers freight and tanker operations. No early sales or automation for these.

## Player boats after this pass

The table records the baseline. At Nine Mile Creek Boatyard, ask the yard seller (npc.nmc_yard) what's for sale and choose The Punt (Upgraded), 2,300. The stable id is boat.punt_upgraded. The offer buys a whole boat. It does not require a trade-in. The base Punt links the variant in the registered hull data, so purchase and active-hull restore can both find it in existing scenes. It keeps the authored engine, fuel curve, 14 HU hold and tiller.

| Hull | Wharf and deck checks | Lights and remaining limits |
|---|---|---|
| Dory | Board by ladder, set a bucket down, reach the thwart, take the helm, make fast and cast off. Two rings. | One stern fitting serves two modes. The narrow floor cannot take the pot footprint. Keep the repair gate and 6 HU hold. |
| Dory Outboard | Same manoeuvres and floor, with the motor on the same hull. | Same stern fitting and hold. No space for a full pot column. |
| Punt | Same manoeuvres, two rings. Added the missing stack plan on the shared deck. | Port and starboard fittings and a white stern pole with two modes. No cabin. |
| Punt Upgraded | Same manoeuvres plus the paid grant and active-hull restore. | Same fittings and floor as the Punt. The faster engine already has its own data. |

The one new working advantage over the dories is physical pot stowage. The Punt fits one column of five lengthwise forward of the tiller. The plan reserves the after floor and uses a 4 cm edge inset. Each Punt keeps its own stack by stable hull id. Switching to a dory removes the live stack and its weight. The existing locker, deployment rules and save version 31 stand. Light hardware is checked by the fitting and regime suites. The night run is on the upgrade.

No further small missing fitting, set-down or berth failure surfaced on these decks. Larger open work includes a way to select and physically berth inactive purchases, crew assignment and cabin access on future hulls, mooring points and decks for the two sloops, and a berth and draft review for larger boats. The later milestones above still apply.

## Villager work candidates

Start with the moored boats in Nine Mile Creek. NpcPotBoats looks up a day by owner and scene in NpcPotDayLibrary and uses the existing MooredBoat. For each pot day, author a separate NpcPotDayDef with the owner, home scene, season, gear and timing. Measure the actual home pose and depth at low tide, survey a clear exit, string and return, check the gear and crew positions and leave a landing window free of other traffic. The numbers below are local to the wall or float. Use the scene transform for the route.

| Resident | Existing boat | What is missing |
|---|---|---|
| Ross MacDonald | Newfoundland hardtop inshore, wall 4, skipper and stowage | First candidate. Give him a day and short string sized to the smaller inshore plan. Check the hardtop clearance and hauling side on the return. |
| Hughie Campbell | Northumberland open inshore, wall 5, stowage | Supply the missing skipper binding, verify his helm and working positions and stagger the day and landing against Ross. |
| Dan Peters | Punt, float 2, skipper | A sheltered errand or short hand-worked string. Limit a trip to the five-pot column. Establish a hand-hauling position and a float route before using a commercial routine. |
| Celeste Bernard | Dory Outboard, float 4, skipper | A short line-fishing or tender run needs a destination, timed activity and return path. No room for the commercial pot plan. |
| Alma Boudreau | Console Skiff, float 6, skipper | Plot a supply run with a clear path past the console and one usable ring. Pot work would first need a measured stack plan and working position. |

The three float jobs need an appropriate small-boat work routine or a verified hand-work variant before scheduling. Leo Arsenault, Yvette Doiron and Marie Gallant already have pot days at the Creek, as does Monique Landry at St Peters. Rice Point already has a stern trawler in NpcTrawlFleet. The wreck is separate. Leave the scripted Cape arrival alone.

The shore props and preview rigs above have no resident boat to dispatch. To turn an aluminium skiff or work skiff set piece into one, first bind a full hull, deck, fittings, owner, skipper and mooring at an actual berth. For a Punt or buff dory, start with the live equivalent and author a new resident. The rack, trailer, planter and wreck supply no working hull. No new schedule or villager behaviour was built.

---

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
