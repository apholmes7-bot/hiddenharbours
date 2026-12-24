# Birds, second pass

Ten birds, each with its pictures, its sidecar and (all but the gull, which the game already schedules) its behaviour as plain Node code that the game can copy number for number. Nothing here is
read by the game yet. Drawn and measured in Node only: no Unity, no C#, no game test was run.

| Look at | For |
|---|---|
| `review/shapes.4x.png` | all birds as black shapes at one scale, beside a hen and a 1.8 m figure |
| `review/<bird>/<bird>-old-new.1x.png` | eight facings on rock, sand and sea, by day and by night, old beside new; `.4x` beside it |
| `review/<bird>/<bird>-shore.1x.png` | the bird on the shore of `coast-11`, noon and night |
| `review/<bird>/<bird>-clips.2x.png`, `-motion.3x.gif` | every clip as a strip; the main ones moving at game speed, old beside new |
| `review/<bird>/<bird>-3-stills.1x.png`, `.4x`, `-3-flight.2x.gif` | the third pass, old beside new: sand, sea, rock; noon, dusk, plain grey; the flying clips (eagle, heron, eider, black duck, both gulls, tern, crow) |
| `review/dives.2x.gif` | gull and tern falling 6 m at 2.5, 4 and 6 metres a second, side by side: for choosing |
| `review/album.png` | each picture as the camera frames it, as the 48 x 34 album keeps it, and cropped round the bird |
| `review/today.png` | the three birds as they are in the repository today |
| `behaviour/pages/` | one page a bird in plain words |
| `../../birds-2-intake.md` | what the game side has to do |

```
node docs/art/rigs/birds-2/checks/check.cjs            every check (about half a minute); last line RESULT: PASS or FAIL
node docs/art/rigs/birds-2/checks/check.cjs --prove    breaks each thing on purpose and shows that its check catches it
node docs/art/rigs/birds-2/birds/tools/assemble.cjs    puts the rigs together from birds/src/
node docs/art/rigs/birds-2/birds/tools/build.cjs --write     sidecars, sheets, contracts
node docs/art/rigs/birds-2/behaviour/record.cjs --write      recorded answers
node docs/art/rigs/birds-2/birds/tools/gate.cjs <bird>       that bird's judging sheets (git lfs pull first: hens, coast-11)
node docs/art/rigs/birds-2/birds/tools/shapes.cjs            the three sheets of the whole kit
node docs/art/rigs/birds-2/birds/tools/compare.cjs <bird>    the third pass, old beside new (reads the old rig out of git)
node docs/art/rigs/birds-2/birds/tools/dives.cjs             the three falling speeds
```
After a change to a rig or a data file, in this order: assemble, build --write, record --write, check.

## What was wrong, and what happened to it

| Bird | Keep | Mend | Missing |
|---|---|---|---|
| Gull | its size, the runtime `flock()` | head and neck inside out; wing colours upside down; dark tail end; grey tips; stiff wing; landing that snaps shut; sliding foot; forked fold | dry preen and peck, call, alert, alarm, sleep |
| Cormorant | `dry` from front and back; the dive as an idea | brown; blinking throat and eye; grey feet; small and crow-like; `patter` twins; a sidecar that names a state it has not | walk, gulp, preen, wing shake, warning, alarm |
| Heron | the outline, the foot lift, the strike | dots; one-tone wing; no S in the neck; head lost head-on; frozen stalk | swallow, preen, dry walk, warning, alarm |

The brief's list was right on every point. Two additions from measuring: the old gull's foot slides 4.4 px over one whole stance, and the old heron's stalk slides too (3.8 px).

## How a bird is made

One file a bird in `birds/src/` (measures, ramps, clips), one shared `core.js` (geometry, painter, sidecar) and one `moves.js` (the wing beat, the walk). `assemble.cjs` copies them into one `<x>IsoRig.js` with one
global, so the game still loads a single file. The great black-backed gull is a look on the herring gull (`//@base seagull` in its source): 1.125 times the size, with its own colours, bill and wing. The painter is the gull's: same camera, same light from the upper left, five-step ramps, nearest step. Different are three things: a pixel is voted by 16
samples, so edges do not break; bill, legs and stripes are drawn as whole-pixel lines; and the head's centre sits on a pixel, which is why eye, throat and stripe do not blink. `{flat:false}` and `{outline:true}` still work.

A clip is a few key poses with the frames between worked out, so there are no jumps to hide. Bodies are lifted inside the cell in take-offs and landings; `baked_z` in the sidecar says how far, frame by frame.

## The third pass

Seven things a review found, in the air and head-on. No id, state, cell, pivot, heading, frame count or frame time changed.

