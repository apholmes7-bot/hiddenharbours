# The building maker: the art

The player buys an empty lot and designs the building that goes on it. This page is about the drawing side only.
Pictures: `docs/art/rigs/building-maker-1/review/`. Status: **all seven steps are done.** Nothing is in the game.

It serves P2 (Dory to Dynasty: a place of your own that grows) and P3 (Living Working Coast: it must look as if it always stood there).

## How it works, in plain words

The player's choices become a short list, at most about 500 letters for the twelve shown here. The maker builds the whole thing as a small model:
rectangles on the 1 m squares, a roof on each, windows laid out by a rhythm. Then it draws that model from any of eight sides. A roof always
closes, because each roof is a few tilted planes and the lowest one wins; two roofs that meet simply cut each other.

## The proposal, as built

| Choice | As built | Easy to change |
|---|---|---|
| Shape | one to three rectangles; 3 x 4 m to 14 x 28 m | the sizes |
| Floors | 1, 1½, 2, 3; a wing may be lower | storey height, 2.75 m |
| Walls | clapboard, shingle, board, tin, brick, on stone, brick or a slab | colours |
| Roof | gable, hip, gambrel, saltbox, single slope, flat, lean-to | slopes, overhang |
| Windows | a rhythm for each wall, a shape, then one window moved a square or taken out | spacing, sizes |
| Doors | front, back, goods (swing, or roll-up), serving hatch, a loft door upstairs | sizes |
| Stairs | straight (1 x 4) or turned (2 x 3 corner), against a wall; the best place, or one of three offered, or the player's own | where it prefers to stand |
| Extras | chimney, stove pipe, porch, awning, sign board, lamp, flower boxes, outside stair, dormers | sizes |

Upstairs windows stand over those below. A window that would hit a corner, a roof line, a door, a porch or an outside stair is left out.
The numbers stand together in `NUM` and `SIZE` at the head of `buildingMaker.js`.

## Order of the work

1. **Twelve buildings from twelve lists: done, and accepted.**
2. **One building growing choice by choice: done** (`review/03`, and `05` for windows and stairs).
3. **The whole output: done** (`review/04`): day, night light, roof, near walls, each floor by itself, and the description for the game.
4. **A rule and a check for everything, on 300 random buildings: done.** All the rules hold, twenty of them by now; the 40 strangest are in `review/06` and `07`.
5. **Going up and growing old: done** (`review/08`): stakes, footing, frame, roof on, finished, and ten years on.
6. **Bare rooms: done** (`review/09`): four kinds of floor, four of wall, skirting, thin walls with doorways.
7. **Numbers: done.** They stand in the intake page.

## Settled by the director

- The hand matches well enough to go on.
- Dormers are a choice.
- Roof pitch (low, normal, steep) stays a choice.
- No warning for a big wall without windows: the picture shows it.
- A stair that would hide the floor is cut low, with its wooden treads showing on top.
- The game saves only the short list and draws the pictures when a village loads.
- Doors that open, inside and out, are the next small piece, once the game side has tried this.

## What the 40 strangest showed

Mended: porches that half covered a window; tin seams and wall shingles that broke into dots on a slant; doors that did not fit under a low eave; stairs with no place.
Left alone, because a player chose it: tall narrow buildings, and big walls with no windows. They look bare, not broken.
