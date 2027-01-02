using System;
using UnityEngine;

namespace HiddenHarbours.Fishing
{
    /// <summary>
    /// <b>One NPC boat's working day at the pots</b>, as data (rule 2): whose boat, where she lies, the way out,
    /// the ground, how many pots, and how long each part of the job takes. <see cref="NpcPotDay"/> turns this plus
    /// <c>(worldSeed, dayIndex)</c> into the whole day; nothing here is ever saved (rule 5).
    ///
    /// <para><b>Units.</b> Hours are hours of the game day. Speeds are metres per clock second and durations are
    /// clock seconds (<c>IGameClock.TotalSeconds</c>), so the work stays watchable whatever length the owner
    /// gives the day; only the departure hour scales with it.</para>
    ///
    /// <para>The owner is named by id (<c>owner.*</c>), not by reference: owner Defs live in Boats, which Fishing
    /// may not name (rule 4). The presenter in App resolves it.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/NPC Pot Day", fileName = "NpcPotDay")]
    public class NpcPotDayDef : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id, potday.snake_case. Append-only. Also seeds this boat's day.")]
        public string Id = "potday.";

        [Tooltip("The BoatOwnerDef id (owner.*) whose moored boat works this day.")]
        public string OwnerId = "";

        [Tooltip("The skipper's own id (npc.*), as people know each other: a friend of hers may step aboard. Empty = " +
                 "nobody he can befriend yet, so only her hands and her guests come aboard.")]
        public string PersonId = "";

        [Tooltip("The region scene this boat works from. The day runs only while that scene is loaded.")]
        public string RegionSceneName = "NineMileCreek";

        [Tooltip("The open season she fishes under (one FishingSeasonDef: her water's own lobster season). On a " +
                 "closed day she stays at her berth and her pots are ashore; on the first open day she carries " +
                 "them out and sets them. Empty = she fishes every day of the year.")]
        public FishingSeasonDef Season;

        [Tooltip("The pot she fishes: its soak, capacity, depth range, sprites and splash.")]
        public TrapDef Trap;

        [Header("Berth (the scene's moored boat wins when it is present; this is the plan's own copy)")]
        [Tooltip("Where she lies moored, world metres.")]
        public Vector2 BerthPosition;

        [Tooltip("Her bow's compass heading at the berth (0 = North, clockwise).")]
        public float BerthHeadingDegrees = 90f;

        [Tooltip("Her keel's draught. Not used to move her; the content test holds the whole track to it at spring low.")]
        [Min(0f)] public float DraughtMeters = 1.3f;

        [Tooltip("Water the content test demands under her keel along the track at spring low.")]
        [Min(0f)] public float KeelClearanceMeters = 0.2f;

        [Header("Swing mooring (off = she lies at her berth whenever she is not working)")]
        [Tooltip("She rests on a swing mooring in clear water instead of at her berth, and comes alongside the berth " +
                 "only to take a hand aboard before she casts off and to land her catch, then goes back to the mooring.")]
        public bool LiesToMooring;

        [Tooltip("Where her mooring holds her, world metres. The scene's moored boat lies here.")]
        public Vector2 MooringPosition;

        [Tooltip("Her bow's compass heading on the mooring (head to the stream).")]
        public float MooringHeadingDegrees = 90f;

        [Tooltip("Clock seconds she lies fast alongside her berth before she casts off: long enough for a hand to step aboard.")]
        [Min(0f)] public float AlongsideBeforeDepartSeconds = 120f;

        [Tooltip("Clock seconds she stays alongside past her longest landing (a crate of every grade up the ladder, " +
                 "along the route and back), before she goes back to her mooring. The landing itself is measured from " +
                 "the route, so moving the route never strands her walking the wharf.")]
        [Min(0f)] public float AlongsideAfterLandingSeconds = 20f;

        [Header("Clock")]
        [Tooltip("The hour of the game day she casts off.")]
        [Range(0f, 24f)] public float DepartHour = 6f;

