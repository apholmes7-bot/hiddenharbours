using System;
using NUnit.Framework;
using HiddenHarbours.Art;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The flush arithmetic (<see cref="GullFlush"/>): a gull in a hull's way is told so early enough, and
    /// sent out to the side; one beside or behind her is left alone; the numbers are monotonic in speed and
    /// size, and the same inputs give the same answer.
    /// </summary>
    public class GullFlushTests
    {
        static GullHullThreat Hull(double length, double halfBeam, double speed, double x = 0.0, double y = 0.0)
            => new GullHullThreat
            {
                CentreX = x, CentreY = y, BowX = 1.0, BowY = 0.0,
                HalfLength = length * 0.5, HalfBeam = halfBeam,
                VelocityX = speed, VelocityY = 0.0,
            };

        const double Ring = 2.5;   // the rig's flee_radius_m

        [Test]
        public void TheLeadGrowsWithSpeedAndWithSize()
        {
            var t = GullFlushTuning.Default;
            double last = -1.0;
            for (double v = 0.0; v <= 8.0; v += 0.25)
            {
                double lead = GullFlush.LeadMetres(t, v, 12.9);
                Assert.Greater(lead, last, "the lead did not grow at " + v + " m/s");
                last = lead;
            }
            Assert.Less(GullFlush.LeadMetres(t, 0.6, 4.5), GullFlush.LeadMetres(t, 0.6, 12.9),
                "a dory is flushed at less distance than a lobster boat at the same speed");
            Assert.GreaterOrEqual(GullFlush.LeadMetres(t, 6.0, 12.9), 3.0 * 12.9,
                "a lobster boat at speed puts the birds up at least three of her lengths ahead");
        }

        [Test]
        public void ABirdAheadInHerPathIsFlushedAndSentOutToTheSide()
        {
            var t = GullFlushTuning.Default;
            GullHullThreat h = Hull(12.9, 2.4, 3.0);
            double ahead = h.HalfLength + GullFlush.LeadMetres(t, 3.0, 12.9) - 0.5;
            Assert.IsTrue(GullFlush.Threatens(h, ahead, 0.0, t, Ring, 1.0, 1, out double heading),
                "a bird dead ahead inside the lead was not flushed");
            // atan2(x, y): heading 0 is +y, pi/2 is +x. Out to the side means mostly across her way (y).
            double fx = Math.Sin(heading), fy = Math.Cos(heading);
            Assert.Greater(Math.Abs(fy), Math.Abs(fx), "the way out is not across her path");

            Assert.IsTrue(GullFlush.Threatens(h, ahead, 1.0, t, Ring, 1.0, 1, out heading));
            Assert.Greater(Math.Cos(heading), 0.0, "a bird left of her line (+y) should go further left");
            Assert.IsTrue(GullFlush.Threatens(h, ahead, -1.0, t, Ring, 1.0, 1, out heading));
            Assert.Less(Math.Cos(heading), 0.0, "a bird right of her line (-y) should go further right");
        }

        [Test]
        public void ABirdBeyondTheLeadBesideOrAsternIsLeftAlone()
        {
            var t = GullFlushTuning.Default;
            GullHullThreat h = Hull(12.9, 2.4, 3.0);
            double lead = GullFlush.LeadMetres(t, 3.0, 12.9);
            Assert.IsFalse(GullFlush.Threatens(h, h.HalfLength + lead + 1.0, 0.0, t, Ring, 1.0, 1, out _),
                "a bird beyond the lead was flushed");
            Assert.IsFalse(GullFlush.Threatens(h, 0.0, h.HalfBeam + t.PathMarginMetres + Ring + 1.0, t, Ring, 1.0, 1, out _),
                "a bird well beside her path was flushed");
            Assert.IsFalse(GullFlush.Threatens(h, -h.HalfLength - Ring - 3.0, 0.0, t, Ring, 1.0, 1, out _),
                "a bird astern of her was flushed");
        }

        [Test]
        public void AStillHullKeepsOnlyItsRingClear()
        {
            var t = GullFlushTuning.Default;
            GullHullThreat h = Hull(12.9, 2.4, 0.0);
            Assert.IsTrue(GullFlush.Threatens(h, 0.0, 0.0, t, Ring, 1.0, 1, out _), "under a moored hull");
            Assert.IsTrue(GullFlush.Threatens(h, h.HalfLength + Ring - 0.1, 0.0, t, Ring, 1.0, 1, out double away),
                "inside her ring");
            Assert.Greater(Math.Sin(away), 0.9, "the way out of a still hull's ring is straight away from her");
            Assert.IsFalse(GullFlush.Threatens(h, h.HalfLength + Ring + 0.1, 0.0, t, Ring, 1.0, 1, out _),
                "outside her ring, a still hull is no threat");
        }

        [Test]
        public void TheSettlingZoneIsLargerThanTheFlushZone()
        {
            var t = GullFlushTuning.Default;
            GullHullThreat h = Hull(4.5, 0.85, 1.0);
            double edge = h.HalfLength + GullFlush.LeadMetres(t, 1.0, 4.5) + 0.5;
            Assert.IsFalse(GullFlush.Threatens(h, edge, 0.0, t, Ring, 1.0, 1, out _));
            Assert.IsTrue(GullFlush.Threatens(h, edge, 0.0, t, Ring, t.SettleZoneScale, 1, out _),
                "a gull would put down just past where she would at once be put up again");
        }

        [Test]
        public void TheFleeWeightHoldsThenEasesBackWithNoStep()
        {
            var t = GullFlushTuning.Default;
            Assert.AreEqual(0.0, GullFlush.FleeWeight(t, 100.0, 0.0), "never flushed");
            Assert.AreEqual(1.0, GullFlush.FleeWeight(t, 1000.0, 2000.0));
            double prev = 1.0;
            double back = t.FleeReturnSeconds * 1000.0;
            for (double ms = 2000.0; ms <= 2000.0 + back + 50.0; ms += 10.0)
            {
                double w = GullFlush.FleeWeight(t, ms, 2000.0);
                Assert.LessOrEqual(w, prev + 1e-12, "the weight rose on the way back");
                Assert.Less(prev - w, 0.01, "the weight stepped by " + (prev - w) + " in 10 ms");
                prev = w;
            }
            Assert.AreEqual(0.0, prev, 1e-9);
        }

        [Test]
        public void TheSameInputsGiveTheSameAnswer()
        {
            var t = GullFlushTuning.Default;
            GullHullThreat h = Hull(8.0, 1.6, 2.2, 3.0, -1.0);
            for (int i = 0; i < 50; i++)
            {
                double x = -10.0 + i * 0.7, y = -3.0 + (i % 7);
                bool a = GullFlush.Threatens(h, x, y, t, Ring, 1.0, -1, out double ha);
                bool b = GullFlush.Threatens(h, x, y, t, Ring, 1.0, -1, out double hb);
                Assert.AreEqual(a, b);
                Assert.AreEqual(ha, hb);
            }
            // On the centreline the tie goes to the side the bird's own hint names: +1 is to the right of her
            // way (here -y), -1 to the left.
            Assert.IsTrue(GullFlush.Threatens(h, 6.0, -1.0, t, Ring, 1.0, 1, out double plus));
            Assert.IsTrue(GullFlush.Threatens(h, 6.0, -1.0, t, Ring, 1.0, -1, out double minus));
            Assert.Less(Math.Cos(plus), 0.0);
            Assert.Greater(Math.Cos(minus), 0.0);
        }
    }
}
