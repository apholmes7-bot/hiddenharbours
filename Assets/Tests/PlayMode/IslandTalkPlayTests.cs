#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The neighbours in the running game: walk up to seven of them at seven moments, two of them in a later week's fog, press, and read
    /// what they say; then stand by while Junior and Eileen talk of the tide. With a graphics device each bubble is
    /// photographed too, first with the old greeting and then with the day's line.
    /// </summary>
    public sealed class IslandTalkPlayTests
    {
        const string Plates = "IslandTalk";
        /// <summary>At this height the bubble is drawn at its own size, one for one, and its letters stay whole.</summary>
        const int PlateHeight = 831;
        const string WindPath = "Assets/_Project/Data/Wind/Wind_StPeters.asset";
        static readonly Vector2 TalkFrom = new Vector2(-1.1f, -0.3f);
        static readonly FieldInfo WindField = typeof(EnvironmentService).GetField("_windProfileAsset", BindingFlags.Instance | BindingFlags.NonPublic);

        sealed class PlaySave : ISaveService
        {
            public readonly HashSet<string> Flags = new HashSet<string> { ArrivalOpening.ArrivedFlagKey };
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => Flags.Contains(key);
            public void SetFlag(string key, bool value) { if (value) Flags.Add(key); }
            public void Save() { }
        }

        struct Case { public string Picture, Line; public int Day; public float Hour; public bool OwnWind, AfterHint, InFog; }

        static readonly Case[] Cases =
        {
            new Case { Picture = "2-fog-tuesday", Line = "alban.tuesday", Day = 1, Hour = 12.6f, InFog = true },
            new Case { Picture = "1-low-tide-monday", Line = "junior.monday", Day = 0, Hour = 8.25f },
            new Case { Picture = "3-fog-indoors-tuesday", Line = "rose.tuesday", Day = 1, Hour = 14.6f, InFog = true },
            new Case { Picture = "4-drying-day-friday", Line = "dougie.friday", Day = 4, Hour = 11f },
            new Case { Picture = "5-wind-coming-saturday", Line = "alban.blow_coming", Day = 5, Hour = 19f, OwnWind = true },
            new Case { Picture = "8-ginny-wednesday", Line = "ginny.wednesday", Day = 2, Hour = 10f, AfterHint = true },
        };

        WharfNightStage _stage;
        ISaveService _saveBefore;
        PlaySave _save;
        GameClock _clock;
        EnvironmentService _env;
        object _windBefore;
        bool _loaded, _framed;

        static bool Pictures => SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;

        IEnumerator Load()
        {
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            NeighbourTalk.Use(null, null);
            _loaded = true;
            _framed = false;
            _saveBefore = GameServices.Save;
            GameServices.Save = _save = new PlaySave();
            _stage = new WharfNightStage("StPeters", Plates, PlateHeight);
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None)) opening.enabled = false;
            _clock = GameServices.Clock as GameClock;
            if (_clock == null) _clock = Object.FindAnyObjectByType<GameClock>();
            GameServices.Clock = _clock;
            GameServices.Config = _clock.Config;
            _clock.IsPaused = true;
            _clock.IsHeld = false;
            _env = GameServices.Environment as EnvironmentService;
            Assert.IsNotNull(_env, "the running game has its own sky");
            _windBefore = WindField.GetValue(_env);
        }

        IEnumerator At(int day, float hour, float settle = 1.2f)
        {
            Time.timeScale = 1f;
            _clock.SeekTo((day + hour / 24.0) * _clock.Config.SecondsPerDay);
            for (int i = 0; i < 12; i++) yield return null;
            yield return new WaitForSecondsRealtime(settle);
        }

        static void StandPlayer(Vector2 at)
        {
            Transform player = GameServices.PlayerTransform;
            Assert.IsNotNull(player, "no player to stand");
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) { body.position = at; body.linearVelocity = Vector2.zero; }
            player.position = at;
            InteractActorProbe.Set(new InteractActor(at, -TalkFrom.normalized, InteractContext.OnFoot));
        }

        static Interactable Neighbour(string npcId)
            => Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                     .FirstOrDefault(i => i.Npc != null && i.Npc.Id == npcId);

        IEnumerator Frame(Vector2 at)
        {
            if (!Pictures) yield break;
            if (_framed) { yield return _stage.ReFrameOn(at); yield break; }
            yield return _stage.FrameOn(at);
            _framed = true;
            BubblesOnThePlate();
            for (int i = 0; i < 3; i++) yield return null;
        }

        /// <summary>The speakers' bubbles go on the plate camera, over the world, as they are over it in play.</summary>
        void BubblesOnThePlate()
        {
            int top = SortingLayer.layers[SortingLayer.layers.Length - 1].id;
            var bubbles = new List<Canvas>(Object.FindAnyObjectByType<DialoguePresenter>().GetComponentsInChildren<Canvas>(true));
            if (AmbientSpeechPresenter.Instance != null) bubbles.AddRange(AmbientSpeechPresenter.Instance.GetComponentsInChildren<Canvas>(true));
            foreach (Canvas c in bubbles)
            {
                if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = _stage.Camera;
                c.planeDistance = 1f;
                c.sortingLayerID = top;
                c.sortingOrder = 30000 + c.sortingOrder;
            }
        }

        /// <summary>Press, and read every bubble to its end; the last one is left up for the picture.</summary>
        IEnumerator Talk(Interactable who, List<string> said, string picture)
        {
            var interactor = Object.FindAnyObjectByType<WorldInteractor>();
            var presenter = Object.FindAnyObjectByType<DialoguePresenter>();
            Assert.IsNotNull(interactor);
            Assert.IsNotNull(presenter);
            StandPlayer((Vector2)who.transform.position + TalkFrom);
            yield return null;
            StandPlayer((Vector2)who.transform.position + TalkFrom);
            Assert.IsTrue(interactor.BeginInteract(), who.name + " would not talk");
            Assert.IsTrue(presenter.IsShowing, who.name + " said nothing");
            for (int page = 0; page < 12 && presenter.IsShowing; page++)
            {
                if (presenter.IsFilling) presenter.Advance();
                said.Add(presenter.VisibleText);
                for (int i = 0; i < 4; i++) yield return null;
                if (picture != null && Pictures) _stage.SavePlate($"{picture}-{page}.png", _stage.Capture());
                presenter.Advance();
                yield return null;
            }
            Assert.IsFalse(presenter.IsShowing, "the talk never ended");
        }

        /// <summary>The first such weekday after the first week with fog at that hour, in the first game that has one.</summary>
        int InAGameWithFogOn(int weekday, float hour)
        {
            float perDay = _clock.Config.SecondsPerDay;
            for (int game = 0, drawn = 1000; game < 40; game++)
            {
                _save.Current.WorldSeed = _env.FairSeed(drawn += 19937);
                for (int day = 7 + weekday; day < 2 * _clock.Config.DaysPerSeason; day += 7)
                    if (_env.VisibilityAt((day + hour / 24.0) * perDay) < NeighbourTalk.Settings.FogBelow) return day;
            }
            throw new AssertionException($"no fog on weekday {weekday} at {hour} in forty games");
        }

        static NeighbourTalkDef WhoSays(string lineId, out string text)
        {
            foreach (NeighbourTalkDef t in NeighbourTalk.People)
                foreach (NeighbourLine l in t.Lines)
                    if (l.Id == lineId) { text = l.Text; return t; }
            throw new AssertionException("no line " + lineId);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator SevenNeighbours_SpeakToTheirMoment_InTheRunningGame()
        {
            yield return Load();
            WindProfileDef own = AssetDatabase.LoadAssetAtPath<WindProfileDef>(WindPath);
            Assert.IsNotNull(own, WindPath);
            foreach (Case c in Cases)
            {
                WindField.SetValue(_env, c.OwnWind ? own : _windBefore);
                NeighbourTalkDef def = WhoSays(c.Line, out string expected);
                int day = c.InFog ? InAGameWithFogOn(c.Day, c.Hour) : c.Day;
                yield return Say(c.Picture, day, c.Hour, def, said =>
                {
                    CollectionAssert.Contains(said, expected, c.Line);
                    if (!c.AfterHint) return;
                    StoryGateTalk gate = StoryGates.TalkWith(def.Npc.Id, new SaveFlagStore());
                    Assert.AreEqual(StoryGateTalkKind.Hint, gate.Kind, "her gate is open to her from the first day");
                    Assert.AreEqual(said.IndexOf(expected) - 1, said.IndexOf(gate.Lines[0]), "the first thing still to do, then the day");
                });
                _save.Current.WorldSeed = WorldSeeds.Authored;
            }
            WindField.SetValue(_env, _windBefore);

            // A deed: she is mended and afloat, and whoever's day it is to speak of it does.
            NeighbourDeedDef mended = NeighbourTalk.People.SelectMany(p => p.Lines).SelectMany(l => l.Needs ?? Array.Empty<NeighbourDeedDef>())
                .First(d => d.Id == "neighbour_deed.dory_mended");
            _save.Current.OwnedBoats.Add(mended.Keys[0]);
            _save.Current.RepairedBoats.Add(mended.Keys[0]);
            NeighbourTalkDef teller = null;
            int on = 2;
            float at = 9.5f;
            for (; on < 6 && teller == null; on++)
                for (at = 9.5f; at < 17f && teller == null; at += 1.5f)
                {
                    yield return At(on, at, 0.6f);
                    teller = NeighbourTalk.People.FirstOrDefault(p => p.Lines.Any(l => l.Needs != null && l.Needs.Contains(mended)) &&
                        NeighbourTalk.IsTheirTurn(mended, p.Npc.Id, _env.WorldSeed, on) && OutOfDoors(Neighbour(p.Npc.Id)));
                    if (teller != null) break;
                }
            on--;
            Assert.IsNotNull(teller, "nobody whose turn it is stands about out of doors from Wednesday to Saturday");
            yield return Say("6-she-is-mended", on, at, teller, said =>
                Assert.IsTrue(teller.Lines.Any(l => said.Contains(l.Text) && l.Needs != null && l.Needs.Length > 0), "not a word of a deed: " + string.Join(" / ", said)));
        }

        static bool OutOfDoors(Interactable who)
            => who != null && NeighbourTalk.StationOf(who) != null && who.TryGetComponent(out VillagerRoutine day) &&
               day.Pose.Shelter == RoutineShelter.Outdoors;

        IEnumerator Say(string picture, int day, float hour, NeighbourTalkDef def, Action<List<string>> check)
        {
            // He has met this one neighbour and nobody else: whom he has met is a deed too, and comes before the day.
            _save.Flags.Clear();
            _save.Flags.Add(ArrivalOpening.ArrivedFlagKey);
            _save.Flags.Add("st_peters.first_week");   // as every new game has it
            if (!string.IsNullOrEmpty(def.Npc.CompletionFlag)) _save.Flags.Add(def.Npc.CompletionFlag);
            yield return At(day, hour);
            Interactable who = Neighbour(def.Npc.Id);
            Assert.IsNotNull(who, $"{def.Npc.Id} is not about on day {day} at {hour}");
            StandPlayer((Vector2)who.transform.position + TalkFrom);   // indoors, the room opens round the player
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Frame((Vector2)who.transform.position + new Vector2(0f, 1f));
            NeighbourTalkSettings settings = NeighbourTalk.Settings;
            var before = new List<string>();
            NeighbourTalk.Use(Array.Empty<NeighbourTalkDef>(), settings);
            yield return Talk(who, before, picture + "-before");
            NeighbourTalk.Use(null, null);
            // Somebody who keeps no meeting flag says the opening once in a session, and then the day's line.
            if (string.IsNullOrEmpty(def.Npc.CompletionFlag)) yield return Talk(who, new List<string>(), null);
            var after = new List<string>();
            yield return Talk(who, after, picture);
            Debug.Log($"[{Plates}] {def.Npc.Id} day {day} {hour:0.00} at {NeighbourTalk.StationOf(who)}: before: {string.Join(" / ", before)} || after: {string.Join(" / ", after)}");
            check(after);
        }

        /// <summary>The longest thing Basil says in thick air and on a clear winter day, looked for in forty games and
        /// then heard from him: all of it is in the bubble.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator Basil_SaysHisLongestWords_InFogAndInWinter([Values(WeatherAir.Thick, WeatherAir.Winter)] WeatherAir air, [Values(9.5f, 19f)] float Hour)
        {
            yield return Load();
            WindField.SetValue(_env, AssetDatabase.LoadAssetAtPath<WindProfileDef>(WindPath));
            var basil = AssetDatabase.LoadAssetAtPath<WeatherReadDef>("Assets/_Project/Data/NPCs/Dialogue/BasilWeatherRead.asset");
            float perDay = _clock.Config.SecondsPerDay;
            int season = _clock.Config.DaysPerSeason, first = _clock.Config.StartDayOfYear;
            string longest = "";
            int seed = 0, day = 0;
            for (int game = 1, drawn = 1000; game <= 40; game++)
            {
                _save.Current.WorldSeed = _env.FairSeed(drawn += 19937);
                for (int d = basil.AirFromDay - 1; d < 4 * season; d++)
                {
                    bool thick = _env.VisibilityAt((d + Hour / 24.0) * perDay) < basil.ThickBelow;
                    bool winter = (Season)((first + d) / season % 4) == Season.HardWinter;
                    if (air == WeatherAir.Thick ? !thick : thick || !winter) continue;
                    if (Hour < 12f && WeatherRead.Read(basil, _env, d, perDay).Outlook >= WeatherOutlook.StayIn) continue;
                    string line = WeatherRead.LineAt(basil, _env, _env.WorldSeed, (d + Hour / 24.0) * perDay, perDay, air);
                    if (line.Length > longest.Length) (longest, seed, day) = (line, _env.WorldSeed, d);
                }
            }
            Assert.IsNotEmpty(longest);
            _save.Current.WorldSeed = seed;
            Debug.Log($"[{Plates}] Basil's longest, {air}: seed {seed} day {day + 1}, {longest.Length} letters: {longest}");
            yield return At(day, Hour);
            Interactable who = Neighbour("npc.basil_samson");
            Assert.IsNotNull(who, "Basil is not about");
            if (!string.IsNullOrEmpty(who.Npc.CompletionFlag)) _save.Flags.Add(who.Npc.CompletionFlag);
            StandPlayer((Vector2)who.transform.position + TalkFrom);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Frame((Vector2)who.transform.position + new Vector2(0f, 1f));
            var said = new List<string>();
            yield return Talk(who, said, "9-basil-" + air.ToString().ToLowerInvariant() + (Hour > 12f ? "-evening" : ""));
            CollectionAssert.Contains(said, longest, string.Join(" / ", said));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator JuniorAndEileen_AreOverheard_OnTheTuesdayEvening()
        {
            yield return Load();
            NpcConversationDirector director = NpcConversationDirector.Instance;
            Assert.IsNotNull(director, "nobody runs the talks of the island");
            const string Id = "conversation.st_peters.flats_tide";
            ConversationDef talk = Resources.Load<ConversationLibrary>(ConversationLibrary.ResourcesPath).Conversations.Single(c => c.Id == Id);
            yield return At(1, talk.EarliestHour - 0.02f);
            Interactable junior = Neighbour(talk.Participants[0].Id);
            Assert.IsNotNull(junior, "Junior is not on the flats");
            StandPlayer((Vector2)junior.transform.position + new Vector2(0f, -3f));
            yield return Frame((Vector2)junior.transform.position + new Vector2(0f, 1f));
            Time.timeScale = 1f;
            _clock.IsPaused = false;
            _clock.TimeScale = 1f;
            float until = Time.realtimeSinceStartup + 90f;
            bool heard = false;
            while (Time.realtimeSinceStartup < until && _clock.HourOfDay < talk.LatestHour + 0.3f)
            {
                yield return null;
                if (director.Running == null || director.Running.Id != Id) continue;
                heard = true;
                if (!Pictures) break;
                if (director.RunningLineIndex < 1) continue;
                BubblesOnThePlate();
                yield return new WaitForSecondsRealtime(1.6f);
                _stage.SavePlate("7-overheard-tuesday.png", _stage.Capture());
                break;
            }
            Assert.IsTrue(heard, $"not heard by {_clock.HourOfDay:0.00}: {director.LastRefusalReason}; last started {director.LastStartedId}");
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (!_loaded) yield break;
            _loaded = false;
            NeighbourTalk.Use(null, null);
            if (_env != null) WindField.SetValue(_env, _windBefore);
            InteractActorProbe.Reset();
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            Time.timeScale = 1f;
            LogAssert.ignoreFailingMessages = false;
            ShellRestart.DestroyPersistentCore();
            ShellFlow.Reset();
            GameServices.Save = _saveBefore;
            yield return null;
        }
    }
}
#endif
