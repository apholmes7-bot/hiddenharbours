# Photo selection when buffers fill

Review of [PR #1643](https://github.com/apholmes7-bot/hiddenharbours/pull/1643),
finding 3, against base `bd571ba5c7015086c3518cf911f310ff08f8986f`.
Scope: M2 photography, P3 Living Working Coast. This document retains current
selection behavior; it does not change scoring, buffers, wildlife or saved photos.

## Decision

Retain **first-seen admission** for the current camera. A result is reproducible
from the same ordered, bounded sightings and the same scoring inputs. It is not
guaranteed to contain the best animals or best species in the whole frame when
a producer, sighting or subject buffer excludes candidates. Final sorting orders
the admitted species; it does not select the best species from those excluded.

New wildlife must not treat this as an order-independent top-score selector.
Before expanding the camera feed, provide a capacity audit for every admission
stage and exact overflow examples. If the content can overflow, retain this
documented first-seen result without claiming complete coverage, or bring a
separate selection proposal and its costs for review before activation. This
review does not increase capacities or approve new overflowing content.

## Admission happens at four different stages

| Stage | Current behavior | What can be omitted |
|---|---|---|
| Producer registry | `WildlifePresences` accepts up to 16 distinct producer references; repeat registration is idempotent; a seventeenth new producer returns false | All sightings from a refused producer |
| Producer copy | Each registered producer fills the caller's scratch array, up to its length, in the producer's order | Its later sightings, even if earlier copied animals lie outside the photo frame |
| Frame copy | Registry array order, then scratch order; copy visible in-frame sightings until the destination fills | Later in-frame animals, including better poses of an already seen species |
| Subject grouping | First eligible distinct species fill the result array; later new species are ignored; later sightings of admitted species still update their count/quality | Entire later species, regardless of their potential score |

Sources: [IWildlifePresence.cs](../../Assets/_Project/Code/Core/Wildlife/IWildlifePresence.cs),
`Register`/`Unregister` (lines 103–123), `CopyInFrame` (lines 159–190);
[PhotoScoring.cs](../../Assets/_Project/Code/Core/Photography/PhotoScoring.cs),
`Evaluate` (lines 102–144).

“First” means the registry's **current array order**, not a permanent registration
timestamp: `Unregister` replaces the removed entry with the last one. For example,
`[A, B, C]` becomes `[C, B]` when A unloads. Re-registering A appends it. Loading and
unloading regions can therefore change selection when capacity is tight, without
any change in the remaining animals' poses or positions.

[PhotoCameraModel](../../Assets/_Project/Code/Player/Photography/PhotoCameraModel.cs)
allocates scratch and in-frame arrays of `max(1, MaxSightingsRead)` and a result
array of `max(1, MaxSubjectsPerPhoto)` in its constructor (lines 42–48). The declared
defaults in [PhotoCameraDef](../../Assets/_Project/Code/Core/Photography/PhotoCameraDef.cs)
are 32 sightings and four species (lines 99 and 125). The reviewed camera asset
does not override those fields; its subject catalogue currently lists the grey seal.
These are different limits, not a promise that four producers or 32 species fit.
Changing a live Def does not resize existing model arrays; `Evaluate` also applies
the current Def's subject cap, taking the smaller of that and the result-array length.

The producer seam does not receive the frame. The current
[SealHaulout.CopySightings](../../Assets/_Project/Code/Environment/Wildlife/SealHaulout.cs)
(lines 498–510) copies shown animals in slot order before the caller applies frame
membership. An animal outside the frame can therefore consume a producer scratch
slot and hide a later in-frame animal. Unknown species also consume **in-frame**
slots: catalogue membership is checked only in `PhotoScoring.Evaluate`, after
the registry's copy. A full array of visible unknown species can yield
`NothingInFrame` even when a known species would have appeared later.

`WildlifeSighting.Key` is not used by admission, grouping or sorting. No stage
deduplicates sightings by key. The key describes local animal identity; this seam
does not guarantee global uniqueness across producers. Sorting by key alone would
neither recover clipped sightings nor establish a complete stable ordering.

## What is stable once candidates are admitted

For each admitted species, `Evaluate` counts every remaining eligible sighting of
that species in the supplied prefix. It takes the maximum quality; equal quality
chooses the lower `WildlifePose` value. It rounds the best quality times 100, adds
the capped count bonus, clamps the score, and sorts species by descending integer
score followed by ordinal subject id. A later admitted species with a higher score moves ahead of
an earlier one. A later **unadmitted** species cannot displace either.

For ordinary finite inputs, reordering the same complete eligible multiset preserves
these grouped values when all eligible distinct species fit. That claim must not
be extended across truncation at any earlier stage. Equal final scores sort by id,
even if their underlying qualities differ; raw quality is not the final sort key.

The model passes this already selected result list to `PhotoAlbumRows.Add`, which
saves the species counts, selected poses and scores. An omitted species is not
available to `HasQualifying`, regardless of what the separately rendered thumbnail
shows. A saved subject count describes the admitted sightings, not a guaranteed
census of animals visible in the image. Existing historical photos are not rescored
or reselected if the admission policy changes in a later release.

## Concrete order counterexamples

All positions below are at the frame centre and within full-quality distance,
with the default pose qualities (resting 1.0; swimming 0.55) and count bonus.
Cap reductions are synthetic examples, not proposed tuning.

| Input and capacity | First order | Reversed order |
|---|---|---|
| Two known species, swimming A and resting B; subject cap 1 | Only A, count 1, score 55 | Only B, count 1, score 100 |
| Two one-animal producers of the same species; in-frame capacity 1; resting then swimming | Resting sighting, count 1, score 100 | Swimming sighting, count 1, score 55 |
| 33 animals of one known species, first 32 swimming, last resting; in-frame capacity 32 | Count 32, swimming, score 67 (`55 + 12`) | Count 32, resting, score 100 (clamped) |
| One producer, scratch capacity 1; first sighting outside frame, second at centre | No candidate reaches scoring | Centre sighting reaches scoring |
| Visible unknown species then known species; in-frame capacity 1 | No eligible species reaches scoring | Known species reaches scoring |

The first two are the exact counterexamples in PR #1643's
`SaturatedSubjectBufferKeepsFirstEncounteredKindsRatherThanTheBestKinds` and
`SaturatedSightingBufferDependsOnProducerRegistrationOrder`. The other rows are
source-derived acceptance examples, not newly executed test results.

Under first-seen admission, a subject buffer that has filled still counts later
members of retained species: `[A, B, A]` with cap 1 keeps A with count 2, and skips
B. Conversely a full **sighting** buffer prevents later A from reaching the scorer.
Tests and diagnostics need to distinguish those two losses.

## Gate for additional wildlife

Use the existing Core presence seam; keep photography independent of concrete
wildlife modules. Before a new feed is activated, document and verify:

- Maximum simultaneous live producers across loaded region boundaries, including
  transient overlap. Check every registration result and the 16/17 boundary; a
  refused producer must not be mistaken for a successfully surveyed empty one.
- Each producer's maximum copied population and ordering before frame filtering.
  Check exact capacity and capacity-plus-one with an in-frame animal after the
  truncated prefix. Per-region totals alone do not prove this bound.
- Total visible in-frame sightings across all producers, including species the
  camera cannot name. A one-species scene can still saturate the sighting buffer.
- Number of eligible distinct species and whether admitted species still receive
  their complete counts. Use the actual model buffer lengths and the current Def
  limit; do not assume editing a Def resized an already constructed camera.
- Register/unregister/re-register orders, swapped producer orders and shuffled
  per-producer sightings. Below every bound, equivalent complete multisets must
  agree; above a bound, assert the exact first-seen membership, count, pose and
  score, rather than weakening the check to “some photo was kept.”

No crowd census or new content validation is claimed here. The existing haul-out
fixture checks authored haul-out sizes; it is not a proof of total simultaneous
camera occupancy. Buffer telemetry or a future validation tool must not expose
implementation terms in the player's camera flow.

## If a future feature needs best-of-frame selection

Sorting the already truncated arrays is insufficient. A replacement proposal must
first expose all candidates, or prove a bound that guarantees complete acquisition.
The current prefix-only `CopySightings` API cannot retrieve the tail with repeated
identical calls. Streaming or paged acquisition would need its own Core contract.

Then specify whether ranking is by animal or by the **completed species aggregate**.
The latter needs the final count bonus as well as best quality; selecting early
species before their full counts are known can discard the eventual winner.
Retain the pose tie rule and final score/id ordering unless separately reviewed.
If per-animal truncation is still necessary, define stable producer/animal identity,
collision and duplicate handling, and a total tie order rather than assuming the
current local integer key supplies them. Bound acquisition work as well as memory.

Prove the selected contract against producer permutations, slot permutations,
region lifecycle changes, all capacity boundaries and measured slow-tick/shutter
costs before wiring it. A deliberate change must migrate first-seen assertions to
the new exact expected membership with an explanation; keep the old historical
save assertions. Do not rebaseline image plates or retune score thresholds to hide
different selection. No such replacement is part of this review.

## Evidence and related contracts

Reuses the current registry, seal producer, model buffers, scorer, album helper
and saved DTOs. `PlayerCameraTests.EvaluateIsTheSameWhateverOrderTheAnimalsAreListedIn`
uses three sightings of two species in a four-entry result array; it proves its
unsaturated case, not a global permutation guarantee. `CopyInFrameStopsAtTheBuffer`
pins prefix copying. PR #1643 adds the two saturation counterexamples above;
its tests and their previously reported native run remain in that separate draft.
No tests were weakened or rerun for this documentation-only review.

[PR #1653](https://github.com/apholmes7-bot/hiddenharbours/pull/1653) defines the
complete replay inputs, including ordered sightings and history. The companion
[loading contract](photo-loading-preservation-contract.md) preserves historical
records and images; neither contract adds a save field or changes a rendered pixel.
