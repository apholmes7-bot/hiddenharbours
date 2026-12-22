# What a new player met on 80fba4b5

The boat left while I was choosing my character. The live scene put Armand at the wheel, hard to see through the wheelhouse and his only line came after the ladder. I found no fishing lesson to switch back on. The East Water plan mentions it, but the implementation went straight from loading the deck to piloting home.

| Beat | What happened | Source and history |
|---|---|---|
| 1. Out on East Water | Yes, passenger on deck at the opening anchor. | #725 b94441f3e69 deck walk, #1007 09f602ffaa0 ArrivalOpening.Sea and ArrivalSea.asset. East Water is a real neighbour in DemoScenes too. |
| 2. Captain | At the wheel, not out beside me. | #806 49dc0099cb3, #916 dad0142649f. HoldTheSkipper keeps him there. |
| 3. Tradition | No. | EastWaterPlan describes it. ArrivalLineSpeaker listens only for ArrivalCompleted. No earlier tradition line found. |
| 4. Take the rod | No rod or pickup on this boat. | ArrivalOpening.Spawn builds an owner boat with a walkable deck. The separate tool.rod and its stowed art exist. |
| 5. Cast, hook, rest between pulls | No. Space gave no wind-back. | No FishingController on this boat. The rod and fight systems exist elsewhere. |
| 6. Bucket | Starting gear includes a bucket, no deck bucket to practise with. | gear.bucket and player hold are separate from deck fittings. |
| 7. Closed ice tub | No. | Other boats have DeckIceBox. Spawn does not compose it here. CapeIslander.asset has an empty DeckContainer reference. |
| 8. Captain approaches, asks and repeats | No. | No choice or post-catch walk in the arrival code or history. |
| 9. Hidden, held 06:00 | Watch hidden and time held, but at 07:30. Tab exposes the time even behind creation. | #1007 held the authored start, then #1017 15a31a67b161 moved the 6 on the scene clock to GameConfig.StartHour 7.5. |
| 10. Sail home | Automatic pilot from the first fixed step, through the seam to St Peters, then E offered Close the door before Step ashore. | #584 f020a8a19d7, #661 f04c10c1543, #1007. ArrivalPilot.Command, then BerthingPilot and the ladder. |

Ready selected Reset on Tab (#1020 18594231ef2). When #1212 832064e5b0e added traits, Reset cleared those too. Enter after picking two left zero. No evidence the lesson previously ran and regressed. I checked the arrival file history, the East Water planning comment, commit subjects, and shipped data.

I used a virtual keyboard with Enter on the title, Tab through creation, arrows and Enter for two traits, Tab to Ready, Enter to reset, then repicked and moved to Keep. I pressed Space and checked the active components, then accelerated the unattended passage 4x. I left the game camera at game zoom, rendering overlay canvases into a 960×540 target for four frames per still. The time scale changes the look of the wake. The cabin roof hides the figures from this angle. The demo probe's final assertion failed because E opened a two-row chooser at the ladder. The image labelled 05-ashore in that run shows the chooser. The probe did reach St Peters.

In ordinary New Game, choosing 2 at the ladder completed the arrival. Armand pointed to Ginny and the watch resumed. Both modes agreed on all ten pre-landing beats. The ordinary probe passed.

## After the change

New Game in either configuration now holds the Cape Islander on East Water while the player creates a character and borrows Armand’s rod. The sea clock stays at the lesson hour through departure. The island leg holds the normal start hour until the climb ends. The pilot needs the island’s starting wind and tide. An ordinary eastward crossing after arrival has no lesson or clock hold.

For a manual check, pick two traits, Tab to Ready and confirm that Keep is selected. Try Reset once and check both picks remain. Keep the character, press E through the tradition and take the stowed rod. Hold Space, draw the mouse behind the fisher, flick over the water and release. Press Space on the take. Pull continuously to lose one, then retry and alternate short pulls with rests. Press E to ice the fish. Choose Keep fishing, land a second, then choose Head in. At the ladder select Step ashore. Expect one mackerel in the saved bucket, no owned rod, no dory fishing credit and a direction to Ginny.

The automated checks live in CharacterCreatorModelTests, ArrivalAtSeaPlayTests and CharacterCreatorOpeningPlayTests. Include the absent-scene case in ArrivalOpeningPlayTests when changing the clock hold. A missing destination must still release the cover and the hour.
