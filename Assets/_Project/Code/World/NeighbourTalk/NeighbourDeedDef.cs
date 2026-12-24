using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>Where the save already keeps a deed.</summary>
    public enum NeighbourDeedKind
    {
        /// <summary>Every flag in Keys is set.</summary>
        Flags = 0,
        /// <summary>The boat in Keys is his: bought, not the free dory of an old save.</summary>
        BoatBought = 1,
        /// <summary>The boat in Keys has been mended.</summary>
        BoatMended = 2,
        /// <summary>The boat in Keys has been mended and has left the slip.</summary>
        BoatAfloat = 3,
        /// <summary>He owns at least two boats.</summary>
        SecondBoat = 4,
        /// <summary>The gear in Keys is his.</summary>
        GearOwned = 5,
        /// <summary>The licence in Keys is his.</summary>
        LicenceOwned = 6,
        /// <summary>There is a photograph in the album.</summary>
        PhotoTaken = 7,
        /// <summary>He has bought something at a store.</summary>
        StorePurchase = 8,
        /// <summary>He has a pot in the water.</summary>
        PotsSet = 9,
        /// <summary>There are holes of his on the flats.</summary>
        DugOnFlats = 10,
        /// <summary>He slept in a bed ashore and woke today.</summary>
        SleptLastNight = 11,
        /// <summary>He has given THIS person something today.</summary>
        GaveThemToday = 12,
        /// <summary>He is muddy now.</summary>
        Muddy = 13,
    }

    /// <summary>
    /// One deed a neighbour may speak of, as data. It only ever READS the save: nothing is written for it.
    /// A deed the save does not keep has no asset here, and so no line can claim it.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/NPC/Neighbour Deed", fileName = "NeighbourDeed")]
    public sealed class NeighbourDeedDef : ScriptableObject
    {
        [Tooltip("Stable id, append-only (neighbour_deed.snake_case).")]
        public string Id = "neighbour_deed.example";

        [Tooltip("In plain words, for whoever writes the lines. Never shown.")]
        public string Note = "";

        public NeighbourDeedKind Kind;

        [Tooltip("The flags, boat, gear or licence it looks for. Empty for the kinds that need none.")]
        public string[] Keys = Array.Empty<string>();

        [Tooltip("At most this many neighbours speak of it on one day; they take turns by the day. " +
                 "0 = no limit, for a thing between him and one person.")]
        [Min(0)] public int SpeakersPerDay = 3;

        /// <summary>Is it so, for this save, at this game second, before this person?</summary>
        public bool IsDone(ISaveService save, IFlagStore flags, string npcId, double nowSeconds, float secondsPerDay, float muddyFrom)
        {
            if (Kind == NeighbourDeedKind.Flags)
            {
                if (flags == null || Keys == null || Keys.Length == 0) return false;
                foreach (string key in Keys)
                    if (string.IsNullOrEmpty(key) || !flags.Get(key)) return false;
                return true;
            }
            SaveData data = save?.Current;
            if (data == null) return false;
            int day = secondsPerDay > 0f ? (int)Math.Floor(nowSeconds / secondsPerDay) : 0;
            switch (Kind)
            {
                // An old save's free dory is in OwnedBoats too and was never bought. A bought one lies on the
                // slip until she is mended.
                case NeighbourDeedKind.BoatBought:
                    return Has(data.OwnedBoats) && (Has(data.RepairedBoats) || SlipDoryStory.IsOnTheSlip(save));
                case NeighbourDeedKind.BoatMended: return Has(data.RepairedBoats);
                case NeighbourDeedKind.BoatAfloat: return Has(data.RepairedBoats) && !SlipDoryStory.IsOnTheSlip(save);
                case NeighbourDeedKind.SecondBoat: return data.OwnedBoats != null && data.OwnedBoats.Count > 1;
                case NeighbourDeedKind.GearOwned: return Has(data.OwnedGear);
                case NeighbourDeedKind.LicenceOwned: return Has(data.OwnedLicenses);
                case NeighbourDeedKind.PhotoTaken: return data.Photos != null && data.Photos.Count > 0;
                case NeighbourDeedKind.StorePurchase: return BoughtAt(data);
                case NeighbourDeedKind.PotsSet: return data.PlacedTraps != null && data.PlacedTraps.Count > 0;
                case NeighbourDeedKind.DugOnFlats: return data.SpentClamHoles != null && data.SpentClamHoles.Count > 0;
                case NeighbourDeedKind.SleptLastNight:
                    return data.RestWokeAtSeconds > 0.0 && !data.RestAboard && secondsPerDay > 0f &&
                           (int)Math.Floor(data.RestWokeAtSeconds / secondsPerDay) == day;
                case NeighbourDeedKind.GaveThemToday: return GaveToday(data, npcId, day);
                // HIS mud, from the save that is spoken to: how dirty he was, and what the hours since have added.
                case NeighbourDeedKind.Muddy:
                    return CleanlinessMath.DirtAt(data.PlayerCleanliness, GameServices.CleanlinessSettings, default, nowSeconds,
                                                  secondsPerDay / RoutineSchedule.HoursPerDay) >= muddyFrom;
                default: return false;
            }
        }

        bool Has(List<string> list) => list != null && Keys != null && Keys.Length > 0 && list.Contains(Keys[0]);

        bool BoughtAt(SaveData data)
        {
            if (data.StorePurchases == null || Keys == null || Keys.Length == 0) return false;
            foreach (StorePurchaseRowDto row in data.StorePurchases)
                if (row != null && row.Units > 0 && string.Equals(row.ShopId, Keys[0], StringComparison.Ordinal)) return true;
            return false;
        }

        // The saved rows are read, not the GiftLedger: the ledger tidies the save when it is asked.
        static bool GaveToday(SaveData data, string npcId, int day)
        {
            if (data.NpcGiftDays == null) return false;
            for (int i = 0; i < data.NpcGiftDays.Count; i++)
            {
                NpcGiftDayDto row = data.NpcGiftDays[i];
                if (row != null && row.DayIndex == day && row.Count > 0 &&
                    string.Equals(row.NpcId, npcId, StringComparison.Ordinal)) return true;
            }
            return false;
        }
    }
}
