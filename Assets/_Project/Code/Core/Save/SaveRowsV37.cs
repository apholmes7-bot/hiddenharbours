using System;
using System.Collections.Generic;

namespace HiddenHarbours.Core
{
    /// <summary>A whole number under a name. A name may come more than once: then the order counts.</summary>
    [Serializable]
    public sealed class NamedCountDto
    {
        public string Name = "";
        public long Value;

        public NamedCountDto() { }
        public NamedCountDto(string name, long value) { Name = name; Value = value; }
    }

    /// <summary>A word under a name.</summary>
    [Serializable]
    public sealed class NamedWordDto
    {
        public string Name = "", Text = "";

        public NamedWordDto() { }
        public NamedWordDto(string name, string text) { Name = name; Text = text; }
    }

    /// <summary>
    /// <b>One thing standing on a laid out ground</b> (save v37, ADR 0073): a rack on a lot, a table in a room, a machine on a
    /// floor. Which ground, what it is, its square and heading, what is in it; and whatever else its kind remembers, by name.
    /// </summary>
    [Serializable]
    public sealed class PlacedThingDto
    {
        /// <summary>The ground it stands on (<see cref="PlacedGroundDto.Ground"/>).</summary>
        public string Ground = "";
        /// <summary>What it is, by its stable id.</summary>
        public string Kind = "";
        /// <summary>Its own number on that ground (<see cref="PlacedGroundRows.NewId"/>), for a thing that is one of its kind: a painted
        /// chest. Empty where only its square counts. Given once; no other thing of the ground ever gets it.</summary>
        public string Id = "";
        /// <summary>Its first square. Level 0 is the ground itself.</summary>
        public int Col, Row, Level;
        /// <summary>Quarter turns, 0 to 3.</summary>
        public int Facing;
        /// <summary>What is in it, each kind of goods by name.</summary>
        public List<NamedCountDto> Goods = new();
        /// <summary>What else it remembers, in numbers.</summary>
        public List<NamedCountDto> Numbers = new();
        /// <summary>And in words.</summary>
        public List<NamedWordDto> Words = new();
    }

    /// <summary>A load set down in the open on a ground, or in somebody's arms.</summary>
    [Serializable]
    public sealed class PlacedLoadDto
    {
        public string Goods = "";
        public int Count;
        /// <summary>The thing it was before it was lifted, by id; empty when it is only goods.</summary>
        public string From = "";
        /// <summary>Where it lies, in squares from the ground's back left corner.</summary>
        public float Across, Down;
        /// <summary>On which level. 0 is the ground itself.</summary>
        public int Level;
        /// <summary>Its own number, as <see cref="PlacedThingDto.Id"/>: a chest keeps it from the floor into his arms and back.</summary>
        public string Id = "";
        /// <summary>What is in the thing he carries, each kind of goods by name.</summary>
        public List<NamedCountDto> Inside = new();
        /// <summary>What else it remembers, as it would standing: in numbers, and in words.</summary>
        public List<NamedCountDto> Numbers = new();
        public List<NamedWordDto> Words = new();
        /// <summary>It is in the player's arms.</summary>
        public bool Held;
        /// <summary>Whose arms.</summary>
        public string PlayerKey = SavePlayerKeys.Local;
    }

    /// <summary>Where something was carried off, and when.</summary>
    [Serializable]
    public sealed class PlacedPatchDto
    {
        public string Kind = "";
        public int Col, Row, Facing, Day;
    }

    /// <summary>
    /// <b>One laid out ground</b> (save v37, ADR 0073): a lot, a room, a factory floor. No line means it is as it was first
    /// found. What stands on it is in <see cref="SaveData.PlacedThings"/>, by the same id.
    /// </summary>
    [Serializable]
    public sealed class PlacedGroundDto
    {
        /// <summary>Its stable id.</summary>
        public string Ground = "";
        /// <summary>It has been laid out, and the line and the rows say how it is. Without this the line only says something about
        /// the ground, such as that he bought it, and the ground itself is as it was found.</summary>
        public bool LaidOut;
        /// <summary>The last number given to a thing of this ground.</summary>
        public long LastId;
        /// <summary>The moment it was worked up to, in seconds of its own days of 24 hours. Nights after it are worked out on the load.</summary>
        public long LastTime;
        public List<NamedCountDto> Numbers = new();
        public List<NamedWordDto> Words = new();
        /// <summary>Its rough grass, square by square; empty where none grows.</summary>
        public string Grass = "";
        public List<PlacedPatchDto> Patches = new();
        public List<PlacedLoadDto> Loads = new();
    }

    /// <summary>
    /// The rows of <see cref="SaveData.PlacedGrounds"/> and <see cref="SaveData.PlacedThings"/> (v37). A ground is always
    /// written whole, its line and its things together, so nothing of an earlier writing is left behind. Ids, goods and names
    /// this build does not know stay as they are. Keeps no state of its own; null-safe.
    /// </summary>
    public static class PlacedGroundRows
    {
        /// <summary>The line of a ground, or null when it is as it was found.</summary>
        public static PlacedGroundDto Find(SaveData save, string ground)
        {
            if (save?.PlacedGrounds == null || string.IsNullOrEmpty(ground)) return null;
            foreach (PlacedGroundDto line in save.PlacedGrounds) if (line != null && Same(line.Ground, ground)) return line;
            return null;
        }

