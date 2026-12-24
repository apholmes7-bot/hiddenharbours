# Land animals 1: red fox, snowshoe hare, raccoon, beaver, coyote

The first wild land animals, drawn from code in eight headings each, with their habits, their places and the few things they live in.
Made in a container without Unity, a graphics card or C#: nothing here has been run in the game. What the game side needs is in
`docs/art/land-animals-1-intake.md`.

```
node docs/art/rigs/land-animals-1/checks/run.js            # every check, about 15 seconds; last line RESULT: PASS or FAIL
node docs/art/rigs/land-animals-1/checks/run.js --prove    # breaks each check on purpose; each must then fail
node docs/art/rigs/land-animals-1/bake.cjs                 # the sheets, contracts and props, from the rigs
node docs/art/rigs/land-animals-1/tools/places.cjs --write # places/*.json from places/points.json
node docs/art/rigs/land-animals-1/tools/vectors.cjs --write
node docs/art/rigs/land-animals-1/checks/render.js audit outlines gate film raccoon beaver coyote silver family
node docs/art/rigs/land-animals-1/checks/render.js mask away coming grass den lodge wake    # the second pass, old beside new
```

Node 18 or later, no packages. The places need the three height pictures: `git lfs pull --include "<path>"`; the tool names the path.
After a change to a rig: vectors, bake, checks, in that order.

## What is where

| | |
|---|---|
| `animalPainter.js` | camera, light, ramps, clean-up. Shared by animals and props |
| `quadruped.js` | one four-legged body: joints, gaits, the export every animal has |
| `<animal>IsoRig.js` | measures, coats, states and poses of one animal |
| `props.js`, `openBins.js` | den, lodge, stumps, branch; the two open bins |
| `sheets/` | the sheets, a contract beside each, `props/` with `props.json` |
| `habits.js`, `habits/*.json` | the engine, and every number of one species in one file |
| `habits/vectors/` | 280 recorded schedule rows and 8 reaction runs per species, and hash rows |
| `places/` | one file per den; `points.json` is the hand-set source of all of them |
| `proofs/` | the review sheets; `a1` to `a7` lay old beside new, one for each point of the second pass |
| `checks/before.json` | a few states as they were before the second pass, recorded once; the new checks are proved on them |

## The animals

| | Length on its sheet, side on | States (columns) | Its moment |
|---|---|---|---|
| Red fox, and one silver | 31 px with brush | 12 (54) | the pounce: `listen`, then `pounce` |
| Snowshoe hare, brown and white | 15 to 16 px | 12 (43) | sitting up, ears high: `rise`, `upright` |
| Raccoon | 27 px | 13 (54) | paws in the bin: `climb`, `look`, `reach` |
| Beaver | 32 px | 11 on land (42), 6 in water (29) | dragging a branch to the lodge: `drag`, `haul` |
| Coyote | 38 px within a tenth | 13 (51) | howling: `headback`, `howl`, `lull` |

How the real ones stand and move, which is what the poses follow:

- **Fox.** Light on straight thin legs, back level, brush low and level behind. Walks four-beat, trots in diagonal pairs. Mousing, it
  freezes with its head cocked, then goes up and over and comes down nose first.
- **Hare.** Never walks: hind feet land together, long and flat, ahead of the fore. At rest a round crouch; alarmed or curious it
  sits bolt upright and works its ears one at a time. White in winter, but the ear tips stay black.
- **Raccoon.** Hips higher than shoulders, head low, flat-footed shuffle, a humped gallop. Feels about with both hands.
- **Beaver.** A loaf on short legs; waddles, drags its tail, sits up to eat. Low in the water: a head, a little back, a V behind.
- **Coyote.** Long legs, narrow chest, tail hanging, never curled or held up. Trots across open ground; howls sitting, muzzle up.

## How the drawing differs from the birds'

The camera, the headings, the pivot rule, the light and the five-step ramps are the cormorant's. The solids are not facets but round
cones that every pixel meets exactly: no faces, so nothing can be inside out, and thin legs do not fall between pixels. A pixel asks
16 rays and takes what most of them hit. The clean-up then runs until no pixel stands alone and no checker cell is left.
Only a drawn eye may be one pixel; the check lists how many there are.

## What we found in today's art

- `foxRig.js`: its near-black ring is 22.6 % of all its pixels, and it fails our checks for outline, headings and legs.
- `Cormorant.png` has 996 lone pixels and 212 checker cells; `Heron.png` 4,022 and 398; `Hen_red.png` none.
- The hen is 8 pixels wide due north and south, as the brief says. In the same view ours are 8 (hare), 11 to 13 and 8 (coyote,
  which really is narrow).

## The habits in short

