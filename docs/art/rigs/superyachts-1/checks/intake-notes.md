## Do this before anything floats

**What she draws.** Every other ship of the fleet is drawn with a shallow resting waterline, and the game takes her draught as that number divided by 0.38 (`docs/design/fleet-flotation.md`). The yachts are drawn at their true depth: 3.0, 3.8 and 4.4 m. Put through the same rule they would draw 7.9, 10.0 and 11.6 m, and no quay in the game or on any plan could take one with a metre of water under her. The owner has settled that they float as drawn: **give the three yachts a ratio of 1**, as the ferry already needs, and `FleetHullDefLadderTests` a line that says so. Their five boats are drawn at their true depth too and get a ratio of 1 as well.

## Things to know before you bake

- **The sea light is a drawn layer.** `WaterLightBridge.MaxLights` is 4 and each yacht has 12 or more lamps under water. Bake one light picture for each yacht from the lamps of kind `under`; do not feed them to the water one by one.
- **Pools of light.** Lamps with `pool: true` need one; the rest only shine. A lamp of kind `down` hangs under one deck and lights the one below: `on` names the deck it lights. Keep it burning when the deck above is lifted off. `checks/night-check.mjs` counts what a 25 x 14 m window needs, in all eight headings, from outside and on every deck: 19 at most, without the lamps under water. Keep it so: with those fed in one by one it would be 25.
- **People on deck.** `DeckOccupantSlots` is 12 for one hull. A party of guests and crew fills it.
- **Showing only the deck one is on.** `geometry().cutaway.gate` lists what is lifted for each deck; `shows` names the rooms that are then seen. A name with a part after it (`hull:roof`, `upper:shell`) lifts only that part of its level. A reader that knows whole levels only would leave the coloured scales of the 104 standing and hide whoever walks beside her windows. `outside` lifts nothing.
- **People in a helicopter.** A figure is a flat upright picture and taller on the screen than the room under a helicopter's roof. While the roof is on, draw people behind it: seen only through a door that stands open, cut to the opening. Draw them whole only in the cut `cabin`. The same rule stands in each walk under `anchors.aboard`. The saloon launch has the same need: sort whoever sits in her behind her roof while it is shut.
- **An empty helicopter is dark.** Set her state `unlit` to 1 when nobody is aboard; otherwise her side panes glow at night. Never cover her with the blades turning or the doors open.
- **What cannot be out with a tender door:** the 78’s port side stairs and port gangway both hang in front of hers. `notWith` at `anchors.garage` names the two. On the 58 and the 104 nothing overlaps.
- **The stern stairs, seen from the swim platform.** With the pool deck lifted off they are drawn four steps high, with a low block ahead of them, so that nobody beside them is lost behind them. The pool deck comes back once a person is 0.6 m up (`zMid`).
- **Side stairs or gangway, not both.** On each yacht the side stairs and the gangway of one side hang at the same gate. Put out one or the other.
- **The name on her stern.** There is a plain place on each transom and no lettering anywhere.
- **Clips that are missing:** eating at a table, showering, sitting in water, lying on a paddle board, holding a wheel while standing (the whole fleet waits on that one), climbing into a helicopter, and flying one. The dinghy's two seats ask for a pose with the legs out (`pose: 'legs_out'`, and `feet` where the shoes go); the ordinary sitting clip will do if it is set 0.38 m below the cushion.
- **The helicopters** are rigs with the same faces, paints and walk as a boat, but they are not boats: the origin is on the ground under the mast. The rotor is three layers, `layerFaces('rotor', 'still' | 'slow' | 'fast', frame)`, and the tail rotor has its own. The game has nothing that flies yet, so flight, height over the sea and its shadow are all new.

## Landing places ashore

Everything is in `landing/`: `landing-places.json` (sizes, clear circle, lamps, foot boxes, sorting lines), `sites.json` (seven spots, with what each was read from; Harbour Mouth is still to choose, and the six far ports have none yet) and the pictures. Three kinds, 16 x 16 m each, one mark. Nine pools of light at night. None of the spots has been walked in the game, and only Finnigan’s Landing, New Scotland and West River had a height sheet to read, so each needs a look at its ground first.

## What would have to change outside this folder

Written down only; none of it is done.

- The fleet table, flotation table, hull records and the tests that count them, for each boat taken in.
- The draught rule above.
- A record for aircraft, with how far each may fly (2.5, 3.8 and 6 km, settled by the owner, and only to places already reached by sea; the reasons are in `docs/design/superyachts.md`), and a list of landing places.
- The save: which yachts are owned, their paint and name, where each lies, where each boat and helicopter is.
- World records: an anchorage for each region a yacht can visit, from the table in `docs/design/superyachts.md`.

## What the checks do and do not say

They say that a figure of 1.8 m can walk everywhere, that nothing hangs outside a hull, that each boat goes through its door and floats off, that every stair joins both its floors, that nothing near a pad is as high as the blades and which way round each helicopter may land, that every light has a fitting, and that the same seed draws the same picture. They do not say how she looks in the game’s light, how she steers, or whether she is pleasant to live in.
