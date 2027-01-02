using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The Big Pot, slice 2: its room, its squares and seats, what stands in the way, and who is drawn over what.</summary>
    public partial class StPetersBigPotTests
    {
        static Vector2 Feet(CafeHouse house, float east, float north) =>
            (Vector2)house.transform.position + StPetersBigPot.At(east, north) + new Vector2(0f, house.FloorLift);

        static int Order(float worldY) => CafeFurnitureSet.OrderAt(worldY);

        static Transform Props(CafeHouse house) => house.transform.Find("Furniture");

        [Test]
        public void TheFloorPlan_IsFiveBySevenSquares_WithEightSeats_AndTheMovedTableLosesNone()
        {
            CafeDef def = Def();
            Assert.AreEqual(5, def.Columns);
            Assert.AreEqual(7, def.Rows);
            Assert.AreEqual(8, def.SeatCount);
            Assert.AreEqual(CafeSquare.Door, def.SquareAt(4, 0));
            CafeTable moved = def.Tables.Single(t => t.Id == def.TableInTheWay.Id);
            Assert.AreEqual(def.TableInTheWay.Seats.Length, moved.Seats.Length);
            foreach (CafeTable t in def.Tables)
            foreach (CafeSeat s in t.Seats)
                Assert.Greater(Vector2.Dot(SeatSorting.Ahead(s.HeadingDegrees), -s.FromTable), 0f, t.Id + ": a sitter faces away from the table");
        }

        [Test]
        public void EverySeatHasItsChair_AndEveryTableItsTable()
        {
            CafeHouse house = Stand();
            CafeDef def = house.Def;
            var chairs = Props(house).Cast<Transform>().Where(t => t.name.StartsWith("chair")).ToList();
            Assert.AreEqual(def.SeatCount, chairs.Count);
            for (int t = 0; t < def.Tables.Length; t++)
            for (int s = 0; s < def.Tables[t].Seats.Length; s++)
                Assert.IsTrue(chairs.Any(c => Vector2.Distance(c.position, house.SeatWorld(t, s)) < 0.01f), $"no chair at {def.Tables[t].Id} seat {s}");
        }

        [Test]
        public void ASitterIsDrawnOverTheChair_AndUnderTheTabletop()
        {
            CafeHouse house = Stand();
            CafeDef def = house.Def;
            Props(house).gameObject.SetActive(true);
            var tables = Props(house).Cast<Transform>().Where(t => t.name.Contains("able")).ToList();
            Assert.AreEqual(3, tables.Count);
            for (int t = 0; t < def.Tables.Length; t++)
            {
                Vector2 at = Feet(house, def.Tables[t].Position.x, def.Tables[t].Position.y);
                int table = tables.Single(x => Vector2.Distance(x.position, at) < 0.01f).GetComponent<SpriteRenderer>().sortingOrder;
                for (int s = 0; s < def.Tables[t].Seats.Length; s++)
                {
                    Vector2 seat = house.SeatWorld(t, s);
                    int chair = Props(house).Cast<Transform>().Single(c => c.name.StartsWith("chair") && Vector2.Distance(c.position, seat) < 0.01f)
                        .GetComponent<SpriteRenderer>().sortingOrder;
                    int sitter = Order(SeatSorting.FeetOn(seat, def.Tables[t].Seats[s].HeadingDegrees, SeatSorting.SeatBehindFeetMetres).y);
                    Assert.Greater(sitter, chair, $"{def.Tables[t].Id} seat {s}: the chair is drawn over its sitter");
                    Assert.GreaterOrEqual(table, sitter, $"{def.Tables[t].Id} seat {s}: the sitter is drawn over the table");
                }
            }
        }

        [Test]
        public void TheCounterStandsBetweenTheCookAndTheGuest_AndHoldsItsTillAndCards()
        {
            CafeHouse house = Stand();
            Props(house).gameObject.SetActive(true);
            var sets = house.GetComponentsInChildren<CafeFurnitureSet>(true);
            Assert.AreEqual(2, sets.Length);
            Assert.AreEqual(3, sets.Single(s => s.name == "glassCounter").transform.childCount, "the price cards");
            Assert.AreEqual(1, sets.Single(s => s.name == "counter").transform.childCount, "the till");
            foreach (CafeFurnitureSet s in sets)
            {
                int order = s.GetComponent<SortingGroup>().sortingOrder;
                Assert.Greater(order, Order(Feet(house, 0f, 1.55f).y), s.name + ": she stands in front of her counter");
                Assert.Less(order, Order(Feet(house, 0f, 0.48f).y), s.name + ": the guest who orders stands behind it");
            }
        }

        [Test]
        public void AWayIsOpen_FromTheDoorToTheOrderPlace_AndFromTheRoomToTheKitchen()
        {
            CafeHouse house = Stand();
            Props(house).gameObject.SetActive(true);
            Physics2D.SyncTransforms();
            const float body = 0.34f;   // the player's own foot circle is 0.35
            var solid = house.GetComponentsInChildren<Collider2D>().Where(c => c.enabled && c.name != CafeHouse.PlugChildName).ToArray();
            Vector2 from = Feet(house, 0f, 0f);
            // By the feet he is drawn with; his foot circle lies under them.
            bool Free(Vector2 drawn)
            {
                Vector2 p = drawn + Vector2.down * StPetersTavernKit.WalkerFootBelowPivotMetres;
                return !solid.Any(c => Vector2.Distance(c.ClosestPoint(p), p) < body);
            }
            const float step = 0.05f;
            Vector2Int Cell(Vector2 p) => Vector2Int.RoundToInt((p - from) / step);
            var start = Cell(Feet(house, 2.156f, -4.6f));
            var seen = new System.Collections.Generic.HashSet<Vector2Int> { start };
            var next = new System.Collections.Generic.Queue<Vector2Int>(seen);
            Vector2 lo = Feet(house, -3.2f, -4.7f), hi = Feet(house, 3.2f, 3.7f);
            while (next.Count > 0)
            {
                Vector2Int c = next.Dequeue();
                foreach (Vector2Int d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    Vector2 p = from + (Vector2)(c + d) * step;
                    if (p.x < lo.x || p.x > hi.x || p.y < lo.y || p.y > hi.y || !Free(p) || !seen.Add(c + d)) continue;
                    next.Enqueue(c + d);
                }
            }
            bool Reached(float e, float n) => seen.Any(c => Vector2.Distance(from + (Vector2)c * step, Feet(house, e, n)) < 0.2f);
            Assert.IsTrue(Reached(1.6f, 0.3f), "nobody can walk from the door to the order place");
            Assert.IsTrue(Reached(0.75f, 2f), "nobody can walk round into the kitchen");
            Assert.IsTrue(Reached(0.02f, 2.3f), "nobody can stand at the sink");
            Assert.IsTrue(Reached(-1.75f, -0.12f), "nobody can stand at the pot");
            Assert.IsTrue(Reached(2.2f, -1.2f), "the queue has nowhere to stand");
        }

        [Test]
        public void TheRoadsLampStaysOutside_AndOnlyItsRoomAsksForThat()
        {
            CafeHouse house = Stand();
            var ambient = house.GetComponentInChildren<RoomAmbient>(true);
            Assert.IsTrue(ambient.WallsStopLamps);
            var room = new Bounds(Vector3.zero, new Vector3(6f, 6f, 0f));
            Assert.IsTrue(RoomAmbient.Reaches(room, new Vector2(0f, -4f), 2f), "a lamp a metre before the front reaches in");
            Assert.IsFalse(RoomAmbient.Reaches(room, new Vector2(0f, -4f), 0.9f));
            Assert.IsFalse(RoomAmbient.Reaches(room, new Vector2(5f, 5f), 2.5f), "past the corner");
            var plain = new GameObject("plain room");
            Assert.IsFalse(plain.AddComponent<RoomAmbient>().WallsStopLamps, "every other room keeps its light as it was");
            Object.DestroyImmediate(plain);
        }

        [Test]
        public void TheThreeLampsLightTheRoom_AfterDark_OnlyWhileSomeoneWorks()
        {
            CafeHouse house = Stand();
            Assert.AreEqual(3, house.RoomLit.Length);
            foreach (GameObject lamp in house.RoomLit) Assert.IsTrue(lamp.GetComponentInChildren<SceneLight>(true).Indoor);
            house.ApplyTime(Weekday.Tuesday, 5.45f, true);
            Assert.IsTrue(house.RoomLit.All(l => l.activeSelf));
            house.ApplyTime(Weekday.Tuesday, 12f, false);
            Assert.IsFalse(house.RoomLit.Any(l => l.activeSelf));
            house.ApplyTime(Weekday.Tuesday, 23f, true);
            Assert.IsFalse(house.RoomLit.Any(l => l.activeSelf), "a lamp burns in an empty house");
        }
    }
}
