# Graphics PlayMode baseline

Main efa93fb9d023de5e129d9a1a788c2df6792b0c0f, Unity 6000.5.0f1, RTX 4060, Direct3D 12. No opt-in flags.

**1,788 default cases in 384 classes** across 17 completed batches including Audio. 1,607 passed, 44 failed and 137 skipped. The five reported cases also ran in a separate batch. The other 40 failures ran again by class in fresh editors. Of the 44 suite failures, 19 passed on retry and 25 failed again. One additional failure appeared only in the separate five-case batch.

The class filters also activated three NUnit Explicit cases inadvertently. CliffFaceMixPlatesPlayTests and CliffRoughEdgesPlatesPlayTests passed one each. WalkerFittingPlayTests.HousingRaster_SignedReadBeforeTheOneCorrection failed twice. The totals above exclude these three. Its historical failure is retained below for clarity.

The table is the pre-fix record. Flaky includes order sensitivity. A provisional game fault is a repeatable symptom whose in-game cause has yet to be isolated.

| # | Class and case | Suite / separate | Classification and evidence |
|---|---|---|---|
| 1 | `AshoreFigurePlatePlayTests.Ashore_InFrontOfAMooredMeshHull_DisplacedSea_StPetersNoon` | Failed / Failed | Game fault (provisional) — overlay or shadow pixels outside the figure. |
| 2 | `AshoreFigurePlatePlayTests.Ashore_UnderTheHeadLamp_StPetersNight` | Failed / Failed | Game fault (provisional) — overlay or shadow pixels outside the figure. |
| 3 | `AshoreFigurePlatePlayTests.Switch_BehindAYardFence_OffThenOn_StPetersNoon` | Failed / Passed | Flaky — passed on isolated retry. |
| 4 | `BoatLoadFeelPlayTests.ALadenBoat_IsSlowerSteadierAndSitsLower` | Failed / Passed | Flaky — passed on isolated retry. |
| 5 | `BuoyWaterlinePlatePlayTests.TheWaterlineWrapsEveryFloatAtRestInATroughAndOnACrest` | Failed / Failed | Outdated test — unprimed camera target changes pixels above the line, including with the arc off. |
| 6 | `CliffPxLookPlatePlayTests.NineMileCreek_TheEastRamp_AtNoonAndGoldenHour` | Failed / Failed | Outdated test — Nine Mile Creek has ledge cliffs instead of the named island segments. |
| 7 | `CliffPxLookPlatePlayTests.NineMileCreek_TheTallestEastWall_FromMorningToNight` | Failed / Failed | Outdated test — Nine Mile Creek has ledge cliffs instead of the named island segments. |
| 8 | `CliffPxLookPlatePlayTests.TheCloneCheck_NineMileCreek_TheCreekWalls_DayAndNoon` | Failed / Failed | Outdated test — Nine Mile Creek has ledge cliffs instead of the named island segments. |
| 9 | `CodLicenceAtTheCounterPlayTests.WalkUpToMarguerite_BrowseHerBook_BuyTheCodLicence_OwnedOnceAndDebitedItsPrice` | Failed / Passed | Flaky — passed on isolated retry. |
| 10 | `ContactShadePlatePlayTests.PropsOnGrassSandAndPlanksAtNoonDuskAndNight` | Failed / Failed | Outdated test — prop setup fails when adding contact shade. |
| 11 | `DeckGearPlatePlayTests.HerDeckGear_BeforeAndAfter_DayAndSunset` | Failed / Passed | Flaky — passed on isolated retry. Repeats after the previous stage resets the licence registry. |
| 12 | `DockLadderContactPlatePlayTests.NineMileCreekLadder_HighAndLow_BothWays` | Failed / Failed | Game fault (provisional) — same boarding frames lose pixels at both tides. |
| 13 | `DryFigureFeetPlayTests.DryFigure_AtTheWharfEdge_LosesNoBootPixels_ThroughAWaveCycle_AndAWaderKeepsHerLine` | Failed / Passed | Flaky — passed on isolated retry. |
| 14 | `FoamHistoryInitializationGpuTests.AbortedBeforeCallback_Retries_AbortedSubmissionNeverReady` | Failed / Passed | Flaky — passed on isolated retry. |
| 15 | `FoamHistoryInitializationGpuTests.FirstDeposit_BothHistories_Recurrence_Reallocation` | Failed / Passed | Flaky — passed on isolated retry. |
| 16 | `FoamHistoryInitializationGpuTests.PoisonAndOrder_NegativeControls` | Failed / Passed | Flaky — passed on isolated retry. |
| 17 | `FoamHistoryInitializationGpuTests.ProductionAllocation_Resize_TextureLoss_CameraIsolation` | Failed / Passed | Flaky — passed on isolated retry. |
| 18 | `FoamHistoryInitializationGpuTests.SubmissionFenceSanity` | Failed / Passed | Flaky — passed on isolated retry. |
| 19 | `FoamHistoryInitializationGpuTests.TwoCameras_InitializeIndependently` | Failed / Passed | Flaky — passed on isolated retry. |
| 20 | `PierHeadFigureFeetPlayTests.DryFigure_AtThePierHead_KeepsHerBoots_AndARiderAboardIsUnchanged` | Failed / Failed | Outdated test — search targets the former pier head. |
| 21 | `PlantRig5PlatePlayTests.EveryPageDrawsTheSameFromItsImportedMapsAsFromItsSourcePngs` | Failed / Failed | Outdated test — the clear background resolves to opaque alpha. Compare against the empty camera and check each opaque and clipped source texel. |
| 22 | `PlayerPotStacksPlatePlayTests.StPeters_HisWharfSpot_DryRun` | Failed / Failed | Game fault — occupied noon footprint at the player stack. |
| 23 | `SportFishersAndYachtsSailingPlatePlayTests.The120_BoardsTakesTheHelmAndSails` | Failed / Failed | Outdated test — assumes a repair gate on the first yacht and different save states on later runs. |
| 24 | `SportFishersAndYachtsSailingPlatePlayTests.The84_BoardsTakesTheHelmAndSails` | Failed / Failed | Outdated test — assumes a repair gate on the first yacht and different save states on later runs. |
| 25 | `StPetersMainBeachWalkPlayTests.TheCliffBlockers_CostAtThePlatePose` | Failed / Passed | Flaky — passed on isolated retry. |
| 26 | `TreePass4PlatePlayTests.StPeters_TheWoods_AtNoonGoldenHourAndNight` | Failed / Failed | Outdated test — framing no longer matches camera zoom. |
| 27 | `TreeTrunkShadePlatePlayTests.StPeters_TreesLoseTheRoundPool_ALampPostAmongShrubsIsUnchanged` | Failed / Failed | Outdated test — assumes every tree starts with the default pool setting. |
| 28 | `VillagerAnglerPlatePlayTests.Plate_BasilCastsIntoWater_HighWater_ALongCastAtMidWater_AndNoCastAtDeadLow` | Failed / Failed | Outdated test — Basil no longer occupies the fishing station at these scripted hours. |
| 29 | `VillagerAnglerPlatePlayTests.Plate_BasilFishesTheWharfHead_LineSplashFightAndFishInHand_StPeters1530` | Failed / Failed | Outdated test — Basil no longer occupies the fishing station at these scripted hours. |
| 30 | `VillagerAnglerPlatePlayTests.Plate_TheSurfacedFightAndTheLanding_ClearGoldenHour_HighWater` | Failed / Failed | Outdated test — Basil no longer occupies the fishing station at these scripted hours. |
| 31 | `VillagerCastColoursPlayTests.NineMileCreek_TheDressedVillagers_PaintTheirPersonColours_WithoutARefusal` | Failed / Passed | Flaky — passed on isolated retry. |
| 32 | `VillageReturnPlatePlayTests.StPeters_EveryPlacedRoom_ThroughItsDoor_AtNoonAndNight` | Failed / Failed | Outdated test — camera zoom and time budget assumptions need updating. |
| 33 | `VillageReturnPlatePlayTests.StPeters_TheHouses_AtNoonGoldenHourAndNight_InClearRainAndFog` | Failed / Failed | Outdated test — camera zoom and time budget assumptions need updating. |
| 34 | `VillagersAshorePlatePlayTests.Numbers_FrameTimeAndDrawCalls_StPetersNoon_OnAgainstOff` | Failed / Passed | Flaky — passed on isolated retry. |
| 35 | `VillagersAshorePlatePlayTests.Plate_TheCreeksTwoVillagers_RefusedHonestly_NineMileCreekNoon` | Failed / Passed | Flaky — passed on isolated retry. |
| 36 | `VillagersAshorePlatePlayTests.Plate_TheSwitchOffAgainstOn_OnTheSameFrame_StPetersNoon` | Failed / Passed | Flaky — passed on isolated retry. |
| 37 | `VillagersAshorePlatePlayTests.Plate_TheWharfWithItsVillagers_StPetersDawn` | Failed / Passed | Flaky — passed on isolated retry. |
| 38 | `VillagersAshorePlatePlayTests.Plate_TheWharfWithItsVillagers_StPetersNoon` | Failed / Passed | Flaky — passed on isolated retry. |
| 39 | `VillagersAshorePlatePlayTests.Plate_TwoOfOneSkinIdlingSideBySide_NotInStep_StPetersNoon` | Failed / Failed | Outdated test — retry reached the idle comparison with Junior doing a toss. |
| 40 | `VisitorsLooseEndsPlayTests.AtTheBarHead_WhenTheSkiffLands_NoVisitorIsDrawnOutOfNothingInView` | Failed / Passed | Flaky — passed on isolated retry. |
| 41 | `WakeCentrePhotographPlayTests.TheCape_UnderWay_PhotographsHowFarTheWakeLiftsTheWater` | Passed / Failed | Flaky — lift correlation 0.498 isolated, 0.982 in the suite. Shipped dial 0.978 and 0.981. |
| 42 | `WakeCentrePhotographPlayTests.V24_AuthoredIntroRoute_RenderedSternThroughScriptedTurns` | Failed / Failed | Outdated test — the sea hop leaves the home boat pending. |
| 43 | `WakeCentrePhotographPlayTests.V24_Cape_ContinuousAccelerationDecelerationAndRest` | Failed / Failed | Outdated test — counts bow contact as stern foam. Offset is one hull length along and half a beam across. |
| 44 | `WalkerFittingPlayTests.HousingRaster_SignedReadBeforeTheOneCorrection` | Explicit / Failed | Outdated test — explicitly requests the historical pre-correction housing. |
| 45 | `WalkerFittingPlayTests.TheLightLeavesTheLens_EveryMeshClipEveryFacing` | Failed / Failed | Game fault (provisional) — lens alignment varies with pose. |
| 46 | `WharfBuildingPass2PlatePlayTests.StPeters_TheCanneryAndGinnysSheds_AtNoonGoldenHourAndNight` | Failed / Failed | Outdated test — the tavern street also uses the woodshed sheet. |

