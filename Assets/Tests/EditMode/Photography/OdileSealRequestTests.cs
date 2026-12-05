using NUnit.Framework;
using UnityEditor;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Odile's seal picture, with the SHIPPED request and a save written and read back: a picture he took
    /// before she ever asked still answers her once she has, because she reads his album, not the moment.
    /// </summary>
    public class OdileSealRequestTests
    {
        const string RequestAsset = "Assets/_Project/Data/Resources/PhotoRequests/OdileGreySeals.asset";
        const string StPeters = "region.st_peters";
        const int AlbumCapacity = 120;

        PhotoRequestDef _req;

        [SetUp]
        public void SetUp()
        {
            _req = AssetDatabase.LoadAssetAtPath<PhotoRequestDef>(RequestAsset);
            Assert.That(_req, Is.Not.Null, RequestAsset);
            PhotoRequestDef shipped = _req;
            PhotoRequestTalk.RequestsSource = () => new[] { shipped };
        }

        [TearDown]
        public void TearDown() => PhotoRequestTalk.RequestsSource = null;

        sealed class MemorySave : ISaveService
        {
            public SaveData Data;
            public SaveData Current => Data;
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        /// <summary>A picture the shipped request will take: its subject, at its count, pose and score.</summary>
        static void AddQualifyingPicture(SaveData save, PhotoRequestDef req)
        {
            var subjects = new[]
            {
                new PhotoSubjectResult { SubjectId = req.SubjectId, Count = req.MinCount, Pose = req.WorstPose, Score = req.MinScore },
            };
            Assert.That(PhotoAlbumRows.Add(save, SavePlayerKeys.Local, 0d, StPeters, subjects, 1, AlbumCapacity), Is.Not.Null);
        }

        static SaveData WrittenAndRead(SaveData data) => SaveSerialization.FromJson(SaveSerialization.ToJson(data));

        [Test]
        public void APictureTakenBeforeSheAsked_AnswersHerOnceSheHas_FromTheSavedAlbum()
        {
            var flags = new InMemoryFlagStore();
            var save = new MemorySave { Data = SaveMigration.NewGame() };
            AddQualifyingPicture(save.Data, _req);
            save.Data = WrittenAndRead(save.Data);
            Assert.That(PhotoAlbumRows.Count(save.Data, SavePlayerKeys.Local), Is.EqualTo(1), "the picture survives the save");

            Assert.That(PhotoRequestTalk.StageOf(_req, save.Data, flags), Is.EqualTo(PhotoRequestStage.Ask),
                        "a picture in hand does not skip her asking");
            string[] first = PhotoRequestTalk.WithLines(_req.GiverNpcId, new string[0], save, flags, out System.Action heard);
            Assert.That(first, Is.EqualTo(_req.AskLines));
            heard();

            Assert.That(PhotoRequestTalk.StageOf(_req, save.Data, flags), Is.EqualTo(PhotoRequestStage.Thank),
                        "the old picture answers her: no second trip to the Whelps");
            string[] second = PhotoRequestTalk.WithLines(_req.GiverNpcId, new string[0], save, flags, out heard);
            Assert.That(second, Is.EqualTo(_req.ThanksLines));
            heard();
            Assert.That(flags.Get(_req.DoneFlag) && flags.Get(_req.PicturedFlag), Is.True);
            Assert.That(PhotoRequestTalk.StageOf(_req, save.Data, flags), Is.EqualTo(PhotoRequestStage.Done));
        }

        [Test]
        public void AnEmptyAlbum_KeepsHerWaiting_AfterSheAsks()
        {
            var flags = new InMemoryFlagStore();
            var save = new MemorySave { Data = WrittenAndRead(SaveMigration.NewGame()) };
            PhotoRequestTalk.WithLines(_req.GiverNpcId, new string[0], save, flags, out System.Action heard);
            heard();
            Assert.That(PhotoRequestTalk.StageOf(_req, save.Data, flags), Is.EqualTo(PhotoRequestStage.Waiting));
        }
    }
}