        [Tooltip("Seeded spread on the cast-off, game minutes either side, different every day.")]
        [Min(0f)] public float DepartJitterMinutes = 20f;

        [Header("A second trip (hauling days only)")]
        [Tooltip("Pots of today's section she leaves for an afternoon trip: the morning trip hauls the rest, she " +
                 "comes home and lands, lies alongside, and goes out again for these. Every pot is still hauled " +
                 "once a day. 0 = one trip a day. Setting day is never split.")]
        [Min(0)] public int SecondTripPots = 0;

        [Tooltip("The hour of the game day she casts off on the second trip (the same seeded spread as the " +
                 "first). She never leaves before her morning landing is done.")]
        [Range(0f, 24f)] public float SecondTripDepartHour = 0f;

        [Header("Wind")]
        [Tooltip("She does not sail a trip that would meet a puff this hard (metres per second, in her own region, " +
                 "CatchRegionId) between casting off and coming home. Her skipper's own limit, not what the hull " +
                 "can stand. 0 = she never looks at the wind.")]
        [Min(0f)] public float StaysInFromWind = 0f;

        [Tooltip("Hours of the game day she will wait on her mooring for the wind to settle before the day's first " +
                 "trip. Not settled by then: she stays in for the day. The afternoon trip never waits, it is left.")]
        [Range(0f, 12f)] public float WaitsForWindHours = 0f;

        [Header("Passage")]
        [Tooltip("The way out, berth to ground, world metres. The berth itself is not listed. The last point " +
                 "should lie on the line she works the string along.")]
        public Vector2[] PassageOut = Array.Empty<Vector2>();

        [Tooltip("The way home, ground to berth. The berth itself is not listed.")]
        public Vector2[] PassageHome = Array.Empty<Vector2>();

        [Tooltip("How many legs nearest the berth (out and home) are run at harbour speed.")]
        [Min(0)] public int HarbourLegCount = 3;

        [Tooltip("Speed inside the harbour, metres per clock second.")]
        [Min(0.1f)] public float HarbourSpeed = 2.2f;

        [Tooltip("Speed on passage outside, metres per clock second.")]
        [Min(0.1f)] public float CruiseSpeed = 4.5f;

        [Tooltip("Speed between pots on the string, metres per clock second.")]
        [Min(0.1f)] public float WorkSpeed = 1.6f;

        [Tooltip("Clock seconds she takes to swing onto a new heading at the start of a leg (out at sea; in harbour " +
                 "too unless HelmsAlongside).")]
        [Min(0f)] public float TurnSeconds = 4f;

        [Tooltip("Clock seconds alongside at the end of the day while she is made fast and swings to the berth's heading.")]
        [Min(0f)] public float MakeFastSeconds = 8f;

        [Header("The helm in harbour (coming alongside, picking up her mooring, casting off)")]
        [Tooltip("She is steered onto and off her berth and her mooring as a hull handles: along her turning circle, " +
                 "her heading changing only while she has way on, gathering way from rest and shedding it to a stop. " +
                 "Off = the plain legs: a straight run at harbour speed and a swing onto the berth's heading where she stops.")]
        public bool HelmsAlongside;

        [Tooltip("Radius of her tightest turn at harbour speed, metres. Her rate of turn is her speed over this, so " +
                 "she turns slower as she slows.")]
        [Min(0.5f)] public float TurningRadiusMeters = 6f;

        [Tooltip("Metres she runs straight on the berth's (or the mooring's) heading before she stops there: the " +
                 "last of her approach, parallel to the wharf face.")]
        [Min(0f)] public float AlongsideRunMeters = 6f;

        [Tooltip("Metres she takes to gather way from rest up to harbour speed when she casts off or slips her mooring.")]
        [Min(0.1f)] public float GatherWayMeters = 4f;

        [Tooltip("Metres over which she sheds her way, from harbour speed to a stop, as she comes alongside or up to " +
                 "her mooring.")]
        [Min(0.1f)] public float ShedWayMeters = 8f;