| What | Before | Now |
|---|---|---|
| Eagle in flight | a brown slab of one width | tapered, bent at the wrist, four open finger feathers; brown edge, pale coverts, dark flight feathers above, the other way round below |
| Heron in flight | a blue-grey post, dark stripe down one side | tapered and bent, the dark feathers along the trailing edge and round the tip; neck folded in a bulge under the bill, darker legs past the tail |
| From the front: eider, black duck, both gulls | head, breast and body one lump | the head stands above a breast of its own tone. The drake has a rose-buff breast, a cooler white back and black shoulders |
| The heron's fish | a white plus sign | a small fish with a forked tail, held across the bill, then going down head first (`swallow` f2) |
| Yellow bills on sand | lost | one row of the darkest step along the lower edge, on heron, black duck and both gulls |
| Crow | one near-black shape | a lighter back, a head with an eye, a black breast |
| Dives of gulls and tern | one frozen picture for two seconds | f2 and f3 redrawn as wings let out and drawn in, shown in turn while the bird falls |

**A sitting bird's head is lifted when it faces us** (`HEAD.front`, up to 0.2 m, only with folded wings). From this high camera it would otherwise fall exactly on its breast. From the side and from behind nothing moves.

**Where the list of seven was wrong.** It asked for one or two more pictures in each dive. Two things in this folder forbid it: the sheets of both gulls are 4088 pixels wide of 4096 allowed, so not one column fits; and the tern's recorded answers name `plunge` f3 in five rows, which a longer clip would change. So the last two pictures of each dive take turns instead (`hold_frames`, `hold_ms`). And the great black-backed gull has the same yellow bill, so it was mended too.

## Columns

| Bird | Cell | Fit | Used | Clips |
|---|---|---|---|---|
| Gull | 56 x 64 | 73 | 73 | fly 8, glide 2, swoop 4, dive 4, splash 5, float 3, preen 3, peck 3, land 6, stand 3, walk 8, perch 2, takeoff 4, call 3, preen_dry 3, peck_dry 3, alert 1, alert_float 1, crouch 1, alarm 3, settle 2, sleep 1 |
| Cormorant | 48 x 64 | 85 | 84 | fly 8, glide 2, dive 5, surface 4, splash 4, float 4, patter 4, land 7, stand 4, dry 5, perch 3, takeoff 4, walk 8, alert 2, crouch 1, alarm 3, settle 3, preen 4, gulp 4, shake 3, alert_float 1, sleep 1 |
| Heron | 64 x 96 | 64 | 64 | fly 8, glide 2, takeoff 4, land 6, stand 3, stalk 8, poise 2, strike 4, roost 2, swallow 4, stand_dry 2, walk_dry 8, preen 3, alert 1, alert_dry 1, crouch 1, alarm 3, settle 2 |
| Tern | 32 x 48 | 128 | 73 | fly 8, glide 2, hover 8, plunge 4, dip 3, rise 4, carry 8, land 6, stand 3, walk 8, takeoff 4, preen 3, call 2, stretch 2, sleep 1, alert 1, crouch 1, alarm 3, settle 2 |
| Black duck | 40 x 56 | 102 | 71 | fly 8, glide 2, splash 5, float 4, land 6, stand 3, walk 8, takeoff 4, dabble 4, tipup 8, preen_float 3, preen 3, stretch 3, sleep_float 1, sleep 1, alert_float 1, alert 1, crouch 1, alarm 3, settle 2 |
| Eider | 40 x 56 | 102 | 100 | the drake: fly 8, glide 2, dive 4, surface 3, splash 5, float 4, patter 4, stand 3, walk 8, land 6, takeoff 4, preen_float 3, stretch 3, call 3, sleep_float 1, alert_float 1, alert 1, crouch 1, alarm 3, settle 2; the hen: float 4, dive 4, surface 3, fly 8, preen 3, sleep 1, alert 1, patter 4, splash 3 |
| Eagle | 72 x 88 | 56 | 56 | fly 8, glide 2, perch 4, look_down 3, preen 3, call 3, stretch 2, launch 4, snatch 5, carry 8, land 6, alert 1, crouch 1, alarm 3, settle 2, sleep 1 |
| Black-backed gull | 56 x 80 | 73 | 73 | the herring gull's, clip for clip |
| Guillemot | 28 x 48 | 146 | 71 | fly 8, glide 2, dive 4, surface 3, splash 4, float 3, patter 4, land 6, stand 4, perch 2, takeoff 4, walk 8, preen 3, gulp 4, flap 3, alert 1, alert_float 1, crouch 1, alarm 3, settle 2, sleep 1 |
| Crow | 40 x 64 | 102 | 68 | fly 8, glide 2, land 6, stand 4, walk 8, perch 2, takeoff 4, peck 3, pick 3, lift 3, carry 8, drop 3, preen 3, call 3, alert 1, crouch 1, alarm 3, settle 2, sleep 1 |

Dropped for room: scratch (every bird), stretch and call on gull, cormorant and heron (the gull keeps its call), sleep on the heron (it has `roost`). The gull is full: a new clip there needs another to go.

## The behaviour

`behaviour/core.js` has `schedule(seed, region, place, species, slot, time, world)` and `react(state, distance, closingSpeed, wind, dt)`, `behaviour/habits.js` what each bird does with its time, `behaviour/data/` every number.
`region`, `place` and `species` are the loaded objects (`behaviour/index.js`), `state` starts as `begin(species)`. The hashes are the game's own with the species folded in after the place.

