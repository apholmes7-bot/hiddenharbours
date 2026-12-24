# Alban Doucet

Keeps the light, out on the neck. Few words, all of them checked. He never comes to the village in the game, so his news is late and he likes it that way.

## The week

Every day is this day, except where a row says otherwise. "There from" counts the walk.

| Days | Sets off | There from | Until | Place | Doing |
|---|---|---|---|---|---|
| every day | 06:00 | 06:06 | 12:00 | the light tower door | at the tower door, cleaning the glass |
| every day | 12:00 | 12:06 | 14:00 | the light station yard | in the yard, looking at the weather |
| every day | 14:00 | 14:06 | 21:00 | the light tower door | at the tower door: oil, wicks and the log |
| every day | 21:00 | 21:06 | 06:00 | indoors, the light keeper's house | in the house; the light is turning |

## A new line each day

| Day | From | To | Place | Line | Must be true | The game can tell |
|---|---|---|---|---|---|---|
| Monday | 09:00 | 11:45 | the light tower door | "I saw you come ashore. Half past seven, and you looked back twice." | none | day and hour |
| Tuesday | 12:15 | 13:45 | the light station yard | "This is my trade, this. On a clear day I am a man with a clean window." | fog | day, hour, sky |
| Wednesday | 14:15 | 20:45 | the light tower door | "Eleven steps to the first landing, and thirty more. I count them so they stay the same." | none | day and hour |
| Thursday | 10:15 | 11:45 | the light tower door | "It will lift by three. It has the look of a thing with somewhere to be." | fog; lifts by 14:30 | day, hour, sky |
| Friday | 12:15 | 13:45 | the light station yard | "I can see the mainland, and it can see me. We leave it at that." | clear | day, hour, sky |
| Saturday | 14:15 | 18:00 | the light tower door | "They will send me out a plate from the hall. It is always cold, and I am always glad." | supper | no: proposal |
| Saturday | 18:30 | 19:45 | the light tower door | "Go home by the inside path. I will be up with her all night, and I do not want your company." | blow coming | only with the meant wind |
| Sunday | 09:00 | 11:45 | the light tower door | "I wrote up the week. Seven lines, and you are in two of them." | none | day and hour |

## Lines that remember

Said the first time he stops by after the deed, at any hour they can be spoken to. Each is said once. No talk in the game can yet choose
a line by the day, the hour or the weather, or by more than one deed: what that needs is in ../days.md.

| He has | Line | Kept in the save today | Where |
|---|---|---|---|
| bought the dory | "You bought the dory. I will look for a small boat, then, and not a drifting one." | yes | owned boats: `boat.dory` |
| painted the dory | "That is the tower's paint she is wearing. It sits well on her." | yes | `st_peters.dory_mend.paint` |
| mended the dory | "I put the glass on her from up there. She sits level." | yes | repaired boats: `boat.dory` |
| kept a fish caught from the dory | "I had you in the glass when you hauled it. I did not wave, you were busy." | yes | `st_peters.fact.fish_from_dory` |
| taken a photograph | "You may take the tower. Stand back, she does not fit up close." | yes | photographs |
| brought Odile her seal picture | "You have been down with Odile. We nod, she and I, and that has done us for years." | yes | `st_peters.odile_seals.done` |
| has given this person something today | "That is my supper seen to. Do not walk it twice in a day." | yes | `NpcGiftDays` (today only) |
| sold his first shellfish | "They tell me you dig. I see a lantern on the flats some nights." | yes | `st_peters.fact.shellfish_sold` |
| slept the night in a bed | "You slept well. I know, because your lamp went out and stayed out." | yes | `RestWokeAtSeconds` |
| been out in the blow | "I logged you out and I logged you in. I did not enjoy the space between." | no | nothing writes it down; needs one new fact |
