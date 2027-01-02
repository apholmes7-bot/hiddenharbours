using System;
using System.Collections.Generic;
using HiddenHarbours.Core.Placing;
using NUnit.Framework;

namespace HiddenHarbours.Tests.EditMode.Placing
{
    /// <summary>People find their own way: round things, past each other, and off a square that is built over.</summary>
    public sealed class RoomWalkersTests
    {
        private const float Frame = 1f / 60f, Speed = 1.6f, Patience = 2f;
        private static readonly PlaceShape Box = new PlaceShape("box", 1, 1);
        private static FloorCell At(int col, int row) => new FloorCell(col, row);

        private static PlacingRoom Room(params string[] rows)
        {
            var room = new PlacingRoom(rows[0].Length, rows.Length);
            for (int row = 0; row < rows.Length; row++)
                for (int col = 0; col < rows[0].Length; col++)
                {
                    if (rows[row][col] == '#') room.Put(room.ThingCount + 1, Box, At(col, row), Facing.Right);
                    if (rows[row][col] == 'D') room.AddWayIn(At(col, row));
                }
            return room;
        }

        /// <summary>Runs until everybody is where they want to be; nobody may ever be inside a thing or jump.</summary>
        private static float Run(PlacingRoom room, RoomWalkers walkers, float most = 60f)
        {
            var x = new float[walkers.Count]; var y = new float[walkers.Count];
            for (int i = 0; i < walkers.Count; i++) { x[i] = walkers.Across(i); y[i] = walkers.Down(i); }
            for (float t = 0f; t < most; t += Frame)
            {
                walkers.Step(Frame);
                bool all = true;
                for (int i = 0; i < walkers.Count; i++)
                {
                    all &= walkers.Arrived(i);
                    float dx = walkers.Across(i) - x[i], dy = walkers.Down(i) - y[i];
                    Assert.That(Math.Sqrt(dx * dx + dy * dy), Is.LessThan(Speed * Frame * 2.2), "nobody jumps");
                    x[i] = walkers.Across(i); y[i] = walkers.Down(i);
                    Assert.That(room.Filled(At((int)Math.Floor(x[i]), (int)Math.Floor(y[i]))), Is.False, "nobody is inside a thing");
                }
                if (all) return t;
            }
            return -1f;
        }

        [Test]
        public void SheWalksRoundThingsAndCutsTheCornersOff()
        {
            PlacingRoom room = Room("D....", ".###.", ".....");
            var walkers = new RoomWalkers(room, Patience);
            int one = walkers.Add(At(0, 0), Speed);
            walkers.Want(one, At(4, 2), false);
            float took = Run(room, walkers);
            Assert.That(took, Is.GreaterThan(0f));
            Assert.That(took * Speed, Is.LessThan(6f), "six squares, less the corner");
            Assert.That(took * Speed, Is.GreaterThan(5.4f));
        }

        [Test]
        public void TwoWhoMeetInANarrowWayGetPast()
        {
            PlacingRoom room = Room("D....", "##.##", ".....");
            foreach (bool swap in new[] { false, true })
            {
                var walkers = new RoomWalkers(room, Patience);
                walkers.Add(swap ? At(2, 2) : At(2, 0), Speed); walkers.Add(swap ? At(2, 0) : At(2, 2), Speed);
                walkers.Want(0, swap ? At(2, 0) : At(2, 2), false); walkers.Want(1, swap ? At(2, 2) : At(2, 0), false);
                Assert.That(Run(room, walkers), Is.GreaterThan(0f));
                Assert.That(walkers.Squeezes, Is.Zero, "one stepped aside");
            }
        }

        [Test]
        public void SomebodyIdleStepsAsideAndComesBack()
        {
            PlacingRoom room = Room("D.#", "#..", "..#");
            var walkers = new RoomWalkers(room, Patience);
            walkers.Add(At(0, 0), Speed); walkers.Add(At(1, 1), Speed);
            walkers.Want(0, At(0, 2), false);
            Assert.That(Run(room, walkers), Is.GreaterThan(0f));
            Assert.That(walkers.Squeezes, Is.Zero);
            Assert.That(Math.Floor(walkers.Across(1)), Is.EqualTo(1));
        }

        [Test]
        public void AThingPutDownOnSomebodyMovesThemOff()
        {
            PlacingRoom room = Room("D...", "....");
            var walkers = new RoomWalkers(room, Patience);
            walkers.Add(At(2, 1), Speed);
            room.Put(9, Box, At(2, 1), Facing.Right);
            for (int i = 0; i < 90; i++) walkers.Step(Frame);
            Assert.That(room.CanStand(At((int)Math.Floor(walkers.Across(0)), (int)Math.Floor(walkers.Down(0)))), Is.True);
        }

        [Test]
        public void ManyGoingEverywhereAlwaysArrive([Range(1, 40)] int seed)
        {
            var dice = new Random(seed);
            var room = new PlacingRoom(10, 7);
            for (int col = 0; col < 10; col++) { room.SetGround(At(col, 6), Ground.KeptFree); room.AddWayIn(At(col, 6)); }
            for (int i = 0; i < 22; i++) room.Put(room.ThingCount + 1, Box, At(dice.Next(10), dice.Next(6)), Facing.Right);
            var free = new List<FloorCell>();
            for (int row = 0; row < 7; row++) for (int col = 0; col < 10; col++) if (room.CanReach(At(col, row))) free.Add(At(col, row));
            var walkers = new RoomWalkers(room, Patience);
            const int People = 5;
            var goals = new HashSet<FloorCell>();
            for (int i = 0; i < People; i++) walkers.Add(At(i * 2, 6), Speed);
            for (int round = 0; round < 6; round++)
            {
                goals.Clear();
                for (int i = 0; i < People; i++)
                {
                    FloorCell goal;
                    do goal = free[dice.Next(free.Count)]; while (!goals.Add(goal));
                    walkers.Want(i, goal, false);
                }
                Assert.That(Run(room, walkers), Is.GreaterThanOrEqualTo(0f), "round " + round);
            }
            TestContext.WriteLine("squeezed past " + walkers.Squeezes + " times");
        }
    }
}