- Flow time is cut into beats of 40 to 55 seconds. A beat has one target, drawn from the seed and the beat's number. In a beat the
  animal goes from the last beat's target to this one along proven legs, then does short acts. Only two beats are ever looked at, so
  any moment can be asked first.
- **Hour, day and season come from total seconds; distance walked and frames come from flow seconds.** While the opening holds the
  hour, the animals keep moving.
- In its hours an animal keeps to one lookout for that dawn or evening and shows its moment there again and again.
- `react` is a small step function. `coverFor` picks the way out: along proven legs, not past the person, not a way they could cut off.
- **Two things are added to the signatures of the brief.** `react` may be told `home: true` (nobody comes out while someone stands at
  the door), and the host may set `arrived` on the state when the animal has reached its cover.

### When it is called home

A gale, the tide on the clam flats: `schedule` then answers `present: false` at once, wherever the animal was. If the player can see
it, the host should walk it to the cover `coverFor` gives, and only then stop drawing it.

## Working rules we bent, and numbers that are ours

- **The raccoon runs at 6 m/s and the beaver scrambles at 3.2.** A raccoon that must always outrun a 5.5 m/s sprint needs it; the
  beaver instead never feeds more than about 3 m from the water.
- **The branch the beaver drags is 0.6 m, the one it swims with 0.76 m.** With 0.8 m on land the cell would cut it.
- **The hare has no walk and no trot.** It has `creep` and `hop`.
- The howl is 3 seconds with 8 frames of 375 ms, so it is the slowest clip of all.
- The fox stays in its own fields at Nine Mile Creek, 45 m or more from every way of the coyote.

## The silver fox

One fox, the one in the fields of Nine Mile Creek, wears a silver coat (`coat` in its place file; `schedule` returns it). Same frames,
same habits, same species. Its back is drawn lighter than life, so that it still shows on dark ground.

## The second pass

Seven things were made better before the animals go into the game. No id, state, cell, pivot, heading, frame count or frame time changed, nor any habit or place.

1. **Raccoon.** Its head is drawn by hand for the eight ways it can face (`HEAD` in the rig) and set on the posed body at its own depth. A light
   brow, a dark band over both eyes two pixels deep, a light muzzle. The tail is carried higher, so that its rings show in every frame.
2. **Coyote from behind.** Hand-drawn head with two ears and a dark step at the neck, shoulders wider than the hips. North-east and north-west
   only needed the new body; their heads were good and stay.
3. **Fox coming and going.** Hand-drawn head for north and south, white chest, darker root to the brush. In the pounce the body is shorter, the
   paws stand out to the sides and the brush swings, so it is no stick.
4. **Found in the grass.** `EDGE` in each rig: the upper edge goes a step up, the foot a step down, inside the shape. The white hare got a grey-blue under side.
5. **Fox den.** Grain and tufts of the ground, and four tones: `foxDen` is summer, `foxDen_spring`, `foxDen_autumn` and `foxDen_snow` the others.
6. **Beaver lodge.** About 40 thicker sticks instead of 170, in wood and grey with a few peeled, mud between them, a foot in pieces with short ripples.
7. **Beaver in the water.** Short bent pieces that slide back and are gone inside the cell; when it floats, four small bows, never a closed ring.

**Where the list was a little off:** the standing red fox and the raccoon already had a light enough upper edge; the hare, the beaver, the coyote and the silver fox
from behind did not. What hides a fox at the edge of a meadow is the grass standing before it, not its colours.

## What still reads wrong

- Due south the hare's ears lie over its back: it reads by the black tips, less by its outline.
- **In tall grass nothing helps.** Where middle or tall meadow grass stands before a hare, raccoon or beaver, only an ear is left. That is a matter of places.
- The brown hare at dusk is still the hardest to find. That is what its coat is for; look for the ears.
- In two or three frames of the pounce seen from behind, the fox's head is down behind its own body: rump, brush and paws only.
- The coyote from behind is narrow, as it is in life. At 1x it reads by ears, neck and black tail tip, less by its outline.
- Due south, running, the fox is still long for its width; the face carries it.
- The spring den is a little fresher than today's grass, which has one green for spring and summer.
- The mask is stronger than in life. At this size a softer one is lost again.
- Due north the legs of raccoon and beaver are only a foot at each side.
- A leg crossing at an odd angle is drawn in the nearest of eight headings, as for the hens, so the feet drift sideways a little.
- The fox in mid-pounce hangs well above its pivot. Without the game's shadow on the ground it looks like flying.
- The silver fox's back is light enough to show at night; by day its white brush tip stands out a little less for it.
- The splash of the tail slap is still a crown of hard white points; it was not among the seven.
