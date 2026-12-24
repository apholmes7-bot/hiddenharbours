# A plan for the game: people from parts

No game file, no scene and no saved field is changed by this folder. The names and numbers are in `data/`, written by the tools, so they can be read by whoever builds the game side.

## Decided on 2026-12-24

| Question | The director's answer |
|---|---|
| What goes into the game first | the twelve starters, as finished bodies. Decision 0051 has the line that allows it (its section 11) |
| The free creator | a trial on one starter first, on a test body. Nothing more is built before that is judged |
| Old saves | keep their body. The new creator is offered to them, and nobody's person changes by itself |
| The olive and the ebony skin | the warmer version of both. It is in rig 13 itself (pull request 1990), so the villagers get it too, and this kit reads it from there |

What is saved for the free creator, below, is still a proposal.

## Ready for the game side

| File | Holds |
|---|---|
| `data/parts.json` | every piece: id, the field and key that choose it, name, how it reads at game size, its colour fields, what it hides |
| `data/look.json` | the 43 fields of a look: name, page, what each may hold with its names, and what it holds when nothing is said. Each body has five builds of its own |
| `data/colours.json` | every colour a field may hold: its name and its tones, dark to light |
| `data/starters.json` | the twelve people to begin from |
| `data/old-looks.json` | what each saved look of today becomes |
| `data/pieces.json` | surfaces, corners, layers and bytes of each piece, over many bodies. The ten heads and the second hair colours are not in it |
| `data/worn.json` | how a piece's shape changes with what is worn over or under it |
| `data/moves.json` | how well one set of movements fits every body |
| `data/ids.json` | every id ever given, in order. New ones go at the end |

**The short of it:** the twelve starters can go into the game as finished bodies, like the bodies of today. The free creator can not be made by baking each piece once:
pieces change shape under each other. For that the advice is to build the person inside the game, once, when the look changes.

**Words used here.** A *surface* is one flat piece of a figure (the game calls it a face), and a *corner* is one of its points. To *bake* is to work a shape out beforehand and store it. A *layer* is an amount of change that is added
to a stored shape. A *joint* is where two bones meet. *Middle* means that half are under it and half are over it. One MB is a million bytes.

## What stands in the way today

The game's character builder knows ten finished bodies and recolours them. A change of head, cut, beard, hat, garment or build is refused, because each body is one baked figure.
Decision 0051 weighed three ways and chose that one (section 11, on the starters, came later). It turned down baked pieces, because the same coat has its corners in another place on every body, and a hat moves the hair under it.
It ends by saying that it is looked at again when the shape has to vary, and names the two ways then: a port of the rig's building step into the game, or a bake for each body. The measurement below is what there is to decide with.

## What was measured

### Baked pieces

**On many bodies.** A piece has its corners in another place on every body, but they move together. So a piece can be baked as a middle shape and a few *layers*, each added in the right amount for a body
(this is what blend shapes do). One pixel is 31 mm; layers are added until the worst corner is within 4 mm.

| | Pieces | Surfaces, middle and most | The same surfaces on every body | Layers, middle and most | Size, one shape each | Size, up to three shapes |
|---|---|---|---|---|---|---|
| Hair front, sides, back | 66 | 31, 147 | all | 6, 11 | 0.47 MB | 0.47 MB |
| Things in the hair | 8 | 26, 30 | all | 5, 6 | 0.02 MB | 0.02 MB |
| Hats | 18 | 55, 106 | 15 of 18 | 6, 10 | 0.19 MB | 0.25 MB |
| Tops | 24 | 168, 291 | 13 of 24 | 14, 20 | 1.67 MB | 2.65 MB |
| Over a top | 20 | 244, 302 | 1 of 20 | 15, 21 | 1.51 MB | 3.74 MB |
| Below | 18 | 116, 170 | 17 of 18 | 8, 19 | 0.64 MB | 0.67 MB |
| Shoes | 15 | 66, 70 | 11 of 15 | 4, 4 | 0.13 MB | 0.19 MB |
| Neck and hands | 13 | 20, 46 | 8 of 13 | 4, 11 | 0.05 MB | 0.10 MB |
| Beards | 11 | 29, 112 | 3 of 11 | 10, 20 | 0.09 MB | 0.23 MB |
| Eyes, brows, nose, mouth, glasses, details | 51 | 30, 142 | 20 of 51 | 6, 24 | 0.46 MB | 0.89 MB |

