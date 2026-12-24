# Harbour Mouth: the plan in plain words

Status: a proposal, for a later phase. All names may change. No game code goes with it.

**In one line:** open water you must read, buoys that lead you, one ledge that bites, and a ferry that comes and goes.

It serves P1 (the sea has moods: a ledge that dries, a turn you hear in fog, a bight to wait in), P3 (a ferry on her own day, whether you watch or not) and P2 (ships of 110 m pass a lobster boat).

## Where it lies

1900 x 438 m, its centre at (1330, 279) in the shared world frame. West are Nine Mile Creek and Cumberland, south St Peters and the East Water, north the city. East is the strait to the far shore.

Two proposals go with it:

- **The city's centre goes to (1020, 858).** Then Cumberland's closed road end meets the city's road within 0.2 m.
- **The East Water slides from (1520, -160) to (1520, -200),** level with St Peters. Today its top would lie 40 m inside this region. The scripted opening between those two regions needs a look.

## Coming in by boat

- **From St Peters, in a small boat.** You leave the island's flat 4 m of water at about x -485. The city's light stands straight ahead, and straight ahead is the ledge. A black and red mark stands on its south side; at the lowest tide the rock itself shows. Spars lead you round its west side, past the red cliff and the landing, and into the mouth west of the ships.
- **From sea, in a ship.** Pairs of buoys lead west along y -100, cans to port and nuns to starboard. At x 83 the way turns to 290 degrees, with two range marks in line ahead on Rocky Point. Where the two legs would cross stands a lit bell: you hear the turn before you see it. Then a wide right turn, and the city.
- **The fairway has 8 m of water at the lowest tide.** Its bed is at -10.2 and it is 70 m wide. St Peters and the East Water stay 4 m deep, so no big ship goes there.

## The places

1. **The ferry terminal,** span hinged at (60, 130). She lies east to west with the shore to the east of her.
2. **The east bank road,** from the city's road at (207.4, 219) to the terminal gate, then a gravel lane past four shore houses and hay to the bight.
3. **The small beach,** x 290 to 380: shells, and ships going past.
4. **The bight,** behind a low hook of sand: two moorings, a landing stage, one lamp.
5. **The ledge,** at (-450, -40), 60 x 30 m, top -1.6.
6. **The bell,** at (-359, 61).
7. **The red cliff and the landing,** x -880 to -560: a stony beach with room for one boat, steps up to the links, the range marks above.
8. **Four fishing marks:** a mussel bank, a gravel hump inside the ferry's loop, eelgrass off the beach, a soft mud hole.

## The two ferries

Two sisters of one company. Each morning one leaves each shore, and each sleeps at the far berth. So on day 1 the first ship leaves here and the second comes in that same day; on day 2 it is the other way about. They pass out in the strait, port side to port side, some 700 m past this region's east edge: here you see one go out in the morning and the other come in after 13:41.

You can tell which one it is before you can read a plate: by her funnels and lifeboats, then by her paint, and at night by the row of her windows. Their names are still to choose.

## The ferry's way

She leaves west from her berth, makes one half circle of 115 m radius to the left and goes east along the fairway. She comes home the same way. She never turns round: one end leads the whole trip out, the other the whole trip home.

**Her speed is a proposal: 6 m a real second, one crossing a day for each ship.** Both leave at seven. The one from here is over the east edge at 10:32; her sister comes over it at 13:41 and is berthed at 17:14. The hours are still to be approved and stand in one small table, `day/hours.json`; a later homecoming at 20:02 is one number away. At the coastal packet's 3.2 m a second the crossing would take twice as long. `docs/art/rigs/harbour-mouth-1/day/README.md` has the steps, and where she is seen from St Peters and the East Water.

On the straight she keeps 12 m to starboard of the middle, so she and a 108 m ship pass port side to port side.

## Who walks from where to where

Walkers never cross a lane of cars at the shore end: bus, waiting room, foot way and ramp all lie on the north side. Cars come off by a way south of the waiting lanes. The longest lorry with its trailer drives in, aboard, off, out and round the drop-off loop without touching anything.

## The seams

South: -4.00, flat. West: Cumberland's and the creek's own beds. In the south-west corner they disagree (-6 and -4): the south wins, and the west edge eases over its last 10 m. North: nobody had set heights there, so this region's row is the first and `seams.json` gives it to the city.
