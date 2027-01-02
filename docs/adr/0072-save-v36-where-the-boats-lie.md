# ADR 0072 — Where the player's boats lie, in save v36

Proposed, 2026-12-31. Asked for by the project's owner: "I would like the game to remember where your boats are".
Extends ADRs 0008 and 0037.

Until now a save knew which boat he uses and not where any boat lies. After a load the one in use was at the pier,
and every other boat he owned was nowhere to be seen.

**What is kept.** Append `BoatPlaces`, listed in [the data model](../architecture/data-model.md): for each boat he
owns her region, place, heading and what holds her.

**The ice.** Asked for by the owner on the same day: "We should save all of the players actions so yes". Append
`BoatIce`: for each boat of his the game second her ice gives out, and whether her lid is on. The ice melts by the
clock alone, so that second is both the amount and the melting. It is kept as it stands now, like the catch that lies
on it, and not as of the last rest. Older saves start with none. Fish that an older save calls iced went on keeping for
ever after a load, with no ice there; it now starts to turn at the load, as fresh as it was saved. A boat that is his
no longer takes her ice with her.

**The pot on a deck.** Append `DeckPots`: for each boat of his the pot being worked on her deck, with all that came up in
her and how far he has got with each. Her row in the water goes when she comes aboard, as before, and this one takes its
place; so she is in the save once, always. Sizes, eggs and what may be kept are not saved but worked out again from her own
numbers and the day she was hauled. A load puts her back and stows nothing. When he changes boats each boat keeps the pot
on her own deck, and it counts among his; the drawing of a boat he is not using does not show it. Leaving the region still
squares her away. If a boat is his no longer, the pot is in his locker again with her bait, and what was in her is gone.

**The cabin lights.** Append `BoatLights`: for each boat whose switch he has pressed, on or off.

Her sails need no row: they are up while she is being sailed and down when she is held, which follows from the rest.

**Small numbers.** Asked for by the owner on the same day. Append `Numbers`: one list of keys and values, like the
yes/no notes but with a number. Every key belongs to a family in [the register](../architecture/save-number-keys.md),
which is append-only. It holds:
- the prices he pushed down by selling, with the day each market was last settled. Quit and Continue no longer brings
  a fresh price, and a market he is away from recovers by the clock;
- the day a neighbour last said each line to him. A line about one event is said once in a game; ordinary small talk
  (marked on the line) comes back after 14 days, a number in `NeighbourTalkSettings`;
- the headlamp, on his head or not, lit or not;
- the minutes worked on a mending job of the dory that is not finished. He takes the makings in hand again and goes on;
- which trailer hangs on which truck. Where a trailer stands goes into `RoadVehicles`, under her own key. A region
  walk no longer parts them. On a load a loose trailer nobody could fetch at a day's low water stands at home again,
  one past the region's edge is brought inside, and a pair found apart is joined where the truck is;
- two families for the dirt track, best times and the day its coins were paid, which nothing writes yet.

No row means what the game did before. A key a build does not know is kept. A thing with a place, a list or contents
does not go in here. A later number takes a new family and no new schema step.

Still not kept: the weight of each single fish in a hold.

**When.** At each rest, all boats together, in the same write that keeps the bed he slept in. No other save touches
the rows: a load puts him in that bed, and his boats where they lay that morning. So whatever he could reach that
morning he can reach again. Keeping the true place of some boats and an older one of others could leave him ashore
with every boat on an islet; that is why it is one moment for all.

What is in and on a boat, her fuel and her mending are saved as they stand now, by boat and not by place. So a fish
moved from one boat to the other since the rest stays where he put it, and only the boats go back.

**No row, or a bad one.** A boat got since the last rest, a boat of an older save, and a row that cannot be used (no
such region, ground the sea never reaches, inside a wharf or a wall) all give the same answer: her home place, an
asset per boat (`BoatHomeDef`). The boat is never dropped. If he wakes in another region than he slept in, which is
still not built, the boat in use is at the region's own mark with him, as before.

**Every boat has a home.** Each boat the player can own must have a `BoatHomeDef`; a content test fails for a new boat
without one. Should one still be missing, the code looks for any place that will take her rather than leave her out.

**At the title nothing is settled.** The island stands behind the title with the save already read. No boat is laid,
drawn or changed, and nothing is written, until he chooses Continue or New Game. The first build of this step
(09e4cec8785) did settle them there and could lose what lay on a deck: it must not go out by itself.

**His boat.** The boat he uses changes when he steps aboard her, or takes her line or tiller. Standing beside another
one changes nothing: not the save, and not what a buyer is shown.

**Slept aboard.** The older saves' one known place, the boat he slept aboard, becomes her row. On a load she lies
there and he wakes on her deck. Before, she was put back at the pier and he on the shore.

**The upgrade** adds that one row or an empty list and changes nothing else. The next schema change takes v37.

**Between builds.** A build that does not know this step writes the file back without the list. The boats then start
at their home places once more; no boat, catch, money or fuel is lost either way.

**Playing together.** The list belongs to the host's game. A friend's own boat would need rows that say whose she is;
nothing is built for that here.