Together **244 pieces: 5.2 MB with one shape of each, 9.2 MB with up to three, 12.2 MB with every shape** (two bytes a number, not squeezed). For comparison: a finished body of today is about 3.7 MB in the project, but most of that is movements. Its shape alone is about half a megabyte, written as text.

82 pieces do not have the same surfaces on every body: 20 of them have two shapes, 34 three or four, 26 five to sixteen, and the full and the long beard 44. `changes_with` in `data/pieces.json` names the choices that change a piece;
for nine it is empty, because only one choice was changed at a time. In 17 pieces the layers did not come within 4 mm, because too few of the 48 bodies share a shape: seven are off by less than a third of a pixel, ten by half a pixel to two
(five brows, three beards, the neck cloth, the square glasses). Six more could not be fitted at all for the same reason: the checked shirt, alone and open, the two big beards, and the *Joined* and *Worried* brows. So the sizes here are the least it would take.

**Under each other.** The table above is each piece worn alone. But a cut is pressed flat under a hat, a shirt ends where the coat begins, and a boot goes into a trouser leg.
On *one* body the hair, the clothes and the shoes have 1 803 shapes instead of 159, and 4.1 MB instead of 0.5 MB, without any layer.

| 300 random people put together from pieces, against the same people drawn whole | Pixels that differ, middle | Nine in ten under | Within 10 pixels |
|---|---|---|---|
| Every piece baked once, alone | 54 | 122 | 37 of 300 |
| Every piece baked in each hat, coat and bib it is worn with | 8 | 30 | 171 of 300 |
| ... only the clothes that way, the hair as it should be | 0 | 20 | 211 of 300 |
| ... only the hair that way, the clothes as they should be | 2 | 16 | 255 of 300 |

A person is about 500 pixels. The first row is not usable: shirts show through coats and curls through caps. The second is near, but it is eight times the data for one body, and with layers for every body about 40 MB, an estimate.

### Building the person in the game

The rig's own building step, in this kit's scripts, takes **38 ms for one person** (the middle of 100), and 104 ms at most. It is needed when a choice changes and once when a save is loaded, not in every frame.
Working out all 223 movements for that person takes 0.2 to 0.3 seconds more. Nothing is baked, no layers are needed, and every piece fits under every other because it is drawn that way. The price is what decision 0051 says it is:
the building step has to be written a second time in the game's language, and kept in step when the rig changes. A check can hold the two together, surface by surface, as one does for the colours today.

### The movements

Every body has its own bone lengths, so its movements are a little different. All 223 were tried on 12 bodies, each fourth frame, with one shared set and layers found on 40 others:

| Layers | 99 joints in 100 within | The worst | Movements with a joint more than a pixel off | Size, all 223 |
|---|---|---|---|---|
| 6 | 15 mm | 175 mm | 24 | 7.9 MB |
| 10 | 11 mm | 127 mm | 15 | 12.4 MB |
| 16 | 9 mm | 75 mm | 11 | 19.2 MB |

So one shared set does for more than 200 movements. In the other fifteen (with 10 layers) it is always the arm: the hand in seven of them, only the elbow in eight. They are the three hungry ones, the waltz, three at the bar with a glass,
stepping ashore, clapping, yawning, tipping a cap, three with a line, and looking out to sea. `data/moves.json` names them and says which joint. In those the arm has to be set again for the person, or worked out for the person like the body.

### What a person costs

**A dressed figure** has 743 surfaces (the middle of 400 random people); nine in ten have fewer than 870; the most was 1013. The heaviest found in 20 000 draws has about 1100, and a check holds the rule under 1160.
The village's own people have about 620, and at most 773. Curls alone can go over 900; so can locs, plaits or puffs with a thick coat. A dressed person from parts is one mesh once it is put together, so it is a little more to draw, but not more separate drawings.

## In what order

1. **The twelve starters as finished bodies.** They are one figure each, like every body today, so players get twelve new people without a new way of building them. Rig 13 is in the game since 2026-12-23 (pull request 1938). Three things come first:
   - This kit is drawn over rig 13 **with the rounder hats and the two warmer skins** (pull request 1990). The people in the game were baked before those, so they have to be baked again with them first.
   - The baking tool has to load this folder too and accept the starters' names. Today it refuses a name that is not on the rig's own list. This has not been tried.
   - A choice of which colours of a starter can be changed. A starter has a colour for each of its pieces, up to thirteen, and today's saved look has seven. The advice: skin, hair and eyes at first, which it has already, and the clothes as they are drawn. A starter then needs no new saved field, but more than a row in the creator's tables. The builder refuses a body with a material it has no paint rule for, and every starter has some (`eye`, `eye1` and `legs` at least).
     Each new material needs a rule: the eyes by skin and eye colour together, the other mixes of skin and hair, and "as baked" for clothes and shoes, which the call that draws the player (`TryBuild`) cannot do yet. Leave the eye row out on `ebony`, where it changes nothing.

   Each is about 4 MB with the movements a player's body has now (the ten in the game are 3.0 to 3.9 MB), and about 8 MB with all 223, an estimate. They could stand in the creator beside the eight bodies there are now.
