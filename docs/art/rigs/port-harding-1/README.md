# Port Harding, 1

A harbour with no water in it, twice a day. The plan of the ground, the art, the scenes and the lists for a whole region, drawn with JavaScript in Node. Nothing here is read by the game yet.

**One number for the tide: ten metres** from the lowest low to the highest high (five either way of the mean), four and a half on the weakest tides.

- What the place is and what a player does there: `docs/design/port-harding.md`
- How it goes into the game: `docs/art/port-harding-1-intake.md`

| Folder | What |
|---|---|
| `ground/` | the plan as data (`places.cjs`), the heights (`field.cjs`), the ground kinds (`kinds.cjs`), the tide (`tide.cjs`), and what `build.cjs` makes of them: height and still-water pictures, six ground pictures, `plan.json`, `seams.json` |
| `checks/` | checks by code; `--prove` spoils each one on purpose |
| `review/` | the numbered sheets, 1600 px wide |
| `lib/` | tools: painter, solid bodies, ground, stage. Carried over from the East Point region's folder, which is not in main yet, and fitted to this tide |

```
node ground/build.cjs            # the ground files, about 30 s
node checks/ground.cjs --prove   # 21 checks, each spoiled once
node checks/ground.cjs --same    # builds twice, compares the bytes
node chart.cjs                   # sheets 1 to 3
```
Kits are read from the rest of `docs/art/rigs/`; run `git lfs pull` for the folders you use. The sheets need the `playwright` package and a browser; nothing else is needed.
