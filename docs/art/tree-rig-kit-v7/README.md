# Acadian tree rig, pass 7: trees that grow by where they stand

Pass 6 gave the trees their light and their year. Pass 7 gives them their shapes. The leaves, the light rule, the bark
grain, the snow steps, the season tables, the channels and the ramp table are pass 6's and are not reopened here
([`../tree-rig-kit-v6/README.md`](../tree-rig-kit-v6/README.md) describes them). **Nothing in the game reads pass 7 yet.**
What the game side needs to take it in is in [`../tree-pass-7-intake.md`](../tree-pass-7-intake.md).

    ../rigs/treeIsoRig7.js                       the rig → globalThis.TreeRig7 (plain JS; loads nothing older)
    ../rigs/_treeBake7.js                        the bake harness → globalThis.TREE_BAKE7
    ../rigs/gameplay/trees/treeIsoRig7.*.json    one sidecar a species, with the ground footprints of the dead wood
    checks/run.js                                the checks, and what writes the sidecars, a full bake and the checksums
    checks/measure.js                            the ruler: shared outline, bare trunk, foot, dark share, masses, lean
    checks/render.js, scenes.js, draw.js         the proof sheets and the three comparison scenes
    audit/                                       what was wrong with pass 6's shapes, looked at first
    proofs/                                      every sheet at 1x
    SHA256SUMS.txt                               every file above

## Run it (Node 18 or newer, no packages, no editor)

    node docs/art/tree-rig-kit-v7/checks/run.js                       # every check; exit 1 on a failure
    node docs/art/tree-rig-kit-v7/checks/run.js --only RedMaple feet  # one species, one check
    node docs/art/tree-rig-kit-v7/checks/render.js [sheet ...]        # proofs/*.png (no name: all of them)
    node docs/art/tree-rig-kit-v7/checks/run.js bake <dir>            # every sheet + Trees7.json (YEAR=four adds thin and fall)
    node docs/art/tree-rig-kit-v7/checks/run.js sidecars              # after any rig edit
    node docs/art/tree-rig-kit-v7/checks/run.js table                 # species, stand, drawings, height, sheet, south of a path
    node docs/art/tree-rig-kit-v7/checks/run.js sums                  # last of all

What a run prints is written to `checks/out/`, which git ignores.

## Look at these first

    proofs/scene-wood-*.png, scene-yard-*.png, scene-shore-*.png    three places, each drawn twice from one list of tree
                                                                    positions: pass 6 above, pass 7 below; summer, autumn, snow
    proofs/species-<Key>.png        every drawing of a species in every look, beside pass 6
    proofs/two-picture-*.png        the two-picture year beside four separate pictures
    proofs/dead-wood.png            the dead wood, in snow, and what each piece covers on the ground
    proofs/fallen-leaves.png        leaves on the ground at each step of autumn and under a first snow, leaves in the air
    proofs/headroom.png             two people under the outer boughs of every broadleaf yard tree
    proofs/south-of-path.png        who may stand on the south side of a path, and who hides the people on it
    proofs/gate-*.png               the first three trees, at noon, sunset and night, and in one place with a house

## Habits: one species, grown up to three ways

| Habit | Where it stands | How it grows |
|---|---|---|
| `mature` | in a wood | tall and narrow. A broadleaf has its leaves in the upper half, on a trunk bare for 49 to 64 % of the height; a conifer has dead twigs under a high skirt. Four drawings. It keeps pass 6's key: it takes the place of today's sheets. |
| `yard` | by a house, a lane, a field | broad and full, low heavy limbs, a short thick trunk (bare for 18 to 25 %) with its roots showing. A conifer is clothed nearly to the ground. Two drawings. |
| `coast` | the shore and headlands | a third to two thirds of the height, dense, the trunk bent and the crown streaming RIGHT and slightly away, as the wind blows in every region; dead twigs to windward. Two drawings, three of the white spruce. **Never mirror one.** |
| `dead` | anywhere in a wood | the dead wood: no leaves, no season. |