        [Tooltip("Metres she backs off her berth, stern first, before she turns away when she casts off: for a berth " +
                 "she lies in stem to the wharf. 0 = she steers straight off.")]
        [Min(0f)] public float BackOffMeters = 0f;

        [Tooltip("Her speed going astern (backing off her berth, dropping back onto her mooring), metres per clock second.")]
        [Min(0.05f)] public float AsternSpeed = 1f;

        [Tooltip("Metres off the wharf face, to port of her berth heading, where she squares up before she closes " +
                 "the face sideways onto her berth, and where she springs off to after backing off before she turns: " +
                 "for a berth along a face, so her bow and stern never swing across the face on her turning circle. " +
                 "She closes and opens that gap at her astern speed. 0 = she steers straight onto the berth line.")]
        [Min(0f)] public float AlongsideStandoffMeters = 0f;

        [Tooltip("Degrees her bow is turned in toward the face on the last of her approach: she comes in under way " +
                 "on that line, sheds her way to stop with her stem at her berth's stem, and swings her stern in " +
                 "about it to lie alongside (a skipper's come-alongside). Her stem never crosses the berth line. " +
                 "0 = she squares up AlongsideStandoffMeters off the face and closes it sideways. Going out, she " +
                 "still opens the face sideways by AlongsideStandoffMeters.")]
        [Range(0f, 30f)] public float AlongsideApproachDegrees = 0f;

        [Tooltip("How far ahead of her middle she pivots while she swings her stern in: her stem, about half her " +
                 "length. Her heading turns one radian for every this-many metres her middle moves, so keep it at " +
                 "least TurningRadiusMeters. Read only when AlongsideApproachDegrees is above 0.")]
        [Min(0.5f)] public float AlongsideSwingPivotMeters = 4f;

        [Header("The string")]
        [Tooltip("Seabed position of pot 0, world metres.")]
        public Vector2 StringStart;

        [Tooltip("Compass bearing the string runs along from pot 0 (0 = North, clockwise). She works it bow-on to this.")]
        public float StringBearingDegrees = 0f;

        [Tooltip("Pots she works in one day: the section of her string she hauls and sets today. Every mark, timing " +
                 "and pot index in her day is this section's.")]
        [Range(1, 24)] public int PotCount = 6;

        [Tooltip("Pots on her whole string (her licence's trap count). She works one section (PotCount) a day and " +
                 "rotates through the sections, so the whole string is visited over StringPots / PotCount days. The " +
                 "sections are worked on the same ground, so her day's marks and timings never depend on which " +
                 "section it is. 0 = the string is one section.")]
        [Min(0)] public int StringPots = 0;

        [Tooltip("Pots she can carry in one trip on setting day: what her deck holds stacked (the deck pot packer's " +
                 "capacity for her hull). A string larger than this goes out in several trips, reloading at her " +
                 "berth between them. 0 = the whole string in one trip.")]
        [Min(0)] public int PotsPerTrip = 0;

        [Tooltip("Clock seconds per pot to load her deck from the wharf stack between trips on setting day.")]
        [Min(0f)] public float ReloadSecondsPerPot = 4f;

        [Tooltip("Where her pots are stacked on the wharf, when the rule read off her berth and landing route would " +
                 "put them in the way. Off = the rule.")]
        public ShoreStackPlacement ShoreStack;

        [Tooltip("Metres between pots along the string.")]
        [Min(1f)] public float PotSpacingMeters = 14f;

        [Tooltip("Each day a pot is set back up to this many metres further along the string (seeded per pot and day). " +
                 "Keep it under the spacing.")]
        [Min(0f)] public float DailyShiftMeters = 3f;

        [Tooltip("Metres from her centreline to the pot she is working. The pot is always to starboard, at the hauler.")]
        [Min(0f)] public float LayAlongsideMeters = 3.2f;

