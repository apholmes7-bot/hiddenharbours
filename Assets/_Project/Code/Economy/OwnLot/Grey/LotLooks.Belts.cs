using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using UnityEngine;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>The working line's own pieces, so a belt can be seen lying beside a rack on any floor.</summary>
    internal static partial class LotLooks
    {
        public static int Stage(FactoryPiece piece)
            => (int)piece.Facing + 4 * (int)piece.Goods + 32 * (int)piece.EnteredWay + 128 * (piece.ProgressMs / 50) + 65536 * ((int)piece.Finished + 8 * piece.LayersHeld);

        public static void Draw(LotShape s, FactoryPiece piece)
        {
            float l = piece.Spec.Length, d = piece.Spec.Depth;
            float done = piece.Spec.WorkMs > 0 ? Mathf.Clamp01(piece.ProgressMs / (float)piece.Spec.WorkMs) : 0f;
            switch (piece.Kind)
            {
                case FactoryPieceKind.Belt:
                    s.Box(0f, 0.08f, 1f, 0.92f, 0f, 0.42f, Iron);
                    s.Box(0f, 0.16f, 1f, 0.84f, 0.42f, 0.42f, WetSoil);
                    Arrow(s, 0.2f, 0.5f, 0.421f);
                    if (piece.Goods == FactoryGoods.None) return;
                    int turned = ((int)piece.EnteredWay - (int)piece.Facing) & 3;
                    float a = done < 0.5f && turned != 0 ? 0.5f : done, b = done < 0.5f && turned != 0 ? 0.5f + (turned == 1 ? -1f : 1f) * (0.5f - done) : 0.5f;
                    Tray(s, a, b, 0.43f, piece.Goods);
                    return;
                case FactoryPieceKind.CrateStand: case FactoryPieceKind.Tote:
                    s.Box(0.1f, 0.1f, 0.9f, 0.9f, 0f, 0.3f + 0.1f * piece.LayersHeld, Wood, true); return;
                case FactoryPieceKind.Crank:
                    s.Box(0.2f, 0.2f, 0.8f, 0.8f, 0f, 1f, Iron, true); return;
                default:
                    Table(s, l, d, 0.42f, piece.Kind == FactoryPieceKind.WashTrough ? Paint : Wood);
                    Arrow(s, l - 0.6f, d * 0.5f, 0.421f);
                    if (piece.Goods != FactoryGoods.None) Tray(s, l * 0.4f, d * 0.5f, 0.43f, piece.Goods);
                    if (piece.Finished != FactoryGoods.None) Tray(s, l - 0.3f, d * 0.5f, 0.43f, piece.Finished);
                    return;
            }
        }

        private static void Arrow(LotShape s, float along, float side, float high)
        {
            for (int i = 0; i < 4; i++) s.Box(along + i * 0.14f, side - 0.26f + i * 0.075f, along + 0.14f + i * 0.14f, side + 0.26f - i * 0.075f, high, high, White);
        }

        private static void Tray(LotShape s, float along, float side, float high, FactoryGoods goods)
            => s.Box(along - 0.24f, side - 0.24f, along + 0.24f, side + 0.24f, high, high + 0.16f, goods == FactoryGoods.MuddyTray ? Soil : goods == FactoryGoods.RinsedTray ? White : Straw, true);
    }
}
