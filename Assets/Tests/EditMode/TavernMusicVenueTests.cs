using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The tavern tells the audio when its evening music is on, through Core's <see cref="IMusicVenue"/>:
    /// on while it is open and its lamps are lit (the same hours the lamps and windows keep), off otherwise,
    /// and the listener is inside only in the barroom. The Audio module never names these classes.
    /// </summary>
    public class TavernMusicVenueTests
    {
        static TavernDef Def()
        {
            var def = AssetDatabase.LoadAssetAtPath<TavernDef>(StPetersTavern.DefPath);
            Assert.That(def, Is.Not.Null, "no TavernDef at " + StPetersTavern.DefPath);
            return def;
        }

        [TestCase(21f, true, true, "evening, open, lamps lit")]
        [TestCase(23.9f, true, true, "just before closing")]
        [TestCase(15f, false, false, "open in the afternoon, but the lamps are not lit: no music yet")]
        [TestCase(0.5f, true, false, "after midnight the door is shut")]
        [TestCase(9f, false, false, "morning, shut")]
        public void MusicIsWanted_WhileOpenAndLit(float hour, bool skyNight, bool wanted, string why)
        {
            var go = new GameObject("tavern test");
            try
            {
                var lamps = go.AddComponent<TavernLamps>();
                lamps.Configure(Def(), new GameObject[0]);
                lamps.ApplyHour(hour, skyNight);
                IMusicVenue venue = lamps;
                Assert.That(venue.MusicWanted, Is.EqualTo(wanted), why);
                Assert.That(venue.MusicWanted, Is.EqualTo(lamps.Lit), "the music keeps the lamps' hours");
                Assert.That(venue.VenueId, Is.EqualTo(Def().Id));
                Assert.That(venue.ListenerInside, Is.False, "no building, nobody inside");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheTavernPrefab_IsAVenueBesideItsInterior()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
            Assert.That(prefab, Is.Not.Null, StPetersTavern.PrefabPath);
            Assert.That(prefab.GetComponent<IMusicVenue>(), Is.Not.Null, "the tavern root is a music venue");
            Assert.That(prefab.GetComponent<BuildingInterior>(), Is.Not.Null,
                "the venue reads the listener's inside-ness from the building on the same object");
        }

        [Test]
        public void MusicVenues_FindsByIdAndForgets()
        {
            var a = new FakeVenue { VenueId = "tavern.test_a" };
            var b = new FakeVenue { VenueId = "tavern.test_b" };
            try
            {
                MusicVenues.Register(a);
                MusicVenues.Register(b);
                MusicVenues.Register(a);
                Assert.That(MusicVenues.Find("tavern.test_b"), Is.SameAs(b));
                Assert.That(MusicVenues.Find("tavern.nowhere"), Is.Null);
                Assert.That(MusicVenues.Find(""), Is.Null);
                MusicVenues.Unregister(b);
                Assert.That(MusicVenues.Find("tavern.test_b"), Is.Null);
            }
            finally
            {
                MusicVenues.Unregister(a);
                MusicVenues.Unregister(b);
            }
        }

        sealed class FakeVenue : IMusicVenue
        {
            public string VenueId { get; set; }
            public bool MusicWanted => true;
            public bool ListenerInside => false;
            public Vector2 Position => Vector2.zero;
        }
    }
}
