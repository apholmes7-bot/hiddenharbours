# Basil Samson

Forty-one years out that channel, now a widower with a tide table. The player buys his old dory at the slip. His talk already ends with a true read of the wind each day, so none of these lines forecasts anything.

## The week

Every day is this day, except where a row says otherwise. "There from" counts the walk.

| Days | Sets off | There from | Until | Place | Doing |
|---|---|---|---|---|---|
| every day | 04:56 | 08:19 | 11:23 | the wharf head | at the wharf head, watching the water |
| every day | 11:23 | 11:43 | 12:35 | the head of the slip | at the head of the slip |
| every day | 12:35 | 12:55 | 14:22 | the wharf head | at the wharf head with his rod |
| every day | 14:22 | 17:30 | 21:24 | the tavern bar | at the bar |
| every day | 21:24 | 21:30 | 23:01 | the tavern stage | on the stage with the accordion |
| every day | 23:01 | 23:28 | 04:56 | indoors, Basil's house | home |

## A new line each day

| Day | From | To | Place | Line | Must be true | The game can tell |
|---|---|---|---|---|---|---|
| Monday | 08:25 | 11:15 | the wharf head | "I was behind you on this wharf before eight. I had you down as Ned's before you turned your head." | none | day and hour |
| Tuesday | 13:00 | 14:15 | the wharf head | "I can't see my own hook. The fish can't either, so we're even." | fog | day, hour, sky |
| Wednesday | 11:45 | 12:30 | the head of the slip | "There's nothing wrong with that old dory that work won't cure. I'd say it louder, but she'd get ideas." | dory on the slip | day, hour, boats owned |
| Thursday | 10:15 | 11:15 | the wharf head | "I went home blind in thicker than this once, by the smell of the cannery. Can't do that now." | fog | day, hour, sky |
| Friday | 08:25 | 11:15 | the wharf head | "A morning like this makes a liar of me. Forty-one years of warnings, and look at her." | wind easy | day, hour, wind |
| Saturday | 13:00 | 14:15 | the wharf head | "Agnes made the bread for that hall. Nobody says so, but they all leave the heel." | supper | no: proposal |
| Sunday | 08:25 | 11:15 | the wharf head | "I never fished a Sunday. She'd have let me, mind, and I'd have paid for it." | none | day and hour |
| Sunday | 08:25 | 11:15 | the wharf head | "That's what I meant about her. Yesterday noon you'd have called me an old woman." | blew last night | only with the meant wind |

## Lines that remember

Said the first time he stops by after the deed, at any hour they can be spoken to. Each is said once. No talk in the game can yet choose
a line by the day, the hour or the weather, or by more than one deed: what that needs is in ../days.md.

| He has | Line | Kept in the save today | Where |
|---|---|---|---|
| bought the dory | "She's yours, then. I'll stop looking at her as if she was mine, give me a week." | yes | owned boats: `boat.dory` |
| been told what the dory needs | "Ask for the plank first. Anybody who has the plank has started." | yes | `st_peters.dory_supplies.named` |
| hung the new plank | "That's her old plank gone and yours in. I'd not have cut it finer." | yes | `st_peters.dory_mend.patch_plank` |
| mended the dory | "I walked down and put my hand on her. I'll say no more than that." | yes | repaired boats: `boat.dory` |
| kept a fish caught from the dory | "You kept a fish from her. That's all a boat ever wanted." | yes | `st_peters.fact.fish_from_dory` |
| sold his first shellfish | "Clams first, then fish. That's the right way about, and most won't wait for it." | yes | `st_peters.fact.shellfish_sold` |
| been given Basil's old pots | "Those pots were dry too long. It does me good to think of them wet." | yes | `st_peters.basil_lobster_pots_given`; handed over by the errand in change 1906 |
| taken a photograph | "You took the picture and left the thing where it was. More should." | yes | photographs |
| met Hubert | "Hubert's told you I'm a talker. He has it backwards." | yes | `met_hubert` |
| been out in the blow | "I saw you out there. I didn't shout, for you'd have looked up." | no | nothing writes it down; needs one new fact |
