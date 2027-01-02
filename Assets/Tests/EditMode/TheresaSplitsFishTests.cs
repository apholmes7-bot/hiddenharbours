using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Theresa splits and salts at the wharf: a fish comes up out of the box in her hands, lies on the table under the
    /// knife, goes along to the barrel in her hands and is salted under. Her table, barrel and box stand there all day,
    /// and nobody's way along the wharf goes through them.
    /// </summary>
    public class TheresaSplitsFishTests
    {
        const string ScenePath = "Assets/_Project/Scenes/StPeters.unity";
        const string WorkPath = "Assets/_Project/Data/NPCs/Activities/WharfSplittingActivity.asset";
        const string RoutineFolder = "Assets/_Project/Data/Routines";
        const string TheresaPath = RoutineFolder + "/TheresaGillisRoutine.asset";
        const string Fish = "prop.salt_fish";

        Scene _scene;
        bool _openedHere;
        RoutineStations _stations;
        RoutineLanes _lanes;
        RoutineDef _theresa;
        NpcChoreographyActivityDef _work;
        float _perHour;

        [OneTimeSetUp]
        public void Load()
        {
            _theresa = AssetDatabase.LoadAssetAtPath<RoutineDef>(TheresaPath);
            _work = AssetDatabase.LoadAssetAtPath<NpcChoreographyActivityDef>(WorkPath);
            Assert.That(_theresa, Is.Not.Null, TheresaPath);
            Assert.That(_work, Is.Not.Null, WorkPath);
            _scene = SceneManager.GetSceneByPath(ScenePath);
            _openedHere = !_scene.isLoaded;
            if (_openedHere) _scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            foreach (GameObject root in _scene.GetRootGameObjects())
            {
                if (_lanes == null) _lanes = root.GetComponentInChildren<RoutineLanes>(true);
                if (_stations == null) _stations = root.GetComponentInChildren<RoutineStations>(true);
            }
            _perHour = GameConfig.DefaultSecondsPerDay / RoutineSchedule.HoursPerDay;
        }

        [OneTimeTearDown]
        public void Close()
        {
            if (_openedHere && _scene.IsValid()) EditorSceneManager.CloseScene(_scene, true);
        }

        RoutinePlan PlanOf(RoutineDef r, int seed)
        {
            RoutinePlan plan = RoutinePlanner.Build(r, _stations, _lanes, seed, out _, out string problem, _perHour);
            Assert.That(plan, Is.Not.Null, $"{r.Id}: {problem}");
            return plan;
        }

        [Test]
        public void EachFish_GoesFromTheBox_ToTheTable_ToTheBarrel_InHerHands()
        {
            const float Speed = 1.05f;
            float cycle = NpcChoreographyActivityDef.ListSeconds(_work.Loop, new Vector2(-2.3f, 0.95f), Speed, out Vector2 end);
            Assert.That(Vector2.Distance(end, new Vector2(-2.3f, 0.95f)), Is.LessThan(1e-4f), "round and round from one place");
            float into = NpcChoreographyActivityDef.ListSeconds(_work.Opening, _work.StartAt, Speed, out _);
            var seen = new List<ChoreoPieceWhere>();
            for (double t = into; t < into + cycle - 0.01; t += 0.02)
            {
                ChoreoPieceWhere w = _work.PieceAt(Fish, t, 400d, Speed, out _);
                if (seen.Count == 0 || seen[seen.Count - 1] != w) seen.Add(w);
                _work.TrySampleAt(t, 400d, Speed, 0d, out NpcChoreographyActivityDef.Sample s);
                if (s.State == "chop") Assert.That(w, Is.EqualTo(ChoreoPieceWhere.AtHome), "the knife only works over a fish");
            }
            Assert.That(seen, Is.EqualTo(new[]
            {
                ChoreoPieceWhere.Gone, ChoreoPieceWhere.InHands, ChoreoPieceWhere.AtHome, ChoreoPieceWhere.InHands,
                ChoreoPieceWhere.AtHome, ChoreoPieceWhere.Gone,
            }));
            Assert.That(_work.PieceAt(Fish, 400d, 400d, Speed, out _), Is.EqualTo(ChoreoPieceWhere.Gone), "none left in her hands");
        }

        [Test]
        public void HerTableBarrelAndBox_StandThereAllDay()
        {
            RoutinePlan plan = PlanOf(_theresa, 4242);
            Assert.That(_stations.TryFind("station.st_peters.wharf_stage_b", out RoutineStationEntry stage), Is.True);
            foreach (ChoreoProp prop in _work.Props.Where(p => p.Stays))
                for (float h = 0f; h < 24f; h += 0.1f)
                {
                    RoutinePose pose = plan.SampleAt(h, _perHour);
                    Assert.That(NpcChoreographyProps.PropAt(plan, prop.Id, h, _perHour, in pose, out _, out Vector2 home, out _),
                                Is.EqualTo(ChoreoPieceWhere.AtHome), $"{prop.Id} at {h:0.0}");
                    Assert.That(Vector2.Distance(home, stage.Position + prop.At), Is.LessThan(1e-3f), $"{prop.Id} at {h:0.0}");
                }
        }

        [Test]
        public void EveryClip_IsOneSheDraws()
        {
            foreach (string guid in AssetDatabase.FindAssets("theresa_gillis t:CharacterSkinDef", new[] { "Assets/_Project/Data/Characters" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var lengths = new TavernClipSchedule.SkinClipLengths(AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(path));
                foreach (ChoreoStep s in _work.Opening.Concat(_work.Loop).Concat(_work.Closing).Where(s => !string.IsNullOrEmpty(s.State)))
                {
                    Assert.That(lengths.TryClip(s.State, out float seconds, out _), Is.True, $"{path}: {s.State}");
                    if (s.ClipSeconds > 0f) Assert.That(s.ClipSeconds, Is.EqualTo(seconds).Within(0.03f), $"{path}: {s.State}");
                }
            }
        }

        [Test]
        public void NobodyWalksThroughThem()
        {
            Assert.That(_stations.TryFind("station.st_peters.wharf_stage_b", out RoutineStationEntry stage), Is.True);
            Rect[] solid = _work.Props.Where(p => p.SolidMetres != Vector2.zero)
                .Select(p => new Rect(stage.Position + p.At - p.SolidMetres * 0.5f, p.SolidMetres)).ToArray();
            Assert.That(solid.Length, Is.EqualTo(3));
            var through = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:RoutineDef", new[] { RoutineFolder }))
            {
                var r = AssetDatabase.LoadAssetAtPath<RoutineDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (r.RegionId != _theresa.RegionId || r.SpansRegionsIn(r.Entries)) continue;
                foreach (int seed in new[] { 4242, 7, 2026 })
                {
                    RoutinePlan plan = PlanOf(r, seed);
                    for (float h = 0f; h < 24f; h += 0.1f / _perHour)
                    {
                        RoutinePose pose = plan.SampleAt(h, _perHour);
                        pose = NpcChoreographyActivityDef.Choreograph(plan, in pose, h, _perHour, out _);
                        if (solid.Any(s => s.Contains(pose.Position))) { through.Add($"{r.Id} seed {seed} at {h:0.00}: {pose.Position}"); break; }
                    }
                }
            }
            Assert.That(through, Is.Empty);
        }
    }
}
