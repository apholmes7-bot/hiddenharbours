using System;
using System.Collections.Generic;

namespace HiddenHarbours.Core
{
    /// <summary>What keeps a boat where she lies. Saved as its number: append only.</summary>
    public enum BoatLie
    {
        /// <summary>Nothing: she lies on the ground, or just where she was left.</summary>
        Loose = 0,

        /// <summary>Her painter goes to a point on the ground.</summary>
        LineToTheGround = 1,

        /// <summary>Tied from one of her cleats to one ashore.</summary>
        MadeFast = 2,

        /// <summary>At anchor.</summary>
        Anchored = 3
    }

    /// <summary>
    /// <b>Where one of the player's boats lay when he last slept</b> (save v36, ADR 0072): which boat, in which
    /// region, where, which way her bow points and what holds her. One row per boat; no row means she is at her
    /// home place. What is in and on her is not here: that is saved by boat, as it stands now.
    /// </summary>
    [Serializable]
    public sealed class BoatPlaceDto
    {
        /// <summary>The boat's stable id.</summary>
        public string BoatId = "";

        /// <summary>The region she lies in.</summary>
        public string RegionId = "";

        /// <summary>Her middle, in that region's metres.</summary>
        public float X, Y;

        /// <summary>Where her bow points, compass degrees.</summary>
        public float Heading;

        /// <summary>What holds her (<see cref="BoatLie"/>).</summary>
        public int Lies;

        /// <summary>Tied: the cleat on her the line leaves from.</summary>
        public string BoatCleatId = "";

        /// <summary>Tied: the cleat ashore the line goes to.</summary>
        public string TiedToId = "";

        /// <summary>The far end of whatever holds her: the cleat, the point on the ground, or the anchor.</summary>
        public float HeldX, HeldY;

        /// <summary>Tied: the metres of line between the two cleats.</summary>
        public float LineMetres;

        /// <summary>What holds her; a number this build does not know reads as nothing.</summary>
        public BoatLie Lie => Lies >= (int)BoatLie.Loose && Lies <= (int)BoatLie.Anchored ? (BoatLie)Lies : BoatLie.Loose;
    }

    /// <summary>The rows of <see cref="SaveData.BoatPlaces"/> (v36). Written only when he sleeps, all boats
    /// together (<see cref="BoatPlacesNoting"/>); read when a game is loaded. Keeps no state of its own; null-safe.</summary>
    public static class BoatPlaceRows
    {
        /// <summary>The most rows a save keeps; one per boat, so this is far more than there are boats.</summary>
        public const int Capacity = 64;

        /// <summary>Where <paramref name="boatId"/> lay, or null.</summary>
        public static BoatPlaceDto Find(SaveData save, string boatId)
        {
            if (save?.BoatPlaces == null || string.IsNullOrEmpty(boatId)) return null;
            for (int i = 0; i < save.BoatPlaces.Count; i++)
                if (string.Equals(save.BoatPlaces[i]?.BoatId, boatId, StringComparison.Ordinal)) return save.BoatPlaces[i];
            return null;
        }

        /// <summary>Write where one boat lies, replacing her earlier row. False when the row says nothing usable.</summary>
        public static bool Put(SaveData save, BoatPlaceDto row)
        {
            if (save == null || !Valid(row)) return false;
            save.BoatPlaces ??= new List<BoatPlaceDto>();
            Remove(save, row.BoatId);
            if (save.BoatPlaces.Count >= Capacity) return false;
            save.BoatPlaces.Add(row);
            return true;
        }

        /// <summary>Forget where <paramref name="boatId"/> lay: she is at her home place on the next load.</summary>
        public static void Remove(SaveData save, string boatId)
            => save?.BoatPlaces?.RemoveAll(r => r == null || string.Equals(r.BoatId, boatId, StringComparison.Ordinal));

        /// <summary>The load repair, asset-free and idempotent: rows that name no boat or no place, second rows for
        /// one boat, and rows past the limit are dropped. The boat herself is never touched.</summary>
        public static void Heal(SaveData save)
        {
            if (save == null) return;
            save.BoatPlaces ??= new List<BoatPlaceDto>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            save.BoatPlaces.RemoveAll(r => !Valid(r) || !seen.Add(r.BoatId));
            if (save.BoatPlaces.Count > Capacity) save.BoatPlaces.RemoveRange(Capacity, save.BoatPlaces.Count - Capacity);
            foreach (BoatPlaceDto r in save.BoatPlaces)
            {
                r.BoatCleatId ??= "";
                r.TiedToId ??= "";
                if (!Finite(r.HeldX) || !Finite(r.HeldY)) { r.Lies = (int)BoatLie.Loose; r.HeldX = r.HeldY = 0f; }
                if (!Finite(r.LineMetres)) r.LineMetres = 0f;
            }
        }

