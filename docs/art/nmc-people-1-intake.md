# Nine Mile Creek people 1: what the game side needs

Sixteen new people for character rig 13, as data: `docs/art/rigs/character/nmc-people-1/`. No C#, scene or asset was touched and nothing was compiled, baked or seen in Unity. The notes on code below come from reading
pull request 1938, which put rig 13 in the game and was merged on 2026-12-23.

**Order:** 1938 is in main. Pull request 1953 (rounder hats) comes next and has its own list of things to make again, the rig 13 skins among them; then this. Baked before 1953, every hat has to be baked twice.

## 1. Data to merge

1. Add the 16 rows of `data/people.nmc1.v13.json` to the end of `rig13/data/people.v13.json`, in their order, **without** `wool` and `woolWinter`.
2. In `rig13/Art/characterIsoRig13.weather.js` add each `wool` after `pell_wickett` in the table `wool`, and each `woolWinter` after `yvette_doiron` in `winterColours`, in the same order. The order matters: the slicker's four backs are
   dealt out by position, and a name put in between changes the backs of people already baked.
3. In the table `wool` replace the rows of `wendell_arsenault` and `lionel_cormier` with those in `data/agreed-rain.v13.json` (agreed with the owner). They lose the `true`, so the slicker's backs are dealt again: **most people in a slicker,
   at St Peters too, get another back.** Their rain clothes have to be baked again if they were baked before this. Wendell, Lionel and Hughie also change from floater to parka in winter.
4. Make the kit's written files and sums again, in `rig13/`: `node tools/likeness.cjs`, then `node tools/check.cjs --write` (it writes the sums, so it comes last).
5. For each person a row in `docs/art/rigs/villager-outfits-kit/outfits.json` and in `CharacterOutfits.cs`, a build file (`CharacterBuildDef`) and a visual (`CharacterVisualDef`), and the link from the person's `NpcDef`.

Two of the ids are in the game already without a figure: Georgina is `npc.nmc_harbourmaster`, Clarence `npc.nmc_yard`.

**Look at this first.** In main `CharacterOutfits.InstallPeople` takes only the head, the haircut, the beard and the eye shape from a row's `build`. Everything else (skin, hair colour, age, height, weight, frame, clothes) comes from the
core body and the rig 10 row in `CharacterOutfits.cs`. These people have bodies of their own, and some wear hair colours rig 10 does not have (`chestnut`, `strawberry`, `ginger_g1`, `black_g1`). As it stands they would bake with the body
of a core preset. For these sixteen the whole `build` has to be taken from the row.

## 2. Skins to bake: 16, not 20

Claudette, Celeste, Dan and Alma are in the game already, by 1938. `BakeCast13Cli` takes the keys:

```
-outfitKeys colette_vidal,alphonse_doiron,maureen_keating,samir_haddad,vera_whalen,delphine_thibodeau,pauline_cormier,effie_campbell
-outfitKeys georgina_denny,toby_denny,clarence_penney,hughie_campbell,ana_magsino,innis_beaton,duncan_macphee,gerard_muise
```

**The street first** (agreed with the owner): the first line, which with Claudette makes nine people. Measure the memory, then bake the wharf. Add `wendell_arsenault,lionel_cormier` to the first run for their new raincoats, and everyone
whose slicker back has changed.

- **Bake winter and rain clothes in the same run.** `BakeCast13Cli` does. Clothes left from another bake come out broken on the new skin, and no test notices.
- A run with a list of keys does **not** bake the activity clips: `BakeActivities13Cli` runs only when the list is the whole cast. The work each person is shown at needs it (`stackShelf`, `lineCatch`, `lineMakeFast`, `sweep`, `displayIdle`,
  and from the keyed add-on `carryParcelWalk`, `carryBucketWalk`, `carryCrateWalk`, `wipeDown`, `tallyBook`).
- One person at a time: dressing the next takes the winter padding off the one before, without an error.

## 3. Tests that count people

Seen in main after 1938. Each will go red, or say nothing where it should.

| Test | What it counts |
|---|---|
| `CharacterClipStateMapContentTests.ClipStateMap_EveryMappedClip_IsInEverySkin` | 41 skin files; 16 more |
| `RigBaking/CharacterOutfitsTests.Rig13VillagersHaveTheirOwnClipFidgets` | 37 people with idle moves of their own; 16 more |
| `RigBaking/CharacterOutfitsTests.Rig13UsesIndividualFacesButKeepsClothesAndSkinRamps` | compares clothes and skin with rig 10 for everyone in the table |
| `RigBaking/CharacterOutfitsTests`, "an outfit changes clothes, not the person" | wants a rig 10 row to keep the core body; ours do not |
| `RigBaking/WeatherOutfitTests`, `RigBaking/CharacterRig13BudgetTests` | go through everyone in the table: a skin, winter clothes and rain clothes for each |
| `VillagerBuildContentTests` | floors of 25 build files and 10 dressed people; they pass without noticing |
| `Gifts/GiftContentValidationTests` | a floor of 27 people; the same |
| `villager-outfits-kit/checks/check-outfits.cjs` | the outfit table against the game's data |

## 4. Memory

We reckon about 3 MB a figure in the running game, so about 24 MB for each half; the baked files are 5 to 6 MB each in the project. **Estimates, not measurements.** Please measure after the street half, before the wharf half goes in.

## 5. One person, one figure

Hughie, Celeste, Dan and Alma also stand on their boats. The figure ashore and the figure aboard are one person: the two must never both show.

## 6. What to look at first in the game

1. **Colette under a street lamp.** She is the palest edge on brick at night (0.66 against a bar of 0.65), and only a stand-in lamp was tried here.
2. **Eyes under caps:** Alphonse from the front, then Duncan, Ana and Hughie.
3. **Everyone in snow**, in winter clothes, with the game's own snow and light.
4. **Rain on the wharf.** Eight of the town are in yellow, and from behind they can hardly be told apart.
