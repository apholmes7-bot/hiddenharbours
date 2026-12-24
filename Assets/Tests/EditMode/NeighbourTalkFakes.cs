using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>A clock, a sky and a save the neighbours' talk can be asked about, all moved by hand.</summary>
    internal static class NeighbourTalkFakes
    {
        internal sealed class Clock : IGameClock
        {
            public GameConfig Config;
            public int Day;
            public float Hour;
            public double TotalSeconds => (Day + Hour / 24.0) * (Config != null ? Config.SecondsPerDay : GameConfig.DefaultSecondsPerDay);
            public GameTime Now => new GameTime(TotalSeconds);
            public Season Season => GameCalendar.AtSeconds(TotalSeconds, Config).Season;
            public int Year => 1;
            public int DayIndex => Day;
            public int DayOfSeason => Day + 1;
            public Weekday Weekday => (Weekday)(Day % 7);
            public bool IsMarketDay => false;
            public float HourOfDay => Hour;
            public float DayFraction => Hour / 24f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
        }

        /// <summary>A tide that turns every six hours, and a wind and a view set by hand.</summary>
        internal sealed class Sky : IEnvironmentService, IWaveWindSource, IVisibilitySource
        {
            public float View = 1f;
            public Func<double, float> WindAtHour = _ => 0f;
            public float PerHour = GameConfig.DefaultSecondsPerDay / 24f;
            public int WorldSeed { get; set; } = 12345;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double s) => Mathf.Cos((float)(s / PerHour / 12.0 * 2.0 * Math.PI));
            public WaveWindSample WaveWindAt(double s) => new WaveWindSample(new Vector2(WindAtHour(s / PerHour), 0f), 0f);
            public float VisibilityAt(double s) => View;
        }

        internal sealed class Save : ISaveService, IFlagStore
        {
            public SaveData Data = new SaveData();
            public readonly HashSet<string> Flags = new HashSet<string>(StringComparer.Ordinal);
            public int Writes;
            public SaveData Current => Data;
            public bool GetFlag(string key) => Flags.Contains(key);
            public void SetFlag(string key, bool value) { Writes++; if (value) Flags.Add(key); else Flags.Remove(key); }
            void ISaveService.Save() => Writes++;
            public bool Get(string key) => Flags.Contains(key);
            public void Set(string key, bool value) => SetFlag(key, value);
        }

        /// <summary>Set a flag as the shipped save keeps it: readable by name, and in the save's own list.</summary>
        internal static void Flag(Save save, string key)
        {
            if (save.Flags.Add(key)) save.Data.OnboardingFlags.Add(new SaveFlag(key, true));
        }

        /// <summary>Make a deed so in this save, the way the game itself records it, for one person on one day.</summary>
        internal static void Do(NeighbourDeedDef deed, Save save, string npcId, int day, float secondsPerDay)
        {
            SaveData d = save.Data;
            string key = deed.Keys != null && deed.Keys.Length > 0 ? deed.Keys[0] : "";
            switch (deed.Kind)
            {
                case NeighbourDeedKind.Flags: foreach (string k in deed.Keys) Flag(save, k); break;
                case NeighbourDeedKind.BoatBought: d.OwnedBoats.Add(key); save.Flags.Add(SlipDoryStory.OnTheSlipFlag); break;
                case NeighbourDeedKind.BoatMended:
                case NeighbourDeedKind.BoatAfloat: d.OwnedBoats.Add(key); d.RepairedBoats.Add(key); break;
                case NeighbourDeedKind.SecondBoat: d.OwnedBoats.Add("boat.one"); d.OwnedBoats.Add("boat.two"); break;
                case NeighbourDeedKind.GearOwned: d.OwnedGear.Add(key); break;
                case NeighbourDeedKind.LicenceOwned: d.OwnedLicenses.Add(key); break;
                case NeighbourDeedKind.PhotoTaken: d.Photos.Add(new PhotoRecordDto()); break;
                case NeighbourDeedKind.StorePurchase: d.StorePurchases.Add(new StorePurchaseRowDto { ShopId = key, Units = 1 }); break;
                case NeighbourDeedKind.PotsSet: d.PlacedTraps.Add(new PlacedTrapDto()); break;
                case NeighbourDeedKind.DugOnFlats: d.SpentClamHoles.Add(new SpentClamHoleDto()); break;
                case NeighbourDeedKind.SleptLastNight: d.RestWokeAtSeconds = (day + 0.25) * secondsPerDay; d.RestAboard = false; break;
                case NeighbourDeedKind.GaveThemToday: d.NpcGiftDays.Add(new NpcGiftDayDto { NpcId = npcId, DayIndex = day, Count = 1 }); break;
                case NeighbourDeedKind.Muddy: d.PlayerCleanliness.Dirt = 1f; break;
                default: throw new ArgumentOutOfRangeException(nameof(deed), deed.Kind, "no way to do this deed");
            }
        }
    }
}
