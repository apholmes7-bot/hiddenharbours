# Pot boat stations

Simple stations on a working deck. Each is one place for one person, and either the player or one of the crew can stand there. The art is
`docs/art/rigs/pot-boat-stations-1/`; the list for the game side is `docs/art/pot-boat-stations-1-intake.md`. This page says what each station is for and how
the work passes from one to the next. It changes no rule, price, share or save.

Serves P3 (a living, working coast) and P4 (earn it, then hand it over): the player learns a job with their own hands, then someone else can stand there.

## The day's work, hand to hand

1. **Rail.** The hauler takes the line. The hand there guides the warp off the plates and coils it. The pot comes over the rail onto its table.
2. **Rail.** A hand into the pot, one animal out at a time.
3. **Sorting table.** The measure goes along the back shell, from the eye to the shell's end. Too small, or a hen with eggs: back over the rail, low and gently.
4. **Banding table.** A keeper goes down on the table. A band on one claw, a band on the other.
5. **Live crate.** Down among the others, never dropped.
6. **Bait table.** Herring out of the tub into a bag. The bag goes into the empty pot.
7. **Stack**, or back over the side. The pot is set again, or carried to the pile.
8. **Wheel.** On to the next float.

This is the order of [the handling reference](lobster-handling-reference.md): look at one animal, let protected catch go, band every claw of a keeper, then
put it away. An animal is always in a hand, on a table or in a crate. It never lies about the deck because a picture needed it to.

## The seven stations

A station is empty, being worked, or full. **Empty** also means that anyone may take it. **Being worked** is what one sees while someone stands there.
For the tables, the crate and the stack it also means part full, and they stay so when the worker steps away; only the rail needs somebody there.
**Full** means enough: at the bait table the bags are ready, at the others something has to be cleared before more can come. At the wheel it means tied: a
loop of rope (a becket) over one spoke holds it for a moment, and nobody is there.

| Station | Width x depth, m | Work height, m | Empty | Being worked | Full |
|---|---|---|---|---|---|
| Bait table and tub | 1.10 x 0.50 | 0.84 | clean board, empty bags at hand, empty tub | tub going down, herring on the board | tub brim full, four filled bags |
| Rail and pot hauler | 1.10 x 0.56 | 0.72 | bare table, warp coiled | warp in the block, the pot under water or on its way up | a pot on the table |
| Sorting table and measure | 0.80 x 0.46 | 0.80 | clean, measure on its hook | measure in use, two animals | five animals waiting |
| Banding table | 0.70 x 0.43 | 0.84 | bands in their tray | one claw banded | four banded, waiting for the crate |
| Live crates | 0.72 x 0.56 | 0.80 | an open crate on a shut one | part full | full to the brim |
| Stack of pots | 1.20 x 0.69 | 0.44 a pot | two stops on the deck | two pots | four pots |
| Wheel | the boat's own | 0.79 | free | someone steering, seated | tied, nobody there |

The rail and the wheel are what the boat has already: only the line, the pot and the loop of rope are drawn for them. The live crate is the open crate that was
drawn for the landing; in the game a crate is still always shut. A boat with a live well can use the well's lid as this station.

**Not everything is out at once.** She leaves the wharf with her pots aboard, and only the rail and the bait table are ready. When the piles have gone over the side and
four pots are left, the sorting table, the banding table and the crate come out.

**One can always see the work.** While someone works on deck and her bow is towards us, her wheelhouse is drawn open, as it is when one goes inside.

## Who stands where

The jobs belong to roles that exist: see [crew roles](crew-roles-and-trip-limits.md). Nothing here adds a role.

| Station | Skipper | Mate | Deckhand | Sternman |
|---|---|---|---|---|
| Wheel | yes | yes | | |
| Rail | yes, with two aboard | yes | yes | yes |
| Sorting table | | | yes | yes, with two aboard |
| Banding table | | | yes | yes |
| Live crates | | | yes | yes |
| Bait table | | | yes | yes |
| Stack | | yes | yes | yes |

Stacking counts as hauling pots, and putting away as banding or sorting. Two things differ from the written roles, and only on a boat with two aboard: the
skipper has no pot hauling there, and the sternman no sorting, yet with two aboard one of each has to do it. That is for the game's data to say, not for this page.

- **One person aboard** walks round: rail, sorting table, banding table and crate lie within three steps of each other, and the bait table is two more.
- **Two aboard**, which is what the 8.6 m boats have room for: one at the wheel and the rail, one at the tables. They never need the same spot.
- **Three or more**: rail, sorting and banding tables, bait. The places of two different stations are never less than 0.79 m apart. One
  thing needs a turn: the third and the fourth pot of a pile are lifted a step behind the stack's place, and that is 0.4 m from the bait table's. Nobody can
  work bait while such a pot goes up.

## Where the stations stand is the boat's own business

A station's drawing knows nothing about a boat. Each boat has one short list, `data/boats/<hull>.json`: station, place, facing. When a boat is redrawn, or an
owner wants the bait table to port, the list changes and the art does not. Another hull is another list. The checks then say whether the stations fit inside the
coaming, whether the worker stands on deck that can be walked, and whether the door still opens.

One list is written so far, for the inshore hardtop from the Strait, the St Peters boat, as she is redrawn (she comes into the game with pull request 2018):
rail and sorting table to starboard, by the hauler; banding table, crates and stack to port; bait table on the stern, its worker facing aft. The door keeps
its swing and the steps to the washboard stay free. The sorting table does stand in the strip that is kept clear in front of the door today, and right beside
the hauler. The pile of pots lies lengthwise here, while the game stacks them across today. The rail, the wheel and the clips for hauling, landing and picking
are measured on this one boat; another hull has its own rail points.

## Lobsters and crabs

True size, always: 32 pixels are a metre for them as for everyone else.

| Shell, mm | Lobster, tail to claws | On the screen |
|---|---|---|
| 62 | 0.22 m | 7 pixels |
| 83, the least the game lets one keep | 0.31 m | 10 pixels |
| 105 | 0.42 m | 13 pixels |
| 140 | 0.70 m | 22 pixels |

A rock crab of 130 mm is 0.16 m, 5 pixels. The player is 50 pixels tall. So the small ones are small. What they are and how large is told by three things that
do not depend on the drawing being larger than life: a grown lobster's claws grow far faster than its shell, a keeper wears red bands, and a hand, a table or
a measure is always beside it. While the measure is on a shell, a small close view shows animal and measure large. On the deck nothing is ever drawn larger
than it is.

## Movements

Each job is one clip on the present character rig, for any grown body, up to the third pot of a pile; the fourth needs a shoulder of 1.3 m. Children are too short to land a pot, to pick it or to
stack a third. Each clip begins and ends at rest, so any may follow any with a walk between. Two exceptions: the stacking clips begin with the pot in the arms,
and the hauling clip is a loop, which the game blends into and out of. A thing leaves one hand on the frame the next place takes it, and it is never drawn twice.
Frames, events and stands: `data/clips.json`.
