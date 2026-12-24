# Junior Poirier

Digs for a living, talks engines for pleasure, plays guitar at night. The only one whose day changes: on Wednesday he takes the quad over the sand for fuel. Fast, generous, never quite as hard as he sounds.

## The week

Every day is this day, except where a row says otherwise. "There from" counts the walk.

| Days | Sets off | There from | Until | Place | Doing |
|---|---|---|---|---|---|
| every day but Wednesday | 06:01 | 06:05 | 06:26 | the sage cottage step | on his step, looking for the other boot |
| every day but Wednesday | 06:26 | 07:38 | 12:01 | the flats, digging | on the flats, digging |
| every day but Wednesday | 12:01 | 12:54 | 14:34 | the store porch, middle | at the store for his dinner |
| every day but Wednesday | 14:34 | 15:28 | 18:27 | the flats, digging | on the flats, digging |
| every day but Wednesday | 18:27 | 19:14 | 20:03 | the green, far side | down on the green |
| every day but Wednesday | 20:03 | 20:21 | 21:31 | the tavern bar, middle | at the bar, telling Hubert |
| every day but Wednesday | 21:31 | 21:35 | 22:59 | the tavern stage | on the stage with the guitar |
| every day but Wednesday | 22:59 | 23:45 | 06:01 | indoors, the sage cottage | home |
| Wednesday | 06:01 | 06:05 | 06:26 | the sage cottage step | on his step |
| Wednesday | 06:26 | 07:36 | 08:31 | the head of the flats | at the head of the flats with the quad |
| Wednesday | 08:31 | 08:31 | 10:34 | Nine Mile Creek | over the sand to Nine Mile Creek |
| Wednesday | 10:34 | 10:34 | 10:57 | Nine Mile Creek | at the fuel stop there |
| Wednesday | 10:57 | 10:57 | 11:36 | Nine Mile Creek | back to the landing |
| Wednesday | 11:36 | 11:36 | 13:35 | the head of the flats | back over the sand |
| Wednesday | 13:35 | 14:27 | 14:29 | the store porch, middle | at the store, two minutes |
| Wednesday | 14:29 | 15:22 | 18:24 | the flats, digging | on the flats, digging |
| Wednesday | 18:24 | 19:11 | 19:49 | the green, far side | down on the green |
| Wednesday | 19:49 | 20:07 | 21:29 | the tavern bar, middle | at the bar |
| Wednesday | 21:29 | 21:34 | 22:57 | the tavern stage | on the stage with the guitar |
| Wednesday | 22:57 | 23:44 | 06:01 | indoors, the sage cottage | home |

## A new line each day

| Day | From | To | Place | Line | Must be true | The game can tell |
|---|---|---|---|---|---|---|
| Monday | 07:45 | 09:00 | the flats, digging | "Look at all that sand. Biggest low you'll get this week, so don't stand talking to me." | low; lowest of the week | day, hour, tide |
| Tuesday | 13:00 | 14:20 | the store porch, middle | "She's in over the flats, and I can't see her to swear at. Good time for a sandwich." | covered; fog | day, hour, tide, sky |
| Wednesday | 20:30 | 21:20 | the tavern bar, middle | "Two cans of fuel over the sand and a crick in my neck. Best day of my week." | none | day and hour |
| Thursday | 10:15 | 11:30 | the flats, digging | "Dig where you hear them squirt. You'll not see much else." | fog; low | day, hour, tide, sky |
| Friday | 07:45 | 11:30 | the flats, digging | "No wind, and no fellas with engines. Just the two of us and the clams." | wind easy | day, hour, wind |
| Saturday | 15:35 | 16:15 | the flats, digging | "I put a clean shirt out for tonight. It's on a nail where nothing can happen to it." | supper | no: proposal |
| Sunday | 15:35 | 18:00 | the flats, digging | "I'm not digging today. I'm just out here bent over." | none | day and hour |

## Lines that remember

Said the first time he stops by after the deed, at any hour they can be spoken to. Each is said once. No talk in the game can yet choose
a line by the day, the hour or the weather, or by more than one deed: what that needs is in ../days.md.

| He has | Line | Kept in the save today | Where |
|---|---|---|---|
| sold his first shellfish | "You sold a pail. Now you know what a back is worth." | yes | `st_peters.fact.shellfish_sold` |
| dug on the flats | "You've been in my patch. That's fine, the clams don't know whose they are." | yes | dug holes: `SpentClamHoles` |
| signed for the shellfish licence | "You got the paper for clams. I framed mine, and then I needed the frame." | yes | owned licences: `license.clam` |
| bought the dory | "You bought a rower! Come and see me when you've got your senses back." | yes | owned boats: `boat.dory` |
| mended the dory | "She floats, and no engine in her. I'll say it again: she floats." | yes | repaired boats: `boat.dory` |
| kept a fish caught from the dory | "You rowed out, you caught one, you rowed home. I'm tired just hearing it." | yes | `st_peters.fact.fish_from_dory` |
| met Raymond | "You met my father. He says I got none of his sense, and I've been thanking him since." | yes | `met_raymond` |
| has a rod | "That's a nice rod. Does it dig?" | yes | owned gear: `gear.rod` |
| is muddy | "You're muddier than me, and I do it for money. Respect." | yes | `PlayerCleanliness` |
| been out in the blow | "You were out in that with oars? I take back nothing I said about engines." | no | nothing writes it down; needs one new fact |