- **A bird is here** while the expected number is above its slot's threshold, as with the gulls. Changes are looked for on a 10 s grid and narrowed to 0.01 s; the bird then flies in or out.
- **What it does** is cut into rounds of fixed length, each hashed from its own number, so any round can be laid out without the one before.
- **Arithmetic:** + - x /, min, max, floor and smoothstep. Lengths use four Newton steps in place of a square root. Sine and cosine only for the eagle's rings (`wheel()`).
- **Night finds a bird at home:** an outing is begun only when all of it falls by day. The check that no bird jumps from one place to another looks at dawn, noon and dusk.
- **Recorded answers** in `behaviour/recorded/`, numbers as big-endian hexadecimal doubles. They run on the stand-in weather in `world.js`, which the port's test has to copy too; its tide has a sine.
- **Positions of perches, water and shore lines in `data/places.json` are read off the plan files, not off the scene.** The game side puts them on the real ground.

## What the checks hold, and their limits

Dots 0 and checkers 0 (eyes of one pixel are listed, not counted). Inside of a closed surface on at most 1.5 % of it. A standing foot at most 1 px. A mark in every frame of a clip or in none, as long as the head keeps its heading. Two frames of a moving clip differ
by at least 12 % in colour and 4.5 % in outline (walks: 2 %). A step may change up to 52 % of the outline, above that at most 1.35 times the clip's middle step (1.8 for loops: a wing's downstroke is meant to be fast); a join between clips up to 40 %, above that at most 1.35 times. Every pair of species differs
by at least 15 % of the joined area after sliding one over the other (closest today: 19 %). A dark bird's edge stands at least 12 off the ground in Lab colour by day and 7 by night on all but 3 % of its pixels.

These numbers were set so that today's faults fail and were then left alone, except two, loosened with a reason: the loop factor above, and the inside limit (from 0.5 to 1.5 %, for the open root of the old gull's bill). The dark check began as lightness alone and now counts colour.

The third pass added five, and `--prove` shows each one failing on the drawing before it: a wing seen from the side is at the tip at most 72 % as wide as in its middle, and shows three tones; from the front there are two rows of breast under the head, at least 7 off it in Lab colour; a quarter of the bill's edge stands 15 L off every sand tone; the crow has three tones over 12 L and an eye; no picture of a fall stands longer than half a second. The first limits were set between the old drawing and the new one, so they hold what is there now; they do not say that it looks right.

**The patient player** gets a picture of 70 or more of every species from all eight sides in all three winds, and from east and west he always has the whole bird in view. From these sides the bird goes before it is whole in the 30 x 17 m view:

| Bird | From | Wind | It goes at | Whole in view from |
|---|---|---|---|---|
| Heron | S, N | towards the bird | 9.8 m | S 7.7, N 8.3 m |
| Tern | S, N | towards the bird | 9.0 m | 8.3 m |
| Black duck | S, N, and SE at one place | towards the bird | 10.5 m | S 8.2, N 8.3 m |
| Eider | S, N | towards the bird | 10.5 m | S 8.2, N 8.3 m |
| Eagle, 6 m up | S, SW, SE | any | 5.6, 8 or 12 m | S 3.2, SW and SE 4.6 m |

The working rule that hurt was the heron's 8 m: he never had the whole bird in view from the south, even in still air. The director brought it to 6.5 m (2026-12-23), which clears every side without wind. The eagle cannot be seen from the south at any fair distance: photograph it from the other sides.

## Not true yet, or not good yet

- Seen exactly from the front a head is three pixels wide. Head, breast and body now part, but the black duck and the herring gull are still told mostly by colour there. The heron, cormorant, tern and guillemot were not touched: from the front they are as before.
- The eagle is hard to find in front of the brown cliff, by night most of all. Over water, sand and grass it stands out.
- The heron's fish, seen from the front, lies on the pale breast and is hard to make out.
- The small fish of tern, cormorant and guillemot is still a short bar across the bill.
- The wings of the smaller birds, seen from the side, are still fairly straight; only eagle and heron were redrawn.
- A wing seen exactly edge on in a landing is a line one pixel thick for one frame.
- The tern in the album is two or three pale pixels. See `review/album.png`, middle row.
- In the game's clock (a tide in 15 minutes) the water's edge on the flats runs faster than a heron wades. It feeds in salt pans and ponds, and on open flats only near low water.
- `raptor`, `relocate` and boats are live rules: the code and numbers are here, but which spot a frightened bird picks is the game's to say on real ground.
- The strips were looked at frame by frame; the moving pictures were judged from their frames and from the step sizes, not watched as film.
- No field guide was opened. Sizes are the brief's. Still owed: title, edition, page.
- The crow is still a dark bird: on the brown cliff of the shore scene it is hard to find. The guillemot is 11 pixels long: red feet, white patch and little more.
- The guillemot's pale winter dress is not drawn, so it is away in Hard Winter.

`birds/tools/build.cjs` is a copy of `docs/art/rigs/birds/tools/build.cjs` at `e8646a78`. It writes this folder's names into the contracts, knows no state without frames, and can hold a declared fault as WAITING.
