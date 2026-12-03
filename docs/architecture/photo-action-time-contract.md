# Photo shutter action time

This is the rule-5 audit and chosen action contract, based on main
`bd571ba5c7015086c3518cf911f310ff08f8986f`. It does not change runtime timing,
camera data, presentation or save v28. P3: a participant's counted actions must
mean the same thing when the host replays them.

## Finding: eligibility is counted state

Paths below are relative to `Assets/_Project/Code/`.

- `Player/Photography/PlayerPhotoCamera.cs:103,133-134` passes
  `Time.unscaledTime` to `PhotoCameraModel.Shoot`.
- `Player/Photography/PhotoCameraModel.cs:114-130` compares that reading with
  `_readyAt` before calling `PhotoAlbumRows.Add`. Consequently session uptime
  determines whether an album row exists, not merely how it looks.
- `Assets/Tests/EditMode/Photography/PlayerCameraTests.cs:292-300` compares two
  fresh cameras' first pictures. It proves scoring equality, not eligibility
  equality after a previous action. The cooldown case at lines 314-327 explicitly
  allows multiple writes at unchanged calendar time.
- ADR 0066 section 3 correctly separates scoring from eligibility, but section 5
  calls the cooldown presentation-only. That description is insufficient for
  authoritative counted actions. This audit does not silently amend that ADR.

Concrete failing trace: use identical camera data with cooldown `0.75`, raised
cameras, room in both albums, the same participant, frame and named sightings.
At calendar time `100`, first shoot with action argument `10` on both machines.
Both keep row 1 and set ready-at to `10.75`. At the same calendar time, replay the
second press at session readings `10.5` and `11`. The first machine returns
Cooling with one row; the second returns Kept with two rows. Scoring can be
identical while the saved album differs. The numeric values are a reproduction
fixture, not new tuning.

## Chosen contract

The host accepts an ordered shutter command for an authenticated participant.
It stamps the command with a session epoch, action sequence, calendar seconds,
and action seconds. The action clock is the host's running `IGameClock.FlowSeconds`,
sampled once on acceptance, not the guest's uptime or packet receipt time on each
machine. Calendar seconds remain the photo's existing timestamp. Aim and the
resolved sightings are explicit action inputs; they cannot be reconstructed from
seed and calendar alone because the player chooses when and where to point.

Within one epoch, action seconds are finite, nonnegative and nondecreasing.
Eligibility and scoring are deterministic given the previous gate state, the
ordered accepted commands and the authored camera data. Equal calendar time
alone does not specify an input history. Replay uses the stamped values and
accepted sightings; it never samples a live clock or wildlife source again.

Each participant has its own gate. The first valid attempt when raised is
eligible; subsequent attempts require `actionSeconds >= readyAt`. An eligible
attempt advances ready-at by the unchanged `ShutterCooldownSeconds`, including
an empty frame or full album, matching the current rule. A camera-down attempt
does not consume the gate. A duplicate command returns the first result and
never adds a second row or emits a second PhotoTaken. A stale epoch, unknown
participant, non-finite time or out-of-order command changes nothing.

The existing host flow clock supplies normal-speed seconds. An hour hold still
allows action time to run; pause refuses new shutter commands; a host rate change
changes action cadence consistently with world flow. A seek or load establishes
a new epoch and clears session gates and retry results, even if the seek goes
forward. Old-epoch commands are rejected. Cooldown and retry state stay transient;
no extra save field or schema version is required. This deliberately does not
promise cooldown persistence across quitting and loading.

`IGameClock` exposes flow, pause and seek, but no epoch notification. A bare
replacement of `now` with `TotalSeconds` would lock the camera during a held
hour. A replacement with `FlowSeconds` alone would retain an old ready-at after
loading an earlier time. The session authority must own the epoch lifecycle
before either replacement is wired.

Unscaled local time remains appropriate for aiming input, the flash and result
text. It must not be read by the host's album eligibility gate. No flash, colour,
thumbnail, input binding, scoring number or asset is changed by this audit.

## Implementation acceptance cases

| Case | Required counted result |
|---|---|
| Same accepted commands, different process uptimes and frame counts | Exact same outcomes, photo numbers and DTO fields |
| Before / exactly at / after ready-at | Cooling / eligible / eligible |
| Equal calendar time during an hour hold | Host action time alone controls readiness |
| Paused host | No accepted shutter action and no album mutation |
| Two or four participants at one action instant | Independent gates and explicitly addressed albums |
| Duplicate command, including an earlier refusal | Same result; no repeated write or event |
| Seek in either direction, load, disconnect/rejoin | Explicit epoch policy; no stale ready-at or old retries |
| Empty frame, full album, camera down | Preserve the current attempt-consumption rules |
| Invalid time, missing identity, stale order | No gate, album or flag mutation |

The existing exact cooldown and scoring assertions must be retained and migrated
to stamped action time when this lands. No allowance in the randomness guard or
one-player census is widened. The audit is complete; the live shutter defect
remains until the command/epoch integration is implemented and tested. This is
design for the counted-request slice of ADR 0063, not a second networking system.
