# Intake: a place of your own, 1

**Not ready for the game side.** Only step 1, the look, is here. There are no game-ready picture sheets yet: they follow once the look is approved.

## What exists
- 35 pieces as turning models, with their states, in `docs/art/rigs/a-place-of-your-own-1/lib/`.
- `pieces.json` beside them: for each piece its squares, picture size and pivot, what blocks walking, where a person stands and which way they face, where goods go in and out,
  where a hand touches it, lamp and smoke points, and memory. These numbers can still move before the sheets are made. Empty (`null`) means not set yet.

## Memory, uncompressed, one state at all eight headings
| Piece | Largest picture | Memory |
|---|---|---|
| camper | 182 x 176 | 549 KB |
| small shed | 188 x 170 | 802 KB |
| fish rack | 96 x 83 | 163 KB |
| garden bed | 96 x 67 | 129 KB |
| all 35 pieces, one state each | | about 3.4 MB |

A lot lies at one heading at a time, so the game need hold only the headings in use.

## Things the game side should know
- The game already has a camper: the long one on Ginny's lot (`home.ginny_lot_camper`), with a room inside. This lot's camper is a shorter, 16 ft one, 6 x 2 squares with the drawbar.
  The long one's room does not fit it, so step 2 will draw a new inside.
- `NOW.md` puts new art on hold until the demo is done. This was asked for by the owner directly; it changes nothing in the game.

## Stand-ins in the review sheet
The strip of sea, the shore stones, the lane, the evening colour, the lamp pools and the smoke are drawn by the sheet, not by the game. The place itself is not a real spot on St Peters.