        [Tooltip("Where the rope comes aboard, hull-local metres (x = starboard, y = toward the bow).")]
        public Vector2 HaulerLocalMeters = new Vector2(1.3f, -0.8f);

        [Header("The job at each pot (clock seconds)")]
        [Tooltip("Gaffing the buoy: it is drawn from its float to the rail.")]
        [Min(0.1f)] public float GaffSeconds = 6f;

        [Tooltip("Hauling: the pot comes up the rope to the rail.")]
        [Min(0.1f)] public float HaulSeconds = 14f;

        [Tooltip("The pot is aboard: emptied, the catch worked, the pot baited again.")]
        [Min(0f)] public float DeckWorkSeconds = 30f;

        [Tooltip("Setting: the pot goes over, sinks, and the buoy follows it.")]
        [Min(0.1f)] public float SetSeconds = 8f;

        [Header("The catch and the deck (clock seconds per animal)")]
        [Tooltip("Region id (region.*) whose catch tables her pots are read against. A species comes up only if it " +
                 "lists this region, exactly as for a player's pot set there.")]
        public string CatchRegionId = "region.";

        [Tooltip("The bait she fishes with. It leans the catch toward the species it favours, as it does for the player.")]
        public HiddenHarbours.Economy.BaitDef Bait;

        [Tooltip("Taking one animal out of the pot and putting the gauge on it.")]
        [Min(0.1f)] public float PickSeconds = 2.5f;

        [Tooltip("Banding a keeper's claws.")]
        [Min(0.1f)] public float BandSeconds = 2f;

        [Tooltip("Carrying a banded keeper to its crate.")]
        [Min(0.1f)] public float StowSeconds = 2f;

        [Tooltip("Putting a short or a berried one back over the side.")]
        [Min(0.1f)] public float ReturnSeconds = 1.5f;

        [Tooltip("Baiting the emptied pot. A full pot of keepers plus this must fit inside DeckWorkSeconds.")]
        [Min(0f)] public float BaitSeconds = 4f;

        [Tooltip("Clock seconds the hand takes to walk from the rail back to the helm once the last pot is set.")]
        [Min(0f)] public float DeckWalkSeconds = 2.5f;

        [Tooltip("Carapace lengths (mm, ascending) at which a keeper moves up a grade. Each grade has its own crate.")]
        public float[] GradeBreaksMm = { 95f, 110f };

        [Tooltip("Where the catch is banded, hull-local metres (x = starboard, y = toward the bow).")]
        public Vector2 BenchLocalMeters = new Vector2(0.8f, -1.6f);

        [Tooltip("Where the first grade's crate sits, hull-local metres.")]
        public Vector2 CrateLocalMeters = new Vector2(-0.9f, -2.2f);

        [Tooltip("Hull-local step from one grade's crate to the next.")]
        public Vector2 CrateStepLocalMeters = new Vector2(0f, -0.7f);

        [Tooltip("A crate's inside, metres across the boat by along it. Stowed animals are laid out inside it.")]
        public Vector2 CrateInsideMeters = new Vector2(0.75f, 0.5f);

        [Tooltip("Animals laid side by side across a crate before the next row starts.")]
        [Range(1, 12)] public int CrateRowLength = 4;

        [Tooltip("Most animals one crate is drawn holding. Past it the crate is full to the eye; the count carries on.")]
        [Range(1, 60)] public int CrateShownCapacity = 16;

        [Tooltip("How far over the side a returned animal is dropped, metres from the rail.")]
        [Min(0f)] public float ReturnOverTheSideMeters = 0.9f;

        [Tooltip("Draw the stowed catch as her crates standing on the sole (DeckCrateFacings, else LandingCrateSprite, at " +
                 "the game's own pixel size) instead of each animal laid in its crate (the catch art's lay sprite, also at the game's own size).")]
        public bool StowAsCrates;

