# Superyachts

Three yachts a player can own at the very top of the ladder, the boats they carry inside them, a helicopter for each, and the places ashore where it can set down. The art is in `docs/art/rigs/superyachts-1/`. The lists for the game side are in `docs/art/superyachts-1-intake.md`.

**This is a design and its art. Nothing of it is in the game**, and it belongs to the last chapter (M4 in `docs/roadmap.md`): nobody should build it before the ladder below it stands. It is written down now so that ports, regions and the save can leave room for it.

**Settled by the owner on 25 December 2026:**

1. The yachts and their boats float at the depth they are drawn.
2. Their home port is New Scotland's planned yacht quay. Kingsbridge comes second, and the digging there for the 104 can go ahead.
3. The helicopters fly out 2.5, 3.8 and 6 km, and only to places the player has already reached by sea.

## Why they are in the game

After years of wet boots, low roofs and a bunk under a wheelhouse window, the player steps over the rail of a ship where nothing smells of bait. That contrast is the whole point. She is a home, not a tool: she earns nothing, catches nothing and carries no freight.

- **From Dory to Dynasty:** the dory should be able to come alongside her. The best moment she has to give is being rowed out to.
- **Cozy but with Teeth:** she is warm and dry, but she draws up to four and a half metres. Most harbours in the game are closed to her. She lies off, and the player still needs a small boat, a tide table and an eye on the wind.
- **Living, Working Coast:** she is a guest in a fishing harbour. She lies outside it with her lights on; she does not take a working berth.

## The three

| | Length x beam | Draws | Shape | Belongs to her |
|---|---|---|---|---|
| **The 58** | 58 x 10.2 m | 3.0 m | Sharp and angular: a grey hull, white blade-edged terraces, dark slanting glass. A piece of her side folds down as a bathing platform. | A twin-hulled open boat, 7 m, that runs out of her stern down a slip; a light helicopter for a pilot and two |
| **The 78** | 78 x 13.0 m | 3.8 m | Soft and sculpted: a dark blue hull whose edge sweeps down to a low stern, white decks like shells, teak, four small terraces that fold out of her sides. | A covered launch, 8.9 m, out of a door in her port side; a helicopter with a shrouded tail for a pilot and four |
| **The 104** | 104 x 15.2 m | 4.4 m | Bold: an upright bow, a white hull with one long black window, overlapping coloured roofs like the scales of a fish, five terraces. | A landing launch with a bow door, 11 m; a low saloon launch, 9.6 m; a sailing dinghy, 4.2 m; the largest helicopter, for a pilot and six |

Each has five colourways. Her boats and her helicopter are painted to match, so one choice dresses the whole set. None carries a name, a flag or a maker's mark; each has a plain place on her stern for the name the player gives her.

## Coming aboard

There are four ways, and each is drawn:

1. **From a wharf:** a gate in the rail abreast of the after deck, on either side, and a gangway.
2. **From a small boat:** the side stairs come down to a small stage just above the water, on either side.
3. **From the water:** the swim platform at the stern has a ladder under water and a warm shower.
4. **From the air:** the pad on the foredeck.

Stairs and gangway of one side share a gate, so it is one or the other. On the 78 those on her port side hang in front of her tender door, so while the launch is going out both stay up. On the other two nothing meets.

## What there is to do

A deck without something to do on it is a corridor, so every deck has at least one thing. Where the game already has the action, the yacht uses it; the points of use are in each walk file.

| Place | What the player does | Already in the game? |
|---|---|---|
| Pool, hot tub | Swim, tread water, sit in the warm water; take the cover off, put it back on | Swimming yes; sitting in water and the cover, no |
| Sun beds, sun pads | Lie down | The lying pose, yes |
| Bar, fire bowl, outdoor table | Pour a drink, sit, talk, warm hands | Yes. There is no eating at a table yet |
| Swim platform | Dive in, climb out, shower, take a paddle board | Climbing out yes; board and shower no |
| Fold-out terraces, side platform | Sit at the water’s edge, climb down the ladder, step into a small boat | Climbing out yes; opening them is new |
| Galley | Cook, put away the catch | Yes |
| Owner's cabin, guest cabins, crew cabins | Sleep. Every sleeping place has its own id, which the two-player sleep rule needs | Yes |
| Gym, library or games room, cinema | Work out, read, play | Gym designed (`gym-workouts.md`); the rest is new |
| Wheelhouse | Steer, look at the instruments | Yes |
| Tender garage | Send the boat out, take her back | New |
| Helicopter pad | Fly | New |

## The boat in her side

A tender leaves in five beats. The player can watch it from the deck or do it from the garage floor.

1. Any side stairs in the way go up.
2. The door swings open: up and out at her side, or up at the stern.
3. Beams or rails run out over the water.
4. The boat goes out along them on her cradle, roof lowered.
5. She is let down until she floats, and the roof goes up.

