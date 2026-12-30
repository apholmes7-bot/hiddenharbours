using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>The cloth as she is drawn: one sheet, its seams, reef band and battens cut into it.</b> The art rig
    /// lays those as strips a little over the cloth and paints them after it. By depth that cannot hold: a
    /// strip and the coarser cloth under it follow the belly by different facets, so the cloth comes through
    /// and a seam breaks into dashes and wedges. Here every point is still the rig's own
    /// (<see cref="SailRigMath.ClothPoint"/>), but the rows and columns are cut at the edges of each strip, so
    /// a seam is a row of the cloth in the seam's paint and nothing lies over anything else.
    ///
    /// <para>The rows and columns are also finer than the rig's, so the belly turns gradually: a lamp aboard
    /// reads each face's direction, and a few large facets took it in separate patches. Both sides of a face
    /// share one diagonal, so neither shows through the other.</para>
    ///
    /// <para>What depends only on the rig is worked out once; laying it allocates nothing.</para>
    /// </summary>
    public sealed class SailSheet
    {
        const int Rows = 16, Columns = 12;   // whole multiples of the rig's 8 by 4, so its paint edges fall on a row
        const float Same = 1e-4f;

        readonly SailRigDef _rig;
        readonly float[] _s, _t, _chord, _bellyUp, _bellyAlong, _flogAlong;
        readonly int[] _paint;
        readonly Vector3[] _points;

        /// <summary>Faces laid, both sides counted.</summary>
        public int QuadCount => 2 * (_s.Length - 1) * (_t.Length - 1);

        public SailSheet(SailRigDef rig)
        {
            _rig = rig;
            var strips = new List<(float Low, float High, float From)>();
            foreach (float s in rig.SeamHeights) strips.Add((s - rig.SeamHalfHeight, s + rig.SeamHalfHeight, 0f));
            strips.Add((rig.ReefHeight - rig.ReefHalfHeight, rig.ReefHeight + rig.ReefHalfHeight, 0f));
            foreach (float s in rig.BattenHeights) strips.Add((s - rig.BattenHalfHeight, s + rig.BattenHalfHeight, rig.BattenInner));

            var up = new List<float>();
            foreach (var strip in strips) { up.Add(strip.Low); up.Add(strip.High); }
            for (int i = 0; i <= Rows; i++)
            {
                float s = (float)i / Rows;
                if (!strips.Exists(p => s > p.Low - Same && s < p.High + Same)) up.Add(s);
            }
            var along = new List<float>();
            for (int i = 0; i <= Columns; i++) along.Add((float)i / Columns);
            if (rig.BattenHeights.Length > 0 && !along.Exists(t => Mathf.Abs(t - rig.BattenInner) < Same)) along.Add(rig.BattenInner);
            up.Sort();
            along.Sort();
            _s = up.ToArray();
            _t = along.ToArray();

            _chord = new float[_s.Length];
            _bellyUp = new float[_s.Length];
            for (int i = 0; i < _s.Length; i++)
            {
                _chord[i] = SailRigMath.ChordAt(rig, _s[i]);
                _bellyUp[i] = SailRigMath.BellyUp(_s[i]);
            }
            _bellyAlong = new float[_t.Length];
            _flogAlong = new float[_t.Length];
            for (int j = 0; j < _t.Length; j++)
            {
                _bellyAlong[j] = SailRigMath.BellyAlong(_t[j]);
                _flogAlong[j] = Mathf.Sin(Mathf.PI * _t[j]);
            }
            _points = new Vector3[_s.Length * _t.Length];

            _paint = new int[(_s.Length - 1) * (_t.Length - 1)];
            for (int i = 0, at = 0; i < _s.Length - 1; i++)
                for (int j = 0; j < _t.Length - 1; j++, at++)
                {
                    float s = 0.5f * (_s[i] + _s[i + 1]), t = 0.5f * (_t[j] + _t[j + 1]);
                    int strip = strips.FindIndex(p => s > p.Low && s < p.High && t > p.From);
                    _paint[at] = strip < 0 ? SailRigMath.BakedClothQuad(s, t) : SailRigMath.BakedStripQuad(strip);
                }
        }

        /// <summary>The baked fitting's face whose paint face <paramref name="quad"/> of the sheet wears.</summary>
        public int PaintOf(int quad) => _paint[quad / 2] + quad % 2;

        /// <summary>Lay the sheet from corner <paramref name="at"/> on; lowered, it closes to a point.</summary>
        public void Lay(in SailPose p, float frame, Vector3[] vertices, Vector3[] normals, int at)
        {
            int columns = _t.Length;
            if (p.Hoist <= SailRigMath.SailUpAt)
            {
                var gooseneck = new Vector3(0f, _rig.MastY - _rig.GooseneckAft, _rig.GooseneckZ);
                for (int end = at + QuadCount * 4; at < end; at++) { vertices[at] = gooseneck; normals[at] = Vector3.forward; }
                return;
            }
            for (int i = 0, k = 0; i < _s.Length; i++)
                for (int j = 0; j < columns; j++, k++)
                    _points[k] = SailRigMath.ClothPoint(_rig, p, frame, _s[i], _t[j], _chord[i],
                                                        _bellyAlong[j] * _bellyUp[i], _flogAlong[j]);
            for (int i = 0; i < _s.Length - 1; i++)
                for (int j = 0; j < columns - 1; j++, at += 8)
                {
                    int k = i * columns + j;
                    Vector3 a = _points[k], b = _points[k + 1], c = _points[k + columns + 1], d = _points[k + columns];
                    Vector3 n = Vector3.Cross(c - a, d - b).normalized;
                    vertices[at] = a; vertices[at + 1] = b; vertices[at + 2] = c; vertices[at + 3] = d;
                    vertices[at + 4] = a; vertices[at + 5] = d; vertices[at + 6] = c; vertices[at + 7] = b;
                    normals[at] = normals[at + 1] = normals[at + 2] = normals[at + 3] = n;
                    normals[at + 4] = normals[at + 5] = normals[at + 6] = normals[at + 7] = -n;
                }
        }

        /// <summary>A new mesh of the drawn sail: the baked fitting's own faces but for the cloth, then this
        /// sheet, every face in the paint it was baked in. Its corners are laid by
        /// <see cref="SailRigMath.LayDrawn"/>.</summary>
        public Mesh BuildMesh(Mesh baked)
        {
            int kept = SailRigMath.FittingQuads, quads = kept + QuadCount;
            var bakedPaint = new List<Vector4>();
            baked.GetUVs(0, bakedPaint);
            var paint = new Vector4[quads * 4];
            for (int q = 0; q < quads; q++)
            {
                bool cloth = q >= kept;
                int from = cloth ? PaintOf(q - kept) : SailRigMath.BakedFittingQuad(_rig, q);
                for (int c = 0; c < 4; c++)
                {
                    Vector4 v = bakedPaint[from * 4 + c];
                    if (cloth) v.z = 0f;   // the strips' pull toward the camera: nothing lies under them now
                    paint[q * 4 + c] = v;
                }
            }
            var triangles = new int[quads * 6];
            for (int q = 0; q < quads; q++)
                for (int k = 0; k < 6; k++) triangles[q * 6 + k] = q * 4 + (k < 3 ? k : k == 3 ? 0 : k - 2);
            var mesh = new Mesh { name = baked.name + " (drawn)" };
            mesh.vertices = new Vector3[quads * 4];
            mesh.normals = new Vector3[quads * 4];
            mesh.SetUVs(0, paint);
            // Its shadow's shader reads a door leaf's mark here; unset, the paint would be read as one.
            mesh.SetUVs(1, new Vector2[quads * 4]);
            mesh.SetTriangles(triangles, 0, false);
            return mesh;
        }
    }
}
