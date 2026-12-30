# Catch storage 1

How fish, crabs, lobsters and shells look once they are kept: look into any pail, tray, tote, crate, freezer or fish counter and know
what is in it and how full it is. 32 pixels = 1 metre, the game's camera at 40 degrees, flat stepped tones, no outline, no dots.
Plain Node draws everything here. **Nothing in this folder has been run in the game.**

What the game side has to do, and the open questions: `docs/art/catch-storage-1-intake.md`.

## Look first

Every sheet in `review/` has the picture at 1x and, below it, larger.

| Sheet | Shows |
|---|---|
| `gate-pail.png` | cod, herring, lobster and mussel in the pail, today above new, on wet sand, on wet planks, in the hand of a 1.8 m figure |
| `scene-shore.png`, `scene-deck.png`, `scene-market.png` | the things in their places, by day and by night; the shore also in snow |
| `today.png` | every place that shows a catch today |
| `looks-half.png` | all looks at half, in the pail, the tray and the tote |
| `pail.png`, `pail-facings.png`, `pail-on-its-side.png` | the hand pail |
| `hod.png`, `carry.png`, `deck-tray.png`, `deck-crate.png` | hod; tray, tote and crate in two hands; the small boats' tray; the neighbours' crate |
| `market.png`, `freezer.png`, `fillets.png` | ice bed, tanks, gutting tables; the beds of frost; the fillets |
| `codFlake.png`, `herringSticks.png`, `pallets.png` | drying fish; bait on the trucks |
| `wet-and-snow.png`, `night.png` | seawater, snow, and the game's dark tint |
| `held-pail.png`, `held-deck.png` | the files of faces, painted |

## Run it

From the repository root, Node 18 or later, nothing to install:

```
node docs/art/rigs/catch-storage-1/bake.cjs                    sheets/, held/, manifest.json (about 10 s)
node docs/art/rigs/catch-storage-1/checks/check.cjs --prove    every check, and proof that each can fail (about 45 s)
node docs/art/rigs/catch-storage-1/tools/review.cjs            the review sheets; tools/gate.cjs makes the gate
node docs/art/rigs/catch-storage-1/tools/search.cjs pail ground   how the arrangements were found, see below
```

Some pictures of the game are read. If one is a text file of three lines: `git lfs pull --include "<path>"`.

## Load order

1. The shell kit's animals (`sea-life-shell-1/lib/load.cjs`) and the finfish kit's (`sea-life-finfish-1/tools/host.cjs`): `lib/animals.cjs` hands them over as `StorageAnimals`.
2. Borrowed containers, loaded and never edited: `carry-shellfish-kit/solid.js` and `containers.js`, `deck-loop-kit/Art/isoSolid.js`, `catch-pass-2-kit/Art/clamHodRig.js`, `deck-crate-kit/deckCrateRig.js`.
3. From `Art/`: `storageFaces`, `catchFill`, `catchSeeds`, `catchLooks`, `storagePail`, `storageHod`, `storageCarry`, `storageCrate`, `storageLaid`, `storageHeld`, `storageDeck`, `storageWater`.

`lib/load.cjs` does exactly this. The fish market, freezer, drying, pallets and snow are in `lib/`: they start from another kit's picture and change only the catch.

| File | What it holds |
|---|---|
| `Art/catchFill.js` | **the one builder.** Container, look, step and seed in; a list of animals with place, heading and size out; then their pixels |
| `Art/catchLooks.js` | what each look is made of and in what order it goes in |
| `Art/catchSeeds.js` | which arrangement each facing uses |
| `Art/storageHeld.js` | animals of 5 to 18 faces, and the held pail |
| `Art/storageDeck.js` | the deck tray, its ice and lid, the open crate and the stack, as pictures and as faces |

## How it works

- **No animal is drawn here.** Each is a picture of its own rig, copied pixel for pixel, cut only by a rim, a slat or a neighbour. A lying fish is `deck` column 0, a standing one `tail`, crabs and lobsters `lay`, shells `renderItem`. One more: `belly`, a herring lying a little further over, pale side up. The rig draws it too; only the turn is set (`lib/animals.cjs`). It is used in the dry blue tray, where blue backs vanish.
- **A fuller step is the step before with more on top.** The list is one list; `few` is its beginning. So nothing that is in ever moves.
- **What went in first stays in sight:** at least half of it still shows at the next step, and a mixed load keeps its main colour at every step. A second crab or cod may slip in behind the first.
- **Cod in the pail are told by the fork.** 1, 2, 3, then 5 tails, side on, each at its own height, one pale side to us and the last bent over the rim. They look the same in every facing.
- **The surface rises.** Each step may fill the mouth up to a row of its own. Only tails, claws and feelers may pass the rim; at `brim` a round mound does.
- **No crumbs.** An animal is not laid where a cut would leave a patch of it under four pixels. Small shells count with their own kind: they are clumps.
- **Each facing has its own arrangement** of the same animals. `tools/search.cjs` tries some hundreds and keeps the one with the clearest steps, claws over the rim and dark gaps between bodies. The faces use the arrangement of dir 0.
- **Rows and cells.** The pail's rows turn counter-clockwise, as its old sheet has them. Everything else runs clockwise from north.

## Files of faces, `held/`

Metres. `v` four points (a triangle repeats its last), `n` the outward side, `mat`, `tone` (steps added to the light), `edge` (how far the
face is pulled toward the eye, metres), `twoSided` for a thin one. `materials`: five tones, dark to light. `tone step = round(light x 3 +
2.7 + tone)`, 0 to 4, the fleet's law. `keyline: false`: no dark line is wanted. The pail has its grip at 0,0,0; the tray and the crate
stand with the ground under their middle at 0,0,0, x along the long side, y away, z up.

| | Faces |
|---|---|
| Hand pail | 68 empty, up to 218 at brim (at most 250) |
| Deck tray, dry, on ice, lidded | at most 400 |
| Open crate; two shut crates | at most 400 |

## Snow, `sheets/snow/`

The houses' mask format (`cmb-finish/snow.cjs`): one grey byte a pixel, the low six bits how much snow it takes to cover the pixel first
(0 never), the top two its tone. Same size and file name as the picture it lies on, never on the catch.

## Good to know

- Quahog and surf clam use `clam`. Haddock, pollock, tomcod and cunner use `ground`; smelt, mackerel and bass use `silver`.
- `fish`, `shell` and `crust` are the mixed looks: cod with herring, clams with mussels, lobster with rock crab.
- Two herring or two shells may touch; two lobsters are turned apart and the dark inside shows between them.
- The slats of the crate show an animal as one dark tone, with a real claw at the lid. That run of tone is the one thing here that is a colour of the rig's card and not a picture of the rig.
- The fillets are drawn by hand: a fillet is not an animal.