2. **A trial of the building step in the game**, for one starter: build it there, and compare it with the baked one, surface by surface and on the screen. It can be tried on a test body. It answers the only question that matters: is the second copy of the building step worth its upkeep?
3. **The whole creator**, on whichever way the trial has proved. As soon as a player can choose and keep a single hat or cut, decision 0051 and the saved look change, so this needs the architect's word.

**An earlier, smaller plan.** `docs/art/character-rig-13-intake.md` proposes to bake a few haircuts and eye shapes as small patches on two bodies. The numbers above speak against going on from there: a haircut baked for one body
does not fit another, and it changes under every hat. If the director agrees with the order above, this plan takes that one's place, and what is proposed below takes the save number that is kept for it (34).

## What is saved: a proposal

Today's saved look (`CharacterRecipe`) stays as it is and is still read. Beside it goes one new block, `PlayerLook`:

| Field | Holds |
|---|---|
| `SchemaVersion` | 1 |
| `StarterId` | the starter the player began from, or empty. Only for the "start again" button |
| `Values` | pairs of field and key, for the 43 fields of `data/look.json`, all of them text |

- Only what differs from the resting value has to be written. A field that is missing, and a key that is in neither `data/look.json` nor `data/parts.json`, take the resting value (`else` in `data/look.json`). The kit's own drawing scripts do not read a save: they refuse a key they do not know, to catch typing mistakes.
- `details` is the one field that holds several keys, joined with a comma.
- `height`, `weight` and the steppers are saved as the key that was chosen, not as a measure.
- Nothing worked out is saved: no mesh, no layer amounts, no tones, only the names of the choices.
- An id or a key is never given a new meaning. A piece that is taken off the lists stays in the tables, as six garments of today do.

The groups: 6 fields for the body, 16 for the face, 8 for the hair, 13 for the clothes.

### What an old saved look becomes

`data/old-looks.json` holds the look for each of the eight bodies a player can choose. The colours a save holds are then put in the fields named under `recolour`.
Drawn side by side, the eight can be known for the same people, but they are not the same drawing: from two pixels in a hundred (the hand) to one in two (the skipper, whose coat is now a piece with its own cut) is different.
Because of that: **leave an old save on its old body, and offer the change** ("Make changes" opens the creator with the look already made over). Nobody's person changes by itself. The director agreed to this on 2026-12-24.

## The screen

Nine pictures are in `renders/screen/`. They are drawn with the notebook and speech-bubble kits the game already has.

A short review of today's screen:

| Keep | Change |
|---|---|
| The person alone and large on a blank ground, which can be turned and set walking | The arrow keys turn the person while A and D change the row. Let both change the row, and turn with Q and E (the right stick on a gamepad) |
| The notebook look | BODY picks a finished person. The word promises a choice of build. With parts, a starter is where you begin and the body is a page of its own |
| Undo, and a randomise that says what it does | The outfit row says *Wear*, but the person on the screen does not change. Until it does, leave the row out or say that it is for later |
| Exactly two traits, on a page of their own | Colours are rows of their own beside the person. With parts, put a colour beside its piece |
| A name that may be left empty | Body, Colours and Outfit are three tabs of one and the same page of up to nine rows. With parts each page is its own: start, body, face, hair, clothes, name and traits, ready |

What the pictures propose: one list at a time, never more than eight rows, with the person always in view; a piece is shown as a small picture on the person's own head or body; colours open beside the row;
the face page brings the head closer; each page has its own randomise and the start page has one for everything. On a phone the person is above and the list below.

## What to test first in the game

1. A starter built in the game beside the same one baked: at the neck, the waist, the wrists and the ankles, in the walk, the haul and the row.
2. Hats on heavy hair, seen from behind.
3. The time it takes to build a person when a choice changes, on a slow computer. It has to feel at once.
4. The dark skins under the night and fog colours, with the darkest cloth.