| | mature | yard | coast |
|---|---|---|---|
| Red spruce, white pine, white cedar, red maple, red oak | 4 | 2 | |
| Black spruce, balsam fir, tamarack | 4 | | 2 |
| White birch | 4 | 2 | 2 |
| **White spruce** (new) | 4 | 2 | 3 |
| Trembling aspen | 4 | 2 | |
| **Sugar maple** (new) | 4 | 2 | |
| Apple, **mountain ash** (new) | | 2 | |

Added after the first drop: the aspen's `yard` form, since an aspen by a lane is common on this coast and the wood's own
looks like a pole when it stands alone; and a third shore drawing of the white spruce, taller, straighter and bare-legged, so
a row on a shore no longer leans as one. Its sheet is taller for it, so the leaves of the first two are laid afresh; their
outline and limbs are as they were. No other drawing changed but in its snow.

**The drawings of a habit differ by what happened to them, not by noise.** Each drawing is one entry in the species' `v`
list, and its events are: a forked leader, a broken top, a lost limb (its stub stays), a heavy side, twin trunks, a side
kept bare by a neighbour, a second top that took over. Outline shared by two drawings of a habit is 0.11 to 0.71 (pass 6:
0.59 to 0.87).

## How a tree is grown

A species is a row of data: true size, colours, year, and `grow`: a set of numbers for each habit, with one `v` entry a
drawing. The grower reads the row; no species has code of its own.

- **Broadleaves.** The leaf masses are placed first, in clearly different sizes (`sizes`; the largest is 5 to 16 times the
  smallest), inside the crown the habit asks for, with room left for sky. Then the wood grows to them: limbs run from the
  masses back to the trunk and join as they meet, so every mass hangs from a limb that can be followed, and a limb is as
  thick as what it carries. Bare, a limb runs out in twigs and never in a blunt end.
- **Conifers.** Boughs in uneven whorls, long ones beside short ones, some toward the viewer, some missing; each droops or
  lifts as its species does. Under the skirt the old boughs stay as dead twigs.
- **The shore** (`sweep`) is grown as the habit asks and then shaped by the wind: the stem bends more the higher it goes,
  what grew to windward is short or dead, what grew to leeward streams out, the top is sheared to a slope.
- **Feet.** Roots leave the trunk above the ground, run out unevenly and go into it. No trunk ends in a level cut.
- **Dead wood** (`snag`, `stump`, `log`, `plate`): flat sawn, torn and earthy faces are drawn in their own plane, and moss
  lies in flat patches on what faces up, and low on a standing trunk.

Every state of one tree shares one skeleton, one cell and one pivot. Pass 7 grows full-grown trees; the younger sizes
still draw (`stage`), by the same rows made smaller, and nobody has looked at them.

## Colour

No two species share both their middle and their lit summer green any more; the pairs are made from the tree set's own
tones. New tones: three of the four allowed. `ws2` #33523F and `ws3` #6F8869 are the white spruce's grey greens (grey, not
blue: the hue check holds them); `dw3` #8F897B is weathered dead wood. The mountain ash and the sugar maple needed none.

## The two-picture year

A leaf-dropping tree is baked as `full` and `bare`. **The numbers live where they always did: in the alpha of the full
sheet's `_form`, the turn order, 1 to 254, 0 on wood.** Its meaning is unchanged, a leaf's place in line: what turns first
falls first, and what falls last comes out first in spring. No channel changes its meaning and the top bit of `_form` blue
is never set.

| Step | Drawn from `full` where the number is over | Share of the crown out | Which picture casts the shadow |
|---|---|---|---|
| `full` | 0 | all | full |
| `most` | 76 | 70 % | full |
| `half` | 140 | 45 % | full |
| `few` | 205 | 20 % | bare |
| `none` | 254 | none | bare |

