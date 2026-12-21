# Room for the island demo

**Start with one music loop.** A 16-bit stereo export of the dawn track alone would free 12.13 MB. Keep the original 24-bit recording outside the game’s asset folders. Compare the two versions in the game, especially quiet passages, fades and the point where the music repeats.

The island currently pulls in **644,342,455 bytes**, leaving **3,434,761** under the 647,777,216-byte ceiling. This is main at `f8e125e08f47a35e3ceb674c0616753def51a37f`, before weather outfits. The check counts files Unity can reach from the island, plus shared resources and game code. It measures source data. A smaller download or lower memory use would require separate measurements. One MB here means one million bytes.

## Savings worth testing

The four music groups below and one set of identical pictures could free **114.09 MB** in total (114,086,730 bytes before any small changes to references). The dawn example is included once. No main assets were changed for this review.

| Change | Potential MB | Risk and how to check |
| --- | ---: | --- |
| Export the four village themes at 16 bits | 48.51 | Low after a listening check. Keep stereo, 48 kHz and exactly the same number of samples. |
| Do the same for the ten longer home, lighthouse, title, sea and store tracks | 55.78 | Low to moderate. Check quiet sections and transitions between tracks. |
| Export the six short musical cues at 16 bits | 2.04 | Low. Check the ends of the cues for noise or clicks. |
| Export the tavern waltz at 16 bits | 4.19 | Low. Check the beat across the repeat. |
| Share 12 duplicate sandstone cliff images | 3.57 | Medium. The image bytes and import settings match, but the art tools and tests expect a separate name for each direction. Update both together, then compare all cliff directions and both sizes. |

All 21 music files are uncompressed 24-bit stereo WAVs. Keeping the same 44-byte headers and dropping one of three bytes per sample saves 110,518,286 bytes. Use dither when converting to reduce distortion in quiet sounds. The recordings use the low bits, so this is a listening decision. Changing only Unity’s compression slider saves zero source bytes. Rows are rounded independently.

The cliff images are in `Art/Terrain/CliffStyles/Coursed`. For both regular and S76 sizes, the shading and mask images for west match east, and south and southwest match southeast. Share only these identical images, keeping the direction-specific colour patterns. Other identical files have different import records. Their savings are excluded.

## Things to leave alone

- **Large sheets and game density, 0 MB counted.** Each of the two large lobster boat rocking sheets holds multiple poses at the game’s 32 pixels per metre. Their 3,648 by 3,360 dimensions fit the 4,096 import limit. A smaller sheet could blur every pose. Terrain maps also carry height or ground information, so a large pixel count alone is a poor reason to shrink them.
- **Read/write texture copies, 0 MB of source savings.** 333 reachable PNGs allow the game to read pixels. Turning that off can save memory but can break uses such as seabed sampling. Check actual reads first.
- **Sheets outside the island’s references, 0 MB.** They are already absent from this count and other regions may need them.
- **Large boats and people, 0 MB counted.** The island scene links to boat definitions and their hulls, and shared character selection data pulls in models. Removing either could break a preview, a character choice or a fallback. Check those links before considering a smaller demo catalogue.

## The 40 largest files

The paths below start inside `Assets/_Project/`. The first 15 files alone account for 325.43 MB. The ranking uses the repository’s standalone island audit on tracked files with stored line endings and full sizes for large media.

