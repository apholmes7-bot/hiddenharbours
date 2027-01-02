# Theresa Gillis

Splits and salts on the wharf stage, runs the cream house, minds about boots. Brisk on the surface. When she approves of you she gives you something to carry.

## The week

Every day is this day, except where a row says otherwise. "There from" counts the walk.

| Days | Sets off | There from | Until | Place | Doing |
|---|---|---|---|---|---|
| every day | 06:17 | 06:19 | 07:17 | the cream house step, her side | on the step with the broom |
| Monday | 07:17 | 10:25 | 14:57 | the wharf stage, splitting table | on the stage, splitting and salting |
| Tuesday to Sunday | 07:16 | 08:25 | 09:01 | The Big Pot, the window table | a bowl of chowder on her way down |
| Tuesday to Sunday | 09:01 | 10:45 | 14:57 | the wharf stage, splitting table | on the stage, splitting and salting |
| every day | 14:57 | 18:06 | 19:32 | indoors, the cream house, back | home up the row |
| every day | 19:32 | 19:34 | 21:27 | the cream house step, her side | on the step till dark |
| every day | 21:27 | 21:29 | 06:17 | indoors, the cream house, back | in for the night |

## A new line each day

| Day | From | To | Place | Line | Must be true | The game can tell |
|---|---|---|---|---|---|---|
| Monday | 10:35 | 14:45 | the wharf stage, splitting table | "You've clean boots. That'll be the last time I see that." | none | day and hour |
| Tuesday | 11:10 | 14:45 | the wharf stage, splitting table | "Salt doesn't care about fog. Nor do I, so pass me that barrel lid." | fog | day, hour, sky |
| Wednesday | 19:45 | 20:15 | the cream house step, her side | "Angus says the bed's coming on. He says it to his tea, but I heard." | none | day and hour |
| Thursday | 10:35 | 14:45 | the wharf stage, splitting table | "New salt off the boat. It's the only parcel I ever get, and I'm always pleased." | none | day and hour |
| Friday | 06:25 | 07:10 | the cream house step, her side | "I can smell bread from three houses. That's how still she is." | wind easy | day, hour, wind |
| Saturday | 10:35 | 14:00 | the wharf stage, splitting table | "I've the big fish cakes to make for tonight. Eat nothing till then, and I'll know." | supper | no: proposal |
| Sunday | 19:45 | 21:15 | the cream house step, her side | "The haddie's done, and Angus never said a word. He had two helpings of it." | none | day and hour |

## Lines that remember

Said the first time he stops by after the deed, at any hour they can be spoken to. Each is said once. No talk in the game can yet choose
a line by the day, the hour or the weather, or by more than one deed: what that needs is in ../days.md.

| He has | Line | Kept in the save today | Where |
|---|---|---|---|
| sold his first shellfish | "You carried that first pail up yourself, and you wiped your feet at the store. I asked." | yes | `st_peters.fact.shellfish_sold` |
| bought the dory | "She'll want scrubbing before she wants paint. I'll lend you the brush, and I'll want it back." | yes | owned boats: `boat.dory` |
| painted the dory | "You kept the paint on the boat and off yourself. That's better than Angus does." | yes | `st_peters.dory_mend.paint` |
| mended the dory | "She's clean, she's tight, and she's yours. Now look after her." | yes | repaired boats: `boat.dory` |
| kept a fish caught from the dory | "Bring me a haddock from that dory some day. I'll show you what smoke's for." | yes | `st_peters.fact.fish_from_dory` |
| met Angus | "You've met Angus. He'll have told you about the mud and left out who washes it." | yes | `met_angus` |
| is muddy | "Stop there. Boots." | yes | `PlayerCleanliness` |
| has given this person something today | "I've had one kindness off you today and it's in the salt. I'll not be spoiled." | yes | `NpcGiftDays` (today only) |
| signed for the shellfish licence | "You did your paper before you did your digging. Somebody raised you." | yes | owned licences: `license.clam` |
| been out in the blow | "I had words ready for you. Then you came in, and I couldn't find them." | no | nothing writes it down; needs one new fact |
