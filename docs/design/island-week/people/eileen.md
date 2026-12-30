# Eileen Doiron

The schoolteacher: four pupils, one room, a tin whistle in the evening. She corrects things gently and cannot leave a wrong tide alone. She boards at the farmhouse.

## The week

Every day is this day, except where a row says otherwise. "There from" counts the walk.

| Days | Sets off | There from | Until | Place | Doing |
|---|---|---|---|---|---|
| every day | 07:32 | 07:36 | 08:17 | the farmhouse step | on the farmhouse step |
| every day | 08:17 | 09:15 | 12:13 | the schoolroom | at her desk |
| every day | 12:13 | 13:00 | 13:14 | the tavern door table, east | a quick dinner at the tavern |
| every day | 13:14 | 14:00 | 16:26 | the schoolroom | at her desk |
| every day | 16:26 | 17:48 | 18:53 | the lookout over the flats | at the head of the flats, looking |
| every day | 18:53 | 19:41 | 21:30 | the tavern door table, east | at the table by the tavern door |
| every day | 21:30 | 21:33 | 22:58 | the tavern stage | on the stage with the whistle |
| every day | 22:58 | 23:47 | 07:32 | indoors, the farmhouse, front | home up the hill |

## A new line each day

| Day | From | To | Place | Line | Must be true | The game can tell |
|---|---|---|---|---|---|---|
| Monday | 17:55 | 18:40 | the lookout over the flats | "I've the children marking the tide on the slip post. This week every mark will be shorter than the last." | going; tides shrink all week | day, hour, tide |
| Tuesday | 09:30 | 12:00 | the schoolroom | "We did fog this morning. Sam wanted to know who makes it, and I'm not sure I answered." | fog | day, hour, sky |
| Wednesday | 14:15 | 16:15 | the schoolroom | "I ask for one true thing a day, in ink. Today Lucie wrote that her brother isn't one." | none | day and hour |
| Thursday | 19:50 | 20:50 | the tavern door table, east | "Two packets of chalk came on the boat. I could have wept." | none | day and hour |
| Friday | 14:15 | 16:15 | the schoolroom | "I let them out early. I told them it was arithmetic." | none | day and hour |
| Saturday | 09:30 | 12:00 | the schoolroom | "No bell today. I came in for the quiet and found the stove wanted blacking." | none | day and hour |
| Sunday | 17:55 | 18:40 | the lookout over the flats | "At low water she stopped well short of Monday's mark. That's the week, written down for you." | smaller than Monday; names a day | day, hour, tide |

## Lines that remember

Said the first time he stops by after the deed, at any hour they can be spoken to. Each is said once. No talk in the game can yet choose
a line by the day, the hour or the weather, or by more than one deed: what that needs is in ../days.md.

| He has | Line | Kept in the save today | Where |
|---|---|---|---|
| read Ned's letter | "You read Ned's hand, then. He never would dot an i, and I did ask him." | yes | `read_logbook` |
| sold his first shellfish | "I used your first pail for a sum. You came out ahead." | yes | `st_peters.fact.shellfish_sold` |
| signed for the shellfish licence | "You signed your own name for that licence. I tell them that's what the writing is for." | yes | owned licences: `license.clam` |
| mended the dory | "I walked them past your dory for a lesson. Sam says you missed a spot." | yes | repaired boats: `boat.dory` |
| kept a fish caught from the dory | "A fish from your own dory. That goes up on the board, with the date." | yes | `st_peters.fact.fish_from_dory` |
| taken a photograph | "You've taken a photograph. Would you let the school have a look?" | yes | photographs |
| brought Odile her seal picture | "Odile counts the seals and writes them down. If you've stood with her, you've been to school." | yes | `st_peters.odile_seals.done` |
| met Gisèle | "You've met Gisèle. Then you know I'm fed." | yes | `met_gisele` |
| carried the tune for Eileen | "That tune came right in the end. It wanted somebody to carry it." | yes | `st_peters.eileen_waltz.done`, once change 1906 is in |
| been out in the blow | "I'd be obliged if you didn't teach them that. Going out in it, I mean." | no | nothing writes it down; needs one new fact |