Two boats leave more simply. The 58’s slides down a slip in the stern and is afloat when she reaches the end of it. The 104’s saloon launch and her dinghy have no roof to lower; the dinghy goes out with her mast laid down.

Coming home is the same, backwards. The door and beams must be closed before the yacht may get under way. The check in the kit moves each boat out in small steps and tries her against every part of the yacht; the sizes left over are in its output.

## The helicopter

The rule, in the owner's words, is that it can land at most places within a certain distance, on certain yachts, that each region has one safe spot, and that it can always go back to any yacht the player owns. Worked out:

- **It lives on one yacht** and leaves from her pad. It is hers: a unique machine for each.
- **How far:** one number for each machine, kept in data for the owner to change:

  | | Flies out to | What that reaches |
  |---|---|---|
  | The light one | 2.5 km | From the anchorage in the South Water: all five landing places of today’s game and West River |
  | The middle one | 3.8 km | The next coast along. From that anchorage: Kingsbridge, Port St. Aubin, Port Harding. From the city: Martin Islands, East Point, Hollett’s Harbour |
  | The large one | 6 km | From the city: every place on the world chart. Never from one end of the chart to the other: New Scotland to Kingsbridge is over 8 km |

  Measured in a straight line on the world chart (pull request 2005), from the pad to the landing place. The yacht carries the circle with her: to reach farther, move the ship first. At 20 m a second, a little slower than the plane the chart reckons with, the longest flights take two, three and five minutes. The distance limits only the way out.
- **First by sea:** the chart has settled that a plane ticket can only be bought to a place the player has already reached by sea. The same rule holds for the helicopter, for the same reason: first you earn the way, then you may skip it.
- **Where it can land:** the one marked place in each region (below), or the pad of any yacht the player owns.
- **It can always go home.** If the yacht has moved, it finds her. A player is never stranded by a yacht that was towed, seized by the tide or sailed by a crew.
- **The 58 takes only her own.** Each pad has a free circle, and the check proves it for every machine on every yacht. The smallest helicopter may land on all three yachts. The other two may land on the 78 and the 104, never on the 58: her house stands 5.8 m from the middle of the pad and they need 6.0 and 6.6 m.
- **Which way round:** on the 58, and with the 78’s own machine on the 78, she comes down with her nose forward or aft. Straight across the ship her tail would meet the rail.
- **Weather:** no flying in fog, a gale or lightning. The sea keeps its teeth; the player takes the tender instead.
- **Tied down:** left on deck it is lashed to four rings and covered. It should not fly off, or be flown, covered.

| | Seats | Length | Rotor across | Lives on |
|---|---|---|---|---|
| The light one | a pilot and two | 7.0 m | 7.8 m | The 58 |
| The middle one, with a fan set in her tail | a pilot and four | 9.5 m | 10.0 m | The 78 |
| The large one, two engines | a pilot and six | 11 m | 11.2 m | The 104 |

The rotor is three separate layers: still, turning slowly, and at speed as a few broken rings. Nothing is half see-through. People aboard are seen only through an open door, or in the cut with the roof lifted.

## Landing places ashore

The rule is one marked place in each region, 16 x 16 m, in three kinds: a mown field, raked gravel, and a corner of a quay. All carry the same mark as the yachts’ own pads, a ring and an H, so a player learns it once. The same few things stand on all of them: a wind sock, low edge lights, a small gate, a bench. It should be quiet enough for a fishing harbour that a visitor could mistake it for a field with a wind sock, because that is what it is.

It must lie clear of roofs, trees, wires and boats' masts, and a player must be able to walk from the gate to the road.

Seven spots are proposed so far, five of them in the game as it is. Coddle Cove and Harbour Mouth are still to choose. The six far ports (East Point, Martin Islands, Hollett’s Harbour, Port Harding, Port St. Aubin, Kingsbridge) have none yet, because their plans are still open; where the world chart puts a runway, the end of it will do. The reasons, and what is still to be looked at, are in `docs/art/rigs/superyachts-1/landing/sites.json`. None has been walked in the game.

| Region | Kind | Middle of the circle | Where |
|---|---|---|---|
| Cumberland | field | (160, -20) | the open grass between Rocky Point Road and the lodge’s west lawn |
| Finnigan’s Landing | gravel | (210, 186) | rough pasture north of the freight yards; a path has still to be drawn |
| Nine Mile Creek | field | (-154, 24) | below the parish hall, between Route 91 and the campground |
| Rice Point | field | (126, 50) | the back field, north of Route 91 |
| St Peters Island | field | (-12, -24) | the meadow between the Storm Pond and the Heath Path; not in a south-west gale |
| New Scotland (planned) | gravel | (-153, 147) | the west heath above the shore road, clear of the city plan too |
| West River (planned) | field | (4, 8) | the mill field |
| Harbour Mouth (planned), Coddle Cove | - | still to choose | nothing to measure yet, or only crops |
| The three waters | - | none | open sea: she lands on a yacht |

