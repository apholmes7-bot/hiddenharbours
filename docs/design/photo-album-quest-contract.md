# What a saved photo can prove today

Audit baseline: `bd571ba5c7015086c3518cf911f310ff08f8986f`, save v28.
This is a contract audit for the existing camera and the first seal request (P3).
It changes no gameplay, content, tuning, save format or presentation.

## Reused implementation and coverage

The tests use the existing `SaveSerialization` -> `SaveMigration` path,
`PhotoRecordDto` / `PhotoSubjectDto`, `PhotoAlbumRows`, `PhotoThumbnail`,
`PhotoScoring`, `PhotoCameraModel`, and the Core `WildlifePresences` seam.
The replay fixture uses the production `SealSchedule` and `SealMind.Begin` with
synthetic tide readings and fixed spots; it is not a reconstruction of the Whelps scene.
No second photo model or quest implementation is introduced.

Existing `SaveMigrationV28Tests`, `PhotoPolaroidTests` and `PlayerCameraTests`
already cover basic migration, load repair, encoding, the camera's controls,
request flags/reward, and the album page. The new tests extend those contracts:

| Area | Added coverage |
|---|---|
| Migration and persistence | From a v27 JSON input or a fresh v28 save, fill two player albums, round-trip every photo including its thumbnail, repeat migration/reload, and reject further photos without changing any row. |
| Storage cost | Measure actual UTF-8 JSON growth with/without thumbnails for one photo and sixty photos; check the decoded size and dimensions independently. |
| Load limits | Preserve an album over today's capacity and a valid historical 255 x 255 image; expose accepted Base64 whitespace. |
| Saved qualification | Inclusive count/pose/score thresholds, exact subject/player matching, no combining facts across photos, no borrowing another species' score, and qualification without an image or a known current species. |
| Frame semantics | Rectangle edge inclusion, mixed poses, a full-album shutter after reload, and the limits caused by steering, approach history and saturated buffers. |
| Replay | 16,000 snapshot comparisons: 1,000 seeds, four times (including 1,000,000,000.125 seconds), two positions and two facings; compare reconstructed sightings, frames, outcomes and saved records after an intervening unrelated evaluation. Reverse complete sighting lists and vary the cooldown clock. Require both kept and empty outcomes. |

The two new fixtures are `PhotoAlbumContractTests` (16 cases) and
`PhotoFrameContractTests` (8 cases). Their characterization tests record current
limitations, not approval of those limitations. No existing test is weakened or
re-baselined. All serialization stays in memory; the tests never write a save file.

## Reading a quest condition

The existing query is:

```csharp
PhotoAlbumRows.HasQualifying(save, playerKey, subjectId, minCount, worstPose, minScore)
```

It succeeds if **one subject entry in one photo belonging to that player** meets
all three inclusive thresholds. Subject and normalized player ids use ordinal,
case-sensitive matching. Missing/empty player keys normalize to `player.local`.
The saved subject score is used; a different subject's excellent score does not
help. Counts are not summed across photos. The query consumes nothing.

| Saved fact | What it supports | What it does not establish |
|---|---|---|
| `PlayerKey`, `Number` | Album membership and lookup among current rows | A photograph of a particular human; a globally unique identity across saves |
| `GameTimeSeconds`, `RegionId` | A future reader can filter by capture time or region | Exact coordinates, a named haul-out, facing, aim, or proof of a Whelps location |
| `SubjectId`, `Count` | A recorded kind of animal and the total counted in that frame | Individual animal keys, unique animals across photos, or a per-animal pose list |
| Subject `Pose` | Pose of the animal with the highest pose x distance x centring quality; ties prefer the lower enum | That all counted animals had that pose, or even that this is the lowest pose enum among them |
| Subject `Score` | The capture-time score for that kind, including its count bonus | Raw quality, distance, centring, occlusion, or a recomputable score after tuning changes |
| Photo `Score` | Best subject score in the photo | The requested subject's score |
| `Thumbnail` | Optional RGB565 image with its own width/height header | Required evidence of qualification, machine-verified subject recognition, full resolution, or an exact screenshot replay |

`PhotoRequestTalk.AlbumHasOne` calls that query for **the local player**. The
current seal request asks for `wildlife.grey_seal`, count 2, pose no worse than
Alert (1), score at least 30. A photo with one well-placed resting seal and two
swimming/sliding seals can pass an even stricter count-3 / Resting condition:
the pose describes the best animal, while the count includes all three.

Today the helper does not constrain region, time, thumbnail presence, age of the
photo relative to the request, or whether it has served another request. A photo
taken before asking can qualify. Unknown historical subject ids survive load and
can be queried directly. Ordinary live capture still requires the camera's known
subject list. Missing/broken thumbnails are cleared without dropping good records.

