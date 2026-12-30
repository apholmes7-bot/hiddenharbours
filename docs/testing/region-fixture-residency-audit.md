# Region fixture residency audit

Base: `bd571ba5c7015086c3518cf911f310ff08f8986f`.

The reported intermittent `TheFixtureLeavesNothingResident` failure is **not yet
causally reproduced**. The audit found two deterministic harness hazards in the
two fixtures that declare that test. A narrow repair and six regression cases are
retained as local audit evidence, **not included in this draft**: open PR 1573 owns
both fixture files. The repair is parked until that ownership is released. The
audit does not claim that either hazard explains the reported one-in-five rate.

The historical PR reports identify the observed shape more precisely: PR 1629 records
69 roots becoming 65; PRs 967, 983 and 951 record 52 becoming 48. Neither report names
the four missing objects. Thirty guard executions in fifteen inspected later result
artifacts all passed; those artifacts do not reproduce the earlier local failure or
establish its cause. The proposed failure messages retain the incoming names after
Unity has destroyed the objects and list both missing and unexpected roots.

## The existing fixture law

The comments in `StPetersEastDoorPlayTests` describe the original cross-fixture
failure: unloading a region does not remove its persistent core. A surviving travel
coordinator can consume the next fixture's pending arrival key. Cleanup must remove
the roots the fixture introduced and preserve the incoming roots by identity.
`StPetersKeyScenesPlayTests` explicitly adopts the same law.

`SceneSettle` adds a separate requirement: delayed destroys must drain before scene
operations. One yielded frame is insufficient for a destroy queued late in a frame
or by another object's `OnDestroy`. Its existing `Frames` method is reused unchanged.
There is no new frame-count constant, engine workaround or runtime patch.

## Findings and disposition

| Finding | Source on the audit base | Disposition |
|---|---|---|
| The setup snapshots roots and then yields. A host created during that yield is counted by the test body's later `before` count but is absent from teardown's ownership set, so cleanup destroys it and the final count is short. | East-door setup 73–78; key-scenes setup 55–59; both residency guards | Proposed, parked for PR 1573: settle first, then take the snapshot without a following yield. Both guards would use that same snapshot and assert it agrees with the live set before loading. |
| Teardown creates a named cleanup scene unconditionally. Calling it twice without a Single load in between throws on the existing name. The synthetic east-door case and skipped/failed setup paths make this boundary relevant. | East-door teardown 88; key-scenes teardown 68 | Proposed, parked for PR 1573: look up and reuse the empty cleanup scene. Have the guard use that same scene, avoiding a second residue scene. |
| Equal root counts can hide one lost root and one leaked replacement. The count does not implement the identity promise in the comments. | East-door guard 312; key-scenes guard 272 | Proposed, parked for PR 1573: retain the exact count and growth assertions; add set-equivalence checks and frozen name diagnostics. Relax no threshold. |
| Destruction can queue further destruction. The old teardown yields only one frame, and the guard asserts immediately. | Both teardown/guard endings | Proposed, parked for PR 1573: reuse `SceneSettle.Frames` after destruction and before judging the resulting set. A late surviving replacement must fail. |
| Two GPU plate fixtures unload the region but do not snapshot/remove its persistent roots. | `LightsAreSourcesPlatePlayTests` 92–125, load 431; `VisibleFishPlatePlayTests` 59–83, load 632 | Parked for the fixture-owning lane. Their null-device skip hides this path on CI. A loaded start-region core can survive their teardown. No plate or presentation timing is changed here. |
| Camera evidence teardown removes the core but leaves the loaded region scene. | `CameraStopPlatesPlayTests` loads 48/88/93, finally 128–134; `CameraWheelDeviceTests` load 95, finally 118–131 | Parked for a separate harness cleanup. Root destruction is not scene unload. The wheel-device case has no null-device early skip. |
| An evidence wrapper manually invokes another fixture, but invokes its coroutine teardown only after its body succeeds. An assertion bypasses that last yield. | `CameraBaselineEvidenceTests` (`CameraRouteEvidenceTests.IntroRoute`) 28–36 | Parked: move the delegate fixture's cleanup into an actual UnityTearDown boundary and preserve probe cleanup on failure. |
| Photo-album teardown destroys the core but does not unload the scene it loaded. | `ZzPhotoAlbumPolaroidPlatePlayTests` teardown 84–106, loads 123/199 | Parked with the other GPU fixture cleanup. Do not reinterpret its images or baselines. |
| `GameServices.Reset` clears bootstrap service registrations even if the persistent bootstrap objects survive. Preserving roots is not a complete static-state restore contract. | `GameServices.Reset` 1722–1788; both region fixture teardowns | Documented, unchanged. The service/fake ownership boundary needs a separate decision; blanket restoration could resurrect destroyed scene services, and blanket EventBus.Clear would unsubscribe surviving hosts. |

