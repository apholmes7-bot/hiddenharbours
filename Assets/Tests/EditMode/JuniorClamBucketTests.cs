using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.App.Editor;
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
    /// Junior's digging produces something (2026-12-20): he fetches his bucket from beside his barrel, sets it down
    /// beside his digging spot, and digs, lifts a clam out and puts it in the bucket, again and again, the bucket
    /// filling; at his hour he picks the bucket up and walks away up the sand with it, tips the clams into his barrel
    /// and leaves the bucket there for next time. All from the clock; the clams are dressing, not goods.
    /// </summary>
    public class JuniorClamBucketTests
    {
        const string ScenePath = "Assets/_Project/Scenes/StPeters.unity";
        const string RoutinePath = "Assets/_Project/Data/Routines/JuniorPoirierRoutine.asset";
        const string BucketPath = "Assets/_Project/Data/NPCs/Activities/FlatsDigBucketActivity.asset";
        const string SkinPath = "Assets/_Project/Data/Characters/SkinNext/junior_poirier_rig12.asset";
        const string Bucket = "prop.clam_bucket";
        static readonly Vector2 Barrel = StPetersBuilder.WetBucketPos;
        static readonly int[] Seeds = { 4242, 0, 1, 7, 42, 99, 1234, 2026, 31337, 65535, -1, 8675309 };

        Scene _scene;
        bool _openedHere;
        RoutineStations _stations;
        RoutineLanes _lanes;
        RoutineDef _junior;
        NpcChoreographyActivityDef _bucket;
        float _perHour;

        [OneTimeSetUp]
        public void Load()
        {
            _junior = AssetDatabase.LoadAssetAtPath<RoutineDef>(RoutinePath);
            _bucket = AssetDatabase.LoadAssetAtPath<NpcChoreographyActivityDef>(BucketPath);
            Assert.That(_junior, Is.Not.Null, RoutinePath);
            Assert.That(_bucket, Is.Not.Null, BucketPath);
            _scene = SceneManager.GetSceneByPath(ScenePath);
            _openedHere = !_scene.isLoaded;
            if (_openedHere) _scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            foreach (GameObject root in _scene.GetRootGameObjects())
            {
                if (_lanes == null) _lanes = root.GetComponentInChildren<RoutineLanes>(true);
                if (_stations == null) _stations = root.GetComponentInChildren<RoutineStations>(true);
            }
            Assert.That(_lanes, Is.Not.Null);
            Assert.That(_stations, Is.Not.Null);
            _perHour = GameConfig.DefaultSecondsPerDay / RoutineSchedule.HoursPerDay;
        }

        [OneTimeTearDown]
        public void Close()
        {
            if (_openedHere && _scene.IsValid()) EditorSceneManager.CloseScene(_scene, true);
        }

        IEnumerable<ChoreoStep> AllSteps() => _bucket.Opening.Concat(_bucket.Loop).Concat(_bucket.Closing);

        [Test]
        public void TheWorkLoop_DigsLiftsAClam_AndPutsItInTheBucketBesideHim()
        {
            ChoreoStep[] loop = _bucket.Loop;
            int dig = System.Array.FindIndex(loop, s => s.State == "dig");
            int lift = System.Array.FindIndex(loop, s => s.State == "pickShell");
            int fill = System.Array.FindIndex(loop, s => s.Action == ChoreoPieceAction.Fill && s.Piece == Bucket);
            Assert.That(dig, Is.GreaterThanOrEqualTo(0), "he digs");
            Assert.That(lift, Is.GreaterThan(dig), "then lifts a clam out of the hole");
            Assert.That(fill, Is.GreaterThan(lift), "then puts it in the bucket");
            Assert.That(loop.Any(s => s.Walk), Is.False, "all at his digging spot");
            Assert.That(loop[dig].HeldProp, Is.Not.Null, "with his shovel");

            // He faces the bucket to put the clam in it.
            Vector2 bucketAt = PlacedAt(ChoreoPieceAction.SetDown, inOpening: true);
            Vector2 to = bucketAt - loop[fill].At;
            float bearing = Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg;
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(loop[fill].FacingDegrees, bearing)), Is.LessThan(50f),
                        "facing the bucket as he puts the clam in");
            Assert.That(to.magnitude, Is.InRange(0.3f, 1.0f), "the bucket is beside him, an arm's length off");
        }

        Vector2 PlacedAt(ChoreoPieceAction action, bool inOpening)
        {
            ChoreoStep[] list = inOpening ? _bucket.Opening : _bucket.Closing;
            ChoreoStep s = list.Last(x => x.Action == action && x.Piece == Bucket);
            return s.PlaceAt;
        }

        [Test]
        public void TheBucket_IsFetched_FillsAsHeDigs_AndIsCarriedAwayAndEmptiedAtHisHour()
        {
            const float Speed = 1.35f;
            foreach (double window in new[] { 200d, 400d, 1200d })
            {
                var seen = new List<ChoreoPieceWhere>();
                int fills = 0, most = 0;
                bool emptiedOnce = false;
                for (double t = 0d; t < window; t += 0.1d)
                {
                    ChoreoPieceWhere w = _bucket.PieceAt(Bucket, t, window, Speed, out int f, out bool emptied, out _, out _);
                    if (seen.Count == 0 || seen[seen.Count - 1] != w) seen.Add(w);
                    if (!emptied) Assert.That(f, Is.GreaterThanOrEqualTo(fills), $"window {window}: the bucket only fills while he digs");
                    if (emptied && !emptiedOnce)
                    {
                        emptiedOnce = true;
                        Assert.That(seen.Last(), Is.EqualTo(ChoreoPieceWhere.InHands), "he empties it holding it, at the barrel");
                    }
                    fills = f;
                    most = Mathf.Max(most, f);
                }
                Assert.That(seen, Is.EqualTo(new[]
                {
                    ChoreoPieceWhere.AtHome, ChoreoPieceWhere.InHands, ChoreoPieceWhere.AtHome, ChoreoPieceWhere.InHands,
                    ChoreoPieceWhere.AtHome,
                }), $"window {window}: by the barrel (as the day left it), in his hands, beside him, in his hands, by the barrel");
                Assert.That(most, Is.GreaterThan(0), $"window {window}: clams go in");
                Assert.That(emptiedOnce, Is.True, "tipped into the barrel at the end");
                Assert.That(fills, Is.EqualTo(0), "the bucket is left empty by the barrel");
            }
        }

        [Test]
        public void HeIsDiggingUntilHisHour_ThenTheBucketGoesWithHim()
        {
            const float Speed = 1.35f;
            const double Window = 300d;
            _bucket.Layout(Window, Speed, out _, out _, out _, out double closingStart, out float stretch, out bool inClosing);
            Assert.That(inClosing, Is.True, "the slack is digging before his hour, not standing");
            Assert.That(_bucket.TrySampleAt(closingStart + 0.3d, Window, Speed, 0d, out var before), Is.True);
            Assert.That(before.State, Is.EqualTo("dig"), "digging on into the last moments before he packs up");
            double picked = -1d;
            for (double t = closingStart; t < Window; t += 0.05d)
                if (_bucket.PieceAt(Bucket, t, Window, Speed, out _) == ChoreoPieceWhere.InHands) { picked = t; break; }
            Assert.That(picked, Is.GreaterThan(0d));
            Assert.That(Window - picked, Is.LessThan(12d), "he picks it up at his hour and walks away with it");
            Assert.That(_bucket.TrySampleAt(picked + 1.2d, Window, Speed, 0d, out var walking), Is.True);
            Assert.That(walking.State, Is.EqualTo("walk_buckets"), "carrying the bucket, his bucket walk");
        }

        [Test]
        public void TheBarrelIsWhereHeEmptiesIt_AndLeavesIt()
        {
            Assert.That(_stations.TryFind(StPetersRoutines.StationFlatsDig, out RoutineStationEntry dig), Is.True);
            Vector2 rest = dig.Position + PlacedAt(ChoreoPieceAction.SetDown, inOpening: false);
            Assert.That(Vector2.Distance(rest, Barrel), Is.LessThan(1.2f), "the bucket stands by his barrel");
            Vector2 tip = dig.Position + _bucket.Closing.Single(s => s.Action == ChoreoPieceAction.Empty).At;
            Assert.That(Vector2.Distance(tip, Barrel), Is.LessThan(1.5f), "he tips it standing at the barrel");
            Vector2 fetch = dig.Position + _bucket.StartAt;
            Assert.That(Vector2.Distance(fetch, rest), Is.LessThan(1.0f), "he fetches it from where he left it");
        }

        [Test]
        public void OverHisDays_TheBucketIsByTheBarrelAtNight_AndHasClamsInItAtNoon()
        {
            foreach (int seed in Seeds)
            {
                RoutinePlan plan = RoutinePlanner.Build(_junior, _stations, _lanes, seed, out _, out string problem, _perHour);
                Assert.That(plan, Is.Not.Null, problem);
                Assert.That(NpcChoreographyProps.PlanHasProps(plan), Is.True);
                RoutinePose night = plan.SampleAt(3f, _perHour);
                ChoreoPieceWhere w = NpcChoreographyProps.PropAt(plan, Bucket, 3f, _perHour, in night, out int f,
                                                                 out Vector2 home, out _);
                Assert.That(w, Is.EqualTo(ChoreoPieceWhere.AtHome), $"seed {seed}: by the barrel at 3 am");
                Assert.That(Vector2.Distance(home, Barrel), Is.LessThan(1.2f), $"seed {seed}: {home}");
                Assert.That(f, Is.EqualTo(0), $"seed {seed}: empty overnight");

                RoutinePose noon = plan.SampleAt(11.5f, _perHour);
                w = NpcChoreographyProps.PropAt(plan, Bucket, 11.5f, _perHour, in noon, out f, out home, out _);
                Assert.That(w, Is.EqualTo(ChoreoPieceWhere.AtHome), $"seed {seed}: beside him at 11:30");
                Assert.That(f, Is.GreaterThan(_bucket.Props[0].FillsPerPicture), $"seed {seed}: a morning's clams in it");
            }
        }

        [Test]
        public void EveryClipHeIsGiven_IsOneHisSkinDraws_AtItsOwnLength()
        {
            var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(SkinPath);
            Assert.That(skin, Is.Not.Null, SkinPath);
            var lengths = new TavernClipSchedule.SkinClipLengths(skin);
            foreach (ChoreoStep s in AllSteps())
            {
                if (string.IsNullOrEmpty(s.State)) continue;
                Assert.That(lengths.TryClip(s.State, out float seconds, out _), Is.True, $"his skin draws '{s.State}'");
                Assert.That(skin.DrawsAsMesh(s.State), Is.True, $"'{s.State}' is on his mesh rig");
                if (s.ClipSeconds > 0f) Assert.That(s.ClipSeconds, Is.EqualTo(seconds).Within(1e-2f), s.State);
            }
            Assert.That(skin.DrawsAsMesh(_bucket.CarryWalkState), Is.True, "he walks to and from work carrying it");
            ChoreoProp prop = _bucket.Props.Single(p => p.Id == Bucket);
            Assert.That(prop.SpritesByFill, Is.Not.Empty);
            Assert.That(prop.SpritesByFill.All(x => x != null), Is.True, "every bucket picture is existing art");
        }
    }
}
