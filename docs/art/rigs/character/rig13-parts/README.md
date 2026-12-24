# People from parts

A person made of pieces that can be put together freely, on rig 13's own skeleton: a head, a face, hair in three parts, a hat, a top, something over it,
something below, and shoes. It is meant for a creator in which a player can make a person who looks like their own idea.

This folder stands beside rig 13 and changes nothing in it. The rig's script is read as it is, and small openings are put in it in memory (`Art/characterParts.widen.js`);
with no person from parts asked for, the rig draws exactly what it drew before, and a check says so. The openings only fit the rig **with the rounder hats** (pull request 1990). **The game reads nothing here yet.**

> Status: drawn and measured with this kit's own tools only. Nothing here has been seen in the game.

| Look at | For |
|---|---|
| `renders/gate/six-people` | six people made only from parts, front, side and back, beside today's bodies, at 1x and 4x |
| `renders/gate/hats-*` | every hat on the rig's 18 whole cuts and on 8 new heads of hair, from the front, turned, from the side and from behind |
| `renders/people/starters` | the twelve people to begin from |
| `renders/people/random48` | 48 people of the randomise rule, seeds 1 to 48 |
| `renders/people/doing` | six people at ten kinds of work and rest |
| `renders/pieces/` | every piece with its name |
| `renders/screen/` | eight pictures of a full-screen creator, and one for a phone |
| `PLAN.md` | what was decided, what was measured for the game, in what order to go, and a proposal for what is saved |

## What there is

| | Pieces |
|---|---|
| Body | 2 bodies with 5 builds each, 3 ages, 5 heights, 5 weights, 5 ways of standing |
| Head and face | 10 heads, 4 head sizes, 9 eyes, 10 brows, 8 noses, 9 mouths, 11 beards, 6 glasses with a frame colour, 9 details (freckles, rosy cheeks, moles, scars, lines, a sunburnt nose), 3 steppers: eye height, eye spacing, mouth height |
| Hair | 26 fronts, 18 sides, 26 backs, 8 second-colour patterns, 8 things to wear in it, 13 colours, 18 hats |
| Clothes | 24 tops, 20 things over a top, 18 things below, 15 shoes and boots, 7 things round the neck, 5 on the hands, 20 cloth colours (23 for the trim) |

Every piece has an id for good (`data/ids.json`). The names in a list are plain: none is the name of anyone in the village.

## How the pieces are put together

- **Hair** is one shell round the skull. The front, the sides and the back each say how thick it is on their stretch, so any three meet without a seam.
- **Hats** sit on the head, not on the hair. What stands up is pressed flat under a hat, what is tied up is tucked in, and what hangs below the brim stays.
  Things worn in the hair come off under a hat. Every hat and every low fringe covers some kinds of eyebrow, and so does the hair over eyes that are set high. `data/parts.json` says for each piece what it hides.
- **Goggles** pushed up lie over the hair or on a hat with a hard crown. On six soft hats (hood, captain's cap, beret, bobble hat, winter cap, wrapped cloth) there is no room for them, and they are not drawn.
- **Clothes** are three layers: the top, something over it, something below. Each keeps its own colour. A thing over a top covers its sleeves and leaves the
  collar and the front that shows. A dress or a boiler suit is a top that is also the thing below. Waders come with their own boots.
- **Colours**: each piece names the colour fields it takes. Two cloth colours that looked the same were made one.

## The randomise rule

It picks a kind of day first (everyday, a warm day, on deck, workshop, rain, winter, best clothes), then clothes that belong to it, with never more than two strong colours. The face, the hair and the body
are drawn from what suits the person's body, age and skin. It never puts a scarf on a sun dress or goggles on a best suit, and it keeps both eyes in sight on every skin: under a hat, over a scarf and in black hair.
The same seed always gives the same person.

## What still reads weak at game size

A head is about eight pixels wide, so some choices are only a hint. `data/parts.json` marks every piece: *yes*, *some* (a hint of it), *close* (only in the creator's close view).

- **Noses and mouths** are a pixel or two. They are worth having in the creator's large view; in the game they are a hint.
- **Eye colour** is one pixel in the foot of each eye. The rest of the eye stays dark, so that it reads on every skin. On black hair and dark skin the brown colours are hard to tell apart.
  On `ebony` no eye colour shows at all, and on `deep` it is barely a hint.
- **A mole by the mouth** is one faint pixel, and on some heads not even that.
- Some **short cuts** are close to each other in black hair, and the shaved sides on dark skin.
- **Some cuts read from one side only**: a *Low knot* is nearly a plain band of hair, a *High bun* is nearly a cap from behind, and *Full and round* hair over shaved sides is a wide cap from behind.
- **The hood** covers one pixel of the eye from the side. **The top hat** is narrow. The *Wrapped cloth* has its knot on one side, so its picture must not be mirrored.
- **Close plaits** step a little when the head is turned half way.
- **On a slender body** the raised arm comes away from the shoulder by a pixel when a catch is held up (5 of 104 pictures). None of the twelve starters has that build.
- **A long front lock** hangs away from the head when swimming.
- **The two long coats** stand out wide on somebody who sits astride.

## Tools

No packages are needed.

| Command | Does |
|---|---|
| `node tools/check.cjs` | every check: about four minutes, three at a time. `node tools/check.cjs 'hats fit'` runs one |
| `node tools/check.cjs --prove` | breaks the kit on purpose, in memory, once for every check, and says whether the check catches it |
| `node tools/look.cjs LOOKS.json OUT.png` | draws the people listed in a file, only the fields that differ from the plain person |
| `node tools/gate.cjs`, `people.cjs`, `pieces.cjs`, `screen.cjs` | draw the pictures again |
| `node tools/table.cjs` | writes `data/parts.json`, `look.json`, `colours.json`, `old-looks.json` and adds new ids to the end of `ids.json` |
| `node tools/measure.cjs`, `measure.worn.cjs`, `measure.moves.cjs` | write `data/pieces.json`, `worn.json` and `moves.json`: faces and sizes, how a piece changes under another, and how well one set of movements fits every body. The first two take about three minutes each |

`node tools/table.cjs` has to be run after a piece is added or renamed; a check fails until it is.
