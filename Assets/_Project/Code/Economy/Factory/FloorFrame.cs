using HiddenHarbours.Core.Placing;
using System;

namespace HiddenHarbours.Economy.Factory
{
    /// <summary>
    /// How one floor lies in the world: a spot, and one of eight headings an eighth of a turn apart. Inside it
    /// the squares never turn; a building, a lot or a shop at an angle is this and nothing else, so every rule
    /// about squares stays whole numbers. Only drawing, walking and the way a push goes ask it anything.
    ///
    /// <para>Heading 0 has the floor's rows coming towards the watcher; each step turns it clockwise. Depth is
    /// how much of a metre away from the watcher is seen: the game's pictures show about two thirds, and a wall
    /// on an eighth turn only lies along the squares when they are drawn by the same measure.</para>
    ///
    /// <para>The default value is a floor seen straight down and square on.</para>
    /// </summary>
    public readonly struct FloorFrame
    {
        public const int Headings = 8;

        private const float Slant = 0.70710678f;
        private static readonly float[] Cos = { 1f, Slant, 0f, -Slant, -1f, -Slant, 0f, Slant };
        private static readonly float[] Sin = { 0f, Slant, 1f, Slant, 0f, -Slant, -1f, -Slant };

        private readonly float _depth;
        public int Heading { get; }
        /// <summary>Where in the world the pivot lies, and which floor point the pivot is.</summary>
        public float WorldX { get; }
        public float WorldY { get; }
        public float PivotAcross { get; }
        public float PivotDown { get; }
        public float Depth => _depth == 0f ? 1f : _depth;
        private bool Plain => Heading == 0 && Depth == 1f;

        public FloorFrame(int heading, float depth, float worldX = 0f, float worldY = 0f, float pivotAcross = 0f, float pivotDown = 0f)
        {
            if (!(depth > 0f)) throw new ArgumentOutOfRangeException(nameof(depth));
            Heading = ((heading % Headings) + Headings) % Headings;
            _depth = depth; WorldX = worldX; WorldY = worldY; PivotAcross = pivotAcross; PivotDown = pivotDown;
        }

        /// <summary>How far east, and how far towards the watcher, one step across and one step down lead.</summary>
        public float East(float across, float down) => across * Cos[Heading] - down * Sin[Heading];
        public float South(float across, float down) => across * Sin[Heading] + down * Cos[Heading];

        public void ToWorld(float across, float down, out float x, out float y)
        {
            across -= PivotAcross; down -= PivotDown;
            x = WorldX + East(across, down);
            y = WorldY - South(across, down) * Depth;
        }

        public void ToFloor(float x, float y, out float across, out float down)
        {
            float east = x - WorldX, south = (WorldY - y) / Depth;
            across = PivotAcross + east * Cos[Heading] + south * Sin[Heading];
            down = PivotDown - east * Sin[Heading] + south * Cos[Heading];
        }

        /// <summary>A way on the screen (right, and down it) as a way on the floor, just as long.</summary>
        public void FromScreen(float right, float down, out float across, out float floorDown)
        {
            across = right; floorDown = down;
            if (Plain) return;
            float length = (float)Math.Sqrt(right * right + down * down);
            if (length < 0.0001f) return;
            float south = down / Depth;
            across = right * Cos[Heading] + south * Sin[Heading];
            floorDown = -right * Sin[Heading] + south * Cos[Heading];
            float scale = length / (float)Math.Sqrt(across * across + floorDown * floorDown);
            across *= scale; floorDown *= scale;
        }

        /// <summary>The other way about: a way on the floor as the screen shows it, just as long.</summary>
        public void ToScreen(float across, float floorDown, out float right, out float down)
        {
            right = across; down = floorDown;
            if (Plain) return;
            float length = (float)Math.Sqrt(across * across + floorDown * floorDown);
            if (length < 0.0001f) return;
            right = East(across, floorDown); down = South(across, floorDown) * Depth;
            float scale = length / (float)Math.Sqrt(right * right + down * down);
            right *= scale; down *= scale;
        }

        /// <summary>Floor metres covered by one metre of the screen this way.</summary>
        public float StretchAlong(float across, float down)
        {
            if (Depth == 1f) return 1f;
            float east = East(across, down), south = South(across, down), seen = south * Depth;
            float drawn = east * east + seen * seen;
            return drawn < 0.000001f ? 1f : (float)Math.Sqrt((east * east + south * south) / drawn);
        }

        /// <summary>
        /// Which of a picture's eight turns shows a piece with its arrow this way: 0 with the arrow away from
        /// the watcher, then clockwise. A straight floor asks for the even ones and a slanted floor for the odd.
        /// </summary>
        public int PictureFor(Facing arrow) => (2 + 2 * (int)arrow + Heading) % Headings;
    }

