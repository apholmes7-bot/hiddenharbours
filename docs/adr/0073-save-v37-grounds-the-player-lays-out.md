# ADR 0073: Grounds the player lays out, in save v37

Proposed 2027-01-01. Extends ADRs 0008, 0071 and 0072 (v36, which comes first).

The lot round the camper can be cleared, built on and worked, and was as Ginny left it after every load. The cafe, the
big lot, buildings and factory floors will need the same thing kept: what stands where on a ground, and what is in it.

Append `PlacedGrounds` and `PlacedThings`, listed in [the data model](../architecture/data-model.md). One shape for all of
them: a new ground, thing or kind of goods is a new id or name, never another step for it. What a kind remembers besides
its square, heading and goods goes in named numbers and words.

A thing that is one of its kind, such as a painted chest, has a number of its own (`PlacedGroundRows.NewId`). It keeps it, its
colour and what is in it when it is carried. Things that only count by their square have none; the lot's pieces today are such.

A line can say something about a ground before it is laid out, for instance that it is bought and for how much. `LaidOut` tells the
two apart; nobody guesses from what else the line holds. While a ground is open its own code writes the line, so what is said
of it then has to go through that code.

**What is written** is what was done and when. Fog and rain of past nights, how dry a fish is, how far a bed has grown, how
many eggs there are and how high the grass stands are worked out again, from those times, the world's seed and the clock.

**When.** On `SaveSnapshotting`, into every save, also while his region is away. A ground is written whole in place of
all its rows, so none is left behind and read twice. It writes only into the game it was read from: a lot that is still
standing when a new game begins cannot get into it. Each act on the lot holds writing back until it is done, so what
it takes (boards, coins) and what it gives are in one file.

**A thing that no longer fits** (the ground was redrawn) is given back: its boards and coins, and what was in it as loads
at the doorstep, also a ripe crop, eggs and dry fish as they are on the day of the load, and he is told. A half cleared heap gives
what clearing it would have. What the build does not know of it stays as a row marked `given_back`, so nothing is given twice. All of
it goes into one file with the rows. Never silently lost. Ids, goods and names a build does not know are kept and written back.

**A starting layout is only for games that have no laid out line yet.** A heap added to it later does not appear in them, so it is
settled before the switch goes on.

**Old saves** have no row: every ground is as it was found. With `GameConfig.CamperLotInGame` off nothing is read
or written and the rows stay as they are.

**Between builds.** A build without this step that opens a v37 file writes it back without the two lists, and the lot is
as Ginny left it again. Saves must not travel back to an older build.

The next schema change takes v38.
