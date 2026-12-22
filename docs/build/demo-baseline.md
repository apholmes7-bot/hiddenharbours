# Windows demo before filtering

The two playable scenes share a player with the full fleet. Six tanker room sheets alone cost 294,928,296 bytes. Unity puts 93.2% of user asset bytes into textures. The roads are much smaller and travel separately.

Measured on fa38d5e9bed96aad988692cc481f72dc8fd6c35a, Unity 6000.5.0f1, Mono release without compression. The 417 shipping files reconcile exactly with build-report.txt. Shipping excludes build notes and the Burst debug folder.

| Where the bytes go | Bytes |
|---|---:|
| Scene objects (St Peters and East Water) | 1,215,504 |
| Shared scene data and art | 1,504,794,676 |
| Resources packs including sound | 652,395,920 |
| StreamingAssets (202 Nine Mile Creek road files) | 9,459,823 |
| Engine, executable, crash handler, DirectX and plugins | 47,819,144 |
| Mono runtime | 9,124,702 |
| Managed code and libraries | 52,898,344 |
| Unity built-in Resources directory | 6,397,924 |
| Global managers, configuration and manifests | 8,447,267 |
| Total | 2,292,553,304 |

Unity also breaks down the same content by type. These rounded figures from final.log overlap the packs above. The editor gives only one decimal place, so these byte conversions are estimates.

| Content | Unity size | Approximate bytes |
|---|---:|---:|
| Textures | 1.9 GiB | 2,040,109,466 |
| Meshes | 35.9 MiB | 37,643,878 |
| Sound | 60.1 MiB | 63,019,418 |
| Shaders | 2 MiB | 2,097,152 |
| Other assets | 40.7 MiB | 42,677,043 |
| Levels | 1.2 MiB | 1,258,291 |
| Headers | 765.8 KiB | 784,179 |
| Animations | 0 KiB | 0 |

## Why things ship

[Per-file trace](demo-baseline.tsv) covers fleet and regional candidates including legitimate island content. Each chain follows serialized GUIDs between paths on the final packed list, with the two scene roots added. Paths start under Assets/_Project except StreamingAssets under Assets. The last column shows alternate immediate parents. A one-element Resources chain means Unity packs that file automatically. Runtime script names in the report represent shared managed code and are excluded from this content inventory.

* The St Peters developer boat picker, the co-op settings roster and the fuel profile library independently reach hulls. Hulls lead to visuals, decks, meshes and sprite sheets. The voyage library also lists trips for the full fleet. The pot stack references a separate set of deck layouts. The arrival skipper needs the Cape Islander, the fishing fleet uses the punt and the player earns the dory.
* The tanker room sheets enter separately through Resources/BoatInteriorCells. House snow overlays enter directly. Four Nine Mile Creek storefront definitions bring six night pictures. No foreign scene or sprite atlas is necessary for these paths.
* WorldMap links distant regions. The island itself references the closed crossing and neighbouring regions. Bird haunts, trap work, pot crews and trawlers also have independent links. Region names in a route do not prove that the route is unused. The creek ambience is a sound effect. Only St Peters Village has a packed region music set.

## Largest 60 packed sources

Exact bytes where retained by the report, then the sorted editor log in MiB. Paths start under Assets/_Project.

