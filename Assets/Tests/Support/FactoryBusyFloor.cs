using System.Linq;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;

namespace HiddenHarbours.Tests.Support
{
    /// <summary>A floor far bigger than anybody needs, to see how fast one is drawn.</summary>
    public static class FactoryBusyFloor
    {
        /// <summary>Four rows of trough, seventeen belts, table and stand, or the same floor bare.</summary>
        public static FactoryFloor Build(FactoryFloorDef def, bool full)
        {
            FactoryPieceSpec Spec(FactoryPieceKind kind) => def.Start.First(s => s.Piece.Kind == kind).Piece.BuildSpec();
            var floor = new FactoryFloor(new FactoryFloorSpec(def.Id, 25, 13, def.StepMs, def.ReachSquares, def.ChangeJobMs, 100000,
                def.Tote.BuildSpec()), 100000);
            floor.Place(Spec(FactoryPieceKind.Crank), new FloorCell(24, 0), Facing.Right);
            if (!full) return floor;
            FactoryPieceSpec belt = Spec(FactoryPieceKind.Belt);
            for (int line = 0; line < 4; line++)
            {
                int row = 1 + line * 3;
                floor.Place(Spec(FactoryPieceKind.WashTrough), new FloorCell(1, row), Facing.Right);
                for (int col = 3; col < 20; col++) floor.StartWith(floor.Place(belt, new FloorCell(col, row), Facing.Right), FactoryGoods.RinsedTray);
                floor.Place(Spec(FactoryPieceKind.PackingTable), new FloorCell(20, row), Facing.Right);
                floor.Place(Spec(FactoryPieceKind.CrateStand), new FloorCell(22, row), Facing.Right);
                floor.AddWorker("wash." + line, new FloorCell(0, 13));
                floor.AddWorker("pack." + line, new FloorCell(0, 13));
            }
            floor.StartWound(Spec(FactoryPieceKind.Crank).RunMs);
            return floor;
        }
    }
}