## Follow-up on the same main

The original checkout contained only the baseline document commit during the extra checks. All gameplay, data and tests matched `efa93fb9d023de5e129d9a1a788c2df6792b0c0f`. Two fresh D3D12 runs of the two PlayMode classes below explicitly enabled only the requested vehicle proof (`HH_SHADOWS_B_PLATES=1`). These runs and the EditMode checks are separate from the default totals.

| Class | Passed / failed / skipped per run | Diagnosis |
|---|---|---|
| ForkLiftPoseTests | 32 / 0 / 0 twice on D3D12, 32 / 0 / 0 on Null | Could not reproduce the reported six failures here. Both machines at all three heights cleared their property blocks. Left the assertion intact. |
| VehicleSunShadowPlayTests | 2 / 1 / 0 twice with proof enabled, 2 / 0 / 1 by default | Outdated fixture. ProofFrames_OffOn reaches the first road tile. The second selection fails at line 258 after reserving the truck site. |
| DeckGearPlatePlayTests | 1 / 1 / 0 twice | Order-sensitive fixture. Nine Mile Creek passed first each time. St Peters passed by itself but follows a stage reset in the pair and finds no licence service. |
| BuoyWaterlinePlatePlayTests | Two failures of the waterline case across suite and retry | The resting StbdNun changes 5,998 pixels above its line. Prime the render target before comparing the arc shutters. |
| AshoreFigurePlatePlayTests | Two repeat failures and one fence failure that passed alone | See cases 1–3. The separate reflection and independent shadow silhouettes need matching control frames. |

