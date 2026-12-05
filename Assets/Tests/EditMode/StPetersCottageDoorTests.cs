using System.IO;
using System.Linq;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The Whelps cottage door: it can be knocked on, nobody answers while its keeper is indoors, the words
    /// are inner-voice lines a writer can change, and the scene holds the door its step writes.</summary>
    public class StPetersCottageDoorTests
    {
        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(asset, Is.Not.Null, "nothing at " + path);
            return asset;
        }

        static InnerVoiceLineDef[] Lines() => AssetDatabase.FindAssets("t:" + nameof(InnerVoiceLineDef))
            .Select(g => AssetDatabase.LoadAssetAtPath<InnerVoiceLineDef>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(l => l != null).ToArray();

        [Test]
        public void TheDoor_IsData_AndEachOfItsAnswersIsALine()
        {
            var door = Load<KnockDoorDef>(WhelpsCottageDoorPath);
            Assert.That(door.Id, Is.EqualTo("door.stp_whelps_cottage"));
            Assert.That(door.VerbLabel, Is.Not.Empty);
            Assert.That(door.IndoorsCueId, Is.Not.EqualTo(door.OutCueId), "indoors and out say different things");
            InnerVoiceLineDef[] lines = Lines();
            foreach (string cue in new[] { door.IndoorsCueId, door.OutCueId })
            {
                InnerVoiceLineDef line = lines.SingleOrDefault(l => l.Trigger == InnerVoiceTrigger.Cue && l.SubjectId == cue);
                Assert.That(line, Is.Not.Null, "no line answers " + cue);
                Assert.That(line.Line, Is.Not.Empty, cue);
                Assert.That(line.OnceOnly, Is.False, "a door can be knocked on more than once: " + cue);
            }
            Assert.That(lines.Single(l => l.SubjectId == door.IndoorsCueId).Line, Does.Contain("Nobody answers"));
        }

        [Test]
        public void AKnock_AtNightWhenSheIsIndoors_IsAnsweredByNobody()
        {
            var def = ScriptableObject.CreateInstance<KnockDoorDef>();
            try
            {
                def.IndoorsCueId = "cue.test.nobody"; def.OutCueId = "cue.test.out";
                Assert.That(def.CueFor(householdIndoors: true), Is.EqualTo("cue.test.nobody"));
                Assert.That(def.CueFor(householdIndoors: false), Is.EqualTo("cue.test.out"));

                var go = new GameObject("door");
                try
                {
                    var door = go.AddComponent<KnockDoor>();
                    Assert.That(door.IsAvailable, Is.False, "a door with no Def offers nothing");
                    door.Configure(def, null);
                    Assert.That(door.IsAvailable, Is.True);
                    Assert.That(door.CueNow, Is.EqualTo("cue.test.out"), "with nobody living there the house is empty, never 'indoors'");
                }
                finally { Object.DestroyImmediate(go); }
            }
            finally { Object.DestroyImmediate(def); }
        }

        [Test]
        public void TheScene_HoldsTheDoor_AtTheCottage_AndItKnowsWhoLivesThere()
        {
            var scene = SceneYaml.Parse(File.ReadAllText(ScenePath));
            var owned = scene.SubtreeOf(scene.RootNamed(KeepersRootName).FileId);
            var doors = scene.Docs.Where(d => owned.Contains(d.FileId) && d.IsScript(typeof(KnockDoor).FullName)).ToList();
            Assert.That(doors.Count, Is.EqualTo(2), "two doors to knock on, the Whelps cottage's and the light keepers' house");
            var households = new System.Collections.Generic.HashSet<long>();
            foreach (var door in doors)
            {
                long household = door.FieldRef("_household");
                var round = scene.Get(household);
                Assert.That(round, Is.Not.Null, "the door names a keeper that is in the scene");
                Assert.That(round.IsScript(typeof(KeeperRound).FullName), Is.True);
                households.Add(household);
            }
            Assert.That(households.Count, Is.EqualTo(2), "each keeper has a door of their own");
        }

        // ---- owner 2026-12-03: the keepers answer a knock at night ----

        sealed class Clock : HiddenHarbours.Core.IGameClock
        {
            public double TotalSeconds { get; set; }
            public HiddenHarbours.Core.GameTime Now => default;
            public HiddenHarbours.Core.Season Season => default;
            public int Year => 1;
            public int DayIndex => 0;
            public int DayOfSeason => 1;
            public HiddenHarbours.Core.Weekday Weekday => default;
            public bool IsMarketDay => false;
            public float HourOfDay { get; set; }
            public float DayFraction => HourOfDay / 24f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1;
        }

        [Test]
        public void BothKeepersDoors_AnswerAKnockWhenTheyAreIndoors_AtAStepOnTheirPost()
        {
            var posts = LoadKeeperPosts();
            foreach (string path in new[] { WhelpsCottageDoorPath, LightHouseDoorPath })
            {
                var door = Load<KnockDoorDef>(path);
                Assert.That(door.Answers, Is.True, path + " must answer at night");
                Assert.That(posts.Any(p => p.Stops.Any(s => s.StationId == door.AnswerStationId && !s.OutOfSight)), Is.True,
                    path + ": the answer place is not an open place on a keeper's post");
                InnerVoiceLineDef[] lines = Lines();
                foreach (string cue in new[] { door.IndoorsCueId, door.OutCueId, door.AnsweredCueId })
                    Assert.That(lines.Count(l => l.Trigger == InnerVoiceTrigger.Cue && l.SubjectId == cue), Is.EqualTo(1), "no line answers " + cue);
            }
        }

        [Test]
        public void AKnock_AtNight_BringsTheKeeperToTheStep_ToTalkTo_ThenBackIndoors()
        {
            var def = ScriptableObject.CreateInstance<KnockDoorDef>();
            var routine = ScriptableObject.CreateInstance<RoutineDef>();
            var keeper = new GameObject("keeper");
            var doorGo = new GameObject("door");
            var clock = new Clock { HourOfDay = 23f, TotalSeconds = 1000d };
            HiddenHarbours.Core.GameServices.Clock = clock;
            try
            {
                routine.Entries = new[]
                {
                    new RoutineEntry { StartHour = 6f, StationId = "yard" },
                    new RoutineEntry { StartHour = 21f, StationId = "in" },
                };
                var round = keeper.AddComponent<KeeperRound>();
                var so = new SerializedObject(round);
                so.FindProperty("_routine").objectReferenceValue = routine;
                var stops = so.FindProperty("_stops");
                stops.arraySize = 3;
                void Stop(int i, string id, Vector2 at, bool hidden)
                {
                    var s = stops.GetArrayElementAtIndex(i);
                    s.FindPropertyRelative("Id").stringValue = id;
                    s.FindPropertyRelative("Position").vector2Value = at;
                    s.FindPropertyRelative("OutOfSight").boolValue = hidden;
                }
                Stop(0, "yard", new Vector2(5f, 0f), false);
                Stop(1, "in", new Vector2(0f, 2f), true);
                Stop(2, "step", new Vector2(0f, 1f), false);
                so.ApplyModifiedPropertiesWithoutUndo();

                def.IndoorsCueId = "cue.test.nobody"; def.OutCueId = "cue.test.out";
                def.AnswersWhenIndoors = true; def.AnswerStationId = "step"; def.AnswerGameMinutes = 30f;
                var door = doorGo.AddComponent<KnockDoor>();
                door.Configure(def, round);

                round.Stand();
                Assert.That(round.IsIndoors, Is.True, "abed at eleven");
                door.Knock();
                Assert.That(round.IsAnswering, Is.True, "he comes to the door");
                Assert.That(round.IsIndoors, Is.False, "and can be talked to");
                Assert.That((Vector2)keeper.transform.position, Is.EqualTo(new Vector2(0f, 1f)), "on the step");
                Assert.That(door.IsAvailable, Is.False, "nothing to knock on while he stands in the doorway");

                clock.TotalSeconds += 31d * HiddenHarbours.Core.GameServices.SecondsPerDay / (24d * 60d);
                round.Stand();
                Assert.That(round.IsAnswering, Is.False, "the while is over");
                Assert.That(round.IsIndoors, Is.True, "back indoors");
                Assert.That(door.IsAvailable, Is.True);

                def.AnswersWhenIndoors = false;
                door.Knock();
                Assert.That(round.IsAnswering, Is.False, "a door that does not answer stays shut");
                def.AnswersWhenIndoors = true;

                clock.HourOfDay = 10f;
                round.Stand();
                Assert.That(round.IsIndoors, Is.False);
                door.Knock();
                Assert.That(round.IsAnswering, Is.False, "by day he is out, and a knock says so");
            }
            finally
            {
                HiddenHarbours.Core.GameServices.Clock = null;
                Object.DestroyImmediate(keeper); Object.DestroyImmediate(doorGo);
                Object.DestroyImmediate(def); Object.DestroyImmediate(routine);
            }
        }
    }
}