A texel whose number is over the step's cut is taken from the full sheets, every channel of it; any other from the bare
sheets. `leavesAt(key, day, u)` names the step for a day, by thirds of the spring and autumn states' days;
`twoPicture(key, { habit, variant, step })` is the reference reader. `seasonAt` still decides the state and the colours.

The numbers are settled in the rig so that at every step no leaf floats, no leaf is cut to a scrap, no leaf goes and comes
back, and the share stays close to the table's: a patch of leaves that would hang in the air at a step is moved to fall before it.

**It holds, on the red maple and on the other seven.** `proofs/two-picture-*.png` puts it beside four separate pictures.
91 to 100 % of what the separate spring and autumn pictures show is already in the two. The autumn is better than the
separate one, which drops whole masses at once; the spring is a little plainer, since the separate `thin` picture thins
every mass by itself. `thin` and `fall` are still drawn on request (`shape: 'thin'`, or `year: 'four'` in the bake).

## What falls

- **A patch of leaves for the ground** under each of the eight leaf-dropping species: whole leaves in ragged drifts, flat, with
  the ground showing through. It has the tree's own channels and ramp row, so it is lit as the tree is. A leaf **lies once its
  number is no more than the step's cut**, so the ground fills exactly as the crown empties (within 3 points at every step).
  `litterOn(key, day, u)` names the step for a day: from the first fall day to the end of winter, nothing from spring on. Snow
  covers it from the edge in. `litterAt(key, { step, snow })` is the reference.
- **A leaf in the air**, four shapes shared by the eight species, four frames each: its face, half turned, on edge, its back.
  `leafBit(key, frame, { variant })`, in the tree's own peak colour. One flat tone a frame. Larger than life, or it would be
  two pixels.
- **A clump of snow sliding off a bough**, four frames: it leans, slides, falls in two, breaks up. Plain snow white,
  with no painted shade. `snowBit(frame)`.

## Snow on bare limbs and twigs

One exception to pass 6's snow rules, for trees that drop their leaves and for dead limbs. Under pass 6's rule a tree's
nine thickest limbs held a few caps, and a bare wood hardly read as snowy.

- **Limbs** about 2 px thick or more carry a **broken white line** along the upper side: one row on a thin limb, two or three on
  a thick one, more gaps the steeper it stands, none on one that is nearly upright, and always dark wood under it. On limbs
  3 px thick or more, 73 to 82 % of the upper edge is white at full cover, by species (it was about half).
- **Forks** hold a small heap.
- **Twigs** 2 px deep or more are white along the top, in short lines. A twig one pixel deep stays wood. At full cover
  14 to 39 % of a tree's twig pixels are white. They whiten after the limbs, half the bunches at the second step of cover and half at the third.
- **The wood stays whole.** Snow can only recolour what is drawn, and on snowy ground white wood is gone. So at every cover the
  dark wood of a tree is one piece: no twig is ever cut loose to hang as a crumb.
- **Dead limbs and twigs** wear the same: those under a conifer's skirt (17 to 44 % of their twig pixels white) and those of
  the dead spruces and the broken trunk (17 to 23 %, for they are finer and hang steeper).

The snow on a conifer's leaves, on stumps, on the fallen trunks and the root plate, and at a tree's foot is unchanged.

## Shadow

As pass 6: one flat silhouette, sheared from the pivot by the game, and no disc and no pool at the foot; the root-flare
shade is the only seat. Two additions: the leaf step says which picture casts, and a **lying** piece is not sheared from
its pivot, because its far end is far, not high (`castShadow` does it by each pixel's own height; the sidecar gives the
game a plain rule).

## Memory

As the game stores a tree (10 bytes a pixel in all). `checks/run.js memory` counts it from the cells.

