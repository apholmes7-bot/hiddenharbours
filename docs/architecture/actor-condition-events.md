# Actor-addressed condition events

Status: **Design for review; no runtime implementation or live guest wiring.**
Audited base: `bd571ba5c7015086c3518cf911f310ff08f8986f`, save v28.
This closes the condition-event design follow-up from
[draft PR 1641](https://github.com/apholmes7-bot/hiddenharbours/pull/1641),
inspected at `88b044d550e7b11ebb5fe9ae60e3071d102aff97`.
It serves P4 and P5: work and recovery belong to the person doing them.

A guest putting a fish in a bucket must change that guest's cleanliness only.
A needs transition must name the person whose condition changed, even when the
host is elsewhere. Adding an identity to an event is necessary, but insufficient:
the producer's state, the consumer's service and the displayed person must agree.

## Reuse and boundaries

Reuse [InteractActor.PlayerKey](../../Assets/_Project/Code/Core/Interaction/InteractActor.cs#L24)
and the [actor-service lookup](../design/first-week-actor-services.md). Keys are
ordinal, supplied by the session, independent of connection, position and time.
The [ownership audit](../design/first-week-state-ownership.md) already classifies
needs, body and cleanliness as personal. It does not make their events personal.

PR 1641 proposes `IActorServices.TryResolveState` and `ActorStateServices.Needs`,
`Body`, `Cleanliness`, `Strength` and `Whereabouts`; these are **not on this base**.
Build on that seam after reconciliation, without creating a second registry.
Its independent condition-service fixtures are the starting point for the proof
below. Two default service instances still share the solo save and dependencies.

Reuse `NeedsMath`, `CleanlinessMath`, the existing DTOs, curves, clothing and trait
rules, and the shared game clock. Keep the event bus main-thread-only. No numbers,
Def identities, saved fields, editor settings, art or presentation change here.
Save version 28 remains the version; this design reserves no future version.
The [demo plan](../design/coop-in-the-demo.md) and
[proposed ADR 0063](../adr/0063-coop-demo-authority-and-sync.md) retain authority:
two players first, a design that admits four, host authority over counted state,
only the host pausing/saving, and every sleeper in a separate bunk. A condition
notification cannot end the evening or advance the shared clock.

## Concrete failures on the audited base

Paths in tables are relative to `Assets/_Project/Code/`. Cases below are source
traces, **not executed two-player tests**.

| Source | Failing case | Required boundary |
|---|---|---|
| `Core/Events/GameSignals.cs:43-46`; `Core/Cleanliness/CleanlinessResponder.cs:69` | A guest's `FishCaught` has only an item. The responder calls `GameServices.Cleanliness.ReportAction`, dirtying whichever player owns that global service. | Carry the handling actor and resolve that actor's cleanliness. |
| `Core/Needs/NeedKind.cs:55-65`; `Core/Needs/NeedsService.cs:229,239` | Two independent needs services cross a threshold. Their `NeedStageChanged` values cannot say which body changed. | Bind the emitting service to an immutable owner; retain that owner in the event. |
| `Core/Cleanliness/CleanlinessResponder.cs:71-98` | A guest starts hauling or enters the sea. The host's work stretch or wash starts; another player's exit can end it. | Address both activity edges and both water edges to one player. |
| `Core/Cleanliness/CleanlinessService.cs:131,184-185,199,242`; `Core/Cleanliness/CleanlinessResponder.cs:49-65` | A guest begins a wash without soap. The event has no actor and the speech request uses the global player transform. | Owner-bound wash events; future feedback resolves the intended body, never the local transform by default. |
| `Player/StinkLines.cs:144-157`; `Player/PlayerFrothPresenter.cs:90-94` | A guest's needs/wash event wakes local stink sampling or directly replaces the local froth flags. Filtering the event alone leaves stink sampling on global cleanliness. | Bind the view and its sampled service to the same actor. Presentation work is deferred. |
| `World/Washrooms/ApplianceArt.cs:140`; `Core/Events/CleanlinessSignals.cs:21-22` | Every appliance hears the wash's soap flag. `StationId` is a station **definition** id, not the identity of one physical sink. | Future fixture routing needs an actor's validated station claim and physical fixture identity. A player key alone cannot select a sink. |
| `Core/Needs/NeedsService.cs:314-318`; `Core/Cleanliness/CleanlinessService.cs:328-332` | Two services constructed with defaults read the same `SaveData.PlayerNeeds` / `PlayerCleanliness`. Correct event labels could conceal shared state. | Explicit independent personal providers before any guest mutation; persistence remains a separate slice. |
| `Core/Body/ActivitySignalListener.cs:65-68,83-91,116` | Separate body listeners both hear an actorless haul, fight, deck-work or driving interval and report it to their body. | Migrate the whole body-activity family before enabling live personal condition. This document does not declare those other signals safe. |

The catch timing is intentional:
[CarryHands.TryGiveCatchTo](../../Assets/_Project/Code/Player/CarryHands.cs#L365)
publishes `FishCaught` only after successful physical stow. An in-hand landing
uses `CatchLanded`; it must not acquire another dirt bump from this migration.
`FreshCatchKept` is a separate fresh-landing fact. Moving dirt to either of those
signals would change the rule and is outside this identity-only design.

## Proposed event contract

Add the following members to each of `FishCaught`, `TrapHaulStateChanged`,
`OnFootWaterStateChanged`, `NeedStageChanged` and `PlayerWashChanged`:

```csharp
public string PlayerKey { get; }
public bool HasExplicitPlayerKey { get; }
```

Keep every existing constructor and payload member. Add an overload with a final,
required `string playerKey` for every existing constructor shape, including both
wash constructors. Preserve all existing payload normalization, including
`SoapMissing && !Soaped`. No event gains a transform, component or network object.

| Construction / lookup | Contract |
|---|---|
| Existing constructor or `default(EventType)` | `PlayerKey == InteractActor.LocalPlayerKey`; `HasExplicitPlayerKey == false`. Original payload and solo behavior remain unchanged. |
| New overload, valid key | Preserve the exact string; `HasExplicitPlayerKey == true`, including an explicitly supplied `player.local`. |
| New overload, null, empty or whitespace key | Throw `ArgumentException` before publication. Never silently replace an invalid explicit key with the solo key. |
| Unknown, departed or differently cased key | Reject/defer the action before mutation; a late notification is ignored by an unbound consumer. No fallback, broadcast, auto-registration or player creation. |

Use a private nullable key to distinguish legacy construction from explicit
construction; unlike `InteractActor`'s storage optimization, **do not collapse an
explicit `player.local` to null**. The explicitness bit distinguishes unmigrated
call sites. It is not proof of permission and is not a serialized identity.

For `FishCaught`, the key names the person performing this successful entry into
the hold: the actor stowing by hand, or the actor running the existing direct
landing route. It does not identify a container's owner or invent original-catch
provenance. If two people can hand a catch between them, the original fisher's
Notebook credit needs its own catch-chain design. Do not guess it from the stower.
For haul/water events the key names the person whose activity/band changed; for
needs/wash events it names the owner of the changed state. No current-view lookup
may replace it during delayed dispatch or a callback.

The legacy implicit key is meaningful only in solo composition. A future session
host path must require explicit attribution even for its local participant.
Every client keeps the same session key for a participant; a guest's own view
does not translate its key to `player.local`. The host derives acting identity
from the authenticated participant, not from a client-selected event field.

There is one event per existing emission point. Do not publish both a legacy
copy and an addressed copy, and do not bridge guest events into an implicit-local
event for old consumers. Events remain in-process notifications; a future wire
protocol has its own versioning and must not serialize these structs blindly.

## Service binding and mutation

Introduce optional injectable emission delegates on the two Core services:
`Action<NeedStageChanged>` on `NeedsService`, and `Action<PlayerWashChanged>` on
`CleanlinessService`. Omitted delegates preserve the current synchronous
`EventBus.Publish` behavior. Existing construction remains source-compatible.
All two needs and five wash emission sites use their respective delegate.

The future actor composition captures a validated, immutable key in each sink,
copies the unchanged payload into the explicit-key constructor, and publishes
once. Do not listen to the global bus and try to infer the owner afterward.
Do not use a mutable static "current actor" around a service call: synchronous
callbacks can re-enter with another actor. A host command may buffer these
notifications until commit; solo publication order remains exactly as today.

Resolve the actor through PR 1641's seam at each new action. A missing needs,
body or cleanliness capability is unavailable, even when the identity lookup
succeeds. Inject all personal dependencies: DTO provider, body, cleanliness,
traits and the actor's clothing view. The service's `.Local` clothing access must
be backed by an actor-bound adapter, never by the session viewer's wardrobe.
Clock, catalogues and authored settings can be shared. Stage baselines, wash/soap
flags and clothing-rate snapshots belong to the individual service instance.

Extract the existing responder's three condition effects into Core handlers with
explicit resolved dependencies. Their arithmetic and order remain unchanged:

| Input | Effect on the addressed cleanliness service |
|---|---|
| Successful `FishCaught` moment | One `ReportAction(FishHandling)`. No effect for failed stow, release or initial in-hand landing. |
| Haul phase `Hauling` | `BeginActivity(HardWork)`; repeated begin retains the existing no-op behavior. |
| Haul phase `Surfaced` | `EndActivity(HardWork)`, then one `ReportAction(Bait)`. |
| Other haul phase | `EndActivity(HardWork)` on that actor only. |
| Water band | Preserve `WadeCountsAsSea`, the configured/default sea station lookup and the existing conditional `EndWash`. No new threshold or ceiling. |

The installed solo responder remains a compatibility adapter. A session does
**not** install one global bus mutator per player. Its authoritative command
handler validates and applies the condition effect exactly once together with
the underlying action, then publishes facts. The solo mutation adapter and the
session command mutation path are mutually exclusive; notification subscribers
cannot apply the same effect again. In particular a received `PlayerWashChanged`
must never call `BeginWash` and spend soap again.

[EventBus](../../Assets/_Project/Code/Core/Events/EventBus.cs#L57) catches handler
exceptions and continues delivery. Successful publication therefore cannot prove
a counted mutation succeeded. The future command slice must own validation,
failure/rollback, ordering and retry results before live wiring; this design
does not implement transactions by adding an event field. Retry identity belongs
to that command boundary, not to `(PlayerKey, gameTime)`: two legitimate catches
can occur at the same held game time. A retry returns the first result, without
another dirt bump, soap spend or presentation edge.

On load/seek, continue the existing condition rebase rules, then establish each
service's stage baseline without inventing crossings. On unbind, detach that
actor's emitters/listeners; a stale callback cannot resolve to a replacement
participant. Session generation and pending-command cancellation belong to the
session owner. Disconnect recovery and durable guest state remain outside this
document; never silently reset them or reuse the key for another person.

## Publication and consumer migration inventory

The source audit found **16 direct publish sites and 23 subscription sites** for
these five event types. Counts exclude tests and comments; they are a bounded
inventory, not a reflection/alias proof. Paths below use the same source root.
Re-run the inventory against the eventual integration head.

| Event | Producer sites on the audited base | Subscriber sites that must be reconciled before guest publication |
|---|---|---|
| `FishCaught` (6 / 9) | `Fishing/FishingController.cs:855`, `Fishing/ClamDig.cs:368`, `Fishing/PlacedTrap.cs:255`, `Fishing/PotDeckWorkController.cs:378,602`, `Player/CarryHands.cs:385` | `Core/Cleanliness/CleanlinessResponder.cs:33`, `Core/Fishing/CatchRecord.cs:320`, `World/OnboardingDirector.cs:91`, `Audio/AudioDirector.cs:207`, `Player/DevToast.cs:71`, `UI/HudController.cs:234`, `Art/HoldCatchFillSource.cs:66`, `Boats/DeckContainerPresenter.cs:118`, `Boats/DeckIceBox.cs:68` |
| `NeedStageChanged` (2 / 1) | `Core/Needs/NeedsService.cs:229,239` | `Player/StinkLines.cs:132` |
| `PlayerWashChanged` (5 / 4) | `Core/Cleanliness/CleanlinessService.cs:131,184,185,199,242` | `Core/Cleanliness/CleanlinessResponder.cs:36`, `Player/StinkLines.cs:133`, `Player/PlayerFrothPresenter.cs:82`, `World/Washrooms/ApplianceArt.cs:112` |
| `TrapHaulStateChanged` (1 / 6) | `Fishing/TrapHaulController.cs:563` | `Core/Cleanliness/CleanlinessResponder.cs:34`, `Core/Body/ActivitySignalListener.cs:66`, `Player/PlayerHaulAnimator.cs:217`, `App/CameraFollow.cs:323`, `Boats/BoatBunk.cs:309`, `Boats/SternDeckGearPresenter.cs:170` |
| `OnFootWaterStateChanged` (2 / 3) | `Player/PlayerWalkController.cs:542,606` | `Core/Cleanliness/CleanlinessResponder.cs:35`, `Player/PlayerSwimAnimator.cs:127`, `Art/WadeSplashEmitter.cs:261` |

Migration must distinguish personal effects from shared-world observers. Local
catch cards and inner voice select the viewer; a visible guest's body selects
that guest; a world container still refreshes when any authorized actor changes
its contents. Blanket `PlayerKey == local` filtering would hide a guest's work
in a shared hold. Shared onboarding facts retain host authority, and catch logs
must reconcile `CatchLanded`, `CatchTakenFromHand`, release and fresh-keep facts
as one ownership chain. Container/hull/fixture identity remains distinct from
actor identity. Body activity also needs `FishingStateChanged`,
`DeckLoopStateChanged` and `ControlModeChanged` addressed before activation.

No subscriber listed here is changed by this PR. Adding keyed publishers before
these consumers are reconciled is prohibited by this design's activation gate.
PR 1650 owns current `CarryHands` presentation work; PR 1641 owns the proposed
state lookup. Reconcile their eventual heads rather than editing those drafts.

## Acceptance cases for the implementation slice

These are required tests, **not tests added or run in this documentation change**.
Start with `NeedsServiceTests`, `CleanlinessServiceTests`, `SoapTests` and
PR 1641's `ActorStateServicesTests`. Keep the existing precise assertions. The
rule being extended is ownership; threshold, cadence and numeric rules do not move.

| Case | Exact observation required |
|---|---|
| Solo compatibility | Run the same commands through current and addressed solo adapters. Compare every original event field in order, numeric bits and personal DTO bytes. Only new identity metadata may differ. Old constructors/defaults and both wash overloads retain payload behavior. |
| Explicit identity | Null/empty/whitespace throw; explicit `player.local` remains distinguishable from legacy; case variants stay distinct; unknown key produces zero mutations and zero fallback calls. |
| Two and four independent actors | Interleave actions at one game time in both binding orders. Only the addressed DTO changes; every other actor's bytes and baseline remain equal after each step. No cap or slot index is hard-coded into routing. |
| Catch handling | Successful stow/direct landing gives exactly one bump to its handler. Failed stow, release and in-hand landing give zero. Two distinct catches at equal game time give two bumps; retry of one accepted command adds zero. |
| Needs transitions | First tick establishes the baseline with zero events. A crossing emits exactly one original `(Need, From, To)` tuple for its owner. Eat/sleep immediate transition followed by unchanged tick adds zero duplicates. Two owners crossing the same threshold remain distinguishable. |
| Wash ordering | New wash emits one begin; same-station repeat emits zero and spends no more soap; switch emits old end then new begin. Activity interruption, explicit end and expiry each retain their existing edge/soap flags and owner. |
| Concurrent work/water | One actor's dry/idle edge cannot end another actor's wash/work. Check both `WadeCountsAsSea` settings and configured station absence. |
| Emission re-entry | A sink that acts for a second player cannot relabel the first player's subsequent event. Exactly one event per emission; no bridge creates duplicate local effects. Assert outside callbacks because the bus catches exceptions. |
| Lifecycle and authority | Unbind/rebind and separate sessions leak no handlers or baselines. Stale generation and forged participant requests mutate nothing. Guest receipt of a fact writes no save and spends no soap. A throwing observer cannot cause command replay. |
| Time and save boundary | Hold/pause add no elapsed-time drift; load/seek use existing rebase behavior. Compare state only in memory; assert no new save calls/schema fields/version. Event ids never use frames, wall time or random values. |

Record actual executed case counts in CI for the named fixtures. A zero-test
filter or a source scan is not a pass. Live two-PC and visual proof belongs to
the later wiring slice and its presentation owners; it is not replaced by this
Core test matrix.

## Delivery order and parked integration decisions

1. Review this contract; reconcile PR 1641. Implement additive payloads, bound
   emission and pure routing tests with no production guest publishers.
2. Reconcile the authoritative request lifecycle and each event family end to
   end. Preflight every personal provider and shared resource before mutation.
3. Have the feature/presentation owners migrate the inventory, then prove solo
   parity and two-player isolation. Only then enable live guest publication.
4. Handle guest persistence in the separately authorized save slice.

The design item is complete without choosing a save layout or changing a look.
The following integration work remains parked, with explicit questions:

- **Persistence:** How will the approved per-player record retain needs, body,
  cleanliness and disconnected activity state? ADR 0063 reserves this for the
  save decision; v28's flat fields cannot store a second independent player.
- **Soap custody:** `CleanlinessService.cs:180` spends through the save-backed
  `SoapStock`; `SoapStock.cs:53-59` uses the supply locker. Which physical soap
  stock may each actor reach at the station? Do not clone stock per actor or
  infer access from a shared save. Keep existing solo behavior until goods and
  condition owners supply an explicit stock/access contract.
- **Fixture presentation:** Which stable physical station claim drives a wash
  view when two copies share one `WashStationDef.Id`? This requires the world
  and presentation owners; no sink art, animation or plate is changed here.

Validation for this document: source references and event-site inventory checked
against the named base, relative links checked, and a hostile diff review limited
the change to this document. No Unity, EditMode, PlayMode, rendered plate, build,
save serialization or two-PC session ran. There is no claim of runtime co-op safety.
