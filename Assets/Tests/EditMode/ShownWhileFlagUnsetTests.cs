using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Ned's letter shows in the mailbox until it is read: the picture is drawn while <c>read_logbook</c> is unset,
    /// gone as soon as the read sets it, and gone from the first frame when a save that already holds it is loaded.
    /// Nothing is added to the save.
    /// </summary>
    public class ShownWhileFlagUnsetTests
    {
        sealed class FlagSave : ISaveService
        {
            public SaveData Current { get; set; } = SaveMigration.NewGame();
            public bool GetFlag(string key)
            {
                if (Current?.OnboardingFlags == null) return false;
                foreach (SaveFlag f in Current.OnboardingFlags) if (f.Key == key) return f.Value;
                return false;
            }
            public void SetFlag(string key, bool value)
            {
                Current.OnboardingFlags ??= new List<SaveFlag>();
                Current.OnboardingFlags.RemoveAll(f => f.Key == key);
                Current.OnboardingFlags.Add(new SaveFlag(key, value));
            }
            public void Save() { }
        }

        ISaveService _previous;
        GameObject _go;

        [SetUp]
        public void SetUp() { _previous = GameServices.Save; }

        [TearDown]
        public void TearDown()
        {
            GameServices.Save = _previous;
            if (_go != null) Object.DestroyImmediate(_go);
        }

        ShownWhileFlagUnset Make(out SpriteRenderer sr)
        {
            _go = new GameObject("Letter");
            sr = _go.AddComponent<SpriteRenderer>();
            var show = _go.AddComponent<ShownWhileFlagUnset>();
            show.Configure(OnboardingFlags.ReadLogbookKey, sr);
            return show;
        }

        [Test]
        public void TheLetter_ShowsUntilItIsRead_ThenIsGone()
        {
            var save = new FlagSave();
            GameServices.Save = save;
            var show = Make(out SpriteRenderer sr);
            Assert.IsTrue(sr.enabled, "an unread letter is in the box");
            save.SetFlag(OnboardingFlags.ReadLogbookKey, true);
            show.Refresh();
            Assert.IsFalse(sr.enabled, "the read letter is still drawn in the box");
        }

        [Test]
        public void ASaveThatHasReadIt_LoadsWithTheBoxEmpty()
        {
            var save = new FlagSave();
            save.SetFlag(OnboardingFlags.ReadLogbookKey, true);
            int flags = save.Current.OnboardingFlags.Count;
            GameServices.Save = save;
            Make(out SpriteRenderer sr);
            Assert.IsFalse(sr.enabled, "a save that already read the letter shows it again");
            Assert.AreEqual(flags, save.Current.OnboardingFlags.Count, "showing the letter wrote to the save");
        }

        [Test]
        public void WithNoSaveService_TheLetterShows()
        {
            GameServices.Save = null;
            Make(out SpriteRenderer sr);
            Assert.IsTrue(sr.enabled);
        }
    }
}
