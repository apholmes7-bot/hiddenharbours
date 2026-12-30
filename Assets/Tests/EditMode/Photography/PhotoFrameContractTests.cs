using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Pure camera/wildlife seams, not a rendered scene or a screenshot replay guarantee.</summary>
    public class PhotoFrameContractTests
    {
        const string Seal = "wildlife.grey_seal";
        const string Gull = "wildlife.herring_gull";
        PhotoCameraDef _camera;
        WildlifeSpeciesDef _species;

        [SetUp]
        public void SetUp()
        {
            _camera = ScriptableObject.CreateInstance<PhotoCameraDef>();
            _camera.Subjects = new List<PhotoSubjectEntry>
            {
                new PhotoSubjectEntry { SubjectId = Seal }, new PhotoSubjectEntry { SubjectId = Gull },
            };
            _species = ScriptableObject.CreateInstance<WildlifeSpeciesDef>();
            WildlifePresences.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            WildlifePresences.Reset();
            Object.DestroyImmediate(_camera);
            Object.DestroyImmediate(_species);
        }

        PhotoCameraModel Raised(Vector2 facing)
        {
            var model = new PhotoCameraModel(_camera);
            model.NoteFacing(facing);
            model.Raise();
            return model;
        }

        static WildlifeSighting S(string id, Vector2 at, WildlifePose pose = WildlifePose.Resting, int key = 0)
            => new WildlifeSighting(id, at, pose, key);

        [Test]
        public void RectangleIncludesMinimumEdgesAndExcludesMaximumEdges()
        {
            Rect frame = PhotoScoring.FrameAt(_camera, Vector2.zero);
            var sightings = new[]
            {
                S(Seal, new Vector2(frame.xMin, 0), key: 1),
                S(Seal, new Vector2(0, frame.yMin), key: 2),
                S(Seal, new Vector2(frame.xMax, 0), key: 3),
                S(Seal, new Vector2(0, frame.yMax), key: 4),
                S(Seal, Vector2.zero, WildlifePose.Diving, 5),
            };
            var inside = new WildlifeSighting[5];
            Assert.That(WildlifePresences.CopyInFrame(sightings, 5, frame, inside), Is.EqualTo(2));
            Assert.That(new[] { inside[0].Key, inside[1].Key }, Is.EqualTo(new[] { 1, 2 }));
            var results = new PhotoSubjectResult[4];
            Assert.That(PhotoScoring.Evaluate(_camera, Vector2.zero, frame, sightings, 5, results), Is.EqualTo(1));
            Assert.That(results[0].Count, Is.EqualTo(2));
        }

        [Test]
        public void SavedPoseDescribesTheBestPlacedAnimalRatherThanEveryCountedAnimal()
        {
            var model = Raised(Vector2.right);
            Vector2 at = model.FrameFor(Vector2.zero).center;
            var sightings = new[] { S(Seal, at), S(Seal, at, WildlifePose.Swimming, 1),
                S(Seal, at, WildlifePose.Sliding, 2) };
            var save = SaveMigration.NewGame();
            Assert.That(model.Shoot(save, SavePlayerKeys.Local, Vector2.zero, 500d, "region.st_peters",
                0f, sightings, 3), Is.EqualTo(PhotoShotOutcome.Kept));
            save = SaveSerialization.FromJson(SaveSerialization.ToJson(save));
            PhotoSubjectDto subject = save.Photos[0].Subjects[0];
            Assert.That(subject.Count, Is.EqualTo(3));
            Assert.That(subject.Pose, Is.EqualTo((int)WildlifePose.Resting));
            Assert.That(subject.Score, Is.EqualTo(100));
            Assert.That(PhotoAlbumRows.HasQualifying(save, SavePlayerKeys.Local, Seal, 3,
                WildlifePose.Resting, 100), Is.True, "this does not prove three resting seals");
        }

        [Test]
        public void AFullAlbumShutterAfterReloadDoesNotEvictOrRenumberPictures()
        {
            _camera.AlbumCapacity = 2; // small test fixture, never an asset edit
            var model = Raised(Vector2.right);
            var sightings = new[] { S(Seal, model.FrameFor(Vector2.zero).center) };
            SaveData save = SaveMigration.NewGame();
            for (int i = 0; i < 2; i++)
                Assert.That(model.Shoot(save, SavePlayerKeys.Local, Vector2.zero, i, "region.st_peters",
                    i * 10f, sightings, 1), Is.EqualTo(PhotoShotOutcome.Kept));
            save = SaveSerialization.FromJson(SaveSerialization.ToJson(save));
            string before = SaveSerialization.ToJson(save);
            model = Raised(Vector2.right);
            Assert.That(model.Shoot(save, SavePlayerKeys.Local, Vector2.zero, 100, "region.st_peters",
                0f, sightings, 1), Is.EqualTo(PhotoShotOutcome.AlbumFull));
            Assert.That(model.LastKept, Is.Null);
            Assert.That(SaveSerialization.ToJson(save), Is.EqualTo(before));
            Assert.That(model.Shoot(save, "player.guest.1", Vector2.zero, 100, "region.st_peters",
                10f, sightings, 1), Is.EqualTo(PhotoShotOutcome.Kept));
            Assert.That(model.LastKept.Number, Is.EqualTo(3));
        }

        sealed class TestTide : ISealTideSource
        {
            public const double Period = 1200d;
            public float LevelAt(double seconds) => (float)Math.Cos(seconds * 2 * Math.PI / Period);
            public long CycleAt(double seconds) => (long)Math.Floor(seconds / Period);
        }

        // Synthetic fixed spots and tide: exercise production schedule -> Begin -> sightings -> camera,
        // without claiming the live host's rendered positions or approach history are stateless.
        WildlifeSighting[] ScheduledSightings(int seed, double seconds)
        {
            SealTuning tuning = _species.ToTuning();
            float[] heights = { 0.5f, 0.7f, 0.9f, 1.1f };
            uint[] spots = { SealHash.Id("a"), SealHash.Id("b"), SealHash.Id("c"), SealHash.Id("d") };
            var places = new SealPlace[4];
            uint haulout = SealHash.Id("photo_test");
            SealTideReading tide = SealSchedule.ReadTide(new TestTide(), seconds, TestTide.Period);
            SealSchedule.Evaluate(tuning, seed, haulout, heights, spots, 4, tide,
                SealSchedule.HourOf(seconds, 2400), 0, places);
            var sightings = new WildlifeSighting[4];
            for (int i = 0; i < 4; i++)
            {
                SealState state = SealMind.Begin(tuning, places[i], seed, haulout, spots[i]);
                sightings[i] = S(Seal, new Vector2(8 + i, i % 2), SealMind.PoseOf(state.Phase), i);
            }
            return sightings;
        }

        [Test]
        public void ScheduleSnapshotsReplayForOneThousandSeedsLongTimesPositionsAndFacings()
        {
            double[] times = { 0, 600, 3600.25, 1000000000.125 };
            Vector2[] facings = { Vector2.right, Vector2.left };
            Vector2[] positions = { Vector2.zero, new Vector2(18, 0) };
            var outcomes = new HashSet<PhotoShotOutcome>();
            int checkedShots = 0;
            for (int seed = 0; seed < 1000; seed++)
            foreach (double time in times)
            foreach (Vector2 position in positions)
            foreach (Vector2 facing in facings)
            {
                WildlifeSighting[] first = ScheduledSightings(seed, time);
                ScheduledSightings(~seed, time + 901); // an unrelated evaluation must have no influence
                WildlifeSighting[] again = ScheduledSightings(seed, time);
                CollectionAssert.AreEqual(first, again);
                Array.Reverse(again); // the complete, unsaturated frame is order-independent
                PhotoCameraModel a = Raised(facing), b = Raised(facing);
                var sa = new SaveData { WorldSeed = seed };
                var sb = new SaveData { WorldSeed = seed };
                PhotoShotOutcome oa = a.Shoot(sa, SavePlayerKeys.Local, position, time, "region.test", 0, first, 4);
                PhotoShotOutcome ob = b.Shoot(sb, SavePlayerKeys.Local, position, time, "region.test", 999, again, 4);
                Assert.That(ob, Is.EqualTo(oa), "seed " + seed + " time " + time);
                Assert.That(b.FrameFor(position), Is.EqualTo(a.FrameFor(position)));
                Assert.That(JsonUtility.ToJson(sb), Is.EqualTo(JsonUtility.ToJson(sa)));
                outcomes.Add(oa);
                checkedShots++;
            }
            Assert.That(checkedShots, Is.EqualTo(16000));
            CollectionAssert.AreEquivalent(new[] { PhotoShotOutcome.Kept, PhotoShotOutcome.NothingInFrame }, outcomes);
        }

        [Test]
        public void SameFinalPositionCanHaveDifferentPhotosAfterDifferentApproaches()
        {
            SealTuning tuning = _species.ToTuning();
            SealState calm = SealMind.Begin(tuning, SealPlace.Hauled, 77, 1, 2);
            SealState flushed = SealMind.Step(tuning, calm, SealPlace.Hauled,
                tuning.SlipDistanceMetres * 0.5f, 0.1f, 77, 1, 2);
            calm = SealMind.Step(tuning, calm, SealPlace.Hauled, SealMind.NoIntruder, 0.1f, 77, 1, 2);
            // Both histories finish with the camera at zero and the seal at the frame centre.
            float finalDistance = _camera.StartReachMetres;
            Assert.That(finalDistance, Is.GreaterThan(tuning.SlipDistanceMetres));
            calm = SealMind.Step(tuning, calm, SealPlace.Hauled, finalDistance, 0.1f, 77, 1, 2);
            flushed = SealMind.Step(tuning, flushed, SealPlace.Hauled, finalDistance, 0.1f, 77, 1, 2);
            Assert.That(calm.Phase, Is.EqualTo(SealPhase.Resting));
            Assert.That(flushed.Phase, Is.EqualTo(SealPhase.SlidingIn));
            var model = Raised(Vector2.right);
            Rect frame = model.FrameFor(Vector2.zero);
            var a = new PhotoSubjectResult[4];
            var b = new PhotoSubjectResult[4];
            Assert.That(PhotoScoring.Evaluate(_camera, Vector2.zero, frame,
                new[] { S(Seal, frame.center, SealMind.PoseOf(calm.Phase)) }, 1, a), Is.EqualTo(1));
            Assert.That(PhotoScoring.Evaluate(_camera, Vector2.zero, frame,
                new[] { S(Seal, frame.center, SealMind.PoseOf(flushed.Phase)) }, 1, b), Is.EqualTo(1));
            Assert.That(a[0].Score, Is.EqualTo(100));
            Assert.That(b[0].Score, Is.EqualTo(45));
        }

        [Test]
        public void SteeringHistoryIsAnAdditionalInputBeyondCurrentFacing()
        {
            PhotoCameraModel a = Raised(Vector2.right), b = Raised(Vector2.right);
            b.Steer(Vector2.up, 1);
            Assert.That(b.FrameFor(Vector2.zero).center - a.FrameFor(Vector2.zero).center,
                Is.EqualTo(Vector2.up * _camera.AimSpeedMetresPerSecond));
            var sightings = new[] { S(Seal, a.FrameFor(Vector2.zero).center) };
            var ra = new PhotoSubjectResult[4];
            var rb = new PhotoSubjectResult[4];
            Assert.That(PhotoScoring.Evaluate(_camera, Vector2.zero, a.FrameFor(Vector2.zero), sightings, 1, ra), Is.EqualTo(1));
            Assert.That(PhotoScoring.Evaluate(_camera, Vector2.zero, b.FrameFor(Vector2.zero), sightings, 1, rb), Is.EqualTo(0));
        }

        [Test]
        public void SaturatedSubjectBufferKeepsFirstEncounteredKindsRatherThanTheBestKinds()
        {
            _camera.MaxSubjectsPerPhoto = 1;
            Rect frame = PhotoScoring.FrameAt(_camera, Vector2.zero);
            var sightings = new[] { S(Seal, Vector2.zero, WildlifePose.Swimming), S(Gull, Vector2.zero) };
            var results = new PhotoSubjectResult[1];
            Assert.That(PhotoScoring.Evaluate(_camera, Vector2.zero, frame, sightings, 2, results), Is.EqualTo(1));
            Assert.That(results[0].SubjectId, Is.EqualTo(Seal));
            Assert.That(results[0].Score, Is.EqualTo(55));
            Array.Reverse(sightings);
            Assert.That(PhotoScoring.Evaluate(_camera, Vector2.zero, frame, sightings, 2, results), Is.EqualTo(1));
            Assert.That(results[0].SubjectId, Is.EqualTo(Gull));
            Assert.That(results[0].Score, Is.EqualTo(100));
        }

        sealed class Presence : IWildlifePresence
        {
            public WildlifeSighting Sighting;
            public int Count => 1;
            public int CopySightings(WildlifeSighting[] into)
            {
                if (into == null || into.Length == 0) return 0;
                into[0] = Sighting;
                return 1;
            }
        }

        [Test]
        public void SaturatedSightingBufferDependsOnProducerRegistrationOrder()
        {
            var a = new Presence { Sighting = S(Seal, Vector2.zero, key: 1) };
            var b = new Presence { Sighting = S(Seal, Vector2.zero, WildlifePose.Swimming, 2) };
            var scratch = new WildlifeSighting[1];
            var result = new WildlifeSighting[1];
            Rect frame = PhotoScoring.FrameAt(_camera, Vector2.zero);
            WildlifePresences.Register(a);
            WildlifePresences.Register(b);
            Assert.That(WildlifePresences.CopyInFrame(frame, scratch, result), Is.EqualTo(1));
            Assert.That(result[0].Key, Is.EqualTo(1));
            var scored = new PhotoSubjectResult[1];
            Assert.That(PhotoScoring.Evaluate(_camera, Vector2.zero, frame, result, 1, scored), Is.EqualTo(1));
            Assert.That(scored[0].Score, Is.EqualTo(100));
            WildlifePresences.Reset();
            WildlifePresences.Register(b);
            WildlifePresences.Register(a);
            Assert.That(WildlifePresences.CopyInFrame(frame, scratch, result), Is.EqualTo(1));
            Assert.That(result[0].Key, Is.EqualTo(2));
            Assert.That(PhotoScoring.Evaluate(_camera, Vector2.zero, frame, result, 1, scored), Is.EqualTo(1));
            Assert.That(scored[0].Score, Is.EqualTo(55));
        }
    }
}
