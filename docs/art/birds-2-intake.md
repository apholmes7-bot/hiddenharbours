# Birds 2: what the game side has to do

The art and reference code are in `docs/art/rigs/birds-2/` (its README is the way in). Nothing under `Assets/` was touched and nothing was run in Unity. Each step below stands alone unless it says otherwise.

## 1. The gull's colours (can go in at once)

Take `seagullIsoRig.js` and `gameplay/seagullIsoRig.gameplay.json` **from commit `aeca91fa`** (not from the branch's head) over `docs/art/rigs/seagullIsoRig.js` and `docs/art/rigs/gameplay/`, and bake. 13 states, 48 columns, 64 x 64, every
number of the sidecar but the hash, and the outline pixel for pixel, are today's.

| Test | What changes |
|---|---|
| `SeagullRigKitTests`: `DropRigSha` | `7b995d8cbd65dca7a3878df763a7f7b2982655e7d4d788f09b8891a6f932378e` |
| `SeagullRigKitTests`: `DropSidecarSha` | `de303e5d5ed87aac4154353d6bd727bcbeaa34ab9b22d14b9c2e6eee0f7bef5d` |
| `SeagullGoldenMasterTests` | compares with the committed sheet: commit the new bake of `Seagull.png` and its contract |

## 2. The gull's new motion (later, with step 4)

The same two files **from the branch's head** (first there in `fa9238bd`; the sidecar gained `baked_z` in the commit after it). 22 states, 73 columns of 56 x 64, pivot (28, 46). `flock()` is the old code: same places, heights and states for the same seed.

| Test or code | Today | New |
|---|---|---|
| `SeagullRigKitTests`: `DropRigSha`, `DropSidecarSha` | as above | `sha256sum` of the two files you take |
| frame: `CellWidth`, `PivotX` | 64, 32 | 56, 28 |
| `BodyCentreZStand`, `Perch`, `Float` | 0.19, 0.165, 0.035 | 0.200, 0.190, 0.040 |
| states and columns (also `SeagullBehaviourTests`, `SeagullSheetSlicerTests`, `SeagullGoldenMasterTests`) | 13, 48 | 22, 73 |
| state table | fly 6 x 90 ms, land 4 x 110, walk 6 x 130 at 0.45 m/s, swoop 12 and -3 m/s, dive 6 and -9, takeoff vz 2.2 | fly 8 x 85, land 6 x 115, walk 8 x 95 at 0.40, swoop 8 and -2.5, dive 3 and -2.5, takeoff vz 1.0; the rest in the sidecar |
| altitudes: dive, takeoff | 8, 1.2 | 6, 0.45 |
| edges | 26 | 52 |
| `SeagullGoldenMasterTests`: `StandF0Column`, `SplashF2Column` | 34, 18 | 38, 20 |
| `SeagullStates.Order` | 13 names | the same 13, then the nine new ones, at the end |

## 3. A species data file

`BirdSpeciesDef`, one a bird (BP-02 in `backlog/birds-and-photography.md`). Everything in it is in `behaviour/data/<bird>.json`. Ids proposed: `bird.common_tern`, `bird.american_black_duck`, `bird.common_eider`, `bird.bald_eagle`, `bird.great_black_backed_gull`, `bird.black_guillemot`, `bird.american_crow`. The three that exist keep theirs.

- `Tools/Editor/RigBaking/SeagullBaker.cs`, `SeagullSidecarReader.cs`, `SeagullSheetSlicer.cs`, `RigCatalog.Seagull.cs`: cell, pivot and columns from the sidecar and the contract, not 64, 32 and 48. All sidecars here keep the reader's rules. New fields it may skip: `surface`, `gull_fallback`, `baked_z`, `ring_frame`, `hold`.
- All rigs turn **clockwise**, row 0 bill north, as the gull. Measure it once per rig, as `SeagullRigAzimuthProbe` does.
- Every sheet needs a maximum texture size of 4096.
- `ArtFlatTonesTests` names the cormorant's old path. Point it at the new file; `{flat:false}` keeps the outline there too.

- **The black-backed gull may already exist.** `backlog/birds-and-photography.md` (BP-01) speaks of an R1.1 gull kit with one, drawn but not in the repository, so it was not seen here. Take one of the two, not both. This one has the new motion and the herring gull's 22 states and 73 columns, in a cell of 56 x 80.

## 4. States

- `Art/SeagullBehaviour.cs` knows 13 states by name. It needs the list from the data. Until then `gull_fallback` in each state names the nearest gull state.
- `surface` is ground, water, wading, perch or air. **Wading is new:** the pivot is on the bottom and the water is baked 0.12 m above it (`WADE.baked_water_z`).
- **Under water is not a state.** After `dive` hide the bird for `UNDER.spell_s`, move it, play `surface`.
- `baked_z` says how high each frame already draws the bird. Start the flight after a take-off at the last value, and end it at a landing's first (`rose()` and `reach()` in `behaviour/core.js`), or the bird drops when the clip changes.
- Rings and splashes: `ring_frame`, with `splashRig.js`.
- The game shrinks a landed gull to 0.88 (`SeagullVisualDef._groundScale`). The other birds are drawn at true size and should not inherit it unless the director says so.

## 5. Places

`Art/BirdHauntDef.cs` needs kinds: marsh and pond, tree line, sheltered water, rock ledge, mussel bed. A place also needs perches with a kind and a width, a box of water to fish in, salt pans or a pond, a shore line for the tide, a territory, and whether it freezes. The shape is in `behaviour/data/places.json`.
**Its perches, boxes and shore lines were read off the terrain plan, not off the scene: every one has to be put on the real ground.** St Peters uses 15 places and 127 slots at most, Nine Mile Creek 7 and 105.

- **A bough 5 to 7 m up for the eagle,** clear on its south side, on a white pine at (134, 42) or (126, 46). At the top of the pine it would be off the screen: trees stand at 0.6 of true size, birds at full size.
- The pine at Nine Mile Creek has no water box yet, so that eagle only sits.

## 6. The port of the behaviour

`behaviour/core.js` and `habits.js` to C#, beside `GullSchedule.cs`, `GullRoster.cs` and `GullFlush.cs`.

- Hash: `GullHash.Mix` over seed, place, **species**, a, b, tag, then `Mulberry32`. Today's `GullHash.Unit` has no species.
- Hold it against `behaviour/recorded/*.json`: `in` is seed, place, slot, time; `out` is state, frame, x, y, z, facing, hidden, surface. Exact for state, frame and place; within 4 ULP where the eagle rings (`wheel()`). The test needs `world.js` in C# as well; its tide has a sine.
- The JavaScript traps are in the header of `SeagullFlockMath.cs`. Here: `floor` on negative numbers in `mod()`, and `>>> 0` after every multiply.
- `world` is tide, storm, fog, rain, wind and ice as functions of time. The game holds visibility at now; that is good enough for fog.
- Decide on the slow tick (4 a second); only the position moves between.
- A second flock beside `GullFlock`, from the shared pool: 32 drawn, never more than 48, one sheet a species. The reference counts the gulls as 16; the most in one view, with them, is 41.
- `react()` is the only live part. Give it his speed towards the bird as the mean of the last 2 seconds. Distances of the eagle are from the tree's foot. A boat's threat goes in as distance 0; a diver under water comes up, and a bird on the wing comes down on the water, only where the way is clear 1.5 times as far. While the eagle flies within 18 m, `underEagle()` lifts the others.
- A frightened bird comes down 24 to 40 m on (`escape()`), or at the next place of its kind where that spot is no good. On water, use `alert_float` and then the bird's water take-off (`alarm` for the black duck, `patter` for the eider, `dive` or `patter` for the cormorant).
- Fish scatter on `strike`, `dip`, `dive` and `snatch`. How fish bite does not change, and nothing is taken from the player.

## 7. The camera

**No bird can be photographed yet:** the camera reads only the seals (`WildlifeSighting`).

- Give it the birds: id, state, place, whether it is drawn.
- `PhotoCameraDef.PoseQuality` has five seal poses, and a dive is worth 0. Each sidecar's `PHOTO.scores_proposed` has a score a state: the strike, the hover and the tip-up are worth 1, sitting still about 0.75.
- **Please check whether the view follows the picture frame.** The frame can be pushed 26 m out; the screen on foot shows 10 to 15 m each way. We found no code that moves it.
- The frame's place ignores height: a bird 6 m up is drawn 4.6 m higher than where the frame looks for it. Test against the drawn bird.
- **Crop the album picture round the bird.** At 48 x 34 for the whole 10 x 7 m, a tern is two or three pale pixels and a heron a smudge. The same 48 x 34 cut round the bird at full size shows both plainly (`review/album.png`, bottom row). The eagle and the raft want a cut twice as wide.

The crow's falling mussel is the game's to draw: it leaves the bill at `drop` f1, 5 m up, and falls straight (`DROP` in its sidecar).

## 8. Sound

Only the gull has a voice. States that want one: gull `call`; tern `call` and `hover`; heron `alarm` (one croak); black duck `alarm` and `takeoff`; eider `call`; eagle `call`; black-backed gull `call`, deeper than the herring gull's; crow `call`; guillemot `stand`, a thin whistle. The cormorant is silent.

## 9. The summer bait fish (allowed by the director, 2026-12-23)

The game may have one small summer bait fish, so that tern, heron and cormorant have something to catch at St Peters. The game side makes it; the art here needs no change.

- **Size 8 to 12 cm.** The fish drawn in the bill is 7.5 cm (tern), 12 cm (cormorant) and about 19 cm (heron, so that its tail can be seen: the size of a smelt, larger than this bait fish), plain silver.
- **Suggested kind:** Atlantic silverside, a small silver schooling fish of warm shallows. The name and the id are the game side's; none is written into the sidecars.
- **It fills one gap only.** `fish.rainbow_smelt` is already at St Peters, small enough, in every season but High Summer: use it for heron and cormorant in Early Spring and The Turn, and for the first terns.
- **Where and when:** High Summer, in the top half metre and the shallows, at the Lagoon Flats, the crossing flats, the north-east bar and off Reef Point.
- It goes into the diet of tern, heron and cormorant (`BirdSpeciesDef`, step 3), and its schools scatter when they strike. How other fish bite does not change, and the birds take nothing from the player.
- Whether the player can catch it as well is not decided.

## 10. Decided by the director (2026-12-23)

- **Ducks:** black duck and eider are the two. The merganser may come later.
- **Sheets, not mesh.** The birds stay drawn sheets.
- **The eagle sits in a white pine,** on a clear bough 5 to 7 m up (step 5). A dead standing tree may come later.
- **The heron's careful distance on foot is 6.5 m** (the brief had 8), so that the whole bird is in view from every side in still air. The hasty distance stays 16 m.

## 11. The third pass: what changed for the game side

Take the rigs, sidecars, sheets and contracts of the branch's head. Every rig and sidecar hash is new, because all share `birds/src/core.js`. The **pictures** of cormorant and guillemot are the same as before.

| | |
|---|---|
| Frame counts changed | **none**, in any state of any bird |
| Ids, states, cells, pivots, headings, frame times, `baked_z` | as before |
| `behaviour/`, recorded answers | as before, byte for byte |
| New optional fields | `hold_frames`, `hold_ms`, only in `dive` (both gulls) and `plunge` (tern) |

**The dives.** Today a bird that is still falling when its dive clip ends keeps the last picture, for about two seconds from 6 m. Play the clip once, then show `hold_frames` in turn, `hold_ms` each, until it reaches the water: f2 and f3, 280 ms each for the gulls, 260 ms for the tern. `schedule()` goes on answering frame 3; choose the picture where the bird is drawn. A game that skips the two fields shows the old frozen picture and nothing breaks.

More pictures would need room or new answers: the gulls' sheets are full (73 of 73 columns), and a longer `plunge` changes five rows of `behaviour/recorded/tern.json`.

**The falling speed is still 2.5 m/s.** `review/dives.2x.gif` shows 2.5, 4 and 6 side by side for the director. If another is chosen, it is `vz` of the two dives and `plunge.sink` in `behaviour/data/tern.json`, and the tern has to be recorded again.

## 12. Still open

- The falling speed of the dives (step 11).

- Whether the player can catch the bait fish.
