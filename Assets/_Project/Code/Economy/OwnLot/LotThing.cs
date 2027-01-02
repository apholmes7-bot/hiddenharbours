using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.Economy.Factory;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>One thing standing on a lot. Its square and heading belong to the floor; the rest is here.</summary>
    public sealed class LotThing
    {
        internal const int Kinds = 20;

        public LotPieceDef Def { get; }
        public FactoryPiece Piece { get; }
        public int Id => Piece.Id;
        public LotKind Kind => Def.Kind;

        internal readonly int[] Held = new int[Kinds];
        /// <summary>When each thing on a rack was hung, oldest first.</summary>
        internal readonly long[] Hung;
        public int HungCount { get; internal set; }

        public int StrokesDone { get; internal set; }
        public LotStep Step => Def.CarriedAs == LotGoods.None || StrokesDone * 2 < Def.Strokes ? LotStep.Whole : StrokesDone < Def.Strokes ? LotStep.Half : LotStep.Loose;
        public bool IsLoose => Def.IsHeap && Step == LotStep.Loose;
        /// <summary>A camper: 0 as it was found, 1 washed, 2 painted.</summary>
        public int Tended { get; internal set; }
        /// <summary>A gate standing open.</summary>
        public bool Open { get; internal set; }
        /// <summary>What was sown last.</summary>
        public LotGoods Crop { get; internal set; } = LotGoods.Radishes;
        /// <summary>When a bed was sown; negative while it is bare.</summary>
        public long Sown { get; internal set; } = -1;
        public ulong WateredDays { get; internal set; }
        /// <summary>When a nest was last emptied, or built.</summary>
        public long Emptied { get; internal set; }

        /// <summary>What a save said of it that this build does not know. It is written back as it came.</summary>
        internal List<NamedCountDto> KeptGoods, KeptNumbers;
        internal List<NamedWordDto> KeptWords;
        internal string KeptId = "";

        internal LotThing(LotPieceDef def, FactoryPiece piece, long now)
        {
            Def = def; Piece = piece; Emptied = now;
            Hung = new long[def.Kind == LotKind.DryRack ? Math.Max(1, def.Holds) : 0];
        }

        public int Count(LotGoods goods) => Held[(int)goods];
        public long HungAt(int place) => Hung[place];

        public int CountAll()
        {
            int all = HungCount;
            for (int i = 1; i < Kinds; i++) all += Held[i];
            return all;
        }
    }
}
