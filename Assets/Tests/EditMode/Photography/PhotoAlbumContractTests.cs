using System;
using System.Collections.Generic;
using System.Text;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Saved-data contracts and limits; never opens or writes a save file.</summary>
    public class PhotoAlbumContractTests
    {
        const string Seal = "wildlife.grey_seal";
        const string Gull = "wildlife.herring_gull";
        const string Local = SavePlayerKeys.Local;
        const string Guest = "player.guest.1";
        const string Region = "region.st_peters";

        static PhotoSubjectResult Subject(string id = Seal, int count = 2,
            WildlifePose pose = WildlifePose.Alert, int score = 30) => new PhotoSubjectResult
            { SubjectId = id, Count = count, Pose = pose, Score = score, Quality = 0.25f };

        static PhotoRecordDto Add(SaveData save, string key = Local, int capacity = 60,
            string thumbnail = null, params PhotoSubjectResult[] subjects) =>
            PhotoAlbumRows.Add(save, key, 4321.5d, Region,
                subjects.Length == 0 ? new[] { Subject() } : subjects,
                subjects.Length == 0 ? 1 : subjects.Length, capacity, thumbnail);

        static string Thumbnail(int width, int height, int salt = 0)
        {
            var pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32((byte)(i + salt), (byte)(i * 7 + salt), (byte)(i * 13), 255);
            return PhotoThumbnail.Encode(pixels, width, height);
        }

        static SaveData Reload(SaveData save) => SaveSerialization.FromJson(SaveSerialization.ToJson(save));

        [TestCase(27, 0)]
        [TestCase(28, 1)]
        public void MigrationInitialisesLegacyAlbumsButPreservesCurrentRows(int version, int expectedPhotos)
        {
            SaveData save = SaveMigration.NewGame();
            save.WorldSeed = 77;
            save.GameTimeSeconds = 4321.5d;
            save.Money = 250;
            PhotoRecordDto row = Add(save, thumbnail: Thumbnail(2, 1));
            save.SchemaVersion = version;
            SaveData migrated = SaveMigration.Migrate(save);
            Assert.That(migrated, Is.SameAs(save));
            Assert.That(migrated.SchemaVersion, Is.EqualTo(28));
            Assert.That(migrated.Photos.Count, Is.EqualTo(expectedPhotos));
            Assert.That(migrated.WorldSeed, Is.EqualTo(77));
            Assert.That(migrated.GameTimeSeconds, Is.EqualTo(4321.5d));
            Assert.That(migrated.Money, Is.EqualTo(250));
            if (version == 28) Assert.That(migrated.Photos[0], Is.SameAs(row));
            Assert.That(PhotoAlbumRows.HasQualifying(migrated, Local, Seal, 2, WildlifePose.Alert, 30),
                Is.EqualTo(version == 28));
            SaveMigration.Migrate(migrated);
            Assert.That(migrated.Photos.Count, Is.EqualTo(expectedPhotos));
        }

        [TestCase(27)]
        [TestCase(28)]
        public void FullAlbumsSurviveMigrationAndRepeatedReloadWithoutChangingAnyPhoto(int startingVersion)
        {
            SaveData save = startingVersion == 27
                ? SaveSerialization.FromJson("{\"SchemaVersion\":27,\"WorldSeed\":77,\"Money\":250}")
                : SaveMigration.NewGame();
            Assert.That(save.SchemaVersion, Is.EqualTo(28));
            Assert.That(save.Photos, Is.Empty);
            int seed = save.WorldSeed, money = save.Money;
            PhotoCameraDef camera = PhotoCameraDef.Load();
            Assert.That(camera, Is.Not.Null);
            int capacity = camera.AlbumCapacity;
            var originals = new List<string>();
            for (int i = 0; i < capacity; i++)
            {
                string thumb = Thumbnail(camera.ThumbnailWidthPx, camera.ThumbnailHeightPx, i);
                foreach (string key in new[] { Local, Guest })
                {
                    PhotoRecordDto row = Add(save, key, capacity, thumb,
                        Subject(Seal, i + 1, WildlifePose.Alert, 31 + i),
                        Subject(Gull, 1, WildlifePose.Swimming, 12));
                    Assert.That(row, Is.Not.Null);
                    Assert.That(row.Number, Is.EqualTo(originals.Count + 1));
                    originals.Add(JsonUtility.ToJson(row));
                }
            }

            string written = SaveSerialization.ToJson(save);
            SaveData loaded = SaveSerialization.FromJson(written);
            Assert.That(loaded, Is.Not.SameAs(save));
            Assert.That(loaded.Photos.Count, Is.EqualTo(2 * capacity));
            for (int i = 0; i < originals.Count; i++)
                Assert.That(JsonUtility.ToJson(loaded.Photos[i]), Is.EqualTo(originals[i]), "photo " + (i + 1));
            Assert.That(loaded.WorldSeed, Is.EqualTo(seed));
            Assert.That(loaded.Money, Is.EqualTo(money));
            Assert.That(SaveSerialization.ToJson(SaveMigration.Migrate(loaded)), Is.EqualTo(written));
            Assert.That(SaveSerialization.ToJson(Reload(loaded)), Is.EqualTo(written));
            Assert.That(Add(loaded, Local, capacity), Is.Null);
            Assert.That(Add(loaded, Guest, capacity), Is.Null);
            Assert.That(SaveSerialization.ToJson(loaded), Is.EqualTo(written), "full means reject, never evict");
            Assert.That(PhotoAlbumRows.NextNumber(loaded), Is.EqualTo(2 * capacity + 1));
        }

        [TestCase(1, 3266, 4356)]
        [TestCase(60, 195960, 261360)]
        public void ShippedThumbnailPayloadHasAnExactRawAndUtf8SaveCost(int count, int rawBytes, int jsonBytes)
        {
            PhotoCameraDef camera = PhotoCameraDef.Load();
            Assert.That(camera, Is.Not.Null);
            Assert.That(camera.AlbumCapacity, Is.EqualTo(60));
            string thumb = Thumbnail(camera.ThumbnailWidthPx, camera.ThumbnailHeightPx);
            Assert.That(PhotoThumbnail.TryReadSize(thumb, out int width, out int height), Is.True);
            Assert.That(new[] { width, height }, Is.EqualTo(new[] { 48, 34 }));
            Assert.That(Convert.FromBase64String(thumb).Length * count, Is.EqualTo(rawBytes));
            SaveData save = SaveMigration.NewGame();
            for (int i = 0; i < count; i++) Assert.That(Add(save, thumbnail: thumb), Is.Not.Null);
            string pictured = SaveSerialization.ToJson(save);
            foreach (PhotoRecordDto row in save.Photos) row.Thumbnail = "";
            int growth = Encoding.UTF8.GetByteCount(pictured) - Encoding.UTF8.GetByteCount(SaveSerialization.ToJson(save));
            Assert.That(growth, Is.EqualTo(jsonBytes), "thumbnail payload only; metadata is additional");
            Assert.That(PhotoThumbnail.EncodedLength(width, height) * count, Is.EqualTo(jsonBytes));
        }

        [Test]
        public void AnAlbumLoadedAboveTodaysCapIsPreservedAndRejectsFurtherAdds()
        {
            SaveData save = SaveMigration.NewGame();
            int capacity = PhotoCameraDef.Load().AlbumCapacity;
            for (int i = 0; i <= capacity; i++) Assert.That(Add(save, capacity: capacity + 1), Is.Not.Null);
            string written = SaveSerialization.ToJson(save);
            SaveData loaded = SaveSerialization.FromJson(written);
            Assert.That(PhotoAlbumRows.Count(loaded, Local), Is.EqualTo(capacity + 1));
            Assert.That(Add(loaded, capacity: capacity), Is.Null);
            Assert.That(SaveSerialization.ToJson(loaded), Is.EqualTo(written));
        }

        [Test]
        public void TheFormatAcceptsALargerHistoricalThumbnailThanTheCurrentCameraProduces()
        {
            string thumb = Thumbnail(255, 255);
            Assert.That(Convert.FromBase64String(thumb).Length, Is.EqualTo(130052));
            Assert.That(thumb.Length, Is.EqualTo(173404));
            SaveData save = SaveMigration.NewGame();
            Assert.That(Add(save, thumbnail: thumb).Thumbnail, Is.EqualTo(thumb));
            Assert.That(Reload(save).Photos[0].Thumbnail, Is.EqualTo(thumb));
        }

        [Test]
        public void AcceptedBase64WhitespaceIsPreservedRatherThanChargedAsCanonicalImageBytes()
        {
            string canonical = Thumbnail(1, 1);
            string padded = canonical + new string(' ', 4096);
            Assert.That(PhotoThumbnail.IsValid(padded), Is.True);
            SaveData save = SaveMigration.NewGame();
            PhotoRecordDto row = Add(save);
            Assert.That(PhotoAlbumRows.SetThumbnail(save, row.Number, padded), Is.True);
            Assert.That(Reload(save).Photos[0].Thumbnail, Is.EqualTo(padded));
            Assert.That(padded.Length - PhotoThumbnail.EncodedLength(1, 1), Is.EqualTo(4096));
        }

        [TestCase(2, WildlifePose.Alert, 30, true)]
        [TestCase(1, WildlifePose.Alert, 30, false)]
        [TestCase(2, WildlifePose.Sliding, 30, false)]
        [TestCase(2, WildlifePose.Alert, 29, false)]
        public void SavedSubjectThresholdsAreInclusiveAndUseThatSubjectsScore(int count, WildlifePose pose,
            int score, bool qualifies)
        {
            SaveData save = SaveMigration.NewGame();
            Add(save, subjects: new[] { Subject(Gull, 5, WildlifePose.Resting, 100), Subject(Seal, count, pose, score) });
            SaveData loaded = Reload(save);
            Assert.That(loaded.Photos[0].Score, Is.EqualTo(100), "another species cannot supply the seal's score");
            Assert.That(PhotoAlbumRows.HasQualifying(loaded, Local, Seal, 2, WildlifePose.Alert, 30), Is.EqualTo(qualifies));
            Assert.That(PhotoAlbumRows.HasQualifying(loaded, Guest, Seal, 2, WildlifePose.Alert, 30), Is.False);
            Assert.That(PhotoAlbumRows.HasQualifying(loaded, Local, "Wildlife.grey_seal", 2, WildlifePose.Alert, 30), Is.False);
        }

        [Test]
        public void QualificationCannotCombineCountsOrGoodAttributesFromDifferentPictures()
        {
            SaveData save = SaveMigration.NewGame();
            Add(save, subjects: new[] { Subject(count: 1, score: 90) });
            Add(save, subjects: new[] { Subject(count: 1, score: 90) });
            Add(save, subjects: new[] { Subject(count: 3, pose: WildlifePose.Swimming, score: 90) });
            Add(save, subjects: new[] { Subject(count: 3, pose: WildlifePose.Resting, score: 29) });
            Assert.That(PhotoAlbumRows.HasQualifying(Reload(save), Local, Seal, 2, WildlifePose.Alert, 30), Is.False);
        }

        [TestCase(null)]
        [TestCase("broken!")]
        public void QualificationNeedsNoImageRegionTimeOrCurrentWildlifeCatalogue(string thumbnail)
        {
            const string historical = "wildlife.historical_subject";
            SaveData save = SaveMigration.NewGame();
            PhotoRecordDto row = Add(save, key: "", thumbnail: thumbnail, subjects: new[] { Subject(historical) });
            row.RegionId = "";
            row.GameTimeSeconds = 0;
            SaveData loaded = Reload(save);
            Assert.That(loaded.Photos[0].Thumbnail, Is.Empty);
            Assert.That(loaded.Photos[0].Subjects[0].SubjectId, Is.EqualTo(historical));
            Assert.That(PhotoAlbumRows.HasQualifying(loaded, Local, historical, 2, WildlifePose.Alert, 30), Is.True);
        }
    }
}
