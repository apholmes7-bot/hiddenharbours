# Aunt Ginny

She keeps Ned's cottage, his memory and the big pot. She never calls the player "child" or "nephew": the player may be anybody. The week begins and ends with her, so these lines leave her evening word alone.

## The week

Every day is this day, except where a row says otherwise. "There from" counts the walk.

| Days | Sets off | There from | Until | Place | Doing |
|---|---|---|---|---|---|
| Tuesday to Sunday | 04:48 | 05:24 | 06:58 | The Big Pot, the range | down her own footpath, the bread and the pot on |
| Tuesday to Sunday | 06:58 | 06:59 | 09:34 | The Big Pot, the counter | open: the breakfasts |
| Tuesday to Sunday | 09:34 | 09:35 | 10:58 | The Big Pot, the range | the dinner on |
| Tuesday to Sunday | 10:58 | 10:59 | 14:59 | The Big Pot, the counter | the dinners |
| Tuesday to Sunday | 14:59 | 15:00 | 16:32 | The Big Pot, the sink | shut: washing up |
| Tuesday to Sunday | 16:32 | 17:15 | 19:47 | the cottage garden | home, among her beans |
| Tuesday to Sunday | 19:47 | 19:55 | 20:03 | the cottage step | on the step a minute, to put her tools by |
| Tuesday to Sunday | 20:03 | 21:37 | 22:59 | the tavern stage | on the stage with the bodhran |
| Tuesday to Sunday | 22:59 | 00:33 | 04:48 | the cottage step | home the length of the island to her own step |
| Monday | 04:29 | 05:49 | 17:00 | the green, by the crossing | on the green from before he lands until five |
| Monday | 17:00 | 18:28 | 19:45 | the cottage garden | home, among her beans |
| Monday | 19:45 | 19:52 | 19:54 | the cottage step | on the step a minute, to put her tools by |
| Monday | 19:54 | 21:28 | 22:59 | the tavern stage | on the stage with the bodhran |
| Monday | 22:59 | 00:33 | 04:29 | the cottage step | home the length of the island to her own step |

## A new line each day

| Day | From | To | Place | Line | Must be true | The game can tell |
|---|---|---|---|---|---|---|
| Monday | 07:35 | 09:00 | the green, by the crossing | "She'll not go lower than this all week. Get your boots on." | low; lowest of the week | day, hour, tide |
| Tuesday | 12:00 | 14:30 | The Big Pot | "You can't hurry a fog. Go and see is anybody wanting a hand." | fog | day, hour, sky |
| Wednesday | 08:00 | 16:30 | The Big Pot | "If you want a thing off the boat, tell Marguerite before she shuts. Tomorrow's too late." | none | day and hour |
| Thursday | 08:00 | 16:30 | The Big Pot | "Boat day. Fernand will be sore by noon and proud of it by supper." | none | day and hour |
| Friday | 08:30 | 12:00 | The Big Pot | "Hardly a breath on her. A morning like this is lent to you, not given." | wind easy; no fog | day, hour, sky, wind |
| Saturday | 08:00 | 16:30 | The Big Pot | "I've a pot to scrub before the supper. That hall won't feed itself." | supper | no: proposal |
| Sunday | 09:00 | 16:30 | The Big Pot | "There's nothing wants doing today that won't keep. Sit, if you know how." | none | day and hour |
| Sunday | 07:00 | 09:00 | The Big Pot | "I heard that wind lie down about five. I was awake to hear it, and so was half the island." | blew last night | only with the meant wind |

## Lines that remember

Said the first time he stops by after the deed, at any hour they can be spoken to. Each is said once. No talk in the game can yet choose
a line by the day, the hour or the weather, or by more than one deed: what that needs is in ../days.md.

| He has | Line | Kept in the save today | Where |
|---|---|---|---|
| sold his first shellfish | "You sold your first pail. Marguerite told Fernand, and Fernand told the green." | yes | `st_peters.fact.shellfish_sold` |
| had the licence fee from Ginny | "That fee's down in the book under my name. I'm not counting, I'm only saying." | yes | `ginny_fronted_clam_fee` |
| read Ned's letter | "You've read Ned's letter, then. He wrote it out four times before he'd let me see it." | yes | `read_logbook` |
| bought the dory | "So you've bought yourself trouble with oars. Ned would have done the very same." | yes | owned boats: `boat.dory` |
| mended the dory | "She's tight, and you did it yourself. Show me those hands." | yes | repaired boats: `boat.dory` |
| kept a fish caught from the dory | "A fish out of your own boat. Sit down and tell it slow." | yes | `st_peters.fact.fish_from_dory` |
| got the cod licence | "You've your cod licence. I'll move the big pot to where I can reach it." | yes | owned licences: `license.cod` |
| brought Odile her seal picture | "Odile showed you her seals, did she? She doesn't do that for everybody." | yes | `st_peters.odile_seals.done` |
| is muddy | "Wash first. The flats can stay out on the step." | yes | `PlayerCleanliness` |
| gave a cod, a day or more ago | "That cod did us two suppers. The pot's been asking for you." | no | which fish, and any day before today, are both forgotten |
| been out in the blow | "I stood at the window till I saw you come in. Don't thank me, just don't do it again." | no | nothing writes it down; needs one new fact |
