# kingsbridge-1

Kingsbridge, the railway and grain city on the west coast: the plan as data, the ground, the art and the pictures.
The words are in [docs/design/kingsbridge.md](../../../design/kingsbridge.md), and what the game side needs is in [the intake](../../kingsbridge-1-intake.md).

![The first picture](review/04-first-picture.png)

| Folder | What is in it |
|---|---|
| `review/` | the twelve numbered sheets. Look here first |
| `ground/` | the plan, set by hand (`places.cjs`), heights (`field.cjs`), kinds (`kinds.cjs`), tracks, trucks, and the files they make |
| `buildings/` | the 119 buildings, a file for each kind |
| `pieces/` | trains, piers, cranes, lamps, goods, gardens, the market, the mill's and the station's things |
| `place/` | who and what is where, and when: people, trains, goods, boats, trucks, birds, trees, lamps, sounds, the year |
| `scenes/` | the drawing of any window at any hour (`run.cjs`), the first picture, the twelve key scenes, the city from above, the strips at the sea edge |
| `bake/` | every new piece as finished pictures: day, snow, lit windows, normals and heights, and `kingsbridge.json`, which says where each one lies |
| `lists/` | the lists for the game side, made from the same numbers |
| `lib/` | the drawing tools. Taken over from the Port St. Aubin, East Point and New Scotland folders, and added to |
| `checks/` | what is checked. `ground.cjs` and `art.cjs` take `--prove`, which spoils every check once on purpose |

    node ground/build.cjs            the ground files, plan.json, seams.json (20 seconds)
    node bake.cjs                    bake/ (a minute)
    node lists/build.cjs             lists/
    node scenes/scenes.cjs [1 2 ..]  the key scenes (40 seconds)
    node scenes/run.cjs 50,170,-80,30 out.png '{"t":10.4,"hour":"day"}'    any window; the hour, the season, the kind of day
    node scenes/above.cjs            the city from above by day, in snow and at night, the strips at the sea edge (an hour)
    node layouts.cjs; node chart.cjs; node review.cjs                     the sheets
    node checks/night.cjs            how dark it is at eleven at night, way by way
    node checks/seen.cjs             how much of each parked vehicle a player can see
    node checks/ground.cjs --prove; node checks/art.cjs --prove           the checks (five minutes; --quick leaves out drawing all of it twice)

In order: ground, bake, lists, scenes, sheets. Everything is in the region's own metres: x east, y north, centre (0, 0), 1,120 x 640 m. World = region + (-3620, -480).
Drawing, lists and checks need only Node and its own modules. The three commands for the sheets also need a browser that runs without a window, to set the words; `lib/sheet.cjs` says which, and stops with a plain sentence where it is missing. The same seed draws the same picture, byte for byte. `lib/cache/` is made while drawing and is not kept; `KBR_FRESH=1` draws without it.

**What is not ours.** People, ships, road vehicles but for the town bus, birds, trees and plants are drawn by the kits beside this folder, loaded and never changed. The workers' houses are new designs for the house builder of North Creek.
`scenes/others/` holds the other ports in black and one screen of each, cut from Port St. Aubin's own sheet of the same name; both other cities on sheet 5, and Finnigan's Landing on sheet 6, are their own finished pictures.
