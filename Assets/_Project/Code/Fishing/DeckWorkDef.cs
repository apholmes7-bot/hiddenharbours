using UnityEngine;

namespace HiddenHarbours.Fishing
{
    /// <summary>Which greybox silhouette a deck animal wears until the owner's art lands. The rock-crab
    /// sprite slot is empty project-wide, so BOTH shapes ship as simple code-built silhouettes — a rule's
    /// <see cref="SpeciesDeckRule.AnimalSprite"/> replaces the silhouette with no code change.</summary>
    public enum DeckAnimalShape
    {
        /// <summary>Long body, tail fan, two fat claws — the lobster read.</summary>
        Lobster = 0,
        /// <summary>Wide oval, legs out both sides — the crab read.</summary>
        Crab = 1,
    }

    /// <summary>
    /// The post-haul <b>deck-work</b> rules, as data (ADR 0003) — the owner's pick / sort / band / bait
    /// minigame that starts when a hauled pot lands on the deck (trap-fishing arc Build 7). One asset =
    /// one ruleset; a <see cref="TrapDef"/> opts in by referencing one (a trap without one keeps the old
    /// instant-land haul). Create via Assets ▸ Create ▸ Hidden Harbours ▸ Deck Work; lives in Data/Traps.
    ///
    /// <para><b>Everything the owner might tune is here (rules 2+6).</b> The honest-fishery sort rules
    /// (legal minimum size, berried hens go back) and the size distributions are per-species DATA in
    /// <see cref="SpeciesRules"/> — never code. The feel numbers (hold lengths, nip chances, splash arc,
    /// deck layout) are fields with tooltips. The pot's wet/dry sprites are slots the owner's painted art
    /// drops into with no code change (greybox falls back to the TrapDef's sprite, then a code-built box).</para>
    ///
    /// <para><b>Determinism note (rule 5).</b> Nothing here rolls anything — these are the parameters the
    /// pure <see cref="DeckWork"/> derivations read. Per-animal size / berried / nip streams are hashed
    /// off the SAME seed lineage as the trap's catch (worldSeed + instanceId + placement time), never off
    /// Time or the wave field.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Deck Work", fileName = "DeckWork")]
    public class DeckWorkDef : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable, append-only id (e.g. \"deckwork.pot\"). Never reuse or rename.")]
        public string Id = "deckwork.pot";
        public string DisplayName = "Pot deck work";

        [Header("Pot art (ruleset-wide OVERRIDE — the per-kind art lives on the TrapDef)")]
        [Tooltip("Ruleset-wide override: the pot as it lands on deck, dripping (shown while she still holds " +
                 "animals). Leave EMPTY to use the trap's own wet/dry art (TrapDef.TrapSpriteWet / " +
                 "TrapSprite — wood vs wire read apart); a sprite here forces every pot on this ruleset to " +
                 "the same look. Last fallback is a code-built greybox box.")]
        public Sprite PotSpriteWet;
        [Tooltip("Ruleset-wide override: the pot dried off on deck (shown once she's been picked empty). " +
                 "Empty = the trap's own TrapSprite, then the wet chain.")]
        public Sprite PotSpriteDry;

        [Header("Working reach (walk-to, diegetic — no menus)")]
        [Min(0.1f)]
        [Tooltip("How close (m) the deck-walking player must stand to the pot / a keeper to work it. " +
                 "Forgiving on a small deck; tighten it and you must really stand over the work.")]
        public float WorkReachMeters = 1.2f;

        [Header("The grab (pick an animal out — HOLD, resolve on release)")]
        [Min(0.01f)]
        [Tooltip("Shortest hold (s) that counts as a grab at all — releases quicker than this do nothing " +
                 "(no attempt, no nip roll).")]
        public float QuickGrabSeconds = 0.15f;
        [Min(0.05f)]
        [Tooltip("Hold length (s) that reads as a FULL, careful grab — the care read: hold this long " +
                 "before releasing and the nip chance eases to its careful floor. Between quick and full, " +
                 "care scales linearly.")]
        public float FullGrabSeconds = 0.9f;
        [Range(0f, 1f)]
        [Tooltip("Nip chance for a RUSHED grab (released right at the quick-grab threshold) — the P5 " +
                 "teeth. A nip costs only time: recoil, the animal stays in the pot, try again.")]
        public float NipChanceRushed01 = 0.55f;
        [Range(0f, 1f)]
        [Tooltip("Nip chance for a FULL, careful grab — the reward for patience. Keep a little above 0 " +
                 "so even a careful hand gets caught now and then (cozy, but with teeth).")]
        public float NipChanceCareful01 = 0.06f;
        [Min(0f)]
        [Tooltip("How long (s) a nip locks the hands out — the recoil beat before the next try.")]
        public float NipRecoilSeconds = 0.8f;
        [Min(0f)]
        [Tooltip("How far (m) the grabbed animal visibly LIFTS out of the pot as the hold matures — the " +
                 "diegetic care read (no meter): a full lift means a full, safe grab. Visual only.")]
        public float GrabLiftMeters = 0.35f;

        [Header("Banding a keeper (second short hold — a keeper only counts once banded)")]
        [Min(0.05f)]
        [Tooltip("How long (s) the banding hold takes. It completes at this mark (no care roll — banding " +
                 "is deft, not dangerous) and the keeper lands in the hold, sellable.")]
        public float BandSeconds = 0.7f;

        [Header("Re-baiting the emptied pot (physical deck work; consumes one bait from stock)")]
        [Min(0.05f)]
        [Tooltip("How long (s) the baiting hold takes. Completing it consumes ONE of the trap's required " +
                 "bait from the locker (SaveData.BaitStock) and the pot reads ready to set (T).")]
        public float BaitSeconds = 1.0f;

        [Header("Splash-out (shorts and berried hens go back over the side)")]
        [Min(0.05f)]
        [Tooltip("How long (s) the little over-the-side arc plays. Visual only — the sort outcome is " +
                 "already decided.")]
        public float SplashOutSeconds = 0.7f;
        [Min(0f)]
        [Tooltip("How far (m) the returned animal arcs from the deck to the water. Visual only.")]
        public float SplashOutDistanceMeters = 1.6f;
        [Min(0f)]
        [Tooltip("How high (m) the arc goes for the heaviest animal; a light one flies higher. Visual only.")]
        public float SplashArcHeightMeters = 0.35f;

        [Header("Weight and rhythm (a big one takes both hands, a crab a flick)")]
        [Range(0.1f, 1f)]
        [Tooltip("The share of every hand time (pick, band, throw) the smallest of a kind takes; the biggest " +
                 "takes all of it. 1 = every animal the same.")]
        public float LightHandling01 = 0.6f;
        [Range(0f, 0.5f)]
        [Tooltip("How much quicker each pick or band goes when it follows the last without a pause. 0 = no rhythm.")]
        public float RhythmStep01 = 0.1f;
        [Range(0.1f, 1f)]
        [Tooltip("The quickest a run of work gets, as a share of the ordinary time.")]
        public float RhythmFloor01 = 0.7f;
        [Min(0f)]
        [Tooltip("How long (s) the hands may be empty before the run is broken. A nip breaks it at once.")]
        public float RhythmWindowSeconds = 1.2f;
        [Min(0f)]
        [Tooltip("How long (s) a picked keeper takes from the pot down to its place on the deck. Visual only: the " +
                 "hands are free at once.")]
        public float SetDownSeconds = 0.2f;
        [Min(0f)]
        [Tooltip("How long (s) a banded keeper takes from the deck into his hands and away. Visual only.")]
        public float StowSeconds = 0.18f;

        [Header("When she cannot be worked on (nothing ever stands in the way for good)")]
        [Min(0.05f)]
        [Tooltip("How long (s) a hold puts an empty pot away when there is no bait aboard for her.")]
        public float StowPotSeconds = 0.6f;
        [Min(0.05f)]
        [Tooltip("How long (s) a second hold on a keeper there is no room for lets it go over the side. Longer " +
                 "than banding, so it is never an accident.")]
        public float LetGoSeconds = 1.0f;

        [Header("Deck layout (where the work sits on the boat — world-axis offsets from the boat root)")]
        [Tooltip("Where the hauled pot lands on the deck, as an offset (m) from the boat's position. Keep " +
                 "its magnitude inside the deck's shortest half-extent so it reads on the hull at every " +
                 "drawn heading (the snap-directional deck turns; a small offset stays aboard).")]
        public Vector2 PotDeckOffset = new Vector2(0f, 0.55f);
        [Tooltip("Where the FIRST picked keeper waits for banding, as an offset (m) from the pot in the boat's own " +
                 "frame: x across the deck toward her middle, y along the deck (minus = toward her middle).")]
        public Vector2 KeeperRowOffset = new Vector2(0.45f, -0.25f);
        [Min(0f)]
        [Tooltip("Spacing (m) between waiting keepers when the row runs up the screen, one behind another.")]
        public float KeeperSpacingMeters = 0.3f;
        [Min(0f)]
        [Tooltip("Spacing (m) between waiting keepers when the row runs across the screen, head to tail.")]
        public float KeeperLengthMeters = 0.5f;

        [Header("Species sort rules (the honest fishery — data, not code)")]
        [Tooltip("One rule per species this pot can land. An animal with no rule is always a keeper " +
                 "(nothing gates it back) — content validation requires a rule for every species the " +
                 "TrapDefs that use this ruleset can catch.")]
        public SpeciesDeckRule[] SpeciesRules = System.Array.Empty<SpeciesDeckRule>();

        [Header("Open seasons by port (the honest fishery's calendar — data, not code)")]
        [Tooltip("Per-region open seasons for the species this pot lands (one FishingSeasonDef asset per " +
                 "species + region). Out of season where the pot was SET, a would-be keeper goes back over " +
                 "the side. A species/region with no entry here is open all year.")]
        public FishingSeasonDef[] Seasons = System.Array.Empty<FishingSeasonDef>();

        /// <summary>Whether <paramref name="speciesId"/> may be kept in <paramref name="regionId"/> on
        /// <paramref name="date"/> under this ruleset's <see cref="Seasons"/> (pure; see
        /// <see cref="FishingSeasonMath"/>).</summary>
        public bool IsInSeason(string speciesId, string regionId, in SeasonDate date)
            => FishingSeasonMath.IsOpen(Seasons, speciesId, regionId, in date);

        /// <summary>Find the sort rule for a species id (ordinal-ignore-case, the id convention).
        /// Returns false when the species has no rule — the caller treats it as an always-keeper.</summary>
        public bool TryGetRule(string speciesId, out SpeciesDeckRule rule)
        {
            if (SpeciesRules != null && !string.IsNullOrEmpty(speciesId))
            {
                for (int i = 0; i < SpeciesRules.Length; i++)
                {
                    if (string.Equals(SpeciesRules[i].SpeciesId, speciesId, System.StringComparison.OrdinalIgnoreCase))
                    {
                        rule = SpeciesRules[i];
                        return true;
                    }
                }
            }
            rule = default;
            return false;
        }
    }

    /// <summary>
    /// The per-species deck-sort rule: the legal gauge and the deterministic size/berried distributions.
    /// A row of a <see cref="DeckWorkDef"/> (data, not code — tune the fishery here).
    /// </summary>
    [System.Serializable]
    public struct SpeciesDeckRule
    {
        [Tooltip("The FishSpeciesDef id this rule applies to (e.g. \"fish.lobster\").")]
        public string SpeciesId;

        [Tooltip("The legal minimum size (mm — carapace for lobster, shell width for crab). Anything " +
                 "under goes back over the side, value zero (the honest-fishery read).")]
        public float MinKeepSizeMm;

        [Tooltip("Smallest size (mm) the deterministic per-animal size roll can produce.")]
        public float SizeMinMm;

        [Tooltip("Largest size (mm) the roll can produce. Keep the window straddling MinKeepSizeMm so " +
                 "both shorts and keepers actually occur.")]
        public float SizeMaxMm;

        [Tooltip("Can this species come up BERRIED (carrying eggs)? Lobster hens do; a berried animal " +
                 "always goes back regardless of size.")]
        public bool CanBeBerried;

        [Range(0f, 1f)]
        [Tooltip("Chance an animal of this species is berried (only read when CanBeBerried). " +
                 "Deterministic per animal — same trap, same haul, same hen.")]
        public float BerriedChance01;

        [Tooltip("Greybox silhouette shape while no sprite is authored (lobster vs crab must read apart).")]
        public DeckAnimalShape Shape;

        [Tooltip("The owner's painted animal sprite (the still) — drops in over the code-built silhouette, " +
                 "no code change. Empty = silhouette. With CrawlFrames authored this is the resting frame " +
                 "the splash-out arc carries.")]
        public Sprite AnimalSprite;

        [Tooltip("The crawl / tail-flip LOOP (the deck sheet's frames 0-5, in order) a keeper plays while it " +
                 "waits on the deck. Empty = the still AnimalSprite / silhouette (the greybox behaviour). " +
                 "Append-only art slot.")]
        public Sprite[] CrawlFrames;

        [Min(0f)]
        [Tooltip("Frames per second the crawl loop plays at. 0 freezes on the first frame. A feel knob.")]
        public float CrawlFps;

        [Tooltip("The REAR pose (the deck sheet's frame 6) — shown while the animal is being picked out of " +
                 "the pot (the diegetic lift). Empty = the still AnimalSprite / silhouette.")]
        public Sprite RearSprite;

        [Tooltip("The DEFEND pose, claws up and gaping (the deck sheet's frame 7) — flashed at the pot when " +
                 "a rushed grab gets NIPPED (the recoil beat). Empty = the still AnimalSprite / silhouette.")]
        public Sprite DefendSprite;

        [Min(0f)]
        [Tooltip("How long this kind takes in the hand against the ruleset's times (a crab is quicker than a " +
                 "lobster). 0 = 1.")]
        public float HandlingScale;

        [Tooltip("The kind's art by size, true to the ruled size. The row with the largest FromSizeMm at or under " +
                 "the size he is told is worn; never a row that starts on the other side of the gauge. Empty = the " +
                 "one look above.")]
        public SizedDeckArt[] Sizes;

        /// <summary>The art row for an animal shown at <paramref name="shownMm"/>, a berried hen's own row when
        /// there is one. False with no row (the rule's own sprites are worn).</summary>
        public bool TryGetArt(int shownMm, bool berried, out SizedDeckArt art)
        {
            art = default;
            bool found = false;
            for (int i = 0; Sizes != null && i < Sizes.Length; i++)
            {
                SizedDeckArt row = Sizes[i];
                if (row.Still == null || row.FromSizeMm > shownMm || (row.Berried && !berried)) continue;
                bool better = !found || row.FromSizeMm > art.FromSizeMm ||
                              (row.FromSizeMm == art.FromSizeMm && row.Berried == berried);
                if (better) { art = row; found = true; }
            }
            return found;
        }
    }

    /// <summary>One size's look on the deck (a row of <see cref="SpeciesDeckRule.Sizes"/>).</summary>
    [System.Serializable]
    public struct SizedDeckArt
    {
        [Tooltip("The smallest size (mm, as he is told it) that wears this row.")]
        public int FromSizeMm;
        [Tooltip("A hen carrying eggs: worn only by a berried animal.")]
        public bool Berried;
        public Sprite Still;
        [Tooltip("The crawl loop, in order.")]
        public Sprite[] Crawl;
        public Sprite Rear;
        public Sprite Defend;
    }
}
