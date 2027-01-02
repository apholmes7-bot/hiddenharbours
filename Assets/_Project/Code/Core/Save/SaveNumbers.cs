using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace HiddenHarbours.Core
{
    /// <summary>One small number the save keeps (v36), under a registered key (<see cref="SaveNumberKeys"/>).</summary>
    [Serializable]
    public sealed class SaveNumberDto
    {
        public string Key = "";
        public double Value;
    }

    /// <summary>
    /// The one place the save's small numbers (<see cref="SaveData.Numbers"/>) are read and written. Like the yes/no
    /// notes, but with a value. A missing key is an answer of its own, and means what the game did before the number
    /// was kept: it is never read as 0 unless the caller says so. Nothing here writes to disk; the next save does.
    /// </summary>
    public static class SaveNumbers
    {
        public static bool TryGet(SaveData save, string key, out double value)
        {
            SaveNumberDto row = Find(save, key);
            value = row != null ? row.Value : 0d;
            return row != null;
        }

        public static double Get(SaveData save, string key, double missing) =>
            TryGet(save, key, out double value) ? value : missing;

        /// <summary>False, changing nothing, for no save, a key no family covers, or a value that is not a number.</summary>
        public static bool Set(SaveData save, string key, double value)
        {
            if (save == null || double.IsNaN(value) || double.IsInfinity(value)) return false;
            SaveNumberDto row = Find(save, key);
            if (row == null)
            {
                if (!SaveNumberKeys.IsRegistered(key)) return false;
                row = new SaveNumberDto { Key = key };
                (save.Numbers ??= new List<SaveNumberDto>()).Add(row);
            }
            row.Value = value;
            return true;
        }

        public static bool Remove(SaveData save, string key)
        {
            SaveNumberDto row = Find(save, key);
            return row != null && save.Numbers.Remove(row);
        }

        private static SaveNumberDto Find(SaveData save, string key)
        {
            if (save?.Numbers == null || string.IsNullOrEmpty(key)) return null;
            foreach (SaveNumberDto row in save.Numbers)
                if (row != null && string.Equals(row.Key, key, StringComparison.Ordinal)) return row;
            return null;
        }

        /// <summary>The load repair: no row without a key or a real value, one row per key (the first). A key this
        /// build does not know is kept: it belongs to a newer one.</summary>
        internal static void Heal(SaveData save)
        {
            var rows = save.Numbers ??= new List<SaveNumberDto>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            rows.RemoveAll(r => r == null || string.IsNullOrEmpty(r.Key) || double.IsNaN(r.Value) ||
                                double.IsInfinity(r.Value) || !seen.Add(r.Key));
        }
    }

    /// <summary>
    /// The register of the save's number keys: every family, and the only place a key is put together. The same list,
    /// in words, is docs/architecture/save-number-keys.md; a test holds the two together and proves that no key can
    /// belong to two families. <b>Append-only:</b> a published key is never renamed and never given another meaning.
    /// What has a place, a list or contents does not belong here.
    /// </summary>
    public static class SaveNumberKeys
    {
        public const int MaxLength = 128;

        public readonly struct Family
        {
            /// <summary>The key with its parts in angle brackets, as the register writes it.</summary>
            public readonly string Form;
            internal readonly Regex Shape;

            internal Family(string form, string shape)
            {
                Form = form;
                Shape = new Regex("^" + shape + "$", RegexOptions.CultureInvariant);
            }
        }

        private const string Word = "[a-z0-9_]+", Id = Word + @"(?:\." + Word + ")*";

        private static readonly Family[] s_families =
        {
            new Family("market.<market>.supply.<kind of fish>", @"market\." + Word + @"\.supply\." + Word),
            new Family("market.<market>.settled_day", @"market\." + Word + @"\.settled_day"),
            new Family("said.<player>.line.<line>", "said\\." + Id + @"\.line\." + Id),
            new Family("headlamp.<player>.worn", @"headlamp\." + Id + @"\.worn"),
            new Family("headlamp.<player>.lit", @"headlamp\." + Id + @"\.lit"),
            new Family("mending.<job>.minutes", @"mending\." + Id + @"\.minutes"),
            new Family("coupled.<vehicle>.to.<trailer>", @"coupled\.vehicle\." + Word + @"\.to\.trailer\." + Word),
            new Family("dirtloop.<loop>.best.<vehicle>", @"dirtloop\." + Word + @"\.best\.vehicle\." + Word),
            new Family("dirtloop.<loop>.paid_day", @"dirtloop\." + Word + @"\.paid_day"),
            new Family("cafe.<cafe>.price.<dish>", @"cafe\." + Word + @"\.price\." + Word),
            new Family("cafe.<cafe>.jar", @"cafe\." + Word + @"\.jar"),
            new Family("cafe.<cafe>.soup", @"cafe\." + Word + @"\.soup"),
            new Family("cafe.<cafe>.soup_day", @"cafe\." + Word + @"\.soup_day"),
            new Family("cafe.<cafe>.lesson", @"cafe\." + Word + @"\.lesson"),
            new Family("cafe.<cafe>.meal_day", @"cafe\." + Word + @"\.meal_day"),
        };

        public static IReadOnlyList<Family> Families => s_families;

        public static bool IsRegistered(string key)
        {
            if (string.IsNullOrEmpty(key) || key.Length > MaxLength) return false;
            foreach (Family family in s_families) if (family.Shape.IsMatch(key)) return true;
            return false;
        }

        /// <summary>How much of one kind of fish a market still has lying from his selling.</summary>
        public static string MarketSupply(string market, string kind) => "market." + market + ".supply." + kind;

        /// <summary>The day number (0 is the first) a market's supply was last worked down to.</summary>
        public static string MarketSettledDay(string market) => "market." + market + ".settled_day";

        /// <summary>The day number a neighbour last said this line to this player.</summary>
        public static string Said(string playerKey, string lineId) =>
            "said." + SavePlayerKeys.Normalise(playerKey) + ".line." + lineId;

        /// <summary>1 while the lamp is on his head.</summary>
        public static string HeadlampWorn(string playerKey) => "headlamp." + SavePlayerKeys.Normalise(playerKey) + ".worn";

        /// <summary>1 while its beam is switched on.</summary>
        public static string HeadlampLit(string playerKey) => "headlamp." + SavePlayerKeys.Normalise(playerKey) + ".lit";

        /// <summary>Game minutes of work done on a mending job that is not finished.</summary>
        public static string MendingMinutes(string jobId) => "mending." + jobId + ".minutes";

        /// <summary>1 while this trailer hangs on this vehicle. Both are placement keys, as in the vehicle rows.</summary>
        public static string Coupled(string vehicleInstanceId, string trailerInstanceId) =>
            "coupled." + vehicleInstanceId + ".to." + trailerInstanceId;

        /// <summary>Best time round a dirt loop on one machine, in whole tenths of a second; smaller is better.
        /// <paramref name="loopId"/> is "dirtloop.…", <paramref name="vehicleId"/> the model's id, "vehicle.…".</summary>
        public static string DirtLoopBest(string loopId, string vehicleId) => loopId + ".best." + vehicleId;

        /// <summary>The day number (0 is the first) the loop's daily coins were last paid.</summary>
        public static string DirtLoopPaidDay(string loopId) => loopId + ".paid_day";

        /// <summary>Coins asked for one dish. <paramref name="cafeId"/> is "cafe.…", here and below.</summary>
        public static string CafePrice(string cafeId, string dish) => cafeId + ".price." + dish;

        /// <summary>Coins put in the till, all days together.</summary>
        public static string CafeJar(string cafeId) => cafeId + ".jar";

        /// <summary>Bowls left in the pot on the day <see cref="CafeSoupDay"/> names.</summary>
        public static string CafeSoup(string cafeId) => cafeId + ".soup";

        public static string CafeSoupDay(string cafeId) => cafeId + ".soup_day";

        /// <summary>1 he was shown the serving, 2 he has served somebody.</summary>
        public static string CafeLesson(string cafeId) => cafeId + ".lesson";

        /// <summary>The day number he last ate the meal a helper is given.</summary>
        public static string CafeMealDay(string cafeId) => cafeId + ".meal_day";
    }
}
