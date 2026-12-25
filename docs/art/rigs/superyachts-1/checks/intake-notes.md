## Decide this before anything floats

**What she draws.** Every other ship of the fleet is drawn with a shallow resting waterline, and the game takes her draught as that number divided by 0.38 (`docs/design/fleet-flotation.md`). The yachts are drawn at their true depth: 3.0, 3.8 and 4.4 m. Put through the same rule they would draw 7.9, 10.0 and 11.6 m, and no quay in the game or on any plan could take one. **Give the three yachts a ratio of 1**, as the ferry already needs, and `FleetHullDefLadderTests` a line that says so. Their boats are drawn the same way.

## Things to know before you bake

- **The sea light is a drawn layer.** `WaterLightBridge.MaxLights` is 4 and each yacht has 14 or more lamps under water. Bake one light picture for each yacht from the lamps of kind `under`; do not feed them to the water one by one.
- **Pools of light.** Lamps with `pool: true` need one; the rest only shine. A lamp of kind `down` hangs under one deck and lights the one below: `on` names the deck it lights. Keep it burning when the deck above is lifted off. `checks/night-check.mjs` counts what a 25 x 14 m window needs, from outside and on every deck.
- **People on deck.** `DeckOccupantSlots` is 12 for one hull. A party of guests and crew fills it.
- **Showing only the deck one is on.** `geometry().cutaway.gate` lists what is lifted for each deck; `shows` names the rooms that are then seen.
- **The stairs at the side and the tender door cannot be out together** where they overlap; `with` and the notes at `anchors.garage` say which.
- **The name on her stern.** There is a plain place on each transom and no lettering anywhere.
- **Clips that are missing:** eating at a table, showering, sitting in water, lying on a paddle board, holding a wheel while standing (the whole fleet waits on that one), climbing into a helicopter, and flying one.
- **The helicopters** are rigs with the same faces, paints and walk as a boat, but they are not boats: the origin is on the ground under the mast. The rotor is three layers, `layerFaces('rotor', 'still' | 'slow' | 'fast', frame)`, and the tail rotor has its own. The game has nothing that flies yet, so flight, height over the sea and its shadow are all new.

## What would have to change outside this folder

Written down only; none of it is done.

- The fleet table, flotation table, hull records and the tests that count them, for each boat taken in.
- The draught rule above.
- A record for aircraft, and a list of landing places, one for each region.
- The save: which yachts are owned, their paint and name, where each lies, where each boat and helicopter is.
- World records: an anchorage for each region a yacht can visit, from the table in `docs/design/superyachts.md`.

## What the checks do and do not say

They say that a figure of 1.8 m can walk everywhere, that nothing hangs outside a hull, that each boat goes through its door and floats off, that nothing near a pad is as high as the blades, that every light has a fitting, and that the same seed draws the same picture. They do not say how she looks in the game’s light, how she steers, or whether she is pleasant to live in.
