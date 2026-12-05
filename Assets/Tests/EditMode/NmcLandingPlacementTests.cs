#if UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
using Step = HiddenHarbours.App.Editor.NineMileCreekKeyScenePieces;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The landing on the key-scene pieces step: its twelve drawn set pieces stand, from their Defs; the bench
    /// (a Def with no frames yet), the cobbles and the dory wait for their own art.</summary>
    public class NmcLandingPlacementTests
    {
        [Test]
        public void TheLanding_StandsItsTwelveDrawnSetPieces_AndTheBenchWaitsForFrames()
        {
            Step.ScenePlan landing = Step.PlanScenes().SingleOrDefault(p => p.Scene.Id == "keyscene.nmc_landing");
            Assert.That(landing, Is.Not.Null, "the landing is turned on");
            Assert.That(landing.Placed.Count, Is.EqualTo(12));
            Assert.That(landing.Placed.Select(p => p.row.Id), Has.None.EqualTo("prop.nmc_landing_bench"));
            Assert.That(landing.Placed.All(p => p.art.Def != null), Is.True, "every landing piece stands from its Def");
            Assert.That(landing.Placed.Count(p => p.row.Piece == "barStake"), Is.EqualTo(10));
        }
    }
}
#endif
