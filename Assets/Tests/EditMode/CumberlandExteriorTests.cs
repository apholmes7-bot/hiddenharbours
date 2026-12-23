using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.World;
using HiddenHarbours.World.Golf;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Json = HiddenHarbours.App.Editor.KeySceneImport.Json;

namespace HiddenHarbours.Tests.EditMode
{
    public class CumberlandExteriorTests
    {
        Scene _scene;
        GameObject _layer;
        (Collider2D wall, Bounds bounds)[] _walls;

        [OneTimeSetUp]
        public void Open()
        {
            _scene = EditorSceneManager.OpenScene(CumberlandBuilder.LoadPlan().ScenePath, OpenSceneMode.Additive);
            _layer = _scene.GetRootGameObjects().Single(g => g.name == CumberlandExteriors.Root);
            Physics2D.SyncTransforms();
            _walls = _layer.GetComponentsInChildren<Collider2D>().Select(w => (w, w.bounds)).ToArray();
        }

        [OneTimeTearDown]
        public void Close()
        {
            if (_scene.IsValid()) EditorSceneManager.CloseScene(_scene, true);
        }

        [Test]
        public void AllNineScenesHavePicturesAndNoPrompts()
        {
            Assert.That(_layer.GetComponentsInChildren<Interactable>(true), Is.Empty);
            foreach (string scene in new[] { "fork", "village", "route_91", "marina_ashore", "marina", "resort", "clubhouse", "course", "north_beach" })
            {
                var node = _layer.transform.Find("keyscene.cmb_" + scene);
                Assert.That(node, Is.Not.Null, scene);
                var pictures = node.GetComponentsInChildren<SpriteRenderer>(true);
                Assert.That(pictures.Length, Is.Positive, scene);
                foreach (var sr in pictures)
                {
                    Assert.That(sr.sprite, Is.Not.Null, sr.name);
                    StringAssert.DoesNotContain("BankFace_", sr.sprite.name);
                    StringAssert.DoesNotContain("Ledge_", sr.sprite.name);
                    StringAssert.DoesNotContain("TravelLift", sr.sprite.name);
                    StringAssert.DoesNotContain("Houses_Car_", sr.sprite.name);
                }
            }
            Assert.That(_layer.GetComponentsInChildren<NightGlass>(true).Length, Is.GreaterThanOrEqualTo(30));
            Assert.That(_layer.GetComponentsInChildren<SeasonalCanteen>().Length, Is.EqualTo(1));
        }

        [Test]
        public void RoadPathAndGolferCentrelinesStayClear()
        {
            var ground = _layer.GetComponentInChildren<CumberlandGroundZones>();
            Assert.That(ground.Ways.Length, Is.EqualTo(28));
            foreach (var way in ground.Ways) Clear(way.Line, way.Id);
            var course = CumberlandCourse.Read();
            for (int n = 1; n < course.Nodes.Length; ++n)
            {
                var line = new List<Vector2> { course.Nodes[n] };
                line.AddRange(course.Via.Skip(course.ViaStart[n]).Take(course.ViaCount[n]));
                line.Add(course.Nodes[course.Parents[n]]);
                Clear(line, course.NodeNames[n]);
            }
        }