The first four findings have a prepared test-harness patch awaiting ownership release.
The last five are follow-up work, not claims that all remaining fixtures are leak-free.
No shipped-code cause has been established, and neither production cleanup nor existing
fixture code is changed in this draft.

## Regression cases

The prepared `RegionFixtureResidencyPlayTests` calls the **actual** setup and teardown
methods without loading a region or creating a gameplay service. Its source is retained
with the parked patch as evidence; it is not added to the normal suite before the
owning lane can integrate the repair:

- `EastDoor_PreservesAHostThatArrivesDuringSetupSettle` and its `KeyScenes` counterpart
  inject a persistent witness after setup's first yield has been reached. On the old
  source it misses the snapshot and is destroyed. On the new source it is part of the
  settled incoming world and must survive teardown.
- `EastDoor_TeardownCanRunTwiceWithoutAnotherLoad` and its `KeyScenes` counterpart
  call teardown twice and require the same single cleanup scene. The old source
  unconditionally creates the same name again.
- `EastDoor_DiagnosesDestroyedRoots_EvenWhenAReplacementKeepsTheCountEqual` and its
  `KeyScenes` counterpart destroy an incoming witness, add a replacement, pin the
  unchanged count, and require both names in the diagnostic without reading a name
  from a destroyed Unity object.

The regression fixture owns its witness objects and records incoming scene identities.
Its UnityTearDown destroys those witnesses, restores the original active scene and
unloads scenes it created. Cleanup still runs if the regression's assertion fails.

The proposed rule migration is **when ownership is measured**, from a pre-settle snapshot plus
a later count to one settled snapshot. The original exact root counts and the premise
that loading the island creates persistent roots remain. Identity assertions strengthen
the rule; the prepared patch deletes no existing assertion or changes it to a permissive lower bound.

One empty cleanup scene remains where a Single-loading fixture has removed its runner
scene: Unity needs a loaded scene. Reuse bounds that intentional test-runner residue;
the fixture must not accumulate another cleanup scene per test or per guard.

## Census scope and limitations

The evidence census records every match, with source line, across **312 PlayMode C#
files** on the base: scene operations in 69 files and broad static-state candidates
in 256. These are lexical candidate counts, not counts of proven leaks. The detailed
inventory is kept as evidence, rather than committing generated source listings.
Acquisition and release sites include objects/assets, scene load/unload, persistent
roots, EventBus channels, GameServices, engine globals and teardown attributes.

The no-teardown list was checked for partial classes, helper ownership and `finally`
cleanup: for example, the key-scene and landing plate parts inherit
`WharfBuildingPass2PlatePlayTests` cleanup; `WharfNightStage` is disposed by its callers;
`HistorySyntheticWorld` has an explicit restore coroutine; `EventBusSaveHelmPlayTests`
and `FixedCameraStopsPlayTests` use `finally`. Absence of an attribute in one source
file is not by itself a defect. `SceneSettlePlayTests` releases its objects in test
bodies but has no failure-path teardown; a pre-cleanup assertion can leave them behind.

The snapshot-before-yield pattern also appears in these fifteen other source files:
`CharacterMeshCastAshorePlayTests`, `CliffFaceMixPlatesPlayTests`,
`CliffJagClearancePlayTests`, `CliffPxLookPlatePlayTests`,
`CliffRoughEdgesPlatesPlayTests`, `SlipDoryPlayTests`,
`SloopsOnTheDevKeyPlatePlayTests`, `StPetersGroundPlatePlayTests`,
`StPetersMainBeachWalkPlayTests`, `StPetersSplatWarpPlatePlayTests`,
`TerrainPxFlipPlatePlayTests`, `VillageReturnPlatePlayTests`,
`VillageReturnScenesPlayTests`, `VillagersAshorePlatePlayTests`, and
`WharfBuildingPass2PlatePlayTests`. These are follow-up candidates, not silently
migrated plate fixtures. Some have active scene/art ownership in other PRs.

After the owning lane integrates the prepared repair and cases, native validation must
include both region fixtures, the six regression cases and
the neighboring travel tests (`PerPassageArrivalPlayTests`, `WestWaterSailPlayTests`),
with executed counts reported by class. A source compile or the pure tide calculation
run does not prove scene lifetimes, bootstrap timing or test-order isolation. A full
suite order/repeat run is still needed before attributing the reported intermittent
failure to that repair. Until then, the proposed regression class is absent: selecting
its filter discovers zero cases and is not evidence of a pass.
