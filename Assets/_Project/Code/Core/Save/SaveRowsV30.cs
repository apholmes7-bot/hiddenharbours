using System;
using System.Collections.Generic;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>One thing in one player's hand, as saved</b> (save v30, carried things survive a reload). One row per
    /// occupied hand: a two-handed thing is ONE row with <see cref="Hand"/> = <see cref="CarryHandSide.Both"/>.
    ///
    /// <para><b>Per player.</b> Keyed by <see cref="PlayerKey"/> (<see cref="SavePlayerKeys"/>, the v27 rule), so a
    /// save with more players later adds rows and never moves these.</para>
    ///
    /// <para><b>What the thing is, which one, and what is in it.</b> <see cref="KindId"/> is the kind
    /// (<see cref="ICarriable.DefId"/>: <c>tool.shovel</c>, <c>container.bucket</c>, a fuel container id, or a
    /// species id for a catch in the hand). <see cref="InstanceId"/> is the authored id of the one placed in a
    /// region (<see cref="ISavedCarriable.SaveInstanceId"/>), so the load picks THAT shovel up again instead of
    /// making a second; it is empty for a thing that was never placed (a landed catch), which is rebuilt from
    /// <see cref="Catch"/>. Nothing about the tide, the wind or the weather is kept (rule 5).</para>
    ///
    /// <para>Read and written through <see cref="CarriedItemRows"/>. Flat and JsonUtility-friendly.</para>
    /// </summary>
    [Serializable]
    public sealed class HeldItemDto
    {
        /// <summary>Whose hand (<see cref="SavePlayerKeys"/>).</summary>
        public string PlayerKey = SavePlayerKeys.Local;

        /// <summary>Which hand, as <see cref="CarryHandSide"/>'s stable int: 1 right, 2 left, 3 both.</summary>
        public int Hand;

        /// <summary>The kind of thing (<see cref="ICarriable.DefId"/>).</summary>
        public string KindId = "";

        /// <summary>The placed thing's authored id, or empty for a thing rebuilt from its contents.</summary>
        public string InstanceId = "";

        /// <summary>A pail's catch, or the one catch held in the hand. Empty for a tool or a can.</summary>
        public List<HeldCatchDto> Catch = new List<HeldCatchDto>();

        /// <summary>A fuel can's litres. 0 for anything that holds no fuel.</summary>
        public float Litres;
    }

    /// <summary>
    /// <b>One thing set down on a boat's deck, as saved</b> (save v30). One row per thing, keyed by the deck it
    /// stands on (<see cref="DeckKey"/>, the boat's own answer, <see cref="IDeckSetDown"/>).
    ///
    /// <para>The spot is in the hull's own rig metres (+X starboard, +Y bow, +Z up from the keel) and the
    /// bearing is off the bow, so the thing is back at its deck spot wherever the boat lies after the load.
    /// Only things placed in a region can stand on a deck, so <see cref="InstanceId"/> is never empty.</para>
    ///
    /// <para><b>Shared, not per player:</b> a deck is part of the world (one boat, one deck, in co-op too).</para>
    /// </summary>
    [Serializable]
    public sealed class DeckItemDto
    {
        /// <summary>The deck it stands on (<c>IDeckSetDown</c>'s own key: the hull id for the player's boat).</summary>
        public string DeckKey = "";

        /// <summary>The kind of thing (<see cref="ICarriable.DefId"/>).</summary>
        public string KindId = "";

        /// <summary>The placed thing's authored id.</summary>
        public string InstanceId = "";

        /// <summary>The deck spot in rig metres.</summary>
        public float X, Y, Z;

        /// <summary>Which way it faces off the bow, in degrees.</summary>
        public float Bearing;

        /// <summary>A pail's catch. Empty for a tool or a can.</summary>
        public List<HeldCatchDto> Catch = new List<HeldCatchDto>();

        /// <summary>A fuel can's litres. 0 for anything that holds no fuel.</summary>
        public float Litres;
    }

    /// <summary>
    /// <b>The carried-things rows in the save</b> (v30, <see cref="SaveData.HeldItems"/> and
    /// <see cref="SaveData.DeckItems"/>). Keeps no state of its own; static and null-safe (a null save reads as
    /// no rows and a write to it does nothing). The repair rule lives here so the writers and the load agree.
    /// </summary>
    public static class CarriedItemRows
    {
        private static readonly IReadOnlyList<HeldItemDto> NoHeld = Array.Empty<HeldItemDto>();

        /// <summary>The rows for <paramref name="playerKey"/>'s hands, in saved order (a new list).</summary>
        public static List<HeldItemDto> Held(SaveData save, string playerKey)
        {
            var list = new List<HeldItemDto>();
            if (save?.HeldItems == null) return list;
            string key = SavePlayerKeys.Normalise(playerKey);
            for (int i = 0; i < save.HeldItems.Count; i++)
            {
                HeldItemDto r = save.HeldItems[i];
                if (r != null && string.Equals(SavePlayerKeys.Normalise(r.PlayerKey), key, StringComparison.Ordinal))
                    list.Add(r);
            }
            return list;
        }

        /// <summary>Replace what the save holds for <paramref name="playerKey"/>'s hands with
        /// <paramref name="rows"/> (their player key is set here). Other players' rows are untouched.</summary>
        public static void WriteHeld(SaveData save, string playerKey, IReadOnlyList<HeldItemDto> rows)
        {
            if (save == null) return;
            save.HeldItems ??= new List<HeldItemDto>();
            string key = SavePlayerKeys.Normalise(playerKey);
            for (int i = save.HeldItems.Count - 1; i >= 0; i--)
            {
                HeldItemDto r = save.HeldItems[i];
                if (r == null || string.Equals(SavePlayerKeys.Normalise(r.PlayerKey), key, StringComparison.Ordinal))
                    save.HeldItems.RemoveAt(i);
            }
            rows ??= NoHeld;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i] == null) continue;
                rows[i].PlayerKey = key;
                save.HeldItems.Add(rows[i]);
            }
            DropDeckRowsHeldInHand(save);
        }

        /// <summary>The rows for the deck <paramref name="deckKey"/>, in saved order (a new list).</summary>
        public static List<DeckItemDto> OnDeck(SaveData save, string deckKey)
        {
            var list = new List<DeckItemDto>();
            if (save?.DeckItems == null || string.IsNullOrEmpty(deckKey)) return list;
            for (int i = 0; i < save.DeckItems.Count; i++)
            {
                DeckItemDto r = save.DeckItems[i];
                if (r != null && string.Equals(r.DeckKey, deckKey, StringComparison.Ordinal)) list.Add(r);
            }
            return list;
        }

        /// <summary>Replace what the save holds for the deck <paramref name="deckKey"/> with
        /// <paramref name="rows"/> (their deck key is set here). A thing written here is taken off any OTHER deck's
        /// rows (it can stand on one deck only); other decks' rows are otherwise untouched.</summary>
        public static void WriteDeck(SaveData save, string deckKey, IReadOnlyList<DeckItemDto> rows)
        {
            if (save == null || string.IsNullOrEmpty(deckKey)) return;
            save.DeckItems ??= new List<DeckItemDto>();
            var mine = new HashSet<string>(StringComparer.Ordinal);
            if (rows != null)
                for (int i = 0; i < rows.Count; i++)
                    if (rows[i] != null && !string.IsNullOrEmpty(rows[i].InstanceId)) mine.Add(rows[i].InstanceId);

            for (int i = save.DeckItems.Count - 1; i >= 0; i--)
            {
                DeckItemDto r = save.DeckItems[i];
                if (r == null || string.Equals(r.DeckKey, deckKey, StringComparison.Ordinal) || mine.Contains(r.InstanceId))
                    save.DeckItems.RemoveAt(i);
            }
            if (rows != null)
                for (int i = 0; i < rows.Count; i++)
                {
                    if (rows[i] == null) continue;
                    rows[i].DeckKey = deckKey;
                    save.DeckItems.Add(rows[i]);
                }
            DropDeckRowsHeldInHand(save);
        }

        /// <summary>True when any player's hand row names <paramref name="instanceId"/>.</summary>
        public static bool IsHeld(SaveData save, string instanceId)
        {
            if (save?.HeldItems == null || string.IsNullOrEmpty(instanceId)) return false;
            for (int i = 0; i < save.HeldItems.Count; i++)
                if (save.HeldItems[i] != null &&
                    string.Equals(save.HeldItems[i].InstanceId, instanceId, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>
        /// <b>The load repair</b> for both lists, asset-free and idempotent (called by <see cref="SaveMigration"/>
        /// at every load). A null row, a row with no kind, a hand row naming no hand, a deck row with no deck or
        /// no instance id, or a non-finite spot, bearing or litres is dropped. Within one player a hand is held
        /// once: a later row for a hand already taken (a both-hands row takes both) is dropped. One placed thing
        /// is in one place: a second hand row naming the same instance id is dropped, a deck row naming a thing
        /// in a hand is dropped (the hand wins), and a second deck row for the same thing is dropped. Catch rows
        /// with no species or no quantity are dropped. Ids are never rewritten and nothing is re-ordered.
        /// </summary>
        public static void Heal(SaveData save)
        {
            if (save == null) return;
            save.HeldItems ??= new List<HeldItemDto>();
            save.DeckItems ??= new List<DeckItemDto>();

            var handsTaken = new Dictionary<string, int>(StringComparer.Ordinal);   // player -> bit set
            var placed = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < save.HeldItems.Count; i++)
            {
                HeldItemDto r = save.HeldItems[i];
                int bits = r == null ? 0 : IsOnBack(r) ? BackBit : HandBits(r.Hand);
                if (r == null || bits == 0 || string.IsNullOrEmpty(r.KindId) || !Finite(r.Litres))
                {
                    save.HeldItems.RemoveAt(i--);
                    continue;
                }
                r.PlayerKey = SavePlayerKeys.Normalise(r.PlayerKey);
                r.InstanceId ??= "";
                handsTaken.TryGetValue(r.PlayerKey, out int taken);
                if ((taken & bits) != 0 || (r.InstanceId.Length > 0 && !placed.Add(r.InstanceId)))
                {
                    save.HeldItems.RemoveAt(i--);
                    continue;
                }
                handsTaken[r.PlayerKey] = taken | bits;
                r.Catch = HealCatch(r.Catch);
            }

            for (int i = 0; i < save.DeckItems.Count; i++)
            {
                DeckItemDto r = save.DeckItems[i];
                if (r == null || string.IsNullOrEmpty(r.DeckKey) || string.IsNullOrEmpty(r.KindId) ||
                    string.IsNullOrEmpty(r.InstanceId) || !Finite(r.X) || !Finite(r.Y) || !Finite(r.Z) ||
                    !Finite(r.Bearing) || !Finite(r.Litres) || !placed.Add(r.InstanceId))
                {
                    save.DeckItems.RemoveAt(i--);
                    continue;
                }
                r.Catch = HealCatch(r.Catch);
            }
        }

        /// <summary>The bits of the hands a side takes: right 1, left 2, both 3; anything else 0.</summary>
        public static int HandBits(int hand) => hand switch
        {
            (int)CarryHandSide.Right => 1,
            (int)CarryHandSide.Left => 2,
            (int)CarryHandSide.Both => 3,
            _ => 0,
        };

        // Taken once per player, like a hand.
        private const int BackBit = 4;

        /// <summary>A row with no hand that names a placed tool: the rod or the shovel on his back.</summary>
        public static bool IsOnBack(HeldItemDto row)
            => row != null && row.Hand == (int)CarryHandSide.None && !string.IsNullOrEmpty(row.InstanceId) && MayBeOnBack(row.KindId);

        /// <summary>True for the kinds such a row can hold.</summary>
        public static bool MayBeOnBack(string kindId) => kindId != null && kindId.StartsWith("tool.", StringComparison.Ordinal);

        private static void DropDeckRowsHeldInHand(SaveData save)
        {
            if (save.DeckItems == null || save.HeldItems == null || save.HeldItems.Count == 0) return;
            for (int i = save.DeckItems.Count - 1; i >= 0; i--)
                if (save.DeckItems[i] != null && IsHeld(save, save.DeckItems[i].InstanceId)) save.DeckItems.RemoveAt(i);
        }

        private static List<HeldCatchDto> HealCatch(List<HeldCatchDto> rows)
        {
            rows ??= new List<HeldCatchDto>();
            for (int i = rows.Count - 1; i >= 0; i--)
                if (string.IsNullOrEmpty(rows[i].SpeciesId) || rows[i].Quantity <= 0) rows.RemoveAt(i);
            return rows;
        }

        private static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
    }
}
