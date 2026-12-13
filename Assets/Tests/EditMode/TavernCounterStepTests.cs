using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests
{
    /// <summary>
    /// <b>THE BAR CLIPS AT THE COUNTER THEY WERE MADE FOR.</b> The tavern kit's keeper works with the counter's near edge
    /// 0.24 m ahead of his feet and its customer leans with it 0.27 m ahead; the barroom's stations stand clear of the
    /// counter so the walk can reach them. The activities' drawn steps (and the customers' turn) close that gap, read
    /// against the barroom's own numbers (<see cref="StPetersTavern"/>) and the kit's index, so moving the counter or
    /// a station without the step fails here.
    /// </summary>
    public class TavernCounterStepTests
    {
        const string IndexFile = "docs/art/rigs/character/rig12-tavern-clips/gameplay/characterIsoRig12.tavern.clips.json";
        const string ActivityFolder = "Assets/_Project/Data/NPCs/Activities";

        /// <summary>How close the drawn step must bring the counter's near edge to where the kit made the clip for it.</summary>
        const float EdgeToleranceMetres = 0.02f;

        static string Index => File.ReadAllText(Path.Combine(Path.GetDirectoryName(Application.dataPath), IndexFile));

        /// <summary>A number of the index's <c>bar</c> block: <c>"keeper":{"edge":0.24</c>.</summary>
        static float BarEdge(string who)
        {
            Match m = Regex.Match(Index, "\"" + who + "\"\\s*:\\s*\\{\\s*\"edge\"\\s*:\\s*([0-9.]+)");
            Assert.IsTrue(m.Success, $"the index has no {who} edge");
            return float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        }

        static float CounterDepth()
        {
            Match m = Regex.Match(Index, "\"counterDepth\"\\s*:\\s*([0-9.]+)");
            Assert.IsTrue(m.Success, "the index has no counterDepth");
            return float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        }

        [Test]
        public void TheKeepersStep_PutsTheCounterWhereHisClipsWereMadeForIt()
        {
            var keeper = AssetDatabase.LoadAssetAtPath<NpcBarKeeperActivityDef>(ActivityFolder + "/BarKeeperActivity.asset");
            Assert.IsNotNull(keeper);
            Assert.AreEqual(CounterDepth(), StPetersTavern.BarCounter.FootD, 1e-4f, "the counter the kit measured");
            StPetersTavern.Seat post = StPetersTavern.Posts.Single(p => p.Id == StPetersRoutines.StationTavernKeeper);
            Assert.AreEqual(180f, post.Heading, "the keeper faces the room, over the counter");
            float k = SpriteLightMath.GroundDepthScale;
            float counterNorthEdge = StPetersTavern.BarCounterY + StPetersTavern.BarCounter.FootD * k * 0.5f;
            float gap = (post.Offset.y - counterNorthEdge) / k - keeper.CounterStepMetres;
            Assert.AreEqual(BarEdge("keeper"), gap, EdgeToleranceMetres, $"the counter's edge is {gap:F3} m ahead of his drawn feet");
        }

        /// <summary>A customer turned off the counter's square by <see cref="NpcStandingActivityDef.TurnDegrees"/> and
        /// stepped along the way she faces: the counter's near edge is the kit's 0.27 ahead of her drawn feet along it.</summary>
        [Test]
        public void TheBarCustomersTurnAndStep_PutTheCounterWhereTheLeanWasMadeForIt()
        {
            var customer = AssetDatabase.LoadAssetAtPath<NpcStandingActivityDef>(ActivityFolder + "/BarCustomerActivity.asset");
            Assert.IsNotNull(customer);
            Assert.Greater(customer.TurnDegrees, 0f, "turned, so the camera sees the lean");
            Assert.Less(customer.TurnDegrees, 90f, "still facing the counter");
            float k = SpriteLightMath.GroundDepthScale;
            float counterSouthEdge = StPetersTavern.BarCounterY - StPetersTavern.BarCounter.FootD * k * 0.5f;
            float cos = Mathf.Cos(customer.TurnDegrees * Mathf.Deg2Rad);
            foreach (string id in new[] { StPetersRoutines.StationTavernBarA, StPetersRoutines.StationTavernBarB, StPetersRoutines.StationTavernBarC })
            {
                StPetersTavern.Seat seat = StPetersTavern.Seats.Single(s => s.Id == id);
                Assert.AreEqual(0f, seat.Heading, id + " faces the counter");
                float square = (counterSouthEdge - seat.Offset.y) / k;   // ground metres, straight ahead
                float along = square / cos - customer.StepMetres;
                Assert.AreEqual(BarEdge("customer"), along, EdgeToleranceMetres,
                    $"{id}: the counter's edge is {along:F3} m ahead of her drawn feet along her facing");
            }
        }

        [Test]
        public void ACustomersFacing_IsHerStationsTurnedEitherWayByHerKey()
        {
            var def = ScriptableObject.CreateInstance<NpcStandingActivityDef>();
            try
            {
                def.TurnDegrees = 40f;
                Assert.AreEqual(40f, def.FacingDegrees(0f, 2u), 1e-4f);
                Assert.AreEqual(320f, def.FacingDegrees(0f, 3u), 1e-4f);
                Assert.AreEqual(220f, def.FacingDegrees(180f, 2u), 1e-4f);
                def.TurnDegrees = 0f;
                Assert.AreEqual(90f, def.FacingDegrees(90f, 7u), 1e-4f);
            }
            finally { Object.DestroyImmediate(def); }
        }
    }
}
