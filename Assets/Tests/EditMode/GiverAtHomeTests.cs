using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Owner 2026-12-03: a villager who holds a dory supply can be asked about it wherever he meets them. Away
    /// from home they say they have something at home for him and when to come, and those hours are read from
    /// their routine, never written into the line; at home, in those hours, it is handed over. And the keepers
    /// answer a knock at night.
    /// </summary>
    public class GiverAtHomeTests
    {
        const string RunPath = "Assets/_Project/Data/Resources/NpcSupplies/SupplyRunStPetersDory.asset";
        const float SampleStepHours = 0.25f;

        static RoutineEntry Block(float hour, string station) => new RoutineEntry { StartHour = hour, StationId = station };

        // ---- the hours, from a day ----------------------------------------------------------------

        [Test]
        public void TheHoursAtHome_AreTheBlocksAtHome_JoinedAndRunningPastMidnight()
        {
            var day = new[] { Block(7f, "door"), Block(10f, "bench"), Block(13f, "door"), Block(17f, "bench"), Block(20f, "in") };
            List<GiverHours.Window> door = GiverHours.WindowsAt(day, new[] { "door" });
            Assert.That(door.Select(w => (w.From, w.To)), Is.EqualTo(new[] { (7f, 10f), (13f, 17f) }));
            Assert.That(GiverHours.Phrase(door),
                Is.EqualTo("from seven till ten in the morning, or from one till five in the afternoon"));

            List<GiverHours.Window> home = GiverHours.WindowsAt(day, new[] { "door", "in" });
            Assert.That(home.Select(w => (w.From, w.To)), Is.EqualTo(new[] { (13f, 17f), (20f, 10f) }), "the night and the morning are one span");
            Assert.That(home[1].Contains(2f) && home[1].Contains(9.9f) && !home[1].Contains(10f), Is.True);

            Assert.That(GiverHours.IsAt(day, 8f, new[] { "door" }), Is.True);
            Assert.That(GiverHours.IsAt(day, 11f, new[] { "door" }), Is.False);
            Assert.That(GiverHours.IsAt(day, 3f, new[] { "in" }), Is.True, "before the first block it is still last night's");

            var always = GiverHours.WindowsAt(day, new[] { "door", "bench", "in" });
            Assert.That(always.Count == 1 && always[0].AllDay, Is.True);
            Assert.That(GiverHours.WindowsAt(day, new[] { "nowhere" }), Is.Empty);
        }

        [Test]
        public void TheClockWords_ReadLikeSomeoneSpeaking()
        {
            Assert.That(GiverHours.ClockWords(7f), Is.EqualTo("seven"));
            Assert.That(GiverHours.ClockWords(8.5f), Is.EqualTo("half past eight"));
            Assert.That(GiverHours.ClockWords(21.75f), Is.EqualTo("quarter to ten"));
            Assert.That(GiverHours.ClockWords(13.25f), Is.EqualTo("quarter past one"));
            Assert.That(GiverHours.ClockWords(12f), Is.EqualTo("noon"));
            Assert.That(GiverHours.ClockWords(0f), Is.EqualTo("midnight"));
            Assert.That(GiverHours.Phrase(new GiverHours.Window(7f, 8.5f)), Is.EqualTo("from seven till half past eight in the morning"));
            Assert.That(GiverHours.Phrase(new GiverHours.Window(6f, 21f)), Is.EqualTo("from six in the morning till nine in the evening"));
            Assert.That(GiverHours.Phrase(new GiverHours.Window(20f, 10f)), Is.EqualTo("from eight in the evening till ten in the morning"));
            Assert.That(GiverHours.Phrase(new GiverHours.Window(10f, 12f)), Is.EqualTo("from ten in the morning till noon"));
        }

        [Test]
        public void AChangedRoutine_ChangesTheWords()
        {
            var gift = ScriptableObject.CreateInstance<SupplyGiftDef>();
            var routine = ScriptableObject.CreateInstance<RoutineDef>();
            try
            {
                routine.Entries = new[] { Block(7f, "door"), Block(8.5f, "shop"), Block(21.5f, "in") };
                gift.GiverRoutine = routine;
                gift.HomeStationIds = new[] { "door" };
                gift.AwayLines = new[] { "Come by {when}." };
                Assert.That(gift.AwayLinesFor(Weekday.Monday)[0], Is.EqualTo("Come by from seven till half past eight in the morning."));
                routine.Entries = new[] { Block(9f, "door"), Block(11f, "shop"), Block(21.5f, "in") };
                Assert.That(gift.AwayLinesFor(Weekday.Monday)[0], Is.EqualTo("Come by from nine till eleven in the morning."));
                routine.WeeklyDays = new[] { new RoutineWeeklyDay { Weekday = Weekday.Sunday,
                    Entries = new[] { Block(14f, "door"), Block(16f, "shop"), Block(21.5f, "in") } } };
                Assert.That(gift.AwayLinesFor(Weekday.Sunday)[0], Is.EqualTo("Come by from two till four in the afternoon."), "a day of its own");
                Assert.That(gift.IsHomeAt(Weekday.Sunday, 15f), Is.True);
                Assert.That(gift.IsHomeAt(Weekday.Monday, 15f), Is.False);
            }
            finally { Object.DestroyImmediate(gift); Object.DestroyImmediate(routine); }
        }

        // ---- the three givers, as shipped -----------------------------------------------------------

        sealed class MemorySave : ISaveService
        {
            public SaveData Current { get; set; } = new SaveData();
            public int Writes;
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
            public void Save() => Writes++;
        }

        static SupplyRunDef Run()
        {
            var run = AssetDatabase.LoadAssetAtPath<SupplyRunDef>(RunPath);
            Assert.That(run, Is.Not.Null, RunPath);
            return run;
        }

        static IEnumerable<float> Day()
        {
            for (float h = 0f; h < 24f; h += SampleStepHours) yield return h;
        }

        [Test]
        public void EachGiver_HasARoutine_HomeStationsOnIt_AndAnAwayLineWithNoHourOfItsOwn()
        {
            foreach (SupplyGiftDef gift in Run().Gifts)
            {
                Assert.That(gift.GiverRoutine, Is.Not.Null, gift.Id + " has no routine to tell home from away");
                Assert.That(gift.GiverRoutine.Npc != null && gift.GiverRoutine.Npc.Id == gift.GiverNpcId, Is.True,
                    gift.Id + ": the routine is not the giver's");
                Assert.That(gift.HomeStationIds, Is.Not.Empty, gift.Id);
                string[] used = GiverHours.DayOf(gift.GiverRoutine, Weekday.Monday).Select(e => e.StationId).ToArray();
                foreach (string s in gift.HomeStationIds) Assert.That(used, Does.Contain(s), gift.Id + ": home " + s + " is not on the routine");
                foreach (string s in gift.CallAt) Assert.That(gift.HomeStationIds, Does.Contain(s), gift.Id + ": a calling place that is not home");
                Assert.That(gift.AwayLines, Is.Not.Empty, gift.Id);
                Assert.That(string.Join(" ", gift.AwayLines), Does.Contain(GiverHours.WhenToken), gift.Id + ": the away line never says when");
                Assert.That(string.Join(" ", gift.AwayLines), Does.Not.Match(@"\b(one|two|three|four|five|six|seven|eight|nine|ten|eleven|twelve|noon|morning|afternoon|evening)\b"),
                    gift.Id + ": the away line gives an hour of its own, which a changed routine would leave untrue");
                foreach (object day in System.Enum.GetValues(typeof(Weekday)))
                    Assert.That(GiverHours.WindowsAt(GiverHours.DayOf(gift.GiverRoutine, (Weekday)day), gift.CallAt), Is.Not.Empty,
                        gift.Id + " is never home to callers on " + day);
            }
        }

        [Test]
        public void EachGiver_AwayFromHome_SaysWhenToCome_AndGivesNothing_ThenAtHomeHandsItOver()
        {
            var routines = new List<RoutineDef>();
            try
            {
                foreach (SupplyGiftDef shipped in Run().Gifts)
                {
                    // A keeper who never leaves the post is still held to the branch: a copy of the day with an
                    // errand in it, so the away words are tested for every giver.
                    var gift = Object.Instantiate(shipped);
                    routines.Add(gift.GiverRoutine = Object.Instantiate(shipped.GiverRoutine));
                    float away = Day().Cast<float?>().FirstOrDefault(h => !gift.IsHomeAt(Weekday.Monday, h.Value)) ?? -1f;
                    if (away < 0f)
                    {
                        RoutineEntry[] e = gift.GiverRoutine.Entries;
                        var errand = e.ToList();
                        int i = errand.FindIndex(x => gift.CallAt.Contains(x.StationId));
                        float start = (e[i].StartHour + (i + 1 < e.Length ? e[i + 1].StartHour : 24f)) * 0.5f;
                        errand.Insert(i + 1, Block(start, "station.test.errand"));
                        errand.Insert(i + 2, Block(start + SampleStepHours * 2f, e[i].StationId));
                        gift.GiverRoutine.Entries = errand.Where(x => x.StartHour < 24f).OrderBy(x => x.StartHour).ToArray();
                        away = start + SampleStepHours;
                        Assert.That(shipped.IsHomeAt(Weekday.Monday, away), Is.True, shipped.Id + ": on the shipped day they are home all day");
                    }
                    float home = Day().First(h => GiverHours.IsAt(GiverHours.DayOf(gift.GiverRoutine, Weekday.Monday), h, gift.CallAt));

                    var save = new MemorySave();
                    string before = JsonUtility.ToJson(save.Current);
                    string[] said = SupplyRunTalk.Give(gift, save, null, null, Weekday.Monday, away);
                    Assert.That(said, Is.EqualTo(gift.AwayLinesFor(Weekday.Monday)), gift.Id + " away from home");
                    string all = string.Join(" ", said);
                    Assert.That(all, Does.Not.Contain(GiverHours.WhenToken));
                    Assert.That(all, Does.Contain(GiverHours.Phrase(GiverHours.WindowsAt(gift.GiverRoutine.Entries, gift.CallAt))));
                    Assert.That(JsonUtility.ToJson(save.Current), Is.EqualTo(before), gift.Id + ": nothing is given away from home");
                    Assert.That(save.Writes, Is.EqualTo(0));

                    // At home the gift goes to the giving (no hands here, so it is the hands-full answer): the
                    // away words are not said.
                    string[] atHome = SupplyRunTalk.Give(gift, save, null, null, Weekday.Monday, home);
                    Assert.That(atHome, Is.Not.EqualTo(gift.AwayLinesFor(Weekday.Monday)), gift.Id + " at home at " + home);
                    Object.DestroyImmediate(gift);
                }
            }
            finally { foreach (var r in routines) Object.DestroyImmediate(r); }
        }

        [Test]
        public void Rose_IsAwayAtThePostOffice_AndHomeOnHerStepFirstThing()
        {
            SupplyGiftDef rose = Run().Gifts.Single(g => g.GiverNpcId == "npc.rose_macisaac");
            Assert.That(rose.IsHomeAt(Weekday.Monday, 10f), Is.False, "at the post office counter");
            Assert.That(rose.IsHomeAt(Weekday.Monday, 7.5f), Is.True, "on her own step with the tea");
            Assert.That(string.Join(" ", rose.AwayLinesFor(Weekday.Monday)), Does.Contain("from seven till half past eight in the morning"));
            SupplyGiftDef odile = Run().Gifts.Single(g => g.GiverNpcId == "npc.odile_marchand");
            Assert.That(odile.IsHomeAt(Weekday.Monday, 11f), Is.False, "at the lookout bench");
            Assert.That(odile.IsHomeAt(Weekday.Monday, 23f), Is.True, "indoors, and she answers a knock");
            SupplyGiftDef alban = Run().Gifts.Single(g => g.GiverNpcId == "npc.alban_doucet");
            Assert.That(Day().All(h => alban.IsHomeAt(Weekday.Monday, h)), Is.True, "the keeper never leaves the station");
        }
    }
}
