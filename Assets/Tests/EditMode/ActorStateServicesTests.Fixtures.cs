using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public partial class ActorStateServicesTests
    {
        // Real Core condition services, fully injected. These DTOs are test memory, never files or
        // additional campaign saves. Production guest persistence requires its own approved slice.
        private sealed class Person
        {
            public readonly MemorySave Save = new MemorySave();
            public readonly TestClock Clock;
            public readonly CatchHands Hands = new CatchHands();
            public readonly Hold Hold = new Hold();
            public readonly PlayerPlace Location;
            public readonly NeedsService Needs;
            public readonly BodyService Body;
            public readonly CleanlinessService Cleanliness;

            public Person(BoatPlace boat = null, TestClock clock = null)
            {
                Clock = clock ?? new TestClock();
                Location = new PlayerPlace(boat ?? new BoatPlace());
                Save.Current.PlayerNeeds = new PlayerNeedsDto
                {
                    Hunger = new NeedStateDto(0.7f, Clock.TotalSeconds),
                    Tiredness = new NeedStateDto(0.6f, Clock.TotalSeconds),
                };
                Save.Current.PlayerBody = new PlayerBodyDto();
                Save.Current.PlayerCleanliness = PlayerCleanlinessDto.CleanAt(Clock.TotalSeconds);
                var needsSettings = new NeedsSettings
                {
                    Hunger = new NeedCurve { RisePerGameHour = 0.1f, MildAt = 0.4f, StrongAt = 0.8f },
                    Tiredness = new NeedCurve { RisePerGameHour = 0.05f, MildAt = 0.5f, StrongAt = 0.9f },
                    WalkFloor = 0.8f, SellFloor = 0.9f, SleepReliefPerGameHour = 0.1f,
                };
                var cleanlinessSettings = new CleanlinessSettings
                {
                    Curve = new NeedCurve { MildAt = 0.4f, StrongAt = 0.8f },
                    Sources = new[] { new DirtSourceRate { Kind = DirtActivity.ClamDigging, PerAction = 0.2f } },
                };
                Cleanliness = new CleanlinessService(() => Save, () => Clock, () => cleanlinessSettings,
                    () => Array.Empty<WashStationDef>(), () => 100d, () => null);
                Needs = new NeedsService(() => Save, () => Clock, () => needsSettings, () => null,
                    () => 100d, () => Body, () => Cleanliness, () => cleanlinessSettings,
                    () => KitchenSettings.Default, () => null);
                Body = new BodyService(() => Save, () => Clock, () => BodySettings.Default,
                    () => needsSettings, () => Needs, () => null, () => 100d,
                    () => StrengthSettings.Default, () => null);
            }

            public ActorStateServices State => new ActorStateServices(Hands, Hold, Needs, Body,
                Cleanliness, Body, Location);

            public byte[] Bytes() => Snapshot(Save.Current.PlayerNeeds, Save.Current.PlayerBody,
                Save.Current.PlayerCleanliness, Hands.Held, Hands.HasCatch, Hold.Items,
                Location.Player, Location.Boat);
        }

        private static void Publish(Person person)
        {
            GameServices.CatchHands = person.Hands;
            GameServices.PlayerHold = person.Hold;
            GameServices.Needs = person.Needs;
            GameServices.Body = person.Body;
            GameServices.Cleanliness = person.Cleanliness;
            GameServices.PlayerStrength = person.Body;
            GameServices.Whereabouts = person.Location;
        }

        private static byte[] Exercise(Person person, ActorStateServices state)
        {
            var item = new CatchItem("fish.test", "Test catch", default, 0.8125f, 13, 0.125f,
                0.25f, new FreshnessState(0.125f, 1250.25d, default));
            var observations = new List<object> { person.Bytes() };
            Assert.That(state.CatchHands.TryPutInHand(item), Is.True);
            Assert.That(state.CatchHands.TryPutInHand(item), Is.False, "a full hand refuses a second catch");
            Assert.That(state.CatchHands.TryPeekHand(out CatchItem peeked), Is.True);
            observations.Add(peeked);
            Assert.That(state.Hold.UsedUnits, Is.EqualTo(0), "addressing does not transfer goods");
            Assert.That(state.CatchHands.TryTakeFromHand(out CatchItem taken), Is.True);
            Assert.That(state.CatchHands.TryTakeFromHand(out _), Is.False);
            Assert.That(state.Hold.TryAdd(taken), Is.True, "explicit hand-to-container operation");
            Assert.That(Snapshot(state.Hold.Items[0]), Is.EqualTo(Snapshot(item)));
            Assert.That(state.Body.ChooseShape(0.65f, 1.05f), Is.True);
            Assert.That(state.Body.Eat(0.2f, state.Whereabouts.Player.LocalPosition,
                state.Whereabouts.Player.RegionId), Is.EqualTo(MealOutcome.Eaten));
            state.Cleanliness.ReportAction(DirtActivity.ClamDigging);
            double bedtime = person.Clock.T;
            person.Clock.T += 150d;
            state.Needs.SleepSince(bedtime);
            observations.Add(state.Needs.Level(NeedKind.Hunger));
            observations.Add(state.Needs.Level(NeedKind.Tiredness));
            observations.Add(state.Needs.Level(NeedKind.Dirtiness));
            observations.Add(state.Body.MassKg);
            observations.Add(state.Body.StomachMeals);
            observations.Add(state.Strength.RodStrength);
            observations.Add(state.Strength.CarryCapacityKg);
            observations.Add(person.Bytes());
            return Snapshot(observations);
        }

        // A deterministic test encoding of public fields, not the game's save serializer. Float and
        // double bits, strings, list order and every DTO field are compared without tolerances.
        private static byte[] Snapshot(params object[] values)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            foreach (object value in values) WriteFields(writer, value);
            writer.Flush();
            return stream.ToArray();
        }

        private static void WriteFields(BinaryWriter writer, object value)
        {
            writer.Write(value != null);
            if (value == null) return;
            Type type = value.GetType();
            writer.Write(type.FullName);
            if (type.IsEnum) { writer.Write(Convert.ToInt32(value)); return; }
            switch (value)
            {
                case bool b: writer.Write(b); return;
                case byte b: writer.Write(b); return;
                case int i: writer.Write(i); return;
                case float f: writer.Write(f); return;
                case double d: writer.Write(d); return;
                case string s: writer.Write(s); return;
                case IEnumerable sequence:
                    object[] items = sequence.Cast<object>().ToArray();
                    writer.Write(items.Length);
                    foreach (object item in items) WriteFields(writer, item);
                    return;
            }
            FieldInfo[] fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance)
                .OrderBy(f => f.Name, StringComparer.Ordinal).ToArray();
            Assert.That(fields, Is.Not.Empty, "snapshot must not silently omit " + type.FullName);
            writer.Write(fields.Length);
            foreach (FieldInfo field in fields)
            {
                writer.Write(field.Name);
                WriteFields(writer, field.GetValue(value));
            }
        }

        private sealed class MemorySave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) => Assert.Fail("No flag or persistence work is authorized here.");
            public void Save() => Assert.Fail("No save writer may run in a personal service lookup.");
        }

        private sealed class TestClock : IGameClock
        {
            public double T = 1000d;
            public double TotalSeconds => T;
            public GameTime Now => default;
            public Season Season => default;
            public int Year => 1;
            public int DayIndex => 0;
            public int DayOfSeason => 1;
            public Weekday Weekday => default;
            public bool IsMarketDay => false;
            public float HourOfDay => 10f;
            public float DayFraction => 10f / 24f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
        }

        private sealed class CatchHands : ICatchHands
        {
            public CatchItem Held;
            public bool HasCatch;
            public bool TryPutInHand(in CatchItem item)
            {
                if (HasCatch) return false;
                Held = item;
                HasCatch = true;
                return true;
            }
            public bool TryPeekHand(out CatchItem item)
            { item = HasCatch ? Held : default; return HasCatch; }
            public bool TryTakeFromHand(out CatchItem item)
            {
                if (!TryPeekHand(out item)) return false;
                Held = default;
                HasCatch = false;
                return true;
            }
        }

        private sealed class Hold : IHold
        {
            private readonly List<CatchItem> _items = new List<CatchItem>();
            public int CapacityUnits => 3;
            public int UsedUnits => _items.Count;
            public IReadOnlyList<CatchItem> Items => _items;
            public bool TryAdd(CatchItem item)
            {
                if (UsedUnits == CapacityUnits) return false;
                _items.Add(item);
                return true;
            }
            public void Clear() => _items.Clear();
        }

        private sealed class BoatPlace { public Whereabouts Place; }

        private sealed class PlayerPlace : IWorldWhereabouts
        {
            private readonly BoatPlace _boat;
            public PlayerPlace(BoatPlace boat) { _boat = boat; }
            public Whereabouts Player { get; set; } = new Whereabouts("region.start", new Vector2(3f, 7f), 45f);
            public Whereabouts Boat => _boat.Place;
            public void RestoreBoat(Whereabouts boat) => _boat.Place = boat;
        }

        private sealed class Purse : IWallet
        {
            public int Money { get; private set; }
            public void Add(int amount) => Money += amount;
            public bool TrySpend(int amount)
            {
                if (amount > Money) return false;
                Money -= amount;
                return true;
            }
        }
    }
}
