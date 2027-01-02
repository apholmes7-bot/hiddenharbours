# Rene Chiasson

Oyster man. At the wharf in the morning and at the slip all afternoon, waiting for water to leave. Speaks softly, drops a "merci" now and then, blames Dougie for the snoring.

## The week

Every day is this day, except where a row says otherwise. "There from" counts the walk.

| Days | Sets off | There from | Until | Place | Doing |
|---|---|---|---|---|---|
| every day | 05:27 | 05:29 | 06:14 | the harbour gable step, west | on the step before light |
| Monday | 06:14 | 08:51 | 13:01 | the wharf stage, near end | on the wharf stage |
| Tuesday to Sunday | 06:09 | 07:31 | 08:31 | The Big Pot, the big table | his breakfast before the stage |
| Tuesday to Sunday | 08:31 | 09:57 | 13:01 | the wharf stage, near end | on the wharf stage |
| every day | 13:01 | 13:06 | 17:58 | the head of the slip | at the head of the slip |
| every day | 17:58 | 20:31 | 21:01 | the harbour gable step, west | home up the bluff |
| every day | 21:01 | 21:02 | 05:27 | indoors, the harbour gable, west | in for the night |

## A new line each day

| Day | From | To | Place | Line | Must be true | The game can tell |
|---|---|---|---|---|---|---|
| Monday | 13:15 | 14:20 | the head of the slip | "She's still filling. An oyster man has a long dinner hour." | making | day, hour, tide |
| Tuesday | 14:00 | 17:20 | the head of the slip | "High water, and I came down here without my dinner. I was thinking, that's how it goes." | covered; high at 15:21; dish | no: proposal |
| Wednesday | 13:15 | 17:45 | the head of the slip | "See that dory? I ask Basil about her every summer, and he asks me about oysters." | dory on the slip | day, hour, boats owned |
| Thursday | 09:00 | 12:50 | the wharf stage, near end | "The best shell on this coast is under there, and I can wait. My uncle Armand waited forty years." | none | day and hour |
| Friday | 13:15 | 15:45 | the head of the slip | "So still you can hear them shut. Dougie calls that the wood drying." | wind easy | day, hour, wind |
| Saturday | 13:15 | 15:45 | the head of the slip | "I've two dozen put by for the supper. If Dougie opens them, we'll eat at midnight." | supper | no: proposal |
| Sunday | 13:15 | 14:00 | the head of the slip | "She's as far out as she cares to go, and it isn't far. Better luck next week." | low; smaller than Monday | day, hour, tide |

## Lines that remember

Said the first time he stops by after the deed, at any hour they can be spoken to. Each is said once. No talk in the game can yet choose
a line by the day, the hour or the weather, or by more than one deed: what that needs is in ../days.md.

| He has | Line | Kept in the save today | Where |
|---|---|---|---|
| bought the dory | "So it was you who bought her. Good, I'd only have looked at her." | yes | owned boats: `boat.dory` |
| hung the new plank | "I watched you hang that plank. You said a word I'll have to ask Armand about." | yes | `st_peters.dory_mend.patch_plank` |
| caulked the seam | "A dry seam is a quiet seam. I wish somebody would do Dougie." | yes | `st_peters.dory_mend.caulk_seam` |
| mended the dory | "She's off the slip, and now I've nothing to lean on. Merci for that." | yes | repaired boats: `boat.dory` |
| kept a fish caught from the dory | "You had a fish from her. Put your hand on her when you tie up, she'll know." | yes | `st_peters.fact.fish_from_dory` |
| sold his first shellfish | "Clams, was it? They're honest enough, for a thing with a neck." | yes | `st_peters.fact.shellfish_sold` |
| met Dougie | "Dougie told you it's me. I'll let you think it over." | yes | `met_dougie` |
| carried the covered dish to Rene | "You're the one who brought my dinner. I don't forget a man who walks in fog." | no | new errand, proposal |
| has given this person something today | "One good thing a day from you is plenty. I've nowhere to put two." | yes | `NpcGiftDays` (today only) |
| been out in the blow | "The sea doesn't want you, not especially. That's why you have to mind her." | no | nothing writes it down; needs one new fact |