    /// <summary>A thing's place on its floor, in squares, for putting it before or behind another.</summary>
    public struct FloorBox
    {
        public float Left, Top, Right, Bottom;
        public FloorBox(float left, float top, float right, float bottom) { Left = left; Top = top; Right = right; Bottom = bottom; }
    }

    /// <summary>
    /// What to draw first on a floor at any heading. One number a thing is not enough once long things lie at a
    /// slant, so each pair is asked which of the two lies behind along the floor's own two axes.
    /// </summary>
    public sealed class FloorDepthOrder
    {
        private int[] _blockers = new int[64];
        private bool[] _behind = new bool[64 * 64];

        /// <summary>-1 when a lies behind b, 1 when in front, 0 when neither hides the other.</summary>
        public static int Compare(in FloorBox a, in FloorBox b, in FloorFrame frame)
        {
            const float Near = 0.001f;
            float east = frame.South(1f, 0f), down = frame.South(0f, 1f);
            int across = a.Right <= b.Left + Near ? -1 : b.Right <= a.Left + Near ? 1 : 0;
            int along = a.Bottom <= b.Top + Near ? -1 : b.Bottom <= a.Top + Near ? 1 : 0;
            int one = across * Math.Sign(east), two = along * Math.Sign(down);
            if (one * two < 0) return 0;
            if (one + two != 0) return Math.Sign(one + two);
            if (across != 0 || along != 0) return 0;   // side by side as the watcher sees it
            float gap = frame.South(a.Left + a.Right - b.Left - b.Right, a.Top + a.Bottom - b.Top - b.Bottom);
            return Math.Abs(gap) < Near ? 0 : Math.Sign(gap);
        }

        /// <summary>Fills order with the places of the boxes, farthest first.</summary>
        public void Sort(FloorBox[] boxes, int count, in FloorFrame frame, int[] order)
        {
            if (_blockers.Length < count) { _blockers = new int[count * 2]; _behind = new bool[count * count * 4]; }
            int wide = _blockers.Length;
            for (int i = 0; i < count; i++) _blockers[i] = 0;
            for (int i = 0; i < count; i++)
                for (int j = i + 1; j < count; j++)
                {
                    int way = Compare(boxes[i], boxes[j], frame);
                    _behind[i * wide + j] = way < 0;
                    _behind[j * wide + i] = way > 0;
                    if (way < 0) _blockers[j]++;
                    else if (way > 0) _blockers[i]++;
                }
            for (int placed = 0; placed < count; placed++)
            {
                int best = -1;
                float bestSouth = 0f;
                for (int i = 0; i < count; i++)
                {
                    if (_blockers[i] < 0) continue;
                    float south = frame.South(boxes[i].Left + boxes[i].Right, boxes[i].Top + boxes[i].Bottom);
                    bool better = best < 0 || (_blockers[i] == 0) != (_blockers[best] == 0)
                        ? best < 0 || _blockers[i] == 0 : south < bestSouth;
                    if (better) { best = i; bestSouth = south; }
                }
                order[placed] = best;
                _blockers[best] = -1;
                for (int j = 0; j < count; j++)
                    if (_behind[best * wide + j] && _blockers[j] > 0) _blockers[j]--;
            }
        }
    }
}