| Rank | What it is | Bytes | File |
| ---: | --- | ---: | --- |
| 1 | Village music at sunrise | 36,378,992 | `Audio/Music/RegionThemes/StPetersVillage/st_peters_village_dawn.wav` |
| 2 | Village music during the day | 36,378,992 | `Audio/Music/RegionThemes/StPetersVillage/st_peters_village_day.wav` |
| 3 | Village music at sunset | 36,378,992 | `Audio/Music/RegionThemes/StPetersVillage/st_peters_village_dusk.wav` |
| 4 | Village music at night | 36,378,992 | `Audio/Music/RegionThemes/StPetersVillage/st_peters_village_night.wav` |
| 5 | Daytime lighthouse music | 21,827,414 | `Audio/Music/Score/LightStation/light_station_day.wav` |
| 6 | Nighttime lighthouse music | 21,827,414 | `Audio/Music/Score/LightStation/light_station_night.wav` |
| 7 | Music on the title screen | 21,827,414 | `Audio/Music/Score/Title/title_loop.wav` |
| 8 | Evening music at home | 14,551,622 | `Audio/Music/Score/Home/home_evening.wav` |
| 9 | Night music at home | 14,551,622 | `Audio/Music/Score/Home/home_night.wav` |
| 10 | Music for a breezy crossing | 14,551,622 | `Audio/Music/Score/Sea/sea_breeze.wav` |
| 11 | Music for calm water | 14,551,622 | `Audio/Music/Score/Sea/sea_calm.wav` |
| 12 | Music for rough water | 14,551,622 | `Audio/Music/Score/Sea/sea_rough.wav` |
| 13 | Shop music during opening hours | 14,551,622 | `Audio/Music/Score/Store/store_open.wav` |
| 14 | Quiet shop music | 14,551,622 | `Audio/Music/Score/Store/store_quiet.wav` |
| 15 | The tavern band’s repeating waltz | 12,567,314 | `Audio/Music/TavernWaltz/tavern_waltz_band_loop.wav` |
| 16 | 120-foot expedition yacht hull | 8,268,301 | `Data/Boats/HullMeshes/ExpeditionYacht120IsoHullMesh.asset` |
| 17 | Hubert model and movements (rig 12) | 5,866,462 | `Data/Characters/SkinNext/hubert_rig12.asset` |
| 18 | Basil model and movements (rig 12) | 5,845,091 | `Data/Characters/SkinNext/basil_rig12.asset` |
| 19 | Eileen Doiron model and movements (rig 12) | 5,781,627 | `Data/Characters/SkinNext/eileen_doiron_rig12.asset` |
| 20 | Monique Landry model and movements (rig 12) | 5,741,808 | `Data/Characters/SkinNext/monique_landry_rig12.asset` |
| 21 | Junior Poirier model and movements (rig 12) | 5,737,596 | `Data/Characters/SkinNext/junior_poirier_rig12.asset` |
| 22 | Raymond Poirier model and movements (rig 12) | 5,735,358 | `Data/Characters/SkinNext/raymond_poirier_rig12.asset` |
| 23 | Marguerite LeBlanc model and movements (rig 12) | 5,730,361 | `Data/Characters/SkinNext/marguerite_leblanc_rig12.asset` |
| 24 | Rose MacIsaac model and movements (rig 12) | 5,720,957 | `Data/Characters/SkinNext/rose_macisaac_rig12.asset` |
| 25 | Odile Marchand model and movements (rig 12) | 5,719,934 | `Data/Characters/SkinNext/odile_marchand_rig12.asset` |
| 26 | Bernadette Pitre model and movements (rig 12) | 5,716,826 | `Data/Characters/SkinNext/bernadette_pitre_rig12.asset` |
| 27 | Island scene, placed objects and their connections | 5,700,144 | `Scenes/StPeters.unity` |
| 28 | Aunt Ginny model and movements (rig 12) | 5,689,039 | `Data/Characters/SkinNext/aunt_ginny_rig12.asset` |
| 29 | Alban Doucet model and movements (rig 12) | 5,617,265 | `Data/Characters/SkinNext/alban_doucet_rig12.asset` |
| 30 | Lionel Cormier model and movements (rig 12) | 5,582,352 | `Data/Characters/SkinNext/lionel_cormier_rig12.asset` |
| 31 | Skybridge sport fishing boat hull | 4,967,851 | `Data/Boats/HullMeshes/SportFisherSkybridgeIsoHullMesh.asset` |
| 32 | 84-foot motor yacht hull | 3,830,140 | `Data/Boats/HullMeshes/MotorYacht84IsoHullMesh.asset` |
| 33 | Convertible sport fishing boat hull | 3,759,270 | `Data/Boats/HullMeshes/SportFisherConvertibleIsoHullMesh.asset` |
| 34 | Skipper model and movements | 3,416,755 | `Data/Characters/Skin/skipper.asset` |
| 35 | Armand Chiasson model and movements | 3,412,092 | `Data/Characters/Skin/armand_chiasson.asset` |
| 36 | Nan model and movements | 3,335,359 | `Data/Characters/Skin/nan.asset` |
| 37 | Rene Chiasson model and movements | 3,332,070 | `Data/Characters/Skin/rene_chiasson.asset` |
| 38 | Girl model and movements | 3,285,444 | `Data/Characters/Skin/girl.asset` |
| 39 | Packer model and movements | 3,285,154 | `Data/Characters/Skin/packer.asset` |
| 40 | Cutter model and movements | 3,278,974 | `Data/Characters/Skin/cutter.asset` |
