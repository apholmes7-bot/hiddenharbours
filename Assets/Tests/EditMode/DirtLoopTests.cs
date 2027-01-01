using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class DirtLoopTests
    {
        private const string Heath = "Assets/_Project/Data/Racing/StPetersHeath.asset";
        private DirtLoopDef _loop;

        [SetUp]
        public void SetUp()
        {
            _loop = ScriptableObject.CreateInstance<DirtLoopDef>();
            _loop.Gates = new DirtLoopDef.Gate[5];
            for (int i = 0; i < 5; i++)
                _loop.Gates[i] = new DirtLoopDef.Gate { Middle = new Vector2(10f * (i + 1), 0f), Forward = Vector2.right, WidthMetres = 6f };
            _loop.MissedGateSeconds = 8f; _loop.MissReachMetres = 14f; _loop.SkipAhead = 2;
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(_loop);

        private static void Ride(GateRun run, params Vector2[] way)
        {
            for (int i = 1; i < way.Length; i++) run.Step(way[i - 1], way[i], 1f);
        }

        [Test]
        public void EveryGateInOrderCostsNothingAndTheClockStopsOnTheLine()
        {
            var run = new GateRun(_loop);
            Ride(run, Vector2.zero, new Vector2(15f, 0f), new Vector2(25f, 1f), new Vector2(35f, 0f), new Vector2(45f, 0f), new Vector2(55f, 0f));
            Assert.That(run.Finished, Is.True);
            Assert.That(run.Missed, Is.Zero);
            Assert.That(run.TotalSeconds, Is.EqualTo(4.5f).Within(1e-4f), "half of the last step was past the line");
            run.Step(new Vector2(55f, 0f), new Vector2(65f, 0f), 1f);
            Assert.That(run.TotalSeconds, Is.EqualTo(4.5f).Within(1e-4f));
        }

        [Test]
        public void RidingPastOutsideTheStakesIsAMissThatIsShownAndCostsTime()
        {
            var run = new GateRun(_loop);
            Ride(run, new Vector2(5f, 6f), new Vector2(15f, 6f));
            Assert.That(run.Next, Is.EqualTo(1));
            Assert.That(run.JustMissed, Is.True);
            Assert.That(run.TotalSeconds, Is.EqualTo(9f).Within(1e-4f));
            Ride(run, new Vector2(15f, 0f), new Vector2(25f, 0f));
            Assert.That(run.JustMissed, Is.False, "the next gate taken clears the word");
        }

        [Test]
        public void ALaterGateCountsTheOnesLeftOutAndTheFinishCannotBeTakenEarly()
        {
            var run = new GateRun(_loop);
            Ride(run, new Vector2(25f, 0f), new Vector2(35f, 0f));      // straight to the third
            Assert.That(run.Next, Is.EqualTo(3));
            Assert.That(run.Missed, Is.EqualTo(2));
            run.Restart();
            Ride(run, new Vector2(45f, 0f), new Vector2(55f, 0f));
            Assert.That(run.Finished, Is.False);
            Assert.That(run.Next, Is.Zero, "too far on to be credited: go back for the gate");
        }

        [Test]
        public void AGateRiddenTheWrongWayDoesNotCount()
        {
            var run = new GateRun(_loop);
            Ride(run, new Vector2(15f, 0f), new Vector2(5f, 0f));
            Assert.That(run.Next, Is.Zero);
            Assert.That(run.Missed, Is.Zero);
        }

        [Test]
        public void TheHeathLoopIsRiddenCleanAlongItsOwnLine()
        {
            var heath = AssetDatabase.LoadAssetAtPath<DirtLoopDef>(Heath);
            Assert.That(heath, Is.Not.Null);
            Assert.That(heath.Stake, Is.Not.Null);
            Assert.That(heath.StakeMaterial, Is.Not.Null);
            var run = new GateRun(heath);
            Ride(run, heath.RidingLine);
            Assert.That(run.Finished, Is.True);
            Assert.That(run.Missed, Is.Zero);
            Assert.That(Vector2.Distance(heath.RidingLine[0], heath.StartPlace), Is.LessThan(heath.StartRadiusMetres));
        }

        [TestCase("vehicle.utility_quad")]
        [TestCase("vehicle.trike_200")]
        [TestCase("vehicle.enduro_250")]
        public void EachMachineHasThreeTimesSlowestFirst(string machine)
        {
            LoopPostedTime[] times = AssetDatabase.LoadAssetAtPath<DirtLoopDef>(Heath).TimesFor(machine);
            Assert.That(times, Has.Length.EqualTo(3));
            Assert.That(times[0].Seconds, Is.GreaterThan(times[1].Seconds));
            Assert.That(times[1].Seconds, Is.GreaterThan(times[2].Seconds));
        }
    }
}
