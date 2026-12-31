using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class SpareMorningTests
    {
        sealed class SaveSlot : ISaveService
        {
            public SaveData Current { get; set; } = SaveMigration.NewGame();
            public bool GetFlag(string key) => Current.OnboardingFlags.Any(f => f.Key == key && f.Value);
            public void SetFlag(string key, bool value)
            {
                Current.OnboardingFlags.RemoveAll(f => f.Key == key);
                Current.OnboardingFlags.Add(new SaveFlag(key, value));
            }
            public void Save() => Current = SaveSerialization.FromJson(SaveSerialization.ToJson(Current));
        }

        [Test]
        public void FirstLandingCanBringTheOffersForward_ButOnlyThePotsRequireIt()
        {
            var jobs = Resources.LoadAll<IslandErrandDef>("IslandErrands");
            Assert.AreEqual(4, jobs.Length);
            var save = new SaveSlot();
            save.Current.RepairedBoats.Add("boat.dory");
            Assert.IsFalse(jobs.Any(j => j.Available(save, 5)));
            save.SetFlag(IslandWeekStart.FirstWeekKey, true);
            Assert.IsFalse(jobs.Any(j => !j.HighWaterOnly && j.Available(save, 4)));
            foreach (var job in jobs)
            {
                Assert.AreEqual(job.Arrangement == null, job.Available(save, 5), job.Id);
                Assert.IsNotEmpty(job.Invitation);
                Assert.IsNotEmpty(job.Offer.StationId);
                Assert.Less(job.Offer.FromHour, job.Offer.UntilHour);
                if (job.Arrangement != null)
                {
                    Assert.AreEqual(job.Arrangement.HolderNpcId, job.Offer.NpcId);
                    continue;
                }
                Assert.IsNotEmpty(job.Delivery.StationId);
                Assert.Less(job.Delivery.FromHour, job.Delivery.UntilHour);
                Assert.AreNotEqual(job.AcceptedFlag, job.DoneFlag);
                Assert.AreNotEqual(job.Offer.OptionId, job.Delivery.OptionId);
            }
            save.SetFlag(IslandWeekFactRecorder.FishFromDoryKey, true);
            Assert.IsTrue(jobs.All(j => j.Available(save, 4)));
        }

        [Test]
        public void EveryCombinationFitsTheNote_AndDoneOffersLeaveIt()
        {
            var jobs = Resources.LoadAll<IslandErrandDef>("IslandErrands").Where(j => !j.HighWaterOnly).ToArray();
            var gate = Resources.Load<StoryGateDef>("StoryGates/StPetersWeather");
            string reminder = gate.Notes.Last().TaskNote;
            var note = new IslandErrands.TaskList();
            var save = new SaveSlot();
            save.SetFlag(IslandWeekStart.FirstWeekKey, true);
            save.SetFlag(IslandWeekFactRecorder.FishFromDoryKey, true);
            save.Current.RepairedBoats.Add("boat.dory");
            foreach (var rose in new[] { 0, 1, 2 })
            foreach (var eileen in new[] { 0, 1, 2 })
            foreach (var pots in new[] { false, true })
            {
                foreach (var job in jobs)
                {
                    if (job.Arrangement != null)
                    {
                        save.SetFlag(job.Arrangement.PotsGivenFlag, pots);
                        continue;
                    }
                    int state = job.Offer.NpcId == "npc.rose_macisaac" ? rose : eileen;
                    save.SetFlag(job.AcceptedFlag, state > 0);
                    save.SetFlag(job.DoneFlag, state == 2);
                }
                string text = note.Read(save, 5, reminder, QuestPanelLayout.MaxLines - 1);
                var lines = QuestPanelLayout.Rows(text);
                Assert.AreEqual(reminder, lines.Last(), text);
                Assert.AreEqual(1 + jobs.Count(j => j.Available(save, 5)), lines.Count, text);
                foreach (var job in jobs.Where(j => j.Available(save, 5)))
                    CollectionAssert.Contains(lines, job.Accepted(save) ? job.DeliveryNote : job.OfferNote);
                Assert.AreSame(text, note.Read(save, 6, reminder, QuestPanelLayout.MaxLines - 1));
            }
        }
    }
}