`VehicleSunShadowPlayTests.ProofFrames_OffOn` returned the same message twice.

~~~text
A separated road tile must exist in the banked scene.
  Expected: True
  But was:  False
~~~

## Wake regression and the wharf

In the two-case D3D12 comparison, the first parent of #1098 (`88f37b910a057e422b6fd2e7c251ca38e13a1acf`) passed both tests at r = 0.983. The merge (`2a65bee8b1c1bacb39dc618cb2341d773b315700`) gave r = 0.370 and 1.542487 m across, about 12.8 m along. The old manifests could not resolve offline, so this pair used the same cached baseline package manifests in both checkouts. Both sides of the later swell change #1895 failed the ramp and lift in these runs (r = 0.284 before, 0.479 after). The lift is sensitive to image content, so these are observations from matched runs, not evidence of a deterministic lift regression.

#1098 alternates contact stamps with stern deposits. The test treated a bow stamp as a misplaced stern deposit. The photographs show more outboard flecks and a wider, straight white streak after #1098. There is no displaced wake stripe matching the measured offset. The recent ramp shows little trail on either side of #1895. The density and extent of the wake need visual review. No water tuning changed.

Dougie occupies the old player stack footprint at noon. The data now puts the same forty pots at (226, 2.5) on the extension, clear of the path. The dry run still checks the footprint against the villagers and now frames the actual stack.

## Integration check

The recorded baseline stays at `efa93fb9`. The integration target includes `89ba02b8e435f0eef737ec87c27732dca3ba7028` (weather attire, carrying and tavern step shadow). Keep the following checks separate from the baseline counts.

* Run both EditMode guard lists with graphics and on the Null device, including the forklift checks. Check test counts by class.
* Repeat the changed PlayMode classes and every default failure on both devices. Split the wake fixture by method to keep scene loads bounded. Run the four sailing cases in their own editor because the test observes cold boot and reset state.
* Enable the requested vehicle shadow proof only for its graphics batch. Keep the other plate switches off. A graphics-only skip on Null gives no visual verdict.
* Compare the ashore and ladder cases in particular. The incoming changes supply their own new camera controls. Preserve the old failure messages below for comparison.

## Failure messages

### 1. AshoreFigurePlatePlayTests.Ashore_InFrontOfAMooredMeshHull_DisplacedSea_StPetersNoon

Batch base1

