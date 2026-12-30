# Odile Marchand

Watches birds and seals from the bluff over the Whelps, and writes down what she sees. She would rather a picture than a story. The seals are for watching and photographing, always.

## The week

Every day is this day, except where a row says otherwise. "There from" counts the walk.

| Days | Sets off | There from | Until | Place | Doing |
|---|---|---|---|---|---|
| every day | 07:00 | 07:06 | 10:00 | the Whelps cottage step | on her own step with the first birds |
| every day | 10:00 | 10:06 | 13:00 | the bench over the Whelps | on the bench over the Whelps |
| every day | 13:00 | 13:06 | 17:00 | the Whelps cottage step | home for dinner and the notebook |
| every day | 17:00 | 17:06 | 20:00 | the bench over the Whelps | on the bench for the evening |
| every day | 20:00 | 20:06 | 07:00 | indoors, the Whelps cottage | in for the night |

## A new line each day

| Day | From | To | Place | Line | Must be true | The game can tell |
|---|---|---|---|---|---|---|
| Monday | 17:45 | 19:30 | the bench over the Whelps | "The rocks are baring. Sit down slowly, and they will not mind you." | going; bare | day, hour, tide |
| Tuesday | 10:15 | 12:00 | the bench over the Whelps | "I cannot see them, but I can hear them breathe. That is nearly better." | fog; bare | day, hour, tide, sky |
| Wednesday | 10:15 | 12:45 | the bench over the Whelps | "There is a young one that waits to be last. Bring your camera, and leave the talk." | bare | day, hour, tide |
| Thursday | 07:15 | 09:45 | the Whelps cottage step | "The terns came over the roof at five. I was up, it would have been rude not to be." | none | day and hour |
| Friday | 10:15 | 12:45 | the bench over the Whelps | "No wind, so keep your voice down. They hear a boot on grass." | wind easy; bare | day, hour, tide, wind |
| Saturday | 13:15 | 16:45 | the Whelps cottage step | "I do not go to suppers. I will hear the organ from here, if I leave the door open." | supper | no: proposal |
| Sunday | 10:20 | 12:45 | the bench over the Whelps | "I counted them twice and got two numbers. I have kept the larger." | bare | day, hour, tide |
| Sunday | 10:20 | 12:45 | the bench over the Whelps | "They sat that night out better than we did. Every one is back on its own rock." | blew last night; bare | only with the meant wind |

## Lines that remember

Said the first time he stops by after the deed, at any hour they can be spoken to. Each is said once. No talk in the game can yet choose
a line by the day, the hour or the weather, or by more than one deed: what that needs is in ../days.md.

| He has | Line | Kept in the save today | Where |
|---|---|---|---|
| brought Odile her seal picture | "I have your picture on the wall over the kettle. The third one from the left is looking at you." | yes | `st_peters.odile_seals.done` |
| been asked for the seal picture | "There is no hurry with the picture. Come at low water, and come alone." | yes | `st_peters.odile_seals.asked` |
| taken a photograph | "Show me what you took. ...Yes, you waited, I can tell." | yes | photographs |
| been told what the dory needs | "I had a plank by, and a boat I do not row. One of them can still be of use." | yes | `st_peters.dory_supplies.named` |
| hung the new plank | "That is my plank in the side of your boat. It looks better there." | yes | `st_peters.dory_mend.patch_plank` |
| mended the dory | "She is mended. Then keep her well off the rocks, and row past softly." | yes | repaired boats: `boat.dory` |
| kept a fish caught from the dory | "You took one fish and came home. The gannets do not have your manners." | yes | `st_peters.fact.fish_from_dory` |
| has given this person something today | "You have been kind once today. Once is just right." | yes | `NpcGiftDays` (today only) |
| sold his first shellfish | "You are out on the flats, then. If a plover shouts at you, walk where it is not." | yes | `st_peters.fact.shellfish_sold` |
| been out in the blow | "I could see you, and I could do nothing. Please do not make me watch that again." | no | nothing writes it down; needs one new fact |
