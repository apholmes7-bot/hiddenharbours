# kingsbridge-1

Kingsbridge, the railway and grain city on the west coast: the plan as data, the ground, the art and the pictures.
The words are in [docs/design/kingsbridge.md](../../../design/kingsbridge.md), and what the game side needs is in [the intake](../../kingsbridge-1-intake.md).

| Folder | What is in it |
|---|---|
| `ground/` | the plan, set by hand (`places.cjs`), heights (`field.cjs`), kinds (`kinds.cjs`), tracks, trucks, and the files they make |
| `lib/` | the drawing tools. Taken over from the Port St. Aubin, Harbour Mouth and New Scotland folders, and added to |
| `checks/` | what is checked, each with `--prove` |
| `review/` | the numbered sheets |

    node ground/build.cjs            the ground files, plan.json, seams.json (20 seconds)
    node checks/ground.cjs --prove   the plan read back, and each check spoilt once on purpose
    node chart.cjs                   the maps

Everything is in the region's own metres: x east, y north, centre (0, 0), 1,120 x 640 m. World = region + (-3620, -480).
Only Node and its own modules; Playwright sets the words on the sheets. The same seed draws the same picture, byte for byte.
