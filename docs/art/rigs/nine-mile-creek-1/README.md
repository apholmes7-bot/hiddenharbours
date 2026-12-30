# Nine Mile Creek, pass 1: the shopfronts, the street and the square, the wharf, and winter

Rig source for the town's first real street and its working wharf. It loads the kits that already draw the town and edits none of
them. It writes no prefab, no Def and no scene. What the game side has to do is in `docs/art/nine-mile-creek-1-intake.md`.

```
node docs/art/rigs/nine-mile-creek-1/bake.cjs <outDir>     every picture (374), about 45 s on four cores
node docs/art/rigs/nine-mile-creek-1/bake.cjs --facts      manifest.json and plan/*.json, no pictures
node docs/art/rigs/nine-mile-creek-1/checks/check.cjs      all checks (--today: the starred ones must fail; --prove: broken copies must fail)
node docs/art/rigs/nine-mile-creek-1/review/sheets.cjs     the review sheets, or name one
```

Node 18+, built-ins only. The same seed always draws the same thing: there is no clock and no unseeded number.

| File | What it is |
|---|---|
| `nineMileCreek1.js` | The global `NineMileCreek1`: colours, the painter for what stands behind glass, the height field for snow and heaps, the speck remover |
| `parts/part1.shopfronts.js` | Kinds `nmBlock` (the delivered `msBlock` with new fronts, awnings and roofs) and `nmChandlery` |
| `parts/part2.street.js` | Each shop's things, kerb things, places for a crowd, bandstand, fountain, bunting and bulb spans |
| `parts/part3.shedsHook.js` | The ten sheds' finishes. Loaded between the wharf building kit's two files |
| `parts/part3.wharf.js` | Trap stacks, gear, deck marks, the ten working corners, and the old decor drawn flat |
| `parts/part4.winter.js` | Banks, heaps, slush, icicles, snow caps, the town tree, greenery, braziers, sledges, snowmen, lanterns, lamp anchors |
| `parts/part5.plan.cjs`, `plan/*.json` | Where everything stands, in the records' metres |
| `lib/` | Host, renderer, catalogue of pictures, the "ways clear" zones, the scene compositor (review only) |
| `manifest.json` | Every picture: size, ground point, footprint, lamps, what it replaces, sha256 |

## The audit of what stands today

- **Roof share.** On the fifteen blocks the roof is 37 to 66 % of the picture (median about 55 %), wall 27 to 57 %, window glass
  1 to 13 % (median 3 %). This pass moves the glass to a median of 7 %, and to 12 % on the best shop. The roof share does not
  fall: camera and footprint fix it. What changed is that the roof is quiet and holds something.
- **Shops you can name with the sign covered.** A reader who had not seen the work named the florist and the chandlery from
  today's pictures. The baker and the fishmonger needed the words on the awning; the barber was read as a butcher; the clothes
  shop could not be told. In the new pictures, with those words removed as well, the same reader named all six with high
  confidence. (One reader, who had seen today's set first.)
- **Glass under the awnings:** 0.45 to 0.78 m today; 1.2 m or more on every front now.
- **Decor.** Of the 61 loose wharf pictures, only `toteSingle`, `iceChest` and `toteStack` are at or under 8 % speckle. The rest run
  from 10 to 66 %, and the cause is one thing: the old rig dithers. Its models are good. `NineMileCreek1.cleanDecor(key)` draws
  the same model through the same rig with every face flat, and all 61 then pass (`review/decor-cleaned-2x.png`). The plan uses
  cleaned pictures, and the bake draws all 61; `netPile`, `deckChair`, `trapStack` and `oilDrum` are redrawn because their shapes did not read either.

## How it is built

- **Nothing can move.** `nmBlock` runs the delivered builder first with the record's own options, then takes the window, door and
  awning faces out of each shop opening and puts its own in. Walls, piers, fascias, letters, cornices and floors are the delivered
  faces. The check compares them vertex by vertex.
- **Windows are painted, not modelled.** Each pane is one face; a small canvas gives each pixel a colour by day and a role by night
  (lit ground, dark shape, half-lit shape, lamp).
- **Night pictures** hold warm glass and the shapes standing in it, nothing else. No light is painted.
- **Dressings** are overlays: only the pixels that differ from the bare front.
- **Corners are layouts.** A working corner is three to seven separate pieces, so people can walk between them and nothing is baked twice.
- **Owners' buoys** on the shed walls take the colours of the scheme each owner's record names, from the buoy rig itself. A check reads
  the eight records again.
- **The front carries no loose things.** Benches, boards, planters, bicycles and cafe tables were part of today's building pictures.
  They are now pieces of their own, so summer flowers can go away in winter.

## What still reads wrong

- **The angled cafe windows.** Each is about 16 pixels wide on screen and a pier hides part of the glass. The steaming cup reads; the red
  coffee pot is still a red shape until you know. The deli's sausages and cheese read.
- **The chandlery's red lantern** can be taken for a float.
- **The boards and cards** are blank or one trade word. At 1x the blank ones are just dark boards.
- **The turn piece of the rope** (`RopeCorner`) shows its far span as a straight line up the picture. It is not in the plan.
- **Slush strips** have broken edges and wheel lines now, but they are still single pieces and need the painted winter ground under them.
- **Snow caps on traps** hide the wire, so a snowed stack reads mostly by its outline.
- **Two thirds of a flat-roofed block is still roof.** Party walls, wash and a pigeon loft help; from far off it is still a big grey field.
- **The review scenes are stand-ins.** Ground, light and roof snow there are simple substitutes, not the game's.
