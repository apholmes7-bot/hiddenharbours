# St Peters depth audit: can a player live here for years?

> **What this is.** An audit and a plan, not a build. It measures the St Peters region (the home island,
> `Assets/_Project/Scenes/StPeters.unity`) against **Stardew Valley's town and farm**, used only as a
> yardstick for *density* (how much there is to do on an ordinary day) and *long-term variety* (what is
> still new in year three). Nothing here copies Stardew's names, people, art, festivals or mechanics:
> every gap is translated into something that fits a North Atlantic island of fishing and trade.
> The canon (`docs/vision-and-pillars.md`) wins any conflict.
>
> **How it was checked.** Every finding comes from reading files on `main` at `d92b2fa9` (2026-12-05):
> scene YAML grepped for component GUIDs and object names (never read whole), Data assets, C# sources,
> design docs, backlog files and the open pull request list. **There is no Unity editor, no GPU and no C#
> toolchain in the environment this was written in.** Nothing was run, played or tested, and no test is
> claimed to pass. Anything marked **[editor]** needs someone with the editor open to confirm it.
>
> **Owner rulings already decided** (from the canon and the coordinator's 2026-12-05 handoff) are treated
> as fixed, not as gaps or questions: the first week is St Peters and is the demo; the player starts as a
> deckhand on Monique Landry's lobster boat; the lobster path goes through the old island fisher and later
> a licence bought from Alphonse Doiron; lobster and crab licences are limited; Stardew pacing; sleep is the
> save (8 h max); light hunger; relationships are saved and never shown as hearts; the tavern is **The Dory
> & Lantern** with a resident keeper, a flat above (opened through the keeper relationship) and a back room,
> open 12 to 12; player farming, plots, home buying and owned vehicles are approved directions; buy at the
> shelf, special orders, sold-out cards; no portraits; every NPC has a unique outfit; NPCs cross scenes;
> co-op is in the demo; **Greywick is not part of the game.**

---

## 0. The one-page summary (plain words)

**The question.** Could someone play only on St Peters, day after day, for years, and never feel they
*have* to leave, only that they *could*?

**The short answer today: no, not yet, but the bones are good.** St Peters is a beautiful, carefully built
place: about 15 named islanders, a store, a post office, a school, homes you can walk into, a light station,
seals at the Whelps, real tides and weather, clams on the flats, a wharf with a lobster boat. The **first
week works**. It is the demo, and it is tight and well made. **What thins out is everything after the first
week**:

1. **You run out of new things to do on the island in about two weeks of game time.** About 15 activities work
   today (dig, fish, row, haul pots, crew on Monique's boat, sell, shop, mend the dory, cook, talk and give
   gifts, three quests, supply errands, photograph the seals, sleep, explore). Stardew's town and farm give a
   player more than 40 on an ordinary day by the second season. Some of the missing ones are **half built**
   here: a piece of code or data exists, but it isn't connected to the game (mussel and oyster picking, special
   orders, farm plots, the notice board, the clothing rack, sitting on benches). **A local check by the
   coordinator (2026-12-05) found none of the six is cheap to finish.** Only mussels and oysters are close
   (about a day). The others need a pose, a page, art or a whole new system. See §10.
2. **The home is the biggest hole.** You can sleep at Ginny's, buy a camper for ₲900 that does nothing yet, or
   buy the red saltbox for ₲6,000 that has no inside. There is no decorating, no garden you work yourself, no
   workshop, no shed and no animals. In Stardew the farm *is* the long game. Here the homestead has to carry
   that weight next to the boat.
3. **Evenings, rainy days and winter are nearly empty.** After dark you can cook, talk and go to bed. Rain
   changes the look but not what you do. Winter has content on paper (ice fishing, gear mending, pond ice) but
   none of it is built, and nobody has played past the first week of High Summer.
4. **There is no calendar to look forward to.** No island days, no seasonal gatherings, no market day on the
   island (market day is at Nine Mile Creek), no birthdays, no mail.
5. **Too much forces a trip to Nine Mile Creek** once the player outgrows the dory: fuel, pots for sale, every
   boat and engine, repairs, instruments, furniture. Some of this is an owner ruling ("boat hardware is sold in
   Nine Mile Creek only"). Section 6 proposes a way to keep that ruling *and* make the island enough: **order it
   through the store and it comes over on the supply run or a weekly freight boat.** The player can still sail
   to the mainland for better prices and choice, but never has to.

**What would fix it, in order** (section 10):
1. **Mussels and oysters, being built now** (four beds on the south-west ledge), then saving what is picked, the
   carry rules for island containers (§10.1), gas on the store shelf and a buyer for every catch.
2. **Build the homestead.** The owner ruled that the player's home is the next big piece after the deckhand
   work: the camper and then a house you can furnish, the kitchen garden (next milestone), hens, a shed that
   becomes a workshop, and the flake yard for salting fish.
3. **Finish the other half-built pieces as their blockers clear:** benches wait for a sitting pose, special
   orders wait for #1573, the clothes rack needs a try-on page and garment art, and the notice board needs a
   requests system.
4. **Give the island a year:** one weekly island evening (at The Dory & Lantern), four seasonal gatherings,
   personal stories for each islander, Rose's mail.
5. **Give it long goals:** Rose's list of island buildings to put right (the wharf stage, the fog bell, the hall,
   the deeper berth, finally the cannery), bigger boats you can keep at the island, the lobster licence, and the
   collections in the Notebook and photo album.

**Your answers (2026-12-05)** are recorded in section 12. In short: the island store may order mainland goods
(slower and dearer); a deeper berth is a later, earned restoration goal; four island gatherings and a weekly
tavern evening, names still open (three candidates each in §3.7); hens first, a dog later, no larger animals
yet; drum diesel at an island fuel shed; Rose's list restores buildings; courtship later; the kitchen garden in
the next milestone.

---

## 1. Ground rules for reading this audit

- **Built and playable** = the code exists *and* is placed in `StPeters.unity` or installs itself at start-up,
  so a player can reach it in a normal game. **Code, not connected** = the logic exists but nothing in the game
  reaches it. **Data only** = Def assets exist, no code uses them for play. **Art only** = sprites or props, no
  behaviour. **Coming** = an open pull request, counted as coming, not missing.
- "Wired" was judged by component GUIDs found in the scene or prefabs, or `[RuntimeInitializeOnLoadMethod]`
  self-installers. That is strong evidence but not proof. **[editor]** marks anything a play session should confirm.
- Milestones follow `docs/roadmap.md`: M1 is called GO (2026-09-09). **St Peters work after the first week is M2
  ("The Working Coast")** unless it needs staff, production chains or offshore (M3) or is fleet, freight or
  content fill (M4). Every proposal carries its milestone. Nothing M3+ should be built now (rule 8).
- Sizes: **S** = one small PR; **M** = two to four PRs; **L** = a lane of five or more PRs.
- Roles are from the CLAUDE.md roster.

---

## 2. A day in St Peters now

### 2.1 What works, by time of day (High Summer, first week, the only season anyone has played)

