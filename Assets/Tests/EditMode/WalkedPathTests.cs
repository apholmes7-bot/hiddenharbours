using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class WalkedPathTests
    {
        [Test]
        public void RuntimeMapMatchesAllVisibleLines()
        {
            var map = Resources.Load<WalkedPathMap>("StPetersWalkedPaths");
            var lines = WalkedPathBake.ReadPlan();
            Assert.AreEqual(24, lines.Length);
            Assert.AreEqual(lines.Length, map.Paths.Length);
            Assert.AreEqual(.6f, map.Margin);
            for (int i = 0; i < lines.Length; i++)
            {
                Assert.AreEqual(lines[i].PathId, map.Paths[i].PathId);
                Assert.AreEqual(lines[i].Width, map.Paths[i].Width);
                CollectionAssert.AreEqual(lines[i].Points, map.Paths[i].Points);
            }
            Assert.AreEqual(7, map.Paths.Single(l => l.PathId == "path.stp_bar_head_road").Points.Length);
            Assert.IsFalse(map.Paths.Any(l => l.PathId == "path.stp_slip_road" || l.PathId == "path.stp_bar_walk"));
            Assert.IsTrue(map.Contains("region.st_peters", new Vector2(96,55.5f)));
            Assert.IsFalse(map.Contains("region.nine_mile_creek", new Vector2(96,55.5f)));
        }

        sealed class Region : IWalkedRegion { public string RegionId => "test"; }

        [Test]
        public void IncludesHalfWidthPlusMarginAndCapsEnds()
        {
            var map = ScriptableObject.CreateInstance<WalkedPathMap>();
            var region = new Region();
            try
            {
                map.RegionId = region.RegionId;
                WalkedPaths.Enter(region);
                map.Paths = new[] { new WalkedPathMap.Line { Width = 2,
                    Points = new[] { Vector2.zero, Vector2.right * 5 } } };
                WalkedPaths.Register(map);
                Assert.IsTrue(WalkedPaths.IsOnPath(new Vector2(3,1.6f)));
                Assert.IsFalse(WalkedPaths.IsOnPath(new Vector2(3,1.61f)));
                Assert.IsFalse(WalkedPaths.IsOnPath(new Vector2(-2,0)));
                WalkedPaths.Unregister(map);
                Assert.IsFalse(WalkedPaths.IsOnPath(Vector2.zero));
            }
            finally
            {
                WalkedPaths.Unregister(map);
                WalkedPaths.Leave(region);
                Object.DestroyImmediate(map);
            }
        }
    }
}
