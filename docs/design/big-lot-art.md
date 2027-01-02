# A larger lot with its own dock: the art

**For:** the director, and whoever builds it into the game. **Pictures:** `docs/art/rigs/big-lot-1/review/`, start with sheet 02.

## What it is like
A dark spruce wood with a clearing in it, four corner stakes with red rags, string between them, and a board with nothing on it. Through a gap to the
north you see the bay. You clear it tree by tree, lay a cart track down to the water, and build a landing stage. Later a house and a small shed can
stand there, and in the end a working yard with a pier long enough for a 12 m boat. The camper lot stays the camper lot: no house is ever drawn on it.

## Where
St Peters, the north wood, between Ginny's and the old cannery, 40 x 30 m, long side east to west. The dock points north into the bay.

## Settled by the director
- The landing stage falls dry at the lowest tides: the player has to watch the water, and the long pier is worth saving for.
- The board at the front stays empty until its words, and how the lot is bought, are decided.
- The player chooses where the house stands, anywhere on the squares. The dock stays in its one place, because the depth there has to be right.

## New pieces
Sizes, pivots, standing places, what blocks walking and memory are in `pieces.json` and `sheets/manifest.json`. All have eight headings.

| Piece | Squares | States |
|---|---|---|
| Fallen tree | 6 x 2 | green, old |
| Boulder | 3 x 2 | one. It stays where it is in all four pictures |
| Large stump | 2 x 2 | cut, old and grey, half dug out, gone |
| Log pile, plank pile | 4 x 2 | low, half, full |
| Empty board | 2 x 1 | one. No words on it |
| Corner stake | 1 x 1 | one |
| Dock at the land | 3 x 3 | one |
| Dock, a length; dock, the end | 3 x 4 | shallow, middle, deep: how far the piles go down |
| Ladder | 1 x 1 | beach, shallow, middle, deep |
| Plank pile, covered and roped down | 4 x 2 | one |
| Boat keel up, roped down | 4 x 2 | yellow, red |
| Old tyre on the dock's side | 1 x 1 | one. Hangs outside the deck, set in from the edge like the ladder |
| Mooring post | 1 x 1 | free, tied |
| Dock lamp on a bracket | 1 x 1 | one, with its night light |

No piece needs a mirrored picture. The boulder, corner stake and mooring post could share pictures between headings, but are so small that it saves nothing.

## The dock
- **Two stages from the same pieces.** Landing stage, 7 m: at the land, the end. Pier, 23 m: at the land, four lengths, the end. Going from one to the other, the end piece is moved out.
- **Height.** The pivot of every dock piece is on top of the deck. The deck lies 3.2 m above mean water. The region file has the tide at 2.2 m either way, so the highest tide stands 1.0 m under the deck and the lowest 5.4 m.
- **Water is left out.** Piles and ladders run down to the sea floor, dry, black and weedy where the tide leaves them so. The game must hide what is under water or under the beach.
- **The landing stage falls dry.** Its outer end was given as a sea floor at about -1.8 m. At the lowest tides there is no water there, so a dory floats at the stage only while the water is above about -1.6 m. At the pier's end the piles are made for a floor at about -4.4 m: **measure the real one there first.**
- Boats lie on the east side. The low timbers along the edges block walking; the ladders are the way down.

## Winter and gale
- **Winter.** Snow comes from each piece's own snow picture, at the cover the game already uses for houses. No boat lies at the landing stage; the dory is keel up on the land, roped down. Garden beds are empty and a path is trodden from door to shed to wood pile.
- **Gale.** Shown in autumn at the highest tide. The wind is from the west, so a boat on the pier's east side is pushed off it and hangs in her lines: bow, stern and springs, each to a mooring post, with tyres for when she swings back.
- **What the player could do before a gale:** cover the planks, turn the dory over and rope it, take in washing and fish, put out more lines. Whether anything is lost if they do not is a game question, not settled here.
- **For the game to draw itself:** wind in trees and grass, smoke, rain, falling snow, the breaking sea, spray, and the mooring lines between post and boat. They are stand-ins in these pictures.
- The fleet's lobster boat has no snow picture, so it is not shown in winter.

## What is reused
From the camper lot: fence, corner, gate, string, brush heap, beds, hen house, washing line, racks, saw buck, work bench, boat trestle, small shed and the rest. From the game's
kits: trees and plants of pass 6, house, workshop, the dory and the lobster boat, people. Nothing of them is changed.

## Stand-ins
- Ground, shore, water, evening light and lamp pools are only there to show the pieces. The floor of the wood (needles, moss) is not a tile for the game.
- A felled tree with its branches on is a living tree's picture laid down. It has no sheet.
- The house and the workshop show that the lot has room for them. Where the house stands is the player's choice; which buildings they will be is not decided.

## Not checked
- Nothing has been seen in the game. The trees are placed for these pictures; the game's own wood stands differently.
- The sea floor under the pier, and whether the ground slopes.
- Sawing logs into planks has no movement for a person yet, as already noted for the saw buck.
