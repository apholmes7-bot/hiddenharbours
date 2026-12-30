# The angler's held rod

On main `bd571ba5c7015086c3518cf911f310ff08f8986f`,
`Assets/_Project/Code/Fishing/FishingController.cs:140` combines the angler's
fitting entry with global hands. A guest with a different rod therefore gets the
local participant's rod with the guest's line/reel, then the guest's skill.

`ActorHeldRod.TryRead` resolves hands through the existing Core `IActorServices`
using the same explicit key supplied to `IRodFittingBook.For`. It delegates
everything about rod choice, hand order and profile composition to the existing
`RodFit.TryReadHeld`. A missing or unbound identity cannot fall through to local
hands and does not query a fitting entry. No hands are cached between casts.

`FishingController.ConfigureActorServices` supplies a session directory. The
default `SinglePlayerActorServices` adapter reads today's existing solo hands;
solo held-rod numbers remain bit-identical. An explicit guest must be bound. The
existing configured-profile override still wins, and a rig with no resolved
held rod retains its existing authored fallback. No guest scene, input or
network binding is introduced here.

Rod fittings and skill books, session reset behavior, cast snapshots and every
rod/profile value are unchanged. Skill is still applied once, after the held
rod and its fitting have been captured. The directory and solo adapter are
reused unchanged; the related actor-state extension in draft #1641 is not a
dependency of this branch. Catch destinations and other global fishing callers
are outside this held-equipment lookup and are not claimed as fixed.

The controller regression that formerly gave a peer the global rod now binds
that peer's own hands containing a distinct rod object of the same type. Its
exact expected fitted/skill profiles and bit comparisons remain. This migrates
the identity fixture to the new rule without weakening the numeric contract.
New pure tests compare every profile field's floating-point bits, exercise both
participant orders, rebind and unbind, missing identities, absent hands, fitting
book session replacement and unchanged skill addition. The native controller
and authored-part cases still require Unity/CI; standalone arithmetic does not
claim their engine lifecycle coverage.

No object is picked up, transferred or redrawn by the lookup. No art, tuning,
price, save field or save-format change is included; save stays v28.
