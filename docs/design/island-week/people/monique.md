# Monique Landry

Potatoes, turnip, beans, two children and a man on a roof. She is always half listening for something. Says the kind thing while looking past you at the shore.

## The week

Every day is this day, except where a row says otherwise. "There from" counts the walk.

| Days | Sets off | There from | Until | Place | Doing |
|---|---|---|---|---|---|
| every day | 06:19 | 06:20 | 06:55 | the white gable step, her side | on the step before the day starts |
| every day | 06:55 | 07:59 | 11:34 | the west garden, Monique's rows | in her rows |
| every day | 11:34 | 12:01 | 12:09 | the store porch, far end | in and out of the store |
| every day | 12:09 | 12:36 | 17:03 | the west garden, Monique's rows | in her rows |
| every day | 17:03 | 18:08 | 19:34 | indoors, the white gable, back | in for supper |
| every day | 19:34 | 19:35 | 21:34 | the white gable step, her side | on the step till dark |
| every day | 21:34 | 21:36 | 06:19 | indoors, the white gable, back | in for the night |

## A new line each day

| Day | From | To | Place | Line | Must be true | The game can tell |
|---|---|---|---|---|---|---|
| Monday | 08:10 | 11:25 | the west garden, Monique's rows | "You're the first new face since spring. If you see my two, tell them it's wash day." | children | open: children |
| Tuesday | 12:45 | 14:45 | the west garden, Monique's rows | "I've lost the end of my own row. If you trip on a small boy, he's likely ours." | fog; children | open: children |
| Wednesday | 12:45 | 16:50 | the west garden, Monique's rows | "These rows want four hands. I've two, and Sam's two, which is worse." | children | open: children |
| Thursday | 19:45 | 21:20 | the white gable step, her side | "The boat brought them each a pencil. They're asleep holding them." | children | open: children |
| Friday | 08:10 | 11:25 | the west garden, Monique's rows | "The beans are standing up straight. I'm not saying a word to them." | wind easy | day, hour, wind |
| Saturday | 08:10 | 11:25 | the west garden, Monique's rows | "I'm digging early potatoes for tonight. Small ones, and nobody's to say so." | supper | no: proposal |
| Sunday | 19:45 | 21:20 | the white gable step, her side | "All of us in and all of us clean. Look quick, it's nearly over." | none | day and hour |

## Lines that remember

Said the first time he stops by after the deed, at any hour they can be spoken to. Each is said once. No talk in the game can yet choose
a line by the day, the hour or the weather, or by more than one deed: what that needs is in ../days.md.

| He has | Line | Kept in the save today | Where |
|---|---|---|---|
| sold his first shellfish | "You've sold a pail. Sam has started carrying one, so I'll thank you and I won't." | yes | `st_peters.fact.shellfish_sold` |
| met Paul | "You've met Paul. If he offers you the ladder, say no." | yes | `met_paul` |
| bought the dory | "You've a boat now. If you see a boy near it, he's not allowed." | yes | owned boats: `boat.dory` |
| painted the dory | "There's paint on our Sam. I'm not asking, I'm only telling you it dries." | yes | `st_peters.dory_mend.paint` |
| mended the dory | "She's mended, I hear. Sam's told everybody it was the two of you." | yes | repaired boats: `boat.dory` |
| kept a fish caught from the dory | "Fish from your own boat. That's a different taste, isn't it." | yes | `st_peters.fact.fish_from_dory` |
| has given this person something today | "You've fed us once today. Let me catch up." | yes | `NpcGiftDays` (today only) |
| is muddy | "You look like one of mine. There's a basin by the door." | yes | `PlayerCleanliness` |
| taken a photograph | "You've been taking pictures. Get one of those two standing still and I'll frame it." | yes | photographs |
| been out in the blow | "I had them both in the window watching for you. It kept them quiet, I'll give you that." | no | nothing writes it down; needs one new fact |
