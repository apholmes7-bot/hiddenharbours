using System;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Which line a neighbour says (<see cref="NeighbourTalk"/>), on people and lines made up here, so the rules
    /// are tested apart from the words. Each rule is shown both ways: the thing it asks for changes the answer.
    /// </summary>
    public class NeighbourTalkTests
    {
        const float PerDay = GameConfig.DefaultSecondsPerDay;
        readonly List<Object> _made = new List<Object>();
        NeighbourTalkFakes.Clock _clock;
        NeighbourTalkFakes.Sky _sky;
        NeighbourTalkFakes.Save _save;
        NeighbourTalkSettings _set;
        NeighbourMemory _memory;
        NpcDef _npc;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            _clock = new NeighbourTalkFakes.Clock { Day = 2, Hour = 10f };
            _sky = new NeighbourTalkFakes.Sky();
            _save = new NeighbourTalkFakes.Save();
            _set = Make<NeighbourTalkSettings>();
            _memory = new NeighbourMemory();
            _npc = Person("ann");
            GameServices.Clock = _clock;
            GameServices.Environment = _sky;
        }

        [TearDown]
        public void TearDown()
        {
            NeighbourTalk.Use(null, null);
            GameServices.Reset();
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        T Make<T>() where T : ScriptableObject { var o = ScriptableObject.CreateInstance<T>(); _made.Add(o); return o; }

        NpcDef Person(string name)
        {
            var npc = Make<NpcDef>();
            npc.Id = "npc." + name;
            npc.DisplayName = name;
            npc.CompletionFlag = "met_" + name;
            npc.Dialogue = Make<DialogueDef>();
            npc.Dialogue.FirstLines = new[] { "I am " + name + ".", "This is where I live." };
            npc.Dialogue.RepeatLines = new[] { "Hello again." };
            return npc;
        }

        NeighbourTalkDef Talk(NpcDef npc, params NeighbourLine[] lines)
        {
            var t = Make<NeighbourTalkDef>();
            t.Npc = npc;
            t.Lines = lines;
            return t;
        }

        NeighbourDeedDef Deed(string flag, int perDay = 0)
        {
            var d = Make<NeighbourDeedDef>();
            d.Id = "neighbour_deed." + flag;
            d.Keys = new[] { flag };
            d.SpeakersPerDay = perDay;
            return d;
        }

        static NeighbourLine Line(string id, TalkAsk when = default, NeighbourDeedDef needs = null, NeighbourDeedDef unless = null, int again = 0)
            => new NeighbourLine
            {
                Id = "ann." + id, Text = id, When = when, AgainAfterDays = again,
                Needs = needs != null ? new[] { needs } : null, Unless = unless != null ? new[] { unless } : null,
            };

        TalkMoment Now() => new TalkMoment(_clock, _sky, PerDay, _set);
        NeighbourTalk.Listener Him() => new NeighbourTalk.Listener("p1", _save, _save, PerDay);

        string Said(NeighbourTalkDef who, string station = null)
        {
            NeighbourTalk.Use(new[] { who }, _set);
            int i = NeighbourTalk.Choose(who, Now(), station, Him(), _memory, _set);
            return i < 0 ? "(greeting)" : who.Lines[i].Text;
        }

        // ---- the order ------------------------------------------------------------------------------

        [Test]
        public void TheOrder_IsStrongWind_ThenADeed_ThenTheDay_ThenTheMoment()
        {
            NeighbourDeedDef deed = Deed("did_it");
            NeighbourTalkDef who = Talk(_npc,
                Line("moment", new TalkAsk { FromHour = 6f, ToHour = 20f, Tide = TalkTide.Falling, Sky = TalkSky.Clear }),
                Line("day", new TalkAsk { Days = TalkDays.Wednesday }),
                Line("deed", needs: deed),
                Line("wind", new TalkAsk { Wind = TalkWind.Blowing }));
            _clock.Hour = 14f;
            _save.Flags.Add("did_it");
            _sky.WindAtHour = _ => 12f;
            Assert.AreEqual("wind", Said(who));
            _sky.WindAtHour = _ => 0f;
            Assert.AreEqual("deed", Said(who));
            _save.Flags.Clear();
            Assert.AreEqual("day", Said(who));
            _clock.Day = 3;
            Assert.AreEqual("moment", Said(who));
            _clock.Hour = 22f;
            Assert.AreEqual("(greeting)", Said(who));
        }

        [Test]
        public void WithinARank_TheLineThatAsksForMore_AndGetsIt_Wins()
        {
            NeighbourTalkDef who = Talk(_npc,
                Line("wednesday", new TalkAsk { Days = TalkDays.Wednesday }),
                Line("wednesday in fog", new TalkAsk { Days = TalkDays.Wednesday, Sky = TalkSky.Fog }));
            Assert.AreEqual("wednesday", Said(who));
            _sky.View = 0.3f;
            Assert.AreEqual("wednesday in fog", Said(who));
        }

        [Test]
        public void TheSameMoment_GivesTheSameLine_AndTheDayAndTheWorldSettleEqualLines()
        {
            NeighbourTalkDef who = Talk(_npc, Enumerable.Range(0, 6).Select(i => Line("equal " + i)).ToArray());
            string first = Said(who);
            for (int i = 0; i < 20; i++) Assert.AreEqual(first, Said(who), "asked again at the same moment");
            var byDay = new HashSet<string>();
            for (_clock.Day = 0; _clock.Day < 30; _clock.Day++) byDay.Add(Said(who));
            Assert.Greater(byDay.Count, 1, "the day does not change which of six equal lines comes first");
            _clock.Day = 2;
            var byWorld = new HashSet<string>();
            for (_sky.WorldSeed = 1; _sky.WorldSeed < 30; _sky.WorldSeed++) byWorld.Add(Said(who));
            Assert.Greater(byWorld.Count, 1, "the world number does not either");
            who.Lines = who.Lines.Reverse().ToArray();
            _sky.WorldSeed = 12345;
            Assert.AreEqual(first, Said(who), "the order they are written in is not what decides");
        }

        [Test]
        public void ALineIsNotRepeated_WhileAnotherFits_AndMayComeRoundAgainInAWeek()
        {
            NeighbourTalkDef who = Talk(_npc,
                Line("weekly", new TalkAsk { Days = TalkDays.Wednesday }, again: 7), Line("once"));
            Assert.AreEqual("weekly", Said(who));
            _memory.Say("p1", "ann.weekly", _clock.Day);
            Assert.AreEqual("once", Said(who));
            _memory.Say("p1", "ann.once", _clock.Day);
            Assert.AreEqual("(greeting)", Said(who));
            Assert.IsTrue(_memory.MaySay("p2", who.Lines[1], _clock.Day, 14), "another player has not heard it");
            _clock.Day += 7;
            Assert.AreEqual("weekly", Said(who));
            _memory.Say("p1", "ann.weekly", _clock.Day);
            Assert.AreEqual("(greeting)", Said(who), "once is once");
            _memory.BindTo(new object());
            Assert.IsTrue(_memory.MaySay("p1", who.Lines[1], _clock.Day, 14), "another save has heard nothing");
        }

        /// <summary>On the people of the game: what is true any day comes round again, what was about one event does not.</summary>
        [Test]
        public void SmallTalk_ComesBackAfterAFortnight_AndWhatWasSaidOfOneEventDoesNot()
        {
            NeighbourTalk.Use(null, null);
            int after = NeighbourTalk.Settings.SmallTalkAgainAfterDays;
            Assert.AreEqual(14, after);
            NeighbourLine Of(string id) => NeighbourTalk.People.SelectMany(p => p.Lines).Single(l => l.Id == id);
            NeighbourLine hens = Of("raymond.photo_taken"), dory = Of("raymond.dory_bought"), weekly = Of("ginny.tuesday");
            foreach (NeighbourLine line in new[] { hens, dory, weekly }) _memory.Say("p1", line.Id, 3);

            Assert.IsFalse(_memory.MaySay("p1", hens, 3 + after - 1, after));
            Assert.IsTrue(_memory.MaySay("p1", hens, 3 + after, after), "he may ask after the hens again");
            Assert.IsFalse(_memory.MaySay("p1", dory, 400, after), "the dory is bought once");
            Assert.IsTrue(_memory.MaySay("p1", weekly, 10, after), "a line with its own number keeps it");
            foreach (NeighbourLine line in NeighbourTalk.People.SelectMany(p => p.Lines))
                Assert.IsFalse(line.SmallTalk && line.AgainAfterDays > 0, line.Id + ": two numbers for one line");
        }

        /// <summary>And the choosing asks the settings, not a number of its own.</summary>
        [Test]
        public void TheSettings_SayWhenSmallTalkComesBack()
        {
            NeighbourLine small = Line("small");
            small.SmallTalk = true;
            NeighbourTalkDef who = Talk(_npc, small);
            _set.SmallTalkAgainAfterDays = 5;
            _memory.Say("p1", "ann.small", _clock.Day);
            _clock.Day += 4;
            Assert.AreEqual("(greeting)", Said(who));
            _clock.Day += 1;
            Assert.AreEqual("small", Said(who));
        }

        // ---- what a line may ask --------------------------------------------------------------------

        [Test]
        public void EachAsk_IsTrueWhenItIsSo_AndFalseWhenItIsNot()
        {
            // Water: high at 0, low at 6, high at 12, low at 18.
            void Ask(string what, TalkAsk ask, bool so) => Assert.AreEqual(so, Now().Fits(ask), $"{what} on day {_clock.Day} at {_clock.Hour}");
            void Tide(TalkTide t, float yes, float no)
            { _clock.Hour = yes; Ask(t.ToString(), new TalkAsk { Tide = t }, true); _clock.Hour = no; Ask(t.ToString(), new TalkAsk { Tide = t }, false); }
            Tide(TalkTide.Falling, 14f, 20f);
            Tide(TalkTide.Rising, 20f, 14f);
            Tide(TalkTide.NearLow, 18.5f, 15f);
            Tide(TalkTide.NearHigh, 11.6f, 18f);
            Tide(TalkTide.Bare, 17f, 13f);
            Tide(TalkTide.Covered, 13f, 17f);

            _clock.Hour = 10f;
            Ask("Wednesday", new TalkAsk { Days = TalkDays.Wednesday }, true);
            Ask("Thursday", new TalkAsk { Days = TalkDays.Thursday }, false);
            Ask("first week", new TalkAsk { LastDay = 7 }, true);
            Ask("after the first week", new TalkAsk { FirstDay = 8 }, false);
            _clock.Day = 9;
            Ask("first week", new TalkAsk { LastDay = 7 }, false);
            Ask("after the first week", new TalkAsk { FirstDay = 8 }, true);
            Ask("the season", new TalkAsk { Seasons = (TalkSeasons)(1 << (int)_clock.Season) }, true);
            Ask("another season", new TalkAsk { Seasons = (TalkSeasons)(15 & ~(1 << (int)_clock.Season)) }, false);
            Ask("9 to 11", new TalkAsk { FromHour = 9f, ToHour = 11f }, true);
            Ask("11 to 12", new TalkAsk { FromHour = 11f, ToHour = 12f }, false);
            _clock.Hour = 1f;
            Ask("past midnight", new TalkAsk { FromHour = 22f, ToHour = 2f }, true);
            _clock.Hour = 12f;
            Ask("past midnight", new TalkAsk { FromHour = 22f, ToHour = 2f }, false);

            foreach ((float view, bool fog, bool clear) in new[] { (0.4f, true, false), (0.75f, false, false), (0.95f, false, true) })
            {
                _sky.View = view;
                Ask("fog", new TalkAsk { Sky = TalkSky.Fog }, fog);
                Ask("no fog", new TalkAsk { Sky = TalkSky.NoFog }, !fog);
                Ask("clear", new TalkAsk { Sky = TalkSky.Clear }, clear);
                Ask("fog earlier", new TalkAsk { FogEarlierFrom = 8f, FogEarlierTo = 10f }, fog);
                Ask("fog gone by three", new TalkAsk { FogGoneBy = 15f }, !fog);
            }

            // A gale from ten tonight to four in the morning.
            double blow = _clock.Day * 24 + 22;
            _sky.WindAtHour = h => h >= blow && h <= blow + 6 ? 15f : 1f;
            void Wind(int day, float hour, bool easy, bool blowing, bool coming, bool blew)
            {
                (_clock.Day, _clock.Hour) = (day, hour);
                Ask("easy", new TalkAsk { Wind = TalkWind.Easy }, easy);
                Ask("blowing", new TalkAsk { Wind = TalkWind.Blowing }, blowing);
                Ask("coming", new TalkAsk { Wind = TalkWind.BlowComing }, coming);
                Ask("blew", new TalkAsk { Wind = TalkWind.BlewLastNight }, blew);
            }
            int today = _clock.Day;
            Wind(today, 12f, true, false, false, false);
            Wind(today, 19f, true, false, true, false);
            Wind(today, 23.5f, false, true, false, false);
            Wind(today + 1, 9f, true, false, false, true);
            Wind(today + 2, 9f, true, false, false, false);
        }

        [Test]
        public void WhatTheGameCannotTell_IsNotClaimed()
        {
            var blind = new Blind();
            var moment = new TalkMoment(_clock, blind, PerDay, _set);
            foreach (TalkSky s in new[] { TalkSky.Fog, TalkSky.NoFog, TalkSky.Clear, TalkSky.Rain, TalkSky.DryToday })
                Assert.IsFalse(moment.Fits(new TalkAsk { Sky = s }), s + " with nothing to tell it");
            foreach (TalkWind w in new[] { TalkWind.Easy, TalkWind.Blowing, TalkWind.BlowComing, TalkWind.BlewLastNight })
                Assert.IsFalse(moment.Fits(new TalkAsk { Wind = w }), w + " with nothing to tell it");
            Assert.IsTrue(moment.Fits(new TalkAsk { Days = TalkDays.Wednesday }));
        }

        sealed class Blind : IEnvironmentService
        {
            public int WorldSeed => 1;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double s) => 0f;
        }

        [Test]
        public void ALineAsksForItsPlace_ItsDeed_AndIsDroppedWhenItsDeedIsOldNews()
        {
            NeighbourDeedDef bought = Deed("bought"), mended = Deed("mended");
            NeighbourLine here = Line("at the bar");
            here.Stations = new[] { "station.bar" };
            NeighbourTalkDef who = Talk(_npc, here, Line("you bought her", needs: bought, unless: mended));
            Assert.AreEqual("(greeting)", Said(who));
            Assert.AreEqual("(greeting)", Said(who, "station.wharf"));
            Assert.AreEqual("at the bar", Said(who, "station.bar"));
            _save.Flags.Add("bought");
            Assert.AreEqual("you bought her", Said(who));
            _save.Flags.Add("mended");
            Assert.AreEqual("(greeting)", Said(who));
        }

        [Test]
        public void TwentyPeople_TakeTurnsOverADeed_ThreeADay_AndEverybodyGetsATurn([Values(1, 12345, 777)] int seed)
        {
            NeighbourDeedDef deed = Deed("sold", 3);
            NeighbourTalkDef[] all = Enumerable.Range(0, 20).Select(i => Talk(Person("n" + i), Line("sold", needs: deed))).ToArray();
            NeighbourTalk.Use(all, _set);
            var spoke = new HashSet<string>();
            for (int day = 0; day < 7; day++)
            {
                string[] today = all.Where(p => NeighbourTalk.IsTheirTurn(deed, p.Npc.Id, seed, day)).Select(p => p.Npc.Id).ToArray();
                Assert.LessOrEqual(today.Length, 3, "day " + day);
                Assert.Greater(today.Length, 0, "day " + day);
                spoke.UnionWith(today);
            }
            Assert.AreEqual(20, spoke.Count, "in seven days everybody has had a turn");
            deed.SpeakersPerDay = 0;
            Assert.AreEqual(20, all.Count(p => NeighbourTalk.IsTheirTurn(deed, p.Npc.Id, seed, 0)), "with no limit they would all say it on one day");
        }

        // ---- in a talk ------------------------------------------------------------------------------

        Interactable Standing(NpcDef npc)
        {
            var go = new GameObject(npc.DisplayName);
            _made.Add(go);
            var it = go.AddComponent<Interactable>();
            it.Configure(npc);
            return it;
        }

        string[] Spoken(Interactable it, bool met, string[] taskWords, bool heard = true)
        {
            string[] greeting = it.DialogueLines(met, _save);
            string[] lines = taskWords == null ? greeting : greeting.Concat(taskWords).ToArray();
            string[] all = NeighbourTalk.WithLine(it, met, greeting, lines, "p1", _save, _save, out Action whenHeard);
            if (heard) whenHeard?.Invoke();
            return all;
        }

        [Test]
        public void InATalk_TheOpeningAndTheTasksComeFirst_AndTheLineTakesTheGreetingsPlace()
        {
            NeighbourTalk.Use(new[] { Talk(_npc, Line("wednesday")) }, _set);
            Interactable it = Standing(_npc);
            CollectionAssert.AreEqual(_npc.Dialogue.FirstLines, Spoken(it, false, null), "a first meeting is only the opening");
            CollectionAssert.AreEqual(new[] { "Plank and nails.", "wednesday" }, Spoken(it, true, new[] { "Plank and nails." }, heard: false),
                "the task's reminder is said before the line");
            CollectionAssert.AreEqual(new[] { "wednesday" }, Spoken(it, true, null, heard: false), "walked away from, it is still to be heard");
            CollectionAssert.AreEqual(new[] { "wednesday" }, Spoken(it, true, null));
            CollectionAssert.AreEqual(new[] { "Hello again." }, Spoken(it, true, null), "said once, then the greeting");
            CollectionAssert.AreEqual(new[] { "Hello again.", "Plank and nails." }, Spoken(it, true, new[] { "Plank and nails." }));
            Assert.AreEqual(0, _save.Writes, "a line writes nothing");
        }

        [Test]
        public void AGreetingThatShowsTheWay_IsSaidFirst_UntilItsDeedIsDone()
        {
            NeighbourTalkDef talk = Talk(_npc, Line("wednesday"));
            talk.GreetingLeadsUntil = Deed("mended");
            NeighbourTalk.Use(new[] { talk }, _set);
            Interactable it = Standing(_npc);
            CollectionAssert.AreEqual(new[] { "Hello again.", "wednesday" }, Spoken(it, true, null, heard: false));
            _save.Flags.Add("mended");
            CollectionAssert.AreEqual(new[] { "wednesday" }, Spoken(it, true, null));
        }

        [Test]
        public void SomebodyWhoKeepsNoMeetingFlag_GivesTheOpeningOnce_ThenTheDaysLine()
        {
            _npc.CompletionFlag = "";
            NeighbourTalk.Use(new[] { Talk(_npc, Line("wednesday")) }, _set);
            Interactable it = Standing(_npc);
            CollectionAssert.AreEqual(_npc.Dialogue.FirstLines, Spoken(it, false, null));
            CollectionAssert.AreEqual(new[] { "wednesday" }, Spoken(it, false, null));
        }

        // ---- the save -------------------------------------------------------------------------------

        [Test]
        public void AnOldSave_WithNothingInIt_ClaimsNoDeed_AndBreaksNothing()
        {
            foreach (NeighbourDeedKind kind in Enum.GetValues(typeof(NeighbourDeedKind)))
            {
                var deed = Make<NeighbourDeedDef>();
                deed.Kind = kind;
                deed.Keys = null;
                Assert.IsFalse(deed.IsDone(null, null, "npc.ann", 0, PerDay, 0.5f), kind + " with no save");
                _save.Data = new SaveData();
                foreach (var f in typeof(SaveData).GetFields().Where(f => !f.IsStatic && !f.IsInitOnly && !f.FieldType.IsValueType))
                    f.SetValue(_save.Data, null);
                Assert.IsFalse(deed.IsDone(_save, _save, "npc.ann", 0, PerDay, 0.5f), kind + " with an empty old save");
                deed.Keys = new[] { "boat.dory" };
                Assert.IsFalse(deed.IsDone(_save, _save, "npc.ann", 0, PerDay, 0.5f), kind + " with an empty old save, and a key");
            }
            _save.Data = new SaveData();
            NeighbourDeedDef bought = Make<NeighbourDeedDef>();
            bought.Kind = NeighbourDeedKind.BoatBought;
            bought.Keys = new[] { "boat.dory" };
            _save.Data.OwnedBoats.Add("boat.dory");
            Assert.IsFalse(bought.IsDone(_save, _save, "npc.ann", 0, PerDay, 0.5f), "the free dory of an old save was never bought");
            _save.Flags.Add(SlipDoryStory.OnTheSlipFlag);
            Assert.IsTrue(bought.IsDone(_save, _save, "npc.ann", 0, PerDay, 0.5f), "a dory of his that still lies on the slip was bought there");
        }

        [Test]
        public void EveryDeedKind_IsDoneWhenItIsDone_AndTheGiftIsThatPersonsAndThatDays()
        {
            foreach (NeighbourDeedKind kind in Enum.GetValues(typeof(NeighbourDeedKind)))
            {
                var deed = Make<NeighbourDeedDef>();
                deed.Kind = kind;
                deed.Keys = new[] { "a_key" };
                _save = new NeighbourTalkFakes.Save();
                bool Done(string npc, int day) => deed.IsDone(_save, _save, npc, (day + 0.5) * PerDay, PerDay, 0.5f);
                Assert.IsFalse(Done("npc.ann", 3), kind + " before");
                NeighbourTalkFakes.Do(deed, _save, "npc.ann", 3, PerDay);
                Assert.IsTrue(Done("npc.ann", 3), kind + " after");
                bool today = kind == NeighbourDeedKind.GaveThemToday || kind == NeighbourDeedKind.SleptLastNight;
                Assert.AreEqual(!today, Done("npc.ann", 4), kind + " the day after");
                Assert.AreEqual(kind != NeighbourDeedKind.GaveThemToday, Done("npc.bob", 3), kind + " to somebody else");
            }
        }

        [Test]
        public void Choosing_AndAskingTheMoment_AllocateNothing()
        {
            NeighbourDeedDef deed = Deed("did_it", 3);
            NeighbourTalkDef who = Talk(_npc,
                Line("a", new TalkAsk { Days = TalkDays.Wednesday, Tide = TalkTide.Falling | TalkTide.Shrinking, Sky = TalkSky.DryToday }),
                Line("b", new TalkAsk { Wind = TalkWind.BlewLastNight }), Line("c", needs: deed), Line("d"));
            _save.Flags.Add("did_it");
            NeighbourTalk.Use(new[] { who }, _set);
            _memory.Say("p1", "ann.d", 0);
            TalkMoment now = Now();
            NeighbourTalk.Listener him = Him();
            int got = NeighbourTalk.Choose(who, now, "station.x", him, _memory, _set);
            Assert.That(() => { _spoil = new int[8]; }, Is.AllocatingGCMemory(), "the measure itself sees an allocation");
            bool so = false;
            // Named here: a word first written inside the measured call is made there, and would be counted.
            string player = "p1", ann = "npc.ann", place = "station.x";
            for (int i = 0; i < who.Lines.Length; i++)
            {
                NeighbourLine line = who.Lines[i];
                Assert.That(() => { so = now.Fits(line.When); }, Is.Not.AllocatingGCMemory(), "asking the moment, line " + i);
                Assert.That(() => { so = _memory.MaySay(player, line, 2, 14); }, Is.Not.AllocatingGCMemory(), "asking the memory");
            }
            Assert.That(() => { so = NeighbourTalk.IsTheirTurn(deed, ann, 1, 2); }, Is.Not.AllocatingGCMemory(), "whose turn");
            Assert.That(() => { so = deed.IsDone(_save, _save, ann, 0, PerDay, 0.5f); }, Is.Not.AllocatingGCMemory(), "is it done");
            Assert.That(() => { got = NeighbourTalk.Choose(who, now, place, him, _memory, _set); }, Is.Not.AllocatingGCMemory());
            Assert.GreaterOrEqual(got, 0);
        }

        int[] _spoil;
    }
}
