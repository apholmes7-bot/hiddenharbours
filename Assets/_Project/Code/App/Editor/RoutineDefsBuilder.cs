#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.World;               // NpcDef, RoutineDef, RoutineEntry, RoutineActivity

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>WHO DOES WHAT, AND WHEN — THE OWNER'S TO VETO.</b> Authors one <see cref="RoutineDef"/> asset per
    /// St Peters villager from the table below and wires each to its <see cref="NpcDef"/>, the same shape
    /// (and for the same reason) as <see cref="CharacterBuildsBuilder.CastMapping"/>: the mapping lives in
    /// code so it can be reviewed as an argument, and the ASSETS are what the game reads and what the owner
    /// edits. Changing who keeps the post office is then a one-line edit in an inspector, and this file is
    /// the record of what it was before.
    ///
    /// <para><b>⚠️ IT DOES NOT OVERWRITE BY DEFAULT, AND IT SAYS WHICH.</b> <see cref="Build"/> creates
    /// only the assets that are ABSENT and reports the ones it left alone, because the moment the owner
    /// retimes somebody's day the asset is the truth and this table is history. A builder that
    /// silently reasserted this table would undo his tuning and report success —
    /// <c>LoadOrCreate</c>'s standing trap. <see cref="Rewrite"/> is the deliberate, separate,
    /// confirmed way to throw that away.</para>
    ///
    /// <para><b>The village is designed to OVERLAP.</b> The times below are chosen so the island has
    /// moments rather than five independent clocks: THREE customers at the store counter just after noon
    /// while the storekeeper is behind it, two men out of one cottage door an hour apart at dawn, four
    /// neighbours on the green in the evening, and the schoolteacher out at the head of the flats at sunset. Each is a consequence of
    /// two rows in this table and nothing else — no scripting, no events.</para>
    /// </summary>
    public static class RoutineDefsBuilder
    {
        const string MenuBuild = "Hidden Harbours/World/Build St Peters Routines (create missing)";
        const string MenuRewrite = "Hidden Harbours/World/Rewrite St Peters Routines (discards owner edits)";
        const string RoutinesFolder = "Assets/_Project/Data/Routines";
        const string DataNpcs = "Assets/_Project/Data/NPCs";

        // Shorthand so a day reads as a table rather than as constructor noise.
        const string ActivitiesFolder = "Assets/_Project/Data/NPCs/Activities";

        // The seats in the tavern, by what is done there (Data/NPCs/Activities).
        const string Booth = "BoothSeatActivity";
        // The stools at the two round tables (since the stage took the booths' wall).
        const string RoundTable = "RoundTableSeatActivity";
        // Stood at the bar (the tavern-life clips: lean, drink, talk, listen, laugh), and the keeper's round behind it.
        const string BarCustomer = "BarCustomerActivity";
        const string BarKeeper = "BarKeeperActivity";
        // The keeper's turns at the kitchen stove.
        const string StoveKeeper = "StoveKeeperActivity";
        // The clam digger at work on the flats: the beach clam dig's own clip and tool (BeachClamDig's WorkState and
        // HeldProp). Since 2026-12-20 the work shows what it makes: he fetches his bucket from beside his barrel, digs,
        // lifts a clam out and puts it in the bucket beside him, again and again, and at his hour carries the bucket
        // up to the barrel, tips the clams in and leaves it there (his Wednesday afternoon names the same work).
        const string FlatsDig = "FlatsDigBucketActivity";
        const string WharfSplitting = "WharfSplittingActivity";
        // His father beside him for part of the afternoon tide (2026-12-20, the director chose Raymond): he brings the
        // farmhouse's own bucket down, sets it beside him at his spot two strides east of Junior's, digs toward his son,
        // lifts each clam into it, and at his hour carries it home up the hill for the supper.
        const string FlatsDigBeside = "FlatsDigBesideActivity";
        // The band's parts (tavern_band.st_peters): each spot is measured from the stage's station on the north
        // wall, the station every band block names. The band strikes up at half past nine and plays until eleven
        // (tavern_band.st_peters' PlaysFromHour and PlaysUntilHour). Five players: the tin whistle is back (Eileen,
        // 2026-12-15); the upright bass is heard in the music, never seen.
        public const float BandHour = 21.5f;

        /// <summary>Game minutes Rose is in through the tavern door before the band's hour. She and Ginny both come in
        /// from outside for half past nine, and with their jitters (6 and 3 minutes) they could reach the door in the
        /// same second and walk through each other on the step. Rose, from the green next door, can always be early;
        /// Ginny, on the long road from her plot, cannot. 12 keeps Rose in before Ginny's earliest.</summary>
        public const float RoseEarlyForTheBand = 12f;
        /// <summary>When the band stops and the players and the door table's two go home: early enough that the
        /// longest walk home is done before midnight (Basil's used to be, to the sage cottage; since 2026-12-15 he
        /// lives two doors west of the tavern). Public: visitors from another
        /// region leave with the audience, and their content test reads this hour.</summary>
        public const float BandStopsHour = 23f;
        const string BandStage = StPetersRoutines.StationTavernStage;
        const string BandFiddle = "BandFiddle", BandAccordion = "BandAccordion", BandGuitar = "BandGuitar",
                     BandBodhran = "BandBodhran", BandWhistle = "BandWhistle";
        // The floor's second couple (tavern_band.st_peters' dance spots, DanceCoupleBLead and DanceCoupleBFollow) is
        // not danced: Eileen, its lead, plays the whistle, and Marguerite stays at the door table and listens.

        /// <summary>The storekeeper's board turns, by her own hand (2026-12-19): to OPEN as she comes out in the
        /// morning, to CLOSED at the store's closing hour.</summary>
        const string StoreBoardOpen = "StoreBoardOpenActivity", StoreBoardClose = "StoreBoardCloseActivity";

        /// <summary>Opening and closing acted out (2026-12-20): in the morning she turns the board to OPEN and carries
        /// the outdoor goods out one at a time; at closing she is busy along the front, turns the board to CLOSED at
        /// half past five, and carries the goods in. Between, she tends her counter.</summary>
        const string StoreOpenUp = "StoreOpenUpActivity", StoreCloseUp = "StoreCloseUpActivity",
                     StoreCounterTending = "StoreCounterTendingActivity";

        /// <summary>Game minutes she spends opening up (the board, then three goods carried out): the sequence's own
        /// walking and lifting is ~23 game minutes, and the two 5-minute day jitters can shorten the window by ten.</summary>
        public const float StoreOpenUpMinutes = 36f;

        /// <summary>Game minutes before half past five she comes out along the front to straighten the goods, so she is
        /// busy, not standing, until she turns the board. She still leaves for the green at its old hour (half past five
        /// and <see cref="StoreBoardMinutes"/>), so the board turns about seven game minutes before half past five: the
        /// walk to it, the turn, and the three goods carried in, each its own trip, take ~18.6 game minutes.</summary>
        public const float StoreTidyMinutes = 36f;


        /// <summary>The hour the general store shuts (the later 2026-12-15 ruling: half past five, so the tavern
        /// evening can start earlier). The same as its front's and its shelves' ClosesHour; a content test holds the
        /// three together. She reaches the board at this hour (arrive-by) and turns it.</summary>
        public const float StoreShutsHour = 17.5f;

        /// <summary>Game minutes after half past five she (and Fernand) leave for the green: the hour her evening was
        /// built on (the fire on the sand, the tavern), kept when her closing came to be acted out (2026-12-20).</summary>
        public const float StoreBoardMinutes = 12f;

        /// <summary>The hour she is at her counter after turning the board to OPEN.</summary>
        const float StoreServesFromHour = 7f + StoreOpenUpMinutes / 60f;

        static RoutineEntry At(float hour, string station, RoutineActivity activity, string why,
                               string doingAsset = null, bool arriveBy = false, bool uninterruptible = false,
                               float earlyMinutes = 0f) =>
            new RoutineEntry
            {
                StartHour = hour, StationId = station, Activity = activity, Why = why,
                ArriveByStartHour = arriveBy, Uninterruptible = uninterruptible, EarlyMinutes = earlyMinutes,
                // What they do there, by the activity asset's name under Data/NPCs/Activities (or nothing).
                Doing = string.IsNullOrEmpty(doingAsset)
                    ? null
                    : AssetDatabase.LoadAssetAtPath<NpcActivityDef>($"{ActivitiesFolder}/{doingAsset}.asset"),
            };

        const string BigPotSeat = "BigPotSeatActivity", BigPotRange = "BigPotRangeActivity", BigPotCounter = "StoreCounterTendingActivity";

        /// <summary>The day The Big Pot is shut (<see cref="CafeDef"/>'s closed weekday): what these people did before it opened.</summary>
        static RoutineWeeklyDay Monday(string why, params RoutineEntry[] blocks) =>
            new RoutineWeeklyDay { Weekday = Weekday.Monday, Why = why, Entries = blocks };

        /// <summary>One villager's authored day: which NpcDef, the id, how fast they walk, and the blocks.</summary>
        public readonly struct Day
        {
            public readonly string NpcAsset;
            public readonly string RoutineId;
            public readonly float WalkSpeed;
            public readonly float JitterMinutes;
            public readonly string Why;
            public readonly RoutineEntry[] Blocks;
            /// <summary>The weekdays that differ, or none.</summary>
            public readonly RoutineWeeklyDay[] Weekly;

            public Day(string npcAsset, string routineId, float walkSpeed, float jitterMinutes,
                       string why, RoutineEntry[] blocks, params RoutineWeeklyDay[] weekly)
            {
                Weekly = weekly;
                NpcAsset = npcAsset; RoutineId = routineId; WalkSpeed = walkSpeed;
                JitterMinutes = jitterMinutes; Why = why; Blocks = blocks;
            }
        }

        /// <summary>
        /// <b>THE ROSTER.</b> Six days: the island's five named inhabitants (§7.1's cast, placed since
        /// #354) and Aunt Ginny, whose day is deliberately the smallest one on the island — see her entry.
        ///
        /// <para>Walking speeds differ per person because they should: an old skipper and a young clam
        /// digger do not cross the green at the same pace, and the number is what decides how much of the
        /// day is spent walking. At the pinned 1800 s day one game hour is 75 real seconds, so 1.15 m/s
        /// covers ~86 m of island per game hour.</para>
        /// </summary>
        public static IReadOnlyList<Day> Roster => new[]
        {
            // -----------------------------------------------------------------------------------------
            new Day("RoseMacIsaac", "routine.rose_macisaac", walkSpeed: 1.20f, jitterMinutes: 6f,
                    why: "the neighbour on the green keeps the POST OFFICE — the one public building on " +
                         "this island with a door and nobody behind it. ⚠️ OWNER: this is the assignment " +
                         "most worth vetoing (she wears a fish-plant cutter's apron, not a postmistress's); " +
                         "the alternative is that she works the wharf and the post office stays dark",
                    new[]
                    {
                        At(7.00f, StPetersRoutines.StationSaltboxDooryard, RoutineActivity.Home,
                           "out on her own step with the tea — the first face you meet crossing the green"),
                        At(8.50f, StPetersRoutines.StationPostOfficeCounter, RoutineActivity.Work,
                           "up the lane and INSIDE the post office: you watch her go in the door you can " +
                           "see, and she is behind the counter if you follow her"),
                        At(12.50f, StPetersRoutines.StationStoreCustomerA, RoutineActivity.Errand,
                           "her dinner from the store — and the reason the counter has a queue at noon"),
                        At(14.00f, StPetersRoutines.StationPostOfficeCounter, RoutineActivity.Work,
                           "back behind the counter for the afternoon"),
                        At(18.00f, StPetersRoutines.StationGreenA, RoutineActivity.Recreation,
                           "the green in the evening — the half of the day the village is a place to be IN"),
                        At(BandHour, BandStage, RoutineActivity.Recreation,
                           "off the green and into the tavern for the last of the evening, up onto the stage with her fiddle for the band",
                           BandFiddle, arriveBy: true, earlyMinutes: RoseEarlyForTheBand),
                        At(BandStopsHour, StPetersRoutines.StationHomeSaltbox, RoutineActivity.Home,
                           "in through her own door for the night"),
                    }),

            // -----------------------------------------------------------------------------------------
            new Day("MargueriteLeBlanc", "routine.marguerite_leblanc", walkSpeed: 1.10f, jitterMinutes: 5f,
                    why: "the storekeeper LIVES OVER HER SHOP, which is why the shop is dark at night by " +
                         "the same data that draws her asleep (§2.5's own promise, made literal) and why " +
                         "the island's four houses stretch to five people",
                    new[]
                    {
                        At(7.00f, StPetersRoutines.StationStoreCounter, RoutineActivity.Work,
                           "out of her own door to the board by the step, and she turns it to OPEN — she opens before " +
                           "anyone is up — then carries the goods out one at a time and sets them along the front",
                           StoreOpenUp, uninterruptible: true),
                        At(StoreServesFromHour, StPetersRoutines.StationStoreCounter, RoutineActivity.Work,
                           "at her counter under the awning", StoreCounterTending),
                        At(13.00f, StPetersRoutines.StationPostOfficeDoor, RoutineActivity.Errand,
                           "up the lane with the day's mail. She crosses Rose coming the other way, which " +
                           "is a moment neither of them was scripted into"),
                        At(14.50f, StPetersRoutines.StationStoreCounter, RoutineActivity.Work,
                           "back at her counter", StoreCounterTending),
                        At(StoreShutsHour - StoreTidyMinutes / 60f, StPetersRoutines.StationStoreCounter,
                           RoutineActivity.Work,
                           "out along the front, straightening the goods, until near half past five: then to the board, " +
                           "she turns it to CLOSED, and carries the goods in one at a time, done in time for the green",
                           StoreCloseUp,
                           arriveBy: true, uninterruptible: true),
                        At(StoreShutsHour + StoreBoardMinutes / 60f, StPetersRoutines.StationGreenC,
                           RoutineActivity.Recreation, "shut up, she comes down to the green"),
                        At(20.47f, StPetersRoutines.StationTavernTableA, RoutineActivity.Recreation,
                           "her talk on the green done, across the road to the tavern, and she sits at the round table by " +
                           "the door until the band strikes up", RoundTable, arriveBy: true),
                        At(BandHour, StPetersRoutines.StationTavernTableA, RoutineActivity.Recreation,
                           "she stays at the door table when the band strikes up, Eileen gone up to the stage with her " +
                           "whistle, and listens, tapping along, until it stops", RoundTable, arriveBy: true),
                        At(BandStopsHour, StPetersRoutines.StationHomeStore, RoutineActivity.Home,
                           "in, upstairs, and the storefront goes dark"),
                    }),

            // -----------------------------------------------------------------------------------------
            new Day("EileenDoiron", "routine.eileen_doiron", walkSpeed: 1.05f, jitterMinutes: 4f,
                    why: "the schoolteacher BOARDS at the white farmhouse — the biggest house on the " +
                         "island and the only floor that seats four — and teaches inside the schoolhouse, " +
                         "which is what makes a one-room school read as one",
                    new[]
                    {
                        At(7.50f, StPetersRoutines.StationFarmhouseDooryard, RoutineActivity.Home,
                           "out on the farmhouse step before school"),
                        At(8.25f, StPetersRoutines.StationSchoolDesk, RoutineActivity.Work,
                           "down the lane and in — the schoolhouse door faces the green, so you see it open"),
                        At(12.25f, StPetersRoutines.StationTavernTableB, RoutineActivity.Errand,
                           "her dinner hour in the tavern, the one place open at noon with a table to sit at",
                           RoundTable),
                        At(13.25f, StPetersRoutines.StationSchoolDesk, RoutineActivity.Work,
                           "afternoon lessons"),
                        At(16.50f, StPetersRoutines.StationFlatsLookout, RoutineActivity.Recreation,
                           "out the painted dirt path west to the head of the flats: the sun goes down " +
                           "over the bar, and this is the only place on the island you can watch it"),
                        At(19.75f, StPetersRoutines.StationTavernTableB, RoutineActivity.Recreation,
                           "back up the island in the dusk and into the tavern on the way home, and she sits at the round " +
                           "table by the door until the band strikes up", RoundTable, arriveBy: true),
                        At(BandHour, BandStage, RoutineActivity.Recreation,
                           "up from the door table when the band strikes up, and onto the stage beside Rose with her tin " +
                           "whistle until it stops", BandWhistle, arriveBy: true),
                        At(BandStopsHour, StPetersRoutines.StationHomeFarmhouse, RoutineActivity.Home,
                           "up the lane and in"),
                    }),

            // -----------------------------------------------------------------------------------------
            new Day("JuniorPoirier", "routine.junior_poirier", walkSpeed: 1.35f, jitterMinutes: 7f,
                    why: "the clam digger works the FLATS — the same spot #354 anchored him on — and lives " +
                         "in the sage cottage, the last house before the shore, which is where a man whose " +
                         "work is the beach would live. The youngest legs on the island, so the fastest",
                    new[]
                    {
                        At(6.00f, StPetersRoutines.StationSageDooryard, RoutineActivity.Home,
                           "out early through his own door, alone in the cottage since Basil moved to his own " +
                           "house on the tavern street"),
                        At(6.50f, StPetersRoutines.StationFlatsDig, RoutineActivity.Work,
                           "west on the painted dirt to the head of the flats, and digs", FlatsDig),
                        At(12.00f, StPetersRoutines.StationStoreCustomerB, RoutineActivity.Errand,
                           "the long walk in for his dinner — the middle slot at the counter"),
                        At(14.50f, StPetersRoutines.StationFlatsDig, RoutineActivity.Work,
                           "back out west for the afternoon tide", FlatsDig),
                        At(18.50f, StPetersRoutines.StationGreenD, RoutineActivity.Recreation,
                           "in off the flats to the green"),
                        At(20.25f, StPetersRoutines.StationTavernBarB, RoutineActivity.Recreation,
                           "off the green and into the tavern, stood at the bar by the middle stool, talking " +
                           "to the keeper", BarCustomer, arriveBy: true),
                        At(BandHour, BandStage, RoutineActivity.Recreation,
                           "off the bar and up onto the stage with the guitar when the band strikes up",
                           BandGuitar, arriveBy: true),
                        At(BandStopsHour, StPetersRoutines.StationHomeSageA, RoutineActivity.Home,
                           "in, one side of the doorway lane"),
                    }),

            // -----------------------------------------------------------------------------------------
            new Day("BasilSamson", "routine.basil_samson", walkSpeed: 0.95f, jitterMinutes: 8f,
                    why: "the old skipper WALKS THE LENGTH OF THE ISLAND TWICE A DAY, on the painted dirt " +
                         "path east — which is the same path the player walks out to the dory, so you meet " +
                         "him on it. The slowest walk on the island and the longest: ~234 m each way, " +
                         "about 3.3 game hours, and it is most of what his day is. ⚠️ OWNER: the " +
                         "alternative is a wharf-local day, which needs a building at the wharf that does " +
                         "not exist",
                    new[]
                    {
                        At(5.00f, StPetersRoutines.StationWharfHead, RoutineActivity.Work,
                           "away before anyone, up the wharf from the slip head, watching the water"),
                        At(11.50f, StPetersRoutines.StationSlipHead, RoutineActivity.Work,
                           "down to the shoreward end of the planks — where a boat's line gets taken"),
                        At(12.50f, StPetersRoutines.StationWharfHead, RoutineActivity.Recreation,
                           "back out to the pier head with a rod. He is who is there when you come home " +
                           "under power", doingAsset: "WharfRodActivity"),
                        // Arrive-by: his walk to the tavern is ~218 m at 0.95 m/s, three game hours, so he
                        // leaves the rod at about half past two to be at the bar at half past five.
                        At(17.50f, StPetersRoutines.StationTavernBarA, RoutineActivity.Recreation,
                           "the whole island again in the dusk, and into the tavern at the end of it",
                           BarCustomer, arriveBy: true),
                        At(BandHour, BandStage, RoutineActivity.Recreation,
                           "off the bar and up onto the stage with the accordion when the band strikes up",
                           BandAccordion, arriveBy: true),
                        // Home is his own house on the tavern street since 2026-12-15, ~17 m west of the
                        // tavern's door yard along the road, so he is in well before midnight.
                        At(BandStopsHour, StPetersRoutines.StationHomeBasil, RoutineActivity.Home,
                           "along the road to his own door, two doors west of the tavern, and in"),
                    }),

            // -----------------------------------------------------------------------------------------
            new Day("AuntGinny", "routine.aunt_ginny", walkSpeed: 1.00f, jitterMinutes: 3f,
                    why: "⭐ SHE COMMUTES NOW, AND THE FIRST BLOCK IS LOAD-BEARING. The owner moved Ginny " +
                         "out of the village on 2026-08-16 onto her own plot 85 m east in the woods. She " +
                         "is still the onboarding gate — the first conversation, the met_ginny flag, and " +
                         "the FrontedFeeGrant that stops the clam licence being a soft-lock — so the " +
                         "opening still cannot afford her to be somewhere else on the first morning, and " +
                         "a new game starts at 06:00 (GameClock._startHour) with the player waking beside " +
                         "her. Her HOME moved; her working DAY did not follow it, because moving that is " +
                         "rewriting the opening and the opening is the owner's to rewrite. " +
                         "⚠️ THE 4.50 DEPARTURE IS ARITHMETIC, NOT TASTE: 85.2 m at her 1 m/s is 85 real " +
                         "seconds, and at 1800 s/day a game hour is 75 real seconds — so the walk in costs " +
                         "1.13 GAME HOURS. Leaving at 4.50 puts her on the mark at ~05:38, comfortably " +
                         "before six even with the ±3 min jitter. Move this earlier if the day ever " +
                         "lengthens, and never later. " +
                         "⚠️ SHE HAS THREE BLOCKS, NOT FOUR, for the same reason: a fourth crossing would " +
                         "put her at 2.3 h/day on the road. What was dropped is her 19:00 green_b block, " +
                         "whose own note read 'four metres from her own door' — a sentence the move made " +
                         "false. She is on her own land in the evening instead, which is what makes the " +
                         "plot somewhere you walk out to. " +
                         "⭐ AND SHE HAS AN INSIDE NOW: the new cottage is a village-kit build with a " +
                         "baked room, so 'she keeps her step overnight because she has no inside to go " +
                         "into' is no longer true — the step is a real doorstep in front of a real door. " +
                         "⭐ SINCE 2026-12-31 ALL OF THAT IS HER MONDAY. Tuesday to Sunday she keeps The Big Pot, a short " +
                         "walk down her own footpath: in by half past five, open seven to three, home by five. " +
                         "⚠️ SINCE THE BAND (2026-12-13) SHE WALKS IN AGAIN AT NIGHT: the bodhran is hers, so her " +
                         "evening adds the walk to the tavern and back, two more crossings of 1.13 game hours each. " +
                         "Take her band block out (and give the bodhran to someone nearer) if that is too much road",
                    new[]
                    {
                        At(4.83f, StPetersBigPot.StationRange, RoutineActivity.Work,
                           "down her own path to The Big Pot: the oven lit, the day's bread and the big pot on", BigPotRange),
                        At(7.00f, StPetersBigPot.StationCounter, RoutineActivity.Work,
                           "open: behind the counter for the breakfasts", BigPotCounter, arriveBy: true),
                        At(9.60f, StPetersBigPot.StationRange, RoutineActivity.Work, "the quiet of the morning, the dinner on", BigPotRange),
                        At(11.00f, StPetersBigPot.StationCounter, RoutineActivity.Work, "behind the counter for the dinners", BigPotCounter),
                        At(15.00f, StPetersBigPot.StationSink, RoutineActivity.Work, "shut: the bowls washed and the floor done", BigPotCounter),
                        At(16.50f, StPetersRoutines.StationCottageGarden, RoutineActivity.Work,
                           "home up her path to her own garden, on the cottage's sunny south side, in the last of the light"),
                        At(19.75f, StPetersRoutines.StationCottageStep, RoutineActivity.Home,
                           "in off the garden onto her own step, on her own ground, for the evening"),
                        // Give her the extra quarter hour for the walk through the east junction.
                        // The band starts at its usual hour and she still brings the bodhran.
                        At(BandHour, BandStage, RoutineActivity.Recreation,
                           "the length of the island again with the bodhran, into the tavern and up onto the stage for the band",
                           BandBodhran, arriveBy: true),
                        At(BandStopsHour, StPetersRoutines.StationCottageStep, RoutineActivity.Home,
                           "home along the island to her own step, on her own ground, for the night"),
                    }, Monday("The Big Pot is shut: her old day, on her mark in the village. The first morning is a Monday, so the opening finds her there",
                        At(4.50f, StPetersRoutines.StationGinnyVillageMark, RoutineActivity.Work,
                           "the long walk in off her plot, to be standing on the opening's mark before " +
                           "the day starts — and there through the working day, which is her post"),
                        At(17.00f, StPetersRoutines.StationCottageGarden, RoutineActivity.Work,
                           "home the length of the island to her own garden, on the cottage's sunny " +
                           "south side, in the last of the light"),
                        At(19.75f, StPetersRoutines.StationCottageStep, RoutineActivity.Home,
                           "in off the garden onto her own step, on her own ground, for the evening"),
                        // Give her the extra quarter hour for the walk through the east junction.
                        // The band starts at its usual hour and she still brings the bodhran.
                        At(BandHour, BandStage, RoutineActivity.Recreation,
                           "the length of the island again with the bodhran, into the tavern and up onto the stage for the band",
                           BandBodhran, arriveBy: true),
                        At(BandStopsHour, StPetersRoutines.StationCottageStep, RoutineActivity.Home,
                           "home along the island to her own step, on her own ground, for the night")
                    )),

            // -----------------------------------------------------------------------------------------
            new Day("HubertGaudet", "routine.hubert_gaudet", walkSpeed: 1.10f, jitterMinutes: 3f,
                    why: "the tavern keeper LIVES OVER THE TAVERN (owner 2026-12-03: \"a new resident, create " +
                         "an apartment above it\"). He opens the door at noon and keeps the bar until midnight, " +
                         "then up the backroom stair to bed; his mornings are the island's like anyone's. " +
                         "Since round 8 (owner 2026-12-04: the flat can be visited) his home is really upstairs: " +
                         "his bed, his armchair and his stove are stations on the flat's storey",
                    new[]
                    {
                        At(0.25f, StPetersRoutines.StationTavernFlatBed, RoutineActivity.Home,
                           "the bar shut and swept, through the backroom and up the stair to bed"),
                        At(8.00f, StPetersRoutines.StationTavernFlatArmchair, RoutineActivity.Home,
                           "up with the light: his tea in the armchair by the front window"),
                        At(8.75f, StPetersRoutines.StationStoreCustomerA, RoutineActivity.Errand,
                           "his morning errand: down the lane to LeBlanc's while the counter is quiet"),
                        At(9.25f, StPetersRoutines.StationPostOfficeDoor, RoutineActivity.Errand,
                           "and on to the post office for the mail before he opens"),
                        At(9.75f, StPetersRoutines.StationTavernFlatKitchen, RoutineActivity.Home,
                           "home through the back and up to his own stove for a bite before he opens"),
                        At(12.00f, StPetersRoutines.StationTavernKeeper, RoutineActivity.Work,
                           "behind the bar at noon when the door opens; he keeps it until it shuts at midnight, but " +
                           "for his turns at the stove", BarKeeper),
                        // Three turns at the kitchen stove just through the staff door while it is open, each walked
                        // along behind the counter and back (the dinner pot, the supper pot, the stove wiped down).
                        At(13.00f, StPetersRoutines.StationTavernStove, RoutineActivity.Work,
                           "through the staff door to the stove to see to the dinner pot while the booth eats",
                           StoveKeeper),
                        At(13.40f, StPetersRoutines.StationTavernKeeper, RoutineActivity.Work, "back behind the bar", BarKeeper),
                        At(18.25f, StPetersRoutines.StationTavernStove, RoutineActivity.Work,
                           "the supper pot seen to at the stove before the room fills", StoveKeeper),
                        At(18.65f, StPetersRoutines.StationTavernKeeper, RoutineActivity.Work,
                           "back behind the bar for the evening", BarKeeper),
                        At(22.50f, StPetersRoutines.StationTavernStove, RoutineActivity.Work,
                           "the stove wiped down and the pot off for the night before last orders", StoveKeeper),
                        At(22.90f, StPetersRoutines.StationTavernKeeper, RoutineActivity.Work,
                           "back behind the bar until it shuts at midnight", BarKeeper),
                    }),
        }.Concat(Households).ToArray();

        /// <summary>
        /// <b>THE HOUSEHOLDS, BATCH 1</b> (director 2026-12-19: "Yes, as proposed"; StPetersFamilies holds their places).
        /// Nine days that overlap by household: two of a house out on their own step together at dawn and dusk, the
        /// wharf stage worked by three, the west garden by two, and the store minded by Fernand while Marguerite walks
        /// the mail. ⚠️ FERNAND'S DAY DOES NOT READ THE STORE'S SIGN OR ITS CLOSING: a change to both is in review on
        /// another branch. When it lands, join his evening to her closing (he would lock up with her).
        /// The tavern seats' clips (round table, bar) are rig 12's; these nine are on rig 10, so at a seat they stand.
        /// </summary>
        static IEnumerable<Day> Households => new[]
        {
            // ---- the cream saltbox ---------------------------------------------------------------------------------
            new Day("AngusGillis", "routine.angus_gillis", walkSpeed: 1.15f, jitterMinutes: 6f,
                    why: "Angus picks the mussel beds at the head of the flats in the morning and helps Theresa at the " +
                         "wharf stage after his dinner; the two of them end the day on their own step",
                    new[]
                    {
                        At(6.00f, StPetersFamilies.StationCreamDooryardA, RoutineActivity.Home,
                           "out on his own step with the tea, looking at the sky over the east row"),
                        At(7.00f, StPetersRoutines.StationFlatsLookout, RoutineActivity.Work,
                           "west to the head of the flats to look over the mussel beds"),
                        At(12.15f, StPetersRoutines.StationStoreCustomerC, RoutineActivity.Errand,
                           "in to the store counter for his dinner"),
                        At(14.56f, StPetersBigPot.StationBigEast, RoutineActivity.Errand,
                           "a late bowl of soup at The Big Pot", BigPotSeat, arriveBy: true),
                        At(14.90f, StPetersFamilies.StationWharfStageA, RoutineActivity.Work,
                           "down to the wharf stage to give Theresa a hand"),
                        At(17.50f, StPetersFamilies.StationCreamDooryardA, RoutineActivity.Home,
                           "home along the row for his supper"),
                        At(22.00f, StPetersFamilies.StationHomeCreamA, RoutineActivity.Home, "in for the night"),
                    }, Monday("The Big Pot is shut: his day without its bowl of soup",
                        At(6.00f, StPetersFamilies.StationCreamDooryardA, RoutineActivity.Home,
                           "out on his own step with the tea, looking at the sky over the east row"),
                        At(7.00f, StPetersRoutines.StationFlatsLookout, RoutineActivity.Work,
                           "west to the head of the flats to look over the mussel beds"),
                        At(12.25f, StPetersRoutines.StationStoreCustomerC, RoutineActivity.Errand,
                           "in to the store counter for his dinner"),
                        At(13.50f, StPetersFamilies.StationWharfStageA, RoutineActivity.Work,
                           "down to the wharf stage to give Theresa a hand"),
                        At(17.50f, StPetersFamilies.StationCreamDooryardA, RoutineActivity.Home,
                           "home along the row for his supper"),
                        At(22.00f, StPetersFamilies.StationHomeCreamA, RoutineActivity.Home, "in for the night")
                    )),
            new Day("TheresaGillis", "routine.theresa_gillis", walkSpeed: 1.05f, jitterMinutes: 5f,
                    why: "the cannery is shut this year, so Theresa splits and salts at the wharf stage all day",
                    new[]
                    {
                        At(6.25f, StPetersFamilies.StationCreamDooryardB, RoutineActivity.Home,
                           "out on the step beside Angus before work"),
                        At(8.35f, StPetersBigPot.StationWindowWest, RoutineActivity.Errand,
                           "a bowl of chowder at The Big Pot on her way down", BigPotSeat, arriveBy: true),
                        At(9.1f, StPetersFamilies.StationWharfStageB, RoutineActivity.Work,
                           "down the island to the wharf stage, splitting and salting", WharfSplitting),
                        At(15.00f, StPetersFamilies.StationHomeCreamB, RoutineActivity.Home,
                           "home off the stage to get the supper on"),
                        At(19.50f, StPetersFamilies.StationCreamDooryardB, RoutineActivity.Home,
                           "out on the step with Angus in the evening"),
                        At(21.50f, StPetersFamilies.StationHomeCreamB, RoutineActivity.Home, "in for the night"),
                    }, Monday("The Big Pot is shut: straight to the stage",
                        At(6.25f, StPetersFamilies.StationCreamDooryardB, RoutineActivity.Home,
                           "out on the step beside Angus before work"),
                        At(7.25f, StPetersFamilies.StationWharfStageB, RoutineActivity.Work,
                           "down the island to the wharf stage, splitting and salting", WharfSplitting),
                        At(15.00f, StPetersFamilies.StationHomeCreamB, RoutineActivity.Home,
                           "home off the stage to get the supper on"),
                        At(19.50f, StPetersFamilies.StationCreamDooryardB, RoutineActivity.Home,
                           "out on the step with Angus in the evening"),
                        At(21.50f, StPetersFamilies.StationHomeCreamB, RoutineActivity.Home, "in for the night")
                    )),

            // ---- the white gable -----------------------------------------------------------------------------------
            new Day("PaulLandry", "routine.paul_landry", walkSpeed: 1.10f, jitterMinutes: 6f,
                    why: "Paul mends roofs: this week the harbour gable's while Dougie and Rene are at the wharf, and " +
                         "his own in the afternoon",
                    new[]
                    {
                        At(6.50f, StPetersFamilies.StationWhiteGableDooryardA, RoutineActivity.Home,
                           "out on his own step at the east end of the row"),
                        At(7.30f, StPetersBigPot.StationDoorEast, RoutineActivity.Errand,
                           "the first breakfast of the day at The Big Pot", BigPotSeat, arriveBy: true),
                        At(8.25f, StPetersFamilies.StationHarbourDooryardB, RoutineActivity.Work,
                           "across the village to mend the harbour gable's roof"),
                        At(12.00f, StPetersFamilies.StationHomeWhiteGableA, RoutineActivity.Home,
                           "home for his dinner"),
                        At(13.50f, StPetersFamilies.StationWhiteGableDooryardA, RoutineActivity.Work,
                           "out to his own roof for the afternoon"),
                        At(18.00f, StPetersFamilies.StationHomeWhiteGableA, RoutineActivity.Home, "in for supper"),
                        At(19.50f, StPetersFamilies.StationWhiteGableDooryardA, RoutineActivity.Home,
                           "out on the step with Monique in the evening"),
                        At(21.50f, StPetersFamilies.StationHomeWhiteGableA, RoutineActivity.Home, "in for the night"),
                    }, Monday("The Big Pot is shut: his breakfast at home",
                        At(6.50f, StPetersFamilies.StationWhiteGableDooryardA, RoutineActivity.Home,
                           "out on his own step at the east end of the row"),
                        At(8.00f, StPetersFamilies.StationHarbourDooryardB, RoutineActivity.Work,
                           "across the village to mend the harbour gable's roof"),
                        At(12.00f, StPetersFamilies.StationHomeWhiteGableA, RoutineActivity.Home,
                           "home for his dinner"),
                        At(13.50f, StPetersFamilies.StationWhiteGableDooryardA, RoutineActivity.Work,
                           "out to his own roof for the afternoon"),
                        At(18.00f, StPetersFamilies.StationHomeWhiteGableA, RoutineActivity.Home, "in for supper"),
                        At(19.50f, StPetersFamilies.StationWhiteGableDooryardA, RoutineActivity.Home,
                           "out on the step with Monique in the evening"),
                        At(21.50f, StPetersFamilies.StationHomeWhiteGableA, RoutineActivity.Home, "in for the night")
                    )),
            new Day("MoniqueLandry", "routine.monique_landry", walkSpeed: 1.15f, jitterMinutes: 5f,
                    why: "Monique keeps the family's rows in the west garden, morning and afternoon",
                    new[]
                    {
                        At(6.25f, StPetersFamilies.StationWhiteGableDooryardB, RoutineActivity.Home,
                           "out on the step before the day"),
                        At(7.00f, StPetersFamilies.StationGardenRowsA, RoutineActivity.Work,
                           "across the village to the family's rows in the west garden"),
                        At(11.50f, StPetersRoutines.StationStoreCustomerC, RoutineActivity.Errand,
                           "up to the store counter"),
                        At(12.15f, StPetersFamilies.StationGardenRowsA, RoutineActivity.Work, "back to the rows"),
                        At(17.00f, StPetersFamilies.StationHomeWhiteGableB, RoutineActivity.Home, "home for supper"),
                        At(19.50f, StPetersFamilies.StationWhiteGableDooryardB, RoutineActivity.Home,
                           "out on the step with Paul"),
                        At(21.50f, StPetersFamilies.StationHomeWhiteGableB, RoutineActivity.Home, "in for the night"),
                    }),

            // ---- the harbour gable ---------------------------------------------------------------------------------
            new Day("DougieMacNeil", "routine.dougie_macneil", walkSpeed: 1.30f, jitterMinutes: 7f,
                    why: "Dougie was on the cannery floor until it shut; now he works the wharf stage, morning and afternoon",
                    new[]
                    {
                        At(5.75f, StPetersFamilies.StationHarbourDooryardA, RoutineActivity.Home, "out early on the step"),
                        At(7.75f, StPetersBigPot.StationBigWest, RoutineActivity.Errand,
                           "his breakfast at The Big Pot, across the table from Rene", BigPotSeat, arriveBy: true),
                        At(8.82f, StPetersFamilies.StationWharfStageC, RoutineActivity.Work,
                           "down the island to the wharf stage, his dinner eaten on the stage"),
                        At(13.00f, StPetersFamilies.StationWharfStageB, RoutineActivity.Work, "along to Theresa at her table"),
                        At(14.75f, StPetersFamilies.StationWharfStageC, RoutineActivity.Work, "back to his own end of the stage"),
                        At(15.75f, StPetersFamilies.StationHarbourDooryardA, RoutineActivity.Home,
                           "home off the stage, the flakes covered"),
                        At(18.50f, StPetersFamilies.StationHomeHarbourA, RoutineActivity.Home, "in for his supper"),
                        At(19.25f, StPetersFamilies.StationHarbourDooryardA, RoutineActivity.Home,
                           "out on the step with Rene in the evening"),
                        At(21.00f, StPetersFamilies.StationHomeHarbourA, RoutineActivity.Home, "in for the night"),
                    }, Monday("The Big Pot is shut: straight to the stage",
                        At(5.75f, StPetersFamilies.StationHarbourDooryardA, RoutineActivity.Home, "out early on the step"),
                        At(6.50f, StPetersFamilies.StationWharfStageC, RoutineActivity.Work,
                           "down the island to the wharf stage, his dinner eaten on the stage"),
                        At(13.00f, StPetersFamilies.StationWharfStageB, RoutineActivity.Work, "along to Theresa at her table"),
                        At(14.75f, StPetersFamilies.StationWharfStageC, RoutineActivity.Work, "back to his own end of the stage"),
                        At(15.75f, StPetersFamilies.StationHarbourDooryardA, RoutineActivity.Home,
                           "home off the stage, the flakes covered"),
                        At(18.50f, StPetersFamilies.StationHomeHarbourA, RoutineActivity.Home, "in for his supper"),
                        At(19.25f, StPetersFamilies.StationHarbourDooryardA, RoutineActivity.Home,
                           "out on the step with Rene in the evening"),
                        At(21.00f, StPetersFamilies.StationHomeHarbourA, RoutineActivity.Home, "in for the night")
                    )),
            new Day("ReneChiasson", "routine.rene_chiasson", walkSpeed: 1.20f, jitterMinutes: 6f,
                    why: "Rene bosses the wharf stage in the morning and takes the boats' lines at the slip in the afternoon",
                    new[]
                    {
                        At(5.50f, StPetersFamilies.StationHarbourDooryardB, RoutineActivity.Home, "out first on the step"),
                        At(7.50f, StPetersBigPot.StationBigEast, RoutineActivity.Errand,
                           "his breakfast at The Big Pot before the stage", BigPotSeat, arriveBy: true),
                        At(8.53f, StPetersFamilies.StationWharfStageA, RoutineActivity.Work,
                           "down the island to the wharf stage"),
                        At(13.00f, StPetersRoutines.StationSlipHead, RoutineActivity.Work,
                           "his dinner eaten on the stage, along to the slip head for the afternoon, taking the boats' lines"),
                        At(18.00f, StPetersFamilies.StationHarbourDooryardB, RoutineActivity.Home,
                           "home to his own step for the evening"),
                        At(21.00f, StPetersFamilies.StationHomeHarbourB, RoutineActivity.Home, "in for the night"),
                    }, Monday("The Big Pot is shut: straight to the stage",
                        At(5.50f, StPetersFamilies.StationHarbourDooryardB, RoutineActivity.Home, "out first on the step"),
                        At(6.25f, StPetersFamilies.StationWharfStageA, RoutineActivity.Work,
                           "down the island to the wharf stage"),
                        At(13.00f, StPetersRoutines.StationSlipHead, RoutineActivity.Work,
                           "his dinner eaten on the stage, along to the slip head for the afternoon, taking the boats' lines"),
                        At(18.00f, StPetersFamilies.StationHarbourDooryardB, RoutineActivity.Home,
                           "home to his own step for the evening"),
                        At(21.00f, StPetersFamilies.StationHomeHarbourB, RoutineActivity.Home, "in for the night")
                    )),

            // ---- the white farmhouse -------------------------------------------------------------------------------
            new Day("RaymondPoirier", "routine.raymond_poirier", walkSpeed: 1.15f, jitterMinutes: 6f,
                    why: "Raymond sees to the hens at first light and does the island's odd jobs with Paul; in the " +
                         "afternoon he digs clams on the flats beside Junior and carries his bucket home for the supper. (The " +
                         "homestead field is not cleared yet: his field hours wait for it. His Friday and Saturday " +
                         "nights at the tavern wait for a free bar place: every one is a regular's or a visitor's.)",
                    new[]
                    {
                        At(5.50f, StPetersFamilies.StationFarmhouseDooryardC, RoutineActivity.Work,
                           "out at first light to see to the hens"),
                        At(9.00f, StPetersFamilies.StationHarbourDooryardA, RoutineActivity.Work,
                           "across the village to lend Paul a hand at the harbour gable"),
                        At(12.00f, StPetersFamilies.StationHomeFarmhouseB, RoutineActivity.Home, "home up the hill for his dinner"),
                        At(13.00f, StPetersFamilies.StationFarmhouseDooryardC, RoutineActivity.Work,
                           "an hour and a half about the farmhouse yard after his dinner"),
                        At(14.50f, StPetersRoutines.StationFlatsDigBeside, RoutineActivity.Work,
                           "down to the flats with the farmhouse bucket to dig beside Junior on the afternoon tide",
                           FlatsDigBeside),
                        At(17.00f, StPetersFamilies.StationHomeFarmhouseB, RoutineActivity.Home,
                           "home up the hill with his bucket of clams, for supper at the farmhouse with Gisele and Eileen"),
                        At(19.50f, StPetersFamilies.StationFarmhouseDooryardC, RoutineActivity.Home,
                           "out on the step with Gisele in the evening"),
                        At(21.25f, StPetersFamilies.StationHomeFarmhouseB, RoutineActivity.Home, "in for the night"),
                    }),
            new Day("GiselePoirier", "routine.gisele_poirier", walkSpeed: 1.00f, jitterMinutes: 5f,
                    why: "Gisele sees Eileen off to school, keeps her rows in the west garden beside Monique's, and is on " +
                         "her own step in the evening. (Her Saturdays at the tavern for the band wait for a free bar place.)",
                    new[]
                    {
                        At(7.25f, StPetersFamilies.StationFarmhouseDooryardB, RoutineActivity.Home,
                           "out on the farmhouse step to see Eileen off down the hill"),
                        At(9.75f, StPetersRoutines.StationStoreCustomerC, RoutineActivity.Errand,
                           "down to the store for the morning's shopping"),
                        At(10.50f, StPetersFamilies.StationGardenRowsB, RoutineActivity.Work,
                           "her rows in the west garden, beside Monique's"),
                        At(15.00f, StPetersFamilies.StationFarmhouseDooryardB, RoutineActivity.Home, "home to the farmhouse step"),
                        At(18.00f, StPetersFamilies.StationHomeFarmhouseC, RoutineActivity.Home, "supper with Raymond and Eileen"),
                        At(19.25f, StPetersFamilies.StationFarmhouseDooryardB, RoutineActivity.Home,
                           "out on the farmhouse step with Raymond in the evening"),
                        At(21.00f, StPetersFamilies.StationHomeFarmhouseC, RoutineActivity.Home, "in for the night"),
                    }),

            // ---- over the store ------------------------------------------------------------------------------------
            new Day("FernandComeau", "routine.fernand_comeau", walkSpeed: 1.00f, jitterMinutes: 3f,
                    why: "Fernand keeps the store's back room (the ice, the gas, the shelves) and minds the counter under " +
                         "the awning while Marguerite walks the mail; once she has turned the board to CLOSED he walks down " +
                         "to the green beside her. The board is hers to turn, so he never touches it. His tavern evening " +
                         "with her waits for a free round-table place: every one is a regular's or a visitor's",
                    new[]
                    {
                        At(6.50f, StPetersFamilies.StationHomeStoreB, RoutineActivity.Work,
                           "down into the back room before she turns the board to OPEN: the ice, the gas and the shelves"),
                        At(13.00f, StPetersRoutines.StationStoreCounter, RoutineActivity.Work,
                           "at the counter under the awning while Marguerite walks the mail up the lane"),
                        At(14.50f, StPetersFamilies.StationHomeStoreB, RoutineActivity.Work,
                           "back to the back room when she is in again"),
                        At(StoreShutsHour + StoreBoardMinutes / 60f, StPetersFamilies.StationGreenE, RoutineActivity.Errand,
                           "the board turned to CLOSED, down to the green with Marguerite"),
                        At(20.50f, StPetersFamilies.StationHomeStoreB, RoutineActivity.Home,
                           "home and upstairs when she goes across to the tavern"),
                    }),
        };

        [MenuItem(MenuBuild, priority = 240)]
        public static void Build() => Author(overwrite: false);

        /// <summary>Headless <see cref="Build"/> (<c>-executeMethod</c>): creates the absent routine assets only, and
        /// with <c>-rewriteRoutines A,B</c> rewrites the named villagers' assets (by NpcDef asset name) from this table,
        /// leaving every other villager's retimed asset alone. Grep the log for <c>[RoutineDefsBuilder] CLI OK</c>.</summary>
        public static void BuildCli()
        {
            try
            {
                string[] args = System.Environment.GetCommandLineArgs();
                int at = System.Array.IndexOf(args, "-rewriteRoutines");
                string[] only = at >= 0 && at + 1 < args.Length
                    ? args[at + 1].Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries)
                    : null;
                Author(overwrite: false, rewriteOnly: only);
                Debug.Log("[RoutineDefsBuilder] CLI OK");
                EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[RoutineDefsBuilder] CLI FAILED: {e}");
                EditorApplication.Exit(1);
            }
        }

        [MenuItem(MenuRewrite, priority = 241)]
        public static void Rewrite()
        {
            bool ok = !InternalEditorBridge.IsInteractive || EditorUtility.DisplayDialog(
                "Rewrite St Peters routines?",
                "This replaces every routine asset under Data/Routines with the table in " +
                "RoutineDefsBuilder.cs, discarding any retiming done in the inspector.\n\n" +
                "Use 'Build St Peters Routines (create missing)' if you only want the absent ones.",
                "Rewrite them", "Cancel");
            if (ok) Author(overwrite: true);
        }

        /// <summary>Write the named people's days (asset names) as the table has them, and touch nobody else's.</summary>
        public static void Rewrite(params string[] npcAssets) => Author(overwrite: false, rewriteOnly: npcAssets);

        static void Author(bool overwrite, ICollection<string> rewriteOnly = null)
        {
            EnsureFolder(RoutinesFolder);

            var created = new List<string>();
            var rewritten = new List<string>();
            var kept = new List<string>();
            var missingNpcs = new List<string>();

            foreach (Day day in Roster)
            {
                var npc = AssetDatabase.LoadAssetAtPath<NpcDef>($"{DataNpcs}/{day.NpcAsset}.asset");
                if (npc == null)
                {
                    missingNpcs.Add(day.NpcAsset);
                    continue;
                }

                string path = $"{RoutinesFolder}/{day.NpcAsset}Routine.asset";
                var existing = AssetDatabase.LoadAssetAtPath<RoutineDef>(path);

                bool named = rewriteOnly != null && rewriteOnly.Contains(day.NpcAsset);
                if (existing != null && !overwrite && !named)
                {
                    kept.Add($"{npc.DisplayName} ({existing.Entries.Length} block(s))");
                    if (existing.RegionId != StPetersLayerRefresh.StPetersRegionId)
                    {
                        existing.RegionId = StPetersLayerRefresh.StPetersRegionId;
                        EditorUtility.SetDirty(existing);
                    }
                    // Re-point the NPC reference even when keeping the times: a routine whose Npc came
                    // loose stops being wired to anybody, and that is bookkeeping rather than tuning.
                    if (existing.Npc != npc)
                    {
                        existing.Npc = npc;
                        EditorUtility.SetDirty(existing);
                    }
                    continue;
                }

                RoutineDef def = existing != null ? existing : ScriptableObject.CreateInstance<RoutineDef>();
                def.Id = day.RoutineId;
                def.RegionId = StPetersLayerRefresh.StPetersRegionId;
                def.Npc = npc;
                def.WalkSpeedMetresPerSecond = day.WalkSpeed;
                def.ScheduleJitterMinutes = day.JitterMinutes;
                def.Entries = day.Blocks;
                // A named rewrite is the table's day exactly, its weekdays too.
                if (named) def.WeeklyDays = day.Weekly;

                if (existing != null)
                {
                    EditorUtility.SetDirty(def);
                    rewritten.Add($"{npc.DisplayName} ({day.Blocks.Length} block(s))");
                }
                else
                {
                    AssetDatabase.CreateAsset(def, path);
                    created.Add($"{npc.DisplayName} ({day.Blocks.Length} block(s))");
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                $"[RoutineDefsBuilder] {RoutinesFolder}: created {created.Count}" +
                (created.Count > 0 ? $" — {string.Join(" · ", created)}" : "") +
                $"; rewritten {rewritten.Count}" +
                (rewritten.Count > 0 ? $" — {string.Join(" · ", rewritten)}" : "") +
                $"; LEFT ALONE {kept.Count}" +
                (kept.Count > 0 ? $" — {string.Join(" · ", kept)}" : "") +
                ". Commit the routine assets. Re-run Build St Peters Scene to wire them into the scene.");

            if (kept.Count > 0 && !overwrite)
                Debug.LogWarning(
                    $"[RoutineDefsBuilder] {kept.Count} routine(s) already existed and were NOT changed — " +
                    "their authored times stand, which is the point: once the owner has retimed a day, the " +
                    "asset is the truth and the table in this file is history. Use " +
                    $"'{MenuRewrite}' to deliberately throw that away.");

            if (missingNpcs.Count > 0)
                Debug.LogWarning(
                    $"[RoutineDefsBuilder] no NpcDef for {string.Join(", ", missingNpcs)} under " +
                    $"{DataNpcs} — no routine was authored for them, so they stay anchored. Re-run after " +
                    "the Data/NPCs assets import rather than authoring a routine with nobody in it.");
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
            string leaf = System.IO.Path.GetFileName(folder);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        /// <summary>Whether a human is watching. A headless <c>-executeMethod</c> run must not stop on a
        /// modal dialog — it would hang the run and time out with no log line saying why.</summary>
        static class InternalEditorBridge
        {
            public static bool IsInteractive => !Application.isBatchMode;
        }
    }
}
#endif
