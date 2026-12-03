# Surviving bootstrap registration after fixture reset

Contract for test-harness integration; no production reset hook is installed by
this change. Base: `bd571ba5c7015086c3518cf911f310ff08f8986f`. Follows the live-host
finding in PR 1644 and the [fixture cleanup census](fixture-cleanup-follow-up.md).

## Existing behavior reused

`GameServices.Reset` (1722-1788) clears service references and other process state.
It does not destroy surviving objects or replay their initialization.
`GameRoot.Awake` (57-75) registers clock, environment, wallet and config.
Its `OnDestroy` (108-116) unregisters only references it still owns, using
`ReferenceEquals`. Its own comments already explain why surviving singletons
cannot recover from a blanket reset just by waiting for Awake again.

`SaveService.Awake` (58-91) registers itself and installs responders;
`OnDestroy` (93-103) unsubscribes and conditionally withdraws its own registration.
`AudioDirector` registers in Awake, subscribes in OnEnable, unsubscribes in
OnDisable/OnDestroy and withdraws only its own slot. Recalling Awake or toggling
objects is therefore not a registration-only operation. It could reopen a save,
rebuild audio resources, restart the shell or duplicate subscriptions.

The contract reuses these ownership and identity rules. It introduces no new
production service-locator API, bootstrap scan, subscription policy or save format.
The executable sketch is private to `FixtureServiceRestoreContractTests`.

## Decision: capture registrations with explicit owners

After pending scene operations and delayed destruction settle, capture the incoming
persistent roots by identity. In the same non-yielding step, explicit per-slot
adapters may capture the value, its owning root, its declared lifetime and its live
registration lease. A root appearing later belongs to the fixture. Matching names,
component types, overridden Equals or an equal root count establish no ownership.

A registration qualifies only when all of these hold:

1. Its adapter explicitly declares bootstrap lifetime. A scene-owned service does
   not become eligible just because its object happens to survive or was reparented.
2. Its owner is the same root instance captured as incoming. A fixture fake, late
   bootstrap, ownerless managed object or null entry cannot qualify.
3. Both the owner lease and service are live at capture and restoration. The lease
   includes the same ownership, root, persistence and enablement rules under which
   the service was registered. A disabled subscriber that withdrew its slot has an
   expired lease even if its GameObject still exists.
4. The adapter reads a known reference slot without manufacturing a default service
   or mutating state. Do not reflect over every GameServices property: several
   getters lazily create services or return non-null fallback objects.

For Unity-backed owners and values, use Unity's native liveness comparison after
casting the interface/object reference to `UnityEngine.Object`. A managed wrapper
survives native destruction; C# interface null and `ReferenceEquals(value, null)`
alone are insufficient liveness checks. Use `ReferenceEquals` for identity and
ownership comparisons, not for native liveness.

## Restore outcomes

| Condition | Outcome | Slot write |
|---|---|---|
| Scene/fixture lifetime, late or missing owner, or no captured value | Ineligible | None; do not even read the slot |
| Owner/service dead at capture or lease expired before restoration | Expired | None; never recreate the host |
| Slot already contains the captured instance | AlreadyRegistered | None; no repeated registration |
| Slot is a true managed null and the captured registration remains eligible | Restored | Assign that exact reference once |
| Slot contains another reference, including a destroyed Unity wrapper | Conflict | Preserve it and fail the fixture with both ownership identities |

The executable model returns the conflict for an integration adapter to diagnose;
production callers do not use it. An integrating fixture must assert each expected
outcome rather than silently discard conflicts. A stale replacement is still owned
by another registration and must be withdrawn explicitly by its owner. Do not
interpret Unity fake-null as permission to overwrite it.

Repeated restore against the same occupied slot is idempotent. A second deliberate
slot reset may restore the same still-live ticket again. A ticket captured while
dead can never become valid merely because a later predicate returns true.
This is a synchronous main-thread boundary; no yield or await belongs between
the liveness check, current-slot check and assignment.

## Initial adapter scope and exclusions

| Registration family | Required ownership evidence / disposition |
|---|---|
| GameRoot clock, environment, wallet and config | Explicit incoming GameRoot plus the exact component/asset it published. Config surviving on disk is insufficient if its publishing root died. Each component also needs its own live check. |
| Save, licences and audio singletons | Exact incoming host and still-valid registration lease. Restore the slot only; never create a host, open/save data, call Awake, install responders or replay OnEnable. |
| Catch factory and other launch-only managed registrations | Excluded until an adapter supplies explicit launch ownership and lease evidence. A non-null object alone proves no lifetime. |
| Player/boat/hold/terrain/current-region/arrival and scene catalogs | Excluded. A newly loaded scene owns its registrations; never restore references to an unloaded scene. |
| Lazy defaults, stateful catalogs and composite properties | Excluded from a generic snapshot. Each needs its own state contract; do not read getters for census or replay their setters speculatively. |

An initial fixture integration must enumerate its actual adapters and their expected
outcomes. This table is not blanket permission to restore every surviving object.

## Teardown sequence and the limit of restoration

Settle pending operations; unload only fixture-owned scenes; destroy only introduced
roots; drain destruction; apply the fixture's explicit reset boundary; then restore
eligible incoming registrations. Assert incoming root identity and registration
outcomes. Partial setup and assertion failures must use the same runner-owned
teardown. If the setup never captured a baseline, it has no permission to classify
unknown objects as its own or restore unknown registrations.

Do not call `EventBus.Clear` during this operation. Incoming live hosts retain their
subscriptions. Introduced hosts must unsubscribe through their existing lifecycle;
any failure to do so is a separate reported defect. Restoration neither publishes
events nor installs handlers.

Restoring references **does not undo** Reset's clears of catalogs, wildlife/storage
directories, sleep/helm state or lazy services. It does not restore shell state or
mutations inside a surviving service. A fixture requiring those states must define
a separate scoped capture/restore contract or use a fresh session. `GameServices.Ready`
alone cannot prove that reset recovery is complete. A fixture must not adopt this
reference policy as a claim of full process-state isolation.

## Validation and remaining integration

The fifteen engine-independent cases cover exact identity, repeat and second-reset
behavior, conflicts, expired hosts/services, late owners, scene services, fixture
fakes, missing references, equality impostors and unchanged EventBus delivery.
They reset private slots, preserving unrelated process state.

Four normal EditMode cases additionally cover destroyed native owners, destroyed
components on live roots, destroyed replacements and the actual typed Save slot.
The Save-slot case clears only that slot and restores its incoming reference in
finally; its in-memory fake throws if asked to save. It deliberately does not call
global Reset and damage other fixtures' state. `RequiresUnity` labels these cases
for the offline evidence runner; they are neither ignored nor Explicit in Unity.

Offline execution proves policy selection, not scene or native lifetime behavior.
Native execution and application to the existing fixtures remain integration work.
GameServices itself is owned by PRs 1025, 1104 and 1573; the fixture ownership gaps
are recorded in the companion census. No production file or owned fixture is edited
to work around those changes. No pixel, asset, price, tuning or save-format change
is required by this contract.
