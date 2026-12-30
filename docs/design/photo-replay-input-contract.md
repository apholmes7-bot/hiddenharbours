# Photo replay input contract

Reviewed against main `bd571ba5c7015086c3518cf911f310ff08f8986f` for
[PR #1643, finding 1](https://github.com/apholmes7-bot/hiddenharbours/pull/1643).
This is a statement of the existing behavior and the inputs a reproduction must
include. It adds no runtime system, saved field, tuning change or visual promise.

## Decision

**Photo scoring replays from an explicit frame and sightings snapshot. A live
photo is not determined by current seed, game time, position and facing alone.**
Use the fuller input contract below when claiming equality. Preserve current
aiming, approach reactions, tick behavior and first-seen buffer admission.
Do not make the four-value tuple true by resetting wildlife, ignoring steering,
reordering producers, or recomputing an old album's scores.

This resolves the review without choosing new gameplay or a save migration.
A future promise of live replay from the smaller tuple would require separate
approval and implementation. A seed-based schedule snapshot is still useful,
but must be named and tested as a schedule snapshot.

## Specify which equality is being claimed

| Result being compared | Required inputs beyond the four-value tuple |
|---|---|
| Scored subjects and overall score | Same code/scoring values, camera position, resolved frame rectangle, ordered sighting prefix and count, output capacity |
| Whether the shutter keeps a row | Scoring inputs plus camera-up state, cooldown state and unscaled shutter time, nonnull save, player key and that player's album occupancy/capacity |
| Exact new saved metadata row | Admission inputs plus prior global photo numbers, game time, region and player-key normalization; comparison excludes a separately captured thumbnail unless supplied identically |
| Same live sightings | Same loaded producers and order, content/terrain/environment, prior wildlife and host state, approach and step history, and point in the host's update/draw cycle |
| Same thumbnail bytes | Same rendered input image and capture/encoding settings; scoring equality alone provides no pixel guarantee |

For score replay, seed, clock, region, facing and sighting `Key` are not read by
[`PhotoScoring.Evaluate`](../../Assets/_Project/Code/Core/Photography/PhotoScoring.cs#L106).
Their upstream effects are already represented by the frame and sightings.
The fields actually read per sighting are subject id, world position and pose
(visibility derives from pose). Retain keys in diagnostic snapshots to identify
the animal even though changing only a key cannot change this scorer's output.

Use identical finite valid inputs and the same code/content/runtime when
asserting exact floating-point quality. This review does not establish bitwise
equivalence across engine versions, hardware, altered settings or arbitrary
nonfinite inputs. Compare only the returned result prefix; unused result-buffer
slots may contain a previous shot.

## The camera has state beyond current facing

[`PhotoCameraModel`](../../Assets/_Project/Code/Player/Photography/PhotoCameraModel.cs#L62)
remembers the last nonzero facing. Raising initializes aim from that remembered
direction, start reach and the reach clamp. Steering then accumulates aim using
axis, speed and elapsed time. Frame centre is standing position **plus aim**.
A zero facing keeps the earlier direction; on deck the controller does not
update facing. Equal current position/facing therefore need not mean equal aim.

For one scoring reproduction, record the resolved `Rect` and camera position.
For reproducing camera control, initialize the same model and replay the same
`NoteFacing`, `Raise`, `Lower` and `Steer(axis, dt)` sequence with the same Def.
The host supplies unscaled aim delta time. Do not replace an arbitrary sequence
with only its summed duration: clamping and camera-up transitions are sequential.

The model's `Shoot` checks `IsUp` and `_readyAt` before scoring and updates the
deadline even for an empty frame or full album. Equal game time does not fix
unscaled cooldown eligibility. Once both shutters are eligible and receive the
same frame/sightings, unscaled `now` is not a scoring input. Early `Cooling`
clears `LastKept` but can leave prior `LastCount`/results; it is not a fresh
photo to compare. A reproduced model call also does not prove the controller's
ownership, hands, modal-input and actor-context gates permitted that call.

Buffer lengths are allocated when the model is constructed. Preserve those
lengths and the current Def values in a reproduction; changing the Def later
does not resize the existing arrays automatically.

## The schedule and the live wildlife host have different inputs

[`SealSchedule`](../../Assets/_Project/Code/Environment/Wildlife/SealSchedule.cs#L100)
is evaluated from seed, stable haul-out/spot hashes and heights, tuning, tide
reading (including cycle and sampled low water), hour and sea state. Rebuilding
the tide reading also needs the same environment and tidal period; rebuilding
hour needs the same day scale. Those content/service inputs are implicit in a
fixture that holds everything except seed/time fixed.

[`SealMind.Begin`](../../Assets/_Project/Code/Environment/Wildlife/SealMind.cs#L80)
constructs a fresh state from schedule placement. It does not reconstruct an
already-running seal's approach memory. `Step` additionally consumes its entire
previous `SealState`, scheduled place, scaled intruder distance, delta time and
stable seed/hashes. Phase/phase time, flushed flag, calm/settle time, last
distance, surfacing count and current surface duration can all matter later.
In particular, approach speed divides the change in distance by that step's
delta time. Preserve the **ordered steps**, not only final distance/time.

[`SealHaulout.Tick`](../../Assets/_Project/Code/Environment/Wildlife/SealHaulout.cs#L222)
derives threats from active hull footprints and the player, including whether
the player is aboard, wind direction/speed and on-foot scaling. Terrain and
authored swim points determine reachable water. A stationary photographer can
see a different result after a boat approached; their own final position is
not the whole threat history.

The host accumulates engine frame delta time for slow ticks, and its draw step
uses phase time plus time since the last tick for sliding/drift positions.
[`CopySightings`](../../Assets/_Project/Code/Environment/Wildlife/SealHaulout.cs#L498)
copies those last drawn positions and current poses. Schedule evaluation,
`Begin`, one arbitrary large `Step`, and a live host are not interchangeable
replay strategies. No large-step/partitioned-step equivalence is claimed here.
Unloading loses this unsaved memory; loading again starts from the schedule.

For a score regression, snapshot the already-produced sightings and avoid
reconstructing this host. For a future live-host replay, retain its initial
state and complete input/update history, including load/unload and draw timing,
or supply a demonstrated equivalent state snapshot. This document implements
neither replay recorder nor wildlife persistence.

## Loaded sightings are an ordered, bounded input

[`WildlifePresences.CopyInFrame`](../../Assets/_Project/Code/Core/Wildlife/IWildlifePresence.cs#L159)
walks registered producers in current registry order. Scratch capacity limits
each producer before frame filtering; output capacity stops the whole walk.
Unregistering swaps the last producer into the removed slot, so matching sets
of loaded producers do not alone establish matching order. Record the actual
copied prefix/count for score replay, or preserve registry order, each
producer's ordered output and both buffer capacities for a collection replay.

The scorer then admits first-seen known visible kinds until its subject cap is
full and sorts only the admitted kinds. Sorting results does not undo earlier
truncation. Keep this input order even if a particular unsaturated fixture is
permutation-invariant. Selecting a new saturation policy is the separate
backlog item arising from PR #1643 finding 3; no policy is chosen here.

## Saved evidence and rendered pictures

[`PhotoRecordDto`](../../Assets/_Project/Code/Core/Save/SaveRowsV28.cs) holds player,
global photo number, game time, region, overall score, subject summaries and the
thumbnail. It does not hold camera position, facing, aim, complete sightings,
individual animal keys/positions, prior seal state, step history or Def version.
The world seed elsewhere in the save cannot recover these missing inputs.
Global numbering in [`PhotoAlbumRows`](../../Assets/_Project/Code/Core/Save/PhotoAlbumRows.cs#L15)
also means another player's existing photo can change a new row's number even
when both players' scoring inputs and the target album's occupancy are equal.

Treat a saved subject summary as the recorded result, not a recipe to rerun
against today's wildlife or tuning. Its pose describes the best animal, and
its count describes all admitted animals of that kind; it cannot establish
that every counted animal had that pose. This preserves the existing quest
query and old photographs without adding a save field.

[`PhotoThumbnailCapture`](../../Assets/_Project/Code/Player/Photography/PhotoThumbnailCapture.cs)
renders through a camera and encodes sampled pixels separately after a row is
kept. No main camera can mean an empty thumbnail on an otherwise valid record.
Scoring is a rectangle/pose calculation, not a rendering or occlusion test.
Reproducing its score does not prove the scene pixels or thumbnail will match.
Historical-image loading and budgets remain the separate finding 2 review.

## Evidence and acceptance boundaries

- Main's `PlayerCameraTests.RaisingPutsTheFrameAheadOfTheWayHeFaced`,
  `SteeringSlidesTheFrameAndHoldsItInsideTheReach`,
  `TheSamePictureScoresTheSameEveryTime`,
  `TheShutterWaitsOutItsCooldownAndNeedsTheCameraUp` and
  `CopyInFrameStopsAtTheBuffer` cover individual camera/collection rules.
- PR #1643's `PhotoFrameContractTests` adds named counterexamples:
  `SteeringHistoryIsAnAdditionalInputBeyondCurrentFacing` and
  `SameFinalPositionCanHaveDifferentPhotosAfterDifferentApproaches` (synthetic
  quiet/startled fixture scores 100/45). Its saturation tests retain ordered
  admission. These are in that open draft, not yet in this base.
- Its 16,000-comparison `ScheduleSnapshotsReplayForOneThousandSeedsLongTimesPositionsAndFacings`
  uses synthetic tide/spots, fresh `Begin` state, raised cameras and a complete
  unsaturated frame. It proves that restricted schedule fixture, not live-host
  history, reload equivalence, pixel equality or tick-partition invariance.

This docs-only review checks these source paths and fixture assertions. It does
not rerun or expand the native-test claims reported by PR #1643, and adds no
new runtime replay promise. A future stronger claim must test the particular
equality level and its complete inputs rather than relabel the schedule test.
