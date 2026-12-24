# Tavern stage and kitchen: clips and hand props for character rig 12

Three clips and four props that sit beside the tavern clips kit (`../rig12-tavern-clips/`): a standing upright-bass
player for the band, and the keeper stirring and tasting at the kitchen range. It is an add-on in the same form as that
kit, loaded after it. Rig 12 (`../rig12/`) and the tavern clips kit are not edited: the `untouched` gate compares every
rig 12 clip export with and without this add-on, and checks that `characterIsoRig12.tavern.js` and `tavernProps.js`
are byte for byte the default branch's.

Nothing in the game reads this kit yet. **No game-engine build or test was run for it.** Its own checks run in Node
(`tools/check.cjs`) and pass on the eight adult core bodies (the two child bodies are left out of all three clips).

## Clips

Tempo and clock are the tavern kit's: 66 beats a minute in 3/4, 4 frames a beat, 227 ms a frame.

| Clip | Kind | Length | Props | Notes |
|------|------|--------|-------|-------|
| `playBass` | loop, 6 beats | 24 x 227 ms = 5.45 s | `upright_bass` | standing; the bass rests on its endpin and never moves; left hand on the neck, right hand plucks on beats 1 and 4 (frames 0 and 12), with a small knee give and weight shift |
| `stirPot` | loop, 6 beats | 24 x 227 ms = 5.45 s | `spoon` | standing at the range, left arm down, right hand stirs two turns in the pot |
| `tasteSpoon` | one-shot | 22 x 100 ms = 2.20 s | `spoon` | starts and ends on `stirPot` frame 0: lifts the spoon, tastes, a small nod, back to the pot |

The cooking clips assume the range of `../../tavern-stage-and-kitchen-kit/`: top at 0.82 m, the pot 0.20 m tall on its
`pot` point. The pot stays a set piece on the range; only the spoon is in the hand. All numbers are in `TUNABLES`.

## Props

Held-prop contract of the tavern kit (`held.variants`, `faces`, `mats`, `grip`, `keyline` false, `anchors`). 32 px = 1 m;
height on screen is metres x 32 x cos 40.

| Piece | Metres | On screen | Notes |
|-------|--------|-----------|-------|
| `upright_bass` | 1.80 tall (endpin 0.20), body 0.66 wide x 0.20 deep | about 21 x 46 px face-on | honey-brown body, paler top, dark fingerboard and tailpiece; a resting prop, not carried |
| `spoon` | 0.34 long, bowl 0.05 wide | about 11 px long, 1 to 2 px wide | pale wood |
| `whistle` | 0.30 long (unchanged) | about 10 px long, 1 px wide | the tavern kit's whistle, tin one tone lighter |
| `bodhran` | 0.44 across, 0.085 deep (unchanged) | about 14 px across | the tavern kit's bodhran with a pale skin face, darker inside and rim |

### The lighter whistle and bodhran

The tavern kit's own `tavernProps.js` is **not edited**. The game's tests pin that kit at 38 clips and 21 props and pin
the baked held-prop meshes to that file's hash, so a change there would fail them until the meshes are re-baked in an
editor, which this kit cannot do. The lighter `whistle` and `bodhran` are therefore delivered here, in
`Art/tavernStageProps.js`, under the same piece names with the same geometry, grips and anchors, and only the tones
changed. Whoever re-bakes the held props can take these two pieces in place of the old ones (or copy the two ramps,
`ts_tin` and `ts_skin`/`ts_skinin`/`ts_rim`, into `tavernProps.js` and update the pinned hash in the same change).
`previews/...lighter-whistle-and-bodhran.3x.png` shows before (top rows) and after (bottom rows).

## Files

| File | What it is |
|------|------------|
| `Art/characterIsoRig12.tavernStage.js` | the add-on; load order: `characterIsoRig12.js`, `characterIsoRig12.tavern.js`, this file, `characterIsoRig12.poses.js`; exports `CharacterIso12.TAVERN_STAGE` |
| `Art/tavernStageProps.js` | the four props (`globalThis.TavernStageProps`) |
| `gameplay/characterIsoRig12.tavernStage.clips.json` | the index: clips, frames, ms, props, beats, pluck frames, ends |
| `gameplay/characterIsoRig12.<body>.tavernStage.gameplay.json` | one per adult body: per frame, the props drawn, hand contacts, beat and phase |
| `previews/characterIsoRig12.tavernStage.<clip>.strip.1x.png`, `.4x.png` | the frame strip of each clip: the Fisher, 12 frames a row, two facings (bass at S and SE; cooking at N and NE, as the keeper faces the north wall) |
| `previews/characterIsoRig12.tavernStage.<clip>.1x.png`, `.2x.png` | proof sheets: the Fisher and Nan at six facings, one column a frame |
| `previews/characterIsoRig12.tavernStage.lighter-whistle-and-bodhran.1x.png`, `.3x.png` | the two re-toned props, before and after |
| `previews/characterIsoRig12.tavernStage.gif` | the three clips animated |
| `tools/check.cjs` | the gates, sidecars and sheets (`--write` rewrites them; `--quick` is the Fisher alone) |
| `SHA256SUMS.txt` | the kit's files |

The grey slab and pale block under the cooking clips in the previews are stand-ins for the range top and pot, drawn by
the check for review only. No sheet is over 4000 px on a side.

## Run it

```
node docs/art/rigs/character/rig12-tavern-stage-clips/tools/check.cjs           # every gate, all bodies (about 6 minutes)
node docs/art/rigs/character/rig12-tavern-stage-clips/tools/check.cjs --quick   # the Fisher alone
node docs/art/rigs/character/rig12-tavern-stage-clips/tools/check.cjs --write   # also rewrite sidecars, previews, sums
```

Gates: order, tables (3 clips added, the tavern kit still 38), untouched, props, retone, bodies, loops, ends, plucks,
planted, reach, travel, cell, materials, rigChecks, sidecar, sheet, sums.

## What reads weakly

- **`stirPot` seen from due north is hidden by the keeper's own back.** The range stands on the north wall, so the
  keeper faces away from the camera; only the right elbow moves. It reads properly from NE and NW.
- **`tasteSpoon` from due north** shows the hand rising beside the head and reads more like a hand to the ear than a
  taste. From NE and NW it reads.
- **The pluck is small.** The right hand moves two or three pixels on beats 1 and 4; the bass itself is still.
- **The whistle is one pixel wide**, so one tone lighter is a faint change on screen. The bodhran's pale skin is clear.
- `stirPot` has no pick-up or put-down clip: entered from idle, the spoon pops into the hand.
- The spoon is a pale sliver one or two pixels wide.
