# Lionel Cormier

Electronics and good manners, from Nine Mile Creek. Crosses with Bernadette to waltz, and is home to Pauline by midnight. Precise about everything except why he loves it.

## The week

Every day is this day, except where a row says otherwise. "There from" counts the walk.

| Days | Sets off | There from | Until | Place | Doing |
|---|---|---|---|---|---|
| every day | 08:02 | 08:02 | 18:00 | Nine Mile Creek | at his counter in Nine Mile Creek |
| every day | 18:00 | 18:00 | 20:14 | Nine Mile Creek | home for supper with Pauline |
| every day | 20:14 | 21:01 | 21:23 | the tavern bar, end | at the bar |
| every day | 21:23 | 21:27 | 22:58 | the tavern stage | waltzing with Bernadette |
| every day | 22:58 | 23:43 | 23:51 | the head of the flats | at the head of the flats for the skiff |
| every day | 23:51 | 23:51 | 08:02 | Nine Mile Creek | home |

## A new line each day

| Day | From | To | Place | Line | Must be true | The game can tell |
|---|---|---|---|---|---|---|
| Monday | 21:03 | 21:20 | the tavern bar, end | "One, two, three. That is all a waltz is, and I have been late for the two for years." | none | day and hour |
| Tuesday | 21:03 | 21:20 | the tavern bar, end | "This noon I could not see my own sign. Tonight you could read by the stars." | clear; was fog 11:30-13:30 | day, hour, sky |
| Wednesday | 21:03 | 21:20 | the tavern bar, end | "Pauline does not dance. She sends me out, and asks who led." | none | day and hour |
| Thursday | 21:03 | 21:20 | the tavern bar, end | "A crate came for me today with nothing in it but straw. I have written to them politely." | none | day and hour |
| Friday | 21:03 | 21:20 | the tavern bar, end | "I set three clocks by that stage. It is the only thing out here that is on time." | none | day and hour |
| Saturday | 21:03 | 21:20 | the tavern bar, end | "I have pressed my trousers twice. It is only a tavern, but it is Saturday." | none | day and hour |
| Saturday | 21:03 | 21:20 | the tavern bar, end | "I have looked at the water, and we are staying. Pauline will know, she has a window." | blowing | only with the meant wind |
| Sunday | 21:03 | 21:20 | the tavern bar, end | "Tomorrow I sell fuses. Tonight I am a dangerous man." | none | day and hour |

## Lines that remember

Said the first time he stops by after the deed, at any hour they can be spoken to. Each is said once. No talk in the game can yet choose
a line by the day, the hour or the weather, or by more than one deed: what that needs is in ../days.md.

| He has | Line | Kept in the save today | Where |
|---|---|---|---|
| bought the dory | "You have a boat. You will want to know where you are in it, but that can wait." | yes | owned boats: `boat.dory` |
| mended the dory | "She is sound, they say. Then you have done the hard part without a single wire." | yes | repaired boats: `boat.dory` |
| kept a fish caught from the dory | "Your first fish from her. Write down where, even if you only write it on your hand." | yes | `st_peters.fact.fish_from_dory` |
| taken a photograph | "You have a camera. Look after the glass, it is the only part that cannot forgive you." | yes | photographs |
| brought Odile her seal picture | "I am told Miss Marchand counts her seals every day. I approve of that." | yes | `st_peters.odile_seals.done` |
| met Bernadette | "You have met Bernadette. She is leading, you know, whatever I tell people." | yes | `met_bernadette` |
| carried the tune for Eileen | "You brought that tune along. I missed the two again, and I did not mind." | yes | `st_peters.eileen_waltz.done`, once change 1906 is in |
| has given this person something today | "You have been kind once this evening. I will write it down with the other numbers." | yes | `NpcGiftDays` (today only) |
| sold his first shellfish | "I hear that you dig. A useful trade, it cannot be unplugged." | yes | `st_peters.fact.shellfish_sold` |
| been out in the blow | "I would like you to have an instrument next time. I do not say that to sell you one." | no | nothing writes it down; needs one new fact |
