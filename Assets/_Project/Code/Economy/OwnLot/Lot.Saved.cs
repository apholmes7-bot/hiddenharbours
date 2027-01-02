using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>A load a read lot gives back to whoever keeps its loads: it lay in the open, was in his arms, or has no room any more.</summary>
    public readonly struct LotLoad
    {
        public readonly LotGoods Goods;
        public readonly int Count;
        public readonly LotPieceDef From;
        /// <summary>Squares from the corner.</summary>
        public readonly float Across, Down;
        /// <summary>The row it was read from, when that said more of it than goods and number: a colour, what is in it. Otherwise null.</summary>
        public readonly PlacedLoadDto Row;
        public LotLoad(LotGoods goods, int count, LotPieceDef from, float across, float down, PlacedLoadDto row = null)
        { Goods = goods; Count = count; From = from; Across = across; Down = down; Row = row; }
    }

    /// <summary>
    /// The lot as the save keeps it (v37, ADR 0073). Written: what was done and when. Worked out again: fog, how dry a fish is,
    /// how far a bed has grown, eggs, the height of the grass.
    /// </summary>
    public sealed partial class Lot
    {
        private const string BoardsIs = "boards", StrokesIs = "strokes_left", ClearedIs = "cleared", BuiltIs = "built", SownBedsIs = "sown_beds",
            PriceIs = "price_step", TinIs = "tin", TakenIs = "coins_taken", SoldIs = "sold_until", CoinsIs = "coins";
        private const string StrokesDoneIs = "strokes", TendedIs = "tended", OpenIs = "open", SownIs = "sown", WateredIs = "watered", EmptiedIs = "emptied",
            HungIs = "hung", CropIs = "crop", GivenBackIs = "given_back";
        private const int GivenBackLevel = -1;   // on no floor, so it is never taken for what is set down on its square later

        // What was read and is not understood here; it is written back as it came.
        private readonly List<PlacedThingDto> _keptThings = new List<PlacedThingDto>();
        private readonly List<PlacedLoadDto> _keptLoads = new List<PlacedLoadDto>();
        private readonly List<PlacedPatchDto> _keptPatches = new List<PlacedPatchDto>();
        private readonly List<NamedCountDto> _keptNumbers = new List<NamedCountDto>();
        private List<NamedWordDto> _keptWords = new List<NamedWordDto>();
        private long _lastId, _readAt;

        /// <summary>What the save said of the load in his arms besides its goods, or null.</summary>
        internal PlacedLoadDto CarriedRow { get; private set; }

        /// <summary>The loads the save had, for whoever shows them. Empty on a lot that was not read.</summary>
        public List<LotLoad> ReadLoads { get; } = new List<LotLoad>();
        /// <summary>Things that had no room any more when the lot was read: their boards and coins are his again.</summary>
        public List<LotPieceDef> HadNoRoom { get; } = new List<LotPieceDef>();

        /// <summary>A lot from its rows. What was in his arms is in them again (<see cref="Carrying"/>). A line that does not say it is
        /// laid out gives a lot as it was found, and what the line says stays with it. <paramref name="now"/> only matters to a thing
        /// that has no room any more: what grew or was laid in it until then is given back too.</summary>
        public static Lot Read(OwnLotDef def, PlacedGroundDto line, IReadOnlyList<PlacedThingDto> rows, ILotPurse purse = null, Func<int, bool> dampNight = null, long now = 0L)
            => new Lot(def, purse, dampNight, line ?? throw new ArgumentNullException(nameof(line)), rows ?? Array.Empty<PlacedThingDto>(), now);

        // ---- writing ----

        /// <summary>The lot's line, and its things into <paramref name="rows"/>. The loads that lie about are given by whoever shows them.</summary>
        public PlacedGroundDto Write(string ground, List<PlacedThingDto> rows, IEnumerable<LotLoad> lying = null)
        {
            var line = new PlacedGroundDto { Ground = ground, LaidOut = true, LastId = _lastId, LastTime = Now, Grass = Grass?.Write() ?? "" };
            line.Numbers.Add(new NamedCountDto(BoardsIs, Boards));
            line.Numbers.Add(new NamedCountDto(StrokesIs, StrokesLeft));
            Add(line.Numbers, ClearedIs, Cleared);
            Add(line.Numbers, BuiltIs, Built);
            Add(line.Numbers, SownBedsIs, _sownBeds);
            line.Numbers.Add(new NamedCountDto(PriceIs, PriceStep));
            Add(line.Numbers, TinIs, Tin);
            Add(line.Numbers, TakenIs, CoinsTaken);
            line.Numbers.Add(new NamedCountDto(SoldIs, _sold));
            if (_purse == null) line.Numbers.Add(new NamedCountDto(CoinsIs, _coins));
            line.Numbers.AddRange(_keptNumbers);
            line.Words.AddRange(_keptWords);

            foreach (LotPatch patch in _patches)
                line.Patches.Add(new PlacedPatchDto { Kind = patch.Def.Id, Col = patch.At.Col, Row = patch.At.Row, Facing = (int)patch.Facing, Day = patch.Day });
            line.Patches.AddRange(_keptPatches);

            if (Carrying != LotGoods.None)
                line.Loads.Add(Write(new LotLoad(Carrying, CarryCount, CarriedDef, 0f, 0f, CarriedRow), true));
            if (lying != null)
                foreach (LotLoad it in lying) line.Loads.Add(Write(it, false));
            line.Loads.AddRange(_keptLoads);

            // What belongs to the place first, then the rest: read back, they stand in the same order.
            foreach (LotThing thing in _things) if (BelongsHere(thing.Def)) rows.Add(Write(ground, thing));
            foreach (LotThing thing in _things) if (!BelongsHere(thing.Def)) rows.Add(Write(ground, thing));
            rows.AddRange(_keptThings);
            return line;
        }

        private static PlacedLoadDto Write(in LotLoad load, bool held)
        {
            var row = new PlacedLoadDto { Goods = LotNames.Of(load.Goods), Count = load.Count, From = load.From != null ? load.From.Id : "", Across = load.Across, Down = load.Down, Held = held };
            if (load.Row == null) return row;
            row.Level = load.Row.Level;
            row.Id = load.Row.Id;
            row.Inside.AddRange(load.Row.Inside);
            row.Numbers.AddRange(load.Row.Numbers);
            row.Words.AddRange(load.Row.Words);
            return row;
        }

        private static PlacedLoadDto SaysMore(PlacedLoadDto row)
            => row.Level != 0 || row.Id.Length > 0 || row.Inside.Count + row.Numbers.Count + row.Words.Count > 0 ? row : null;

        private static PlacedThingDto Write(string ground, LotThing thing)
        {
            var row = new PlacedThingDto { Ground = ground, Kind = thing.Def.Id, Id = thing.KeptId, Col = thing.Piece.At.Col, Row = thing.Piece.At.Row, Facing = (int)thing.Piece.Facing };
            for (int i = 1; i < LotThing.Kinds; i++) Add(row.Goods, LotNames.Of((LotGoods)i), thing.Held[i]);
            if (thing.KeptGoods != null) row.Goods.AddRange(thing.KeptGoods);
            Add(row.Numbers, StrokesDoneIs, thing.StrokesDone);
            Add(row.Numbers, TendedIs, thing.Tended);
            if (thing.Open) Add(row.Numbers, OpenIs, 1);
            if (thing.Kind == LotKind.GardenBed)
            {
                if (thing.Sown >= 0)
                {
                    row.Numbers.Add(new NamedCountDto(SownIs, thing.Sown));
                    Add(row.Numbers, WateredIs, unchecked((long)thing.WateredDays));
                }
                row.Words.Add(new NamedWordDto(CropIs, LotNames.Of(thing.Crop)));
            }
            if (thing.Kind == LotKind.HenPen) row.Numbers.Add(new NamedCountDto(EmptiedIs, thing.Emptied));
            for (int i = 0; i < thing.HungCount; i++) row.Numbers.Add(new NamedCountDto(HungIs, thing.Hung[i]));
            if (thing.KeptNumbers != null) row.Numbers.AddRange(thing.KeptNumbers);
            if (thing.KeptWords != null) row.Words.AddRange(thing.KeptWords);
            return row;
        }

        private static void Add(List<NamedCountDto> to, string name, long value) { if (value != 0) to.Add(new NamedCountDto(name, value)); }

        // ---- reading ----

        /// <summary>The camper, the lamp, the heaps: where they stand is the place's own affair, and only what was done to them is saved.</summary>
        private static bool BelongsHere(LotPieceDef def) => def.Fixed && def.Strokes == 0;

        private void ReadBack(PlacedGroundDto line, IReadOnlyList<PlacedThingDto> rows)
        {
            Now = _sold = Math.Max(0L, line.LastTime);
            _lastId = line.LastId;
            StrokesLeft = Def.StrokesADay;
            PriceStep = Math.Min(Def.FirstPrice, Def.PricePercents.Length - 1);
            _coins = Def.FirstCoins;
            foreach (NamedCountDto it in line.Numbers)
                switch (it.Name)
                {
                    case BoardsIs: Boards = Whole(it.Value); break;
                    case StrokesIs: StrokesLeft = Math.Min(Def.StrokesADay, Whole(it.Value)); break;
                    case ClearedIs: Cleared = Whole(it.Value); break;
                    case BuiltIs: Built = Whole(it.Value); break;
                    case SownBedsIs: _sownBeds = Whole(it.Value); break;
                    case PriceIs: PriceStep = Math.Min(Def.PricePercents.Length - 1, Whole(it.Value)); break;
                    case TinIs: Tin = Whole(it.Value); break;
                    case TakenIs: CoinsTaken = Whole(it.Value); break;
                    case SoldIs: _sold = Math.Max(0L, it.Value); break;
                    case CoinsIs when _purse == null: _coins = Whole(it.Value); break;
                    default: _keptNumbers.Add(it); break;
                }
            _keptWords = new List<NamedWordDto>(line.Words);

            var used = new bool[rows.Count];
            foreach (OwnLotDef.StartingPiece start in Def.Start)
            {
                if (!BelongsHere(start.Piece)) continue;
                var thing = new LotThing(start.Piece, Floor.Place(start.Piece.Spec, new FloorCell(start.Col, start.Row), start.Facing), Now);
                _things.Add(thing);
                for (int i = 0; i < rows.Count; i++)
                {
                    if (used[i] || rows[i].Kind != start.Piece.Id) continue;
                    used[i] = true;
                    Read(rows[i], thing);
                    break;
                }
            }
            ReadThings(rows, used);
            foreach (LotThing thing in _things) LetWalk(thing);

            foreach (PlacedPatchDto it in line.Patches)
            {
                LotPieceDef def = Def.FindPiece(it.Kind);
                if (def == null || it.Facing < 0 || it.Facing > 3 || !Floor.OnFloor(new FloorCell(it.Col, it.Row))) _keptPatches.Add(it);
                else _patches.Add(new LotPatch(def, new FloorCell(it.Col, it.Row), (Facing)it.Facing, it.Day));
            }
            if (Def.GrassNights.Length > 0)
            {
                Grass = new LotGrass(Def.Cols, Def.Rows, Def.GrassNights);
                foreach (UnityEngine.Vector2Int cell in Def.Trodden) Grass.Tread(new FloorCell(cell.x, cell.y));
                Grass.Read(line.Grass, cell => Floor.On(cell) != null);
            }
            ReadTheLoads(line);
        }

        private void ReadThings(IReadOnlyList<PlacedThingDto> rows, bool[] used)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                PlacedThingDto row = rows[i];
                if (used != null && used[i]) continue;
                LotPieceDef def = Def.FindPiece(row.Kind);
                if (def == null || BelongsHere(def) || row.Level != 0 || row.Facing < 0 || row.Facing > 3 || row.Numbers.Exists(n => n.Name == GivenBackIs)) { _keptThings.Add(row); continue; }
                var at = new FloorCell(row.Col, row.Row);
                if (Floor.HasGroundFor(def.Spec, at, (Facing)row.Facing))
                {
                    var thing = new LotThing(def, Floor.Place(def.Spec, at, (Facing)row.Facing), Now);
                    _things.Add(thing);
                    Read(row, thing);
                }
                else NoRoomFor(def, row);
            }
        }

        /// <summary>The line says something about the ground and not how it is laid out. It is as it was found, and all that was said stays.</summary>
        private void ReadBesides(PlacedGroundDto line, IReadOnlyList<PlacedThingDto> rows)
        {
            _lastId = line.LastId;
            _keptNumbers.AddRange(line.Numbers);
            _keptWords.AddRange(line.Words);
            _keptPatches.AddRange(line.Patches);
            ReadThings(rows, null);
            ReadTheLoads(line);
        }

        private void ReadTheLoads(PlacedGroundDto line)
        {
            foreach (PlacedLoadDto it in line.Loads)
            {
                LotPieceDef from = Def.FindPiece(it.From);
                if (!LotNames.TryRead(it.Goods, out LotGoods goods) || from == null && it.From.Length > 0) { _keptLoads.Add(it); continue; }
                if (it.Held && Carrying == LotGoods.None) TakeUp(goods, it.Count, from, SaysMore(it));
                else ReadLoads.Add(new LotLoad(goods, it.Count, from, it.Held ? Def.Doorstep.x + 0.5f : it.Across, it.Held ? Def.Doorstep.y + 0.5f : it.Down, SaysMore(it)));
            }
        }

        private void Read(PlacedThingDto row, LotThing thing)
        {
            thing.KeptId = row.Id;
            foreach (NamedCountDto it in row.Goods)
                if (LotNames.TryRead(it.Name, out LotGoods goods)) thing.Held[(int)goods] += Whole(it.Value);
                else (thing.KeptGoods ??= new List<NamedCountDto>()).Add(it);
            foreach (NamedCountDto it in row.Numbers)
                switch (it.Name)
                {
                    case StrokesDoneIs: thing.StrokesDone = thing.Def.Strokes > 0 ? Math.Min(thing.Def.Strokes, Whole(it.Value)) : Whole(it.Value); break;
                    case TendedIs: thing.Tended = Whole(it.Value); break;
                    case OpenIs when thing.Kind == LotKind.Gate: thing.Open = it.Value != 0 && thing.Piece != null && Floor.LetWalkOver(thing.Piece, true); break;
                    case SownIs: thing.Sown = it.Value; break;
                    case WateredIs: thing.WateredDays = unchecked((ulong)it.Value); break;
                    case EmptiedIs: thing.Emptied = it.Value; break;
                    case HungIs when thing.HungCount < thing.Hung.Length: thing.Hung[thing.HungCount++] = it.Value; break;
                    case HungIs: Spill(LotGoods.SaltedFish, 1); break;   // a smaller rack than it was
                    default: (thing.KeptNumbers ??= new List<NamedCountDto>()).Add(it); break;
                }
            foreach (NamedWordDto it in row.Words)
                if (it.Name == CropIs && LotNames.TryRead(it.Text, out LotGoods crop)) thing.Crop = crop;
                else (thing.KeptWords ??= new List<NamedWordDto>()).Add(it);
        }

        // The ground was laid out anew and something stands there now. He gets back what the thing cost and all that was in it, as it is
        // today; what this build does not understand of it stays in the file, marked, so that nothing is given back twice.
        private void NoRoomFor(LotPieceDef def, PlacedThingDto row)
        {
            long then = Now;
            Now = Math.Max(Now, _readAt);
            var gone = new LotThing(def, null, Now);
            Read(row, gone);
            HadNoRoom.Add(def);
            if (def.Strokes > 0)
            {
                // A heap: what it is carried away as, or what clearing it to the end would have turned up.
                if (def.CarriedAs != LotGoods.None) Spill(def.CarriedAs, def.CarriedCount, def);
                Boards += def.GivesBoards;
                Earn(def.GivesCoins);
                Spill(LotGoods.BrokenPot, def.GivesPots);
            }
            else
            {
                Boards += def.CostBoards;
                Earn(def.CostCoins);
            }
            int dry = DryCount(gone);
            Spill(LotGoods.DriedFish, dry);
            Spill(LotGoods.SaltedFish, gone.HungCount - dry);
            if (def.Kind == LotKind.HenPen) Spill(LotGoods.Egg, Eggs(gone));
            if (def.Kind == LotKind.GardenBed && IsRipe(gone)) Spill(gone.Crop, Def.BunchesABed);
            for (int i = 1; i < LotThing.Kinds; i++) Spill((LotGoods)i, gone.Held[i]);
            Now = then;

            if (gone.KeptGoods == null && gone.KeptNumbers == null && gone.KeptWords == null) return;
            var rest = new PlacedThingDto { Ground = row.Ground, Kind = row.Kind, Id = row.Id, Col = row.Col, Row = row.Row, Level = GivenBackLevel, Facing = row.Facing };
            if (gone.KeptGoods != null) rest.Goods.AddRange(gone.KeptGoods);
            if (gone.KeptNumbers != null) rest.Numbers.AddRange(gone.KeptNumbers);
            if (gone.KeptWords != null) rest.Words.AddRange(gone.KeptWords);
            rest.Numbers.Add(new NamedCountDto(GivenBackIs, 1));
            _keptThings.Add(rest);
        }

        private void Spill(LotGoods goods, int count, LotPieceDef from = null)
        {
            if (goods == LotGoods.None || count <= 0) return;
            float across = Def.Doorstep.x + 0.5f, down = Def.Doorstep.y + 0.5f;
            for (int i = 0; from == null && i < ReadLoads.Count; i++)
                if (ReadLoads[i].Goods == goods && ReadLoads[i].From == null && ReadLoads[i].Row == null) { ReadLoads[i] = new LotLoad(goods, ReadLoads[i].Count + count, null, across, down); return; }
            ReadLoads.Add(new LotLoad(goods, count, from, across, down));
        }

        private static int Whole(long value) => (int)Math.Max(0L, Math.Min(int.MaxValue, value));
    }

    /// <summary>The goods by the names the save knows them by. Never changed once used; a new kind gets a new name.</summary>
    public static class LotNames
    {
        private static readonly string[] Names =
        {
            "", "raw_fish", "salted_fish", "dried_fish", "eggs", "radishes", "broken_pot", "mended_pot", "brushwood", "stump", "stones", "planks",
            "net", "barrel", "hay", "potatoes", "carrots", "cabbages", "firewood", "mended_net",
        };

        public static string Of(LotGoods goods) => Names[(int)goods];

        public static bool TryRead(string name, out LotGoods goods)
        {
            int at = string.IsNullOrEmpty(name) ? -1 : Array.IndexOf(Names, name);
            goods = at > 0 ? (LotGoods)at : LotGoods.None;
            return at > 0;
        }
    }
}