        /// <summary>v35 -> v36: the one boat place an older save knows, the boat he slept aboard, becomes her row.
        /// Every other boat has none, and starts at her home place.</summary>
        internal static void FromTheOldRest(SaveData save)
        {
            save.BoatPlaces = new List<BoatPlaceDto>();
            if (!save.RestAboard) return;
            Put(save, new BoatPlaceDto
            {
                BoatId = save.RestBoatHullId, RegionId = save.RestBoatRegion,
                X = save.RestBoatPosX, Y = save.RestBoatPosY, Heading = Compass(-save.RestBoatRotation),
            });
        }

        /// <summary>An angle as compass degrees, 0 to 360.</summary>
        public static float Compass(float degrees) => (degrees % 360f + 360f) % 360f;

        private static bool Valid(BoatPlaceDto r) =>
            r != null && !string.IsNullOrEmpty(r.BoatId) && !string.IsNullOrEmpty(r.RegionId) &&
            Finite(r.X) && Finite(r.Y) && Finite(r.Heading);

        private static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
    }

    /// <summary>
    /// <b>The ice in one boat's hold</b> (save v36, ADR 0072). The ice melts by the clock alone, so the moment it
    /// gives out says both how much there is and how far it has melted. No row means no ice and an open box.
    /// </summary>
    [Serializable]
    public sealed class BoatIceDto
    {
        /// <summary>The boat's stable id.</summary>
        public string BoatId = "";

        /// <summary>The game second the ice gives out; 0 when there is none.</summary>
        public double EndsAtGameSeconds;

        /// <summary>The lid is on.</summary>
        public bool LidOn;
    }

    /// <summary>The rows of <see cref="SaveData.BoatIce"/> (v36), one per boat with ice in her or her lid on. Written
    /// whenever that changes, as her catch is, and not at a rest as her place is. Keeps no state; null-safe.</summary>
    public static class BoatIceRows
    {
        /// <summary>What is in <paramref name="boatId"/>'s hold, or null.</summary>
        public static BoatIceDto Find(SaveData save, string boatId)
        {
            if (save?.BoatIce == null || string.IsNullOrEmpty(boatId)) return null;
            for (int i = 0; i < save.BoatIce.Count; i++)
                if (string.Equals(save.BoatIce[i]?.BoatId, boatId, StringComparison.Ordinal)) return save.BoatIce[i];
            return null;
        }

        /// <summary>Write one boat's ice, replacing her earlier row. No ice and no lid leaves her without a row.</summary>
        public static void Write(SaveData save, string boatId, double endsAtGameSeconds, bool lidOn)
        {
            if (save == null || string.IsNullOrEmpty(boatId)) return;
            Remove(save, boatId);
            var row = new BoatIceDto { BoatId = boatId, EndsAtGameSeconds = endsAtGameSeconds, LidOn = lidOn };
            if (SaysSomething(row)) (save.BoatIce ??= new List<BoatIceDto>()).Add(row);
        }

        /// <summary>Her hold is empty of ice, or she is his no longer.</summary>
        public static void Remove(SaveData save, string boatId)
            => save?.BoatIce?.RemoveAll(r => r == null || string.Equals(r.BoatId, boatId, StringComparison.Ordinal));

        /// <summary>The load repair, idempotent: broken rows, second rows for one boat, and the ice of a boat that is
        /// not his are dropped.</summary>
        public static void Heal(SaveData save)
        {
            if (save == null) return;
            save.BoatIce ??= new List<BoatIceDto>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            save.BoatIce.RemoveAll(r => !SaysSomething(r) || !IsHis(save, r.BoatId) || !seen.Add(r.BoatId));
        }

        internal static bool IsHis(SaveData save, string boatId) =>
            string.Equals(save.ActiveHullId, boatId, StringComparison.Ordinal)
            || (save.OwnedBoats != null && save.OwnedBoats.Contains(boatId));

