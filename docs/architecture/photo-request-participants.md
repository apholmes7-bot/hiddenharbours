# The photo request follows its participant

On main `bd571ba5c7015086c3518cf911f310ff08f8986f`,
`Assets/_Project/Code/World/Photography/PhotoRequestTalk.cs:170-171` discards both
fields of `PhotoTaken` and re-checks the local album. If a guest takes a poor
photo while the local participant has an earlier qualifying photo, that guest
event marks the local request pictured. The inverse also fails: a guest's good
photo never reaches a guest context.

The existing local-only `AlbumHasOne`, `StageOf` and `MarkPictured` methods remain
compatibility wrappers. The explicit overloads accept a participant key and a
caller-supplied flag context. Missing identity is refused before the album
helper's legacy local-key normalization can apply. Exact ordinal identity is
used; a differently cased name is a different participant.

The event overload also checks that the event belongs to the supplied context
and references a kept row owned by that participant. It then re-checks that
participant's album, retaining recovery from missed earlier messages. A duplicate
event marks nothing twice. Thresholds, asking, thanks and payment are unchanged.
An event marks pictured only; it does not pay, set done, add photos or save.

The installed watcher supplies the existing local flag context explicitly.
Guest events cannot trigger it. This preserves the existing test that a guest's
picture does not answer the local request. A host handling a guest can call the
same overload with that guest's context; tests provide independent in-memory
contexts and one shared album. It is the caller's responsibility to bind the
correct context and authenticate the participant. This API is not authentication.

No global guest-to-local flag fallback, new flag naming scheme or guest
persistence is introduced. Live guest context binding and persistence remain
with the later session/save slice of ADR 0063. Existing conversation calls still
use the solo wrappers. No quest data, reward, notebook layout, thumbnail, save
format or presentation asset changes. The related
[action-time audit](photo-action-time-contract.md) describes the separate live
shutter timing defect and the chosen future command contract.
