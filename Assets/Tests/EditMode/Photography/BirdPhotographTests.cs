using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Every bird that flies at St Peters can be photographed, and has a page in the book once he has a
    /// good picture of it. So have the fox and the hare.</summary>
    public class BirdPhotographTests
    {
        private const string Fox = "wildlife.red_fox", Hare = "wildlife.snowshoe_hare", Seal = "wildlife.grey_seal";
        private const float Day = 1800f;

        private static CoastalBirdLibrary Coast() => Resources.Load<CoastalBirdLibrary>("CoastalBirdLibrary");

        private static string[] Birds() =>
            Coast().Species.Select(s => s.Id).Append(GullConfig.Default.SpeciesId).Distinct().ToArray();

        private static string[] NewPages() => Birds().Append(Fox).Append(Hare).ToArray();

        private static NotebookAnimalDef[] Pages() => NotebookPageSource.Game().Animals.ToArray();

        private static SaveData Album(string subject, params int[] scores)
        {
            SaveData save = SaveMigration.NewGame();
            save.Photos = scores.Select((score, i) => new PhotoRecordDto
            {
                PlayerKey = SavePlayerKeys.Local, Number = i + 1, GameTimeSeconds = 100d * (i + 1),
                RegionId = "region.st_peters", Score = score,
                Subjects = { new PhotoSubjectDto { SubjectId = subject, Count = 1, Score = score } },
            }).ToList();
            return save;
        }

        private static List<NotebookMet> Seen(SaveData save) =>
            NotebookFieldGuide.Sightings(save, SavePlayerKeys.Local, PhotoCameraDef.Load(), Day, Pages());

        [Test]
        public void TheCameraNamesEveryBirdOfTheIsland()
        {
            Assert.GreaterOrEqual(Birds().Length, 5);
            PhotoCameraDef camera = PhotoCameraDef.Load();
            Assert.IsNull(camera.ValidationError());
            foreach (string id in Birds())
            {
                Assert.IsTrue(camera.Knows(id), $"the camera says nothing was there when he photographs {id}");
                PhotoSubjectEntry bird = camera.Subject(id);
                Assert.IsNotEmpty(bird.PluralName, id);
                Assert.AreNotEqual(bird.DisplayName, bird.PluralName, id);
                Assert.AreNotEqual(camera.PoseWord(WildlifePose.Sliding), camera.PoseWord(id, WildlifePose.Sliding),
                                   $"{id}: a bird does not slide in, it flies");
            }
        }

        [Test]
        public void EachHasAPageUnderSeen_NamedAsTheCameraNamesIt()
        {
            PhotoCameraDef camera = PhotoCameraDef.Load();
            foreach (string id in NewPages())
            {
                NotebookAnimalDef page = Pages().SingleOrDefault(p => p.SubjectId == id);
                Assert.IsNotNull(page, $"{id} has no page");
                Assert.AreEqual(NotebookChapter.Seen, page.Chapter, id);
                Assert.AreEqual(camera.CountedName(id, 1).ToLowerInvariant(), page.Name.ToLowerInvariant(), id);
                Assert.Greater(page.GrownCm, 0f, id);
            }
            Assert.AreEqual(Pages().Length, Pages().Select(p => (p.Chapter, p.Order)).Distinct().Count(), "one place each");
        }

        [Test]
        public void ItsPageWaitsForAGoodPicture_AndThenCountsThemAll()
        {
            int good = PhotoCameraDef.Load().GoodScore;
            foreach (string id in NewPages())
            {
                Assert.IsEmpty(Seen(Album(id, good - 1, 0, good - 1)), $"{id}: a poor picture gives the page away");
                NotebookMet row = Seen(Album(id, 0, good, good - 1)).SingleOrDefault();
                Assert.IsNotNull(row, $"{id}: a good picture opens the page");
                Assert.AreEqual(3, row.Count, id);
            }
        }

        /// <summary>Every clip says what it is, and every moment it names is one the camera has a value for.</summary>
        [Test]
        public void EveryClipOfEveryBirdIsKnownToTheCamera()
        {
            PhotoCameraDef camera = PhotoCameraDef.Load();
            foreach (BirdSpeciesDef bird in Coast().Species)
                Check(bird.Id, bird.Photo, bird.Profile.clips.Select(c => c.state));
            string[] gull = typeof(SeagullStates).GetFields()
                .Where(f => f.IsLiteral && f.FieldType == typeof(string)).Select(f => (string)f.GetRawConstantValue()).ToArray();
            Assert.Greater(gull.Length, 10);
            Check(GullConfig.Default.SpeciesId, Resources.Load<BirdHauntLibrary>("BirdHauntLibrary").Photo, gull);

            void Check(string id, BirdPhotoState[] table, IEnumerable<string> clips)
            {
                CollectionAssert.AreEquivalent(clips.ToArray(), table.Select(t => t.State).ToArray(), id);
                string[] moments = camera.Subject(id).Moments.Select(m => m.Id).ToArray();
                CollectionAssert.AreEquivalent(moments, table.Select(t => t.Moment).Where(m => !string.IsNullOrEmpty(m)).Distinct().ToArray(),
                                               $"{id}: a moment nobody names or nobody values");
            }
        }

        /// <summary>Each can be taken well from outside the distance it leaves at.</summary>
        [Test]
        public void ABirdCanBeTakenWellBeforeItLeaves()
        {
            PhotoCameraDef camera = PhotoCameraDef.Load();
            foreach (BirdSpeciesDef bird in Coast().Species)
            {
                float stand = bird == Coast().Eagle ? 5f : (float)bird.Profile.react.flee_radius_m + 1f;
                Rect frame = PhotoScoring.FrameAt(camera, new Vector2(stand, 0f));
                float best = bird.Photo.Max(p => PhotoScoring.SightingQuality(camera, Vector2.zero, frame,
                    new WildlifeSighting(bird.Id, new Vector2(stand, 0f), p.Pose, 0, p.Moment)));
                Assert.GreaterOrEqual(PhotoScoring.ScoreOf(camera, best, 1), camera.GoodScore, bird.Id);
            }
        }

        [Test]
        public void ACrowIsASpeckWhereAHeronIsStillAPicture()
        {
            PhotoCameraDef camera = PhotoCameraDef.Load();
            Assert.Less(PhotoScoring.DistanceQuality(camera, "bird.american_crow", 16f),
                        PhotoScoring.DistanceQuality(camera, "bird.great_blue_heron", 16f));
            Assert.AreEqual(PhotoScoring.DistanceQuality(camera, 20f), PhotoScoring.DistanceQuality(camera, Seal, 20f), "the seal as before");
        }

        /// <summary>Odile's seals are read by kind: gulls on the same rocks are no seals and take no seal away.</summary>
        [Test]
        public void GullsOnTheSealsRocksChangeNothingForHerPicture()
        {
            PhotoCameraDef camera = PhotoCameraDef.Load();
            var rock = new Vector2(6f, 0f);
            var lying = new[]
            {
                new WildlifeSighting("bird.herring_gull", rock, WildlifePose.Resting, 0, "moment.gull_standing"),
                new WildlifeSighting("bird.herring_gull", rock + Vector2.up, WildlifePose.Resting, 1, "moment.gull_standing"),
                new WildlifeSighting(Seal, rock + Vector2.right, WildlifePose.Resting, 0),
                new WildlifeSighting(Seal, rock + Vector2.left, WildlifePose.Resting, 1),
            };
            var found = new PhotoSubjectResult[camera.MaxSubjectsPerPhoto];
            int n = PhotoScoring.Evaluate(camera, Vector2.zero, PhotoScoring.FrameAt(camera, rock), lying, lying.Length, found);
            Assert.AreEqual(2, n);
            Assert.AreEqual(Seal, found[0].SubjectId, "the seals are what the picture is of");
            Assert.AreEqual(2, found[0].Count);
        }

        [Test]
        public void AnOlderPageStillOpensOnAnyPicture()
        {
            Assert.AreEqual(1, Seen(Album(Seal, 1)).Count, "a page he already has must not go");
        }
    }
}
