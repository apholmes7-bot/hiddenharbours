# Marguerite LeBlanc

The store, and half the government. Prices a thing fairly and says so once. She carries the mail and the news up the same path. The game already has her buying, selling and explaining, so these are what she says over the change.

## The week

Every day is this day, except where a row says otherwise. "There from" counts the walk.

| Days | Sets off | There from | Until | Place | Doing |
|---|---|---|---|---|---|
| every day | 06:57 | 07:02 | 07:38 | the store counter | out with the goods, turning the board to open |
| every day | 07:38 | 07:42 | 13:02 | the store counter | at her counter |
| every day | 13:02 | 13:18 | 14:30 | the post office door | at the post office door with the mail |
| every day | 14:30 | 14:46 | 16:51 | the store counter | back at her counter |
| every day | 16:51 | 16:54 | 17:40 | the store counter | straightening up, then the board to closed |
| every day | 17:40 | 18:02 | 20:02 | the green, near side | down on the green |
| every day | 20:02 | 20:28 | 21:26 | the tavern door table, west | at the table by the tavern door |
| every day | 21:26 | 21:26 | 22:59 | the tavern door table, west | still there, tapping her foot |
| every day | 22:59 | 23:34 | 06:57 | indoors, the store | home |

## A new line each day

| Day | From | To | Place | Line | Must be true | The game can tell |
|---|---|---|---|---|---|---|
| Monday | 07:45 | 12:45 | the store counter | "I had you on the list before you had your bag down. One more for bread." | none | day and hour |
| Tuesday | 13:20 | 14:15 | the post office door | "Nobody comes up this path today that I can't hear first. That's the one good thing about it." | fog | day, hour, sky |
| Wednesday | 14:50 | 16:45 | the store counter | "Last call for the boat. I've a pencil, I've a list, and I've till half past five." | none | day and hour |
| Thursday | 14:50 | 16:45 | the store counter | "It all came but the lamp glass. There's always one thing, and it's always the lamp glass." | none | day and hour |
| Friday | 07:45 | 12:45 | the store counter | "I'll be sold out of line by noon on a day like this. Take yours now." | none | day and hour |
| Saturday | 07:45 | 12:45 | the store counter | "I'm shutting at four for the supper. I've told everybody, so now I have to." | supper | no: proposal |
| Sunday | 14:50 | 16:45 | the store counter | "I open Sundays because somebody always runs out. Nobody ever says of what." | none | day and hour |

## Lines that remember

Said the first time he stops by after the deed, at any hour they can be spoken to. Each is said once. No talk in the game can yet choose
a line by the day, the hour or the weather, or by more than one deed: what that needs is in ../days.md.

| He has | Line | Kept in the save today | Where |
|---|---|---|---|
| bought something at the store | "You're in the book now, with a line of your own. I spelled you right." | yes | store purchases |
| had the licence fee from Ginny | "Ginny stood for your licence. I'd have taken her word without the fee, but don't tell her." | yes | `ginny_fronted_clam_fee` |
| sold his first shellfish | "I gave you a fair count on that first pail. I'd have given Ned the same, and argued longer." | yes | `st_peters.fact.shellfish_sold` |
| bought the dory | "You've bought the dory. We'll see which one of you needs mending first." | yes | owned boats: `boat.dory` |
| mended the dory | "I heard she's mended. I hear most things, but I was glad of that one." | yes | repaired boats: `boat.dory` |
| kept a fish caught from the dory | "You're selling fish from your own dory now. That's a new line in the book, and I ruled it straight." | yes | `st_peters.fact.fish_from_dory` |
| met Fernand | "You've met Fernand. If he undercharged you, say nothing and come back." | yes | `met_fernand` |
| set his first pots | "Pots in the water already? Bring me what they bring you." | yes | placed traps |
| has given this person something today | "That's twice you've tried to give me something today. I've a till, you know." | yes | `NpcGiftDays` (today only) |
| been out in the blow | "I don't sell a thing that would have saved you out there. I looked." | no | nothing writes it down; needs one new fact |
