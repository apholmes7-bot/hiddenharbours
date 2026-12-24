# Bernadette Pitre

Bait and gear, from Nine Mile Creek. She and Lionel come over in a neighbour's skiff of an evening. This job calls them visiting musicians, but the game has them dance while the island plays, and these lines keep to the dancing. Formal, no short forms, funny on purpose. She is at her table some twenty minutes before the waltz, so every line lives there.

## The week

Every day is this day, except where a row says otherwise. "There from" counts the walk.

| Days | Sets off | There from | Until | Place | Doing |
|---|---|---|---|---|---|
| every day | 06:02 | 06:02 | 16:58 | Nine Mile Creek | at her counter in Nine Mile Creek |
| every day | 16:58 | 16:58 | 20:12 | Nine Mile Creek | home, and into her good shoes |
| every day | 20:12 | 21:00 | 21:25 | the small tavern table | at the small table by the bar |
| every day | 21:25 | 21:30 | 22:58 | the tavern stage | waltzing with Lionel |
| every day | 22:58 | 23:42 | 23:52 | the head of the flats | at the head of the flats for the skiff |
| every day | 23:52 | 23:52 | 06:02 | Nine Mile Creek | home |

## A new line each day

| Day | From | To | Place | Line | Must be true | The game can tell |
|---|---|---|---|---|---|---|
| Monday | 21:03 | 21:20 | the small tavern table | "So you are the nephew. Sit, I have come a long way to look at you." | none | day and hour |
| Tuesday | 21:03 | 21:20 | the small tavern table | "My shoes are dry for once. I am going to dance on them before that changes." | none | day and hour |
| Wednesday | 21:03 | 21:20 | the small tavern table | "Lionel counts with his lips. If you watch, you can see me get there first." | none | day and hour |
| Thursday | 21:03 | 21:20 | the small tavern table | "I sold hooks all day and thought about this chair. Do not tell the hooks." | none | day and hour |
| Friday | 21:03 | 21:20 | the small tavern table | "A flat sea all the way over. I could have done my accounts." | wind easy | day, hour, wind |
| Saturday | 21:03 | 21:20 | the small tavern table | "I smell a supper I was not at. Somebody will bring me a plate and an apology." | supper | no: proposal |
| Saturday | 21:03 | 21:20 | the small tavern table | "We are not going home in that. Hubert, find two blankets and say nothing." | blowing | only with the meant wind |
| Sunday | 21:03 | 21:20 | the small tavern table | "I should be home with my feet up. I have decided this counts." | none | day and hour |

## Lines that remember

Said the first time he stops by after the deed, at any hour they can be spoken to. Each is said once. No talk in the game can yet choose
a line by the day, the hour or the weather, or by more than one deed: what that needs is in ../days.md.

| He has | Line | Kept in the save today | Where |
|---|---|---|---|
| bought the dory | "You bought the dory from Basil. Good, he would have sold me the regrets with it." | yes | owned boats: `boat.dory` |
| mended the dory | "They tell me she is tight. When she needs gear, you know what I will charge you." | yes | repaired boats: `boat.dory` |
| kept a fish caught from the dory | "A fish from your own boat. Ned told me about his first one for thirty years." | yes | `st_peters.fact.fish_from_dory` |
| sold his first shellfish | "You are in the clam trade. Somebody has to be." | yes | `st_peters.fact.shellfish_sold` |
| has a rod | "I hear you have a rod. Keep the hook dry and the opinions drier." | yes | owned gear: `gear.rod` |
| met Lionel | "You have met Lionel. If he offers to explain it again, dance." | yes | `met_lionel` |
| carried the tune for Eileen | "That was the right waltz. My feet knew it before I did." | yes | `st_peters.eileen_waltz.done`, once change 1906 is in |
| has given this person something today | "One present an evening. After that I have to be nice to you." | yes | `NpcGiftDays` (today only) |
| been given Basil's old pots | "You are setting pots. Then we will be seeing one another, you and I and my bait." | yes | `st_peters.basil_lobster_pots_given`; handed over by the errand in change 1906 |
| been out in the blow | "You went out in weather. I sell to the ones who come back, so thank you." | no | nothing writes it down; needs one new fact |
