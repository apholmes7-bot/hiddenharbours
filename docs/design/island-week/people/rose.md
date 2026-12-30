# Rose MacIsaac

The red house, the post office, the fiddle, and the organ at the hall. She holds that a small place must know a thing before it can look after it. Warmest voice on the island after Ginny's, and quicker.

## The week

Every day is this day, except where a row says otherwise. "There from" counts the walk.

| Days | Sets off | There from | Until | Place | Doing |
|---|---|---|---|---|---|
| every day | 07:06 | 07:10 | 08:36 | the red house step | on her step with the tea |
| every day | 08:36 | 09:17 | 12:34 | the post office counter | behind the post office counter |
| every day | 12:34 | 12:49 | 14:00 | the store porch, near end | in at the store |
| every day | 14:00 | 14:15 | 17:56 | the post office counter | behind the post office counter |
| every day | 17:56 | 18:28 | 20:54 | the green, by the well | down on the green |
| every day | 20:54 | 21:16 | 22:56 | the tavern stage | on the stage with the fiddle |
| every day | 22:56 | 23:29 | 07:06 | indoors, the red house | home |

## A new line each day

| Day | From | To | Place | Line | Must be true | The game can tell |
|---|---|---|---|---|---|---|
| Monday | 18:35 | 20:45 | the green, by the well | "Well, you've lasted a whole day. There's money changing hands over that." | none | day and hour |
| Tuesday | 14:20 | 14:55 | the post office counter | "Slow afternoon. I've sorted three letters, and two of them were mine." | fog; making | day, hour, tide, sky |
| Wednesday | 09:25 | 12:20 | the post office counter | "If you're writing home, write it now. It goes on tomorrow's boat or it goes nowhere." | none | day and hour |
| Thursday | 14:20 | 17:45 | the post office counter | "Eleven letters came off that boat. I know the hands on nine." | none | day and hour |
| Friday | 07:20 | 08:25 | the red house step | "You can hear the whole island put its kettle on this morning. Sit down, that one's mine." | wind easy | day, hour, wind |
| Saturday | 07:20 | 08:25 | the red house step | "I've the organ to air before tonight. There was a mouse in the low notes last time." | supper | no: proposal |
| Sunday | 18:35 | 20:45 | the green, by the well | "One week, and you're still here. I'll have to learn to spell you." | none | day and hour |

## Lines that remember

Said the first time he stops by after the deed, at any hour they can be spoken to. Each is said once. No talk in the game can yet choose
a line by the day, the hour or the weather, or by more than one deed: what that needs is in ../days.md.

| He has | Line | Kept in the save today | Where |
|---|---|---|---|
| sold his first shellfish | "You sold your first pail. I knew by the way you carried the empty one." | yes | `st_peters.fact.shellfish_sold` |
| read Ned's letter | "I carried Ned's letter up to that mailbox myself. I never held it to the lamp, or not for long." | yes | `read_logbook` |
| been told what the dory needs | "You're short of something. I can tell by a knock, so come in and say." | yes | `st_peters.dory_supplies.named` |
| bought the dory | "A dory of your own. You'll have a door next, and then I'll be knocking on it." | yes | owned boats: `boat.dory` |
| mended the dory | "She's mended! I told it at the counter four times today, and it got better every time." | yes | repaired boats: `boat.dory` |
| kept a fish caught from the dory | "You kept a fish from your own boat. Now you may be asked to supper as an equal." | yes | `st_peters.fact.fish_from_dory` |
| carried Rose's letter to Dougie | "You put it in his own hand. That's all the post office ever was." | yes | `st_peters.rose_post.done`, once change 1906 is in |
| met all sixteen on the island | "You've said good day to every one of us now. Some have lived here years and can't say that." | yes | the `met_` flags, all of them |
| is muddy | "There's half the flats on you. Don't you dare apologise." | yes | `PlayerCleanliness` |
| been out in the blow | "I had the lamp in the window for you. It was only a lamp, but it was lit." | no | nothing writes it down; needs one new fact |
