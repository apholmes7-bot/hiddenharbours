using System;
using System.Collections.Generic;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using HiddenHarbours.Tests.Support;
using NUnit.Framework;
using UnityEditor;

namespace HiddenHarbours.Tests.Economy
{
    /// <summary>One floor at eight headings: the squares and every rule about them stay as they are.</summary>
    public sealed class FloorFrameTests
    {
        private const float Depth = 0.643f, Step = 1f / 60f;
        private const string Apart = "Assets/_Project/Data/Factory/GreyTestFloorApart.asset";
        private static readonly FactoryFeel Feel = new FactoryFeel
            { WalkSpeed = 3f, RunSpeed = 5.5f, LoadedWalk = 0.8f, PushSeconds = 0.26f, PushDelay = 0.1f, HomePause = 0.35f, SquarePause = 0.12f, BodyHalf = 0.28f };

        private static FloorFrame Turned(int heading) => new FloorFrame(heading, Depth, 4f, -7f, 6f, 5f);

        [Test]
        public void ASpotGoesOutAndComesBackAtEveryHeading([Range(0, 7)] int heading)
        {
            FloorFrame frame = Turned(heading);
            for (float across = -1f; across <= 13f; across += 3.5f)
                for (float down = -1f; down <= 11f; down += 3f)
                {
                    frame.ToWorld(across, down, out float x, out float y);
                    frame.ToFloor(x, y, out float backAcross, out float backDown);
                    Assert.That(backAcross, Is.EqualTo(across).Within(0.0001f));
                    Assert.That(backDown, Is.EqualTo(down).Within(0.0001f));
                }
            for (int i = 0; i < 16; i++)
            {
                float right = (float)Math.Cos(i * Math.PI / 8), low = (float)Math.Sin(i * Math.PI / 8);
                frame.FromScreen(right, low, out float a, out float d);
                Assert.That(a * a + d * d, Is.EqualTo(1f).Within(0.001f), "a full stick stays a full stick");
                frame.ToScreen(a, d, out float r, out float l);
                Assert.That(r, Is.EqualTo(right).Within(0.001f));
                Assert.That(l, Is.EqualTo(low).Within(0.001f));
            }
        }

        [Test]
        public void ASlantedWallRunsAsThePicturesDrawIt()
        {
            FloorFrame frame = Turned(1);
            frame.ToWorld(0f, 0f, out float x0, out float y0);
            frame.ToWorld(1f, 0f, out float x1, out float y1);
            double angle = Math.Atan2(y0 - y1, x1 - x0) * 180.0 / Math.PI;
            Assert.That(angle, Is.EqualTo(32.7).Within(0.1), "a wall on an eighth turn, seen from forty degrees up");
        }

        [Test]
        public void StraightFloorsAskForEvenPicturesAndSlantedOnesForOdd()
        {
            for (int heading = 0; heading < FloorFrame.Headings; heading++)
            {
                var seen = new HashSet<int>();
                for (int f = 0; f < 4; f++) seen.Add(Turned(heading).PictureFor((Facing)f));
                Assert.That(seen.Count, Is.EqualTo(4));
                Assert.That(seen, Has.All.Matches<int>(picture => picture % 2 == heading % 2));
            }
        }

        [Test]
        public void TheScreenSpeedIsTheSameEveryWay([Range(0, 7)] int heading)
        {
            for (int i = 0; i < 8; i++)
            {
                var floor = new FactoryFloor(FactoryBench.Floor(14, 14), 0);
                var me = new FactoryWalker(floor, FactoryBench.Ann, FactoryBench.At(7, 7), FactoryBench.At(0, 0), Feel, 0.2f, Turned(heading));
                me.Frame.ToWorld(me.Across, me.Down, out float x0, out float y0);
                var push = new FactoryButtons { Across = (float)Math.Cos(i * Math.PI / 4), Down = (float)Math.Sin(i * Math.PI / 4) };
                for (int f = 0; f < 30; f++) me.Step(push, Step);
                me.Frame.ToWorld(me.Across, me.Down, out float x1, out float y1);
                Assert.That(x1 - x0, Is.EqualTo(push.Across * 1.5f).Within(0.02f));
                Assert.That(y0 - y1, Is.EqualTo(push.Down * 1.5f).Within(0.02f));
            }
        }

