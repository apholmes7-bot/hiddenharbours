# Pot boat stations 1

Seven places to work on the deck of a pot boat, the lobsters and crabs that lie there at their true size, and the hand movements of every job.
32 pixels = 1 metre, the game's camera at 40 degrees, flat stepped tones, no outline, no dots. Plain Node draws everything here.
**Nothing in this folder has been run in the game.** The boat in the pictures is the finished one of `fleet-finish-1`. She comes into the game with pull request
2018; the boat in the game today has the hauler, but no pot table and no davit.

What each station is for: `docs/design/pot-boat-stations.md`. What the game side has to do, and what the owner has settled: `docs/art/pot-boat-stations-1-intake.md`.

## Look first

All 800 pixels wide, for a phone.

| Picture | Shows |
|---|---|
| `review/1-scene-day.png` | 25 x 14 m at true size, day: a pot coming up, bait and bands, a neighbour hauling behind |
| `review/2-scene-dawn.png` | 25 x 14 m, dawn in the game's own tint: the first pot on its table, four stacked |
| `review/3-scene-cutaway.png` | 25 x 14 m, day, the wheelhouse lifted off: one steers, one measures, one stows |
| `review/4-scene-closer.png` | 12.5 x 7 m, twice as large: the big lobster in the hand, others on the deck |
| `review/5-stations.png` | the seven stations: empty, being worked, full |
| `review/6-headings.png` | the whole deck in the eight headings, and four with the wheelhouse opened |
| `review/7-true-size.png` | today's lobster and crab beside a figure, then the new ones, on the deck and in the hand |
| `review/8-jobs.png` | nine jobs, four moments of each |
| `review/films/jobs.gif`, `review/films/deck-at-work.gif` | the jobs moving; the day scene moving |

## Run it

From the repository root, Node 18 or later, nothing to install:

```
node docs/art/rigs/pot-boat-stations-1/bake.cjs                    sheets/, sheets.json, data/, Art/crateOpen.js, review/ (about 35 s)
node docs/art/rigs/pot-boat-stations-1/bake.cjs sheets data        only those; also: review, film-jobs, film-deck
node docs/art/rigs/pot-boat-stations-1/checks/check.cjs --prove    every check, and proof that each can fail (about 15 s)
node docs/art/rigs/pot-boat-stations-1/lib/seen.cjs                how much of each worker one sees at each heading (about 10 s)
```

Two pictures of the game are read for `7-true-size.png`. If one is a text file of three lines: `git lfs pull --include "Assets/_Project/Art/Fishing/*Deck.png"`.

## What is where

| Path | What it holds |
|---|---|
| `Art/deckStations.js` | the stations: `faces(id, state, o)`, `mats(id, state, o)`, `slots(id, state, o)`, `SPEC`, `CELLS`, and the members the other deck furniture's rigs offer to the mesh baker. The options `o` are listed at its head |
| `Art/crateOpen.js` | the open crate as a script: made by `bake.cjs data` from `catch-storage-1`, not by hand |
| `Art/deckCatch.js` | lobsters and crabs on deck and in the hand, claws out, claws in, banded; `draw` for pixels, `mesh` for faces |
| `Art/characterIsoRig13.deckWork.js` | twelve clips for character rig 13, loaded after its `.work` file and before its `.poses` file, and how each station is drawn while its clip runs (`SHOWS`) |
| `Art/stationSolid.js` | the pen and the painter the stations are drawn with |
| `data/boats/<hull>.json` | **where each station stands on that boat. Written by hand; move a station here and nothing is redrawn** |
| `data/stations.json`, `clips.json`, `catch.json` | made from the drawings: sizes, foot points, where the catch lies, frames, events, lengths |
| `sheets/`, `sheets.json` | the drawings as sheets of 8 headings, with cell, pivot and the meaning of every row. The animals are not on the station sheets, so an empty and a full sorting table are the same there: `data/stations.json` says where the animals lie |
| `lib/scene.cjs` | the boat, stations, people and animals laid together pixel by pixel, by depth |

## Directions

A station, a figure and an animal turn **clockwise**: column k is turned k x 45 degrees, column 0 looks N, up the screen. The boats turn
**counter-clockwise** by `dir`, as they always have. A boat heading k stands at `dir = (8 - k) % 8`. `lib/load.cjs` has both in one line each.
A station's `facing` is in degrees clockwise from the bow, so on the screen its worker looks along the boat's heading plus `facing`.

## Borrowed, loaded and never edited

The boat: `fleet-finish-1`. People: `character/rig13`. Pots: `deck-crate-kit/deckPotRig.js`, the pot the game's stacks already use. Crates:
`catch-storage-1/held/crateOpen_empty.json`. The animals' bodies: `sea-life-2`; this folder adds the stretched claws, the open hand hold and the bands.
Floats: `pot-float-kit`. The letters on the review pictures: `villager-outfits-kit`.

## Checks

Twenty-two, each spoiled once to show that it can fail: sheets and data as the drawings give them, nothing cut off, flat steps only, no lone pixel, states
that tell apart, true sizes, eggs on every hen, palms on the point they reach for (the player and four of the crew), feet that stay (but for the first frames
of the two low stacks, where they draw in by up to 7 cm), pots that never go through the pile, the boat's side, her hauler or the davit's post, no head in the
pot it carries, nothing there twice (in the hand and on the station), light that turns with the station, what the mesh baker reads, clips that join, what is
in the hand at the first and last frame, clips and drawn stations that agree, room on deck for every boat in `data/boats/`, catch that lies on its table, and
rig 13's own 223 clips unchanged. They also pass with the boat as pull request 2018 has her (at `86a77dd5`).
