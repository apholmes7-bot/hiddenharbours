# First-week actor services

This is the Core-only half of slice 2 in [the co-op demo plan](../design/coop-in-the-demo.md),
following [ADR 0063](../adr/0063-coop-demo-authority-and-sync.md). An interaction can now
resolve catch destinations, condition and location for its named player. Existing gameplay
callers retain their solo path. No scene, prefab, input, HUD, transport or save writer uses
the new lookup in this change.

## Evidence and selection

Reviewed against `bd571ba5c7015086c3518cf911f310ff08f8986f`, save version 28. The
[first-week ownership audit](../design/first-week-state-ownership.md) is on this baseline.
The broader [member census in draft PR 1586](https://github.com/apholmes7-bot/hiddenharbours/pull/1586)
is **not** on this baseline; it was consulted at `352f72f5543a554b8624914215ff6952982ddaef`.
Neither inventory assigns numerical priorities. The ranking below follows the first-week
dependency order: land a catch, sustain its carrier, then identify where that carrier is.
It selects remaining gaps in the actor-service interface, not every later feature migration.

Paths and line numbers below refer to that baseline and are relative to `Assets/_Project/Code/`.

| Rank | Blocking assumption and failing case | Core seam supplied here |
|---|---|---|
| 1 | `Core/Services/GameServices.cs:827,877` exposes one catch hand and one personal hold. `Fishing/ClamDig.cs:503,633` reads them. With two actors, a guest's dig can target the host's hands or bucket. The ownership audit identifies this as loose catch / bucket custody, separate from world-container ownership. | `ActorStateServices.CatchHands` and `Hold` select the supplied destinations by `InteractActor.PlayerKey`. Resolving does not pick up, carry or unload anything. |
| 2 | `Core/Services/GameServices.cs:376,392,419` exposes one needs/body/strength context; `Core/Needs/CharacterFactors.cs:27` consumes it globally. `Core/Food/FoodEater.cs:62,66` defaults to it. A second actor's meal or work can change the first actor's condition if those default dependencies are reused. | `Needs`, `Body`, `Cleanliness` and `Strength` address the supplied player's existing services. Tests use the real condition classes with every personal dependency explicitly injected. |
| 3 | `Core/Services/GameServices.cs:896,965` exposes one current region and whereabouts provider. `App/RegionTravelCoordinator.cs:41,920` publishes one provider whose player pose reads the global region. When actors are apart, a query for one can describe the other. | `Whereabouts.Player` reads the addressed provider's live region and local pose. The existing `Whereabouts` value and `IWorldWhereabouts` contract are reused; the boat remains shared world state. |

The existing hands/bag seam already solves identity selection for those interfaces, so
it was extended rather than replaced. The audit's global debts remain real until their
callers migrate. No allowance was removed, widened or silently rebased to claim that the
playable game already supports two actors.

For the pending member census, the seven new personal-locator reads are confined to
`SinglePlayerActorServices.TryResolveState`. They are the explicit solo compatibility
adapter, not seven guest-safe global reads. Its future census reconciliation should name
that member and these seven accessors; it must not exempt a file or a module.

## Contract and compatibility

`IActorServices.TryResolveState(in InteractActor, out ActorStateServices)` is additive.
An older implementation returns `false` and an empty view through the default interface
method. `TryResolve`, the original `ActorServices` layout and its three-argument constructor
are unchanged. The solo implementation's original lookup is unchanged too: asking about
hands and bags does not initialize body, needs or cleanliness.

`SinglePlayerActorServices.TryResolveState` accepts only the existing `player.local` key
and reads the current solo services each time. It preserves each service's existing null
or lazy-default behavior. A guest, a differently cased key or an unknown key never falls
back to that player. No compatibility key is added to the save.

`ActorServicesByPlayer.Bind` has a new overload taking the personal view alongside the
existing hands and bag references. The old overload still works and binds no personal
capabilities. Rebinding replaces both views together. `Unbind` and `Clear` remove bindings
only; the supplied producers retain their state. There is no static session registry,
player-count assumption, automatic persistence, cloning or goods transfer. Keys are ordinal.

A successful lookup means the identity is bound. Individual capabilities can still be null;
the caller must refuse or defer that operation, never substitute a solo service. A view
contains references captured at lookup, so a new action resolves again after a rebind.
Within that view, location is read from the provider at action time, not cached as a pose.
Destroyed Unity producers read as null, following the existing hands-view convention.

The composition owner must supply independently owned personal services **and their
dependencies**. Two default `NeedsService` instances both read the same solo save; merely
constructing two instances is insufficient. The registry does not authenticate identities,
validate physical reach, arbitrate simultaneous grabs or discover aliased state hidden in
two providers. Those remain the host/request and feature-wiring slices. In particular,
`IWorldWhereabouts.Boat` and `RestoreBoat` are existing world operations, not a second boat
per player or permission for a guest to restore one. Adapters for a shared boat must use
the same authoritative boat state.

## Reused rules and remaining work

- `InteractActor.PlayerKey`, `IActorServices`, `ActorServicesByPlayer` and
  `SinglePlayerActorServices` remain the identity and compatibility path. The purse remains
  the one shared `IWallet`; it was not split by player.
- `NeedsService`, `BodyService` and `CleanlinessService` already accept injected dependencies.
  Their implementations, defaults, arithmetic and DTOs are unchanged. Independent in-memory
  DTOs in tests demonstrate routing; they do not implement a production guest save.
- `RodFittingBook` and `RodSkillBook` already take player keys. `RodFittingRows` already keys
  the existing rows by player and rod. A regression case changes and clears the guest's
  fittings for the same rod key and checks the host's row bytes are unchanged. No parallel
  fitting system, price, rod value or save field was added.
- `IRestQuorum` / `RestQuorumRule` already require every participant in a separate physical
  bunk, including players in different regions. `RestQuorum.ParticipantSource` is the existing
  roster seam. None of those rules or their tests is replaced by this lookup.
- `Core/Config/DemoWeek.cs:66-70` already gates the ending write on host authority. The host's
  evening word continues to end the demo through that path. This change supplies no new
  ending, pause or save authority.

The failures in the ranking table are **documented migration targets**, not fixes to their
gameplay callers. Additional concrete follow-ups:

| Source | Failing case | Required next boundary |
|---|---|---|
| `Core/Cleanliness/CleanlinessResponder.cs:69` and `Core/Needs/NeedKind.cs:55-65` | A guest's actorless `FishCaught` dirties the global cleanliness service; a needs-stage event has no player key for a listener to select the right body. Independent service state alone does not fix event attribution. | Actor-addressed events and consumers, before enabling these services for live guests. |
| `Fishing/FishingController.cs:126,140` | Skill and fitting select `_anglerKey`, but the held rod still comes from global hands. A guest can read its own fitting against someone else's held tool. | Route the acting hands through the existing actor-service lookup when the fishing feature migrates. |
| `Core/Save/SaveData.cs:283,309,395,405,426` personal rest/needs/body/cleanliness fields | A production guest record has nowhere to persist these personal fields independently. Two providers over `GameServices.Save` would alias them. | Parked for the separately approved save-format slice: how should the per-player record and migration be represented? No version is reserved here; save remains v28. |

The existing architecture overview is concurrently owned by draft PR 1025, so this
contract is documented here without editing that file.

## Proof and limits

`ActorStateServicesTests` runs pure catch/hold/location doubles and the real, fully injected
Core condition services. It checks solo direct-versus-addressed action traces byte for byte;
all public fields of the in-memory personal DTOs, exact numeric bits and catch freshness
are included. Two- and four-player cases run in both binding orders, check every unaffected
player after each actor's actions, and keep the clock, purse and boat shared. Further cases cover
live location reads, unknown identities, case-sensitive keys, absent capabilities, old
implementations, replacement, teardown and rejoining with the same retained producer.

The byte encoding is a test observation format, not the game's save serializer. It proves
the listed service behavior, not serialized save compatibility, networking or a rendered
scene. No native editor, scene, visual, two-PC or performance claim follows from these tests.