**60.28 MB, against a limit of 70.55 MB** (today's eleven species). With four pictures instead of two it would be 105.10 MB.
By habit: mature 35.27, yard 19.78, coast 3.06, dead wood 1.28; and what falls 0.89. The dearest are the red oak (11.10), the red maple
(8.24) and the sugar maple (8.20). The table by species is in [`../tree-pass-7-intake.md`](../tree-pass-7-intake.md).

## Checks

Pass 6's carried forward: `contract` (what the game depends on is pass 6's, word for word), `palette`, `shapes`, `steps`,
`lit`, `hue`, `bark`, `joined`, `pivot`, `seasons`, `lamp`, `shadow`, `snowedge`, `fruit`, `bakes`, `sums`.

New: `outlines`, `trunks`, `headroom`, `coast`, `masses`, `feet`, `greens`, `leafsize`, `memory`, `same`, `twopicture`,
`footprints`, `litter`, `snowline`, `twigsnow`, `southside`; and `light`, which only measures.
`broken` breaks each new rule on purpose, in memory, and passes only if its check then fails.

Where a check bends, and why:

- **Leaf size.** The rule is that a leaf is never larger, against its crown, than on pass 6's maple. A tamarack's or a
  birch's crown is so narrow that even the smallest legal leaf cluster (it must hold 2 x 2 px) is over that share. So a
  drawing passes if it keeps the rule, or if its mean leaf is no more than 9 px on a broadleaf and 11 px on a conifer
  (pass 6's own leaves run 9 to 17 px).
- **Feet.** Where boughs hide the trunk 14 px above the ground the drawing is skipped and the check says so: 15 drawings,
  all conifers. Conifers are held to 1.35, not 1.5: a spruce's foot flares less than a maple's.
- **Outlines.** The five kinds of dead piece are one-off shapes and are compared by eye.
- **Bare pixels of wood.** A twig may cross another so that one of its pixels is alone in its tone (0 to 22 a species, of
  tens of thousands). Leaves, fruit and snow have none.

## What still reads wrong

Looked at at 1x, sheet by sheet.

- **Broadleaf crowns are still half dark at noon.** The two darkest tones hold 48 to 61 % of the leaves (pass 6: 55 to 67 %).
  Shape helped less than hoped: about four leaf pixels in ten sit a step down by the leaf pattern itself, whatever the crown
  does. The conifers did not
  gain at all: the red spruce went from 61 to 63 % to 60 to 71 %, the white pine from 46 to 49 % to 51 to 53 %. A lighter noon needs the leaf pattern or the light rule, and both are closed.
- **Yard broadleaves still sit in tiers.** The masses are of mixed sizes and hang from real limbs, but seen from 40 degrees
  they stack, and the red oak's crown most of all.
- **The yard white pine** reads as shelves on a pole. True to the tree, but plain beside the spruce.
- **The shore drawings of a species lean alike**, but for the white spruce's third. Ten of one kind in a row read as one gust.
  Mix species along a shore.
- **Bare crowns in snow are busy where many overlap.** The white lies in short lines, and a dense wood is a net of twigs, so
  its far crowns sparkle a little. One tree alone, or a yard, does not.
- **Snow is faint on dead twigs, and thins them.** They are 2 px deep, so half of each turns to snow, and under a conifer's
  crown that snow lies in shade and is grey-blue. On a dead spruce the pale grey wood hides it further. It reads as frost.
- **The broken trunk's one stub** is small and easily lost at 1x.
- **The apple** bears few apples: a fruit may not leave a scrap of leaf beside it, and small leaves leave few places.
- **The leaves on the ground** are one drawing a species, sized to its wood form: under a yard tree one patch is too small, and
  the same patch under every tree of a grove would show. The red maple's has grey-brown leaves in it that read a little like
  stones; they are pass 6's own late-autumn tones.
- **Snow-covered tops against snow.** A spruce's white tip vanishes into white ground behind it, so its last dark flecks can
  look loose. They are joined; the snow between is the ground's own white.
