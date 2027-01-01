using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>The worn track along a loop's riding line, once round and closed: how far along and across it a place is, and
    /// how wide it is there (wider at the bends). The paint, the edges and the mounds all read this one line.</summary>
    public sealed class DirtTrack : IGroundZoneSource
    {
        public struct Place
        {
            /// <summary>Metres from the start, the way it is ridden.</summary>
            public float Along;
            /// <summary>Metres off the middle; positive on the rider's left.</summary>
            public float Across;
            public float HalfWidth;
            public Vector2 Middle, Way;
            /// <summary>1 / the bend's radius there, positive bending left.</summary>
            public float Bend;
            public Vector2 Left => new Vector2(-Way.y, Way.x);
        }

        private const float StepMetres = 0.5f, SoftEdgeMetres = 0.5f;
        private const int BendReach = 3;         // steps either side a bend is measured over
        private const int WidenReach = 6;        // steps either side the width is evened out over

        private readonly Vector2[] _at, _way;
        private readonly float[] _half, _bend;
        private readonly float _step;

        public float LengthMetres { get; }
        public int Count => _at.Length;

        public DirtTrack(DirtLoopDef loop)
        {
            Vector2[] line = loop.RidingLine;
            if (line == null || line.Length < 4) throw new ArgumentException("[DirtTrack] '" + loop.name + "' has no riding line.");
            // The line runs on past the finish, over its own beginning: once round is up to where it comes back to the first point.
            int last = line.Length / 2;
            for (int i = last; i < line.Length; i++)
                if ((line[i] - line[0]).sqrMagnitude < (line[last] - line[0]).sqrMagnitude) last = i;
            float length = 0f;
            for (int i = 0; i < last; i++) length += (line[(i + 1) % last] - line[i]).magnitude;
            LengthMetres = length;
            int n = Mathf.Max(8, Mathf.RoundToInt(length / StepMetres));
            _step = length / n;
            _at = new Vector2[n]; _way = new Vector2[n]; _half = new float[n]; _bend = new float[n];
            int leg = 0;
            float from = 0f, legLength = (line[1 % last] - line[0]).magnitude;
            for (int i = 0; i < n; i++)
            {
                float along = i * _step;
                while (along > from + legLength && leg < last - 1)
                {
                    from += legLength;
                    leg++;
                    legLength = (line[(leg + 1) % last] - line[leg]).magnitude;
                }
                _at[i] = Vector2.Lerp(line[leg], line[(leg + 1) % last], legLength > 0f ? (along - from) / legLength : 0f);
            }
            for (int i = 0; i < n; i++) _way[i] = (_at[(i + 1) % n] - _at[(i + n - 1) % n]).normalized;
            var wide = new float[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 a = _way[(i + n - BendReach) % n], b = _way[(i + BendReach) % n];
                _bend[i] = Vector2.SignedAngle(a, b) * Mathf.Deg2Rad / (2 * BendReach * _step);
                wide[i] = Mathf.Lerp(loop.StraightHalfWidth, loop.BendHalfWidth, Mathf.Abs(_bend[i]) * loop.BendRadiusMetres);
                foreach (DirtLoopDef.Stretch stretch in loop.Stretches)
                    if (Mathf.Repeat(i * _step - stretch.FromMetres, length) <= stretch.ToMetres - stretch.FromMetres) wide[i] = stretch.HalfWidth;
            }
            for (int i = 0; i < n; i++)
            {
                float sum = 0f;
                for (int k = -WidenReach; k <= WidenReach; k++) sum += wide[(i + k + n) % n];
                _half[i] = sum / (2 * WidenReach + 1);
            }
        }

        public Place At(float along)
        {
            float step = Mathf.Repeat(along, LengthMetres) / _step;
            int i = Mathf.Min((int)step, _at.Length - 1), j = (i + 1) % _at.Length;
            float t = step - i;
            return new Place
            {
                Along = Mathf.Repeat(along, LengthMetres), Middle = Vector2.Lerp(_at[i], _at[j], t),
                Way = Vector2.Lerp(_way[i], _way[j], t).normalized, HalfWidth = Mathf.Lerp(_half[i], _half[j], t),
                Bend = Mathf.Lerp(_bend[i], _bend[j], t),
            };
        }

        /// <summary>The place on the track nearest to a point.</summary>
        public Place Near(Vector2 point)
        {
            int best = 0;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < _at.Length; i++)
            {
                float d = (_at[i] - point).sqrMagnitude;
                if (d < nearest) { nearest = d; best = i; }
            }
            float ahead = Vector2.Dot(point - _at[best], _way[best]);
            Place place = At((best * _step) + Mathf.Clamp(ahead, -_step, _step));
            place.Across = Vector2.Dot(point - place.Middle, place.Left);
            return place;
        }

        /// <summary>Dirt under the wheels, soft edge included. Nothing is planted there, so the plants' own ground has no answer.</summary>
        public bool TryGetZone(Vector2 worldPos, out string zone)
        {
            Place place = Near(worldPos);
            bool on = Mathf.Abs(place.Across) <= place.HalfWidth + SoftEdgeMetres && (worldPos - place.Middle).sqrMagnitude <= Mathf.Pow(place.HalfWidth + SoftEdgeMetres, 2f);
            zone = on ? "path" : null;
            return on;
        }

        /// <summary>How far on <paramref name="along"/> is from <paramref name="from"/>, the short way round; negative behind it.</summary>
        public float Ahead(float from, float along)
        {
            float d = Mathf.Repeat(along - from, LengthMetres);
            return d > LengthMetres * 0.5f ? d - LengthMetres : d;
        }
    }
}
