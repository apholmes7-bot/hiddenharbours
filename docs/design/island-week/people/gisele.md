# Gisèle Poirier

The farmhouse table: Raymond, Eileen, and Junior when he remembers. Rows in the west garden beside Monique's. She feeds first and asks after.

## The week

Every day is this day, except where a row says otherwise. "There from" counts the walk.

| Days | Sets off | There from | Until | Place | Doing |
|---|---|---|---|---|---|
| every day | 07:17 | 07:21 | 09:44 | the farmhouse step, bench end | on the farmhouse step, seeing Eileen off |
| every day | 09:44 | passes through 10:30 | 10:30 | the store porch, far end | to the store and straight on: she never stops there |
| every day | 10:30 | 11:03 | 14:55 | the west garden, Gisèle's rows | in her rows in the west garden |
| every day | 14:55 | 16:12 | 18:04 | the farmhouse step, bench end | on the step with the peas |
| every day | 18:04 | 18:08 | 19:16 | indoors, the farmhouse, back | in for supper |
| every day | 19:16 | 19:21 | 21:01 | the farmhouse step, bench end | out on the step till dark |
| every day | 21:01 | 21:06 | 07:17 | indoors, the farmhouse, back | in for the night |

## A new line each day

| Day | From | To | Place | Line | Must be true | The game can tell |
|---|---|---|---|---|---|---|
| Monday | 11:10 | 14:45 | the west garden, Gisèle's rows | "You'll be thin after that crossing. We'll see to it by the end of the week." | none | day and hour |
| Tuesday | 11:10 | 14:45 | the west garden, Gisèle's rows | "Fog's good for beans and bad for sheets. I've both out." | fog | day, hour, sky |
| Wednesday | 16:20 | 17:50 | the farmhouse step, bench end | "I've put on for five and I'll see who comes. That's all the sums there is to it." | none | day and hour |
| Thursday | 19:30 | 20:45 | the farmhouse step, bench end | "The boat brought flour, so there's bread. Don't be shy, it's worse tomorrow." | none | day and hour |
| Friday | 11:10 | 14:45 | the west garden, Gisèle's rows | "Listen to that. You can hear Monique's hoe thinking." | wind easy | day, hour, wind |
| Saturday | 11:10 | 14:00 | the west garden, Gisèle's rows | "Three pans of beans for tonight, and I'll carry the first one down myself." | supper | no: proposal |
| Sunday | 07:45 | 09:35 | the farmhouse step, bench end | "I told Eileen to sleep in. There she was at the door with her hat on." | none | day and hour |

## Lines that remember

Said the first time he stops by after the deed, at any hour they can be spoken to. Each is said once. No talk in the game can yet choose
a line by the day, the hour or the weather, or by more than one deed: what that needs is in ../days.md.

| He has | Line | Kept in the save today | Where |
|---|---|---|---|
| sold his first shellfish | "Junior says you've sold a pail. He said it as if he'd done it." | yes | `st_peters.fact.shellfish_sold` |
| met Raymond | "You've met my Raymond. Then you've heard about the gate." | yes | `met_raymond` |
| met Junior | "If you're digging by Junior, send him up for his supper. He'll mind you sooner than me." | yes | `met_junior` |
| bought the dory | "A dory! Raymond says you're brave, and he didn't mean it kindly." | yes | owned boats: `boat.dory` |
| mended the dory | "I saw her from the hill, right side up. That's all I know about boats." | yes | repaired boats: `boat.dory` |
| kept a fish caught from the dory | "You caught your supper out of your own boat. Then you'll want potatoes to go with it." | yes | `st_peters.fact.fish_from_dory` |
| is muddy | "There's a pump by the door and a towel on the nail. Then come in." | yes | `PlayerCleanliness` |
| has given this person something today | "You've been good to us once today. Come back with an empty hand and I'll fill it." | yes | `NpcGiftDays` (today only) |
| brought Odile her seal picture | "Odile's seals! All these years, and I've only ever waved at them." | yes | `st_peters.odile_seals.done` |
| been out in the blow | "There was a plate in the oven for you, and Raymond pacing in front of it." | no | nothing writes it down; needs one new fact |
