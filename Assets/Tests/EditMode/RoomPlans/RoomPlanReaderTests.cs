using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode.RoomPlans
{
    /// <summary>
    /// The common room form is read whole. The numbers of the four buildings below were taken by hand from the
    /// kits' own plan files, not from the converter. Whether a room can be walked is proved by
    /// <c>docs/art/rigs/room-plans-1/checks/check.cjs</c>.
    /// </summary>
    public sealed class RoomPlanReaderTests
    {
        const float Near = 0.0005f;
        static List<RoomPlan> _all;

        static List<RoomPlan> All => _all ?? (_all = RoomPlanReader.ReadAll());

        static RoomPlan Plan(string id) => All.Single(p => p.Id == id);

        static RoomPlan.Row Row(RoomPlan.Storey s, string id) => s.Rows.Single(r => r.Id == id);

        static void At(Vector2 found, float x, float y)
        {
            Assert.That(found.x, Is.EqualTo(x).Within(Near));
            Assert.That(found.y, Is.EqualTo(y).Within(Near));
        }

        [Test]
        public void AllNinetyFourPlansLoad()
        {
            Assert.That(All.Count, Is.EqualTo(94));
            Assert.That(All.Select(p => p.Id).Distinct().Count(), Is.EqualTo(94));
            Assert.That(All.Count(p => p.Place == "st_peters"), Is.EqualTo(19));
            Assert.That(All.Count(p => p.Place == "nine_mile_creek"), Is.EqualTo(28));
            Assert.That(All.Count(p => p.Place == "cumberland"), Is.EqualTo(35));
            Assert.That(All.Count(p => p.Place == "rice_point"), Is.EqualTo(12));
        }

        [Test]
        public void TheCountsAgreeWithTheConverters()
        {
            List<RoomPlan.Storey> storeys = All.SelectMany(p => p.Storeys).ToList();
            Assert.That(storeys.Count, Is.EqualTo(121));
            Assert.That(storeys.Sum(s => s.Rooms.Count), Is.EqualTo(376));
            Assert.That(storeys.Sum(s => s.Rows.Count), Is.EqualTo(2568));
            Assert.That(storeys.Sum(s => s.Places.Count), Is.EqualTo(1450));
            Assert.That(storeys.Sum(s => s.Stairs.Count + s.Holes.Count), Is.EqualTo(61));
        }

        [Test]
        public void EveryNameLeadsToARow()
        {
            foreach (RoomPlan plan in All)
            {
                foreach (RoomPlan.Storey s in plan.Storeys)
                {
                    var ids = new HashSet<string>(s.Rows.Select(r => r.Id));
                    Assert.That(ids.Count, Is.EqualTo(s.Rows.Count), plan.Id + " " + s.Id);
                    Assert.That(s.Places.Where(p => p.On != null).All(p => ids.Contains(p.On)), Is.True, plan.Id + " places");
                    Assert.That(s.Rows.Where(r => r.On != null).All(r => ids.Contains(r.On)), Is.True, plan.Id + " tables");
                    Assert.That(s.Sets.SelectMany(q => q.TakeAway).All(ids.Contains), Is.True, plan.Id + " sets");
                }
            }
        }

        [Test]
        public void AHouseInHouseMetres_TheRedSaltbox()
        {
            RoomPlan p = Plan("stp.red_saltbox");
            At(p.Size, 6.96f, 8.68f);
            Assert.That(p.Floor, Is.EqualTo(0.55f).Within(Near));
            RoomPlan.Storey s = p.Storeys.Single();
            Assert.That(s.Rooms.Count, Is.EqualTo(4));
            Assert.That(s.Rows.Count, Is.EqualTo(34));
            At(s.Doors.Single().At, 0f, 4.34f);

            RoomPlan.Row organ = Row(s, "organ.0");
            At(organ.At, -2.6f, -3.82f);
            Assert.That(organ.Way, Is.EqualTo("walnut"));
            Assert.That(organ.Frame, Is.EqualTo(4));
            Assert.That(organ.Blocks, Is.True);
            At(organ.Rect.min, -3.22f, -4.12f);
            At(organ.Rect.max, -1.98f, -3.52f);

            // 2.6 m to the right of the middle, 3.82 m up the screen, on a floor squashed by 0.6428
            Vector2 pixel = p.PixelOf(organ.At, organ.Z, s.Pictures[0]);
            Assert.That(pixel.x, Is.EqualTo(83.2f).Within(0.01f));
            Assert.That(pixel.y, Is.EqualTo(-78.57f).Within(0.01f));
        }

        [Test]
        public void AHouseWithMoreInItsPlan_TheChurch()
        {
            RoomPlan p = Plan("cmb.church");
            Assert.That(p.Facing, Is.EqualTo(4));
            At(p.Ground, 0f, 0.2f);
            RoomPlan.Storey s = p.Storeys.Single();
            Assert.That(s.Rows.Count, Is.EqualTo(28));
            Assert.That(s.Partitions.Count, Is.EqualTo(8));
            Assert.That(s.Doors.Count, Is.EqualTo(2));
            At(s.Doors.Single(d => d.Main).At, 0f, 8.8f);

            RoomPlan.Row pulpit = s.Rows.Single(r => r.Key == "pulpit");
            At(pulpit.At, -3.72f, -5f);
            Assert.That(pulpit.Picture, Is.EqualTo("rf_pulpit_S"));
            // the plan file sorts it 4.7 m above the ground point, which is 0.2 m below the middle
            Assert.That(pulpit.Near, Is.EqualTo(-4.5f).Within(Near));
        }

        [Test]
        public void AHouseAtRicePoint_TheWharfHouse()
        {
            RoomPlan p = Plan("rpt.wharf_house");
            Assert.That(p.Storeys.Select(s => s.Id), Is.EqualTo(new[] { "ground", "upper" }));
            Assert.That(p.Storeys[1].Rise, Is.EqualTo(2.85f).Within(Near));

            RoomPlan.ExtraSet bare = p.Storeys[0].Sets.Single();
            Assert.That(bare.Name, Is.EqualTo("stripped"));
            Assert.That(p.Storeys[0].Rows.Count, Is.EqualTo(11));
            Assert.That(bare.TakeAway.Count, Is.EqualTo(11), "it takes everything away");
            Assert.That(bare.Rows.Count, Is.EqualTo(7));

            RoomPlan.Row bunk = p.Storeys[1].Rows[0];
            Assert.That(bunk.Key, Is.EqualTo("bunkTwo"));
            At(bunk.At, 2.2f, 2f);
            Assert.That(bunk.Near, Is.EqualTo(2.45f).Within(Near));
        }

        [Test]
        public void AShopMeasuredFromTheGround_TheHallAtNineMileCreek()
        {
            RoomPlan p = Plan("nmc.hall");
            At(p.Size, 12f, 18f);
            Assert.That(p.Floor, Is.EqualTo(0.12f).Within(Near));
            RoomPlan.Storey s = p.Storeys.Single();
            Assert.That(s.Rows.Count, Is.EqualTo(55));
            Assert.That(s.Rooms.Count, Is.EqualTo(4));
            Assert.That(s.Pictures[0].PivotZ, Is.EqualTo(-0.12f).Within(Near));

            // half a metre west and 2.2 m north of the middle: +x is to the left, +y toward the camera
            RoomPlan.Row counter = Row(s, "hatCounter.28");
            At(counter.At, 0.5f, -2.2f);
            Assert.That(counter.Faces, Is.EqualTo("west"));
            Assert.That(counter.Near, Is.EqualTo(-1.2f).Within(Near));

            RoomPlan.Row urn = Row(s, "urn.29");
            Assert.That(urn.Layer, Is.EqualTo(RoomPlan.Layer.On));
            Assert.That(urn.On, Is.EqualTo("hatCounter.28"));
            Assert.That(urn.Z, Is.EqualTo(0.95f).Within(Near));

            RoomPlan.Door door = s.Doors.Single();
            Assert.That(door.Wall, Is.EqualTo("west"));
            At(door.At, 6f, -0.5f);
            Assert.That(door.Clear, Is.EqualTo(1.4f).Within(Near));
        }

        [Test]
        public void EveryRoomPictureIsInTheRepository()
        {
            foreach (RoomPlan.Picture q in All.SelectMany(p => p.Storeys).SelectMany(s => s.Pictures))
            {
                Assert.That(File.Exists(q.File), Is.True, q.File);
                if (q.StripsFile != null)
                {
                    Assert.That(File.Exists(q.StripsFile), Is.True, q.StripsFile);
                }
            }
        }
    }
}
