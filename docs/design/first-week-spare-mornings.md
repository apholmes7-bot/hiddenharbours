# Spare mornings on St Peters

## Existing paths

OnboardingProgress reads Ginny, a dig, cod paper, rod, purchase and repair. After repair OnboardingDirector reads the first missing StPetersWeather note. IslandWeek needs the mended boat, cod paper, a kept finfish from her, a shellfish sale and day seven. Only then can Ginny give her evening word (17:00 to 04:30). Optional work belongs beside the wait note and outside those facts.

## Where to ask

Nominal starts from Data/Routines, local hours. Allow for walks, jitter and visits. An hour alone cannot stand in for meeting someone.

|Person|Day and evening|
|---|---|
|Rose|07:00 red house step, 08:30 post office, 12:30 store, 14:00 post office, 18:00 green, 21:30 stage, 23:00 home|
|Dougie|05:45 harbour step, 07:45 The Big Pot (not Monday), 08:00 wharf stage, 15:45 step, 18:30 inside, 19:15 step, 21:00 inside|
|Basil|05:00 wharf head, 11:30 slip, 12:30 wharf, 17:30 tavern, 21:30 stage, 23:00 home|
|Marguerite|07:00 store, 13:00 post office door, 14:30 store, 17:42 green, about 20:28 tavern table, 23:00 home|
|Eileen|07:30 farmhouse, 08:15 school, 12:15 tavern, 13:15 school, 16:30 flats lookout, 19:45 tavern table, 21:30 stage, 23:00 home|
|Junior|06:00 step, 06:30 flats, noon store, 14:30 flats, 18:30 green, 20:15 tavern, 21:30 stage, 23:00 home. Wednesday run via bar to Creek 08:30, back at flats head 11:30 and store 13:30.|
|Ginny|Monday 04:30 village, 17:00 garden. Tuesday to Sunday 05:00 The Big Pot (open 07:00 to 15:00), 16:30 garden. Every day 19:45 cottage step, 21:30 stage, 23:00 step|

The Dory & Lantern opens noon to midnight. The nightly 21:30–23:00 set pairs Rose on fiddle and Eileen on whistle with Basil on accordion, Junior on guitar and Ginny on bodhran. Use the table before the set for a reunion.

## Reuse

- SupplyRunTalk gives repair goods to the bag. Special orders stock the store. Neither provides a general postal inventory. Use the photo request pattern of saved flags, wallet and QuestBoard for a sealed note accepted from Rose and delivered directly to Dougie. No new item or save field.
- UnderLicenceTalk already inserts a work row after Basil speaks and reads the weather. A mended dory qualifies. Keep the existing grant and speak up before the forecast. BasilLobsterArrangement gives two pots once, under his lobster paper in island water. Bring legal catch in a carried container for 60% of price. The licence stays his.
- Eileen can invite the player from school to her table. Use the same two conversations and a personal memory as the reward. Leave the band and clock alone.

## Playing the errands

These offers can also come early with the first kept fish from the dory. The two visits for each errand need not be on the same day. The actual station in today's plan must match, and the walk must be over. Indoor work is useful for an invitation because the beach day planner can replace outdoor leisure.

|When to call|What to do|What changes|
|---|---|---|
|07:00–08:30 at Rose's red house|Accept her letter. Take it to Dougie on the wharf stage between 07:00 and 15:00.|Dougie pays ₲6 once.|
|08:00–11:30 at the wharf head after the first landing|Basil mentions work before the forecast. Ask for it.|His existing two pots. His work option remains available as soon as the dory is mended.|
|10:00–12:00 at school|Accept Eileen's invitation. Ask her for the tune at the tavern door table between 20:00 and 21:00.|A lesson and a memory of Ned, once. The nightly set starts at 21:30.|

The times on the corner note are recurring windows. If a walk runs late, try again when the villager arrives. The note reserves space for outstanding week requirements. Ginny takes priority on day seven. The notebook keeps unfinished business.

## Verification

Run SpareMorningTests in EditMode. Run SpareMorningPlatePlayTests and StoryGatePlayTests in PlayMode with an isolated test save. The scene test takes the same route headless. With graphics, pass `-spareShots <directory>` to photograph the note, offers and handovers through the game camera. It moves the player to the speakers and seeks the clock, uses live routines, picks the actual dialogue rows and round-trips SaveData through the game's JSON serializer. It does not prove walking routes, the fishing minigame or a title-screen restart.