The general quest system reads the request's existing flags. After asking,
`StageOf` thanks the player if either the pictured flag is set or the album
qualifies; a done flag wins first. Thus a remembered completion is distinct from
the current album query. No new generic quest condition is shipped here.

## Thumbnail and album budget

The shipped camera captures 48 x 34 pixels and admits 60 photos **per player**.
For each image: `2 + 2 * width * height` bytes (size header plus RGB565), then
`4 * ceil(rawBytes / 3)` Base64 characters. These ASCII characters each occupy
one UTF-8 byte inside the JSON string.

| Thumbnail payload only | One photo | Full 60-photo album |
|---|---:|---:|
| Raw RGB565 plus header | 3,266 bytes | 195,960 bytes |
| Base64 / UTF-8 JSON contribution | 4,356 bytes | 261,360 bytes (255.23 KiB) |
| Decoded `Color32` elements, if all decoded | 6,528 bytes | 391,680 bytes |

JSON field names, indentation, quotes, subject rows and other save data are extra.
The last row excludes array/object overhead and is not a measured memory peak.
Capture render targets, GPU textures and decode allocations are not benchmarked.
A second full player album doubles the payload; there is no global player-count
budget here. A full album rejects a new capture; it neither evicts nor renumbers
the existing photos. Loading does not trim an older album to today's camera cap.

These are bounds for **normal captures with the shipped camera**, not a universal
save-file limit. The format accepts older dimensions through 255 x 255 (130,052
raw bytes / 173,404 canonical characters per image). That permits 10,404,240
characters for sixty such images. Base64 whitespace can increase the stored
string further; total row count and subject/id string lengths are not load-budgeted.

## Replay boundary and findings left for review

For a fixed Def, camera aim, camera position and complete list of sightings,
scoring is deterministic. The wall clock argument only gates shutter readiness.
The schedule is deterministic from its seed, tide/time/weather and content.
Those guarantees do **not** make a live image a function only of current
`(seed, gameTime, position, facing)`.

The following locations refer to the audit baseline. Each issue has a passing
characterization case, with the failing stronger expectation stated explicitly.

1. **Incomplete replay inputs — policy PARKED.**
   `Assets/_Project/Code/Player/Photography/PhotoCameraModel.cs:87` retains steering
   in `Aim`. `Assets/_Project/Code/Environment/Wildlife/SealMind.cs:135` consumes
   prior approach state. `SealHaulout.cs:201` supplies real elapsed steps;
   `SealHaulout.cs:498` reports the last drawn positions, including phase drift.
   Failing expectation: equal current seed/time/position/facing always produces
   the same photo. A close approach followed by retreat leaves a SlidingIn seal
   where a quiet history leaves a Resting seal (fixture scores 45 vs 100).
   Steering also moves the frame while facing stays unchanged. The snapshot
   replay test deliberately starts from `Begin`; it does not prove live-host
   replay, partition-independent stepping, rendered pixels, occlusion or reload
   equivalence of unsaved approach state. Decision required: should any stronger
   replay promise include aim, approach and tick history, or should live behavior
   change? No behavior or persistence change is made here.

2. **A capture budget is not a load budget — policy PARKED.**
   `Assets/_Project/Code/Core/Photography/PhotoThumbnail.cs:128` decodes before
   checking dimensions and preserves accepted whitespace through callers.
   `Assets/_Project/Code/Core/Save/PhotoAlbumRows.cs:80` accepts any valid format
   size. `Assets/_Project/Code/Core/Save/SaveMigration.cs:948` preserves valid
   older rows and images without consulting the camera's capacity or dimensions.
   Failing expectation: every loaded player album is at most 261,360 thumbnail
   bytes. Sixty 255 x 255 images exceed it; a 1 x 1 image plus 4,096 spaces also
   exceeds its canonical image budget. Decision required: what limits and
   preserve/reject/canonicalize policy should apply to historical or oversized
   saves? Do not silently discard pictures or change v28 here.

3. **Saturated buffers depend on encounter order — selection policy PARKED.**
   `Assets/_Project/Code/Core/Photography/PhotoScoring.cs:119` admits first-seen
   kinds until full, then sorts only those admitted. With capacity 1, a swimming
   seal (55) before a resting gull (100) keeps the seal; reversing keeps the gull.
   `Assets/_Project/Code/Core/Wildlife/IWildlifePresence.cs:159` truncates in
   producer order (and the scratch array limits each producer before filtering).
   With one output slot, reversing resting/swimming seal producers changes
   the selected key and score (100 vs 55). Failing expectation: permutation
   invariance even after saturation. This audit does not establish that shipped
   content exceeds its current limits (32 sightings / 4 kinds by default).
   Decision required before extending content: keep first-seen admission or
   specify a stable selection/priority rule? No capacity or ordering is changed.

Photographable scene appearance and thumbnail capture fidelity remain with the
existing graphics tests and art review. This audit neither judges nor changes them.
