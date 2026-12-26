using UnityEngine;

namespace HiddenHarbours.Fishing
{
    /// <summary>
    /// The pure, deterministic derivations for the post-haul <b>deck work</b> (trap-fishing arc Build 7):
    /// per-animal size, berried flag, and the per-grab nip roll. Static + parameterised — fully
    /// EditMode-testable with no engine state, no clock, no scene.
    ///
    /// <para><b>Seed lineage (rule 5).</b> Every stream starts from the SAME seed the trap's catch was
    /// rolled from — <see cref="StableHash.TrapCatchSeed"/> over (worldSeed, instanceId, placement time) —
    /// then folds the animal's resolved identity (species id + index in the catch), a channel salt
    /// ("size" / "berried" / "nip"), and for nips the attempt index. Same placement facts ⇒ the identical
    /// animals with the identical sizes ⇒ the identical sort, this run and every future run. NOTHING here
    /// reads Time, the wave field, or any hidden global RNG.</para>
    ///
    /// <para><b>The care read (the owner's teeth, kept cozy).</b> A grab's nip chance eases with how FULL
    /// the hold was: release at the quick-grab threshold and you risk the rushed chance; hold to the full
    /// mark and it eases to the careful floor. The ROLL is a pure function of the seeds; only the
    /// THRESHOLD moves with the player's hands — deterministic sim, player-driven skill.</para>
    /// </summary>
    public static class DeckWork
    {
        /// <summary>Channel salt for the per-animal SIZE stream.</summary>
        public const string SizeChannel = "size";
        /// <summary>Channel salt for the per-animal BERRIED stream.</summary>
        public const string BerriedChannel = "berried";
        /// <summary>Channel salt for the per-grab NIP stream (fold the attempt index too).</summary>
        public const string NipChannel = "nip";

        /// <summary>
        /// The stable per-animal hash for one channel: the trap's catch seed (the same lineage the catch
        /// roll used) folded with the animal's resolved species id, its index in the catch, the channel
        /// salt, and the attempt (0 except for nip re-tries). Avalanched for spread. Same inputs ⇒ same
        /// hash, every run (see <see cref="StableHash"/> for why not string.GetHashCode()).
        /// </summary>
        public static uint AnimalHash(int worldSeed, string instanceId, double placementGameTimeSeconds,
                                      string speciesId, int animalIndex, string channel, int attempt = 0)
        {
            unchecked
            {
                uint h = (uint)StableHash.TrapCatchSeed(worldSeed, instanceId, placementGameTimeSeconds);
                h = StableHash.Fold(h, speciesId);
                h = StableHash.Fold(h, animalIndex);
                h = StableHash.Fold(h, channel);
                h = StableHash.Fold(h, attempt);
                return StableHash.Finalize(h);
            }
        }

        /// <summary>Map a hash to a uniform [0,1): the top 24 bits over 2^24 (exact in float — no
        /// precision loss, no modulo bias worth caring about for feel rolls).</summary>
        public static float U01(uint hash) => (hash >> 8) * (1f / 16777216f);

        /// <summary>The animal's deterministic size (mm) from its size-channel hash, uniform across the
        /// rule's sorted window. Equal endpoints collapse to their shared value.</summary>
        public static float SizeMm(uint sizeHash, float sizeMinMm, float sizeMaxMm)
        {
            float lo = Mathf.Min(sizeMinMm, sizeMaxMm);
            float hi = Mathf.Max(sizeMinMm, sizeMaxMm);
            return lo + U01(sizeHash) * (hi - lo);
        }

        /// <summary>The animal's deterministic berried flag from its berried-channel hash. Only a species
        /// that can be berried ever is; chance is clamped to [0,1].</summary>
        public static bool RollBerried(uint berriedHash, bool canBeBerried, float berriedChance01)
            => canBeBerried && U01(berriedHash) < Mathf.Clamp01(berriedChance01);

