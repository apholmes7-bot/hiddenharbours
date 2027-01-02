using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>The line the water draws round one hull</b>: how far her side stands out at each point of her length, at her own
    /// waterline and a little above and below it, cut out of her own mesh. Kept per mesh; read a few triangles at a time,
    /// so a boat coming into the picture costs no frame. A hull with no readable mesh has none and is taken as an egg.
    /// A picture only.
    /// </summary>
    internal sealed class HullWaterline
    {
        private const int Stations = 96, Heights = 19, Own = 4;   // Own: the one at her own line
        private const float HeightStep = 0.1f, Narrowest = 0.2f, OverTheRail = 0.8f;   // OverTheRail: her sides never draw in by so much in one step; there they end

        /// <summary>An egg one long and one wide either way: rounded ahead of amidships, square in the quarters.</summary>
        public static readonly HullWaterline Egg = MakeAnEgg();

        private static readonly Dictionary<Mesh, HullWaterline> Kept = new Dictionary<Mesh, HullWaterline>();

        private readonly float[] _half = new float[Stations * Heights];
        private readonly float[] _rail = new float[Stations];
        private readonly float _least, _most, _draft;
        private readonly Mesh _mesh;
        private int _next;

        /// <summary>Read to the end: only then can she be struck.</summary>
        public bool Known { get; private set; }
        /// <summary>Where the line ends, from amidships: her transom (below zero) and her stem.</summary>
        public float Aft { get; private set; }
        public float Fore { get; private set; }

        /// <summary>The line of a hull that floats this deep in her own metres; null where her mesh cannot be read.</summary>
        public static HullWaterline Of(Mesh mesh, float draft)
        {
            if (mesh == null || !mesh.isReadable || draft <= 0f) return null;
            if (Kept.TryGetValue(mesh, out HullWaterline line) && line._draft == draft) return line;
            return Kept[mesh] = new HullWaterline(mesh, draft);
        }

        private HullWaterline(Mesh mesh, float draft)
        {
            _mesh = mesh;
            _draft = draft;
            _least = mesh.bounds.min.y;
            _most = mesh.bounds.max.y;
        }

        private HullWaterline() { _least = -1f; _most = 1f; for (int i = 0; i < Stations; i++) _rail[i] = float.MaxValue; }

        private static HullWaterline MakeAnEgg()
        {
            var egg = new HullWaterline { Known = true, Aft = -1f, Fore = 1f };
            for (int k = 0; k < Heights; k++)
                for (int i = 0; i < Stations; i++)
                {
                    float y = i / (Stations - 1f) * 2f - 1f, y2 = y * y;
                    egg._half[k * Stations + i] = y < 0f ? Mathf.Pow(Mathf.Max(0f, 1f - y2 * y2), 0.25f) : Mathf.Sqrt(Mathf.Max(0f, 1f - y2));
                }
            return egg;
        }

        /// <summary>Half her width at a point of her length, the water standing so many metres higher on her than at rest.</summary>
        public float Half(float y, float higher)
        {
            float s = Mathf.Clamp01((y - _least) / (_most - _least)) * (Stations - 1), h = Mathf.Clamp(higher / HeightStep + Own, 0f, Heights - 1f);
            int i = Mathf.Min(Stations - 2, (int)s), k = Mathf.Min(Heights - 2, (int)h);
            float under = Mathf.Lerp(_half[k * Stations + i], _half[k * Stations + i + 1], s - i),
                  over = Mathf.Lerp(_half[(k + 1) * Stations + i], _half[(k + 1) * Stations + i + 1], s - i);
            return Mathf.Lerp(under, over, h - k);
        }

        /// <summary>How high above her own line her side ends at a point of her length: the sea standing higher goes over her.
        /// Beyond what is read of her, no end.</summary>
        public float Rail(float y)
        {
            float s = Mathf.Clamp01((y - _least) / (_most - _least)) * (Stations - 1);
            int i = Mathf.Min(Stations - 2, (int)s);
            return Mathf.Min(_rail[i], _rail[i + 1]);
        }

        /// <summary>The lowest her side stands anywhere: where a house grows out of her side, that is as high as she is without it.</summary>
        public float Sheer { get; private set; } = float.MaxValue;

        /// <summary>As far up as she is read.</summary>
        public const float ReadUpTo = (Heights - 1 - Own) * HeightStep;

        /// <summary>Reads on, so many triangles of her at most. Answers how many it read.</summary>
        public int ReadOn(int most)
        {
            if (Known || _mesh == null) return 0;
            int read = 0;
            using (Mesh.MeshDataArray all = Mesh.AcquireReadOnlyMeshData(_mesh))
            {
                Mesh.MeshData data = all[0];
                int stream = data.GetVertexAttributeStream(VertexAttribute.Position), stride = data.GetVertexBufferStride(stream),
                    offset = data.GetVertexAttributeOffset(VertexAttribute.Position);
                NativeArray<byte> points = data.GetVertexData<byte>(stream);
                bool shorts = data.indexFormat == IndexFormat.UInt16;
                NativeArray<ushort> small = shorts ? data.GetIndexData<ushort>() : default;
                NativeArray<uint> large = shorts ? default : data.GetIndexData<uint>();
                int count = (shorts ? small.Length : large.Length) / 3;
                for (; _next < count && read < most; _next++, read++)
                {
                    int t = _next * 3;
                    Vector3 a = points.ReinterpretLoad<Vector3>(offset + stride * (shorts ? small[t] : (int)large[t])),
                            b = points.ReinterpretLoad<Vector3>(offset + stride * (shorts ? small[t + 1] : (int)large[t + 1])),
                            c = points.ReinterpretLoad<Vector3>(offset + stride * (shorts ? small[t + 2] : (int)large[t + 2]));
                    float low = (Mathf.Min(a.z, Mathf.Min(b.z, c.z)) - _draft) / HeightStep + Own, high = (Mathf.Max(a.z, Mathf.Max(b.z, c.z)) - _draft) / HeightStep + Own;
                    for (int k = Mathf.Max(0, Mathf.FloorToInt(low)); k < Heights && k <= high + 1f; k++) CutBy(_draft + (k - Own) * HeightStep, k, a, b, c);
                }
                if (_next >= count) Finish();
            }
            return read;
        }

        private void CutBy(float z, int k, Vector3 a, Vector3 b, Vector3 c)
        {
            if ((a.z < z) == (b.z < z) && (b.z < z) == (c.z < z)) return;
            Vector2 one = default, two = default;
            int n = 0;
            Side(a, b, z, ref one, ref two, ref n);
            Side(b, c, z, ref one, ref two, ref n);
            Side(c, a, z, ref one, ref two, ref n);
            if (n < 2) return;
            if (one.y > two.y) { Vector2 swap = one; one = two; two = swap; }
            float step = (_most - _least) / (Stations - 1);
            int from = Mathf.Max(0, Mathf.CeilToInt((one.y - _least) / step)), to = Mathf.Min(Stations - 1, Mathf.FloorToInt((two.y - _least) / step));
            for (int i = from; i <= to; i++)
            {
                float x = two.y - one.y < 1e-5f ? Mathf.Max(Mathf.Abs(one.x), Mathf.Abs(two.x)) : Mathf.Abs(Mathf.Lerp(one.x, two.x, (_least + i * step - one.y) / (two.y - one.y)));
                if (x > _half[k * Stations + i]) _half[k * Stations + i] = x;
            }
        }

        private static void Side(Vector3 p, Vector3 q, float z, ref Vector2 one, ref Vector2 two, ref int n)
        {
            if ((p.z < z) == (q.z < z)) return;
            Vector2 at = Vector2.Lerp(new Vector2(p.x, p.y), new Vector2(q.x, q.y), (z - p.z) / (q.z - p.z));
            if (n++ == 0) one = at; else two = at;
        }

        /// <summary>Her ends: aft where she is still a hull and not a rudder, forward where her sides meet.</summary>
        private void Finish()
        {
            Known = true;
            float widest = 0f;
            for (int i = 0; i < Stations; i++) widest = Mathf.Max(widest, _half[Own * Stations + i]);
            float step = (_most - _least) / (Stations - 1);
            int aft = 0, fore = Stations - 1;
            while (aft < Stations - 1 && _half[Own * Stations + aft] < Narrowest * widest) aft++;
            while (fore > 0 && _half[Own * Stations + fore] <= 0.02f) fore--;
            Aft = _least + aft * step;
            Fore = _least + fore * step;
            for (int i = 0; i < Stations; i++)
            {
                _rail[i] = float.MaxValue;
                for (int k = 1; k < Heights; k++)
                {
                    float under = _half[(k - 1) * Stations + i];
                    if (under <= 0.02f || _half[k * Stations + i] >= OverTheRail * under) continue;
                    _rail[i] = (k - 0.5f - Own) * HeightStep;
                    for (int over = k; over < Heights; over++) _half[over * Stations + i] = under;   // from there up, as wide as she ends
                    break;
                }
                if (i > aft && i < fore) Sheer = Mathf.Min(Sheer, _rail[i]);
            }
        }
    }
}