No region needs the quay corner yet. It is drawn for a port that has no field.

## Where she can lie

She needs a quay a tenth longer than herself and one metre more water than she draws, at the lowest tide. The lowest tide is 2.2 m under mean water in every region.

| | Quay | Water at the lowest tide |
|---|---|---|
| The 58 | 64 m | 4.0 m |
| The 78 | 86 m | 4.8 m |
| The 104 | 115 m | 5.4 m |

**Harbours in the game now**

| Place | The 58 | The 78 | The 104 |
|---|---|---|---|
| Finnigan’s Landing, Long Quay (222 m, 8.0 m of water) | while the packet or the tanker is away | while the 60 m packet is away | while the tanker is away |
| Finnigan’s Landing, Passenger Mole, south side (176 m, 8.0 m) | while the liner is away | while the liner is away | while the liner is away |
| Finnigan’s Landing, outer face of the great marina (126 m, 5.5 m) | while the 75 m yacht is away | while both large yachts are away | on paper only: 0.1 m to spare |
| Rice Point, trawler face (38 m, 4.8 m) | no, too short | no, too short | no, too short |
| Cumberland, marina (42 m, 3.8 m) | no | no | no |
| Nine Mile Creek, north wall (84 m, 1.6 m) | no, too shallow | no | no |
| St Peters, east wharf (1.8 m) | no, too shallow | no | no |

So today she lies alongside in one port only. Finnigan’s Landing cannot be reached by sea in the game yet, so until it can, **she always lies at anchor and the player goes in by tender.** That suits her.

**Where she anchors**

| To visit | Place | Water at the lowest tide |
|---|---|---|
| Rice Point, Cumberland, Nine Mile Creek | South Water, just outside the channel, about (15, 580) in that region | about 18 m |
| Cumberland | the bay floor holds only 3.8 m: the 58 floats, the 78 touches at the lowest tide, the 104 is aground | 3.8 m |
| Nine Mile Creek | the same as Cumberland, and the bar keeps all three out of the creek | 3.8 m |
| St Peters | the shelf east of the island, 3 to 5.8 m with 1.8 m around it: in and out near high water only, and only for the 58: the larger two have no room to swing between the shoals | 3 to 5.8 m |

**Harbours that are planned**

- **New Scotland, a yacht quay** (pull request 2021, still open): 120 m with 6.4 m of water, for one ship of up to 104 m. It is only room on a plan so far. **This is her home port:** all three can lie there as it is planned. Her cargo quay (225 m, 8.2 m) takes all three as well, but the 104 is 4 m over its marked 110 m place.
- **Kingsbridge, a yacht quay** (pull request 2022, open): 120 m with 5.3 m of water, for the 58 and the 78. For the 104 a piece of the harbour has to be dug first, and its plan waited with that until a yacht of 104 m was drawn. Now she is, so the digging can go ahead. She needs less than the plan reckons with: she draws 4.4 m and not 5, and is 15.2 m broad and not 16. So 5.4 m of water are enough where the plan digs for 6.
- **Kingsbridge’s freight berth** and **East Point’s cargo pier** (pull request 2004, open): all three by their numbers, but both are working berths.
- **Port St. Aubin** (2008): the 58, for a night at the long quay. **Port Harding** (2009): the 58, between the two buoys of the deep pool, and over the flats only in the upper half of the tide. **Hollett’s Harbour** (2014): the 58; the others lie at the ships’ buoy outside the gap. **Harbour Mouth:** only the 58, and only while the ferry is out. **West River, Martin Islands:** none.
- The world chart (pull request 2005) lists more places to anchor along these coasts, with the room she needs to swing, for yachts of just these lengths. Its guesses for beam and draught are all a little larger than what is drawn here, so every place it gives her holds.

The depths come from the ground plans and tide data in the repository, and some were worked out rather than read. No boat has been sailed to any of these places to try them.

## By night

She should be the warmest thing on a dark coast: rooms glowing behind glass, a lit edge to every deck, and blue light in the water along her hull. The lamps in her data are few and broad on purpose. No view of 25 x 14 m needs more than 19 pools of light on her decks and in her rooms, in any heading, with any deck laid open; the kit checks all of them. The lamps under water are not in that count. The game lights the water with four lights at a time, and a yacht has far more than four lamps under her, so **the light in the water must be one drawn layer for each yacht**, not real lamps. Counted as well, the fullest view would have 25. Their places are in her data.

## The smallest first version

One yacht, the 78: her hull and open decks with the pool, her launch in its garage, and the pad with its helicopter standing on it but not flying. No rooms, no flight, no landing places. That alone gives the player the row out, the walk up through the decks, the swim and the tender leaving its door. Then, in this order:

1. The 78's rooms: sleeping aboard, the galley, the wheelhouse.
2. Flight between her pad and one landing place.
3. A landing place in every region.
4. The 58. 5. The 104 with her three boats.