        [Tooltip("NO LONGER READ: nothing on her deck is drawn rescaled (one pixel size on screen). The animal in her " +
                 "hand is the catch art's held sheet at its own size, or nothing when the species has none. Kept so " +
                 "existing assets load unchanged.")]
        [Range(0.05f, 2f)] public float CatchDrawScale = 0.4f;

        [Tooltip("How far above the deck her hands are, metres: where an animal she holds is drawn on her drawn deck.")]
        [Min(0f)] public float HandHeightMeters = 0.9f;

        [Tooltip("NO LONGER READ (ADR 0059 step 2): the catch takes the skipper's order, or the band's Y-sort " +
                 "at the boat's pivot when she has none (Core EffectSorting). Kept so existing assets load unchanged.")]
        public int CatchSortingOrder = 30;

        [Header("The landing (clock seconds; she carries each crate to the buyer by hand)")]
        [Tooltip("Where she walks once ashore, world metres: the top of the ladder at her berth first, the buyer's counter last.")]
        public Vector2[] LandingRoute = Array.Empty<Vector2>();

        [Tooltip("Where she steps off the boat to the ladder, hull-local metres (x starboard, y bow).")]
        public Vector2 StepAshoreLocalMeters = new Vector2(-1.5f, 0f);

        [Tooltip("Where she stands at the wheel when the landing starts and ends, hull-local metres.")]
        public Vector2 LandingHelmLocalMeters = new Vector2(0f, 1f);

        [Tooltip("After she is fast, how long before she starts on the crates.")]
        [Min(0f)] public float LandingStartDelaySeconds = 10f;

        [Tooltip("Walking pace with a crate, metres per second.")]
        [Min(0.1f)] public float LandingWalkSpeed = 1.3f;

        [Tooltip("Time on the ladder between the rail and the wharf top, either way: the step across to the ladder, " +
                 "the climb rung by rung at LadderClimbLoopSeconds a loop, and the step off at the top. Time the " +
                 "climb does not need (a short ladder at high water) she spends at the foot of the ladder, facing it. " +
                 "Keep it long enough for the climb at the lowest water she lands at.")]
        [Min(0.1f)] public float LadderSeconds = 6f;

        [Tooltip("The clip played while she climbs UP to the wharf. The forward ascent follows the rungs.")]
        public HiddenHarbours.Core.CharacterClip LadderUpClip = HiddenHarbours.Core.CharacterClip.LadderUp;

        [Tooltip("Play LadderUpClip backward (the stand-in for a missing ladderUp). Going down always plays ladderDown forward.")]
        public bool LadderUpClipPlaysBackward;

        [Tooltip("Clock seconds one loop of the ladder clip (two rungs) takes her, either way. The rig's own loop is " +
                 "1.1 s; a skipper with a crate in her arms climbs slower.")]
        [Min(0.1f)] public float LadderClimbLoopSeconds = 1.1f;

        [Tooltip("Her slowest climb, clock seconds a loop. Time on the ladder the climb does not need at " +
                 "LadderClimbLoopSeconds slows the climb down to this pace first; only what is left over she waits " +
                 "at the foot of the ladder. 0 or less than LadderClimbLoopSeconds: she climbs at her pace and waits.")]
        [Min(0f)] public float LadderClimbSlowestLoopSeconds = 0f;

        [Tooltip("Time to pick a crate up off the deck.")]
        [Min(0f)] public float CrateLiftSeconds = 3f;

        [Tooltip("Time to put a crate down at the counter.")]
        [Min(0f)] public float CrateSetDownSeconds = 3f;

        [Tooltip("Time the buyer takes to weigh the lot once the last crate is down.")]
        [Min(0f)] public float SaleSeconds = 20f;

        [Tooltip("The crate she carries and puts down at the counter.")]
        public Sprite LandingCrateSprite;

        [Tooltip("Her crates as they stand on her deck, one picture per drawn facing of the hull, clockwise from her bow " +
                 "pointing north (element 0) in even steps: the deck-crate rig's sheet. Each crate is drawn at the facing " +
                 "nearest her drawn heading, so it sits square to her hull in the same three-quarter view. Empty = the " +
                 "crates on deck use LandingCrateSprite at every heading.")]
        public Sprite[] DeckCrateFacings = Array.Empty<Sprite>();

