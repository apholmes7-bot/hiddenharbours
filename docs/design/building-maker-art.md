# The building maker: the art

The player buys an empty lot and designs the building that goes on it. This page is about the drawing side only.
Pictures: `docs/art/rigs/building-maker-1/review/`. Status: **step 1 of 7, waiting for the director's judgement.** Nothing is in the game.

It serves P2 (Dory to Dynasty: a place of your own that grows) and P3 (Living Working Coast: it must look as if it always stood there).

## How it works, in plain words

The player's choices become a short list, at most about 500 letters for the twelve shown here. The maker builds the whole thing as a small model:
rectangles on the 1 m squares, a roof on each, windows laid out by a rhythm. Then it draws that model from any of eight sides. A roof always
closes, because each roof is a few tilted planes and the lowest one wins; two roofs that meet simply cut each other.

## The proposal, as built. None of this is ruled yet

| Choice | As built | Easy to change |
|---|---|---|
| Shape | one to three rectangles; 3 x 4 m to 14 x 28 m | the sizes |
| Floors | 1, 1½, 2, 3; a wing may be lower | storey height, 2.75 m |
| Walls | clapboard, shingle, board, tin, brick, on stone, brick or a slab | colours |
| Roof | gable, hip, gambrel, saltbox, single slope, flat, lean-to | slopes, overhang |
| Windows | a rhythm for each wall, a shape, then one window moved a square or taken out | spacing, sizes |
| Doors | front, back, goods (swing, or roll-up), serving hatch, a loft door upstairs | sizes |
| Extras | chimney, stove pipe, porch, awning, sign board, lamp, flower boxes, outside stair | sizes |

Upstairs windows stand over those below. A window that would hit a corner, a roof line, a door, a porch or an outside stair is left out.
The numbers stand together in `NUM` and `SIZE` at the head of `buildingMaker.js`.

## Order of the work

1. **Twelve buildings from twelve lists: done, to be judged.**
2. Eight pictures of one building growing choice by choice.
3. The whole output: night light, roof and near walls as layers, each floor by itself, footprint, door, stair and lamp places.
4. A rule and a check for everything that could go wrong, then 300 random buildings.
5. Building stages, and weathered after ten years.
6. Bare rooms.
7. Time, memory and what the save must hold.

## Open questions

1. **Does the hand match?** Recommended: go on if the twelve can stand in the same street as the three marked TODAY.
2. **Dormers?** They are the clearest thing today's houses have and these do not. Recommended: yes, as one extra, before step 4.
3. **Roof pitch as a choice?** Recommended: keep low, normal and steep; it is what tells the net loft from the cottage.
