using System.Linq;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class CoastalFlightTests : IBirdWorld
    {
        public int Season(double t) => 1;
        public int Day(double t) => 28+(int)(t/1800);
        public double Tide(double t) => -2;
        public double Fog(double t) => 0;
        public double Storm(double t) => .1;

        [Test]
        public void RaftIncludesBothPlumagesAndAnInvisibleDiveInterval()
        {
            var library = Resources.Load<CoastalBirdLibrary>("CoastalBirdLibrary");
            var place = library.Places.Single(p => p.Species.Profile.habit == "raft");
            int hens = 0, drakes = 0, under = 0;
            for (int i = 0; i < place.Site.cap; i++)
            {
                var slot = new BirdHabits(1,place.Species.Profile,new[]{place.Site},place.Site,i,this);
                for (int t = 600; t < 900; t++)
                {
                    var p = slot.Schedule(t);
                    if (!p.Here) continue;
                    if (p.Hidden) under++;
                    else if (p.State == "float_hen") hens++;
                    else if (p.State == "float") drakes++;
                }
            }
            Assert.Greater(hens,0);
            Assert.Greater(drakes,0);
            Assert.Greater(under,0);
        }

        [Test]
        public void LongerDayKeepsRaftAsleepUntilItsOwnDawn()
        {
            var place = Resources.Load<CoastalBirdLibrary>("CoastalBirdLibrary").Places[3];
            var sp = place.Species.Profile;
            // Keep the season fixed and change only the clock conversion.
            int sleepers = 0;
            for (int i=0; i<place.Site.cap; i++)
            {
                var slot = new BirdHabits(12345,sp,new[]{place.Site},place.Site,i,this,secondsPerDay:2400);
                var pose = slot.Schedule(100*(sp.night[1]-.5));
                if (!pose.Here || pose.Wing) continue;
                Assert.That(pose.State,Does.StartWith("sleep"));
                sleepers++;
            }
            Assert.Positive(sleepers);
        }

        [Test]
        public void ClosingSprinterOutranksStillBystander()
        {
            var k = Resources.Load<CoastalBirdLibrary>("CoastalBirdLibrary").Places[0].Species.Profile.react;
            Assert.Less(15/BirdFright.FleeRadius(k,5.5,0),8/BirdFright.FleeRadius(k,0,0));
        }

        [Test]
        public void DaylightEagleCrossesOnceOnRoughlyHalfOfDays()
        {
            var library = Resources.Load<CoastalBirdLibrary>("CoastalBirdLibrary");
            var pass = library.Pass;
            int days = 0;
            for (int d = 0; d < 500; d++)
            {
                double h = pass.StartHour(42,d);
                if (double.IsInfinity(h)) continue;
                days++;
                Assert.That(h,Is.InRange(6d,19d));
                Assert.IsFalse(pass.At(library.Eagle.Profile,42,d,h-.1,75).Here);
                var p = pass.At(library.Eagle.Profile,42,d,h+.01,75);
                Assert.AreEqual("fly",p.State);
                Assert.AreEqual("glide",pass.At(library.Eagle.Profile,42,d,h+.05,75).State);
                Assert.AreEqual(p.X,pass.At(library.Eagle.Profile,42,d,h+.01,75).X);
                Assert.Greater(p.X,380);
                Assert.Less(pass.Route[^1].x,-380);
                Assert.IsFalse(pass.At(library.Eagle.Profile,42,d,h+2,75).Here);
            }
            Assert.That(days,Is.InRange(200,300));
        }
    }
}