        [Tooltip("Her deck crates as a MESH on her mesh hull: the deck-crate rig baked as a hull fitting (Hidden " +
                 "Harbours > Art > Bake Deck Gear Meshes). Drawn in her own facet pass, so a crate turns with her at " +
                 "every heading, takes her key light and is hidden by her bulwark and wheelhouse pixel for pixel. " +
                 "Empty, or on a sprite hull, = the DeckCrateFacings pictures above.")]
        public HiddenHarbours.Core.HullPropMeshDef DeckCrateMesh;

        [Tooltip("The crate's footprint, metres across her hull (x) and along it (y): the deck-crate rig's DIMS " +
                 "(length x width). A picture crate publishes the corner of this footprint nearest the camera as its " +
                 "depth on a mesh hull, so the planking under the crate does not cut its near side away. (0, 0) = the " +
                 "middle of the crate, the rule a standing figure uses.")]
        public Vector2 DeckCrateFootprintMeters;

        [Tooltip("How the pot lies at her hauler while it is aboard, degrees turned from square across her hull " +
                 "(the pot's long side runs across): 0 lays it ACROSS her rail with a D-shaped end outboard, so at the " +
                 "side-on headings the camera mostly sees her from, the arch of the bow-top faces the camera; 90 lays it " +
                 "fore and aft, where only its slatted flank shows and it reads as a box. Read only when the " +
                 "pot is drawn as a mesh (TrapDef.PotMesh).")]
        public float PotAboardYawDegrees = 0f;

        [Tooltip("How far aft of the hauler the pot is landed while it is worked, metres along her hull. A hauled pot " +
                 "is landed on her starboard washboard (the rail's height and its line are read off her hull's own deck " +
                 "data, never typed here), BESIDE her where she stands at the hauler, so she does not cover it at any " +
                 "heading. Read only when the pot is drawn as a mesh (TrapDef.PotMesh). Negative lands it forward.")]
        public float PotRestAftOfHaulerMeters = 1.0f;

        public HiddenHarbours.Core.CarryAnchorTableDef LandingAnchors;
        [Tooltip("Size of the carry rig's grip model in metres, across, forward and up.")]
        public Vector3 HeldCrateSize = new Vector3(0.50f, 0.40f, 0.35f);
        [Tooltip("Fallback offset on a sprite without baked hand sockets.")]
        public Vector2 CrateCarryOffsetMeters = new Vector2(0f, 0.3f);

        [Tooltip("How far in front of her the crate is held, metres along the way she faces. It is drawn in front of " +
                 "her when she faces the camera, and behind her when she faces away or walks side on (her back or her " +
                 "near arm hides it, its front edge shows ahead of her), on the ladder too.")]
        [Min(0f)] public float CrateCarryAheadMeters = 0.25f;

        [Tooltip("Degrees either side of straight away from the camera (north) inside which she counts as facing " +
                 "away, so the crate she holds is drawn behind her. Past 90 side on counts too: drawn in front, a side-on " +
                 "crate covers her whole figure.")]
        [Range(0f, 180f)] public float CrateBehindWithinDegrees = 100f;

        [Tooltip("Where the crates go down, metres on the ground from where she stands at the end of the route: her reach.")]
        public Vector2 CounterCrateOffsetMeters = new Vector2(0f, 0.5f);

        [Tooltip("Gap between the crates put down at the counter, metres.")]
        [Min(0f)] public float CounterCrateSpacingMeters = 0.7f;

        [Header("A hand aboard (the player signed on as crew; real seconds, not clock seconds)")]
        [Tooltip("Shortest time for the hop between the wharf and her deck, either way.")]
        [Min(0.05f)] public float CrewStepSeconds = 0.55f;

