using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests
{
    public class ChatterContentValidationTests
    {
        [Test]
        public void TopicsHaveUniqueIdsRealSpeakersAndShortLines()
        {
            var ids = new HashSet<string>();
            var speakers = new HashSet<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:NpcDef"))
                speakers.Add(AssetDatabase.LoadAssetAtPath<NpcDef>(AssetDatabase.GUIDToAssetPath(guid)).Id);

            var all = Resources.LoadAll<ChatterDef>("Chatter");
            Assert.That(all.Length, Is.GreaterThanOrEqualTo(30));
            Assert.AreEqual(AssetDatabase.FindAssets("t:ChatterDef").Length, all.Length);
            foreach (var topic in all)
            {
                string id = topic.Id;
                StringAssert.IsMatch(@"^chatter\.[a-z][a-z0-9]*(_[a-z0-9]+)*$", id);
                Assert.IsTrue(ids.Add(id), id);
                Assert.IsTrue(topic.Opening.Valid() && topic.Answer.Valid(), id);
                Assert.IsTrue(string.IsNullOrEmpty(topic.Speaker) || speakers.Contains(topic.Speaker), id);
                Assert.IsTrue(topic.FromHour >= 0 && topic.FromHour < topic.UntilHour && topic.UntilHour <= 24, id);
                Assert.IsTrue(Enum.IsDefined(typeof(ChatterPlace), topic.Place), id);
                Assert.IsTrue(Enum.IsDefined(typeof(ChatterActivity), topic.Activity), id);
                Assert.IsTrue(Enum.IsDefined(typeof(ChatterWeather), topic.Weather), id);
                Assert.IsTrue(Enum.IsDefined(typeof(Season), topic.Season), id);
            }
        }

        [Test]
        public void StripCoversEveryPicture()
        {
            var art = Resources.Load<ChatterArt>("ChatterArt");
            Assert.IsNotNull(art.Panel);
            Assert.IsNotNull(art.Tail);
            Assert.AreEqual(Enum.GetValues(typeof(ChatterIcon)).Length - 1, art.Strip.Length);
            foreach (var cell in art.Strip)
            {
                Assert.AreEqual(ChatterArt.Width * ChatterArt.Height, cell.Length);
                StringAssert.IsMatch("^[.KGSR]+$", cell);
                StringAssert.Contains("K", cell);
            }
        }
    }
}