| Time | What a player can do now | Status | Evidence |
|---|---|---|---|
| 06:00 wake | Wake in Ginny's upstairs room; eat; cook at a stove (7 recipes) | built | `World/InteriorBed.cs` (2 in scene), `Core/Food/RecipeRunner.cs`, `Player/CookingStationFixture.cs`, `Data/Resources/Recipes` (7), `Food` (11) |
| Low water (twice a day, moves ~50 min a day) | Dig clams on the bared flats with a shovel ("two squirting holes") | built | `Fishing/ClamDig.cs`, `ClamDigger.cs`; 76 clam objects in the scene |
| Low water | Pick mussels and oysters by hand | **code, not connected** | `Fishing/PickingBedSession.cs`, `Data/PickingBeds/StPeters*.asset` (2). **Being built now (Round 9, 2026-12-05):** four beds on the south-west ledge by the west trail, bare at low water; pick counts kept for the play session only for now. Backlog M3-16a ("NOW", owner 2026-11-13) |
| Store hours 07–19 | Buy a rod, shovel, bucket, rake, tongs, bait, clam and cod licences, bread, oatcakes, beans, soap, ice | built | `Data/Shops/StPetersGeneral.asset`, 21 catalog rows for `seller.leblancs`; `Economy/GearShop.cs`, `BaitShop.cs`, `SupplyShop.cs` (5), `LicenseVendor.cs` (2) |
| Any time | Sell the catch you carry at the store counter (the island's low price, 0.6) | built | `Economy/FishBuyer.cs`, `WharfSellPoint.cs`, `Market.cs`; `MarketId.StPetersStore` |
| Any tide | Fish from the wharf head with a rod (5 species); jig | built | `Fishing/FishingController.cs`, `JigWork.cs`; `Data/Fish/StPetersWharfHead` |
| First days | Buy Basil's broken dory and mend her at the slip (store materials, jobs by hand) | built (draft #1539 moves the dory to the slip) | `World/SlipBoatSale.cs`, `Economy/DoryMendingStation.cs`, `Core/Boats/SlipDoryStory.cs` |
| After the mend | Row the dory, fish island water, haul pots (lobster under the old fisher's licence, paid on hand-over) | built | `Fishing/TrapHaulController.cs`, `PlacedTrapService.cs`; `Data/Resources/Arrangements/BasilLobsterArrangement.asset`; merged #1692 |
| Monique's pot day | Crew as a deckhand on Monique Landry's lobster boat | built (merged); deck work, share pay and muster are planned, not built | merged #1684, `Data/Traps/StpLandryMoniquePotDay` |
| Daytime | Talk to 8 islanders; give one gift a day each (hidden friendship) | built | 9 talkable `Interactable`s; `Core/Relationships/*`, `World/Gifts/GiftRule.cs`; ~4 lines each in `NPCs/Dialogue/*First.asset` |
| Daytime | 3 quests (The Letter, A Roof of Your Own, A Picture of the Seals), 8 supply errands, 1 photo request | built | `World/QuestBoard.cs`, `Supplies/SupplyRunTalk.cs`, `Photography/PhotoRequestTalk.cs`; `Data/Resources/Quests` (3) |
| Daytime | Photograph the seals at the Whelps (camera from Odile) | built | `Player/Photography/PlayerPhotoCamera.cs`, `Environment/Wildlife/SealHaulout.cs` |
| Any time | Walk: the light station (keeper Alban), the Whelps lookout, the cannery, the crossing, Alder Fall, East End | built (exploration only) | 10 `stp_*` key scenes; `World/Keepers/KeeperRound.cs` (2) |
| Any time | Store rods, gear and catch in Ginny's rack, locker, freezer | built | `Player/StowageRack.cs`, `GinnyFreezer.cs`, `CamperFreezer.cs` |
| Evening | The square's fire pit lit on some evenings; lanterns lit by villagers; talk; cook | built (ambient) | village plan §6; `World/Beach/BeachLifeDirector.cs` once-a-day roll |
| Night | Sleep (the save) | built | `Player/PlayerSleepPresenter.cs`, `Core/Save/SaveService.cs` |

**Count:** about **15 distinct activities** are playable, of which **7 earn money or progress** (dig, fish,
haul pots, crew, sell, mend, quests). That is enough for one rich week. It is not enough for a season.

### 2.2 How weather, tide and season change the day

| Condition | What changes now | What is missing |
|---|---|---|
| **Tide** | Strong: the flats bare for clams, the bar crossing opens, the dory can ground. This is the island's best feature (P1). | Spring lows reveal nothing extra on St Peters (no rare spring-low finds, unlike the Drownded Lands design). |
| **Rain / fog / wind** | Visual rain, mist, squalls (`Environment/RainEmitter.cs`, `SquallVeil.cs`, `SeaMistEmitter.cs`); wind pushes the dory; rough sea turns boats back in the first week. | Nothing indoors to do *instead*. Routines say "no rain" days (`npcs-and-routines.md` §7.1). No fish that bite better in rain, no rain-only finds. |
| **Night** | Lanterns, window glow, the light station's beam. | No night fishing species on the island, no evening venue (The Dory & Lantern is art-only, coming in #1663/#1688), no night sky or night creatures. |
| **Season** | The calendar has four 28-day seasons and years (`Core/Time/Calendar.cs`); trees have winter and some autumn art; the lobster season is data (`FishingSeasons/LobsterStPeters`, early spring day 15 to high summer day 21). | **No one has played past the first week [editor].** No seasonal events, no winter verbs (ice fishing M2-47, pond ice, gear mending are designed, not built), no spring art, no seasonal shore growth or forage. |

### 2.3 Works, data only, art only: the St Peters ledger

| Built and playable | Code, not connected | Data only | Art only / props | Absent |
|---|---|---|---|---|
| rod, jig, clams, pots, selling, store, licences, dory sale and mend, cooking, sleep/save, storage, routines (6 villagers + 2 keepers), dialogue, gifts and hidden friendship, quests, supply runs, Notebook (catch, knowledge, quest, photo pages), camera, weather/tide/day-night, seamless interiors (10), seals, gulls, ambient fleet, Monique's boat | picking beds, special orders (`Economy/SpecialOrderBook.cs`), farm day tick (`Core/Farming/FarmService.cs`, no sow/harvest verbs), longline, staff roles, gym, golf, sail race | camper deed (`Homes/GinnyLotCamper`), red saltbox (`Homes/StPetersRedSaltbox`, ₲6,000, no interior), 2 farm plots and 4 crops, clothing rack (`Clothing/StPetersGeneralRack`), 6 cannery-hand and Landry NpcDefs with no day, berry plants (`Plants5`, no harvest fields), island gasoline good (`IslandSupply/Goods/Gasoline`), 13 bird haunts for 1 species | notice board, benches (11), chairs (13), tables (6), flakes, trap stacks, signs, mailboxes (coming #1687), tavern (coming #1663/#1688), light station interiors (coming #1667), knock-doors that open nothing (2) | salting/smoking, crafting/workshop, decorating, home upgrades, animals, festivals, mail, bird log, finds/beachcombing, island fuel sale, pot sale, boat sale beyond the dory, professional repair |

---

## 3. The benchmark, category by category

Each table row: **what St Peters has → what Stardew's town and farm offer (as a measure) → the fitting
equivalent here**, then pillar, priority (**must / should / could**), milestone, role, size, art. Proposed
backlog items (`SPD-xx`) are written out in section 11.

### 3.1 The homestead (house, upgrades, garden, animals, sheds, workshop, decorating)

**St Peters has:** Ginny's upstairs bed (R−1, saves the game); the camper on Ginny's lot (₲900, completes "A Roof
of Your Own", but no deed or storage yet. Its six slices are planned in `docs/world/camper-home-plan.md`); the red
saltbox for ₲6,000 (`Economy/HomeDoor.cs`: "the inside is not built yet"); Ginny's rod rack, gear locker and
freezer; kitchens in the 8 house-kit rooms (`RoomFixturePlan.cs`, 46 stations); 5 furniture sheets (bed, chair,
dresser, sea chest, table); two farm plots in data (`GinnyKitchenPlot` 4×3, `StPetersHomesteadField` 10×6),
unplaced, price 0.

**Stardew offers (as a measure):** a farmhouse with several upgrades, a large field, many crop types by season,
barns and coops with animals, sheds, crafted machines, hundreds of furniture pieces, wallpaper and floors, and a
farm layout the player shapes. It is the spine of the long game.

**The fitting equivalent:** an **outport homestead**: a house that grows from camper to saltbox to a home with a
sun porch, a kitchen garden and a potato field, a few hens, a woodpile, a **fish store / shed that becomes a
workshop** (pots, buoys, net mending), a **flake** for drying salt fish, a root cellar, and rooms you furnish from
the store's catalogue. *Sea earns; land compounds* (`land-crafting-and-interiors.md` §5).

| Gap | Pillar | Priority | Milestone | Role | Size | Art |
|---|---|---|---|---|---|---|
| Camper deed, storage and sleep (finish `camper-home-plan.md` slices 1–6) — SPD-08 | P2 | must | M2 | world-content + economy-sim | M | camper interior (exists as shell?) **[editor]** |
| Red saltbox interior and moving in (Rose moves to the post office per its Def) — SPD-09 | P2, P3 | must | M2 | world-content | M | uses existing `redSaltbox` room sheet; stairs |
| A room-by-room home model: kitchen, wash, bed, sitting room, mud room (gear and oilskins), workshop, cellar — SPD-10 | P2 | must | M2 | world-content + ui-ux | M | see §8 |
| Furniture placement and decorating on the metric grid (M2-26) — SPD-11 | P2, P3 | must | M2 (M2-26) | gameplay-systems + ui-ux | L | settee, rugs, shelves, lamps, pictures, curtains, wardrobe, stove variants (`home-furniture-audit.md`) |
| Furniture and home goods sold on the island: a catalogue at the store, delivered on the supply run — SPD-12 | P2, P3 | must | M2 | economy-sim | M | catalogue book prop; icons |
| Farm verbs: dig, sow, water, weed, harvest on Ginny's plot, then a field of your own. Today the plots run only a villager's fixed rotation, with no player verbs and no saved crops, so this is a new system with a save change — SPD-06 | P2, P4 | must | **next milestone (owner, 2026-12-05)** | gameplay-systems + economy-sim | L | 4 crops × growth stages, tilled soil, seed packets |
| More crops by season (potatoes, turnips, cabbage, carrots exist; add peas, beans, kale, rhubarb, strawberries, onions, garlic) | P1, P2 | should | M2 | economy-sim | S each | growth stages |
| Hens (eggs) first; a dog as a companion later; **no larger animals yet** (owner, 2026-12-05) — SPD-17 | P2, P3, P4 | should | M2 hens; dog later | gameplay-systems + economy-sim | M | coop, hen walk/peck, eggs, feed sack; dog later |
| The fish store / shed → workshop: mend pots, build buoys, tie gangions, paint your buoy colours — SPD-15 | P2, P4 | should | M2 | gameplay-systems | M | workbench, pot frame, buoy rack, paint pots |
| The flake and the salt barrel: split, salt, dry cod on the island's flake yard (M2-22) — SPD-14 | P1, P2, P4 | must | M2 (M2-22) | economy-sim | M | flake with fish in 4 drying states, salt barrel, splitting table |
| Woodpile and stove fuel in winter (warm house = comfort) | P1, P5 | could | M2 | gameplay-systems | S | woodpile states, axe, chopping block |
| Root cellar (stores produce through winter) | P1, P2 | could | M2 | economy-sim | S | cellar hatch, bins |
| Home upgrades (porch, extra room, bigger kitchen, a second storey) | P2 | should | M3 (needs M3-27/M3-29 build phases) | economy-sim + world-content | L | house-rig option sets (exist for 3 houses) |
| Plot expansion: buy the homestead field, then a lot (M3-28) | P2 | could | M3 (M3-28) | economy-sim | M | fences, gates (in yard kit) |

### 3.2 Gathering (fishing variety, shore foraging, clams, berries)

**St Peters has:** 14 of 19 species catchable in island water (oyster, blue mussel and soft-shell clam are
island-only); rod, jig, pots, clams; a wharf-head shore spot with 5 species; 12 shared beach activities (NPC
beach life); berry plants that are visual only.

**Stardew offers:** dozens of fish across locations, seasons, weather and time of day; legendary fish; crab pots;
forage that changes every season (spring onions to winter roots); beach forage that changes with the tide of the
day; trash and treasure from the water.

**Equivalent here:** the island's strength is the tide. Use it: **what you find depends on tide, season and
weather**, and spring lows show the best of it.

| Gap | Pillar | Priority | Milestone | Role | Size | Art |
|---|---|---|---|---|---|---|
| Wire mussel and oyster picking (already backlog M3-16a "NOW"): **being built now** (four beds on the south-west ledge by the west trail, bare at low water, kept for the play session only). Follow-up: save pick counts so a bed stays picked across a sleep | P1, P2 | must | M2 in practice (backlog id M3-16a) | gameplay-systems + world-content | S | beds show with the existing seaweed art for now; picking bed states later |
| Shore forage by season: berries (wild strawberry, blueberry, huckleberry, raspberry, partridgeberry, cranberry), dulse and Irish moss, fiddleheads, rose hips, chanterelles — SPD-07 | P1, P3 | must | M2 | gameplay-systems + world-content | M | picked/unpicked states for the 3 berry plants already drawn; new: fiddlehead, dulse, rose hip, mushroom |
| Beachcombing after storms and on spring lows: sea glass, floats, bottles (some with a note), rope, driftwood, wreck pieces — SPD-16 | P1, P5 | should | M2 | gameplay-systems + world-content | M | ~20 small find icons, a wrack-line overlay |
| Seasonal and time-of-day fish for St Peters: smelt in the Lock, gaspereau in the spring run, mackerel schools in High Summer, night-biting eels and hake, rain-favoured trout in a brook | P1 | should | M2 | world-content + economy-sim | S per species | fish sprites (see `fish-sprites-owed.md`) |
| Ice fishing for smelt on the island's harbour or a pond (M2-47) | P1, P5 | should | M2 (M2-47) | gameplay-systems + world-content | M | ice surface, hole, shack, smelt |
| Crab: a buyer and a crab season on the island (crab licence is limited; first-week crab is released) | P2 | should | M2 | economy-sim | S | — |
| Rare finds: one "island legend" fish per season, with a teller (Basil's tales) | P1, P3 | could | M2 hook, M4 legendaries (M4-06) | world-content | S | — |
| Mussel lease off the island (M3-16) | P2, P4 | could | M3 (M3-16) | economy-sim + world-content | L | longline buoys, socks |

### 3.3 Making (cooking, salting and smoking, crafting, boat and gear upkeep)

**St Peters has:** cooking (7 recipes, 11 foods, stove, microwave, prep counter, fridge); dory mending (one-off);
nothing else. Rods are never crafted, by ruling (`land-crafting-and-interiors.md` §4).

**Stardew offers:** dozens of recipes learned from people and TV; machines that turn produce into goods (kegs,
jars); a crafting tree; tool upgrades at the smith.

**Equivalent here:** **workshop trades, not recipe trees**: salt and dry fish, smoke herring and mackerel, pickle
and preserve, bake, mend and build gear, care for the boat.

| Gap | Pillar | Priority | Milestone | Role | Size | Art |
|---|---|---|---|---|---|---|
| Cooking recipes learned from islanders (one per islander at Friend; a recipe card on the Notebook) — SPD-19 | P3 | should | M2 | world-content | S + content | recipe cards (UI) |
| Salt fish on the flake (M2-22) — SPD-14 | P1, P4 | must | M2 | economy-sim | M | see 3.1 |
| Smokehouse (herring, mackerel, eel) | P2, P4 | should | M2 (M2-22) | economy-sim | M | smokehouse building (new), smoke VFX |
| Preserves: pickled herring, jam, chow-chow, in jars from the store | P2 | could | M2 | economy-sim | S | jar icons |
| Gear workshop: build and mend pots, buoys, gangions (`land-crafting` §4) — SPD-15 | P2, P4 | should | M2 | gameplay-systems | M | see 3.1 |
| Boat upkeep: scraping, painting, caulking the dory each spring; wear from groundings (pairs with M2-01/M2-03) — SPD-18 | P1, P5 | should | M2 | gameplay-systems | M | dory on the slip in states (draft #1666 adds a keel-up dory prop) |
| Bread and baking in Ginny's oven; a pie for the island supper | P3 | could | M2 | economy-sim | S | — |

### 3.4 People (NPCs, routines, friendships, gifts, personal stories)

**St Peters has:** about 15 named people. **8 are placed and talk** (Ginny, Basil, Junior, Eileen, Marguerite,
Rose, Alban the keeper, Odile at the Whelps), each with a routine; **7 have Defs but no day** (Theresa and Angus
Gillis, Dougie MacNeil, Rene Chiasson, Paul, Lucie and Sam Landry). Monique Landry has a pot day but no shore
routine (planned). Every NpcDef has gift tastes (most with one loved item); friendship is saved, hidden, in
stages (Acquaintance 10, Friend 35, Close 70); about **4 lines of dialogue per person**; 3 ties between
islanders. The tavern keeper is new and not yet authored.

**Stardew offers:** about 30 villagers, each with a weekly schedule that changes with season and weather, many
lines per season, birthdays, a set of personal scenes unlocked as friendship grows, and a few who can be courted.

**Equivalent here:** a **small island where you know everyone**. Fewer people than Stardew, but each one deeper.
Stories come out at the wharf, the store, the tavern and the fire pit, never through portraits or meters.

| Gap | Pillar | Priority | Milestone | Role | Size | Art |
|---|---|---|---|---|---|---|
| Give the 7 Def-only islanders and the tavern keeper a day (village plan V2; Monique's shore routine) — SPD-04 | P3 | must | M2 (M2-23) | world-content | M | outfits coming (#1685) |
| Dialogue depth: lines by season, weather, time of day, and friendship stage (target ~40 lines each by year 1) — SPD-05 | P3 | must | M2 (M2-24) | world-content | L (content) | — |
| Personal stories: three short scenes per islander at Acquaintance, Friend and Close, told in the world (Basil's lost boat; Eileen's school with too few children; Rose and Marguerite's old quarrel; Alban's log of wrecks) — SPD-20 | P3 | must | M2 | world-content | L (content) | small props per scene |
| Birthdays / name days (a line in Rose's almanac, a gift that counts double) | P3 | could | M2 | world-content | S | — |
| More gift tastes (3–5 loved, liked, disliked per person; seasonal loves) | P3 | should | M2 | world-content | S | — |
| NPCs react to what the player does (first lobster, a grounding, the cannery's restart) | P3, P5 | should | M2 | world-content | M | — |
| The tavern flat via the keeper relationship (decided; build owed) | P2, P3 | must | M2 | world-content | M | flat and bar kit coming (#1688) |
| Courtship / partner | P3 | **not planned: to be decided later (owner, 2026-12-05)** | — | — | — | — |

### 3.5 Town progression (community projects the player helps restore)

**St Peters has:** a derelict cannery (St Peters Packing Co., restart is M3-30); the building-lifecycle plan
(repair derelict → sound M3-27, buy lots M3-28, build in phases M3-29); the living-economy slices 1–8 (the store's
back room, Junior's run, the wharf stage, the tractor).

**Stardew offers:** a run-down community building restored by giving bundles of goods, each one reopening a part
of the valley; a rival route that pays with money instead.

**Equivalent here, and not a copy:** **"The Mending List"** — a list Rose keeps at the post office of island things
that need putting right. Each item asks for **coin, goods you caught or made, and a day's work by hand** (P4: earn
it). Each fix changes the world for good: a new routine, a new place to sell or work, a new view. The list grows
with the player.

| Mending List item | What it opens | Pillar | Milestone | Role | Size | Art |
|---|---|---|---|---|---|---|
| The wharf stage (gutting table, roof) | island fish handling; better island price for fresh fish | P2, P3 | M2 (living-economy slice 5) | economy-sim + world-content | M | stage building (wharf kit) |
| The square's hall or the school's roof | the weekly island evening moves indoors in winter | P3 | M2 | world-content | M | hall/school interior, roof states |
| The light station's fog bell and paint | Alban's story; a foghorn you hear in fog (P1) | P1, P3 | M2 | world-content + audio | S | bell, paint states (light station interiors coming #1667) |
| The footbridge and the bar markers | safer crossings; a faster bar walk | P1, P5 | M2 | world-content | S | (footbridge exists) |
| The island berth deepened / a float added (owner: yes, **later and earned**, a restoration goal, not a starting feature) | a Cape Islander can live at St Peters | P2 | M2 late (M2-45 decking) | gameplay-systems | M | wharf tile kit (M2-46) |
| A fuel shed with a hand pump (owner: yes, drum diesel, **limited and dearer**, restocked by the supply boat) | island fuel for bigger boats | P2 | M2 | economy-sim | M | fuel shed, drum rack, hand pump |
| The cannery (M3-30): restart, employ the hands | the island's long arc; staff | P2, P3, P4 | **M3** | economy-sim + world-content | L | cannery interior, machinery |

SPD-21 proposes the list itself (M2) with the first four items; the cannery stays M3. **Owner, 2026-12-05:
yes, a list kept by Rose at the post office is how island buildings get restored; the cannery is the big later
one.** The name "the Mending List" is a placeholder.

### 3.6 Collections (fish log, birds and photography, finds)

**St Peters has:** the Notebook with a catch record (`Core/Fishing/CatchRecord.cs`, `World/NotebookPresenter.cs`:
catch, knowledge, quest and photo pages, though the only NotebookPage asset is `GearPage`, **[editor]**); a camera
and album; one bird species (herring gull) with 13 island haunts; the seals; the BP-00–16 birds plan (M2).

**Stardew offers:** a fish collection, a museum of artifacts and minerals with rewards for completion, a recipe
list, a shipping list of everything sold.

**Equivalent here:** **the Notebook and the album are the museum**, kept by the player, not a building. Completion
is noticed by people: Odile for photos, Basil for fish, Eileen for finds she shows the children.

| Gap | Pillar | Priority | Milestone | Role | Size | Art |
|---|---|---|---|---|---|---|
| CAUGHT list with island completion (every island species, by season, size record) and a small reward per milestone — SPD-22 | P1, P2 | should | M2 | ui-ux + world-content | S | notebook glyphs |
| Birds of St Peters (BP-00–16 already planned): about 12 island species, one album slot each | P1, P3 | should | M2 (BP) | per BP plan | — | per BP plan |
| Finds page (beachcombing, bottles with notes, wreck pieces) given to Eileen's school shelf — SPD-16 | P3 | could | M2 | world-content + ui-ux | S | school display shelf |
| Recipes learned and goods made (a page) | P2 | could | M2 | ui-ux | S | — |

### 3.7 The calendar (festivals, seasonal events, a market day)

**St Peters has:** seasons and a 7-day week in code; market day is at Nine Mile Creek; festivals are owned by
Father Tomas at NMC in the docs, with "where an event system lives" unresolved; fire pit evenings as a daily roll.

**Stardew offers:** one or two festivals a season, each a special day in town with its own small game, plus
birthdays and weekly rhythms (the saloon on Fridays).

**Equivalent here:** **island days**, small and local, tied to the work and the sea, each one a reason to be on
the island on that date. Proposed as SPD-23 and SPD-24. **Owner, 2026-12-05: yes to four island gatherings and
a weekly evening at The Dory & Lantern; the names are not decided.** The working names below are placeholders,
each with three candidates for the owner to choose from (or replace):

| Season | Island day (placeholder) | Three name candidates | What happens | Pillar |
|---|---|---|---|---|
| Every week | **Lantern Night** at The Dory & Lantern | Lantern Night · Kitchen Party Night · Story Night | music, a story told, a darts or cribbage table, the week's catch talked over | P3 |
| Early Spring ("Breakup") | **Setting Day** (the lobster season opens: `LobsterStPeters` early spring day 15) | Setting Day · Dumping Day · First Haul | every island boat loads pots at dawn; the player helps or races to set; a supper after | P1, P2, P3 |
| High Summer ("Open Water") | **The Dory Pull** | The Dory Pull · Whelps Regatta · Open Water Day | dory rowing races round the Whelps; a chowder on the square | P1, P3, P5 |
| The Turn ("Fall Run") | **Flake Yard Supper** | Flake Yard Supper · Fall Run Supper · Harvest Table | the year's salt fish and garden brought in; a long table on the square; the progress of Rose's list read out | P2, P3 |
| Hard Winter ("Lock") | **The Light Walk** | The Light Walk · Long Night Lanterns · Keeper's Night | lanterns carried to the light station on the longest night; Alban's tower open; skating on the pond | P1, P3 |

| Gap | Pillar | Priority | Milestone | Role | Size | Art |
|---|---|---|---|---|---|---|
| An event system (a dated day that overrides routines and dresses the square) — SPD-23 | P3 | must | M2 | lead-architect (Core contract) + world-content | M | — |
| Four island days and the weekly evening — SPD-24 | P1, P3 | should | M2 | world-content | L | bunting (exists), long tables, lantern strings, a stage, race buoys |
| A wall calendar (designed, `diegetic-devices.md` §5.1) showing island days and birthdays | P3 | should | M2 | ui-ux | S | calendar prop |

### 3.8 Secrets, evenings, rainy days, notice board and mail, money sinks

| Gap | St Peters has | Equivalent | Pillar | Priority | Milestone | Role | Size |
|---|---|---|---|---|---|---|---|
| **Secrets and exploration** — SPD-25 | key scenes to walk to; nothing hidden | a sea cave at the Whelps reached only at spring low; an old cellar under the cannery; bottles with notes that lead to each other; a capped well; a shipwreck's ribs on the bar after a storm | P1, P5 | should | M2 | world-content | M |
| **Evenings** | lanterns, fire pit roll | The Dory & Lantern (cards, darts, stories, a meal), evening fishing for night species, a hall night with music, star-watching from the light | P3 | must | M2 | world-content | M |
| **Rainy days** — SPD-26 | nothing different | mend gear in the shed, cook, read at the school (Eileen's evening class teaches chart and knots → Knowledge entries), tavern by day, rain-only finds (worms for bait, mushrooms), fish that bite in rain | P1, P3 | must | M2 | world-content + gameplay-systems | M |
| **Winter** — SPD-27 | nothing built | the Lock: ice fishing (M2-47), pond ice harvest, pot building for spring, the boat on the slip for painting, the Light Walk, storms watched from the light | P1, P4, P5 | must | M2 | gameplay-systems + world-content | L |
| **Notice board** — SPD-02 | a prop only; no requests system behind it (a new system) | Marguerite and Rose pin requests: "a bucket of mussels by Thursday", "help Basil haul out", supply errands, a lost cat; rewards in coin and friendship | P3 | must | M2 | world-content + ui-ux | M |
| **Mail** — SPD-03 | one letter (Ned's) | Rose's post office: letters from islanders (thanks, recipes, invitations to island days), catalogue deliveries, the occasional letter from the mainland | P3 | should | M2 | world-content + ui-ux | M |
| **Money sinks** | licences, rod, bait, food, dory, homes | decor and furniture; plot and field; hens; workshop tools; Mending List; the lobster licence (very dear, limited); bigger boats; fuel; boat upkeep; island days' contributions | P2 | should | M2 (M4-08 for end-game balance) | economy-sim | S each |

---

## 4. The years test

### 4.1 What a player meets in each year once the gaps are closed

| | Year 1 | Year 2 | Year 3 and on |
|---|---|---|---|
| **Boat** | dory (mended), then a skiff ordered to the island | Cape Islander kept at the deepened island berth (later, earned) | lobster boat with own licence; a second boat with a hired hand (M3) |
| **Licences** | clam, cod; lobster under the old fisher | crab (limited), more finfish | own lobster licence from Alphonse Doiron |
| **Home** | Ginny's room → camper | red saltbox furnished; garden; hens | upgrades, field, workshop at full kit; home extension (M3) |
| **Land** | Ginny's kitchen plot | homestead field | own lot (M3-28) |
| **Making** | cooking | salt fish, smokehouse, pots in the shed | preserves; all recipes; island-sourced pots for a fleet |
| **People** | meet everyone; Acquaintance | Friend: their stories; the tavern flat | Close: last stories (courtship decided later, not planned) |
| **Town** | Rose's list: footbridge, fog bell | wharf stage, hall roof, fuel shed | the cannery restart (M3), employing the hands |
| **Collections** | first species, first birds | island CAUGHT list half full; finds | full island lists; island legends |
| **Calendar** | first time at each island day | island days with new parts (the Dory Pull's second division) | the player hosts or sponsors an island day |

### 4.2 Repeatable vs one-time

| Repeatable (every day, season or year) | One-time (progress) |
|---|---|
| clams, mussels, oysters, forage, beachcombing, fishing by season, pots, crewing, selling, cooking, salting, smoking, gardening, hens, notice-board requests, mail, gifts, island days, Lantern Night, boat upkeep each spring, ice fishing each winter | the dory mend, the three quests, personal stories, each Mending List item, each home, each licence, each boat, the cannery restart, collection milestones |

**Ratio check:** once the gaps close, about 25 repeatable activities sit on top of about 40 one-time goals. That
is the Stardew shape: routine you enjoy, with goals that change what the routine is.

### 4.3 Progression gates

1. **The island gate** (built: Ginny's word, day 7+).
2. **Licences:** clam → cod → crab (limited) → lobster (limited, dear).
3. **Boat:** dory → skiff → Cape Islander (needs the deeper berth, a later restoration goal) → lobster boat.
4. **Home:** room → camper → saltbox → upgrades (M3).
5. **Friendship stages:** each opens a story, a recipe, the tavern flat.
6. **Mending List:** each item opens a place, a price or a routine.
7. **Season:** the lobster season, the Lock's ice, the spring run.

### 4.4 Late goals that keep a player on St Peters

- Own the **lobster licence** and fish your own pots off the island (P2).
- Restart the **cannery** and give the island's hands work (M3, P2/P3/P4).
- A **fully furnished home with a garden, a field and hens**, the warmest comfort score on the island (P2).
- **Complete the island's lists:** every fish, bird and find (P1).
- **Close** with every islander, every story told (P3).
- **Host an island day** (P3).
- Keep **a working boat at your own island berth** (P2).

Each needs a system named in section 11. The cannery is M3; the rest are M2.

---

## 5. Interactivity

**Measure.** Stardew's town packs roughly two to four things to do per screen: doors, bins, forage, NPCs, signs,
shop counters. St Peters' village is 36 on-foot screens (16 × 9 m, village plan §7). The scene has about
40 non-clam interactables (9 talkables, 10 interiors, 2 knock-doors, 1 home door, 2 beds, 2 stairs, 11 shop
components, 3 vehicle doors, 5 shore cleats, 3 passages) and 76 clam spots on the flats. **Away from the flats that
is about one interactable per screen in the village and far less outside it.** **[editor]** for the exact count.

**What reads as dead:** 13 chairs, 6 tables and 11 benches you can't sit on (`SitPoint` is only on toilets,
outhouses and the camper); 2 knock-doors that open nothing; the notice board; the mailboxes (coming); flakes,
trap stacks and signs; the berry bushes.

| Gap | Pillar | Priority | Milestone | Role | Size |
|---|---|---|---|---|---|
| Sit on every bench and chair (time passes, a line from whoever sits beside you). Sitting works for only one seat type today and there is **no sitting pose**: this waits for the pose — SPD-01 | P3 | must | M2 | gameplay-systems + art-director (pose) | M |
| Knock-doors that answer (the keeper or Odile comes to the door at set hours) | P3 | should | M2 | world-content | S |
| Read signs, the notice board, the crossing board (Words exist: 6 island sign texts) | P1, P3 | must | M2 | ui-ux | S |
| Small verbs: pet the dog, ring the fog bell, light a lantern, hang washing, kick a float on the beach | P3 | could | M2 | gameplay-systems | S each |
| Ambient life: more than gulls and seals (birds per BP plan; a cat, a dog, hens; children playing in the square; a kite on a windy day) | P3 | should | M2 | world-content + art-pipeline | M |

---

## 6. The "don't need to leave" test

### 6.1 Every need, St Peters vs elsewhere

| Need | St Peters now | Elsewhere | Requirement or extra? | Proposal to meet it on the island |
|---|---|---|---|---|
| Sell finfish | yes, store counter, low price (0.6) | NMC wharf market (better) | NMC is an **extra** (better price) | keep; wharf stage (Mending List) raises the island price |
| Sell clams, mussels, oysters | yes | NMC | extra | keep |
| Sell lobster | yes, through the old fisher (0.6 share) | NMC wharf market | extra | later own-licence sale to an island buyer boat (planned) |
| Sell crab | only through the general sale | NMC | gap | SPD-13: a buyer for every island catch |
| Bait, small tackle | yes (capelin on the shelf; 6 more baits on file; #1573 adds 4) | NMC | extra | keep |
| Pots / traps | **no** (Basil's 2 lent pots) | NMC yard ₲120 / ₲60 | **forced trip** | SPD-12: order through the store (ruled yes); SPD-15: build your own in the shed |
| Boats beyond the dory | **no** | NMC yard | **forced trip** | order a skiff through the store (ruled yes); the deeper berth is a later, earned goal |
| Outboard | **no** (Hector, NMC) | NMC | **forced trip** | order through the store (ruled yes) |
| Repair | dory mend only | NMC yard | forced trip after the dory | SPD-18: island upkeep on the slip; big repairs stay NMC (extra) |
| Fuel (gas) | **no** (gas good on file, shelf planned in living-economy slice 2) | NMC pumps, Route 91 | **forced trip** for any motor | SPD-13: jerry cans on the store shelf (planned); fuel shed later |
| Fuel (diesel) | never at the store | NMC | forced for diesel boats | ruled yes: drum diesel at an island fuel shed, limited and dearer, restocked by the supply boat |
| Licences | clam, cod | NMC (cod) | met | crab and lobster per ruling (limited; Alphonse in NMC is a decided beat) |
| Food | yes | — | met | garden, hens, forage add more |
| Storage | yes (Ginny's) | — | met | camper, saltbox, cellar |
| A bed | yes | — | met | — |
| Clothing | data only (`StPetersGeneralRack`) | — | gap | SPD-12: the rack needs a try-on page, a rack picture and worn garment art |
| Furniture, home goods | **no** | nowhere today | gap | SPD-12: the catalogue |
| Electronics, instruments | **no**, by ruling 2026-11-23 | NMC wholesaler | forced trip | order through the store (ruled yes), slower and dearer |
| Crew / staff | no | M3 everywhere | M3 | island hands from the cannery restart (M3) |
| Banking / loans | no | nowhere | not needed | — |
| People to see | yes (8 talk, 7 to come) | NMC cast | extra | — |
| Recreation | fire pit | golf, gym, races (all unbuilt) | extra | Lantern Night, Dory Pull, skating |

### 6.2 The verdict

**The island passes for the first week and fails after it.** The hard pushes are **fuel, pots, boats, engines and
furniture**. Two owner rulings make some of this deliberate ("boat hardware sold in Nine Mile Creek only";
"the depth sounder moved off the island"). **The owner ruled on 2026-12-05 that the island store may order
goods sold in Nine Mile Creek only, delivered days later on the supply run and dearer than buying there.** The
goods still *come from* Nine Mile Creek, so the mainland stays the fast, cheap route: **a pull, not a push.**
Diesel comes by drum to an island fuel shed, limited and dearer, restocked by the supply boat.

### 6.3 What the other regions offer (for balance)

| Region | Its pull (all optional once the island is enough) |
|---|---|
| Nine Mile Creek | better prices, market day, the whole boat yard, diesel pumps, instruments, the wider cast, the gym, Alphonse's lobster licence (a decided beat: one trip by story is fine) |
| Cumberland | golf, the resort, the marina business (M3) |
| Rice Point | the deep trawler berths, the wreck, your own wharf and fleet (M3) |
| East / South Water | open grounds, the trawl grounds (M3) |
| Greywick | **not part of the game** (owner ruling); its leftover stand-ins are out of scope |

---

## 7. A year in St Peters (once the gaps are closed)

**Early Spring — Breakup.** The ice goes out of the harbour. You scrape and paint the dory on the slip, put a new
coat on your buoys in the shed and stack the pots you built over winter. Fiddleheads come up along Alder Fall.
On **Setting Day** every island boat goes out at dawn with a load of pots; you crew for Monique until your own
licence comes. Gaspereau run in the brook. Ginny's garden gets its peas and potatoes in. Mussels and oysters are
best now, before the water warms. Rain brings worms for bait and fog brings the fog bell.

**High Summer — Open Water.** Long days, mackerel schools in the bay, clams on every low tide. The flake yard is
full of drying cod; the smokehouse smells of herring. Strawberries, then blueberries on the barrens. Odile has
you photographing terns over the Whelps. On a calm evening, Lantern Night at The Dory & Lantern spills out onto the
square. **The Dory Pull** races round the Whelps; Basil times it from the wharf. Storms are rare but sharp: watch
the barometer.

**The Turn — Fall Run.** The lobster season is shut; you crew for the fall fishery, salt the last cod and dig
potatoes. Partridgeberries and cranberries. The Mending List's biggest item of the year gets done before the
weather turns. **Flake Yard Supper** brings the whole island to one long table. Storms come in from the east; the
beach after a blow is full of finds. The tavern is busier in the evenings.

**Hard Winter — The Lock.** The harbour freezes in. You walk out on the ice to jig for smelt at night from a little
shack, cut pond ice for the ice house, and build pots, gangions and buoys for spring in the warm shed. Days are
spent at the stove, the tavern, Eileen's evening class and the post office. The storms are watched from the light.
**The Light Walk** carries lanterns out to Alban's tower on the longest night. Then the ice cracks, and it starts again.

---

## 8. Art needs

Look rules for every item: one **¾ top-down** view; **PPU 32, 1 unit = 1 m, 32 × 32 tiles**; buildings square to
the grid; the **22-colour North Atlantic ramp**, same palette and scale as the Village buildings; **flat stepped
tones, no dither or dots, no dark outlines, no painted light** (lighting comes from the renderer); **St Peters
signs and lamps are rustic** (painted boards, warm oil lamps, no neon); string lights may hang anywhere.

| Need | For | Exists | Coming (open PR) | Missing |
|---|---|---|---|---|
| Tavern exterior, flat and bar furniture | Lantern Night, the flat | — | #1663, #1688 | tavern games: darts board, card table, a fiddle corner |
| Light station interiors | the Light Walk, Alban | tower, keeper's house, shed exteriors | #1667 | fog bell states, paint states |
| Home furniture | decorating | bed, chair, dresser, sea chest, table | flat-tone redraws merged | settee, rugs, shelves, lamps, pictures, curtains, stairs, wardrobe, woodstove, rocking chair, kitchen dresser |
| Home rooms | room-by-room homes | 11 room sheets (8 houses + uppers, Ginny) | — | camper interior **[editor]**, mud room, cellar, workshop room |
| Farm | garden, field | 4 crops in data | — | tilled soil, 4–11 crops × 4 growth stages, seed packets, watering can, hoe |
| Animals | hens, later goat | `dogBowl` prop only | — | coop, hens (walk, peck, sit), eggs, dog, cat |
| Workshop | pots, buoys | trap stacks, buoy marks (#1686) | #1686 | workbench, pot frame states, buoy paint rack |
| Salting and smoking | flake, smokehouse | flakes (props) | — | fish on flakes in drying states, salt barrel, splitting table, smokehouse building |
| Forage | berries, shore | 3 berry plants (visual), Irishmoss/Musselbed/Oysterreef terrain | — | picked/unpicked states, fiddlehead, dulse, rose hip, mushroom, ~20 find icons |
| Island days | calendar | bunting, flagpole | — | long tables, lantern strings, race buoys, stage, skating pond edge |
| Winter | the Lock | 23 tree snow overlays, 5 autumn trees | — | sea ice, ice hole and shack, snow on roofs and ground for Village buildings, frozen pond |
| Spring | Breakup | none | — | spring tree variants, blossom (apple, cherry), spring shore growth |
| Night | evenings | `_emit` maps on 9 Village buildings | NMC night windows #1690 (other region) | `_emit` for the 5 working buildings, 3 Ginny outbuildings and the light station beam glass |
| NPCs | people | 9 iso villager sets; outfits | #1685 outfits; #1662 idle clips | tavern keeper, Odile, Alban if not covered **[editor]**; children at play animations |
| Signs | reading the island | blank fascias by design (words from data) | — | notice board with pinned cards, calendar prop, catalogue book |
| Fuel and freight | island fuel | jerry can and drum carriers (data) | — | fuel shed, hand pump, freight boat (could reuse a fleet hull) |

---

## 9. Phase check

Everything proposed as **M2** fits the roadmap's M2 ("NPC routines + relationships", "housing: cottage refit +
decor/Comfort + storage", "first processing facilities", "weather/winter wave", "St Peters opening"). The items
marked **M3** need staff, lots or building phases (M3-27/28/29/30) and are **logged, not to be built now**.
Nothing here needs the offshore or freight tiers.

---

## 10. Proposed order of work

> **Corrected 2026-12-05.** The first draft called the six half-built items cheap. A local check by the
> coordinator found that none is. The corrected readings are below, and the waves now follow the owner's ruling
> that **the player's home is the next big piece after the deckhand work**.

**The six half-built items, as checked:**

| Item | What exists | What is missing | Corrected size | When |
|---|---|---|---|---|
| Mussels and oysters (M3-16a) | **being built now:** four beds on the south-west ledge, bare at low water | pick counts are kept for the play session only, not saved | S | now; a save follow-up after; beds show with the existing seaweed art for now |
| Benches (SPD-01) | sitting for one seat type | a sitting pose; the other seat types | M | waits for the pose |
| Special orders | the order book, 6 lines | a counter page and pick-up; 3 of the 6 lines retire under the bait ruling (#1573) | M | after #1573 |
| Clothes rack (in SPD-12) | rack data | a try-on page, a rack picture, worn garment art | M (plus art) | with the clothing work (CW-04) |
| Notice board (SPD-02) | a prop | a requests system | M (a new system) | wave 4 |
| Farm plots (SPD-06) | a villager's fixed rotation | player verbs; saved crops | **L (a new system with a save change)** | next milestone, inside the homestead wave |

| Wave | What | Why in this place | Items |
|---|---|---|---|
| **1. Shore picking, carrying, and island supply** | mussels and oysters (being built now), then saving pick counts; the carry rules for island containers (§10.1), now that a tool and a bucket go together; gas on the store shelf; a buyer for every catch; berry forage | picking is under way; full buckets, sacks and crates need their carry rules before more catch types and the homestead add more containers; supply gaps block the "never have to leave" test | M3-16a, SPD-29, SPD-13, SPD-07 |
| **2. The homestead** (after the deckhand work, by ruling) | camper, saltbox interior, room model, decorating, the catalogue (with mainland orders, ruled yes), the kitchen garden (next milestone), hens, the flake, the shed | the owner's next big piece; the long game needs a home to grow | SPD-08, -09, -10, -11, -12, -06, -17, -14, -15 |
| **3. The people** | days for the 7 Def-only islanders and the keeper; dialogue depth; personal stories | P3 is the canon's heart; the outfits are already coming | SPD-04, -05, -19, -20 |
| **4. The year** | event system, island days and Lantern Night (names to choose), rainy days, winter verbs, the notice board, mail | gives every season its reason | SPD-23, -24, -26, -27, -02, -03 |
| **5. Long goals** | Rose's list (ruled yes), the fuel shed with drum diesel (ruled yes), the deeper berth (later, earned), boat upkeep, collections, secrets | the years test | SPD-21, -28, -18, -16, -22, -25 |
| **as blockers clear** | benches (after the sitting pose), special orders (after #1573), clothes rack (after the try-on page and garment art) | each waits on another piece of work | SPD-01, special orders, SPD-12 rack |
| **later (M3)** | cannery restart, home extension, own lot, mussel lease, island staff | needs M3 systems | M3-16, M3-27–30 |

---

### 10.1 Which island containers should be liftable and two-handed (suggestion)

**Since Round 9 (2026-12-05)** the player can carry a tool in one hand and a bucket in the other. "Needs both
hands" exists as data (`Player/CarryMath.cs` `NeedsBothHands`, `HandSlots.CanTake(..., needsBothHands)`), but no
container uses it yet; today every container is taken with `needsBothHands: false`
(`Player/CarryHands.cs:489`). The suggestion below follows one plain rule:

- **One hand:** it has a single handle or bail, and full it weighs about 12 kg or less.
- **Two hands:** it has no single handle, it is wider than the body, or full it weighs more than about 12 kg. The
  player walks more slowly with it and can't hold a tool at the same time.
- **Not liftable:** full it weighs more than about 40 kg. It is rolled, pushed, or moved by cart, quad or tractor.

The 12 kg and 40 kg thresholds are placeholders. They should be owner-tunable in `GameConfig` (rule 6), not coded.
Masses come from the carrier Defs in `Data/Resources/IslandSupply/Carriers/` where one exists. Others are
estimates **[to measure]**.

| Container | Exists? | Full mass (about) | Suggestion | Why |
|---|---|---|---|---|
| Clam bucket (`HandPail` carrier, 8 kg rated; the in-game word is **bucket**) | yes | 8–9 kg | **liftable, one hand** | a bail handle; leaves the shovel hand free (the Round 9 pairing) |
| Shellfish basket (oysters) | yes (catalog) | ~8 kg | **liftable, one hand** | a handle; pairs with the tongs |
| Mussel sack | yes (catalog) | 10 kg half, ~20 kg full | **liftable; one hand up to half full, two hands when full** | the first container whose rule depends on its fill. If a fill-based rule is too much, make it **two hands** |
| Shopping bag | yes | ≤ 8 kg | **liftable, one hand** | as today |
| Rucksack | yes | ≤ 15 kg | **worn, frees both hands** | on the back, not in a hand |
| Jerry can, 20 L gas | yes (`JerryCan20`, ~17 kg full) | 17 kg | **liftable, one hand, slower walk** | a real can has one handle and is carried one-handed. It stays an exception to the 12 kg rule, so name it in data |
| Jerry can, 25 L | yes (`jerry_s25_*`) | ~21 kg | **liftable, two hands** | over the line |
| Fish tote or catch box (deck catch) | coming (#1686 deck catch) | 20–30 kg | **liftable, two hands** | no single handle; the wharf-to-store carry |
| Lobster crate | coming (#1686) | 25–35 kg | **liftable, two hands** | a slatted crate gripped at both ends |
| Lobster pot (trap), empty | yes (traps) | 15–25 kg dry, more wet | **liftable, two hands, one at a time** | bulky; makes stacking pots on the wharf a real chore (P4: later a hand or a cart does it) |
| Ice chest / cooler with catch | in store as a shelf; as a carry it is new | 20–30 kg | **liftable, two hands** | handle at each end |
| Grocery box (island supply) | yes (supply good) | 10–15 kg | **liftable, two hands** | a cardboard box has no handle |
| Bag of salt, flour or potatoes (20 kg) | new | 20 kg | **liftable, two hands** | for the flake, the kitchen and the garden |
| Buoy and coil of line | partly (buoy marks) | 2–5 kg | **liftable, one hand** | gear for the shed and the boat |
| Watering can / garden bucket | new | 8–10 kg | **liftable, one hand** | the kitchen garden (next milestone) |
| Egg basket | new | ~2 kg | **liftable, one hand** | hens (SPD-17) |
| Armful of firewood | new | ~12 kg | **liftable, two hands** | winter stove |
| Bait or salt barrel | prop (`prop.stp_bait_salt`) | 60–100 kg | **not liftable** (rolled, or by hand cart) | too heavy |
| Drum, 205 L diesel | yes (`Drum205`, ~190 kg) | 190 kg | **not liftable**: rolled a short way, or moved by cart, quad or tractor | the island fuel shed (ruled yes) |
| Hand cart / garden wagon | yes (70–80 kg loads) | — | **pushed with both hands**; not lifted | the step up from carrying (P2, P4) |

**Proposed:** SPD-29 (§11) sets these as data. It changes no code beyond reading the flag the containers already
pass.

## 11. Proposed backlog items (ready to copy into `backlog/backlog.md`)

> The prefix `SPD` (St Peters Depth) is a proposal; the coordinator may renumber. None of these exist in
> `backlog/` yet.

| ID | Title | Owner | What | Acceptance | Pillar | MS | Size |
|---|---|---|---|---|---|---|---|
| SPD-01 | Sit on island benches and chairs | gameplay-systems + art-director | Needs a sitting pose first; then extend `SitPoint` beyond its one seat type to every St Peters bench and chair | Player can sit on all 11 benches and 13 chairs with a sitting pose; time passes at the hourly rate while sitting; a seated NPC nearby may say a line | P3 | M2 (after the pose) | M |
| SPD-02 | The square's notice board takes requests | world-content + ui-ux | A new requests system: the board shows 1–3 requests from islanders (bring X by day Y); data-driven `RequestDef`; reward coin + friendship | Requests are Defs; deterministic from seed + day; board readable on interact; completing one pays and records friendship; save holds open requests | P3 | M2 | M |
| SPD-03 | Rose's mail | world-content + ui-ux | Letters delivered to the player's home mailbox: thanks, recipes, island-day invites, catalogue deliveries | `LetterDef` data; mailbox interact reads them; letters triggered by flags/friendship/date; save holds read state | P3 | M2 | M |
| SPD-04 | Give every islander a day | world-content | Routines for Theresa, Angus, Dougie, Rene, Paul, Monique (shore), Lucie, Sam and the tavern keeper (village plan V2) | Each has a `RoutineDef` keyed to clock and weekday; all reach their stations on the lane tree; `StPetersInhabitantsTests` premise updated | P3 | M2 | M |
| SPD-05 | Seasonal and weather dialogue for islanders | world-content | ~40 lines each by year 1 across season, weather, time and stage | Lines are data; selection is deterministic; content-validation passes | P3 | M2 | L |
| SPD-06 | Work Ginny's kitchen plot | gameplay-systems + economy-sim | A new system: today `FarmService` runs only a villager's fixed rotation. Place `GinnyKitchenPlot`; player verbs dig, sow, water, weed, harvest; crops saved (a save change, lead-architect sign-off) | Crops grow by day tick; season limits respected; produce is a sellable/cookable item; crops saved with a migration | P2, P4 | next milestone (owner, 2026-12-05) | L |
| SPD-07 | Shore and barren forage by season | gameplay-systems + world-content | Harvest fields on the berry `Plants5` assets; new forage Defs (fiddleheads, dulse, rose hips, mushrooms) | Forage regrows on a deterministic schedule; season and tide gated; items sell and cook | P1, P3 | M2 | M |
| SPD-08 | The camper is a home | world-content + economy-sim | Finish `camper-home-plan.md` slices 1–6 | Deed, storage, bed sets the respawn/save point; plan's own acceptance | P2 | M2 | M |
| SPD-09 | Move into the red saltbox | world-content | Interior from the existing room sheet; Rose's move per the HomeDef | Buying it opens a furnished-basic interior; Rose's routine moves; saved | P2, P3 | M2 | M |
| SPD-10 | A home is rooms | world-content + ui-ux | A room model (kitchen, wash, bed, sitting, mud room, workshop, cellar) that sets what a home can hold and its comfort | Room types are data; each home lists its rooms; comfort sums per room | P2 | M2 | M |
| SPD-11 | Furnish and decorate (M2-26) | gameplay-systems + ui-ux | Place, turn and move furniture on the metric grid in a home you own | Placement saved; collisions honoured; comfort updates; no per-frame allocations | P2, P3 | M2 | L |
| SPD-12 | The store's catalogue | economy-sim (+ ui-ux, art-pipeline for the rack) | Order furniture, clothing, pots and mainland goods (boat hardware, the outboard, instruments) from Marguerite; delivered days later on the supply run, dearer than buying in Nine Mile Creek (ruled yes 2026-12-05). The clothes rack needs a try-on page, a rack picture and worn garment art | Catalogue rows are data; delivery day deterministic from the supply schedule; island price above the NMC price; delivered goods appear at the store or home | P2, P3 | M2 | M (rack: + art) |
| SPD-13 | A buyer and a supply for every island need | economy-sim | Crab buyer; jerry-can gas on the store shelf (living-economy slice 2); later the fuel shed with drum diesel, limited and dearer, restocked by the supply boat (ruled yes 2026-12-05) | Every catch type has an island buyer; gas buyable at the store with stock that follows the back room; diesel stock limited and priced above NMC | P2 | M2 | M |
| SPD-14 | Salt fish on the flake (M2-22, island first) | economy-sim | Split, salt, dry cod on the flake yard; weather affects drying | Drying is a pure function of time + weather; salt fish keeps and sells higher; rain sets it back | P1, P2, P4 | M2 | M |
| SPD-15 | The shed becomes a workshop | gameplay-systems | Mend and build pots, buoys, gangions; paint your buoy colours | Recipes are data; built pots work as bought ones; winter is the natural season | P2, P4 | M2 | M |
| SPD-16 | Beachcombing and finds | gameplay-systems + world-content | A wrack line after storms and on spring lows; ~20 finds; a Finds page; Eileen's shelf | Finds deterministic from seed + date + weather; page fills; giving a find to Eileen shows it on the shelf | P1, P3 | M2 | M |
| SPD-17 | Hens on the homestead | gameplay-systems + economy-sim | A coop; feed; eggs daily. Hens first; a dog as a companion later; no larger animals yet (owner, 2026-12-05) | Hens are Defs; egg output deterministic; neglect lowers output, never kills | P2, P3 | M2 | M |
| SPD-18 | Boat upkeep on the slip | gameplay-systems | Scrape, paint, caulk; condition from groundings (with M2-01/03) | Condition is saved; upkeep restores it; poor condition raises leak risk gently | P1, P5 | M2 | M |
| SPD-19 | Recipes learned from islanders | world-content | One recipe per islander at Friend | RecipeDefs gated by relationship stage; given in a line or a letter | P3 | M2 | S |
| SPD-20 | Personal stories | world-content | Three short in-world scenes per islander at Acquaintance, Friend and Close | Stories are data; triggered by stage + place + time; no portraits; flags saved | P3 | M2 | L |
| SPD-21 | Rose's list (placeholder name: the Mending List; ruled yes 2026-12-05) | world-content + economy-sim | Rose's list at the post office: footbridge, fog bell, wharf stage, hall roof, fuel shed, later the deeper berth; the cannery is the big later one (M3) | Each item asks coin + goods + a day's work; completing it changes the scene state and a routine; saved | P2, P3, P4 | M2 | L |
| SPD-22 | Island CAUGHT list and milestones | ui-ux + world-content | Island species by season, size records, completion rewards | Notebook page from catch records; rewards are data | P1, P2 | M2 | S |
| SPD-23 | An island-day event system | lead-architect + world-content | A dated event that overrides routines and dresses a place | Core contract; event dates from the calendar; routines yield; deterministic | P3 | M2 | M |
| SPD-24 | Four island days and Lantern Night | world-content | Four gatherings and a weekly evening at The Dory & Lantern (ruled yes 2026-12-05); placeholder names, with three candidates each in §3.7, for the owner to choose | Each is an `EventDef`; each has one small activity; NPCs attend | P1, P3 | M2 | L |
| SPD-25 | Island secrets | world-content | Whelps sea cave at spring low, cannery cellar, a bottle-note chain, a wreck the storms uncover | Each gated by tide/season/weather; deterministic | P1, P5 | M2 | M |
| SPD-26 | Things to do on a rainy day | world-content + gameplay-systems | Eileen's evening class (Knowledge entries), rain-only finds and bites, tavern by day | Rain changes at least 5 activities | P1, P3 | M2 | M |
| SPD-27 | The Lock on St Peters | gameplay-systems + world-content | Sea ice in the harbour, ice fishing site (M2-47), pond ice harvest | Ice from season + weather, never saved; island ice fishing playable | P1, P4, P5 | M2 | L |
| SPD-28 | Deeper island berth for a Cape Islander | gameplay-systems + world-content | Ruled yes, later and earned (2026-12-05): a restoration goal on Rose's list, not a starting feature; a float or dredged berth so a T2 hull can live at St Peters | Berth survey passes for the T2 draught at lowest water | P2 | M2 | M |
| SPD-29 | Carry rules for island containers | gameplay-systems | Mark each island container one-hand, two-hand or not liftable (§10.1), with the thresholds in `GameConfig`; hand containers pass their own `needsBothHands` instead of `false` | A full mussel sack, crate, tote, pot, cooler or grocery box takes both hands and refuses a held tool with "That one needs both hands."; a bucket and a shovel still go together; drums and barrels can't be lifted; thresholds are tunable, not literals | P4, P5 | M2 | S |

---

## 12. The owner's answers (2026-12-05)

The eight questions of the first draft were answered on 2026-12-05 (relayed by the coordinator,
`docs/handoffs/art-session-answers-2026-12-05.md` Round 8, on branch `docs/art-session-answers`). They are
written into the sections above.

| # | Question | Answer | Where it lands |
|---|---|---|---|
| 1 | May the island store order goods sold in Nine Mile Creek only? | **Yes.** Delivered days later on the supply run, dearer than buying there. The mainland stays the fast, cheap route. | §6, SPD-12 |
| 2 | A deeper island berth for a Cape Islander? | **Yes, later and earned:** an island restoration goal, not a starting feature. | §3.5, SPD-28 |
| 3 | Four island gatherings and a weekly tavern evening? | **Yes.** Names not decided: placeholders kept, three candidates each. | §3.7, SPD-24 |
| 4 | Animals? | **Hens first. A dog as a companion later. No larger animals yet.** | §3.1, SPD-17 |
| 5 | Diesel on the island? | **Yes:** by drum to an island fuel shed, limited and dearer, restocked by the supply boat. | §3.5, §6, SPD-13 |
| 6 | Rose's list to restore buildings? | **Yes.** The cannery is the big later one. | §3.5, SPD-21 |
| 7 | Courtship? | **Decided later. Do not plan it.** | §3.4 |
| 8 | Kitchen garden phase? | **Yes, the next milestone.** | §3.1, SPD-06 |

**Also decided:** the player's home is the next big piece after the deckhand work (the order of work in §10
follows this).

**Still open for the owner:**
- the names of the four gatherings, the weekly evening and Rose's list (candidates in §3.7);
- which milestone label "the next milestone" maps to in `docs/roadmap.md` for the kitchen garden (this document
  tags the rest of the island work M2).

---

*Sources:* `docs/vision-and-pillars.md`; `docs/roadmap.md`; `backlog/backlog.md`, `building-lifecycle-gameplay.md`,
`birds-and-photography.md`; `docs/design/st-peters-village-plan.md`, `st-peters-living-economy.md`,
`progression-and-housing.md`, `npcs-and-routines.md`, `land-crafting-and-interiors.md`, `fishing-methods.md`,
`time-tides-weather.md`, `art-and-audio-bible.md`; `docs/world/camper-home-plan.md`,
`kitchens-bathrooms-placement-plan.md`, `st-peters-berth-depth-audit.md`; `docs/art/asset-manifest.md`,
`home-furniture-audit.md`, `outdoor-prop-audit.md`; `Assets/_Project/Data/**`; `Assets/_Project/Code/**`;
`Assets/_Project/Scenes/StPeters.unity` (grepped); open pull requests as of 2026-12-05.
