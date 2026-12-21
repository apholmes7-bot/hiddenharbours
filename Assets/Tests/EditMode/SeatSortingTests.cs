using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>A sitter is drawn between her seat and her table</b> (Core <see cref="SeatSorting"/>). The tavern's sitters
    /// had their stools, and the round table beside them, drawn across their bodies: a seated figure's feet stand on
    /// her stool's row (facing east or west across a table) or on its very point (a stage stool), and the tie went to
    /// the furniture. Ranking the sitter forward instead put her knees over the tabletop. These hold the rule for
    /// every facing and every place on a rung, and for every seat and table the tavern stands, in its plan and in
    /// the prefab on disk.
    /// </summary>
    public sealed class SeatSortingTests
    {
        static int Order(float worldY) => YSortSprite.OrderFor(worldY, SortingBands.DecorBase, SortingBands.OrdersPerMetre,
                                                                SortingBands.DecorFloor, SortingBands.DecorCeiling);

        /// <summary>Rows across two whole rungs, in centimetre steps, so every rounding a rung can do is met.</summary>
        static float[] Rows(float from) => Enumerable.Range(0, 51).Select(i => from + i * 0.01f).ToArray();

        // ---- the rule -------------------------------------------------------------------------------------

        [Test]
        public void ASitter_OutRanksHerSeat_ForEveryFacing_WhereverOnTheRungSheSits(
            [Values(0f, 90f, 180f, 270f, 45f, 135f, 225f, 315f)] float heading,
            [Values(0f, 0.355f)] float seatBehindFeet)
        {
            // The clips land her seat up to SeatToleranceMetres off the point the def names: either way, she wins.
            foreach (float landed in new[] { -SeatSorting.SeatToleranceMetres + 0.001f, 0f, SeatSorting.SeatToleranceMetres - 0.001f })
            foreach (float y in Rows(8.0f))
            {
                var seat = new Vector2(-5f, y);
                Vector2 feet = SeatSorting.FeetOn(seat, heading, Mathf.Max(0f, seatBehindFeet + landed));
                Assert.That(Order(feet.y), Is.GreaterThan(Order(SeatSorting.SeatSortY(seat, heading, seatBehindFeet))),
                    $"facing {heading}, seat {seatBehindFeet}+{landed} m behind her feet at y {y:0.00}: the seat ties or beats her");
            }
        }

        [Test]
        public void ABodyStandingOnASeatsRow_IsDrawnOverIt()
        {
            foreach (float y in Rows(8.0f))
                Assert.That(Order(y), Is.GreaterThan(Order(SeatSorting.SeatSortY(new Vector2(0f, y)))), $"row {y:0.00}");
        }

        [Test]
        public void TheLead_IsOneRungAndTheSeatTolerance() =>
            Assert.That(SeatSorting.LeadMetres, Is.EqualTo(1f / SortingBands.OrdersPerMetre + SeatSorting.SeatToleranceMetres).Within(1e-6f));

        // ---- the tavern's plan ----------------------------------------------------------------------------

        static StPetersTavern.Piece PieceAt(Vector2 offset) => StPetersTavern.Furniture.Single(p =>
            p.Level == 0 && StPetersTavern.IsSeat(p) && (p.Offset - offset).sqrMagnitude < 1e-6f);

        static float SortYOf(StPetersTavern.Piece p, Vector2 site) =>
            site.y + p.Offset.y + StPetersTavern.SortPivotYOffsetOf(p, StPetersTavern.PieceDefOf(p));

        [Test]
        public void AtEveryTableSeat_TheSitterIsOverHerStool_AndUnderTheTableTop([Values(0f, 0.07f, 0.13f, 0.19f)] float siteShift)
        {
            Vector2 site = StPetersTavern.Site + new Vector2(0f, siteShift);
            int seats = 0;
            foreach (StPetersTavern.Seat s in StPetersTavern.Seats.Where(s => StPetersTavern.TableSeatIds.Contains(s.Id)))
            {
                Vector2 stoolAt = StPetersTavern.StoolOf(s).Value;
                StPetersTavern.Piece stool = PieceAt(stoolAt);
                StPetersTavern.Piece table = StPetersTavern.Furniture.Where(p => p.Level == 0 && StPetersTavern.IsSeatTable(p))
                                                         .OrderBy(p => Vector2.Distance(p.Offset, stoolAt)).First();
                // her feet, and her feet with her seat landed a clip's tolerance off either way
                foreach (float off in new[] { -0.049f, 0f, 0.049f })
                {
                    int sitter = Order(site.y + s.Offset.y + off * StPetersTavern.Ahead(s.Heading).y);
                    Assert.That(sitter, Is.GreaterThan(Order(SortYOf(stool, site))), $"{s.Id}: {stool.Name} is drawn over her");
                    Assert.That(sitter, Is.LessThan(Order(SortYOf(table, site))), $"{s.Id}: her knees are drawn over {table.Name}");
                }
                seats++;
            }
            Assert.That(seats, Is.EqualTo(StPetersTavern.TableSeatIds.Length));
        }

        [Test]
        public void OnTheStage_EverySeatedPlayer_IsOverTheStoolUnderHerSpot([Values(0f, 0.07f, 0.13f, 0.19f)] float siteShift)
        {
            TavernBandDef band = StPetersTavern.LoadBand();
            Vector2 site = StPetersTavern.Site + new Vector2(0f, siteShift);
            int seated = 0;
            foreach (NpcBandActivityDef part in band.Players.Where(p => p != null && p.Seated))
            {
                Vector2 spot = StPetersTavern.StageStationOffset + part.OffsetFromStation;
                StPetersTavern.Piece stool = PieceAt(spot);
                Assert.That(Order(site.y + spot.y), Is.GreaterThan(Order(SortYOf(stool, site))), $"{part.Id}: {stool.Name} is drawn over her");
                seated++;
            }
            Assert.That(seated, Is.GreaterThan(0), "the band has no seated part to hold");
        }

        [Test]
        public void AtTheBar_ADrinkerStandingOnTheStoolsRow_IsOverThem([Values(0f, 0.07f, 0.13f, 0.19f)] float siteShift)
        {
            Vector2 site = StPetersTavern.Site + new Vector2(0f, siteShift);
            var stools = StPetersTavern.Furniture.Where(p => p.Name.StartsWith("bar stool")).ToList();
            Assert.That(stools.Count, Is.EqualTo(3));
            foreach (StPetersTavern.Piece stool in stools)
                Assert.That(Order(site.y + stool.Offset.y), Is.GreaterThan(Order(SortYOf(stool, site))), stool.Name);
        }

        [Test]
        public void ARoundTable_IsRankedAtItsFrontEdge_ARungAndMoreInFrontOfItsRow()
        {
            foreach (StPetersTavern.Piece table in StPetersTavern.Furniture.Where(p => p.Level == 0 && StPetersTavern.IsSeatTable(p)))
            {
                float front = StPetersTavern.FootprintOf(table, StPetersTavern.PieceDefOf(table)).Min(q => q.y);
                Assert.That(StPetersTavern.SortPivotYOffsetOf(table, StPetersTavern.PieceDefOf(table)), Is.EqualTo(front).Within(1e-5f), table.Name);
                Assert.That(front, Is.LessThan(-(1f / SortingBands.OrdersPerMetre + SeatSorting.SeatToleranceMetres)),
                    $"{table.Name}: its front edge is not a rung in front of its row");
            }
        }

        // ---- the prefab -----------------------------------------------------------------------------------

        [Test]
        public void ThePrefab_RanksItsSeatsAndTablesAsThePlanSays()
        {
            Assert.That(StPetersLayerRefresh.TavernSeatRankedPieces.Count(), Is.EqualTo(12),
                "4 table stools, 3 bar stools, 3 stage stools and 2 round tables");
            var log = new StringBuilder();
            Assert.That(StPetersLayerRefresh.RunTavernSeatRanksPrefab(false, log), Is.Zero, "the prefab is as the step ranks it:\n" + log);
        }
    }
}
