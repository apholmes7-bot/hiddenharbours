# ADR 0070 — Parked road vehicles and pallet support in save v33

Accepted 2026-12-20 with director approval. Extends ADRs 0008 and 0020.

A parked load needs a persistent support even when two trucks share a model. Author a world-unique
placement key and region on ParkedVehicle. Opt in the Nine Mile Creek loan. Scheduled trips and
unkeyed scenery retain their existing lifecycle. No transfer between regions is introduced.

Append RoadVehicles and six pallet fields as listed in [the data model](../architecture/data-model.md).
The owning components read the current save on region activation and GameLoaded and write on
SaveSnapshotting. Recompute the local point and height from the rated slot. Never persist suspension,
fork lift, speed or visual state. Keep hand cargo in DeckItems.

Migration adds an empty list. Zero support preserves ground semantics. Asset-free repair keeps the
first finite pose per valid key and clears malformed support without removing goods. Runtime resolves
the authored position or uses the ground fallback. Downgrading loses poses and support. The next
schema change takes v34.
