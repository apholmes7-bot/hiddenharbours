using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests
{
    public class ChatterScheduleTests
    {
        [Test]
        public void APasserBy_HasNoVoiceInTheChatter()
        {
            var npc = ScriptableObject.CreateInstance<NpcDef>();
            try
            {
                Assert.IsTrue(ChatterSchedule.MayChat(npc));
                npc.PasserBy = true;
                Assert.IsFalse(ChatterSchedule.MayChat(npc));
                Assert.IsFalse(ChatterSchedule.MayChat(null));
            }
            finally { Object.DestroyImmediate(npc); }
        }

        [Test]
        public void SeedTimeAndPairGiveTheSameSpeakerAndTopicInEitherRosterOrder()
        {
            var settings = Resources.Load<ChatterSettings>("ChatterSettings");
            int window = Mathf.FloorToInt(1234f / settings.Period);
            uint key = ChatterSchedule.PairKey(42, window, "a", "b");
            uint again = ChatterSchedule.PairKey(42, window, "b", "a");
            Assert.AreEqual(key, again);
            Assert.AreNotEqual(key, ChatterSchedule.PairKey(42, window + 1, "a", "b"));
            Assert.AreNotEqual(key, ChatterSchedule.PairKey(32, window, "a", "b"));
            var topics = Resources.LoadAll<ChatterDef>("Chatter");
            ChatterDef Pick(uint k) => ChatterSchedule.Pick(topics, k, "a", ChatterPlace.Tavern,
                ChatterActivity.Seated, 21, Season.HighSummer, SeaState.Calm);
            Assert.NotNull(Pick(key));
            Assert.AreSame(Pick(key), Pick(again));
        }

        [Test]
        public void OnlyOneTurnAtATimeWithBeatAndRest()
        {
            var s = Resources.Load<ChatterSettings>("ChatterSettings");
            Assert.Greater(s.BeatSeconds, 0);
            Assert.GreaterOrEqual(s.RestSeconds, 5);
            for (float t = 0; t < s.Period; t += 0.01f)
            {
                int turn = ChatterSchedule.Turn(s, t, out float elapsed);
                if (t < s.LineSeconds) Assert.AreEqual(0, turn);
                else if (t >= s.LineSeconds + s.BeatSeconds && t < s.Duration) Assert.AreEqual(1, turn);
                else Assert.AreEqual(-1, turn);
                if (turn >= 0) Assert.That(elapsed, Is.InRange(0f, s.LineSeconds));
            }
        }

        [Test]
        public void ReserveTheSharedCapAndYieldToEitherParticipantsPlayerConversation()
        {
            Assert.IsTrue(ChatterSchedule.CanShow("a", "b", null, 2));
            Assert.IsFalse(ChatterSchedule.CanShow("a", "b", null, 3));
            Assert.IsFalse(ChatterSchedule.CanShow("a", "b", "b", 0));
            Assert.IsFalse(ChatterSchedule.CanShow("a", "b", "a", 0));
            Assert.IsFalse(ChatterSchedule.CanShow("a", "a", null, 0));
        }

        [Test]
        public void LowerDensityOnlyRemovesWindowsAndZeroDisablesAll()
        {
            var settings = ScriptableObject.CreateInstance<ChatterSettings>();
            try
            {
                for (int i = 0; i < 100; i++)
                {
                    uint key = ChatterSchedule.PairKey(9, i, "a", "b");
                    settings.Density = 0;
                    Assert.IsFalse(settings.Allows(key));
                    settings.Density = 0.3f;
                    bool sparse = settings.Allows(key);
                    settings.Density = 0.6f;
                    if (sparse) Assert.IsTrue(settings.Allows(key));
                    settings.Density = 1;
                    Assert.IsTrue(settings.Allows(key));
                }
            }
            finally { Object.DestroyImmediate(settings); }
        }

        [Test]
        public void TopicsRespectWhereWhenWeatherAndTheOpeningSpeaker()
        {
            var close = Resources.Load<ChatterDef>("Chatter/board");
            bool Fits(string id, float hour) => close.Fits(id, ChatterPlace.Store, ChatterActivity.Closing,
                hour, Season.TheTurn, SeaState.Calm);
            Assert.IsTrue(Fits(close.Speaker, 17.5f));
            Assert.IsFalse(Fits("npc.other", 17.5f));
            Assert.IsFalse(Fits(close.Speaker, 12));
            var wind = Resources.Load<ChatterDef>("Chatter/wind");
            Assert.IsFalse(wind.Fits("a", ChatterPlace.Green, ChatterActivity.OffDuty, 10, Season.TheTurn, SeaState.Glass));
        }
    }
}
