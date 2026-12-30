# Port Harding, 1

A harbour with no water in it, twice a day. The ground, the art, the scenes and the lists for a whole region, drawn with JavaScript in Node. Nothing here is read by the game yet.

**One number for the tide: ten metres** from the lowest low to the highest high (five either way of the mean), four and a half on the weakest tides.

- What the place is and what a player does there: `docs/design/port-harding.md`
- How it goes into the game: `docs/art/port-harding-1-intake.md`
- What follows for the neighbour, and for the waters beyond: `COBBS-FLATS.md`
- What it looks like: `review/`, twelve sheets, 01 to 12

| Folder | What |
|---|---|
| `ground/` | the plan as data (`places.cjs`), the heights (`field.cjs`), the ground kinds (`kinds.cjs`), the tide (`tide.cjs`), and what `build.cjs` makes of them: height and still-water pictures, six ground pictures, `plan.json`, `seams.json`; the banks (`banks.json`). `neighbour.cjs` reckons what this tide does to Cobb's Flats and beyond (`cobbs-flats-tide.json`, `cobbs-flats-waters.png`); `slower.cjs` what would change if the water had to rise more slowly |
| `buildings/`, `pieces/` | what draws the thirty-seven buildings and the loose pieces |
| `bake/` | the finished pictures, day, snow, night and winter wreaths (`fest`), with normals and heights, and `port-harding.json`, which says where each one lies |
| `place/` | where everything stands, set out by hand: things, works, boats, people by the water, lamps, birds, sounds, what grows |
| `lists/` | the same as data for the game side, made from `place/` and `ground/` |
| `scenes/` | the ten key scenes, 25 x 14 m in the game's camera, and what composes them |
| `checks/` | checks by code; `--prove` spoils each one on purpose |
| `review/` | the numbered sheets, 1600 px wide |
| `lib/` | tools: painter, solid bodies, ground, stage, and the adapters that read the kits. Carried over from the East Point region's folder, which is not in main yet, and fitted to this tide |

```
node ground/build.cjs && node ground/banks.cjs   # the ground files
node bake.cjs                                    # every picture, about 30 s
node lists/build.cjs                             # the lists
node scenes/scenes.cjs all                       # the ten scenes
node chart.cjs && node review.cjs                # the sheets
WORLD_CHART=<folder> node ground/neighbour.cjs   # Cobb's Flats under this tide; the folder is docs/art/rigs/world-chart-1 from the chart's own branch
node ground/slower.cjs                           # the same port with slower water, in numbers

node checks/ground.cjs --prove                   # the ground and the plan; --same builds twice and compares
node checks/pieces.cjs --prove                   # every piece as its painter gives it
node checks/art.cjs --prove                      # the baked pictures and the lists; draws everything a second time
```
Rows that say `waiting: true`, in `place/` and in `lists/`, belong to the weir and to the shad in the brook. They wait for a reader's answer; see `With care` in the design page. Every scene but number 2 is drawn without them.

The lists need the bake, the last check needs both. Kits are read from the rest of `docs/art/rigs/`; run `git lfs pull` for the folders you use, and for `Assets/_Project/Art/Sprites/Buildings/NineMileCreek`, against which outlines are compared. Sheet 11 also wants the `review/` folders of `nine-mile-creek-1`, `new-scotland-1` and `st-peters-village-1`, and `EAST_POINT=` the folder `docs/art/rigs/east-point-1` from its own branch while that is not in main; without it that row is left out. The sheets need a browser that a script can drive; `lib/sheet.cjs` says which. Nothing else is needed. The first drawing of trees, boats and people is slow; they are kept in `lib/cache/`, which is not committed.
