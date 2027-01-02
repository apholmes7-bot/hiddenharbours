# The shop maker: the art

The player takes an empty shop, in any region, and lays it out. This page is about the drawing side only.
Pictures: `docs/art/rigs/shop-maker-1/review/`. It serves P2 (Dory to Dynasty) and P3 (Living Working Coast).

| Step | What | State |
|---|---|---|
| 1 | The empty shop: fronts and bare rooms for every region, three sizes, to let and swept | drawn |
| 2 | Fittings as pieces on squares: eight headings, four fillings, three finishes | drawn |
| 3 | The editor, which the player uses in the game to change a layout: piece data, placing rules with sample rooms, marks, and its screens as drawings | made; the tool itself is game code |
| 4 | Signs of good and bad business, and two scenes: the day you get the key, and a month later | drawn, with the people and dishes of The Big Pot |

## The regions

Each region is one row of data: its walls, roof, colours and the size most at home there. Island shops are small and wooden,
Nine Mile Creek has brick behind a board front, Cumberland is painted bright, Finnigan's Landing is tall and brick, New Scotland dark and steep.
Every region can have all three sizes, and the player can change the colours, the awning and the name.

## What a shop sells

Only things a player uses: food, kitchen, fishing, hardware, home, clothes, second-hand. No books, flowers, medicine or wine for now.
Each group has a full, a half empty and an empty shelf, and a sample shop. The list is in the kit's README.
The player can stand behind the counter, pack beside the till, and walk from every shelf to the till with full hands.

## Settled by the director

- The seven groups of goods, and nothing else yet. What was drawn before and is not on the list is kept aside (2027-01-02).
- The editor is what the player uses in the game to change layouts (2027-01-01).
- The art is made now, for all regions; shops the player fits out come into the game after the demo (2027-01-01).
- This side makes everything the editor shows and knows. The code is joined on the game's side (2027-01-01).

## How a shop tells how it goes

No signs float over heads. Too few squares before the till: the queue stands outside. Chairs in the way: guests wait and shift from foot to foot.
A table nobody can reach: guests sit and wait, then lose patience. Shelves run empty by stock, dishes stay until staff can reach them, the till fills.
`data/rules.json` names the movement for each.

## Outside this folder, not changed here

`NOW.md` still pauses new art until the demo is done; it may want a line about this work.