~~~text
[ashore-figure-plates] 5-north-hull-stpeters-noon: 2 claim(s) FAILED on the plate's own pixels —
2 overlay keeps her pixels | 5-north-hull-stpeters-noon | FAIL | overlay px off her id (dilated 1) 15, (dilated 2) 9 (INFO); her id px outside the overlay quad (x:557, y:359, width:86, height:120) (+1 px) 0; overlay covers 520 of her 520 id px (INFO)
3 lamp shadow/resolve      | 5-north-hull-stpeters-noon | FAIL | the picture moved outside her with her id; DAY; outside her (dilated 3): darker 30, lighter 0 (INFO: a hole in a hull's shadow), changed 30; darker at dilate 1 33 (INFO); other ids in the frame [5,20,21,22,32], her px over another id 0; 0 hull(s) decide the lamp shadow — hull 'VehicleVisual' id 1: caster valid, her id px in its rect 0, shadow lamp in reach none; hull 'VehicleVisual' id 17: caster valid, her id px in its rect 0, shadow lamp in reach none; hull 'FishingBoatVisual' id 22: caster valid, her id px in its rect 520, shadow lamp in reach none; hull 'FishingBoatVisual' id 24: caster valid, her id px in its rect 0, shadow lamp in reach 'lanternPost_2' 3.5 m; hull 'VehicleVisual' id 25: caster valid, her id px in its rect 0, shadow lamp in reach none; hull 'FishingBoatVisual' id 30: caster valid, her id px in its rect 0, shadow lamp in reach none
~~~

Separate run

~~~text
[ashore-figure-plates] 5-north-hull-stpeters-noon: 2 claim(s) FAILED on the plate's own pixels —
2 overlay keeps her pixels | 5-north-hull-stpeters-noon | FAIL | overlay px off her id (dilated 1) 19, (dilated 2) 12 (INFO); her id px outside the overlay quad (x:557, y:359, width:86, height:120) (+1 px) 0; overlay covers 520 of her 520 id px (INFO)
3 lamp shadow/resolve      | 5-north-hull-stpeters-noon | FAIL | the picture moved outside her with her id; DAY; outside her (dilated 3): darker 30, lighter 0 (INFO: a hole in a hull's shadow), changed 30; darker at dilate 1 38 (INFO); other ids in the frame [27,28,31,33,34], her px over another id 0; 0 hull(s) decide the lamp shadow — hull 'VehicleVisual' id 1: caster valid, her id px in its rect 0, shadow lamp in reach none; hull 'VehicleVisual' id 2: caster valid, her id px in its rect 0, shadow lamp in reach none; hull 'VehicleVisual' id 3: caster valid, her id px in its rect 0, shadow lamp in reach none; hull 'FishingBoatVisual' id 4: caster valid, her id px in its rect 0, shadow lamp in reach none; hull 'FishingBoatVisual' id 17: caster valid, her id px in its rect 0, shadow lamp in reach 'lanternPost_2' 3.5 m; hull 'FishingBoatVisual' id 33: caster valid, her id px in its rect 520, shadow lamp in reach none
~~~

### 2. AshoreFigurePlatePlayTests.Ashore_UnderTheHeadLamp_StPetersNight

Batch base1

~~~text
[ashore-figure-plates] 3-headlamp-stpeters-night: 1 claim(s) FAILED on the plate's own pixels —
3 lamp shadow/resolve      | 3-headlamp-stpeters-night | FAIL | a lamp shadow grew with her id; NIGHT; outside her (dilated 3): darker 27, lighter 0 (INFO: a hole in a hull's shadow), changed 27; darker at dilate 1 27 (INFO); other ids in the frame [], her px over another id 0; 0 hull(s) decide the lamp shadow — hull 'FishingBoatVisual' id 17: caster valid, her id px in its rect 0, shadow lamp in reach 'lanternPost_2' 2.4 m; hull 'VehicleVisual' id 24: caster valid, her id px in its rect 0, shadow lamp in reach none; hull 'VehicleVisual' id 30: caster valid, her id px in its rect 0, shadow lamp in reach none; hull 'FishingBoatVisual' id 108: caster valid, her id px in its rect 0, shadow lamp in reach none; hull 'VehicleVisual' id 109: caster valid, her id px in its rect 0, shadow lamp in reach none
~~~

Separate run

~~~text
[ashore-figure-plates] 3-headlamp-stpeters-night: 1 claim(s) FAILED on the plate's own pixels —
3 lamp shadow/resolve      | 3-headlamp-stpeters-night | FAIL | a lamp shadow grew with her id; NIGHT; outside her (dilated 3): darker 23, lighter 0 (INFO: a hole in a hull's shadow), changed 23; darker at dilate 1 23 (INFO); other ids in the frame [], her px over another id 0; 0 hull(s) decide the lamp shadow — hull 'FishingBoatVisual' id 3: caster valid, her id px in its rect 0, shadow lamp in reach 'lanternPost_2' 2.4 m; hull 'VehicleVisual' id 4: caster valid, her id px in its rect 0, shadow lamp in reach none; hull 'VehicleVisual' id 17: caster valid, her id px in its rect 0, shadow lamp in reach none; hull 'VehicleVisual' id 23: caster valid, her id px in its rect 0, shadow lamp in reach none; hull 'FishingBoatVisual' id 24: caster valid, her id px in its rect 0, shadow lamp in reach none
~~~

### 3. AshoreFigurePlatePlayTests.Switch_BehindAYardFence_OffThenOn_StPetersNoon

Batch base1

~~~text
[ashore-figure-plates] s3-switch-behind-fence-stpeters-noon: 1 claim(s) FAILED on the plate's own pixels —
S-e fence stays in front   | s3-switch-behind-fence-stpeters-noon | FAIL | 75 fence piece(s); fence px where her sprite and mesh differ behind it 40; fence px that changed OFF -> ON 3
~~~

### 4. BoatLoadFeelPlayTests.ALadenBoat_IsSlowerSteadierAndSitsLower

Batch base1

~~~text
LOBSTER BOAT 25 TRAPS shows less hull above the flat sea than LOBSTER BOAT 0 TRAPS
  Expected: less than 10.0f
  But was:  11.0f
~~~

### 5. BuoyWaterlinePlatePlayTests.TheWaterlineWrapsEveryFloatAtRestInATroughAndOnACrest

Batch base2

~~~text
StbdNun (rest): the arc changed 5998 px ABOVE the float line
  Expected: 0
  But was:  5998
~~~

### 6. CliffPxLookPlatePlayTests.NineMileCreek_TheEastRamp_AtNoonAndGoldenHour

Batch base2

~~~text
n3-nmc-east-ramp: no cliff wall named CliffWall_Cliff_E_ramp_031 in NineMileCreek, so the station's subject is gone (was the region rebuilt?).
  Expected: not null
  But was:  null
~~~

### 7. CliffPxLookPlatePlayTests.NineMileCreek_TheTallestEastWall_FromMorningToNight

Batch base2

~~~text
n1-nmc-east-wall-brow: no cliff wall named CliffWall_Cliff_E_steep_040 in NineMileCreek, so the station's subject is gone (was the region rebuilt?).
  Expected: not null
  But was:  null
~~~

### 8. CliffPxLookPlatePlayTests.TheCloneCheck_NineMileCreek_TheCreekWalls_DayAndNoon

Batch base2

~~~text
n1-nmc-east-wall-brow: no cliff wall named CliffWall_Cliff_E_steep_040 in NineMileCreek, so the station's subject is gone (was the region rebuilt?).
  Expected: not null
  But was:  null
~~~

### 9. CodLicenceAtTheCounterPlayTests.WalkUpToMarguerite_BrowseHerBook_BuyTheCodLicence_OwnedOnceAndDebitedItsPrice

Batch base2

~~~text
System.NullReferenceException : Object reference not set to an instance of an object
~~~

### 10. ContactShadePlatePlayTests.PropsOnGrassSandAndPlanksAtNoonDuskAndNight

Batch base2

~~~text
System.NullReferenceException : Object reference not set to an instance of an object
~~~

### 11. DeckGearPlatePlayTests.HerDeckGear_BeforeAndAfter_DayAndSunset

Batch base3

~~~text
no licence service in the scene
  Expected: not null
  But was:  null
~~~

### 12. DockLadderContactPlatePlayTests.NineMileCreekLadder_HighAndLow_BothWays

Batch base3

~~~text
water 2.2, Boarding, seq 56, post -1: zero-loss mismatch 24
water 2.2, Boarding, seq 57, post -1: zero-loss mismatch 24
water 2.2, Boarding, seq 58, post -1: zero-loss mismatch 24
water -2.2, Boarding, seq 197, post -1: zero-loss mismatch 303
water -2.2, Boarding, seq 198, post -1: zero-loss mismatch 210
water -2.2, Boarding, seq 199, post -1: zero-loss mismatch 182
water -2.2, Boarding, seq 200, post -1: zero-loss mismatch 185
water -2.2, Boarding, seq 201, post -1: zero-loss mismatch 155
water -2.2, Boarding, seq 202, post -1: zero-loss mismatch 149
water -2.2, Boarding, seq 203, post -1: zero-loss mismatch 185
water -2.2, Boarding, seq 204, post -1: zero-loss mismatch 138
water -2.2, Boarding, seq 205, post -1: zero-loss mismatch 125
  Expected: <empty>
  But was:  < "water 2.2, Boarding, seq 56, post -1: zero-loss mismatch 24", "water 2.2, Boarding, seq 57, post -1: zero-loss mismatch 24", "water 2.2, Boarding, seq 58, post -1: zero-loss mismatch 24", "water -2.2, Boarding, seq 197, post -1: zero-loss mismatch 303", "water -2.2, Boarding, seq 198, post -1: zero-loss mismatch 210", "water -2.2, Boarding, seq 199, post -1: zero-loss mismatch 182", "water -2.2, Boarding, seq 200, post -1: zero-loss mismatch 185", "water -2.2, Boarding, seq 201, post -1: zero-loss mismatch 155", "water -2.2, Boarding, seq 202, post -1: zero-loss mismatch 149", "water -2.2, Boarding, seq 203, post -1: zero-loss mismatch 185"... >
~~~

Separate run

~~~text
water 2.2, Boarding, seq 56, post -1: zero-loss mismatch 24
water 2.2, Boarding, seq 57, post -1: zero-loss mismatch 24
water 2.2, Boarding, seq 58, post -1: zero-loss mismatch 24
water -2.2, Boarding, seq 197, post -1: zero-loss mismatch 297
water -2.2, Boarding, seq 198, post -1: zero-loss mismatch 213
water -2.2, Boarding, seq 199, post -1: zero-loss mismatch 167
water -2.2, Boarding, seq 200, post -1: zero-loss mismatch 172
water -2.2, Boarding, seq 201, post -1: zero-loss mismatch 139
water -2.2, Boarding, seq 202, post -1: zero-loss mismatch 147
water -2.2, Boarding, seq 203, post -1: zero-loss mismatch 169
water -2.2, Boarding, seq 204, post -1: zero-loss mismatch 146
water -2.2, Boarding, seq 205, post -1: zero-loss mismatch 133
  Expected: <empty>
  But was:  < "water 2.2, Boarding, seq 56, post -1: zero-loss mismatch 24", "water 2.2, Boarding, seq 57, post -1: zero-loss mismatch 24", "water 2.2, Boarding, seq 58, post -1: zero-loss mismatch 24", "water -2.2, Boarding, seq 197, post -1: zero-loss mismatch 297", "water -2.2, Boarding, seq 198, post -1: zero-loss mismatch 213", "water -2.2, Boarding, seq 199, post -1: zero-loss mismatch 167", "water -2.2, Boarding, seq 200, post -1: zero-loss mismatch 172", "water -2.2, Boarding, seq 201, post -1: zero-loss mismatch 139", "water -2.2, Boarding, seq 202, post -1: zero-loss mismatch 147", "water -2.2, Boarding, seq 203, post -1: zero-loss mismatch 169"... >
~~~

### 13. DryFigureFeetPlayTests.DryFigure_AtTheWharfEdge_LosesNoBootPixels_ThroughAWaveCycle_AndAWaderKeepsHerLine

Batch base3

~~~text
Timeout value of 180000 ms was exceeded. If this is intended, increase the timeout value using a TimeoutAttribute.
~~~

### 14. FoamHistoryInitializationGpuTests.AbortedBeforeCallback_Retries_AbortedSubmissionNeverReady

Batch base3

~~~text
TearDown : UnityEngine.MissingReferenceException : The object of type 'UnityEngine.GameObject' has been destroyed but you are still trying to access it.
Your script should either check if it is null or you should not destroy the object.
~~~

### 15. FoamHistoryInitializationGpuTests.FirstDeposit_BothHistories_Recurrence_Reallocation

Batch base3

~~~text
TearDown : UnityEngine.MissingReferenceException : The object of type 'UnityEngine.GameObject' has been destroyed but you are still trying to access it.
Your script should either check if it is null or you should not destroy the object.
~~~

### 16. FoamHistoryInitializationGpuTests.PoisonAndOrder_NegativeControls

Batch base3

~~~text
TearDown : UnityEngine.MissingReferenceException : The object of type 'UnityEngine.GameObject' has been destroyed but you are still trying to access it.
Your script should either check if it is null or you should not destroy the object.
~~~

### 17. FoamHistoryInitializationGpuTests.ProductionAllocation_Resize_TextureLoss_CameraIsolation

Batch base3

~~~text
TearDown : UnityEngine.MissingReferenceException : The object of type 'UnityEngine.GameObject' has been destroyed but you are still trying to access it.
Your script should either check if it is null or you should not destroy the object.
~~~

### 18. FoamHistoryInitializationGpuTests.SubmissionFenceSanity

Batch base3

~~~text
TearDown : UnityEngine.MissingReferenceException : The object of type 'UnityEngine.GameObject' has been destroyed but you are still trying to access it.
Your script should either check if it is null or you should not destroy the object.
~~~

### 19. FoamHistoryInitializationGpuTests.TwoCameras_InitializeIndependently

Batch base3

~~~text
TearDown : UnityEngine.MissingReferenceException : The object of type 'UnityEngine.GameObject' has been destroyed but you are still trying to access it.
Your script should either check if it is null or you should not destroy the object.
~~~

### 20. PierHeadFigureFeetPlayTests.DryFigure_AtThePierHead_KeepsHerBoots_AndARiderAboardIsUnchanged

Batch base8

~~~text
[pier-head-figure-feet-plates] no mesh hull lies near the pier head: nothing to measure against
  Expected: greater than 0
  But was:  0
~~~

### 21. PlantRig5PlatePlayTests.EveryPageDrawsTheSameFromItsImportedMapsAsFromItsSourcePngs

Batch base8

~~~text
pages whose draw does not cover their own albedo
  Expected: <empty>
  But was:  < "page-0-LowbushBlueberry_0.png", "page-1-LowbushBlueberry_0.png", "page-2-LowbushBlueberry_0.png", "page-0-SheepLaurel_0.png", "page-1-SheepLaurel_0.png", "page-2-SheepLaurel_0.png", "page-0-Rhodora_0.png", "page-1-Rhodora_0.png", "page-2-Rhodora_0.png", "page-0-BlackHuckleberry_0.png"... >
~~~

### 22. PlayerPotStacksPlatePlayTests.StPeters_HisWharfSpot_DryRun

Batch wharf

~~~text
spot.stp_wharf_player: on something standing on the wharf
  Expected: null
  But was:  "on something standing on the wharf"
~~~

### 23. SportFishersAndYachtsSailingPlatePlayTests.The120_BoardsTakesTheHelmAndSails

Batch base10

~~~text
the first hull must meet the live save as owned, unrepaired and unboardable
  Expected: True
  But was:  False
~~~

### 24. SportFishersAndYachtsSailingPlatePlayTests.The84_BoardsTakesTheHelmAndSails

Batch base10

~~~text
Expected: True
  But was:  False
~~~

### 25. StPetersMainBeachWalkPlayTests.TheCliffBlockers_CostAtThePlatePose

Batch base10

~~~text
the cliff blockers at the board's plate pose 2-the-sand-to-the-water ((10.00, -72.00)), noon: 210 of 210 chunks carry one, 877 PolygonCollider2D quads in all; frame median with them 18.38 ms [14.782, 24.267, 16.091], without 17.367 ms [15, 20.728, 16.372]; difference +1.013 ms (budget 0.2 ms); 3 interleaved rounds of 240 frames, vsync off
  Expected: less than or equal to 0.200000003f
  But was:  1.01323318f
~~~

### 26. TreePass4PlatePlayTests.StPeters_TheWoods_AtNoonGoldenHourAndNight

Batch base11

~~~text
the camera frames 16.875 m tall, not 8.4375 m.
  Expected: 8.4375d +/- 0.0099999997764825821d
  But was:  16.875d
~~~

### 27. TreeTrunkShadePlatePlayTests.StPeters_TreesLoseTheRoundPool_ALampPostAmongShrubsIsUnchanged

Batch base11

~~~text
StPeters: every baked tree had the default pool flag and the rule moves it to the trunk foot
  Expected: 261
  But was:  260
~~~

### 28. VillagerAnglerPlatePlayTests.Plate_BasilCastsIntoWater_HighWater_ALongCastAtMidWater_AndNoCastAtDeadLow

Batch base11

~~~text
Basil is not fishing at 15.50 h: block 3, walking True, at (131.46, 1.27), shelter Outdoors
  Expected: not null
  But was:  null
~~~

### 29. VillagerAnglerPlatePlayTests.Plate_BasilFishesTheWharfHead_LineSplashFightAndFishInHand_StPeters1530

Batch base11

~~~text
Basil is not fishing at 15.50 h: block 3, walking True, at (131.46, 1.27), shelter Outdoors
  Expected: not null
  But was:  null
~~~

### 30. VillagerAnglerPlatePlayTests.Plate_TheSurfacedFightAndTheLanding_ClearGoldenHour_HighWater

Batch base11

~~~text
Basil is not fishing at 18.50 h: block 3, walking False, at (-5.83, 9.49), shelter InsideDestination
  Expected: not null
  But was:  null
~~~

### 31. VillagerCastColoursPlayTests.NineMileCreek_TheDressedVillagers_PaintTheirPersonColours_WithoutARefusal

Batch base11

~~~text
a villager's person colours never painted
NineMileCreek on Direct3D12
WendellArsenault: figure charskin.wendell_arsenault_rig12, no person colours
HectorBernard: figure charskin.hector_bernard_rig12, no person colours
LionelCormier: figure not built, person colours painted False, refused False
BernadettePitre: figure not built, no person colours
LionelCormier, player beside: figure not built, painted False, refused False
0 of 1 painted

  Expected: 1
  But was:  0
~~~

### 32. VillageReturnPlatePlayTests.StPeters_EveryPlacedRoom_ThroughItsDoor_AtNoonAndNight

Batch base11

~~~text
the camera frames 8.438 m tall, not the 16.875 m asked for.
  Expected: 16.875d +/- 0.16874999622814357d
  But was:  8.4375d
~~~

### 33. VillageReturnPlatePlayTests.StPeters_TheHouses_AtNoonGoldenHourAndNight_InClearRainAndFog

Batch base11

~~~text
Timeout value of 180000 ms was exceeded. If this is intended, increase the timeout value using a TimeoutAttribute.
~~~

### 34. VillagersAshorePlatePlayTests.Numbers_FrameTimeAndDrawCalls_StPetersNoon_OnAgainstOff

Batch base11

~~~text
harness: the game's camera follows 'Player', not the plate's anchor
  Expected string length 11 but was 6. Strings differ at index 3.
  Expected: "PlateAnchor"
  But was:  "Player"
  --------------^
~~~

### 35. VillagersAshorePlatePlayTests.Plate_TheCreeksTwoVillagers_RefusedHonestly_NineMileCreekNoon

Batch base11

~~~text
harness: the game's camera follows 'Player', not the plate's anchor
  Expected string length 11 but was 6. Strings differ at index 3.
  Expected: "PlateAnchor"
  But was:  "Player"
  --------------^
~~~

### 36. VillagersAshorePlatePlayTests.Plate_TheSwitchOffAgainstOn_OnTheSameFrame_StPetersNoon

Batch base11

~~~text
harness: the game's camera follows 'Player', not the plate's anchor
  Expected string length 11 but was 6. Strings differ at index 3.
  Expected: "PlateAnchor"
  But was:  "Player"
  --------------^
~~~

### 37. VillagersAshorePlatePlayTests.Plate_TheWharfWithItsVillagers_StPetersDawn

Batch base11

~~~text
harness: the game's camera follows 'Player', not the plate's anchor
  Expected string length 11 but was 6. Strings differ at index 3.
  Expected: "PlateAnchor"
  But was:  "Player"
  --------------^
~~~

### 38. VillagersAshorePlatePlayTests.Plate_TheWharfWithItsVillagers_StPetersNoon

Batch base11

~~~text
harness: the game's camera follows 'Player', not the plate's anchor
  Expected string length 11 but was 6. Strings differ at index 3.
  Expected: "PlateAnchor"
  But was:  "Player"
  --------------^
~~~

### 39. VillagersAshorePlatePlayTests.Plate_TwoOfOneSkinIdlingSideBySide_NotInStep_StPetersNoon

Batch base11

~~~text
JuniorPoirier is not idling: JuniorPoirier (npc.junior_poirier, skin 'charskin.basil_rig12', heading 180.0°) at (1.88, 6.53), IN FRAME at viewport (0.520, 0.500): her MESH, facet id 131, 'toss' frame 7 (asked 7; (worldSeed, gameTime) and her key give -1), yaw -180.0°, overlay layer 0 order 1176; sprite enabled, forceRenderingOff True, layer 0 order 1176
  String lengths are both 4. Strings differ at index 0.
  Expected: "idle"
  But was:  "toss"
  -----------^
~~~

Separate run

~~~text
JuniorPoirier is not idling: JuniorPoirier (npc.junior_poirier, skin 'charskin.basil_rig12', heading 180.0°) at (1.88, 6.53), IN FRAME at viewport (0.519, 0.500): her MESH, facet id 28, 'toss' frame 7 (asked 7; (worldSeed, gameTime) and her key give -1), yaw -180.0°, overlay layer 0 order 1176; sprite enabled, forceRenderingOff True, layer 0 order 1176
  String lengths are both 4. Strings differ at index 0.
  Expected: "idle"
  But was:  "toss"
  -----------^
~~~

### 40. VisitorsLooseEndsPlayTests.AtTheBarHead_WhenTheSkiffLands_NoVisitorIsDrawnOutOfNothingInView

Batch base12

~~~text
the bar head is not in view from where he stands
  Expected: True
  But was:  False
~~~

### 41. WakeCentrePhotographPlayTests.TheCape_UnderWay_PhotographsHowFarTheWakeLiftsTheWater

Batch spot

~~~text
cape: the measured elevation profile and the C# twin's prediction correlate at r = 0.498 over 16 samples. The water moves, but not as the hull's own Kelvin train: an unrooted, wrong-signed or undecayed lift looks exactly like this.
  Expected: greater than 0.5f
  But was:  0.498351246f
~~~

### 42. WakeCentrePhotographPlayTests.V24_AuthoredIntroRoute_RenderedSternThroughScriptedTurns

Batch wake3

~~~text
System.NullReferenceException : Object reference not set to an instance of an object
~~~

### 43. WakeCentrePhotographPlayTests.V24_Cape_ContinuousAccelerationDecelerationAndRest

Batch wake3

~~~text
The water must draw new foam on her track. ramp: samples=731 deposits=368 maxPose=0.000031m swell: across=1.542487m along=12.799990m; with her stern wave: across=1.542487m along=12.799990m (dial 0.250m/20.0m from 2 water material(s)); other hulls' waves at birth=0.0002m; unfixed (f5583fb3) across=0.9473m at |tide rise| up to 0.9471m
  Expected: less than or equal to 0.0625f
  But was:  1.54248679f
~~~

### 44. WalkerFittingPlayTests.HousingRaster_SignedReadBeforeTheOneCorrection

Batch base12

~~~text
signed housing errors must be constant before the one correction
  Expected: True
  But was:  False
~~~

### 45. WalkerFittingPlayTests.TheLightLeavesTheLens_EveryMeshClipEveryFacing

Batch base12

~~~text
the lens never drops below his eye line: pickShell/4/4
  Expected: greater than or equal to 0.0f
  But was:  -1.0f
~~~

### 46. WharfBuildingPass2PlatePlayTests.StPeters_TheCanneryAndGinnysSheds_AtNoonGoldenHourAndNight

Batch wharf

~~~text
each wharf-rig row of the contract must be placed in St Peters exactly once
  Expected: equivalent to < "ginnyWoodshed", "ginnyNetStore", "ginnyLeanTo", "stPetersCannery" >
  But was:  < "ginnyWoodshed", "ginnyWoodshed", "ginnyLeanTo", "ginnyNetStore", "stPetersCannery" >
~~~

Separate run

~~~text
each wharf-rig row of the contract must be placed in St Peters exactly once
  Expected: equivalent to < "ginnyWoodshed", "ginnyNetStore", "ginnyLeanTo", "stPetersCannery" >
  But was:  < "ginnyLeanTo", "ginnyWoodshed", "ginnyWoodshed", "stPetersCannery", "ginnyNetStore" >
~~~
