using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.Art
{
    // The plants somebody is in, or has just left, are drawn by the shader that knows how to give, on a mesh fine
    // enough to stir at one end only. All others keep their plain mesh and the plain shader, so a field nobody walks
    // in costs what it did before. The change happens well before anything moves, and with nothing moving
    // both draw the same picture.
    public sealed partial class PlantField
    {
        const string GiveKeyword = "_PLANT_GIVE";
        const float NearMargin = 0.75f, NearStep = 0.5f, NearSeconds = 0.25f;
        const int PlainVertices = 18, PlainIndices = 48; // one column of eight strips: a plant nobody is near

        sealed class Chunk
        {
            public GameObject Go;
            public Mesh Mesh;
            public MeshRenderer Renderer;
            public List<Site> Sites;
            public bool Under;
            public bool[] Taken;    // lying chunks only: which of its plants the near mesh draws instead
            public NearDraw Near;
        }
        sealed class NearDraw { public Mesh Mesh; public MeshRenderer Renderer; }

        readonly HashSet<Site> _nearSites = new HashSet<Site>(), _nearNow = new HashSet<Site>();
        readonly List<Site> _settled = new List<Site>();
        readonly HashSet<Chunk> _touched = new HashSet<Chunk>();
        readonly HashSet<ShadowChunk> _touchedShadows = new HashSet<ShadowChunk>();
        readonly Stack<NearDraw> _spareNear = new Stack<NearDraw>();
        readonly List<(PlantMover who, Vector2 at)> _nearAsked = new List<(PlantMover, Vector2)>();
        readonly List<Rect> _boxes = new List<Rect>();
        static readonly List<Vector3> s_vertices = new List<Vector3>(), s_uv = new List<Vector3>();
        static readonly List<Vector4> s_roots = new List<Vector4>();
        static readonly List<int> s_triangles = new List<int>();
        static readonly ushort[] s_short = new ushort[PlainIndices];
        static readonly uint[] s_long = new uint[PlainIndices];
        static MaterialPropertyBlock s_block;
        Material _nearMaterial, _nearShadowMaterial;
        float _nearAgain;

        /// <summary>Chunks drawn by the giving shader now.</summary>
        public int NearChunkCount { get { int n = 0; foreach (var c in _chunks.Values) if (c.Near != null) n++; return n; } }

        Material NearMaterial
        {
            get
            {
                if (_nearMaterial == null || _nearMaterial.shader != Material.shader)
                {
                    Scrap(_nearMaterial);
                    _nearMaterial = new Material(Material) { name = Material.name + " (near)", hideFlags = HideFlags.DontSave };
                    _nearMaterial.EnableKeyword(GiveKeyword);
                }
                return _nearMaterial;
            }
        }

        // Which plants are near enough to be stirred; asked again when somebody has moved half a metre, and now and
        // then for the growth that has settled behind them.
        void MarkNear(List<PlantMover> movers, float now)
        {
            if (Give != null && Asked(movers) && now < _nearAgain && now >= _nearAgain - NearSeconds) { Redraw(); return; }
            _nearAgain = now + NearSeconds;
            _nearAsked.Clear(); _nearNow.Clear();
            if (Give != null)
                foreach (var m in movers)
                {
                    _nearAsked.Add((m, m.Body.Foot));
                    _boxes.Clear(); m.Stirred(_boxes, now, Give, NearMargin);
                    foreach (var box in _boxes)
                        for (int y = Cell(box.yMin); y <= Cell(box.yMax); y++)
                            for (int x = Cell(box.xMin); x <= Cell(box.xMax); x++)
                            {
                                if (!_index.TryGetValue((x, y), out var sites)) continue;
                                foreach (var s in sites)
                                    if (s.X >= box.xMin && s.X <= box.xMax && s.Y >= box.yMin && s.Y <= box.yMax) _nearNow.Add(s);
                            }
                }
            _settled.Clear();
            foreach (var s in _nearSites) if (!_nearNow.Contains(s)) _settled.Add(s);
            foreach (var s in _settled) { _nearSites.Remove(s); Mark(s, false); }
            foreach (var s in _nearNow) if (_nearSites.Add(s)) Mark(s, true);
            Redraw();
        }

        static int Cell(float at) => Mathf.FloorToInt(at / IndexCell);

        bool Asked(List<PlantMover> movers)
        {
            if (movers.Count != _nearAsked.Count) return false;
            for (int i = 0; i < movers.Count; i++)
                if (movers[i] != _nearAsked[i].who || (movers[i].Body.Foot - _nearAsked[i].at).sqrMagnitude > NearStep * NearStep) return false;
            return true;
        }

        void Mark(Site s, bool near)
        {
            s.Near = near;
            if (s.Chunk != null) _touched.Add(s.Chunk);
            if (s.CastsSun && _shadowChunks.TryGetValue(ShadowKey(s), out var shadow)) _touchedShadows.Add(shadow);
        }

        void Redraw()
        {
            if (_touched.Count > 0) { foreach (var c in _touched) DrawNear(c); _touched.Clear(); }
            if (_touchedShadows.Count == 0) return;
            foreach (var c in _touchedShadows) ShadeNear(c);
            _touchedShadows.Clear();
        }

        void DrawNear(Chunk c)
        {
            if (c.Go == null) return;
            var first = c.Sites[0];
            int near = 0;
            if (first.Order != SubmergedOrder) foreach (var s in c.Sites) if (s.Near) near++;
            // Growth under the hulls is one long chunk down the island: only the plants near are taken out of it.
            bool lying = first.Order == SortingBands.UnderHulls;
            if (lying) Take(c, near > 0);
            else c.Renderer.enabled = near == 0;
            if (near == 0) { PlainAgain(c); return; }
            if (!lying && c.Near != null) return; // the whole chunk is in it already

            s_vertices.Clear(); s_uv.Clear(); s_roots.Clear(); s_triangles.Clear();
            var page = first.Pages[first.Cell.Page];
            foreach (var s in c.Sites) if (!lying || s.Near) AddSite(s, page.Albedo, ColumnsOf(s), s_vertices, s_uv, null, s_roots, s_triangles);
            if (c.Near == null) c.Near = NearFor(c, first);
            var mesh = c.Near.Mesh;
            mesh.Clear();
            mesh.indexFormat = s_vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(s_vertices); mesh.SetUVs(0, s_uv); mesh.SetUVs(1, s_roots); mesh.SetTriangles(s_triangles, 0);
            var bounds = mesh.bounds; bounds.Expand(WindMargin * 2); mesh.bounds = bounds;
        }

        NearDraw NearFor(Chunk c, Site first)
        {
            NearDraw near = null;
            while (near == null && _spareNear.Count > 0) { near = _spareNear.Pop(); if (near.Renderer == null) { Scrap(near.Mesh); near = null; } }
            if (near == null)
            {
                near = new NearDraw { Mesh = new Mesh { name = "PlantChunkNear", hideFlags = HideFlags.DontSave } };
                near.Mesh.MarkDynamic();
                near.Renderer = Part(near.Mesh, c.Go.transform, 1);
                near.Renderer.name = "PlantChunkNear";
            }
            // In the chunk's own sorting group, after what is left of it.
            near.Renderer.transform.SetParent(c.Go.transform, false);
            near.Renderer.sharedMaterial = NearMaterial;
            near.Renderer.renderingLayerMask = c.Renderer.renderingLayerMask;
            s_block ??= new MaterialPropertyBlock();
            s_block.Clear(); WriteChunk(s_block, first); WriteGive(s_block, first, 0f, 0);
            near.Renderer.SetPropertyBlock(s_block);
            near.Renderer.gameObject.SetActive(true);
            if (c.Under) ListUnderWater(near.Renderer);
            return near;
        }

        void PlainAgain(Chunk c)
        {
            if (c.Near == null) return;
            var near = c.Near; c.Near = null;
            if (near.Renderer == null) { Scrap(near.Mesh); return; }
            if (c.Under) UnderWaterRegistry.Unregister(near.Renderer);
            near.Renderer.gameObject.SetActive(false);
            near.Renderer.transform.SetParent(transform, false);
            _spareNear.Push(near);
        }

        // The chunk itself goes, and its near part with it (a child cannot be moved while its parent is switched off).
        static void DropNear(Chunk c)
        {
            if (c.Near == null) return;
            if (c.Under && c.Near.Renderer != null) UnderWaterRegistry.Unregister(c.Near.Renderer);
            Scrap(c.Near.Mesh); c.Near = null;
        }

        // Fold the plants the near mesh draws out of the plain one, and unfold the others: 48 numbers a plant.
        static void Take(Chunk c, bool any)
        {
            if (c.Taken == null) { if (!any) return; c.Taken = new bool[c.Sites.Count]; }
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontResetBoneBounds;
            bool wide = c.Mesh.indexFormat == IndexFormat.UInt32;
            for (int i = 0; i < c.Taken.Length; i++)
            {
                bool take = c.Sites[i].Near;
                if (take == c.Taken[i]) continue;
                c.Taken[i] = take;
                for (int k = 0; k < PlainIndices; k++)
                {
                    int at = i * PlainVertices + (take ? 0 : PlainIndex(k));
                    if (wide) s_long[k] = (uint)at; else s_short[k] = (ushort)at;
                }
                if (wide) c.Mesh.SetIndexBufferData(s_long, 0, i * PlainIndices, PlainIndices, quiet);
                else c.Mesh.SetIndexBufferData(s_short, 0, i * PlainIndices, PlainIndices, quiet);
            }
        }

        // The k-th corner of a one-column plant's triangles, as AddSite lays them.
        static int PlainIndex(int k)
        {
            int a = k / 6 * 2;
            switch (k % 6) { case 0: return a; case 1: return a + 2; case 2: return a + 1; case 3: return a + 1; case 4: return a + 2; default: return a + 3; }
        }

        void ShadeNear(ShadowChunk c)
        {
            if (c.Renderer == null || _shadowMaterial == null) return;
            Site near = null;
            foreach (var s in c.Sites) if (s.Near) { near = s; break; }
            if (c.Near == (near != null)) return;
            c.Near = near != null;
            c.Renderer.sharedMaterial = c.Near ? _nearShadowMaterial : _shadowMaterial;
            if (!c.Near) return;
            s_block ??= new MaterialPropertyBlock();
            c.Renderer.GetPropertyBlock(s_block); WriteGive(s_block, near, 0f, 0); c.Renderer.SetPropertyBlock(s_block);
        }

        void ClearNear()
        {
            while (_spareNear.Count > 0) { var near = _spareNear.Pop(); Scrap(near.Mesh); if (near.Renderer != null) Scrap(near.Renderer.gameObject); }
            Scrap(_nearMaterial); _nearMaterial = null;
            _touched.Clear(); _touchedShadows.Clear(); _nearSites.Clear(); _nearAsked.Clear();
        }
    }
}
