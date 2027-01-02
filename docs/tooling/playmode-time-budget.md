# Missing PlayMode reports

## Operating the revised workflow

Use the **PlayMode CUT** summary and the test-results artifact. CUT means
the report was interrupted or unavailable. Only playmode-budget.txt proves
the soft deadline fired. A playmode-hang.txt verdict identifies the stalled
test or gap. Otherwise compare Actions clocks and editor logs as below.

* A UTC deadline set just before each PlayMode half gives it 170 minutes, about
  50% above its expected length. The existing watchdog checks it while armed. Its
  per-test hang check takes precedence. The 175-minute step covers stalls outside
  play mode.
* Each EditMode half gets 170 minutes, as much as the whole had. Each job's own limit is the
  sum of its parts: 25 for setup, 5 for gdb, the tests, and 30 for everything else.
* The watchdog closes each event in playmode-events.tsv on disk. After the
  step, playmode_cut.py writes playmode-cut.txt and playmode-partial.xml
  before the always() upload if the report is missing or unfinished, the
  watchdog fired or the step was cancelled. The partial lists finished
  cases only, fails at the root and cannot replace playmode-results.xml.
  The full XML gate remains authoritative even for a closed but corrupt file.
  No recovery step can guarantee upload after runner loss, job cancellation
  or a failed artifact service. The reserve reduces exposure to that limit.

## The two halves

Since 2027-01-01 EditMode, PlayMode A and PlayMode B are three jobs side by side.
`tools/ci/playmode_halves.py` holds the division: half b is every class of the
namespace `HiddenHarbours.Tests.PlayMode` whose name starts with F to R, half a is
everything else. No class is listed anywhere, so a new one always has a half.
Each half keeps the order the whole suite had, with one seam: in half a the
classes at S follow those at E. In half b the first class at F opens the run.

Sums of test times, in minutes. The third column is the cut run plus, from the
good run, the tests it never reached.

| | Good run 53019086483 | Run 53131252566, cut at 215 | The same, whole |
| --- | ---: | ---: | ---: |
| Half a | 105.0 | 103.9 | 108.4 |
| Half b | 89.1 | 109.6 | 109.6 |
| EditMode step | 89.7 | 104.7 | 104.7 |

The two longest classes are apart: DoryAtSeaLevelPlayTests (42) in a and
FishingAsANewPlayerPlayTests (42) in b. Around the tests a job spends 5 to 7
minutes on setup, about 3 on import and up to 3 on writing the report, so each
half should take about 120 minutes and EditMode about 110. When a half nears
150, move the letters or add a third half.

Both filters are exclusions on purpose. A filter that includes names also wakes
the matching `[Explicit]` tests. An exclusion leaves them skipped.

### EditMode's halves

One job ran all of EditMode until 2027-01-02. The suite is as fast as ever on a good
runner (69 minutes of tests, run 53194946702) and took 116 on a slow one (run
53234228559): the same classes, each about half as long again. So it is divided as
well: half b is every class whose own name starts with M to T, in any namespace.

| Sums of test times, in minutes | Good run | Slow run |
| --- | ---: | ---: |
| Half a | 34.2 | 58.4 |
| Half b | 35.1 | 57.2 |

An EditMode class name must end in `Tests`. One that does not runs in both halves,
and the last job names it.

### Nothing lost, nothing twice

Before any filter is applied the watchdog writes every fixture the assemblies hold,
with its number of tests, to playmode-known.tsv or editmode-known.tsv. The last job compares that list
with what ran. It goes by the enclosing fixture, because the `classname` of an
inherited test in the report is its base class.

In the merged `test-results` artifact each file carries its half:
playmode-a-results.xml, editmode-b-results.xml, playmode-b-events.tsv, and so on.

## Verification on the larger suite

Both unfiltered Windows batch runs wrote complete XML. The journal matched
every case by name and outcome, including parameterized cases and skips.
Both would have crossed the former 130 minute step. The slower editor
left 31 min (21%) before the soft stop and 36 min (25%) before the hard
stop. Only the repeat had the 175 minute deadline enabled locally.

| Measurement | First | Repeat |
| --- | ---: | ---: |
| Editor launch to exit | 144m03s | 133m23s |
| NUnit duration | 137m33s | 130m11s |
| Passed / failed / skipped | 1360 / 1 / 456 | 1359 / 2 / 456 |
| Scene operations / total seconds | 122 / 1320.30 | 122 / 1061.51 |
| Berth foam / wharf plates skipped, seconds | 0.174 / 0.453 | 0.214 / 0.411 |

Nine Mile Creek loads fell from 45 to 43. Neither skipped case loaded the
scene. With 15 more cases and different machine load, these runs establish
a setup saving only. The first run failed VenueMusic's waltz beat, the
repeat failed IntroCabinPassage door continuity and NpcPotCrewRide boarding.
Each passed in the other run. Keep all three failures visible.