        /// <summary>The same hands put the same line right and run it, whichever way the floor lies.</summary>
        [Test]
        public void TheSameRoundIsWorkedAtEveryHeading()
        {
            FactoryFloorDef def = AssetDatabase.LoadAssetAtPath<FactoryFloorDef>(Apart);
            var ends = new List<string>();
            var took = new List<float>();
            for (int heading = 0; heading < FloorFrame.Headings; heading++)
            {
                FactoryFloor floor = def.BuildFloor(60);
                FactoryFeel feel = Feel;
                var me = new FactoryWalker(floor, FactoryBench.Ann, new FloorCell(5, 4), new FloorCell(0, 0), feel, def.HoldSeconds, Turned(heading));
                var hand = new FactoryRoutine(floor, me);
                double ms = 0;
                foreach (IEnumerable<FactoryButtons> round in new[] { hand.PutTheLineRight(), hand.WithTheBelt(3) })
                {
                    using IEnumerator<FactoryButtons> steps = round.GetEnumerator();
                    for (bool more = true; more;)
                    {
                        me.Step(hand.Next(steps, Step, out more), Step);
                        ms += Step * 1000.0;
                        floor.AdvanceTo((long)ms);
                    }
                }
                Assert.That(hand.Packed, Is.GreaterThanOrEqualTo(3), "heading " + heading);
                var places = new List<string>();
                for (int i = 0; i < floor.PieceCount; i++) places.Add(floor.PieceAt(i).Id + " " + floor.PieceAt(i).At.Col + "," + floor.PieceAt(i).At.Row + " " + floor.PieceAt(i).Facing);
                ends.Add(string.Join("; ", places));
                took.Add(hand.Seconds);
            }
            Assert.That(ends, Is.All.EqualTo(ends[0]), "every piece ends on the same square");
            TestContext.WriteLine("seconds at each heading: " + string.Join(" ", took));
        }

        // ---- pushing with plain keys on a slant ----

        private static FactoryWalker Holding(FactoryFloor floor, int heading, int col, int row, float lookAcross, float lookDown)
        {
            var me = new FactoryWalker(floor, FactoryBench.Ann, FactoryBench.At(col, row), FactoryBench.At(0, 0), Feel, 0.2f, Turned(heading));
            me.Step(default, Step);
            FactoryBench.Must(floor, FloorOrderKind.TakeClipboard, FactoryBench.Ann);
            me.Frame.ToScreen(lookAcross * 0.15f, lookDown * 0.15f, out float right, out float low);
            me.Step(new FactoryButtons { Across = right, Down = low }, Step);
            for (int i = 0; i < 20; i++) me.Step(new FactoryButtons { Act = true }, Step);
            Assert.That(me.Holding, Is.Not.Null, "it has hold of the piece");
            return me;
        }

        [Test]
        public void APlainKeyOnASlantPushesStraightAwayAndNeverZigzags([Values(1, 3, 5, 7)] int heading, [Range(0, 3)] int key)
        {
            var floor = new FactoryFloor(FactoryBench.Floor(16, 16), 0);
            FactoryPiece belt = floor.Place(FactoryBench.Belt, FactoryBench.At(8, 8), Facing.Right);
            FactoryWalker me = Holding(floor, heading, 7, 8, 1f, 0f);   // stands to the left of it, on the floor
            var press = new FactoryButtons { Act = true, Across = key == 0 ? 1f : key == 2 ? -1f : 0f, Down = key == 1 ? 1f : key == 3 ? -1f : 0f };
            for (int i = 0; i < 60; i++) me.Step(press, Step);
            int cols = Math.Abs(belt.At.Col - 8), rows = Math.Abs(belt.At.Row - 8);
            Assert.That(cols + rows, Is.GreaterThanOrEqualTo(2), "it goes");
            Assert.That(Math.Min(cols, rows), Is.Zero, "along one axis only");
            Assert.That(rows, Is.Zero, "he stands beside it, so it goes along the line through both");
        }

        [Test]
        public void AShakyStickDoesNotTurnAPush()
        {
            var floor = new FactoryFloor(FactoryBench.Floor(16, 16), 0);
            FactoryPiece belt = floor.Place(FactoryBench.Belt, FactoryBench.At(6, 8), Facing.Right);
            FactoryWalker me = Holding(floor, 1, 5, 8, 1f, 0f);
            for (int i = 0; i < 90; i++) me.Step(new FactoryButtons { Act = true, Across = 1f, Down = i % 2 == 0 ? 0.08f : -0.08f }, Step);
            Assert.That(belt.At.Row, Is.EqualTo(8));
            Assert.That(belt.At.Col, Is.GreaterThan(8));
        }

        // ---- what hides what ----

        [Test]
        public void NearThingsAreDrawnOverFarOnesAtEveryHeading([Range(0, 7)] int heading)
        {
            FloorFrame frame = Turned(heading);
            var boxes = new List<FloorBox>();
            // Long and short things side by side, as belts, racks and a camper's wall lie.
            boxes.Add(new FloorBox(2, 0, 10, 3));
            for (int i = 0; i < 10; i++) boxes.Add(new FloorBox(i, 4, i + 1, 5));
            boxes.Add(new FloorBox(0, 6, 4, 7)); boxes.Add(new FloorBox(4, 6, 5, 10)); boxes.Add(new FloorBox(6, 6, 9, 8)); boxes.Add(new FloorBox(9.2f, 5.4f, 9.6f, 5.8f));
            var order = new int[boxes.Count];
            new FloorDepthOrder().Sort(boxes.ToArray(), boxes.Count, frame, order);
            var place = new int[boxes.Count];
            for (int i = 0; i < order.Length; i++) place[order[i]] = i;
            Assert.That(order, Is.Unique);
            for (int i = 0; i < boxes.Count; i++)
                for (int j = 0; j < boxes.Count; j++)
                    if (FloorDepthOrder.Compare(boxes[i], boxes[j], frame) < 0) Assert.That(place[i], Is.LessThan(place[j]), i + " lies behind " + j);
        }
    }
}
