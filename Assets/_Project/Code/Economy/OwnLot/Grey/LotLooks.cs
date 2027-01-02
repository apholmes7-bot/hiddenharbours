using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using UnityEngine;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>What each kind of thing looks like in plain boxes, at each stage of its work.</summary>
    internal static partial class LotLooks
    {
        private static readonly Color Wood = new Color(0.62f, 0.47f, 0.32f), OldWood = new Color(0.52f, 0.48f, 0.42f), DarkWood = new Color(0.36f, 0.27f, 0.2f),
            Leaf = new Color(0.33f, 0.45f, 0.24f), DryLeaf = new Color(0.5f, 0.48f, 0.27f), Iron = new Color(0.35f, 0.37f, 0.4f), Rust = new Color(0.55f, 0.32f, 0.2f),
            Soil = new Color(0.4f, 0.29f, 0.21f), WetSoil = new Color(0.25f, 0.17f, 0.13f), Shoot = new Color(0.55f, 0.78f, 0.35f), Red = new Color(0.82f, 0.2f, 0.22f),
            White = new Color(0.95f, 0.94f, 0.9f), Salt = new Color(0.86f, 0.89f, 0.9f), Paint = new Color(0.42f, 0.58f, 0.62f), Straw = new Color(0.82f, 0.7f, 0.4f);

        public static readonly Color RawFish = new Color(0.52f, 0.62f, 0.7f), SaltedFish = new Color(0.93f, 0.93f, 0.9f),
            HalfDry = new Color(0.92f, 0.83f, 0.6f), DriedFish = new Color(0.93f, 0.64f, 0.2f);

        public static Color Of(LotGoods goods)
        {
            switch (goods)
            {
                case LotGoods.RawFish: return RawFish;
                case LotGoods.SaltedFish: return SaltedFish;
                case LotGoods.DriedFish: return DriedFish;
                case LotGoods.Egg: return White;
                case LotGoods.Radishes: return Red;
                case LotGoods.BrokenPot: return OldWood;
                default: return Wood;
            }
        }

        /// <summary>Changes whenever the thing should be drawn afresh, and only then.</summary>
        public static int Stage(Lot lot, LotThing thing)
        {
            int stage = (int)thing.Piece.Facing;
            switch (thing.Kind)
            {
                case LotKind.Brush: case LotKind.Boards: case LotKind.Junk: return stage + 4 * Left(thing);
                case LotKind.DryRack:
                    for (int i = 0; i < thing.HungCount; i++) stage = stage * 5 + 1 + Mathf.Min(3, lot.DrynessAt(thing, i) * 2 / Mathf.Max(1, lot.Def.DryEnough));
                    return stage * 8 + thing.HungCount;
                case LotKind.GardenBed:
                    return stage + 4 * (thing.Sown < 0 ? 0 : 1 + lot.GrownNights(thing)) + 64 * (lot.IsWatered(thing) ? 1 : 0) + (lot.IsRipe(thing) ? 128 : 0);
                case LotKind.HenPen: return stage + 4 * lot.Eggs(thing);
                default:
                    for (int i = 1; i < LotThing.Kinds; i++) stage = stage * 13 + thing.Held[i];
                    return thing.Kind == LotKind.SellTable ? stage * 31 + lot.PriceStep * 7 + Mathf.Min(6, lot.Tin) : stage;
            }
        }

        private const int Fifths = 5;
        /// <summary>How much of a heap is still there, in fifths.</summary>
        private static int Left(LotThing heap) => Mathf.CeilToInt(Fifths * (heap.Def.Strokes - heap.StrokesDone) / (float)heap.Def.Strokes);

        public static void Draw(LotShape s, Lot lot, LotThing thing)
        {
            float l = thing.Def.Length, d = thing.Def.Depth;
            switch (thing.Kind)
            {
                case LotKind.LampPost:
                    s.Box(0.42f, 0.42f, 0.58f, 0.58f, 0f, 2.3f, DarkWood); s.Box(0.32f, 0.32f, 0.68f, 0.68f, 2.3f, 2.65f, Straw); break;
                case LotKind.Brush: case LotKind.Boards: case LotKind.Junk: Heap(s, thing, l, d); break;
                case LotKind.Workbench:
                    Table(s, l, d, 0.85f, Wood);
                    s.Box(0.12f, 0.12f, 0.4f, 0.4f, 0.85f, 1.05f, Iron);
                    for (int i = 0; i < thing.CountAll(); i++) Pot(s, 0.62f + i * 0.62f, 0.2f, 0.85f, thing.Count(LotGoods.MendedPot) > i);
                    break;
                case LotKind.SaltTable:
                    Table(s, l, d, 0.8f, Paint);
                    s.Box(l - 0.42f, 0.14f, l - 0.1f, d - 0.14f, 0.8f, 1.02f, Salt);
                    int salted = thing.Count(LotGoods.SaltedFish), all = salted + thing.Count(LotGoods.RawFish);
                    for (int i = 0; i < all; i++) Fish(s, 0.1f + i % 4 * 0.36f, i < 4 ? 0.12f : 0.52f, 0.8f, i < salted ? SaltedFish : RawFish);
                    break;
                case LotKind.DryRack: Rack(s, lot, thing, l, d); break;
                case LotKind.PotStack:
                    s.Box(0.04f, 0.04f, l - 0.04f, d - 0.04f, 0f, 0.14f, OldWood, true);
                    for (int i = 0; i < thing.Count(LotGoods.MendedPot); i++) Pot(s, 0.14f + i % 2 * 0.85f, 0.2f, 0.14f + i / 2 * 0.42f, true);
                    break;
                case LotKind.GardenBed: Garden(s, lot, thing, l, d); break;
                case LotKind.HenPen: Pen(s, lot, thing, l, d); break;
                case LotKind.SellTable: Shop(s, lot, thing, l, d); break;
                case LotKind.FishTub:
                    s.Box(0.1f, 0.1f, l - 0.1f, d - 0.1f, 0f, 0.5f, Paint, true);
                    s.Box(0.18f, 0.18f, l - 0.18f, d - 0.18f, 0.5f, 0.5f, WetSoil);
                    for (int i = 0; i < Mathf.Min(8, thing.CountAll()); i++) Fish(s, 0.2f + i % 2 * 0.3f, 0.2f + i / 2 % 2 * 0.3f, 0.5f + i / 4 * 0.1f, RawFish);
                    break;
                case LotKind.StoreBox:
                    s.Box(0.08f, 0.1f, l - 0.08f, d - 0.1f, 0f, 0.55f, Wood, true);
                    int shown = 0;
                    for (int kind = 1; kind < LotThing.Kinds; kind++)
                        for (int i = 0; i < thing.Held[kind] && shown < 6; i++, shown++) Fish(s, 0.14f + shown % 2 * 0.36f, 0.16f + shown / 2 * 0.22f, 0.55f, Of((LotGoods)kind));
                    break;
            }
        }

        private static void Table(LotShape s, float l, float d, float high, Color colour)
        {
            const float Leg = 0.12f, In = 0.06f;
            for (int i = 0; i < 4; i++)
            {
                float a = (i & 1) == 0 ? In : l - In - Leg, b = (i & 2) == 0 ? In : d - In - Leg;
                s.Box(a, b, a + Leg, b + Leg, 0f, high - 0.1f, DarkWood);
            }
            s.Box(0.03f, 0.05f, l - 0.03f, d - 0.05f, high - 0.1f, high, colour, true);
        }

        private static void Fish(LotShape s, float along, float side, float high, Color colour) => s.Box(along, side, along + 0.26f, side + 0.34f, high, high + 0.09f, colour, true);

        private static void Pot(LotShape s, float along, float side, float high, bool mended)
        {
            s.Box(along, side, along + 0.72f, side + 0.6f, high, high + (mended ? 0.38f : 0.2f), mended ? Wood : OldWood, true);
            if (mended) s.Box(along + 0.16f, side + 0.14f, along + 0.56f, side + 0.46f, high + 0.38f, high + 0.38f, DarkWood);
        }

        private static void Rack(LotShape s, Lot lot, LotThing thing, float l, float d)
        {
            float mid = d * 0.5f;
            foreach (float end in new[] { 0.05f, l - 0.17f })
            {
                s.Box(end, 0.1f, end + 0.12f, 0.22f, 0f, 1.55f, Wood);
                s.Box(end, d - 0.22f, end + 0.12f, d - 0.1f, 0f, 1.55f, Wood);
            }
            float each = (l - 0.5f) / Mathf.Max(1, thing.Def.Holds);
            for (int i = 0; i < thing.HungCount; i++)
            {
                int dry = lot.DrynessAt(thing, i);
                Color colour = dry >= lot.Def.DryEnough ? DriedFish : dry > 0 ? HalfDry : SaltedFish;
                float a = 0.25f + each * (i + 0.5f);
                s.Box(a - each * 0.42f, mid - 0.16f, a + each * 0.42f, mid + 0.16f, 0.72f, 1.5f, colour, true);
            }
            s.Box(0.05f, mid - 0.05f, l - 0.05f, mid + 0.05f, 1.55f, 1.65f, Wood);
        }

        private static void Garden(LotShape s, Lot lot, LotThing thing, float l, float d)
        {
            s.Box(0.04f, 0.04f, l - 0.04f, d - 0.04f, 0f, 0.22f, Wood);
            s.Box(0.14f, 0.14f, l - 0.14f, d - 0.14f, 0.22f, 0.22f, thing.Sown >= 0 && lot.IsWatered(thing) ? WetSoil : Soil);
            if (thing.Sown < 0) return;
            int grown = lot.GrownNights(thing);
            bool ripe = lot.IsRipe(thing);
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 5; i++)
                {
                    float a = 0.3f + i * (l - 0.7f) / 4f, b = d * (0.28f + 0.4f * row), high = grown == 0 ? 0.03f : ripe ? 0.34f : 0.16f, half = grown == 0 ? 0.03f : ripe ? 0.12f : 0.06f;
                    if (ripe) s.Box(a - 0.08f, b - 0.08f, a + 0.08f, b + 0.08f, 0.22f, 0.34f, Red);
                    s.Box(a - half, b - half, a + half, b + half, ripe ? 0.34f : 0.22f, 0.22f + high + (ripe ? 0.1f : 0f), grown == 0 ? Straw : ripe ? Leaf : Shoot);
                }
        }

        private static void Pen(LotShape s, Lot lot, LotThing thing, float l, float d)
        {
            s.Box(0.05f, 0.05f, l - 0.05f, d - 0.05f, 0f, 0.02f, Straw);
            s.Box(0.12f, 0.12f, 0.95f, 0.95f, 0f, 0.75f, Paint, true);
            s.Box(0.35f, 0.9f, 0.7f, 0.96f, 0.05f, 0.45f, WetSoil);
            for (int i = 0; i <= 4; i++)
            {
                float a = 0.04f + i * (l - 0.14f) / 4f, b = 0.04f + i * (d - 0.14f) / 4f;
                s.Box(a, d - 0.1f, a + 0.06f, d - 0.04f, 0f, 0.5f, Wood);
                s.Box(l - 0.1f, b, l - 0.04f, b + 0.06f, 0f, 0.5f, Wood);
                s.Box(0.04f, b, 0.1f, b + 0.06f, 0f, 0.5f, Wood);
            }
            for (int i = 0; i < lot.Eggs(thing); i++) s.Box(1.15f + i * 0.24f, 0.32f, 1.31f + i * 0.24f, 0.5f, 0.02f, 0.18f, White);
        }

        private static void Shop(LotShape s, Lot lot, LotThing thing, float l, float d)
        {
            Table(s, l, d, 0.8f, Straw);
            int shown = 0;
            for (int kind = 1; kind < LotThing.Kinds; kind++)
                for (int i = 0; i < thing.Held[kind] && shown < 8; i++, shown++)
                    Fish(s, 0.1f + shown % 4 * 0.32f, shown < 4 ? 0.1f : 0.5f, 0.8f, Of((LotGoods)kind));
            // The tin, and coins standing out of it.
            s.Box(l - 0.42f, 0.55f, l - 0.16f, 0.81f, 0.8f, 1f, Iron);
            if (lot.Tin > 0) s.Box(l - 0.38f, 0.59f, l - 0.2f, 0.77f, 1f, 1.02f + 0.05f * Mathf.Min(6, lot.Tin), DriedFish, true);
            // One, two or three marks on the board: cheap, plain or dear.
            s.Box(l - 0.48f, 0.12f, l - 0.06f, 0.2f, 0.8f, 1.4f, DarkWood);
            for (int i = 0; i <= lot.PriceStep; i++) s.Box(l - 0.42f + i * 0.12f, 0.2f, l - 0.35f + i * 0.12f, 0.21f, 1f, 1.28f, White);
        }

        private static void Heap(LotShape s, LotThing thing, float l, float d)
        {
            int left = Left(thing), across = Mathf.RoundToInt(l) * 2, deep = Mathf.RoundToInt(d) * 2;
            for (int i = 0; i < across * deep; i++)
            {
                // The same heap always lies the same way: its place in the pile is all that is asked.
                int mixed = (i * 7 + thing.Id * 13) % 11;
                if (mixed * Fifths >= left * 11) continue;
                float a = (i % across + 0.5f) * 0.5f, b = (i / across + 0.5f) * 0.5f, high = 0.2f + mixed * 0.045f;
                if (thing.Kind == LotKind.Brush) s.Box(a - 0.23f, b - 0.23f, a + 0.23f, b + 0.23f, 0f, high * 1.3f, mixed % 3 == 0 ? DryLeaf : Leaf, true);
                else if (thing.Kind == LotKind.Junk) s.Box(a - 0.22f, b - 0.22f, a + 0.22f, b + 0.22f, 0f, high * 1.4f, mixed % 3 == 0 ? Rust : mixed % 3 == 1 ? Iron : OldWood, true);
                else s.Box(a - 0.24f, b - (mixed % 2 == 0 ? 0.24f : 0.1f), a + 0.24f, b + (mixed % 2 == 0 ? 0.1f : 0.24f), 0f, high, mixed % 2 == 0 ? OldWood : Wood, true);
            }
        }
    }
}
