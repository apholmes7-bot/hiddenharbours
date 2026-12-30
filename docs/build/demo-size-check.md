# Island week size check, Windows x64

The lossless LZ4HC option gave the smallest install and ZIP on Unity 6000.5.0f1. Select `-Demo -Compression Lz4HC` on the Windows packaging script. Compression remains an explicit choice.

| Release | Installed bytes | ZIP bytes | Files |
|---|---:|---:|---:|
| [Original](demo-baseline.md) | 2,292,553,304 | 200,118,996 | 417 |
| Filtered, uncompressed | 1,711,805,301 | 185,126,753 | 215 |
| Filtered, LZ4HC | 282,043,209 | 177,477,212 | 205 |

All three ZIPs use .NET Optimal on player files only, excluding developer reports and Burst debug data. File lengths sum to each Unity report total. Filtering removed 580,748,003 installed bytes before compression. The small download difference reflects how well blank sprite space compresses even in an ordinary ZIP.

Both filtered builds ran on e78eeea8878cb21a568c9fb783058fb20e5cbad8 with separate product names, zero errors and 21 warnings each. Their [payload](demo-payload.md) inventories match byte for byte. Of 7,601 nonempty baseline paths, 7,148 remain. No new path appeared. The only scenes are St Peters and East Water. No roads ship. All 163 audio paths remain and the 63,035,360-byte streamed audio file matches the original SHA256. The night theme stays streamed Vorbis at quality 0.7. The far surf clip keeps PCM. No sprite or terrain importer changed.

## What was exercised

A diagnostic copy of the LZ4HC player used the player's own App compilation with a temporary capture component. It invoked the New Game button, committed two traits and rode the opening boat from East Water. It accelerated the approach, observed the fallback tie-up and used the step ashore action. It placed the walker outside each door independently. Held walk input took the character across the shop and tavern thresholds. The probe sought to 22:00 for the night view. Continue with an isolated day-seven fixture led to Ginny's two lines and both completion flags. The probe observed nonzero mixer output during gameplay and no visible material with an unsupported or error shader in its samples. It is absent from the shipping files.

These checks do not cover a continuous walk from the pier, physical keyboard operation or playing every day. On this main revision the closing card paragraphs collide at 960 by 540. The separate ending changes are outside the packaging branch. At the general store a shelf hides the character until the player moves sideways. The street at night is very dark.

## Regression checks

Use the normal isolated Unity runner with the following filters. Confirm that each fixture has results. The editor checks cover both the source budget and the packed-path rules, while the packaging command performs the actual post-build check. Run PlayMode with graphics and again with -nographics. The camera assertion needs a graphics device.

~~~text
-testPlatform EditMode -testFilter "AnchorContentValidationTests;BiteContentValidationTests;BucketNotPailContentValidationTests;BuyCatalogTests;CampaignBarrierContentValidationTests;CatalogBookTests;CharacterIsoSheetSliceTests;CharacterWardrobeContentTests;ChatterContentValidationTests;ContentValidationTests;ConversationContentValidationTests;DeckContainerContentValidationTests;DeckGearContentValidationTests;DeckWorkContentValidationTests;DefIdentityContractTests;DefIdentityLedgerTests;DemoBuildTests;DemoContentClosureTests;DemoWeekTests;DialogueVoiceCatalogTests;FarmContentValidationTests;FishSchoolDensityContentValidationTests;FlowerCatalogTests;FoodContentValidationTests;FuelStationContentValidationTests;GameConfigAssetCoverageTests;GiftContentValidationTests;GoodsContentValidationTests;HandShareContentValidationTests;HeronViewCatalogTests;IdleFidgetContentValidationTests;InnerVoiceContentValidationTests;IslandSupplyContentValidationTests;LivingFishContentValidationTests;ModuleBoundaryTests;NmcH7ContentValidationTests;NpcContentValidationTests;OnePlayerAssumptionTests;PlantRig5CatalogTests;PlayerTextContentValidationTests;PotOfferContentValidationTests;QuestContentValidationTests;RecipeContentValidationTests;RegionSeamAuditTests;RelationshipContentValidationTests;RigCatalogAssemblyTests;RoutineCatalogTests;SpriteRectContentValidationTests;StoreWiringTests;StPetersContentValidationTests;StPetersCrossingDoorTests;TideModelTests;TraitContentValidationTests;TrapKitContentValidationTests;TrawlContentValidationTests"
-testPlatform PlayMode -testFilter "DialogueCatalogHoldPlayTests;ArrivalAtSeaPlayTests;ArrivalOpeningPlayTests;InteriorTravelPlayTests;StoryGatePlayTests;EastWaterSailPlayTests;ShellBootPlayTests;CharacterCreatorOpeningPlayTests;StorePurchasesSavedPlayTests;StPetersBuildingWalkInPlayTests"
~~~
