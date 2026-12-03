# Fixture cleanup follow-up

Audit base: `bd571ba5c7015086c3518cf911f310ff08f8986f`; follows PR 1644.
This does not establish the cause of the intermittent residency failure.

## Completed repair

`CameraRouteEvidenceTests` now owns its delegated `ArrivalAtSeaPlayTests` in a field
and releases it from a real `UnityTearDown`. A failed body, nested iterator, probe
startup, or final probe assertion can no longer bypass the delegated teardown.
Probe destruction has its own `finally`, including when `End` throws. The wrapper
retains its exact evidence assertions and rendering sequence. A skipped test has
no delegate and does no delegated cleanup.
Render-target release and frame-setting restoration now also run if closing the
evidence writer throws; the final evidence assertions remain unchanged.

The repair reuses the existing arrival fixture's teardown, scene settling and
assertions. It changes no scene, runtime service, plate, capture setting or expected
pixel. Compilation is not proof of native iterator scheduling or an unchanged plate;
run the route evidence on a graphics device before accepting its rendered proof.

## Cleanup gaps still parked

Ownership was checked against all paginated file lists of the 30 open PRs.
PR 1573 owns both original residency fixtures, the photo fixture and SceneSettle
tests; PR 1615 owns the light fixture. Those files are unchanged.

| Fixture / boundary | Finding on the base | Required repair and proof |
|---|---|---|
| LightsAreSourcesPlatePlayTests, teardown 92-125 | Scene unload retains newly installed persistent roots. PR 1615 owns the file. | Capture settled incoming roots; destroy introduced roots; retain live registrations; test GPU execution, skip and failed setup. |
| VisibleFishPlatePlayTests, teardown 58-83 | Scene unload likewise has no persistent-root ownership boundary. | Integrate root ownership with the registration contract; test no-load skip, partial load, failure and repeat without changing any plate. |
| CameraStopPlatesPlayTests, finally 128-134 | Removes the core but leaves its last loaded region. | Runner-owned coroutine teardown must unload the fixture's scenes after pending loads settle. Preserve every capture and assertion. |
| CameraWheelDeviceTests, finally 118-131 | Removes the core but leaves the loaded island scene. Its device and settings need cleanup even if evidence writer construction fails before the current try block. | Track acquisition before construction can fail; retain device/settings cleanup and add scene unload in UnityTearDown. Test pre-load failure and failure during scene assertions. |
| ZzPhotoAlbumPolaroidPlatePlayTests, teardown 84-107 | Removes the core but leaves its region. PR 1573 owns the file. | Unload after the existing render-target/resource cleanup; retain photo assertions and baselines. |
| SceneSettlePlayTests, tests 52-182 | Objects, mesh and synthetic scenes are released only on the successful test path. PR 1573 owns the file. | Track every allocation immediately; UnityTearDown must drain pending operations and release owned objects/scenes after a deliberate pre-cleanup assertion. Do not reset the in-flight tracker to pretend cleanup finished. |

The unowned camera scene-unload and fish cleanup paths remain pending with the
service boundary: their current destructive core/reset behavior is not an adequate
incoming-host restoration contract. This draft does not claim these leaks are fixed.
Integration must apply the explicit host policy described in
[the registration contract](fixture-service-registration-contract.md), rather than
copy all static slots or clear EventBus channels.

## Fifteen snapshot-before-yield candidates

Every row records persistent roots **before** a yielded setup frame, later removes
roots absent from that snapshot, and calls `GameServices.Reset`. A live host arriving
during that frame is therefore classified as fixture-owned. A pending destruction
can also leave a dead wrapper in the incoming set. These are deterministic hazards,
not evidence that they caused the reported one-in-five failure.

| Fixture | Snapshot / removal / reset lines | Open PR ownership |
|---|---|---|
| CharacterMeshCastAshorePlayTests | 98 / 127 / 129 | 1573 |
| CliffFaceMixPlatesPlayTests | 75 / 107 / 108 | 1573 |
| CliffJagClearancePlayTests | 37 / 60 / 61 | 1573 |
| CliffPxLookPlatePlayTests | 218 / 278 / 279 | none |
| CliffRoughEdgesPlatesPlayTests | 113 / 147 / 148 | 1573 |
| SlipDoryPlayTests | 101 / 119 / 121 | 1539, 1573 |
| SloopsOnTheDevKeyPlatePlayTests | 107 / 131 / 133 | none |
| StPetersGroundPlatePlayTests | 125 / 190 / 191 | none |
| StPetersMainBeachWalkPlayTests | 167 / 210 / 211 | none |
| StPetersSplatWarpPlatePlayTests | 126 / 171 / 172 | none |
| TerrainPxFlipPlatePlayTests | 120 / 175 / 176 | none |
| VillageReturnPlatePlayTests | 243 / 293 / 294 | 1573 |
| VillageReturnScenesPlayTests | 99 / 121 / 124 | 1573 |
| VillagersAshorePlatePlayTests | 208 / 259 / 261 | none |
| WharfBuildingPass2PlatePlayTests | 186 / 233 / 234 | 1573 |

Eight files are owned elsewhere. The seven remaining files share the same service
registration problem. No setup timing or plate is silently migrated here. The
follow-up must settle pending operations/destroys, capture roots and eligible
registrations atomically without a following yield, unload introduced scenes,
destroy introduced roots, settle again, then restore eligible live registrations.
Keep incoming identity and exact-count assertions; never replace them with a lower
bound. A lost incoming root must fail even if a replacement keeps the count equal.

## Required native validation after integration

- Inject an incoming host during setup's settle; it survives cleanup by identity.
- Fail after each resource/scene acquisition; runner teardown still cleans it.
- Fail the delegated body and probe final assertions independently; route teardown
  runs once and probe resources are released.
- Run teardown twice, run a no-load skip, and preserve a foreign active scene.
- Destroy an incoming host and add a replacement with the same name/count; diagnose
  the missing identity and never restore its service.
- Report executed counts for the actual fixtures and regression cases, then run
  neighboring travel tests and an order/repeat pass. A null-device plate skip is
  not native proof. Preserve the existing plate expectations.
