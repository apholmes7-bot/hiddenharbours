# ADR 0071 — Things set down ashore in save v35

Accepted with the owner's approval, 2026-12-25. Extends ADRs 0008, 0020 and 0070.

A rod, bucket, can or other placed thing that he sets down ashore went back to its scene spot on a load. A thing in
a hand or on a deck was already kept (v30). It now stays where he put it.

Append `GroundItems`, listed in [the data model](../architecture/data-model.md). The hands write a row when he lets
go of a thing ashore and remove it when he takes it up; a can's litres are read again on SaveSnapshotting. A
container's catch keeps its one home in `StoredContainers`, by the container's id, so moving its row can neither
copy nor lose fish.

On a load each thing is laid back once its own region and the region it lies in are there. A thing that lies in a
region he is not in waits out of sight, so it is never also at its scene spot. A thing from a region that has not
been loaded this session appears when that region loads, as a held thing already does.

The list holds at most 64 rows; only things a scene placed can have one, and there are far fewer. Past the limit
a thing goes back to its scene spot. Repair drops rows with no name or place, second rows for one thing, and rows
for a thing that is in a hand or on a deck.

The upgrade adds an empty list and changes nothing else. v34 is kept for the notebook's conversations, which add
their own list; either step may land first. An older build loses the places and no contents but a can's litres.
The next schema change takes v36.