        /// <summary>How CAREFUL a grab was, 0..1, from how long the hold lasted: 0 at (or under) the
        /// quick-grab threshold, 1 at the full-grab mark, linear between. Degenerate tuning (full ≤ quick)
        /// reads every counted grab as full-care (the forgiving collapse).</summary>
        public static float Care01(float heldSeconds, float quickGrabSeconds, float fullGrabSeconds)
        {
            if (fullGrabSeconds <= quickGrabSeconds) return 1f;
            return Mathf.Clamp01((heldSeconds - quickGrabSeconds) / (fullGrabSeconds - quickGrabSeconds));
        }

        /// <summary>The nip chance for a grab of the given care: the rushed chance eased linearly down to
        /// the careful floor. Both ends clamped to [0,1].</summary>
        public static float NipChance01(float care01, float rushedChance01, float carefulChance01)
            => Mathf.Lerp(Mathf.Clamp01(rushedChance01), Mathf.Clamp01(carefulChance01), Mathf.Clamp01(care01));

        /// <summary>Did THIS grab get nipped? The roll is the attempt's nip-channel hash against the
        /// care-eased chance. Deterministic: same animal + same attempt + same care ⇒ same answer.</summary>
        public static bool RollNip(uint nipHash, float nipChance01)
            => U01(nipHash) < Mathf.Clamp01(nipChance01);

        /// <summary>The size as the gauge reads it and the words say it: whole millimetres, a half up.</summary>
        public static int ShownMm(float sizeMm) => Mathf.FloorToInt(sizeMm + 0.5f);

        /// <summary>The sort verdict: a keeper is at legal size and NOT berried. The size compared is the one he
        /// is told (<see cref="ShownMm"/>): 36 mm at a 36 mm limit is a keeper. (An animal whose species has no
        /// rule never reaches here — it's an always-keeper by convention.)</summary>
        public static bool IsKeeper(float sizeMm, bool berried, float minKeepSizeMm)
            => !berried && ShownMm(sizeMm) >= minKeepSizeMm;

        /// <summary>
        /// The share of a deck job's full time this animal takes: the lightest of its kind
        /// <paramref name="lightShare01"/> of it, the biggest all of it, times the kind's own scale (a crab is
        /// quicker in the hand than a lobster; 0 reads as 1, an unauthored rule).
        /// </summary>
        public static float Handling(float size01, float lightShare01, float kindScale)
            => Mathf.Lerp(Mathf.Clamp01(lightShare01), 1f, Mathf.Clamp01(size01)) * (kindScale > 0f ? kindScale : 1f);

        /// <summary>How much of its time a job takes on the <paramref name="run"/>-th job in a row without a pause
        /// (0 = the first): each one a step quicker, down to the floor.</summary>
        public static float Pace01(int run, float step01, float floor01)
            => Mathf.Max(Mathf.Clamp01(floor01), 1f - Mathf.Max(0, run) * Mathf.Clamp01(step01));

        /// <summary>
        /// Where a waiting keeper lies, measured from the pot, for a boat pointing along <paramref name="axis"/>
        /// (unit, plan). The row runs along the deck on the side of the pot nearer her middle and fans both ways
        /// from the first, so it stays short; nothing lies farther from the pot than
        /// <paramref name="furthest"/>. Pure.
        /// </summary>
        public static Vector2 KeeperPlace(int slot, Vector2 axis, Vector2 potOffset, Vector2 rowOffset,
                                          float spacingUpDeck, float spacingAcrossScreen, float furthest)
        {
            var cross = new Vector2(axis.y, -axis.x);
            float side = Vector2.Dot(potOffset, cross) > 0.01f ? -1f : 1f;
            float aft = Vector2.Dot(potOffset, axis) < -0.01f ? -1f : 1f;   // her middle lies that way from the pot
            int s = Mathf.Max(0, slot);
            float fan = (s + 1) / 2 * (s % 2 == 1 ? -aft : aft);
            // A body is long across the screen and flat up it, so the row needs its length only when it runs across.
            float spacing = Mathf.Lerp(spacingUpDeck, spacingAcrossScreen, Mathf.Abs(axis.x));
            Vector2 place = cross * (side * rowOffset.x) + axis * (aft * rowOffset.y + fan * spacing);
            return Vector2.ClampMagnitude(place, furthest);
        }
    }
}
