# Fernand Comeau

Marguerite's husband: the ice, the gas and the heavy end of everything. Writes down what you took. Proud of a daughter at university, and says so by not quite saying so.

## The week

Every day is this day, except where a row says otherwise. "There from" counts the walk.

| Days | Sets off | There from | Until | Place | Doing |
|---|---|---|---|---|---|
| every day | 06:29 | 06:29 | 12:59 | the store back room | in the back room |
| every day | 12:59 | 13:04 | 14:27 | the store counter | on the counter while Marguerite walks the mail |
| every day | 14:27 | 14:33 | 17:44 | the store back room | in the back room |
| every day | 17:44 | 18:11 | 20:29 | the green, hall end | down on the green |
| every day | 20:29 | 20:55 | 06:29 | the store back room | home |

## A new line each day

| Day | From | To | Place | Line | Must be true | The game can tell |
|---|---|---|---|---|---|---|
| Monday | 13:10 | 14:20 | the store counter | "She's out with the mail, so it's me. If the price is wrong, it's wrong in your favour." | none | day and hour |
| Tuesday | 13:10 | 14:20 | the store counter | "I can't see the end of our own path. If the sea's come up it, nobody's said." | fog | day, hour, sky |
| Wednesday | 18:20 | 20:20 | the green, hall end | "The order's in the envelope and the envelope's in her apron. Whatever you forgot, it's too late now." | none | day and hour |
| Thursday | 18:20 | 20:20 | the green, hall end | "Every barrel on that step I lifted twice. Once would do, but then there's where she wants it." | none | day and hour |
| Friday | 13:10 | 14:20 | the store counter | "Ice is going out of here faster than I can chop it. That's summer, and I'll not complain." | none | day and hour |
| Saturday | 13:10 | 14:20 | the store counter | "I'm carrying tables this afternoon. They're not heavy, they're only awkward, like cousins." | supper | no: proposal |
| Sunday | 18:20 | 20:20 | the green, hall end | "She counts the till and I count the days till Christmas. Neither one of us says so." | none | day and hour |

## Lines that remember

Said the first time he stops by after the deed, at any hour they can be spoken to. Each is said once. No talk in the game can yet choose
a line by the day, the hour or the weather, or by more than one deed: what that needs is in ../days.md.

| He has | Line | Kept in the save today | Where |
|---|---|---|---|
| bought something at the store | "I've you down for a purchase. I wrote it neat, in case you want to look." | yes | store purchases |
| sold his first shellfish | "Your clams went on my ice, first pail and all. I put them at the front." | yes | `st_peters.fact.shellfish_sold` |
| bought the dory | "You've bought the dory, so you'll be wanting ice before long. I'll keep a corner." | yes | owned boats: `boat.dory` |
| been told what the dory needs | "I went through the back room for you. No plank, but I found a lamp I'd been blaming on the boat." | yes | `st_peters.dory_supplies.named` |
| mended the dory | "I hear she's floating. I'd come and look, but then who'd mind the ice?" | yes | repaired boats: `boat.dory` |
| kept a fish caught from the dory | "Fish from your own boat goes on the clean ice. That's a rule I made just now." | yes | `st_peters.fact.fish_from_dory` |
| has a rod | "You've a rod. Mind the tip in the doorway, it's the doorway that wins." | yes | owned gear: `gear.rod` |
| has given this person something today | "One present a day is what a man can carry in his head. I'll write it down." | yes | `NpcGiftDays` (today only) |
| met Marguerite | "You'll have met my wife. I'm the one behind her, mostly." | yes | `met_marguerite` |
| been out in the blow | "You came in wet to the neck and bought nothing. Marguerite noticed the second part." | no | nothing writes it down; needs one new fact |
