using System;
using HiddenHarbours.Core.Placing;

namespace HiddenHarbours.Economy.OwnLot
{
    public enum GrassStage { Bare = 0, Sprout = 1, Thin = 2, Low = 3, Middle = 4, Tall = 5 }

    /// <summary>
    /// The rough grass of a lot, square by square. How high it stands is worked out from the night it was last
    /// cut, never counted up. Under a thing nothing grows, and where feet always go nothing ever does.
    /// </summary>
    public sealed class LotGrass
    {
        private const int NeverCut = -1;

        private readonly int _cols, _rows;
        private readonly int[] _nights, _cut;
        private readonly GrassStage[] _first;
        private readonly bool[] _hay, _mown, _covered, _trodden;

        public LotGrass(int cols, int rows, int[] nights)
        {
            if (nights == null || nights.Length != (int)GrassStage.Tall) throw new ArgumentException("Five steps from sprout to tall.", nameof(nights));
            _cols = cols; _rows = rows; _nights = nights;
            int size = cols * rows;
            _cut = new int[size]; _first = new GrassStage[size];
            _hay = new bool[size]; _mown = new bool[size]; _covered = new bool[size]; _trodden = new bool[size];
            for (int i = 0; i < size; i++)
            {
                _cut[i] = NeverCut;
                int mixed = Mixed(i % cols, i / cols) % 20;
                _first[i] = mixed < 13 ? GrassStage.Tall : mixed < 18 ? GrassStage.Middle : GrassStage.Low;
            }
        }

        /// <summary>The same number for the same square every time, so the ground does not repeat and never changes.</summary>
        public static int Mixed(int col, int row)
        {
            unchecked
            {
                uint x = (uint)col * 374761393u + (uint)row * 668265263u;
                x = (x ^ (x >> 13)) * 1274126177u;
                return (int)((x ^ (x >> 16)) & 0x7fffffff);
            }
        }

        private int IndexOf(FloorCell cell) => cell.Row * _cols + cell.Col;
        public bool Has(FloorCell cell) => cell.Col >= 0 && cell.Col < _cols && cell.Row >= 0 && cell.Row < _rows;

        public GrassStage At(FloorCell cell, int day)
        {
            int i = IndexOf(cell);
            if (_trodden[i] || _covered[i]) return GrassStage.Bare;
            if (_cut[i] == NeverCut) return _first[i];
            int since = day - _cut[i], stage = 0;
            while (stage < _nights.Length && since >= _nights[stage]) stage++;
            return (GrassStage)stage;
        }

        /// <summary>Cut grass still lying here.</summary>
        public bool HayAt(FloorCell cell) => _hay[IndexOf(cell)];
        /// <summary>Stubble rather than bare ground, as long as nothing has grown again.</summary>
        public bool IsMown(FloorCell cell) => _mown[IndexOf(cell)];
        public bool IsTrodden(FloorCell cell) => _trodden[IndexOf(cell)];

        internal void Tread(FloorCell cell) => _trodden[IndexOf(cell)] = true;

        internal bool Mow(FloorCell cell, int day)
        {
            GrassStage stood = Has(cell) ? At(cell, day) : GrassStage.Bare;
            if (stood < GrassStage.Low) return false;
            int i = IndexOf(cell);
            _hay[i] |= stood >= GrassStage.Middle;
            _mown[i] = true; _cut[i] = day;
            return true;
        }

        internal bool Gather(FloorCell cell)
        {
            if (!Has(cell) || !_hay[IndexOf(cell)]) return false;
            _hay[IndexOf(cell)] = false;
            return true;
        }

        /// <summary>Something stands here, or no longer does: whatever it stood on is gone.</summary>
        internal void Cover(FloorCell cell, bool covered, int day)
        {
            int i = IndexOf(cell);
            if (_covered[i] == covered) return;
            _covered[i] = covered; _hay[i] = false; _mown[i] = false; _cut[i] = day;
        }

        // ---- as text: how many squares wide, then square by square. "-" was never cut, otherwise the day it was cut, with h for
        // hay lying there and m for stubble; *4 says four of the same in a row. ----

        internal string Write()
        {
            var text = new System.Text.StringBuilder().Append(_cols);
            for (int i = 0; i < _cut.Length;)
            {
                string one = One(i);
                int many = 1;
                while (i + many < _cut.Length && One(i + many) == one) many++;
                text.Append(' ').Append(one);
                if (many > 1) text.Append('*').Append(many);
                i += many;
            }
            return text.ToString();
        }

        private string One(int i)
            => (_cut[i] == NeverCut ? "-" : _cut[i].ToString(System.Globalization.CultureInfo.InvariantCulture)) + (_hay[i] ? "h" : "") + (_mown[i] ? "m" : "");

        /// <summary>A square the text says nothing of, or nothing that can be read, stays as it is.</summary>
        internal void Read(string text, Func<FloorCell, bool> covered)
        {
            string[] words = (text ?? "").Split(' ');
            if (int.TryParse(words[0], out int wide) && wide > 0)
                for (int w = 1, at = 0; w < words.Length; w++)
                {
                    string one = words[w];
                    int star = one.IndexOf('*'), many = 1;
                    if (star >= 0) { if (!int.TryParse(one.Substring(star + 1), out many) || many < 1) many = 1; one = one.Substring(0, star); }
                    many = Math.Min(many, _cut.Length * 4);
                    bool mown = one.EndsWith("m"); if (mown) one = one.Substring(0, one.Length - 1);
                    bool hay = one.EndsWith("h"); if (hay) one = one.Substring(0, one.Length - 1);
                    int day = NeverCut;
                    bool reads = one == "-" || int.TryParse(one, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out day);
                    for (int k = 0; k < many; k++, at++)
                    {
                        var cell = new FloorCell(at % wide, at / wide);
                        if (!reads || !Has(cell)) continue;
                        int i = IndexOf(cell);
                        _cut[i] = one == "-" ? NeverCut : day; _hay[i] = hay; _mown[i] = mown;
                    }
                }
            for (int i = 0; i < _cut.Length; i++) _covered[i] = covered(new FloorCell(i % _cols, i / _cols));
        }

        internal long Number(FloorCell cell, int day) => (int)At(cell, day) + (HayAt(cell) ? 8 : 0) + (IsMown(cell) ? 16 : 0);
    }
}