        private static bool SaysSomething(BoatIceDto r) =>
            r != null && !string.IsNullOrEmpty(r.BoatId)
            && !double.IsNaN(r.EndsAtGameSeconds) && !double.IsInfinity(r.EndsAtGameSeconds)
            && (r.EndsAtGameSeconds > 0d || r.LidOn);
    }

    /// <summary>One animal of the pot on a deck (<see cref="DeckPotDto"/>), in the order it came up. Its size, its
    /// eggs and whether it may be kept follow from the pot's own numbers and are worked out again.</summary>
    [Serializable]
    public sealed class DeckPotAnimalDto
    {
        /// <summary>The species' stable id.</summary>
        public string SpeciesId = "";

        /// <summary>Its weight, kilograms.</summary>
        public float WeightKg;

        /// <summary>In the pot, on the deck, banded or gone back: the number the deck work gives each.</summary>
        public int Fate;

        /// <summary>How often he has reached for it: the next nip is drawn from this.</summary>
        public int GrabAttempts;

        /// <summary>Its place in the row on the deck; -1 when it is not there.</summary>
        public int DeckSlot = -1;
    }

    /// <summary>
    /// <b>The pot being worked on one boat's deck</b> (save v36, ADR 0072): which pot, when and where she was set and
    /// hauled, what came up in her and how far he has got with it. No row means no pot on that deck.
    /// </summary>
    [Serializable]
    public sealed class DeckPotDto
    {
        /// <summary>The boat's stable id.</summary>
        public string BoatId = "";

        /// <summary>The kind of pot.</summary>
        public string TrapDefId = "";

        /// <summary>The pot's own id, and when and where she was set: each animal's size and eggs are drawn from these.</summary>
        public string InstanceId = "";
        public double PlacedAtGameSeconds;
        public string RegionId = "";

        /// <summary>The day she was hauled, which decides what is in season. No days in a season: not known.</summary>
        public int HauledSeason, HauledDayOfSeason, HauledDaysPerSeason;

        /// <summary>Everything that came up in her, whatever has become of it since.</summary>
        public List<DeckPotAnimalDto> Animals = new();

        /// <summary>She is baited again, and with what.</summary>
        public bool Baited;
        public string BaitId = "";
    }

    /// <summary>The rows of <see cref="SaveData.DeckPots"/> (v36), one per boat. Written when a pot comes aboard and
    /// before every save, dropped when she leaves the deck. Keeps no state; null-safe.</summary>
    public static class DeckPotRows
    {
        /// <summary>The pot on <paramref name="boatId"/>'s deck, or null.</summary>
        public static DeckPotDto Find(SaveData save, string boatId)
        {
            if (save?.DeckPots == null || string.IsNullOrEmpty(boatId)) return null;
            for (int i = 0; i < save.DeckPots.Count; i++)
                if (string.Equals(save.DeckPots[i]?.BoatId, boatId, StringComparison.Ordinal)) return save.DeckPots[i];
            return null;
        }

        /// <summary>Write the pot on one boat's deck, replacing her earlier row.</summary>
        public static void Write(SaveData save, DeckPotDto row)
        {
            if (save == null || !Valid(row)) return;
            Remove(save, row.BoatId);
            (save.DeckPots ??= new List<DeckPotDto>()).Add(row);
        }

        /// <summary>That deck is clear, or the boat is his no longer.</summary>
        public static void Remove(SaveData save, string boatId)
            => save?.DeckPots?.RemoveAll(r => r == null || string.Equals(r.BoatId, boatId, StringComparison.Ordinal));

        /// <summary>His pots of <paramref name="trapDefId"/> on the decks of his boats, but for the one on
        /// <paramref name="exceptBoatId"/>.</summary>
        public static int CountOf(SaveData save, string trapDefId, string exceptBoatId)
        {
            int n = 0;
            if (save?.DeckPots == null) return 0;
            for (int i = 0; i < save.DeckPots.Count; i++)
            {
                DeckPotDto r = save.DeckPots[i];
                if (r != null && r.TrapDefId == trapDefId && !string.Equals(r.BoatId, exceptBoatId, StringComparison.Ordinal)) n++;
            }
            return n;
        }

