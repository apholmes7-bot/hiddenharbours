# Notebook 2: what the game needs to take it in

The art is in `docs/art/rigs/notebook-2/`. Nothing in the game has been changed, and **nothing here has been run in the game**: it was drawn
and checked in Node. Places are in `layouts.json`, words in `data/`. Words, notes, new tab names and the made-up records are **proposals**.

## What each page can show today

| Page | Saved or known already | Not there yet |
|---|---|---|
| Animal, caught | `CaughtSpeciesDto`: id, name, count, weight of the best one. Length comes out of the weight (`CatchSize.LengthMeters`) | **Day, hour and place of the best one.** Until the save has them, leave out those two lines (`review/9-with-what-is-saved-today-1x.png`) |
| Animal, seen | `PhotoRecordDto`: subjects, game time, place. Count the pictures, take the earliest | Nothing. The fox, the hare and the five birds have a subject and a page, and theirs waits for a good picture (`WaitsForAGoodPicture`) |
| Index | The same two lists | The order first caught is not saved; use the order of `data/animals.json` |
| Tide | All of it, worked out from the time: `TideModel.Height`, `TideAlmanac.FindTurns`. The flats are bare under the soft-shell clam's highest tide (0 m) | Nothing |
| Album | Picture 48 x 34, day, place, subjects; up to 60 pictures | **Who asked for it.** The record has no such field. Without one, draw no ribbon and no third line |
| How-to | Nothing needed, five fixed pages | A rule for when each page appears. Lean: when the thing is first in the hands |
| Island map | | An empty spread is kept, tab MAP. The map is separate work |

There is no page for animals put back, though `ReleasedCount` is saved. Whales, porpoise, seals, the fox, the hare and the birds are in SEEN and nowhere else; the words are
"Seen, never caught", the length is that of a grown animal, and no weight is shown.

**Two lengths.** The game has one number for every fish (0.477 m for one kilogram). `data/animals.json` has one per animal: the fish from the
finfish notes, the shells and crabs **proposals** (quahog 17 and green crab 19 are the least sure). Use one or the other in the whole game, or the
notebook and the fish in the hand will disagree.

## What the game side must do

1. **Tabs.** Ten do not fit as separate chips: the smallest book is 92 px high and `MaxTabs` is 8, with extra ones dropped. Families are TO DO (TASKS, DONE),
   WATER (TIDE, MAP), FOUND (CATCH, SEEN, PHOTO), MINE (HOW, KIT, NOTES). Three ways to show them are in `layouts.json`: `fold` (our lean), `top`, `both`.
   `fold` never shows more than six chips. Today's GEAR page has no tab of its own here: put its pages under HOW. Today's MINE tab becomes NOTES.
   The open change 1906 was read for new tabs and none was found in it; look once more when it goes in.
2. **Picture pages.** The field guide needs the plates as sprites, point filter and import settings as the other notebook pieces, no shrinking. Pictures are chosen by
   the rule in `layouts.json`. A plate that is replaced under the same name needs no change here.
3. **Book sizes.** Shown here: 17 x 12 at 1280 x 720 (4 times) and 1920 x 1080 (6 times), 26 x 13 on a phone of 844 x 390 (twice). Any size from 16 x 6 to 40 x 22 works;
   `plan(page, C, L)` in `notebook2.js` gives the places for the ones not in the file. A book of 31 letters and 20 lines or more puts one animal on each leaf.
4. **Fingers.** On the phone every tab, index line, print and page corner is at least 22 book px each way, which is 44 on the glass. The corner to touch is larger
   than the drawn arrow.
5. **Page number and arrow** stand in one place in the present kit and overlap at two digits. Here the number stands beside the arrow.
6. **The tide** is drawn from `TideModel`, once when the page opens and again when the minute changes the place of the red line, not every frame. In our pictures
   hour 0 is the start of day 1; check that against the game clock.
7. **An animal not met.** Two answers in `review/8-not-met-1x.png`. Lean: left out altogether. Then the index tells nobody how many there are.

## Seen in the pictures

`review/game-*.png` lay the book over a scene drawn from the game's own art, not over a capture of the running game. The photographs are the samples made for
the sea mammals; two of the seals and the porpoise are very small in them.
