# Sea life: lobster, crabs and shellfish

Three crustaceans and six shellfish, drawn again at their true size: 32 pixels to the metre, the game's camera at 40 degrees, flat stepped
tones, no outline, no dots. Plain Node draws everything here. **Nothing in this folder has been run in the game.**

What the game side has to do, the list of changed outlines, and the open choices: `docs/art/sea-life-shell-1-intake.md`.

## Look first

| Picture | What it shows |
|---|---|
| `review/gate.png` | lobster and both crabs, today beside new, at 4x and 1x, with a 1.8 m figure |
| `review/states_<animal>.png` | every state, every heading, dry and in the water |
| `review/plates.png` | the field guide plates and the icons |
| `review/shells.png` | lays, handfuls, live clumps, the clam sign and jet, the beds: today beside new |
| `review/outlines.png` | all nine as black shapes |
| `review/today.png` | what the game has now |
| `review/alive_<place>.gif` | one moving preview per place, at real speed. The water in them is a plain mix, not the game's sea |

## Run it

From the repository root, Node 18 or later, nothing to install:

```
node docs/art/rigs/sea-life-shell-1/bake.cjs                    writes sheets/, held/, vectors/, colour-card.json
node docs/art/rigs/sea-life-shell-1/checks/check.cjs --prove    every check, and proof that each can fail (about 35 s)
node docs/art/rigs/sea-life-shell-1/review/gate.cjs             and sheets.cjs, states.cjs, shells.cjs, previews.cjs
```

The previews, the checks and the review sheets read some of the game's pictures. If one is a text file of three lines, fetch it with
`git lfs pull --include "<path>"`.

## Load order

The old rigs first, untouched, then ours:

1. `deck-loop-kit/Art/isoSolid.js`, then in `catch-pass-2-kit/Art/`: `fishIsoRig2.js`, `shellfishRig2.js`, `crustaceanRig2.js`, `catchKit2.js`
2. `coast-species-kit/Art/coastSpeciesRig.js`, `carry-shellfish-kit/shellfishBeds.js`
3. `notebook-kit/Art/dialogueBubbleRig.js`, `notebook-kit/Art/notebookRig3.js`, `catch-pass-2-kit/Art/fieldGuidePlateRig.js`
4. from `Art/` here: `seaLifeColours`, `crustBodies`, `pixelDraw`, `crustPixels`, `seaLifeCrust`, `seaLifePlates`, `seaLifeBeds`, `seaLifeShells`, `seaLifeDen`, `seaLifeBehaviour`

`lib/load.cjs` does exactly this.

| File | What it holds |
|---|---|
| `Art/seaLifeColours.js` | the colour card, and how a colour is cooled for the water |
| `Art/crustPixels.js` | the small animals, placed pixel by pixel: a shell map per heading, and claws, legs and feelers as parts |
| `Art/crustBodies.js` | one low-poly body per animal, for the mesh in the hand |
| `Art/pixelDraw.js` | faces to pixels, and the pass that leaves no pixel alone |
| `Art/seaLifeCrust.js` | stands in front of `Crustacean2.render`; adds `heldFaces(kind)` and `deckSheet(kind)` |
| `Art/seaLifePlates.js` | the plates, the new rows in `VIEWS` and `ORDER`, the icons |
| `Art/seaLifeShells.js`, `seaLifeBeds.js`, `seaLifeDen.js` | shellfish, beds, the den stone |
| `Art/seaLifeBehaviour.js` | `schedule` and `react`, with every number in one table |

## Good to know

- **Why the small animals are not renders.** At 13 pixels a rendered solid is mush. The 3D bodies were tried first and kept only for the hand.
- **The crusher claw is on the animal's right.** West is east turned over, but the two claws change places, so no row is another's mirror.
- **`render` throws for an unknown animal.** `cooked: true` still draws today's red lobster, by the old rig, to the byte.
- **`scale` is taken and not used.** Small and big animals come in a later pass; until then every lobster is drawn at one size.
- **A crab's walk is 0.075 m/s** (0.05 before) and the green crab sidles at 0.085 (0.16 before), so that their feet do not slide.
- **The beds keep today's cover, pixel for pixel,** and no shell is cut by a piece's edge, so every join holds.
- **The four clam-sized shells differ by colour first.** At 2 or 3 pixels there is no room for more. The shape is told on icon and plate.

## The schedule

`schedule` keeps nothing. It cuts the flow clock into rounds: a stay at home, then perhaps a trip. A trip is made only if the tide formula
says that every step of it will have 0.3 m of water. At home an animal stands in the open only if that whole stay is wet; else it is dug in,
or drawn in under its stone. If the game holds the hour, walking goes on by `flowSeconds`; a trip under way when the hour is held can then
be judged again, so avoid holding the hour for long while an animal is in view.

`heading` is where the body faces, in degrees clockwise from north; the sheet row is `round(heading / 45) mod 8`. Draw `DenStone_back`, then
the lobster, then `DenStone_front`, all three with their pivot on the lobster's home; an animal that is out sorts by its own y.

`vectors/` holds 288 rows an animal and one reaction run in half-second steps, for the game's own test. Work the level out from
`totalSeconds`: it is rounded in the file.
