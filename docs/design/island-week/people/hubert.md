# Hubert Gaudet

Keeps the tavern, noon to midnight, and lives over it. He hears everything and repeats about a third. Never hurries a man on a stool.

## The week

Every day is this day, except where a row says otherwise. "There from" counts the walk.

| Days | Sets off | There from | Until | Place | Doing |
|---|---|---|---|---|---|
| every day | 00:13 | 00:19 | 08:02 | upstairs, the bed | asleep upstairs |
| every day | 08:02 | 08:06 | 08:42 | upstairs, the armchair | in his armchair upstairs |
| every day | 08:42 | 09:11 | 09:14 | the store porch, near end | at the store, three minutes |
| every day | 09:14 | 09:28 | 09:47 | the post office door | at the post office door |
| every day | 09:47 | 10:32 | 11:58 | upstairs, the kitchen | in his own kitchen |
| every day | 11:58 | 12:04 | 13:00 | behind the tavern bar | behind the bar, the door open |
| every day | 13:00 | 13:02 | 13:25 | the tavern stove | at his stove |
| every day | 13:25 | 13:27 | 18:15 | behind the tavern bar | behind the bar |
| every day | 18:15 | 18:16 | 18:40 | the tavern stove | at his stove |
| every day | 18:40 | 18:41 | 22:30 | behind the tavern bar | behind the bar |
| every day | 22:30 | 22:32 | 22:52 | the tavern stove | at his stove |
| every day | 22:52 | 22:53 | 00:13 | behind the tavern bar | behind the bar till midnight |

## A new line each day

| Day | From | To | Place | Line | Must be true | The game can tell |
|---|---|---|---|---|---|---|
| Monday | 13:30 | 18:10 | behind the tavern bar | "You've had a look at the island and the island's had a look at you. The first one's quicker." | none | day and hour |
| Tuesday | 13:30 | 14:50 | behind the tavern bar | "There's a man at the slip who's not had his dinner. I've a dish for him, if you've the legs." | dish; fog; making | no: proposal |
| Wednesday | 20:30 | 21:20 | behind the tavern bar | "Junior bought for the bar tonight. That's fuel money, so drink it slow." | none | day and hour |
| Thursday | 13:30 | 18:10 | behind the tavern bar | "New barrel came this morning. I've not tapped it, I'm only being civil to it." | none | day and hour |
| Friday | 09:29 | 09:45 | the post office door | "I'm only out for the air. Don't tell them, they think I live in a cupboard." | none | day and hour |
| Saturday | 13:30 | 16:00 | behind the tavern bar | "Door's shut from six to nine tonight. If you're thirsty, there's an urn at the hall." | supper | no: proposal |
| Sunday | 13:30 | 18:10 | behind the tavern bar | "Quiet today. The stools like it, it gives them time to get their shape back." | none | day and hour |

## Lines that remember

Said the first time he stops by after the deed, at any hour they can be spoken to. Each is said once. No talk in the game can yet choose
a line by the day, the hour or the weather, or by more than one deed: what that needs is in ../days.md.

| He has | Line | Kept in the save today | Where |
|---|---|---|---|
| sold his first shellfish | "I heard about your pail before you'd put it down. That's this place for you." | yes | `st_peters.fact.shellfish_sold` |
| bought the dory | "Basil's been a different man since you took that dory. He paid for one." | yes | owned boats: `boat.dory` |
| mended the dory | "They say she's tight. You can stand your chowder on that." | yes | repaired boats: `boat.dory` |
| kept a fish caught from the dory | "First fish from your own boat? You'll drink that one on me." | yes | `st_peters.fact.fish_from_dory` |
| met Basil | "Basil tells you he's no talker. Let him have that." | yes | `met_basil` |
| brought Odile her seal picture | "You've been out with Odile. She came in here once, in the spring, to get out of the hail." | yes | `st_peters.odile_seals.done` |
| is muddy | "I've swept that floor twice today. Stand on the mat and tell me your news." | yes | `PlayerCleanliness` |
| has a rod | "You've a rod, I hear. Every man at this bar will tell you how to hold it." | yes | owned gear: `gear.rod` |
| carried the covered dish to Rene | "Rene brought the dish back washed. I don't know what you said to him." | no | new errand, proposal |
| been out in the blow | "Basil went to that window eleven times while you were out. I didn't count, I poured." | no | nothing writes it down; needs one new fact |
