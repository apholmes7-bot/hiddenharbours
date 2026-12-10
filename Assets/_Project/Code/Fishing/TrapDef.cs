using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Fishing
{
    /// <summary>
    /// A baited trap/pot, as data (ADR 0003) — the lobster pot and the crab pot of the trap-fishing arc.
    /// One asset = one trap kind. Content is data, not code: add a trap by creating one of these assets,
    /// never by hard-coding a soak time or a catch list. Create via
    /// Assets ▸ Create ▸ Hidden Harbours ▸ Trap, save in Data/Traps. Full loop design:
    /// design/fish-and-content.md §3.5b (set a baited trap → buoy → soak → gaff the buoy to haul).
    ///
    /// <para><b>Scope (trap arc Build 2 — content only).</b> This Def is the trap's <i>data</i>: what it
    /// can catch, what bait it wants, how long and how deep it soaks. The <b>behaviour</b> — placement,
    /// soak timing, haul, the catch resolver that weights the roll off <see cref="AllowedCatchFishIds"/> and
    /// the loaded bait — is Builds 3/4 and is NOT here. There is deliberately <b>no cost field</b>: buying
    /// or building a trap is a separate economy offer (a Shipwright/gear offer owned by economy-sim), not a
    /// property of the trap itself.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Trap", fileName = "Trap")]
    public class TrapDef : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable, append-only trap id (e.g. \"trap.lobster\"). Never reuse or rename.")]
        public string Id = "trap.lobster";
        public string DisplayName = "Lobster Pot";

        [Header("Art (the owner's painted trap kit drops in here — data, not code)")]
        [Tooltip("The pot DRY — how she reads once picked empty and squared away on the deck (and the trap's " +
                 "identity sprite anywhere one image must stand for the kind). Wood bow-top for the lobster " +
                 "pot, wire mesh for the crab pot.")]
        public Sprite TrapSprite;
        [Tooltip("The surface buoy marking the set trap (what the player gaffs to haul). Ratified canon: buoy " +
                 "COLOUR says WHOSE gear it is — the player's is the YELLOW float. (The world buoy itself is " +
                 "drawn by the Boats-lane presenter off the Core icon key \"buoy.player\"; this slot keeps the " +
                 "trap's own data complete for any per-kind consumer.)")]
        public Sprite BuoySprite;
        [Tooltip("That float's radius where it meets still water, in metres: the curved waterline wraps the " +
                 "body at this width. Read off the pot-float rig (META.<shape>.waterRadius; a test holds them " +
                 "together): spindle 0.084, round 0.1149, spar collar 0.104. 0 = the straight cut.")]
        [Min(0f)] public float BuoyFloatRadiusMeters;
        [Tooltip("How far a trough / a crest may move that float's waterline, in metres (META.<shape>.draft and " +
                 ".freeboard): how far a trough and a crest may move its waterline (GameConfig." +
                 "PotFloatSurfaceFollow sets how much of the wave it rides). 0 = the old cork bob.")]
        [Min(0f)] public float BuoyDraftMeters;
        [Min(0f)] public float BuoyFreeboardMeters;
        [Tooltip("The pot WET — hauled up dripping, rockweed and barnacles still on her (shown on the deck " +
                 "while she still holds animals). Empty = the dry TrapSprite stands in. Append-only art slot " +
                 "for the owner's *Wet.png states.")]
        public Sprite TrapSpriteWet;

        [Tooltip("The pot DRY as a MESH standing on a mesh hull's deck: the trap rig's build baked as a hull " +
                 "fitting (Hidden Harbours > Art > Bake Deck Gear Meshes). Drawn in the hull's own facet pass, so it " +
                 "turns with her, takes her key light and is hidden by her near side pixel for pixel. Empty, or on a " +
                 "sprite hull, = TrapSprite. Append-only art slot.")]
        public HiddenHarbours.Core.HullPropMeshDef PotMesh;
        [Tooltip("The pot WET as a mesh (the same build with its weed and the wet ramps). Empty = PotMesh stands in. " +
                 "Append-only art slot.")]
        public HiddenHarbours.Core.HullPropMeshDef PotMeshWet;

        [Header("Splash (the haul-break burst — pooled one-shot FX, data not code)")]
        [Tooltip("The splash flipbook played ONCE at the buoy when this pot breaks the surface at haul-end, " +
                 "and when a fresh set hits the water (T). Sheet cells in order; empty = no splash (the " +
                 "greybox behaviour). Pivot = the artist's surface point, so frame 0 sits on the waterline.")]
        public Sprite[] SplashBurstFrames = System.Array.Empty<Sprite>();
        [Min(1f)]
        [Tooltip("Frames per second the splash burst plays at (the artist's brief: ~14-18; 16 reads right). " +
                 "A feel knob, not code.")]
        public float SplashBurstFps = 16f;

        [Header("Capacity & catch")]
        [Min(1)]
        [Tooltip("How many ANIMALS a fully soaked pot comes up with (the pot's capacity — one hold unit " +
                 "each). The pot FILLS with the soak: one animal the moment she's ready (SoakHours), up " +
                 "to this many by HoursToFullPot. Raise for a bigger pot; 1 = the old single-catch pot.")]
        public int CapacityUnits = 4;
        [Tooltip("The FishSpeciesDef ids this trap can take (explicit allow-list). The Build 3 resolver rolls " +
                 "the catch from these; each must name a real FishSpeciesDef (content validation checks this).")]
        public string[] AllowedCatchFishIds = { "fish.lobster" };
        [Tooltip("The BaitDef id this trap must be baited with. Names a real BaitDef (validated). The bait's " +
                 "FavorsSpeciesIds soft-weight the Build 3 catch roll.")]
        public string RequiredBaitId = "bait.herring";

        [Header("Weight (a deck of pots is a load — GameConfig.BoatLoad)")]
        [Tooltip("What one of these pots weighs aboard, empty, in kg. Counted in the boat's load while it " +
                 "rides the deck, so a deck stacked with pots slows her and sits her lower. 0 = not yet " +
                 "weighed: the shared assumption GameConfig.BoatLoad.DefaultTrapMassKg (32 kg) applies. " +
                 "A pot asset written before this field existed reads 0 and so takes the assumption.")]
        [Min(0f)] public float MassKg = 0f;

        /// <summary>This pot's mass aboard, kg: its own <see cref="MassKg"/>, else the shared assumption.</summary>
        public float MassAboardKg(in BoatLoadSettings settings)
            => MassKg > 0f ? MassKg : Mathf.Max(0f, settings.DefaultTrapMassKg);

        [Header("Stacking (how she piles on a deck — TrapIso.STACK, per BUILD)")]
        [Tooltip("How far the next pot UP sits, in metres — the pot's own tier step. RIG DATA from " +
                 "TrapIso.STACK[build].step_m: a wooden bow-top needs 0.40 where a wire pot takes 0.38 " +
                 "and a crab CONE nests at 0.52 rather than its full 1.18 height. This rides the TRAP " +
                 "and not the hull, because how far a pot nests is a fact about the pot: a hull's own " +
                 "asset stating a step would be it lying about gear it has never carried. 0 = pots of " +
                 "this kind do not stack.")]
        [Min(0f)] public float StackStepMeters;
        [Tooltip("The per-tier lateral JOG of a real stack, in tier order, from TrapIso.STACK[build].slew " +
                 "— so a pile leans like one instead of being a perfect column. The pattern REPEATS when " +
                 "a stack outgrows it. Empty = a dead-straight column, which is what a cone stack " +
                 "actually is (its rig slew is all zeros).")]
        public int[] StackSlew = System.Array.Empty<int>();
        [Tooltip("What one step of the slew pattern is worth in metres. A shaping knob for the lean, not " +
                 "a capacity: how MANY pots fit is the HULL's data (TrapIso.CAPS on BoatDeckGearDef).")]
        [Min(0f)] public float StackSlewMeters = 0.04f;

        [Header("Deck work (Build 7 — the post-haul pick/sort/band/bait minigame)")]
        [Tooltip("The deck-work ruleset this pot uses once hauled aboard (pick / sort / band / bait — " +
                 "DeckWorkDef, data not code). Append-only opt-in: leave EMPTY and the haul lands the " +
                 "catch instantly, exactly the pre-Build-7 behaviour (older content and tests unchanged).")]
        public DeckWorkDef DeckWork;

        [Header("Soak (greybox placeholders — flag for economy-sim / gameplay tuning)")]
        [Min(0f)]
        [Tooltip("How long the trap must soak before it's worth hauling, in in-game hours. A pot hauled " +
                 "before this comes up EMPTY; at this mark she's ready with her FIRST animal. Greybox.")]
        public float SoakHours = 12f;
        [Min(0f)]
        [Tooltip("How long (in-game hours, from placement) until the pot is expected FULL — the soak-to-" +
                 "fill curve's far end: at SoakHours she holds 1 animal, by here she holds CapacityUnits, " +
                 "each further slot filling on its own deterministic per-pot roll between the two marks. " +
                 "Longer = a slower fill (leave her down to earn the full pot); anything ≤ SoakHours = " +
                 "full the moment she's ready. The owner's main multi-catch pacing knob.")]
        public float HoursToFullPot = 36f;
        [Tooltip("Shallowest depth (m) the trap fishes well. Below this the set is too shoal. Greybox.")]
        public float MinSoakDepthMeters = 3f;
        [Tooltip("Deepest depth (m) the trap fishes well. Beyond this it's out of the species' band. Greybox.")]
        public float MaxSoakDepthMeters = 40f;
    }
}