The workflow's clock, recovery and verdict shell blocks were replayed
offline with no editor log and with a copy of the live journal during
the third case. Both simulations produced a red CUT and failed-root XML.
Hosted cancellation and upload remain unverified. On the next Linux run
check the test-results archive for playmode-events.tsv alongside both
complete XML files.

## Offline diagnosis at 1542ecd629686c7fe2763b884c1c87d60bda264c

The **130 minute PlayMode step** is the leading suspect in the two December
runs with green EditMode and absent PlayMode XML. The local dusk investigation
measured 127 minutes launch to exit on the original change. Two unfiltered
Null runs of the same merged revision took 134m30s and 106m26s in tests
alone. Neither triggered the hang watchdog. Normal progress can cross the
step deadline even before Unity serializes hundreds of MB of results.
Windows timings establish exposure, not the cause of a particular Linux exit.

Compare timestamps at job start, PlayMode start and cancellation. Look for a
step timeout at 130 minutes with recent, changing `[HangWatchdog] START`
lines, versus job cancellation at 210 (wins if PlayMode starts after minute
80). Check for a superseding push on the same ref, an explicit cancellation,
`playmode-hang.txt`, a long silence, fatal signal, out-of-memory kill, worker
timeout or crash stack. Check the last event, Unity result-save message and
artifact upload status. A missing artifact alone cannot distinguish these.
No failed-run logs were available offline.

### Before the change

| Scope | Limit | Effect |
| --- | --- | --- |
| Serial Ubuntu job | 210 min including checkout, cache, install, both suites and reporting | Cancellation can prevent even always() steps from running or finishing. A newer run on the same ref can cancel earlier. |
| Set up Unity | 25 min total across three attempts with 30 and 60 s waits | Failure prevents tests and the setup-conditioned reports and upload. |
| Install gdb | 5 min, best effort | Continues without guaranteed native thread stacks. |
| EditMode | No explicit step limit | Can consume the job budget. On an ordinary failure PlayMode still runs after successful setup. |
| PlayMode | 130 min including startup and shutdown | Can interrupt before or during XML write. Reporting and upload are attempted if the job survives. |
| Other steps | No separate YAML time limit | Share the job clock. Both Unity steps use the pinned Buildalon action. Its internals are external to this checkout. |
| Unity Test Framework | Default 180 s. Explicit EditMode values 600 and 1800 s. PlayMode values 60, 120, 180, 240, 300, 420, 600, 900, 1200, 1500, 1800, 3600 and 7200 s. | TimeoutCommand checks between yields and on return. A responsive editor records a case error and can finish XML. A blocked main thread cannot check. No standalone player heartbeat in these in-editor runs. |
| PlayModeHangWatchdog and TestHangWatch | Batch CI or local opt-in, polls every 10 s. More than 600 s per suite start or gap, per case max(600, ceil(declared ms / 1000) + 120) s including fixture declarations. | From RunStarted through RunFinished, resets on events. No total budget, import or final serialization coverage. Writes HANG and pulse, then terminates, normally 124, without waiting for XML. |

The watchdog tries a log thread for 5 s and sleeps 2 s. On Linux it saves
/proc states and, if frozen, allows gdb 180 s (process wait 190 s, stderr
wait 5 s) and the SIGABRT crash handler 30 s. Native exit fallback allows
managed exit 15 s. Trust the hang file over the exit code.

Previously the last-event step used the overwritten current-test file or a
log START fallback. Only the artifacts directory was explicitly uploaded
(including any hang and thread files and available XML). No per-case results
were persisted by the workflow. The upload and streaming results.py gate
run under always() after successful setup. The gate fails on absent, broken,
empty, inconsistent or unsuccessful XML. The old failure verdict attributed
missing XML to a crash even when a timer could have killed the editor.

## Local Null baseline, 22 December

The two local Windows 6000.5.0f1 batch runs from the dusk investigation
used e81c3ad4e87200ed884087fd22fc45effb1a1ec7. These are pre-change
observations, on a slightly smaller suite than current main. Times below
come from NUnit duration attributes and corresponding editor log markers.

| Measurement in seconds | merged (slow) | full (unchanged repeat) |
| --- | ---: | ---: |
| Cases passed / failed / skipped | 1344 / 5 / 453 | 1349 / 0 / 453 |
| Test run, 391 fixtures | 8070.10 | 6385.74 |
| Sum of case durations | 8032.56 | 6376.42 |
| Skipped cases | 87.63 | 11.95 |
| Initial asset refresh | 92.28 | 30.47 |
| All four refreshes | 104.57 | 37.20 |
| ImportOutOfDateAssets within refreshes | 24.16 | 7.73 |
| Three domain reloads | 1.28 + 13.81 + 5.65 | 0.85 + 7.32 + 2.36 |
| 124 scene operations including two backup restores | 1199.12 | 309.80 |

