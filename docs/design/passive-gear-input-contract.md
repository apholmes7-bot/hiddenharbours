# Passive gear arithmetic and resolver input contracts

Review against main `bd571ba5c7015086c3518cf911f310ff08f8986f`, following
[coverage findings F1–F5](../verification/fishing-behaviour-coverage.md#findings-descriptions-only-no-implementation-fixes).
This specifies the domain callers can rely on today and records unsafe behavior
outside it. It changes no placement decision, stock limit, size math or tuning.
Tests create memory-only DTOs; no save file is read, written or migrated.

## Finite depth: supported inputs and current failure cases

For finite depth `d` and finite minimum `m`, `TrapPlacement.IsDeepEnough` means
`d >= m` when `m > 0`, otherwise `d > 0`. Equality at a positive minimum is
accepted; zero or negative water depth is refused. A nonpositive finite minimum
means any strictly submerged position, not permission to place on dry ground.

The caller's supported domain requires finite position/time, finite sampled
water level/elevation, a finite **result of their subtraction**, and a finite
minimum. Checking the two samples alone is insufficient: `float.MaxValue -
(-float.MaxValue)` overflows to positive infinity. A valid depth does not certify
habitat, bottom type, bait, ownership or physical transfer.

Current implementation is a comparison, not a validator:

| Depth | Minimum | Current result |
|---|---|---|
| NaN | 1 | false |
| +Infinity | 1 | true |
| -Infinity | 1 | false |
| 1 | NaN or -Infinity | true |
| 1 | +Infinity | false |
| +Infinity | +Infinity | true |

`PassiveGearInputContractTests` pins these observations separately from the
finite cases. They are defect witnesses, not an approval of infinite placement.
An eventual finite-input enforcement change must reject invalid samples and
invalid computed depth **before spending stock/bait**, with integration evidence
that those counts remain unchanged. Silently substituting zero, a maximum depth,
or a different minimum would invent gameplay. PR #1520 already owns placement
validation work; this review does not edit that file or duplicate its fix.

## Stock: representability is not a gameplay cap

For `PotLocker.AddOwned` and `StartingBait.Grant`, supported stock has one row per
canonical id, nonnegative counts, positive accepted grants, and a mathematical
sum no greater than `int.MaxValue`. Missing rows start at zero. The representable
maximum is an arithmetic boundary, **not** a newly approved quantity limit.
Existing null/empty-id/nonpositive-grant rules remain unchanged.

Check a proposed sum in a wider type, including all repeated rows in a bait
grant, before relying on that domain. Sequential grants are not a transaction:
today a later overflowing row does not undo earlier mutations. Current failures:

- A maximum pot count plus one returns and stores `int.MinValue`.
- A maximum bait count plus one stores `int.MinValue` and still reports one row
  touched. A fresh batch containing maximum then one touches two rows and wraps
  the same single stock record.
- Availability is `owned - deployed - max(aboard, 0)`. Negative availability is
  meaningful existing debt and must not be clamped away. But even nonnegative
  inputs can underflow: owned zero, two deployed, aboard `int.MaxValue` returns
  `int.MaxValue` and can falsely appear available. One deployed is exactly
  `int.MinValue`, still representable. Reads do not mutate the blob.

The supported domain for availability additionally requires the mathematical
result to fit in `int`; compute the entire expression in a wider type when
checking this precondition. Do not infer safety from each input fitting in `int`.

The tests cover exact maximum creation/addition, refusal of nonpositive pot
grants at maximum, both overflow paths, repeated bait grants, and the exact debt
boundary. Tests named `Legacy...` or `...Beyond...` preserve evidence of unsafe
current behavior, to be **migrated to explicit refusal/preservation assertions**
when a separately reviewed implementation changes that rule. They must not
be deleted or weakened to accept arbitrary results.

Follow-up decision required before implementation: whole-batch versus per-row
refusal for a bait grant, handling of already-invalid historical rows, and the
failure signal for existing callers. A candidate policy is rejection with no
mutation; saturation would silently discard owned goods, and unchecked wrapping
can create false availability. No saturation, cap, save repair or API change is
authorized by this arithmetic review. Other stock APIs are not certified here.

## Size windows and legacy resolver depth

`DeckWork.SizeMm` sorts its two **finite, representable-span** endpoints before
interpolating by `U01(hash)`. Reversing 60 and 140 therefore gives the same size:
hash zero gives 60, `0x80000000` gives 100, `0xc0000000` gives 120. Equal endpoints
remain that endpoint. The old source comment's `max <= min` collapse claim is
incorrect for reversed endpoints; PR #1520 owns its correction. This branch
documents and tests the actual math without touching its file. Nonfinite inputs
or a span/subsequent result that overflows are outside this size review.

The three-argument `CatchResolver.Resolve` forwards its **unchanged context**
and `DepthDropSettings.Default`. Depth-less contexts are neutral; depth-bearing
contexts use the default affinities. The explicit-settings overload permits
different settings; it is not the switch that enables depth. Its XML comment is
corrected accordingly. `CatchResolverDepthContractTests` chooses a draw between
flat and weighted boundaries so stripping depth would fail, compares both
overloads, and asserts one draw each. It derives the distinguishing draw from
current settings rather than freezing their tuned values.

## Existing zero-weight fix

F1 was fixed in merged PR #1512 (main commit `12e832be7e`). The walk skips
nonpositive effective weights; spawn-weight flooring remains distinct. Existing
`CatchResolverBoundaryTests` cover zero bait/lure affinity at zero draw,
all-zero pools consuming no draw, and positive cumulative boundaries consuming
exactly one draw with equality belonging to the preceding positive candidate.
No duplicate implementation or changed random-stream rule is needed.

## Proof boundary

The new arithmetic fixture is suitable for execution against the unmodified
compiled production assemblies without an editor. The depth-resolver fixture
uses native ScriptableObject construction and requires native EditMode execution;
source compilation alone is not a pass. Execution counts and CI status are
reported in the PR. No scene, art, save schema, runtime arithmetic or tuned
number changes in this review.
