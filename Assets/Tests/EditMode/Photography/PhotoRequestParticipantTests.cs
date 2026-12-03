using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public sealed class PhotoRequestParticipantTests
    {
        private const string Local = SavePlayerKeys.Local;
        private const string Guest = "player.guest.1";
        private PhotoRequestDef _request;
        private SaveData _save;
        private InMemoryFlagStore _localFlags;
        private InMemoryFlagStore _guestFlags;

        [SetUp]
        public void SetUp()
        {
            _request = ScriptableObject.CreateInstance<PhotoRequestDef>();
            _request.SubjectId = "wildlife.test";
            _request.MinCount = 2;
            _request.MinScore = 60;
            _request.WorstPose = WildlifePose.Alert;
            _request.AskedFlag = "photo.test.asked";
            _request.PicturedFlag = "photo.test.pictured";
            _request.DoneFlag = "photo.test.done";
            PhotoRequestTalk.RequestsSource = () => new[] { _request };
            _save = new SaveData();
            _localFlags = new InMemoryFlagStore();
            _guestFlags = new InMemoryFlagStore();
            _localFlags.Set(_request.AskedFlag, true);
            _guestFlags.Set(_request.AskedFlag, true);
        }

        [TearDown]
        public void TearDown()
        {
            PhotoRequestTalk.RequestsSource = null;
            UnityEngine.Object.DestroyImmediate(_request);
        }

        private PhotoTaken Add(string key, int count = 2, int score = 60, WildlifePose pose = WildlifePose.Alert)
        {
            var photo = new PhotoRecordDto { Number = _save.Photos.Count + 1, PlayerKey = key };
            photo.Subjects.Add(new PhotoSubjectDto
            {
                SubjectId = _request.SubjectId, Count = count, Score = score, Pose = (int)pose,
            });
            _save.Photos.Add(photo);
            return new PhotoTaken(key, photo.Number);
        }

        [Test]
        public void AGuestNotificationCannotCompleteTheLocalsQualifyingAlbum()
        {
            Add(Local);
            PhotoTaken guest = Add(Guest, 1);
            Assert.That(PhotoRequestTalk.MarkPictured(guest, _save, _localFlags, Local), Is.Zero);
            Assert.That(_localFlags.Get(_request.PicturedFlag), Is.False);
            Assert.That(PhotoRequestTalk.MarkPictured(guest, _save, _guestFlags, Guest), Is.Zero);
            Assert.That(_guestFlags.Get(_request.PicturedFlag), Is.False);
        }

        [Test]
        public void EachParticipantCompletesOnlyItsSuppliedContext()
        {
            PhotoTaken guest = Add(Guest);
            Assert.That(PhotoRequestTalk.StageOf(_request, _save, _localFlags), Is.EqualTo(PhotoRequestStage.Waiting));
            Assert.That(PhotoRequestTalk.StageOf(_request, _save, _guestFlags, Guest), Is.EqualTo(PhotoRequestStage.Thank));
            Assert.That(PhotoRequestTalk.MarkPictured(guest, _save, _guestFlags, Guest), Is.EqualTo(1));
            Assert.That(PhotoRequestTalk.MarkPictured(guest, _save, _guestFlags, Guest), Is.Zero);
            Assert.That(_guestFlags.Get(_request.PicturedFlag), Is.True);
            Assert.That(_localFlags.Get(_request.PicturedFlag), Is.False);
            PhotoTaken local = Add(Local);
            Assert.That(PhotoRequestTalk.MarkPictured(local, _save, _localFlags, Local), Is.EqualTo(1));
            Assert.That(_localFlags.Get(_request.PicturedFlag), Is.True);
            Assert.That(_localFlags.Get(_request.DoneFlag), Is.False);
            Assert.That(_guestFlags.Get(_request.DoneFlag), Is.False);
            Assert.That(_save.Photos.Count, Is.EqualTo(2));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void MissingIdentityNeverBorrowsTheLocalAlbum(string key)
        {
            PhotoTaken local = Add(Local);
            Assert.That(PhotoRequestTalk.AlbumHasOne(_request, _save, key), Is.False);
            Assert.That(PhotoRequestTalk.StageOf(_request, _save, _localFlags, key), Is.EqualTo(PhotoRequestStage.None));
            Assert.That(PhotoRequestTalk.MarkPictured(_save, _localFlags, key), Is.Zero);
            Assert.That(PhotoRequestTalk.MarkPictured(new PhotoTaken(key, local.Number), _save, _localFlags, Local), Is.Zero);
            Assert.That(_localFlags.Get(_request.PicturedFlag), Is.False);
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(999)]
        public void ANotificationNeedsAnExistingKeptRow(int number)
        {
            Add(Local);
            Assert.That(PhotoRequestTalk.MarkPictured(new PhotoTaken(Local, number), _save, _localFlags, Local), Is.Zero);
            Assert.That(_localFlags.Get(_request.PicturedFlag), Is.False);
        }

        [Test]
        public void ARowNumberFromSomeoneElseCannotBePresentedAsYourOwn()
        {
            Add(Local);
            PhotoTaken guest = Add(Guest);
            Assert.That(PhotoRequestTalk.MarkPictured(new PhotoTaken(Local, guest.Number), _save, _localFlags, Local), Is.Zero);
            Assert.That(_localFlags.Get(_request.PicturedFlag), Is.False);
        }

        [TestCase(1, 60, WildlifePose.Alert)]
        [TestCase(2, 59, WildlifePose.Alert)]
        [TestCase(2, 60, WildlifePose.Sliding)]
        public void AddressingPreservesEveryQualificationThreshold(int count, int score, WildlifePose pose)
        {
            PhotoTaken taken = Add(Guest, count, score, pose);
            Assert.That(PhotoRequestTalk.MarkPictured(taken, _save, _guestFlags, Guest), Is.Zero);
            Assert.That(_guestFlags.Get(_request.PicturedFlag), Is.False);
        }

        [Test]
        public void AskingAndRetryRulesMatchTheSoloCompatibilityPath()
        {
            PhotoTaken local = Add(Local);
            _localFlags.Set(_request.AskedFlag, false);
            Assert.That(PhotoRequestTalk.MarkPictured(local, _save, _localFlags, Local), Is.Zero);
            _localFlags.Set(_request.AskedFlag, true);
            Assert.That(PhotoRequestTalk.MarkPictured(_save, _localFlags), Is.EqualTo(1));
            Assert.That(PhotoRequestTalk.MarkPictured(local, _save, _localFlags, Local), Is.Zero);
            Assert.That(PhotoRequestTalk.StageOf(_request, _save, _localFlags),
                Is.EqualTo(PhotoRequestTalk.StageOf(_request, _save, _localFlags, Local)));
        }

        [Test]
        public void AValidLaterMessageCanRecoverAnEarlierMissedMessageForTheSameParticipant()
        {
            Add(Guest);
            PhotoTaken later = Add(Guest, 1);
            Assert.That(PhotoRequestTalk.MarkPictured(later, _save, _guestFlags, Guest), Is.EqualTo(1));
            Assert.That(_guestFlags.Get(_request.PicturedFlag), Is.True);
            Assert.That(_localFlags.Get(_request.PicturedFlag), Is.False);
        }

        [Test]
        public void AnUnknownOrDifferentlyCasedParticipantNeverReadsTheLocalAlbum()
        {
            Add(Local);
            Assert.That(PhotoRequestTalk.MarkPictured(_save, _localFlags, "player.unknown"), Is.Zero);
            Assert.That(PhotoRequestTalk.MarkPictured(_save, _localFlags, Local.ToUpperInvariant()), Is.Zero);
            Assert.That(_localFlags.Get(_request.PicturedFlag), Is.False);
        }
    }
}
