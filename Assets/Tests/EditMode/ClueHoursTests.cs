using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The clues that send the player to the dory's three givers must be true. A line that gives hours
    /// ("mornings", "after one") carries those hours as data (<see cref="ClueHint.Hours"/>), and each claim is
    /// held to the giver's routine on every kind of day the routine has. And every giver, and someone on
    /// every rung of every ladder, keeps a day on the giver's island, so the round can be made in week one.
    ///
    /// <para>The routine is read as authored: a block runs from its StartHour to the next one's. The few
    /// minutes of walking and jitter after a StartHour are not a lie the player can catch.</para>
    /// </summary>
    public class ClueHoursTests
    {
        const float SampleStepHours = 0.25f;
        const string MendingSuppliesFolder = "Assets/_Project/Data/Resources/DoryMending/Supplies";

        /// <summary>Words that tell the player WHEN: plural day parts, "by day", "first thing", and a clock
        /// hour after from/after/before/until. A singular "night" is a sky ("on a clear night") and "all day"
        /// is a habit ("watches birds all day"), not a timetable, so neither is on the list.</summary>
        static readonly Regex GivesHours = new Regex(
            @"\b(mornings|afternoons|evenings|nights|early morning|late morning|of an evening|of a morning|" +
            @"by day|first thing|over midday|at midday|at noon|at night)\b|" +
            @"\b(from|after|before|until|till)\s+(one|two|three|four|five|six|seven|eight|nine|ten|eleven|twelve|noon|\d{1,2})\b",
            RegexOptions.IgnoreCase);

        static List<T> LoadAll<T>() where T : ScriptableObject
            => AssetDatabase.FindAssets("t:" + typeof(T).Name)
                            .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g)))
                            .Where(a => a != null).ToList();

        static RoutineDef RoutineOf(List<RoutineDef> routines, string npcId)
            => routines.FirstOrDefault(r => r.Npc != null && r.Npc.Id == npcId);

        /// <summary>Every kind of day the routine has: the ordinary day and each weekday that differs.</summary>
        static IEnumerable<(string name, RoutineEntry[] entries)> Days(RoutineDef r)
        {
            yield return ("the ordinary day", r.Entries);
            if (r.WeeklyDays == null) yield break;
            foreach (RoutineWeeklyDay d in r.WeeklyDays) yield return (d.Weekday.ToString(), d.Entries);
        }

        /// <summary>The block in force at <paramref name="hour"/>: the last one started; before the first
        /// start, the day's last block (it wraps midnight).</summary>
        static RoutineEntry BlockAt(RoutineEntry[] entries, float hour)
        {
            int at = entries.Length - 1;
            for (int i = 0; i < entries.Length; i++)
                if (entries[i].StartHour <= hour) at = i;
            return entries[at];
        }

        /// <summary>The hours a claim covers, sampled, running past midnight when To is below From.</summary>
        static IEnumerable<float> Samples(ClueWhereabouts c)
        {
            float span = c.ToHour > c.FromHour ? c.ToHour - c.FromHour : c.ToHour + 24f - c.FromHour;
            for (float t = 0f; t < span - 1e-4f; t += SampleStepHours)
                yield return (c.FromHour + t) % 24f;
        }

        static IEnumerable<(ClueLadderDef ladder, int rung, ClueHint hint)> Hints()
        {
            foreach (ClueLadderDef l in LoadAll<ClueLadderDef>())
                for (int r = 0; r < (l.Rungs?.Length ?? 0); r++)
                    foreach (ClueHint h in l.Rungs[r].Hints ?? new ClueHint[0])
                        yield return (l, r, h);
        }

        [Test]
        public void ALineThatGivesHours_CarriesThemAsData()
        {
            var bare = Hints().Where(x => GivesHours.IsMatch(x.hint.Line ?? "") && (x.hint.Hours == null || x.hint.Hours.Length == 0))
                              .Select(x => $"{x.ladder.Id} rung {x.rung + 1}, {x.hint.NpcId}: \"{x.hint.Line}\"").ToList();
            Assert.That(Hints().Any(), "no clue ladders found: the rule would pass on nothing");
            Assert.That(bare, Is.Empty, "these lines tell the player when, but carry no Hours to check them by");
        }

        [Test]
        public void EveryHourAClueGives_IsWhereTheGiversRoutineHasThem()
        {
            List<RoutineDef> routines = LoadAll<RoutineDef>();
            var wrong = new List<string>();
            int checkedClaims = 0;
            foreach (var (ladder, rung, hint) in Hints())
            {
                if (hint.Hours == null || hint.Hours.Length == 0) continue;
                string giver = ladder.Gift != null ? ladder.Gift.GiverNpcId : null;
                RoutineDef r = RoutineOf(routines, giver);
                if (r == null) { wrong.Add($"{ladder.Id}: giver {giver} has no routine to check {hint.NpcId}'s hours by"); continue; }
                foreach (ClueWhereabouts c in hint.Hours)
                {
                    checkedClaims++;
                    Assert.That(c.FromHour, Is.Not.EqualTo(c.ToHour), $"{ladder.Id}, {hint.NpcId}: an empty window");
                    foreach (var (day, entries) in Days(r))
                    {
                        float bad = Samples(c).Cast<float?>().FirstOrDefault(h => BlockAt(entries, h.Value).StationId != c.StationId) ?? -1f;
                        if (bad >= 0f)
                            wrong.Add($"{ladder.Id} rung {rung + 1}, {hint.NpcId} says {giver} is at {c.StationId} " +
                                      $"{c.FromHour}-{c.ToHour}, but on {day} at {bad:0.##}h the routine has them at " +
                                      $"{BlockAt(entries, bad).StationId}");
                    }
                }
            }
            Assert.That(checkedClaims, Is.GreaterThan(0), "no clue carries hours: nothing was checked");
            Assert.That(wrong, Is.Empty);
        }

        [Test]
        public void EveryGiver_AndSomeoneOnEveryRung_KeepsADayOnTheGiversIsland()
        {
            List<RoutineDef> routines = LoadAll<RoutineDef>();
            List<SupplyRunDef> runs = LoadAll<SupplyRunDef>();
            Assert.That(runs, Is.Not.Empty);
            var missing = new List<string>();
            foreach (SupplyRunDef run in runs)
            {
                RoutineDef teller = RoutineOf(routines, run.TellerNpcId);
                Assert.That(teller, Is.Not.Null, $"{run.Id}: the teller {run.TellerNpcId} has no routine");
                string island = teller.RegionId;

                foreach (SupplyGiftDef gift in run.Gifts)
                {
                    RoutineDef r = RoutineOf(routines, gift.GiverNpcId);
                    if (r == null) { missing.Add($"{gift.Id}: giver {gift.GiverNpcId} has no routine"); continue; }
                    foreach (var (day, entries) in Days(r))
                        if (entries == null || !entries.Any(e => r.RegionOf(e) == island))
                            missing.Add($"{gift.Id}: {gift.GiverNpcId} is never on {island} on {day}");
                }

                foreach (ClueLadderDef ladder in run.Topic.Ladders)
                    for (int i = 0; i < ladder.Rungs.Length; i++)
                    {
                        bool someone = ladder.Rungs[i].Hints.Any(h =>
                        {
                            RoutineDef r = RoutineOf(routines, h.NpcId);
                            return r != null && Days(r).All(d => d.entries != null && d.entries.Any(e => r.RegionOf(e) == island));
                        });
                        if (!someone) missing.Add($"{ladder.Id} rung {i + 1}: nobody who says it is on {island} every day");
                    }
            }
            Assert.That(missing, Is.Empty);
        }

        [Test]
        public void EveryMendingSupply_IsGivenByARun_AndHasALadder()
        {
            var supplyIds = AssetDatabase.FindAssets("t:ScriptableObject", new[] { MendingSuppliesFolder })
                .Select(g => AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(a => a != null)
                .Select(a => new SerializedObject(a).FindProperty("Id")?.stringValue)
                .Where(id => !string.IsNullOrEmpty(id)).ToList();
            Assert.That(supplyIds, Has.Count.EqualTo(4), "the four mending supplies");

            List<SupplyRunDef> runs = LoadAll<SupplyRunDef>();
            foreach (string id in supplyIds)
            {
                SupplyGiftDef gift = runs.SelectMany(r => r.Gifts).FirstOrDefault(g => g.ItemIds.Contains(id));
                Assert.That(gift, Is.Not.Null, $"{id}: no run gives it");
                bool laddered = runs.Any(r => r.Topic != null && r.Topic.Ladders.Any(l => l.Gift == gift && l.Rungs.Length > 0));
                Assert.That(laddered, $"{id}: its giver {gift.GiverNpcId} has no clue ladder");
            }
        }

        /// <summary>Owner 2026-12-03: the supply is handed over only at home. So every ladder's hours must send the
        /// player to the giver's home at least once, and every hour a clue gives for a home station must be a home
        /// hour by the gift's own reckoning.</summary>
        [Test]
        public void EveryLadder_SendsThePlayerHomeAtLeastOnce_AtHoursTheGiverIsHome()
        {
            var wrong = new List<string>();
            foreach (ClueLadderDef ladder in LoadAll<ClueLadderDef>())
            {
                SupplyGiftDef gift = ladder.Gift;
                if (gift == null) continue;
                var claims = ladder.Rungs.SelectMany(r => r.Hints ?? new ClueHint[0])
                                   .SelectMany(h => h.Hours ?? new ClueWhereabouts[0]).ToList();
                var homeClaims = claims.Where(c => gift.HomeStationIds.Contains(c.StationId)).ToList();
                if (homeClaims.Count == 0) wrong.Add($"{ladder.Id}: no clue gives an hour at {gift.GiverNpcId}'s home");
                foreach (ClueWhereabouts c in homeClaims)
                foreach (object day in System.Enum.GetValues(typeof(HiddenHarbours.Core.Weekday)))
                {
                    float bad = Samples(c).Cast<float?>().FirstOrDefault(h => !gift.IsHomeAt((HiddenHarbours.Core.Weekday)day, h.Value)) ?? -1f;
                    if (bad >= 0f) wrong.Add($"{ladder.Id}: {c.StationId} {c.FromHour}-{c.ToHour} is not a home hour on {day} at {bad:0.##}h");
                }
            }
            Assert.That(wrong, Is.Empty);
        }

        [Test]
        public void Sabotage_ALineGivingHoursWithoutData_IsCaught()
        {
            Assert.That(GivesHours.IsMatch("By day the keeper's out in the yard."), Is.True);
            Assert.That(GivesHours.IsMatch("Catch them at the door after one, or before ten."), Is.True);
            Assert.That(GivesHours.IsMatch("Look up past the cannery on a clear night."), Is.False);
        }

        [Test]
        public void Sabotage_AClaimTheRoutineBreaks_IsCaught()
        {
            var a = new RoutineEntry { StartHour = 6, StationId = "door" };
            var b = new RoutineEntry { StartHour = 12, StationId = "yard" };
            var c = new RoutineEntry { StartHour = 14, StationId = "door" };
            var d = new RoutineEntry { StartHour = 21, StationId = "house" };
            var day = new[] { a, b, c, d };
            var byDay = new ClueWhereabouts { StationId = "yard", FromHour = 9, ToHour = 17 };
            Assert.That(Samples(byDay).Any(h => BlockAt(day, h).StationId != "yard"), Is.True, "the old 'by day in the yard'");
            var night = new ClueWhereabouts { StationId = "house", FromHour = 21, ToHour = 6 };
            Assert.That(Samples(night).All(h => BlockAt(day, h).StationId == "house"), Is.True, "a window past midnight");
        }
    }
}
