# Dougie MacNeil

A cannery man with no cannery. Shares the harbour gable with Rene and keeps a careful account of the snoring. Dry, quick, never sorry for himself for longer than a sentence.

## The week

Every day is this day, except where a row says otherwise. "There from" counts the walk.

| Days | Sets off | There from | Until | Place | Doing |
|---|---|---|---|---|---|
| every day | 05:43 | 05:44 | 06:26 | the harbour gable step, east | on the step with his boots half on |
| Monday | 06:26 | 08:56 | 15:39 | the wharf stage, flakes | on the stage at the flakes |
| Tuesday to Sunday | 06:29 | 07:45 | 08:44 | The Big Pot, the big table | his breakfast, across from Rene |
| Tuesday to Sunday | 08:44 | 10:10 | 15:39 | the wharf stage, flakes | on the stage at the flakes |
| every day | 15:39 | 18:10 | 18:28 | the harbour gable step, east | home up the bluff |
| every day | 18:28 | 18:30 | 19:13 | indoors, the harbour gable, east | in for his supper |
| every day | 19:13 | 19:15 | 21:01 | the harbour gable step, east | out on the step till dark |
| every day | 21:01 | 21:02 | 05:43 | indoors, the harbour gable, east | in for the night |

## A new line each day

| Day | From | To | Place | Line | Must be true | The game can tell |
|---|---|---|---|---|---|---|
| Monday | 09:10 | 15:20 | the wharf stage, flakes | "There was a whistle for all this once. Now I just look at Theresa." | none | day and hour |
| Tuesday | 11:10 | 14:30 | the wharf stage, flakes | "You don't dry fish in fog. You stand beside it and keep it company." | fog | day, hour, sky |
| Wednesday | 19:20 | 20:50 | the harbour gable step, east | "My sister wrote. She says it's fine up there, and she says it four times." | none | day and hour |
| Thursday | 09:10 | 15:20 | the wharf stage, flakes | "Boat day. I like to see a thing arrive that isn't a bill." | none | day and hour |
| Friday | 09:10 | 15:20 | the wharf stage, flakes | "Good drying today, and nobody to tell but you." | no fog | day, hour, sky |
| Saturday | 09:10 | 14:00 | the wharf stage, flakes | "I'm on the dishcloth tonight. I put a thousand tins a day past me, I can manage a plate." | supper | no: proposal |
| Sunday | 19:20 | 20:50 | the harbour gable step, east | "I still wake for the whistle, Sundays and all. It's a hard thing to be on time for nothing." | none | day and hour |

## Lines that remember

Said the first time he stops by after the deed, at any hour they can be spoken to. Each is said once. No talk in the game can yet choose
a line by the day, the hour or the weather, or by more than one deed: what that needs is in ../days.md.

| He has | Line | Kept in the save today | Where |
|---|---|---|---|
| sold his first shellfish | "You dug it, you carried it, you sold it. That's a whole cannery, and one person in it." | yes | `st_peters.fact.shellfish_sold` |
| bought the dory | "You bought a boat with a hole in her. I admire that, I think." | yes | owned boats: `boat.dory` |
| painted the dory | "That's a good coat of paint. Rene says you missed a bit, so it must be right." | yes | `st_peters.dory_mend.paint` |
| mended the dory | "She's done. I'd have put a label on her." | yes | repaired boats: `boat.dory` |
| kept a fish caught from the dory | "From the hook to the pan and no tin in between. I'll get used to it." | yes | `st_peters.fact.fish_from_dory` |
| met Rene | "Rene will have told you about the snoring. I've told you too, so that's one each." | yes | `met_rene` |
| carried Rose's letter to Dougie | "Thank you for the letter. I've read it twice, and it wasn't long." | yes | `st_peters.rose_post.done`, once change 1906 is in |
| has given this person something today | "You've done me one good turn today already. I'll need a night to think of one back." | yes | `NpcGiftDays` (today only) |
| bought something at the store | "You've been to the store. You'll be wanting pockets next." | yes | store purchases |
| been out in the blow | "We counted the boats in, and you were the last. Don't make a cannery man count twice." | no | nothing writes it down; needs one new fact |