        /// <summary>What stands on a ground, in the order it was written.</summary>
        public static List<PlacedThingDto> Things(SaveData save, string ground)
        {
            var found = new List<PlacedThingDto>();
            if (save?.PlacedThings == null || string.IsNullOrEmpty(ground)) return found;
            foreach (PlacedThingDto thing in save.PlacedThings) if (thing != null && Same(thing.Ground, ground)) found.Add(thing);
            return found;
        }

        /// <summary>Write one ground, in place of all that was written of it before.</summary>
        public static void Put(SaveData save, PlacedGroundDto line, IReadOnlyList<PlacedThingDto> things)
        {
            if (save == null || line == null || string.IsNullOrEmpty(line.Ground)) return;
            Remove(save, line.Ground);
            save.PlacedGrounds.Add(line);
            if (things == null) return;
            foreach (PlacedThingDto thing in things)
            {
                thing.Ground = line.Ground;
                save.PlacedThings.Add(thing);
            }
        }

        /// <summary>A number for a thing of this ground that no other ever had or will have.</summary>
        public static string NewId(PlacedGroundDto line)
            => (++line.LastId).ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>A ground is as it was found again.</summary>
        public static void Remove(SaveData save, string ground)
        {
            if (save == null || string.IsNullOrEmpty(ground)) return;
            save.PlacedGrounds ??= new List<PlacedGroundDto>();
            save.PlacedThings ??= new List<PlacedThingDto>();
            save.PlacedGrounds.RemoveAll(line => line == null || Same(line.Ground, ground));
            save.PlacedThings.RemoveAll(thing => thing == null || Same(thing.Ground, ground));
        }

        /// <summary>The load repair, asset-free and idempotent: rows that name no ground or no kind go, a second line for one
        /// ground goes, and so does a second row for the same thing (kind, level, square, heading and id all alike). Nothing else is dropped.</summary>
        public static void Heal(SaveData save)
        {
            if (save == null) return;
            save.PlacedGrounds ??= new List<PlacedGroundDto>();
            save.PlacedThings ??= new List<PlacedThingDto>();
            var lines = new HashSet<string>(StringComparer.Ordinal);
            save.PlacedGrounds.RemoveAll(line => line == null || string.IsNullOrEmpty(line.Ground) || !lines.Add(line.Ground));
            foreach (PlacedGroundDto line in save.PlacedGrounds)
            {
                line.Numbers = Healed(line.Numbers);
                line.Words = Healed(line.Words);
                line.Grass ??= "";
                line.Patches ??= new List<PlacedPatchDto>();
                line.Patches.RemoveAll(patch => patch == null || string.IsNullOrEmpty(patch.Kind));
                line.Loads ??= new List<PlacedLoadDto>();
                line.Loads.RemoveAll(load => load == null || string.IsNullOrEmpty(load.Goods) || load.Count <= 0);
                foreach (PlacedLoadDto load in line.Loads)
                {
                    load.From ??= "";
                    load.Id ??= "";
                    load.Inside = Healed(load.Inside);
                    load.Numbers = Healed(load.Numbers);
                    load.Words = Healed(load.Words);
                    Raise(line, load.Id);
                    load.PlayerKey = SavePlayerKeys.Normalise(load.PlayerKey);
                    if (!Finite(load.Across) || !Finite(load.Down)) load.Across = load.Down = 0f;
                }
            }
            var things = new HashSet<(string, string, int, int, int, int, string)>();
            save.PlacedThings.RemoveAll(t => t == null || string.IsNullOrEmpty(t.Ground) || string.IsNullOrEmpty(t.Kind)
                                             || !things.Add((t.Ground, t.Kind, t.Level, t.Col, t.Row, t.Facing, t.Id ?? "")));
            foreach (PlacedThingDto thing in save.PlacedThings)
            {
                thing.Id ??= "";
                Raise(Find(save, thing.Ground), thing.Id);
                thing.Goods = Healed(thing.Goods);
                thing.Numbers = Healed(thing.Numbers);
                thing.Words = Healed(thing.Words);
            }
        }

        // A number in use is never given again, whatever the line says.
        private static void Raise(PlacedGroundDto line, string id)
        {
            if (line != null && long.TryParse(id, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out long used))
                line.LastId = Math.Max(line.LastId, used);
        }

        private static List<NamedCountDto> Healed(List<NamedCountDto> rows)
        {
            rows ??= new List<NamedCountDto>();
            rows.RemoveAll(row => row == null || string.IsNullOrEmpty(row.Name));
            return rows;
        }

        private static List<NamedWordDto> Healed(List<NamedWordDto> rows)
        {
            rows ??= new List<NamedWordDto>();
            rows.RemoveAll(row => row == null || string.IsNullOrEmpty(row.Name));
            foreach (NamedWordDto row in rows) row.Text ??= "";
            return rows;
        }

        private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.Ordinal);
        private static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
    }
}