These counters overlap. Scene Total Operation Time includes loads inside
cases. Reload and import time can sit inside refresh. Both runs loaded
St Peters 53 times and Nine Mile Creek 45 times. Scene time varied by
889 s, about 53% of the suite duration difference. The first run's five
case failures make it a stress sample, not a green reference.

Two Null skips first loaded Nine Mile Creek. BerthFoam's pale disc test
took 49.05 / 5.33 s (43.68 / 4.85 s loading), and Loop's wharf counter
plates 19.69 / 3.53 s (16.19 / 2.89 s loading). The shared berth setup
also serves non-pixel tests. Loop starts a new game for each test.
Keep those checks for all other cases. CamperHomeDoor's two key skips
depend on actual input delivery, which cannot be inferred from graphics.
The final backup restore follows the last test and is outside its work.
The 100 ms sleep in VenueMusic simulates a slow render for a clock test.
Sharing state between journeys or removing that delay would change coverage.

### Slowest 40 fixtures and 40 cases in the slow run

Each side is independently ranked. Fixture times include their cases.
Names omit the common namespace. Seconds rounded to two decimal places.

| Fixture | s | Case | s |
| --- | ---: | --- | ---: |
| ArrivalOverRealTerrainPlayTests | 819.02 | ArrivalAtSeaPlayTests.NewGameOpensAtSeaCrossesWithoutASeatSnapAndStepsAshore | 242.25 |
| PilotableFleetPlayTests | 425.34 | CharacterCreatorOpeningPlayTests.NewGameCommit_ChangesTheLivePlayer_PersistsAndResumesBeforeTheCaptain | 190.09 |
| NineMileCreekLoopPlayTests | 422.25 | CharacterCreatorOpeningPlayTests.NewGameCancel_RestoresBakedLookWornOutfitAndNoName_ThenTheCaptain | 165.01 |
| RoadFleetTurningCirclePlayTests | 385.92 | RicePointPlayablePlayTests.DirectPlay_OneCore_WalkStrand_RowPoint_CastIsAnswered | 163.16 |
| CharacterCreatorOpeningPlayTests | 383.52 | VisitorsLooseEndsPlayTests.AtTheBarHead_WhenTheSkiffLands_NoVisitorIsDrawnOutOfNothingInView | 147.89 |
| RoadFleetJourneyPlayTests | 382.81 | NineMileCreekLoopPlayTests.TheDually_DrivesDownTheRamp_RoundThePad_AndBackUp | 142.03 |
| FootstepsRainHearthCapturePlayTests | 304.27 | NineMileCreekLoopPlayTests.TheLoop_LicenceRodClamsDoryRepairOutboardFuel_TheReturn_AndASaveReload | 139.37 |
| NmcWharfWaterSidePlayTests | 243.92 | CumberlandPlayablePlayTests.DirectPlay_OneCore_WalkNorthBeach_RowBasinAndBay_CastIsAnswered | 119.19 |
| ArrivalAtSeaPlayTests | 242.69 | SlipDoryMendAndLaunchPlayTests.BuyCarryMendLaunch_SheIsHisDoryAfloat_AndAReloadKeepsIt | 91.66 |
| IntroStormPlayTests | 212.55 | FootstepsRainHearthCapturePlayTests.Demo2_RainComesOn_ThenThePlayerStepsIndoors | 89.68 |
| StPetersWeatherWallsPlayTests | 184.57 | FootstepsRainHearthCapturePlayTests.Demo1_AWalk_DirtGrassWharf_WithTheSeaAndTheVillageTune | 80.98 |
| VisitorsLooseEndsPlayTests | 183.23 | PilotableFleetPlayTests.TheFiveNewFamilies_MeasureToTheirDerivedSpeeds | 79.70 |
| NineMileCreekWallPlayTests | 173.86 | ArrivalOverRealTerrainPlayTests.SheRidesTheTiedUpBoatUntilShePressesTheExitKey | 76.89 |
| RicePointPlayablePlayTests | 168.57 | CameraWheelDeviceTests.TheDeviceReachesTheWalkingAndAboardReader | 76.35 |
| ArrivalOpeningPlayTests | 150.08 | NmcWharfWaterSidePlayTests.AllNineRegisteredLadders_AreClimbedDownAndUp_AtBothTides | 76.22 |
| CumberlandPlayablePlayTests | 130.87 | NmcWharfWaterSidePlayTests.TheLiveDesignHull_TracesEveryRegisteredTrack_WithOneMetreClearance | 75.38 |
| OutdoorSoundsPlayTests | 125.17 | BoatWindowPaneBoundsPlayTests.EveryLitCabinAtTheBerthsHasAPaneBoxAroundItsOwnWindows | 73.74 |
| BoatCabinOnASwappedHullPlayTests | 122.25 | FootstepsRainHearthCapturePlayTests.Demo4_AWalk_GravelShingleMudShallowWater | 73.11 |
| MooredDoryOnDeckPlayTests | 100.82 | NineMileCreekWallPlayTests.SheIsHeldAtEveryGuardedEdgeOfTheQuay | 71.27 |
| SailDrivePlayTests | 100.01 | PilotableFleetPlayTests.TheDory_IsTheSlowestBoatAfloat | 71.09 |
| RicePointCrossingPlayTests | 95.92 | IndoorSoundsPlayTests.EachMoment_PlaysItsSoundOnce | 70.70 |
| SlipDoryMendAndLaunchPlayTests | 91.88 | ArrivalOverRealTerrainPlayTests.WhereSheLiesAgainstTheWharf_IsMeasuredAndReported | 70.17 |
| IndoorSoundsPlayTests | 91.18 | ArrivalOverRealTerrainPlayTests.ThePassageIsFramedForTheHullSheIsRidingOn_AndTheWalkerAfterwards | 68.08 |
| WharfBuildingPass2PlatePlayTests | 76.66 | ArrivalOverRealTerrainPlayTests.ThePassengerIsTakenOutOfThePhysicsWorld_SoSheCannotShoveTheBoat | 67.34 |
| CameraWheelDeviceTests | 76.37 | ArrivalOverRealTerrainPlayTests.SheRunsTheRealFairwayAndDocks_AtSpringLow | 67.10 |
| BoatWindowPaneBoundsPlayTests | 73.75 | ArrivalOverRealTerrainPlayTests.OnceAshore_SheCanActuallyWalkAway | 66.97 |
| SunCastersEverywherePlayTests | 65.47 | ArrivalOverRealTerrainPlayTests.SheRunsTheRealFairwayAndDocks_AtSpringHigh | 66.92 |
| CharacterMeshCastAshorePlayTests | 64.99 | ArrivalOverRealTerrainPlayTests.SheClearsEveryMarkOnTheWayIn_AndTheMooredDory | 66.59 |
| LightStationInteriorsPlayTests | 63.27 | ArrivalOverRealTerrainPlayTests.SheDocksAtTheExtension_WithTheLobsterBoatAlongside_AtSpringLow | 66.59 |
| LadderBoardingPlayTests | 60.25 | ArrivalOverRealTerrainPlayTests.SheDocksAtTheExtension_WithTheLobsterBoatAlongside_AtSpringHigh | 66.54 |
| ForkPalletMovePlayTests | 59.38 | ArrivalOverRealTerrainPlayTests.OnceSheIsAshore_DisablingTheArrivalSaysNothingMoreAboutTheControlMode | 66.47 |
| PickingBedPlayTests | 55.86 | ArrivalOverRealTerrainPlayTests.SheStillTiesUpAndHandsOver_WithWindAndASeaRunning | 66.28 |
| IntroCabinPassagePlayTests | 55.58 | RoadFleetJourneyPlayTests.TheHightopVanDrivesFromHerBayToWharfRoad | 65.58 |
| NavBuoyCollisionPlayTests | 54.22 | MooredDoryOnDeckPlayTests.OnDeck_AtLowWater_TheFigureIsInTheHullAndNothingLitStandsOnTheWater | 64.85 |
| CarryPickClipsPlayTests | 52.38 | LightStationInteriorsPlayTests.TheKeepersHouseAndTheTower_AsTheSceneStandsThem_AreWalkedIntoAtNoon_ByTheSideDoor | 63.23 |
| WaveBathymetryLoadingTests | 51.95 | RoadFleetJourneyPlayTests.TheConventionalBoxDrivesFromHerBayToWharfRoad | 60.63 |
| StPetersBuildingWalkInPlayTests | 50.48 | FootstepsRainHearthCapturePlayTests.Demo3_ATavernEvening_TheBandAndTheHearth | 60.32 |
| NineMileCreekBerthFoamPlayTests | 49.07 | PilotableFleetPlayTests.TheMeasuredLadder_MatchesTheDerivation | 58.87 |
| TavernSoundCapturePlayTests | 48.16 | RoadFleetJourneyPlayTests.TheClassicSemiDrivesFromHerBayToWharfRoad | 57.06 |
| BoardingWhileCarriedPlayTests | 46.00 | PickingBedPlayTests.OysterBed_PicksIntoHandThenBucket_UntilEmpty_AndIsRefusedWhenCovered | 55.82 |