        /// <summary>The load repair, idempotent: rows that name no pot, second rows for one boat, the pot of a boat that
        /// is not his, and a pot that is also set in the water are dropped. The pot herself is his still.</summary>
        public static void Heal(SaveData save)
        {
            if (save == null) return;
            save.DeckPots ??= new List<DeckPotDto>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            save.DeckPots.RemoveAll(r => !Valid(r) || !BoatIceRows.IsHis(save, r.BoatId) || IsSet(save, r.InstanceId) || !seen.Add(r.BoatId));
            foreach (DeckPotDto r in save.DeckPots)
            {
                r.RegionId ??= "";
                r.BaitId ??= "";
                r.Animals ??= new List<DeckPotAnimalDto>();
                foreach (DeckPotAnimalDto a in r.Animals)
                {
                    if (a == null) continue;   // its place in the row counts: the others' sizes are drawn by number
                    a.SpeciesId ??= "";
                    if (float.IsNaN(a.WeightKg) || float.IsInfinity(a.WeightKg) || a.WeightKg < 0f) a.WeightKg = 0f;
                    if (a.GrabAttempts < 0) a.GrabAttempts = 0;
                }
            }
        }

        private static bool IsSet(SaveData save, string instanceId) =>
            save.PlacedTraps != null && save.PlacedTraps.Exists(t => t.InstanceId == instanceId);

        private static bool Valid(DeckPotDto r) =>
            r != null && !string.IsNullOrEmpty(r.BoatId) && !string.IsNullOrEmpty(r.TrapDefId) && !string.IsNullOrEmpty(r.InstanceId)
            && !double.IsNaN(r.PlacedAtGameSeconds) && !double.IsInfinity(r.PlacedAtGameSeconds);
    }

    /// <summary><b>What the switch of one boat's cabin lights is set to</b> (save v36, ADR 0072). No row: he never
    /// touched it, and her lights keep their own rule.</summary>
    [Serializable]
    public sealed class BoatLightsDto
    {
        /// <summary>The boat's stable id.</summary>
        public string BoatId = "";

        /// <summary>1 on, 2 off.</summary>
        public int Setting;
    }

    /// <summary>The rows of <see cref="SaveData.BoatLights"/> (v36), one per boat whose switch he has pressed.</summary>
    public static class BoatLightsRows
    {
        public const int Untouched = 0, On = 1, Off = 2;

        /// <summary>What <paramref name="boatId"/>'s switch is set to; <see cref="Untouched"/> without a row.</summary>
        public static int Of(SaveData save, string boatId)
        {
            if (save?.BoatLights == null || string.IsNullOrEmpty(boatId)) return Untouched;
            for (int i = 0; i < save.BoatLights.Count; i++)
                if (string.Equals(save.BoatLights[i]?.BoatId, boatId, StringComparison.Ordinal)) return save.BoatLights[i].Setting;
            return Untouched;
        }

        /// <summary>He pressed it.</summary>
        public static void Write(SaveData save, string boatId, int setting)
        {
            if (save == null || string.IsNullOrEmpty(boatId)) return;
            Remove(save, boatId);
            if (setting == On || setting == Off)
                (save.BoatLights ??= new List<BoatLightsDto>()).Add(new BoatLightsDto { BoatId = boatId, Setting = setting });
        }

        public static void Remove(SaveData save, string boatId)
            => save?.BoatLights?.RemoveAll(r => r == null || string.Equals(r.BoatId, boatId, StringComparison.Ordinal));

        /// <summary>The load repair, idempotent: broken rows, second rows and those of a boat not his are dropped.</summary>
        public static void Heal(SaveData save)
        {
            if (save == null) return;
            save.BoatLights ??= new List<BoatLightsDto>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            save.BoatLights.RemoveAll(r => r == null || string.IsNullOrEmpty(r.BoatId) || (r.Setting != On && r.Setting != Off)
                                           || !BoatIceRows.IsHis(save, r.BoatId) || !seen.Add(r.BoatId));
        }
    }

    /// <summary>He has slept, and the save is about to be written: whoever knows where his boats lie writes them all
    /// into <see cref="Save"/> now. Nothing else writes them, so a save made at midday leaves the places of the last
    /// rest as they were.</summary>
    public readonly struct BoatPlacesNoting
    {
        public readonly SaveData Save;
        public BoatPlacesNoting(SaveData save) { Save = save; }
    }
}
