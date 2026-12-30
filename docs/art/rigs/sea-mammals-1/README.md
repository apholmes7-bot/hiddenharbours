# Sea mammals 1

Grey seal, harbour porpoise, long-finned pilot whale, minke whale, humpback whale: drawings, movements, habits,
places, plates and words. For watching and photographing only. Nothing here has been run in the game.

**Look first:** `previews/2-gate-1x.png`, then `previews/6-one-calm-morning.png` and `previews/7-humpback-at-the-bank.png`.

## What is where
| Folder | What |
|---|---|
| `rig/` | one rig an animal, on `mammalCore.js` (bones, body, painter); the whales also need `cetaceanKit.js`; `seaMarksRig.js` draws blows, splashes, rings, wakes, the footprint |
| `sheets/`, `contracts/` | the pictures, and one contract an animal: cells, pivots, columns, height scale, hashes. `weighing.json`: pictures against mesh |
| `gameplay/` | per state: speed, frame time, loop, ways out, picture frames with moment and grade, the counted point, the foot of the fin |
| `habits/` | `seaMammalHabits.js` (the engine) and `species.json` (its numbers) |
| `places/` | St Peters and South Water: loops, bed, rises, tide, standing places |
| `vectors/` | recorded answers for the game side's copy |
| `plates/`, `WORDS.md`, `FACTS.md` | field guide plates; proposed words and sounds; every fact with its address |
| `previews/` | sheets to look at |

## Build and check (Node 18 or later, nothing to install)
```
node docs/art/rigs/sea-mammals-1/tools/check.cjs            about a minute; last line RESULT: PASS or RESULT: FAIL
node docs/art/rigs/sea-mammals-1/tools/check.cjs --prove    breaks things on purpose: each check must fail
node docs/art/rigs/sea-mammals-1/tools/species.cjs --write  numbers and sidecars, from the rigs
node docs/art/rigs/sea-mammals-1/tools/places.cjs --write   places
node docs/art/rigs/sea-mammals-1/tools/vectors.cjs --write  recorded answers
node docs/art/rigs/sea-mammals-1/tools/bake.cjs [animal]    sheets and contracts
node docs/art/rigs/sea-mammals-1/tools/plates.cjs --write   plates
node docs/art/rigs/sea-mammals-1/tools/scenes.cjs cuts album morning whales     previews
```
The checks need three files that live on Git LFS: `Seal.png`, `DoryIso.png` and `StPetersSeabed_HeightTex.png`.

## How they are drawn
- The birds' camera: 32 pixels a metre, 40 degrees, eight headings clockwise from north, light from the upper left.
- **Two differences from the birds' painter.** Tones come from the smooth surface, not from facets, and every patch
  under 5 pixels folds into its neighbour. The light sits lower, so the brightest step starts on the upper left edge
  and no dark rim is left there.
- **A rig gives** `render(heading, {anim, frame, look, coat})`, `bodyMesh()`, `clips()`, `anchor()`. The body is a set
  of closed shells (trunk, fins, flippers) set into each other, each watertight; it is not one welded skin.
- **How a whale surfaces.** Its body slides along one arch fixed in the water, so blowhole, fin and tail stock rise at
  the same spot one after another while it swims through. Frames and swimming speed match, so nothing slides.

## Looks
- **above**: the wet body, no water line. **height**: red, metres above the pivot = zero + range x red / 255.
- **under**: solid here; the previews show it at 160 of 255, as the cormorant's wet pixels.
- **deep**: `#101a19` at 160.
- Whales leave off what the water always covers: *above* stops 1.0 m down, *under* 3.4 m down (surfacing states only).

## Real animals, and what we drew
- **Grey seal.** Crawls on its belly, heaving like a caterpillar; hangs upright in the water with only the head out.
- **Porpoise.** One forward roll, beak to tail, no splash. It carries a low fin over in a small wheel and is gone.
- **Pilot whale.** The round head first, then the fin. It rests at the surface in company and stands up to look.
- **Minke.** The snout breaks the water first, a thin blow, a long back with the fin far behind. Never the tail.
- **Humpback.** Blow, broad back, small fin; at the last breath it arches and the tail goes up.
Sources, and what no source could be found for, are in `FACTS.md`.

## Habits
- **schedule() keeps no memory.** A group swims a closed loop; one round is one cycle of fixed length, and it rises at
  marked places. Weather, tide and hour only decide whether a rise is shown. Dimmed or not, everyone is where they were.
- **react() is the short memory** a loaded place keeps: calm, veer, dive, under, return. A frightened animal finishes
  its movement while sinking through it, swims off to the side, and rejoins the schedule under water.
- **Shallow end at St Peters.** There are two ways round of the same length. As the tide falls the animals slide onto
  the deep one. It takes 0.9 m of tide, so nobody has to swim faster than they can.
- **Our timings**

| | Rises | Under | Round |
|---|---|---|---|
| Porpoise | 3 or 4 (past the island 4 then 3), 8 to 13 s apart | 40 s or more | 145 s, 117 s in the south |
| Pilot whale | 2 rolls, a rest of 24 to 38 s, 1 roll; one stands up in 6 rounds of 10 | about 100 s | 188 s |
| Minke | 3 or 4, 14 s apart | 90 to 170 s | 203 s |
| Humpback | 4 or 5, 14 s apart, the last with the tail | 150 to 190 s | 257 s |

- **Picture hours:** porpoise 5 to 20, whales 6 to 20. Present a little longer than that. Seasons: High Summer and The
  Turn; the minke also in Early Spring.
- **What is a picture:** any frame with 0.10 m or more of a back out of the water, an ordinary one; the humpback's raised
  tail, the fine one. Nothing above the water, no picture.
- **Longest wait** in 30 calm days: porpoise 72 s (58 s in the south), minke 200 s, pilot whale 161 s, the humpback's
  tail 254 s. She always dives heading north, so the tail is seen from behind.

## Pictures at 48 x 34 (`previews/5-album-1x-and-3x.png`)
| Picture | What can still be known |
|---|---|
| Seal asleep | a pale seal, clearly; the patches blur |
| Porpoise rolling | **a small dark bump, 6 pixels long.** You know it only by the caption |
| Pilot whales resting | dark backs in a row, and the broad fin |
| Pilot whale standing | an upright dark shape |
| Minke | long back and hooked fin |
| Humpback tail | unmistakable from behind, which is how she dives; clear from the quarter behind; dark from the front |
| Humpback back, side on | longer than the frame |

## Pictures or a mesh for the big whales?
The humpback, three clips (travel under, roll, tail up): **420 MiB unpacked as pictures (2.2 MB of files), 167 KB as a
bending mesh.** All its clips: 684 MiB against 174 KB. **Ruled 2026-12-23: a mesh for the humpback and the minke.** Seal and
porpoise stay pictures (0.8 MB of files together).

## Known weak spots
- The porpoise is truly small: 28 pixels of back. It reads by its roll, much less in a still.
- A seal's head in the water is 15 pixels wide. True size; smaller than the old sheet's.
- The humpback's tail is narrow seen edge on, from due east or west. Her schedule never shows it so; a frightened one may.
- The footprint is a solid patch of one tone. On a pale sea it reads darker than the water, not smoother.
- Our pilot whale is 5 m, as asked. The sources say that is a small one.
- The checks cover courses that run straight or curve gently, not a skipper who hunts an animal.
