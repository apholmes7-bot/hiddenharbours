# Angus Gillis

Mussel man, Theresa's husband, father of Kevin who went west. He watches water, not people, and notices both. Slow, exact, a little rueful about the smell of himself.

## The week

Every day is this day, except where a row says otherwise. "There from" counts the walk.

| Days | Sets off | There from | Until | Place | Doing |
|---|---|---|---|---|---|
| every day | 05:59 | 06:00 | 07:00 | the cream house step, his side | on the step with his tea |
| every day | 07:00 | 08:23 | 12:11 | the lookout over the flats | at the head of the flats, over the mussel bed |
| Monday | 12:11 | 13:14 | 13:35 | the store porch, far end | in for his dinner at the store |
| Tuesday to Sunday | 12:05 | 13:07 | 13:26 | the store porch, far end | in for his dinner at the store |
| Monday | 13:35 | 16:03 | 17:34 | the wharf stage, near end | down the wharf to give Theresa a hand |
| Tuesday to Sunday | 13:26 | 14:36 | 14:59 | The Big Pot, the big table | a late bowl of soup |
| Tuesday to Sunday | 14:59 | 16:29 | 17:34 | the wharf stage, near end | down the wharf to give Theresa a hand |
| every day | 17:34 | 20:22 | 21:59 | the cream house step, his side | home for supper, on the step till dark |
| every day | 21:59 | 22:01 | 05:59 | indoors, the cream house | in for the night |

## A new line each day

| Day | From | To | Place | Line | Must be true | The game can tell |
|---|---|---|---|---|---|---|
| Monday | 09:10 | 10:30 | the lookout over the flats | "That's as much beach as we'll see all week. She's coming back for it now." | making; lowest of the week | day, hour, tide |
| Tuesday | 08:30 | 09:50 | the lookout over the flats | "Low at nine, near enough. I'm not standing here for the view." | low; low at 09:08 | day, hour, tide |
| Wednesday | 13:16 | 13:33 | the store porch, far end | "Theresa's at the salt, so it's bought bread and nobody to tell me to sit straight." | none | day and hour |
| Thursday | 20:30 | 21:45 | the cream house step, his side | "Fog came down on the bed this morning. I picked by feel and got the same as ever." | was fog 10:30-12:00 | day, hour, sky |
| Friday | 08:30 | 10:30 | the lookout over the flats | "You could hear a mussel shut on a morning like this." | wind easy | day, hour, wind |
| Saturday | 08:30 | 11:30 | the lookout over the flats | "She's slow to bare today. I'll be late for my own dinner." | going | day, hour, tide |
| Sunday | 20:30 | 21:45 | the cream house step, his side | "Smoked fish and nobody talking. That's a Sunday done right." | none | day and hour |

## Lines that remember

Said the first time he stops by after the deed, at any hour they can be spoken to. Each is said once. No talk in the game can yet choose
a line by the day, the hour or the weather, or by more than one deed: what that needs is in ../days.md.

| He has | Line | Kept in the save today | Where |
|---|---|---|---|
| sold his first shellfish | "First pail sold. Theresa says that makes you one of us, and she'd know." | yes | `st_peters.fact.shellfish_sold` |
| bought the dory | "Basil's old dory, is it. He'll have told you her faults, and then told you them again." | yes | owned boats: `boat.dory` |
| caulked the seam | "I saw you at that seam. Oakum's like mussels: twist, don't pull." | yes | `st_peters.dory_mend.caulk_seam` |
| mended the dory | "I had a good look at your seams on my way by. I couldn't find one to complain of." | yes | repaired boats: `boat.dory` |
| kept a fish caught from the dory | "You ate your own fish out of your own boat. There's men gone west who miss that." | yes | `st_peters.fact.fish_from_dory` |
| met Theresa | "You've met Theresa, then. So you've wiped your boots." | yes | `met_theresa` |
| has given this person something today | "That's you generous once today. Go on home before it gets to be a habit." | yes | `NpcGiftDays` (today only) |
| is muddy | "That's honest mud. Don't let Theresa see it." | yes | `PlayerCleanliness` |
| dug on the flats | "I've counted your holes out there. You're a tidy digger, and I thank you for it." | yes | dug holes: `SpentClamHoles` |
| been out in the blow | "You were out in that? Next time tell somebody which way you're going." | no | nothing writes it down; needs one new fact |
