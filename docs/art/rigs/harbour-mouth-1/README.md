# Harbour Mouth 1

The water between the home islands and the city: its ground, its marks, the car ferry finished, and the terminal kit for both ends of her trip. Art and plan only. **No game test has been run on any of this**; every check here is plain Node.

Read `docs/design/harbour-mouth.md` for the plan in plain words and `docs/art/harbour-mouth-1-intake.md` for what the game side does with the files.

| Folder | What |
|---|---|
| `src/` | `lines.cjs` (every line of the region, the one source), `terminal.cjs`, `marks.cjs`, and the picture makers |
| `ground/` | the height sheet, still water, six splat sheets, `plan.json`, `surface-rules.json`, `seams.json`; `build.cjs` writes them all |
| `terminal/` | `terminal-kit.json`: the numbers both shores place the terminal by. They stay |
| `scenes/` | the chart and the pictures |
| `checks/` | plain Node; `--prove` breaks each subject and shows the check catch it |
| `proofs/` | the sheets |

```
node ground/build.cjs
node terminal/numbers.cjs
node scenes/chart.cjs
node checks/region.cjs --city <a checkout of main-port-city-kit at b8e84ec6>
```
