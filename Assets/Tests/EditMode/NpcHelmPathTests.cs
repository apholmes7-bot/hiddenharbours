using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The steered track a villager boat runs in harbour: a turn, a straight, a turn on her turning
    /// circle, and the speed she carries along it. Pure; no scene.</summary>
    public class NpcHelmPathTests
    {
        private const float Radius = 4f;

        private static readonly (Vector2 from, float h0, Vector2 to, float h1)[] Cases =
        {
            (new Vector2(0f, 0f), 90f, new Vector2(20f, 0f), 90f),          // dead ahead
            (new Vector2(0f, 0f), 270f, new Vector2(10f, -3f), 90f),        // a U-turn
            (new Vector2(236f, 3.8f), 281.3f, new Vector2(225.05f, 4.4f), 270f), // her arrival onto the berth line
            (new Vector2(224.05f, 4.4f), 270f, new Vector2(236f, -2f), 84f),    // her cast-off after backing off
            (new Vector2(5f, 5f), 0f, new Vector2(-6f, 2f), 200f),
            (new Vector2(0f, 0f), 45f, new Vector2(1f, 1f), 45f),           // very close, same heading
        };

        [Test]
        public void ThePlan_EndsOnTheTargetPose_AndNeverTurnsTighterThanHerCircle()
        {
            foreach (var c in Cases)
            {
                var pieces = new List<NpcHelmPiece>();
                float length = NpcHelmPath.Plan(c.from, c.h0, c.to, c.h1, Radius, pieces);
                Assert.That(pieces.Count, Is.InRange(1, 3), $"{c}: pieces");
                float sum = 0f;
                Vector2 at = c.from;
                float heading = c.h0;
                foreach (NpcHelmPiece p in pieces)
                {
                    Assert.That((p.Start - at).magnitude, Is.LessThan(1e-3f), $"{c}: the track is continuous");
                    Assert.That(Mathf.Abs(Mathf.DeltaAngle(p.StartHeadingDegrees, heading)), Is.LessThan(0.01f), $"{c}: no kink in heading");
                    Assert.That(Mathf.Abs(p.DegreesPerMeter), Is.LessThanOrEqualTo(Mathf.Rad2Deg / Radius + 1e-3f), $"{c}: inside her turning circle");
                    at = p.PositionAt(p.Length);
                    heading = p.HeadingAt(p.Length);
                    sum += p.Length;
                }
                Assert.That(sum, Is.EqualTo(length).Within(1e-3f));
                Assert.That((at - c.to).magnitude, Is.LessThan(2e-3f), $"{c}: ends at {at}");
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(heading, c.h1)), Is.LessThan(0.05f), $"{c}: ends on heading {heading}");
            }
        }

        [Test]
        public void DeadAhead_IsOneStraightRun()
        {
            var pieces = new List<NpcHelmPiece>();
            float length = NpcHelmPath.Plan(Vector2.zero, 90f, new Vector2(20f, 0f), 90f, Radius, pieces);
            Assert.That(length, Is.EqualTo(20f).Within(1e-3f));
            Assert.That(pieces.Count, Is.EqualTo(1));
            Assert.That(pieces[0].DegreesPerMeter, Is.EqualTo(0f));
        }

        [Test]
        public void HerSpeed_GathersHolds_AndShedsToAStop()
        {
            const float total = 30f, cruise = 2.2f;
            float gather = cruise * cruise / 3f, shed = cruise * cruise / 10f;
            Assert.That(NpcHelmPath.SpeedAt(0f, total, 0f, cruise, 0f, gather, shed), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(NpcHelmPath.SpeedAt(total, total, 0f, cruise, 0f, gather, shed), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(NpcHelmPath.SpeedAt(15f, total, 0f, cruise, 0f, gather, shed), Is.EqualTo(cruise).Within(1e-4f));
            NpcHelmPath.Breaks(total, 0f, cruise, 0f, gather, shed, out float gathered, out float shedding);
            Assert.That(gathered, Is.EqualTo(3f).Within(1e-3f));
            Assert.That(shedding, Is.EqualTo(20f).Within(1e-3f));
            float last = float.MaxValue;
            for (float s = shedding; s <= total; s += 0.25f)
            {
                float v = NpcHelmPath.SpeedAt(s, total, 0f, cruise, 0f, gather, shed);
                Assert.That(v, Is.LessThanOrEqualTo(last + 1e-5f), "she only slows once she starts shedding way");
                last = v;
            }

            // Too short to reach cruise: the two parts meet, and the top speed is below cruise.
            NpcHelmPath.Breaks(4f, 0f, cruise, 0f, gather, shed, out float g2, out float s2);
            Assert.That(g2, Is.EqualTo(s2).Within(1e-4f));
            Assert.That(NpcHelmPath.SpeedAt(g2, 4f, 0f, cruise, 0f, gather, shed), Is.LessThan(cruise));
        }
    }
}
