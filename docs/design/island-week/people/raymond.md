# Raymond Poirier

Farmhouse, hens, gates, and Junior's father. Loud in the morning, asleep by half past nine. He tells the player he is at the tavern on Fridays and Saturdays; his day in the game never takes him there (see the open list in days.md).

## The week

Every day is this day, except where a row says otherwise. "There from" counts the walk.

| Days | Sets off | There from | Until | Place | Doing |
|---|---|---|---|---|---|
| every day | 05:29 | 05:33 | 09:04 | the farmhouse yard | out with the hens |
| every day | 09:04 | 10:00 | 12:05 | the harbour gable step, east | at the harbour gable, handing up tools |
| every day | 12:05 | 13:02 | 13:04 | indoors, the farmhouse | home for his dinner |
| every day | 13:04 | 13:08 | 14:34 | the farmhouse yard | in the farmhouse yard |
| every day | 14:34 | 15:50 | 16:56 | the flats, beside Junior | on the flats beside Junior |
| every day | 16:56 | 18:13 | 19:35 | indoors, the farmhouse | home for supper |
| every day | 19:35 | 19:39 | 21:12 | the farmhouse yard | on the step till dark |
| every day | 21:12 | 21:16 | 05:29 | indoors, the farmhouse | in for the night |

## A new line each day

| Day | From | To | Place | Line | Must be true | The game can tell |
|---|---|---|---|---|---|---|
| Monday | 07:40 | 08:55 | the farmhouse yard | "Up with the hens, and you're only landing now. We'll fix that." | none | day and hour |
| Tuesday | 10:10 | 11:50 | the harbour gable step, east | "Paul's up there somewhere. I hand the hammer up and it doesn't come down, so he must be." | fog | day, hour, sky |
| Wednesday | 13:15 | 14:20 | the farmhouse yard | "One hen's laying away on me. I've been outwitted, and by a hen." | none | day and hour |
| Thursday | 15:55 | 16:45 | the flats, beside Junior | "Tide's nearly in and he's still digging. That's stubborn, and I know where he got it." | covered; making | day, hour, tide |
| Friday | 19:45 | 21:00 | the farmhouse yard | "Nothing broke today. I walked all over the place looking." | none | day and hour |
| Saturday | 13:15 | 14:20 | the farmhouse yard | "Four dozen eggs for the hall, and I'm to carry them. Nobody talk to me till I'm there." | supper | no: proposal |
| Sunday | 07:40 | 08:55 | the farmhouse yard | "I leave the gates be on a Sunday. They come off just the same." | none | day and hour |

## Lines that remember

Said the first time he stops by after the deed, at any hour they can be spoken to. Each is said once. No talk in the game can yet choose
a line by the day, the hour or the weather, or by more than one deed: what that needs is in ../days.md.

| He has | Line | Kept in the save today | Where |
|---|---|---|---|
| sold his first shellfish | "You sold a pail of clams! Mind you, Junior ate his first one." | yes | `st_peters.fact.shellfish_sold` |
| met Junior | "You've met Junior. He digs like his mother and talks like me." | yes | `met_junior` |
| met Gisèle | "If Gisèle's met you, you've been measured for supper." | yes | `met_gisele` |
| bought the dory | "You bought a boat. I had a boat, and now I have hens." | yes | owned boats: `boat.dory` |
| mended the dory | "You mended her! I've a gate, if you've anything left over." | yes | repaired boats: `boat.dory` |
| kept a fish caught from the dory | "You're a fisherman now. The hens would like the heads, when you think of it." | yes | `st_peters.fact.fish_from_dory` |
| dug on the flats | "Are those your holes by the bar? Junior's look like a cow fell in." | yes | dug holes: `SpentClamHoles` |
| taken a photograph | "Did you get one of the hens? The brown one has a good side." | yes | photographs |
| has given this person something today | "You've given me one thing today and I've given you none. Take an egg." | yes | `NpcGiftDays` (today only) |
| been out in the blow | "I'd not have put a hen out in that, let alone a nephew." | no | nothing writes it down; needs one new fact |