        [Test]
        public void PracticeRoundPlaysAllFourAuthoredHoles()
        {
            const string folder = "Assets/_Project/Data/Golf/";
            var holes = Enumerable.Range(1, 4).Select(i =>
                AssetDatabase.LoadAssetAtPath<GolfHoleDef>(folder + $"CumberlandHole{i:00}.asset").Build()).ToArray();
            var clubs = new[] { "Driver", "Iron", "Wedge", "Putter" }.Select(name =>
                AssetDatabase.LoadAssetAtPath<GolfClubDef>(folder + name + ".asset").Build()).ToArray();
            var rules = AssetDatabase.LoadAssetAtPath<GolfRulesDef>(folder + "PracticeRules.asset").Build();
            var round = new GolfRound(holes, rules);
            // Rehearse shots with the real simulator, then play the nearest safe result through stroke play.
            while (!round.Complete && round.ShotIndex < 40)
            {
                var context = new GolfShotContext(27, 3600, round.ShotIndex, Vector2.zero);
                Vector2 cup = round.CurrentHole.CupPosition;
                float best = float.MaxValue;
                GolfClub choice = default;
                GolfSwing stroke = default;
                foreach (var club in clubs)
                    for (int i = 1; i <= 64; ++i)
                    {
                        var swing = new GolfSwing(cup - round.BallPosition, i / 64f);
                        var result = GolfSimulation.Shoot(round.CurrentHole, club, rules, round.BallPosition, swing, context);
                        if (result.Status != GolfShotStatus.Holed && result.Status != GolfShotStatus.Rest) continue;
                        float distance = result.Status == GolfShotStatus.Holed ? -1 : (cup - result.Position).sqrMagnitude;
                        if (distance >= best) continue;
                        best = distance;
                        choice = club;
                        stroke = swing;
                    }
                Assert.That(best, Is.LessThan(float.MaxValue), round.CurrentHole.Id);
                round.Play(choice, stroke, context);
            }
            Assert.That(round.Complete, Is.True, "Stopped at " + round.BallPosition);
            Assert.That(round.CompletedPar, Is.EqualTo(holes.Sum(h => h.Par)));
        }

        static Vector2 Point(Json point) => new(point.Items[0].Float("x"), point.Items[1].Float("y"));

        [Test]
        public void AllBerthsAndApproachStayOffTheNewFootprints()
        {
            var marina = Json.Parse(File.ReadAllText(CumberlandCourse.SourcePath), "plan").Get("marina");
            var decks = _layer.GetComponentsInChildren<FloatingPlatform>();
            Assert.That(decks.Length, Is.EqualTo(13));
            var gangways = _layer.GetComponentsInChildren<GangwayPlatform>();
            Assert.That(gangways.Length, Is.EqualTo(2));
            foreach (var ramp in gangways)
            {
                Assert.That(ramp.Landing, Is.Not.Null);
                Assert.That(ramp.Landing.Footprint.Contains(ramp.FloatEnd), Is.True, ramp.Id);
                Assert.That(ramp.DropAt(2.2f), Is.EqualTo(.7f).Within(.001f));
                Assert.That(ramp.DropAt(-2.2f), Is.EqualTo(5.1f).Within(.001f));
            }
            var paths = new List<Json> { marina.Get("approach").Get("measured").Get("route") };
            foreach (var berth in marina.Get("berths").Items)
                if (berth.Has("keels")) paths.AddRange(berth.Get("keels").Items);
                else paths.Add(berth.Get("keel"));
            Assert.That(paths.Count, Is.EqualTo(13));
            foreach (var path in paths) Clear(path.Items.Select(Point).ToArray(), "keel", decks);
        }

        // Sample the entire polyline including its ends, with room for the walker's feet.
        void Clear(IList<Vector2> line, string id, FloatingPlatform[] decks = null)
        {
            const float step = .2f, radius = .25f;
            for (int i = 1; i < line.Count; ++i)
            {
                Vector2 a = line[i - 1], b = line[i];
                int count = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / step));
                for (int n = 0; n <= count; ++n)
                {
                    Vector2 at = Vector2.Lerp(a, b, (float)n / count);
                    foreach (var (wall, bounds) in _walls)
                        if (bounds.SqrDistance(at) <= radius * radius &&
                            (wall.ClosestPoint(at) - at).sqrMagnitude < radius * radius)
                            Assert.Fail($"{id} at {at} blocked by {wall.name}");
                    if (decks == null) continue;
                    foreach (var deck in decks)
                        if (deck.Footprint.Contains(at)) Assert.Fail($"{id} at {at} crosses {deck.Id}");
                }
            }
        }
    }
}