| Rank | Size | Asset |
|---:|---:|---|
| 1 | 49,627,340 B | Art/Terrain/TerrainRelight.hhterrain |
| 2 | 49,155,032 B | Art/Boats/Interiors/TankerIsoInterior3.png |
| 3 | 49,154,768 B | Art/Boats/Interiors/TankerIsoInterior2.png |
| 4 | 49,154,732 B | Art/Boats/Interiors/TankerIsoInterior1.png |
| 5 | 49,154,716 B | Art/Boats/Interiors/TankerIsoInterior0.png |
| 6 | 49,154,572 B | Art/Boats/Interiors/TankerIsoInterior5.png |
| 7 | 49,154,476 B | Art/Boats/Interiors/TankerIsoInterior4.png |
| 8 | 49,088,232 B | Art/Boats/LobsterBoatIsoRock0.png |
| 9 | 49,087,816 B | Art/Boats/LobsterBoatIsoRock1.png |
| 10 | 49,083,752 B | Art/Boats/CapeIslanderIsoRock0.png |
| 11 | 49,083,344 B | Art/Boats/CapeIslanderIsoRock1.png |
| 12 | 24,543,908 B | Art/Boats/LobsterBoatIso.png |
| 13 | 24,541,716 B | Art/Boats/CapeIslanderIso.png |
| 14 | 22,020,124 B | Art/Terrain/TerrainDetail256.hhterrain |
| 15 | 19,447,208 B | Art/Sprites/Buildings/Village/Village_stPetersCannery.png |
| 16 | 16,958,884 B | Art/Boats/SkiffMotorLower-Sport.png |
| 17 | 16,958,880 B | Art/Boats/SkiffMotorLower-Work.png |
| 18 | 16,958,792 B | Art/Boats/SkiffMotorUpper-Work.png |
| 19 | 16,958,780 B | Art/Boats/SkiffMotorUpper-Sport.png |
| 20 | 15,920,704 B | Art/Sprites/Buildings/Shops/Shopfront_generalStore.png |
| 21 | 13.6 MiB | Art/Sprites/Camper/Iso/camper_clipper_enter.png |
| 22 | 12.9 MiB | Art/Boats/SportSkiffIsoRock.png |
| 23 | 12.9 MiB | Art/Boats/ConsoleIsoRock.png |
| 24 | 9.8 MiB | Art/Boats/PuntMotorLower-Upgraded.png |
| 25 | 9.8 MiB | Art/Boats/PuntMotorUpper-Upgraded.png |
| 26 | 9.8 MiB | Art/Boats/PuntMotorLower-Basic.png |
| 27 | 9.8 MiB | Art/Boats/PuntMotorUpper-Basic.png |
| 28 | 8.6 MiB | Art/Sprites/Buildings/Tavern/Village_stPetersTavern.png |
| 29 | 8.6 MiB | Art/Sprites/Buildings/Tavern/Village_stPetersTavern_normal.png |
| 30 | 8.6 MiB | Art/Sprites/Buildings/Tavern/Village_stPetersTavern_mask.png |
| 31 | 7.7 MiB | Art/Boats/DoryOarStar.png |
| 32 | 7.7 MiB | Art/Boats/DoryOarPort.png |
| 33 | 7.6 MiB | Art/Boats/PuntIsoRock.png |
| 34 | 7.2 MiB | Art/Sprites/Buildings/Village/Village_whiteFarmhouse.png |
| 35 | 7.2 MiB | Art/Sprites/Buildings/Village/Village_whiteFarmhouse_normal.png |
| 36 | 7.2 MiB | Art/Sprites/Buildings/Village/Village_whiteFarmhouse_mask.png |
| 37 | 7.2 MiB | Art/Sprites/Buildings/Shops/Shopfront_postOffice.png |
| 38 | 6.8 MiB | Art/UI/Helm/Instruments/Wheel/wheel_spokes.png |
| 39 | 6.6 MiB | Data/Terrain/StPetersSeabed_SeabedTex.png |
| 40 | 6.5 MiB | Art/Sprites/Buildings/Village/Village_harbourGable.png |
| 41 | 6.5 MiB | Art/Sprites/Buildings/Village/Village_harbourGable_normal.png |
| 42 | 6.5 MiB | Art/Sprites/Buildings/Village/Village_harbourGable_mask.png |
| 43 | 6.3 MiB | Art/Sprites/Buildings/Ginny/Village_ginnyCottage.png |
| 44 | 6.3 MiB | Art/Sprites/Buildings/Ginny/Village_ginnyCottage_normal.png |
| 45 | 6.3 MiB | Art/Sprites/Buildings/Ginny/Village_ginnyCottage_mask.png |
| 46 | 6.2 MiB | Art/Sprites/Creatures/Seagull.png |
| 47 | 6.1 MiB | Art/Boats/DoryIsoRock.png |
| 48 | 6.0 MiB | Art/Sprites/Buildings/Village/Village_school.png |
| 49 | 6.0 MiB | Art/Sprites/Buildings/Village/Village_school_normal.png |
| 50 | 6.0 MiB | Art/Sprites/Buildings/Village/Village_school_mask.png |
| 51 | 6.0 MiB | Data/Terrain/StPetersSplatF.png |
| 52 | 6.0 MiB | Data/Terrain/StPetersSplatE.png |
| 53 | 6.0 MiB | Data/Terrain/StPetersSplatD.png |
| 54 | 6.0 MiB | Data/Terrain/StPetersSplatC.png |
| 55 | 6.0 MiB | Data/Terrain/StPetersSplatB.png |
| 56 | 6.0 MiB | Data/Terrain/StPetersSplatA.png |
| 57 | 5.9 MiB | Art/Sprites/Interiors/Rooms/Interior_stPetersTavernUpper.png |
| 58 | 5.8 MiB | Art/Sprites/Interiors/Rooms/Interior_stPetersTavern.png |
| 59 | 5.7 MiB | Art/Sprites/Buildings/Village/Village_whiteGable.png |
| 60 | 5.7 MiB | Art/Sprites/Buildings/Village/Village_whiteGable_normal.png |
