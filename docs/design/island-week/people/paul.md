# Paul Landry

Mends roofs, his own last. Newest family on the island and still pleased about it. Talks with nails in his mouth, so he keeps it short.

## The week

Every day is this day, except where a row says otherwise. "There from" counts the walk.

| Days | Sets off | There from | Until | Place | Doing |
|---|---|---|---|---|---|
| every day | 06:24 | 06:26 | 08:01 | the white gable step, his side | on his step, choosing a hammer |
| Monday | 08:01 | 08:58 | 11:55 | the harbour gable step, west | up at the harbour gable, mending the roof |
| Tuesday to Sunday | 06:36 | 07:22 | 08:32 | The Big Pot, the door table | the first breakfast of the day |
| Tuesday to Sunday | 08:32 | 10:00 | 11:55 | the harbour gable step, west | up at the harbour gable, mending the roof |
| every day | 11:55 | 12:52 | 13:31 | indoors, the white gable | home for dinner |
| every day | 13:31 | 13:33 | 18:01 | the white gable step, his side | on his own roof at last |
| every day | 18:01 | 18:03 | 19:25 | indoors, the white gable | in for supper |
| every day | 19:25 | 19:27 | 21:36 | the white gable step, his side | on the step till dark |
| every day | 21:36 | 21:38 | 06:24 | indoors, the white gable | in for the night |

## A new line each day

| Day | From | To | Place | Line | Must be true | The game can tell |
|---|---|---|---|---|---|---|
| Monday | 10:10 | 11:45 | the harbour gable step, west | "Don't come under the ladder. It's not luck, it's Raymond passing up the hammer." | none | day and hour |
| Tuesday | 13:45 | 14:45 | the white gable step, his side | "I'm shingling by feel. It'll be a surprise for everybody when this lifts." | fog | day, hour, sky |
| Wednesday | 09:10 | 11:45 | the harbour gable step, west | "Rene wants the leak over Dougie's bed left alone. I've not told Dougie." | none | day and hour |
| Thursday | 13:45 | 17:50 | the white gable step, his side | "New nails off the boat. I've been like a boy at Christmas since noon." | none | day and hour |
| Friday | 13:45 | 17:50 | the white gable step, his side | "Best roof day of the week, so it's my own roof gets it. Don't tell the harbour gable." | no fog | day, hour, sky |
| Saturday | 13:45 | 16:00 | the white gable step, his side | "I said I'd look at the hall step before tonight. I've looked at it, and it needs a man." | supper | no: proposal |
| Sunday | 19:35 | 21:20 | the white gable step, his side | "I sat on my own step all evening and mended nothing. It took some doing." | none | day and hour |
| Sunday | 09:10 | 11:45 | the harbour gable step, west | "Eleven shingles down at this house and none at mine. I'll be smug till dinner." | blew last night | only with the meant wind |

## Lines that remember

Said the first time he stops by after the deed, at any hour they can be spoken to. Each is said once. No talk in the game can yet choose
a line by the day, the hour or the weather, or by more than one deed: what that needs is in ../days.md.

| He has | Line | Kept in the save today | Where |
|---|---|---|---|
| bought the dory | "I had a look at your planking. She's better than my kitchen." | yes | owned boats: `boat.dory` |
| been told what the dory needs | "If it's nails you're after, copper's the thing. Mine would weep down her side in a week." | yes | `st_peters.dory_supplies.named` |
| hung the new plank | "That patch is tight. If you ever tire of water, I've a roof." | yes | `st_peters.dory_mend.patch_plank` |
| mended the dory | "You put her right by hand. I'll shake it, when I've put this hammer down." | yes | repaired boats: `boat.dory` |
| sold his first shellfish | "You're selling clams. Good, then you'll be able to pay me when your roof goes." | yes | `st_peters.fact.shellfish_sold` |
| kept a fish caught from the dory | "A fish from your own dory. Monique will ask how big, so have it ready." | yes | `st_peters.fact.fish_from_dory` |
| met Monique | "You've met Monique. Then you've been told where to put your feet." | yes | `met_monique` |
| met Lucie | "Lucie says she told you she's in charge. We've all been told." | yes | `met_lucie` |
| has given this person something today | "That's one supper you've saved me today. I'll owe you a shingle." | yes | `NpcGiftDays` (today only) |
| been out in the blow | "I was up here holding the roof down and you were out there. We're a pair." | no | nothing writes it down; needs one new fact |
