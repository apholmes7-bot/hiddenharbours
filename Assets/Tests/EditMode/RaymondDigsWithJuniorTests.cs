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
    /// Raymond digs with his son (2026-12-20, the director chose Raymond: "it should be someone else with junior
    /// digging", "the standing in awkward and boring"). For part of Junior's afternoon on the flats his father comes
    /// down with the farmhouse's own bucket, digs at his own spot two strides east of Junior's, toward him, lifts each
    /// clam into his bucket, and carries it home up the hill for the supper. Locked here: both are on the flats
    /// together every day of the week, never within a body width of each other, of either bucket or of the barrel, and
    /// neither ever just stands there.
    /// </summary>
    public class RaymondDigsWithJuniorTests
    {
        const string ScenePath = "Assets/_Project/Scenes/StPeters.unity";
        const string JuniorPath = "Assets/_Project/Data/Routines/JuniorPoirierRoutine.asset";
        const string RaymondPath = "Assets/_Project/Data/Routines/RaymondPoirierRoutine.asset";
        const string EileenPath = "Assets/_Project/Data/Routines/EileenDoironRoutine.asset";
        const string BesidePath = "Assets/_Project/Data/NPCs/Activities/FlatsDigBesideActivity.asset";
        const string BucketPath = "Assets/_Project/Data/NPCs/Activities/FlatsDigBucketActivity.asset";
        const string RaymondVisualPath = "Assets/_Project/Data/Characters/RaymondPoirierIso.asset";
        const string JuniorBucket = "prop.clam_bucket";
        const string RaymondBucket = "prop.farmhouse_clam_bucket";
        const int DaysPerWeek = 7;
        const float SpringHighWater = StPetersBuilder.TideMean + StPetersBuilder.TideAmplitude;
        /// <summary>Sampling step, game hours (0.125 real seconds at the shipped day length).</summary>
        const float Step = 1f / 600f;
        /// <summary>The least time the two dig together on any day, game hours.</summary>
        const float LeastTogetherHours = 1f;
        static readonly int[] Seeds = { 4242, 0, 1, 7, 42, 99, 1234, 2026, 31337, 65535, -1, 8675309 };
        static readonly Vector2 Barrel = StPetersBuilder.WetBucketPos;

        Scene _scene;
        bool _openedHere;
        RoutineStations _stations;
        RoutineLanes _lanes;
        RoutineDef _junior, _raymond, _eileen;
        NpcChoreographyActivityDef _beside, _bucket;
        float _perHour, _bodyWidth;

        [OneTimeSetUp]
        public void Load()
        {
            _junior = AssetDatabase.LoadAssetAtPath<RoutineDef>(JuniorPath);
            _raymond = AssetDatabase.LoadAssetAtPath<RoutineDef>(RaymondPath);
            _eileen = AssetDatabase.LoadAssetAtPath<RoutineDef>(EileenPath);
            Assert.That(_eileen, Is.Not.Null, EileenPath);
            _beside = AssetDatabase.LoadAssetAtPath<NpcChoreographyActivityDef>(BesidePath);
            _bucket = AssetDatabase.LoadAssetAtPath<NpcChoreographyActivityDef>(BucketPath);
            Assert.That(_junior, Is.Not.Null, JuniorPath);
            Assert.That(_raymond, Is.Not.Null, RaymondPath);
            Assert.That(_beside, Is.Not.Null, BesidePath);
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
            var config = ScriptableObject.CreateInstance<GameConfig>();
            _bodyWidth = config.OverTheSideBodyWidthMetres;   // a person's width, the game's own figure
            Object.DestroyImmediate(config);
        }

        [OneTimeTearDown]
        public void Close()
        {
            if (_openedHere && _scene.IsValid()) EditorSceneManager.CloseScene(_scene, true);
        }

        /// <summary>The plan the game walks on day <paramref name="day"/> of the week (Junior's Wednesday is his creek
        /// day, laid out as the creek tests lay it).</summary>
        RoutinePlan PlanFor(RoutineDef r, int day, int seed)
        {
            RoutineEntry[] entries = RoutineLegs.EntriesFor(r, day, DaysPerWeek, out int weekly);
            string problem;
            RoutineStop[] stops;
            if (!r.SpansRegionsIn(entries))
                stops = RoutinePlanner.ResolveStops(r, _stations, _lanes, seed, out problem);
            else
            {
                var deps = new float[entries.Length];
                RoutineLegs.DepartureHours(r, entries, weekly, day, seed, deps);
                stops = RoutinePlanner.OwnRegionStops(r, entries, deps, _stations, out problem);
            }
            Assert.That(stops, Is.Not.Null, $"{r.Id} day {day} seed {seed}: {problem}");
            RoutinePlan plan = RoutinePlanner.BuildFromStops(r.Id, stops, _lanes, r.WalkSpeedMetresPerSecond,
                                                             r.CatchUpSpeedMetresPerSecond, out _, out problem, _perHour);
            Assert.That(plan, Is.Not.Null, $"{r.Id} day {day} seed {seed}: {problem}");
            return plan;
        }

        /// <summary>Where they are at <paramref name="hour"/>, with the work's steps played on the pose; true when they are
        /// at the block of <paramref name="work"/> and not on the walk to it.</summary>
        bool At(RoutinePlan plan, NpcChoreographyActivityDef work, float hour, out Vector2 where,
                out NpcChoreographyActivityDef.Sample sample, out RoutinePose pose)
        {
            pose = plan.SampleAt(hour, _perHour);
            RoutinePose acted = NpcChoreographyActivityDef.Choreograph(plan, in pose, hour, _perHour, out sample);
            where = acted.Position;
            return !pose.Walking && ReferenceEquals(plan.DoingAt(pose.BlockIndex), work);
        }

        [Test]
        public void EveryDay_BothDigTogether_NeverWithinABodyWidth_OfEachOtherTheBucketsOrTheBarrel()
        {
            var report = new List<string>();
            float closeJ = float.MaxValue, closeJB = float.MaxValue, closeRB = float.MaxValue, closeBarrel = float.MaxValue;
            float closeE = float.MaxValue;
            float leastTogether = float.MaxValue;
            foreach (int seed in Seeds)
            for (int day = 0; day < DaysPerWeek; day++)
            {
                RoutinePlan j = PlanFor(_junior, day, seed), r = PlanFor(_raymond, day, seed), e = PlanFor(_eileen, day, seed);
                float together = 0f;
                for (float h = 12f; h < 20f; h += Step)
                {
                    // Eileen at the flats lookout (her sunset, from 16:30) when Raymond is about.
                    RoutinePose ePose = e.SampleAt(h, _perHour);
                    if (Vector2.Distance(ePose.Position, StPetersRoutines.FlatsDigBeside) < 6f)
                    {
                        RoutinePose rAt = r.SampleAt(h, _perHour);
                        RoutinePose rActed = NpcChoreographyActivityDef.Choreograph(r, in rAt, h, _perHour, out _);
                        float d = Vector2.Distance(rActed.Position, ePose.Position);
                        closeE = Mathf.Min(closeE, d);
                        Assert.That(d, Is.GreaterThan(_bodyWidth), $"seed {seed} day {day} {h:0.000} h: Raymond is {d:0.00} m from Eileen");
                    }
                    bool jDigs = At(j, _bucket, h, out Vector2 jp, out _, out RoutinePose jPose);
                    bool rDigs = At(r, _beside, h, out Vector2 rp, out _, out RoutinePose rPose);
                    if (jDigs && rDigs) together += Step;
                    // Raymond anywhere near the flats (at his work, or on his walk down or up).
                    bool rNear = Vector2.Distance(rp, StPetersRoutines.FlatsDigBeside) < 6f;
                    bool jNear = Vector2.Distance(jp, StPetersRoutines.JuniorSpot) < 6f;
                    if (!rNear) continue;
                    string when = $"seed {seed} day {day} {h:0.000} h";
                    if (jNear)
                    {
                        float d = Vector2.Distance(rp, jp);
                        closeJ = Mathf.Min(closeJ, d);
                        Assert.That(d, Is.GreaterThan(_bodyWidth), $"{when}: Raymond {rp} and Junior {jp} are {d:0.00} m apart");
                    }
                    ChoreoPieceWhere jb = NpcChoreographyProps.PropAt(j, JuniorBucket, h, _perHour, in jPose, out _, out Vector2 jbAt, out _);
                    if (jb == ChoreoPieceWhere.AtHome)
                    {
                        float d = Vector2.Distance(rp, jbAt);
                        closeJB = Mathf.Min(closeJB, d);
                        Assert.That(d, Is.GreaterThan(_bodyWidth), $"{when}: Raymond is {d:0.00} m from Junior's bucket");
                    }
                    ChoreoPieceWhere rb = NpcChoreographyProps.PropAt(r, RaymondBucket, h, _perHour, in rPose, out _, out Vector2 rbAt, out _);
                    if (rb == ChoreoPieceWhere.AtHome && jNear)
                    {
                        float d = Vector2.Distance(jp, rbAt);
                        closeRB = Mathf.Min(closeRB, d);
                        Assert.That(d, Is.GreaterThan(_bodyWidth), $"{when}: Junior is {d:0.00} m from Raymond's bucket");
                    }
                    float b = Vector2.Distance(rp, Barrel);
                    closeBarrel = Mathf.Min(closeBarrel, b);
                    Assert.That(b, Is.GreaterThan(_bodyWidth), $"{when}: Raymond is {b:0.00} m from the barrel");
                }
                leastTogether = Mathf.Min(leastTogether, together);
                Assert.That(together, Is.GreaterThanOrEqualTo(LeastTogetherHours),
                            $"seed {seed} day {day}: they dig together for only {together:0.00} h");
            }
            TestContext.WriteLine($"body width {_bodyWidth:0.00} m; least together {leastTogether:0.00} h; closest Raymond-Junior " +
                                  $"{closeJ:0.00} m, Raymond-Junior's bucket {closeJB:0.00} m, Junior-Raymond's bucket {closeRB:0.00} m, " +
                                  $"Raymond-barrel {closeBarrel:0.00} m, Raymond-Eileen {closeE:0.00} m");
        }

        [Test]
        public void OnTheFlats_RaymondIsNeverIdle_FromHisArrivalToHisLeaving()
        {
            var seen = new HashSet<string>();
            foreach (int seed in Seeds)
            {
                RoutinePlan r = PlanFor(_raymond, 0, seed);
                int block = Enumerable.Range(0, r.BlockCount).Single(b => ReferenceEquals(r.DoingAt(b), _beside));
                bool wasThere = false;
                for (float h = 12f; h < 20f; h += Step / 4f)
                {
                    bool there = At(r, _beside, h, out _, out NpcChoreographyActivityDef.Sample s, out RoutinePose pose);
                    if (there)
                    {
                        Assert.That(s.State, Is.Not.Null.And.Not.Empty, $"seed {seed} {h:0.0000} h: stood idle on the flats");
                        seen.Add(s.State);
                    }
                    else if (wasThere)
                        Assert.That(pose.Walking, Is.True, $"seed {seed} {h:0.0000} h: off his work but not walking away");
                    wasThere = there;
                }
                // He walks down with his bucket and up home with it: the carry walk both ways.
                Assert.That(NpcChoreographyProps.CarriedOnLeg(r, block, out NpcChoreographyActivityDef down, out string p1), Is.True,
                            "he walks down to the flats carrying his bucket");
                Assert.That(p1, Is.EqualTo(RaymondBucket));
                Assert.That(down.CarryWalkState, Is.EqualTo("walk_buckets"));
                Assert.That(NpcChoreographyProps.CarriedOnLeg(r, (block + 1) % r.BlockCount, out _, out string p2), Is.True,
                            "he walks home carrying it");
                Assert.That(p2, Is.EqualTo(RaymondBucket));
                Assert.That(NpcChoreographyProps.CarriedOnLeg(r, (block + 2) % r.BlockCount, out _, out _), Is.False,
                            "and not on to the evening step");
            }
            Assert.That(seen, Is.SupersetOf(new[] { "place", "dig", "pickShell", "lift" }), string.Join(", ", seen));
        }

        [Test]
        public void HisBucket_ComesWithHim_FillsBesideHim_AndGoesHomeWithHim()
        {
            foreach (int seed in Seeds)
            {
                RoutinePlan r = PlanFor(_raymond, 0, seed);
                int block = Enumerable.Range(0, r.BlockCount).Single(b => ReferenceEquals(r.DoingAt(b), _beside));
                RoutinePose night = r.SampleAt(3f, _perHour);
                ChoreoPieceWhere w = NpcChoreographyProps.PropAt(r, RaymondBucket, 3f, _perHour, in night, out _, out _, out _);
                Assert.That(w == ChoreoPieceWhere.AtHome || w == ChoreoPieceWhere.InHands, Is.False,
                            $"seed {seed}: his bucket is put away at home at night, never drawn ({w})");
                RoutinePose morning = r.SampleAt(10f, _perHour);
                w = NpcChoreographyProps.PropAt(r, RaymondBucket, 10f, _perHour, in morning, out _, out _, out _);
                Assert.That(w == ChoreoPieceWhere.AtHome || w == ChoreoPieceWhere.InHands, Is.False,
                            $"seed {seed}: no bucket with him at the harbour gable in the morning ({w})");

                float arrive = r.ArrivalHour(block, _perHour), leave = r.DepartureHours[(block + 1) % r.BlockCount];
                float mid = (arrive + leave) * 0.5f, late = leave - 0.02f;
                RoutinePose pose = r.SampleAt(mid, _perHour);
                w = NpcChoreographyProps.PropAt(r, RaymondBucket, mid, _perHour, in pose, out int midFill, out Vector2 home, out _);
                Assert.That(w, Is.EqualTo(ChoreoPieceWhere.AtHome), $"seed {seed}: beside him at {mid:0.00} h");
                Assert.That(Vector2.Distance(home, StPetersRoutines.FlatsDigBeside), Is.InRange(0.3f, 1.0f),
                            $"seed {seed}: an arm's length from his spot");
                pose = r.SampleAt(late, _perHour);
                NpcChoreographyProps.PropAt(r, RaymondBucket, late, _perHour, in pose, out int lateFill, out _, out _);
                Assert.That(lateFill, Is.GreaterThan(midFill), $"seed {seed}: it fills as he digs");
                Assert.That(lateFill, Is.GreaterThan(0));

                float walkingHome = leave + 0.1f;
                pose = r.SampleAt(walkingHome, _perHour);
                Assert.That(pose.Walking, Is.True, $"seed {seed}: on his way home at {walkingHome:0.00} h");
                Assert.That(NpcChoreographyProps.PropAt(r, RaymondBucket, walkingHome, _perHour, in pose, out _, out _, out _),
                            Is.EqualTo(ChoreoPieceWhere.InHands), $"seed {seed}: carrying it home");
            }
        }

        [Test]
        public void HisSpot_IsOnTheSandAboveTheTide_AndTheStationIsTheOneTheSceneHolds()
        {
            Assert.That(_stations.TryFind(StPetersRoutines.StationFlatsDigBeside, out RoutineStationEntry beside), Is.True,
                        "the scene holds his digging spot (apply the flats-head step)");
            Assert.That(Vector2.Distance(beside.Position, StPetersRoutines.FlatsDigBeside), Is.LessThan(1e-3f));
            Assert.That(beside.LaneNodeName, Is.EqualTo(StPetersRoutines.LaneFlatsHead));
            var go = new GameObject("RaymondDigsTerrain");
            try
            {
                var terrain = go.AddComponent<TidalTerrain>();
                StPetersBuilder.ConfigureTidalTerrain(terrain);
                ChoreoStep set = _beside.Opening.Single(s => s.Action == ChoreoPieceAction.SetDown);
                foreach ((string what, Vector2 p) in new[] { ("his spot", beside.Position), ("his bucket", beside.Position + set.PlaceAt) })
                {
                    float e = terrain.ElevationAt(p);
                    TestContext.WriteLine($"{what} {p}: ground {e:0.00} m");
                    Assert.That(e, Is.GreaterThan(SpringHighWater), $"{what} is at {e:0.00} m: the tide would reach it");
                    Assert.That(e, Is.LessThan(SpringHighWater + 2f), $"{what} is at {e:0.00} m: up on the grass, not on the flats");
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void HeDigsTowardJunior_AndPutsEachClamInHisOwnBucket()
        {
            Assert.That(_stations.TryFind(StPetersRoutines.StationFlatsDig, out RoutineStationEntry dig), Is.True);
            Vector2 toJunior = dig.Position - StPetersRoutines.FlatsDigBeside;
            float bearing = NpcChoreographyActivityDef.Bearing(toJunior);
            ChoreoStep[] loop = _beside.Loop;
            ChoreoStep digging = loop.Single(s => s.State == "dig");
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(digging.FacingDegrees, bearing)), Is.LessThan(30f), "he digs toward his son");
            int lift = System.Array.FindIndex(loop, s => s.State == "pickShell");
            int fill = System.Array.FindIndex(loop, s => s.Action == ChoreoPieceAction.Fill);
            Assert.That(fill, Is.GreaterThan(lift), "he lifts a clam out, then puts it in");
            Assert.That(loop[fill].Piece, Is.EqualTo(RaymondBucket), "his own bucket, not Junior's");
            Vector2 bucketAt = _beside.Opening.Single(s => s.Action == ChoreoPieceAction.SetDown).PlaceAt;
            float toBucket = NpcChoreographyActivityDef.Bearing(bucketAt - loop[fill].At);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(loop[fill].FacingDegrees, toBucket)), Is.LessThan(50f), "facing the bucket");
            Assert.That(_beside.ArrivesCarrying(RaymondBucket), Is.True, "he brings it with him");
            Assert.That(_beside.LeavesCarrying(RaymondBucket), Is.True, "and takes it home");
            Assert.That(_beside.Loop.Sum(s => s.Seconds), Is.Not.EqualTo(_bucket.Loop.Sum(s => s.Seconds)).Within(0.25f),
                        "their turns of the shovel do not keep step");
        }

        [Test]
        public void EveryClipHeIsGiven_IsOneHisOwnSkinDraws_AtItsOwnLength()
        {
            var visual = AssetDatabase.LoadAssetAtPath<CharacterVisualDef>(RaymondVisualPath);
            Assert.That(visual, Is.Not.Null, RaymondVisualPath);
            CharacterSkinDef skin = visual.Skin;
            Assert.That(skin, Is.Not.Null, "his visual names a skin");
            TestContext.WriteLine($"Raymond's skin: {skin.Id}");
            var lengths = new TavernClipSchedule.SkinClipLengths(skin);
            foreach (ChoreoStep s in _beside.Opening.Concat(_beside.Loop).Concat(_beside.Closing))
            {
                if (string.IsNullOrEmpty(s.State)) continue;
                Assert.That(lengths.TryClip(s.State, out float seconds, out _), Is.True, $"his skin draws '{s.State}'");
                Assert.That(skin.DrawsAsMesh(s.State), Is.True, $"'{s.State}' is on his mesh rig");
                if (s.ClipSeconds > 0f) Assert.That(s.ClipSeconds, Is.EqualTo(seconds).Within(1e-2f), s.State);
            }
            Assert.That(skin.DrawsAsMesh(_beside.CarryWalkState), Is.True, "he walks to and from the flats carrying it");
            ChoreoProp prop = _beside.Props.Single(p => p.Id == RaymondBucket);
            Assert.That(prop.SpritesByFill.All(x => x != null), Is.True, "every bucket picture is existing art");
        }
    }
}