        [Tooltip("Height of the hop between the wharf and her deck, metres.")]
        [Min(0f)] public float CrewStepHopMeters = 0.35f;

        [Tooltip("Where a hand stands when he steps aboard, hull-local metres (x starboard, y bow): her open cockpit " +
                 "aft of the house, clear of her hauler. Clamped onto her walkable deck.")]
        public Vector2 CrewStandLocalMeters = new Vector2(-0.6f, -3.5f);

        [Tooltip("How fast a hand walks her deck, metres of deck per second (before the player's own traits).")]
        [Min(0.1f)] public float CrewDeckWalkMetersPerSecond = 2.5f;

        [Header("Rope and buoy")]
        [Tooltip("Rope from pot to buoy, metres. Must exceed the deepest water over the string.")]
        [Min(0.5f)] public float RopeLengthMeters = 10.5f;

        [Tooltip("Compass bearing the flood tide streams toward over the ground. The ebb streams the other way.")]
        public float FloodBearingDegrees = 270f;

        [Tooltip("Tide rise or fall, metres per game hour, at which the buoy streams as far as it ever does.")]
        [Min(0.01f)] public float FullStreamRiseMetersPerHour = 1f;

        [Tooltip("Share of the rope's spare scope the buoy lies off the pot at full stream (a rope in a tideway bellies; it is never a straight line).")]
        [Range(0f, 1f)] public float StreamLean01 = 0.35f;

        [Tooltip("Colour of this owner's float. Buoy colour says whose gear it is; never the player's yellow.")]
        public Color BuoyColour = new Color(0.86f, 0.2f, 0.16f, 1f);

        [Tooltip("Rope colour at the surface. It fades to nothing toward the pot.")]
        public Color RopeColour = new Color(0.82f, 0.76f, 0.6f, 0.9f);

        [Tooltip("Rope width, metres.")]
        [Min(0.005f)] public float RopeWidthMeters = 0.06f;

        [Tooltip("How far down-screen a metre of depth draws (the three-quarter view's foreshortening of the water column).")]
        [Range(0f, 1f)] public float DepthDrawFraction = 0.35f;

        [Tooltip("A pot is seen through the water down to this depth, fading as it goes; below it only the rope shows.")]
        [Min(0.1f)] public float SeenToDepthMeters = 2.5f;

        [Tooltip("Sag of the hauling rope when slack, metres.")]
        [Min(0f)] public float HaulRopeSagMeters = 0.4f;

        [Tooltip("NO LONGER READ (ADR 0059 step 2): the buoy sorts by the band's Y-sort where it floats " +
                 "(Core EffectSorting). Kept so existing assets load unchanged.")]
        public int BuoySortingOrder = 3;

        [Tooltip("Sorting order of the rope and of a pot seen at the rail.")]
        public int RopeSortingOrder = 2;
    }

    /// <summary>Where a fisher's wharf stack stands when it is placed by hand rather than by the berth rule.</summary>
    [Serializable]
    public struct ShoreStackPlacement
    {
        [Tooltip("Draw no wharf stack at her berth: the berth rule would crowd something there and no place has "
                 + "been chosen by hand yet. Her deck stack is drawn all the same.")]
        public bool NoStack;

        [Tooltip("Use these numbers instead of the berth rule.")]
        public bool Override;

        [Tooltip("The corner of the block, metres from the top of her ladder (LandingRoute[0]).")]
        public Vector2 OffsetFromLadder;

        [Tooltip("World direction the stacks of a row run in (snapped to an axis).")]
        public Vector2 RowRunsToward;

        [Tooltip("World direction the next row steps in (snapped to an axis).")]
        public Vector2 RowsStepToward;

        [Tooltip("Stacks in a row. 0 = the pot stack def's number.")]
        [Min(0)] public int StacksPerRow;

        [Tooltip("Extra metres between one row and the next: an aisle she can walk down.")]
        [Min(0f)] public float RowGapMeters;
    }
}