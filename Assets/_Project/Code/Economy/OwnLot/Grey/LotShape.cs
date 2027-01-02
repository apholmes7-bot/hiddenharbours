using System.Collections.Generic;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Core;
using HiddenHarbours.Economy.Factory;
using UnityEngine;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>
    /// Builds one plain shape out of upright boxes standing on a floor's squares, seen from the game's own
    /// camera height. The same call draws a straight floor and a slanted one: the frame alone decides which
    /// sides of a box can be seen.
    /// </summary>
    internal sealed class LotShape
    {
        private struct Block { public FloorBox On; public float From, To; public Color Colour; public bool Rim; }

        private readonly List<Block> _blocks = new List<Block>();
        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly List<Color> _colours = new List<Color>();
        private readonly List<int> _corners = new List<int>();
        private FloorFrame _frame;
        private Facing _facing;
        private float _length, _depth;

        public void Begin(in FloorFrame frame, Facing facing, int length, int depth)
        {
            _blocks.Clear();
            _frame = frame; _facing = facing; _length = length; _depth = depth;
        }

        /// <summary>A box in the piece's own squares: along its arrow, and to the arrow's right.</summary>
        public void Box(float along0, float side0, float along1, float side1, float from, float to, Color colour, bool rim = false)
        {
            Place(along0, side0, out float a0, out float d0);
            Place(along1, side1, out float a1, out float d1);
            _blocks.Add(new Block
            {
                On = new FloorBox(Mathf.Min(a0, a1), Mathf.Min(d0, d1), Mathf.Max(a0, a1), Mathf.Max(d0, d1)),
                From = from, To = to, Colour = colour, Rim = rim
            });
        }

        private void Place(float along, float side, out float across, out float down)
        {
            switch (_facing)
            {
                case Facing.Right: across = along; down = side; break;
                case Facing.Down: across = _depth - side; down = along; break;
                case Facing.Left: across = _length - along; down = _depth - side; break;
                default: across = side; down = _length - along; break;
            }
        }

        public void Finish(Mesh mesh)
        {
            _points.Clear(); _colours.Clear(); _corners.Clear();
            // Few blocks a shape, so the plain way of putting them in order is quick enough.
            for (int done = 0; done < _blocks.Count; done++)
            {
                int best = done;
                for (int i = done + 1; i < _blocks.Count; i++) if (Before(_blocks[i], _blocks[best])) best = i;
                Block chosen = _blocks[best];
                _blocks.RemoveAt(best);
                _blocks.Insert(done, chosen);
                Emit(chosen);
            }
            mesh.Clear();
            mesh.SetVertices(_points);
            mesh.SetColors(_colours);
            mesh.SetTriangles(_corners, 0);
            mesh.RecalculateBounds();
        }

        private bool Before(in Block a, in Block b)
        {
            if (a.To <= b.From + 0.001f) return true;
            if (b.To <= a.From + 0.001f) return false;
            return FloorDepthOrder.Compare(a.On, b.On, _frame) < 0;
        }

        private void Emit(in Block b)
        {
            FloorBox on = b.On;
            if (b.To > b.From + 0.001f)
            {
                Side(on.Left, on.Bottom, on.Right, on.Bottom, 0f, 1f, b);
                Side(on.Right, on.Top, on.Left, on.Top, 0f, -1f, b);
                Side(on.Right, on.Bottom, on.Right, on.Top, 1f, 0f, b);
                Side(on.Left, on.Top, on.Left, on.Bottom, -1f, 0f, b);
            }
            if (!b.Rim) { Top(on, b.To, b.Colour); return; }
            const float Edge = 0.05f;
            Top(on, b.To, Shade(b.Colour, 0.72f));
            Top(new FloorBox(on.Left + Edge, on.Top + Edge, on.Right - Edge, on.Bottom - Edge), b.To, b.Colour);
        }

        private static Color Shade(Color colour, float by) => new Color(colour.r * by, colour.g * by, colour.b * by, colour.a);

        private void Side(float a0, float d0, float a1, float d1, float outAcross, float outDown, in Block b)
        {
            if (_frame.South(outAcross, outDown) < 0.01f) return;   // faces away
            Color colour = Shade(b.Colour, 0.66f - 0.14f * _frame.East(outAcross, outDown));   // light from the left
            Quad(Point(a0, d0, b.To), Point(a1, d1, b.To), Point(a1, d1, b.From), Point(a0, d0, b.From), colour);
        }

        private void Top(FloorBox on, float high, Color colour)
            => Quad(Point(on.Left, on.Top, high), Point(on.Right, on.Top, high), Point(on.Right, on.Bottom, high), Point(on.Left, on.Bottom, high), colour);

        private Vector3 Point(float across, float down, float high)
            => new Vector3(_frame.East(across, down), -_frame.South(across, down) * _frame.Depth + high * IsoGround.HeightScale, 0f);

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colour)
        {
            int first = _points.Count;
            // A mesh keeps its colours as they are; pictures and words are turned to the project's light by themselves.
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) colour = colour.linear;
            _points.Add(a); _points.Add(b); _points.Add(c); _points.Add(d);
            for (int i = 0; i < 4; i++) _colours.Add(colour);
            _corners.Add(first); _corners.Add(first + 1); _corners.Add(first + 2);
            _corners.Add(first); _corners.Add(first + 2); _corners.Add(first + 3);
        }
    }
}
