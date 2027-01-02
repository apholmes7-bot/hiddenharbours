using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// Lays a region's banks, path steps, brook ledges and turf lips from its <see cref="ShoreBanksDef"/>. Built when it
    /// is enabled, on children that are never saved, so the scene holds this one object and nothing else.
    ///
    /// <para>A piece is drawn by the cliff walls' own shader, from the same kind of maps, so it takes the same sun, wet
    /// foot, foam, weed and snow as the wall beside it. It stands on its foot, like a wall. A piece that lies on the
    /// ground (steps, a brook's bed) and every lip lie under whoever walks there.</para>
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class ShoreBanksSurface : MonoBehaviour
    {
        public const string PiecesName = "ShoreBankPieces";
        public const string LipsName = "ShoreBankLips";
        public const string BlockerName = "ShoreBankBlocker";

        [SerializeField] private ShoreBanksDef _banks;

        static readonly int IdUnlit = Shader.PropertyToID("_Unlit");
        static readonly int IdNormal = Shader.PropertyToID("_Normal");
        static readonly int IdMask = Shader.PropertyToID("_Mask");
        static readonly int IdPalette = Shader.PropertyToID("_Palette");
        static readonly int IdPaletteVariant = Shader.PropertyToID("_PaletteVariant");
        static readonly int IdUnlitVariant = Shader.PropertyToID("_UnlitVariant");
        static readonly int IdPxDecal = Shader.PropertyToID("_PxDecal");
        static readonly int IdBaseTexelScale = Shader.PropertyToID("_BaseTexelScale");
        static readonly int IdVariantOn = Shader.PropertyToID("_VariantOn");
        static readonly int IdVariantFaceOn = Shader.PropertyToID("_VariantFaceOn");
        static readonly int IdFaultB = Shader.PropertyToID("_FaultB");
        static readonly int IdSkinLine = Shader.PropertyToID("_SkinLine");
        static readonly int IdSolidEdge = Shader.PropertyToID("_SolidEdge");
        static readonly int IdWallAzimuth = Shader.PropertyToID("_WallAzimuth");
        static readonly int IdTileMetresS = Shader.PropertyToID("_TileMetresS");
        static readonly int IdTileMetresT = Shader.PropertyToID("_TileMetresT");
        static readonly int IdGrowth = Shader.PropertyToID("_Growth");
        static readonly int IdGrowthB = Shader.PropertyToID("_GrowthB");
        static readonly int IdGrowthC = Shader.PropertyToID("_GrowthC");
        static readonly int IdGrowthWeed = Shader.PropertyToID("_GrowthWeed");
        static readonly int IdGrowthWeedGreen = Shader.PropertyToID("_GrowthWeedGreen");
        static readonly int IdGrowthMussel = Shader.PropertyToID("_GrowthMussel");
        static readonly int IdGrowthBarnacle = Shader.PropertyToID("_GrowthBarnacle");

        static readonly int IdMirrorSpan = Shader.PropertyToID("_MirrorSpan");
        static readonly int IdSrcBlend = Shader.PropertyToID("_SrcBlend");
        static readonly int IdDstBlend = Shader.PropertyToID("_DstBlend");
        static readonly int IdSrcBlendAlpha = Shader.PropertyToID("_SrcBlendAlpha");
        static readonly int IdDstBlendAlpha = Shader.PropertyToID("_DstBlendAlpha");

        const float FacesTheViewer = 180f;
        /// <summary>How fast a mirrored bank comes down toward a dry end: metres up for each metre along.</summary>
        const float MirrorRisePerMetre = 1.1f;

        readonly List<GameObject> _made = new List<GameObject>();
        readonly List<Mesh> _meshes = new List<Mesh>();
        readonly List<Moving> _moving = new List<Moving>();
        MaterialPropertyBlock _block;
        int _shown = -1;

        /// <summary>A piece that moves: its picture's corners on the page, one list a frame, made once.</summary>
        sealed class Moving
        {
            public Mesh Mesh;
            public Renderer Renderer;
            public List<Vector2>[] Frames;
        }
        Material _pieceMaterial;
        Material _lipMaterial;

        public ShoreBanksDef Banks => _banks;
        public int PieceCount { get; private set; }
        public int LipCount { get; private set; }
        public int BlockerCount { get; private set; }

        /// <summary>For a fixture or a builder: lay another list.</summary>
        public void Configure(ShoreBanksDef banks)
        {
            _banks = banks;
            if (isActiveAndEnabled) Rebuild();
        }

        private void OnEnable() => Rebuild();
        private void OnDisable() => Teardown();

        private void Update()
        {
            if (_moving.Count == 0 || !Application.isPlaying) return;
            int now = Mathf.FloorToInt(Time.time * _banks.FramesPerSecond);
            if (now == _shown) return;
            _shown = now;
            foreach (Moving m in _moving)
                if (m.Renderer.isVisible) m.Mesh.SetUVs(0, m.Frames[now % m.Frames.Length]);
        }

        public void Rebuild()
        {
            Teardown();
            ShoreBanksDef.Rows rows = _banks != null ? _banks.Read() : null;
            if (rows == null) return;
            CliffFaceMixDef mix = CliffFaceMixDef.ForScene(gameObject.scene.name);
            _block ??= new MaterialPropertyBlock();
            BuildPieces(rows, mix);
            BuildLips(rows, mix);
            BuildBlocker(rows);
        }

        private void BuildPieces(ShoreBanksDef.Rows rows, CliffFaceMixDef mix)
        {
            if (rows.pieces == null || _banks.FaceMaterial == null) return;
            Transform root = null;
            // Whole pixels, drawn opaque, so each can write its own class for the calm mirror.
            _pieceMaterial = new Material(_banks.FaceMaterial) { name = "HHShoreBankPiece", hideFlags = HideFlags.HideAndDontSave };
            _pieceMaterial.SetFloat(IdSrcBlend, (float)BlendMode.One);
            _pieceMaterial.SetFloat(IdDstBlend, (float)BlendMode.Zero);
            _pieceMaterial.SetFloat(IdSrcBlendAlpha, (float)BlendMode.One);
            _pieceMaterial.SetFloat(IdDstBlendAlpha, (float)BlendMode.Zero);
            foreach (ShoreBanksDef.PieceRow p in rows.pieces)
            {
                if (!_banks.IsLaid(p.group) || p.page < 0 || p.page >= _banks.Pages.Length) continue;
                ShoreBanksDef.Page page = _banks.Pages[p.page];
                if (!page.IsWhole) continue;
                root ??= Child(PiecesName).transform;

                Rect r = ShoreBanksMath.PieceRect(p);
                float w = page.Index.width, h = page.Index.height;
                var foot = new Vector2(p.x, p.y);
                var skin = new Vector2(p.tan ? 1f : 0f, 1f);
                // One upright strip for each run of columns that stands at its own height, so the tide meets it there.
                List<Vector3Int> strips = ShoreBanksMath.Strips(p);
                int corners = strips.Count * 4;
                var verts = new List<Vector3>(corners); var white = new List<Color>(corners); var elevation = new List<Vector2>(corners);
                var feet = new List<Vector2>(corners); var skins = new List<Vector2>(corners); var across = new List<Vector4>(corners);
                var tris = new List<int>(strips.Count * 6);
                foreach (Vector3Int s in strips)
                {
                    float a = s.x / (float)p.box[2], b = s.y / (float)p.box[2];
                    float top = ShoreBanksMath.ElevationAt(p, s.z), low = ShoreBanksMath.ElevationAt(p, p.box[3] + s.z);
                    int at = verts.Count;
                    for (int c = 0; c < 4; c++)
                    {
                        float along = (c & 1) == 0 ? a : b;
                        bool below = c < 2;
                        verts.Add(new Vector3(Mathf.Lerp(r.xMin, r.xMax, along), below ? r.yMin : r.yMax));
                        white.Add(Color.white);
                        elevation.Add(new Vector2(below ? low : top, 1f));
                        feet.Add(foot);
                        skins.Add(skin);
                        across.Add(new Vector4(below ? 1f : 0f, 1f, along, below ? 1f : 0f));
                    }
                    tris.Add(at); tris.Add(at + 2); tris.Add(at + 1);
                    tris.Add(at + 1); tris.Add(at + 2); tris.Add(at + 3);
                }
                var mesh = NewMesh(p.id);
                mesh.SetVertices(verts);
                mesh.SetColors(white);
                mesh.SetUVs(0, ShoreBanksMath.PageCorners(p, strips, p.box[0], p.box[1], w, h));
                mesh.SetUVs(1, elevation);
                mesh.SetUVs(2, feet);
                mesh.SetUVs(3, skins);
                mesh.SetUVs(4, across);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateBounds();

                int order = p.ground
                    ? SortingBands.UnderHulls
                    : YSortSprite.OrderFor(p.SortY, SortingBands.DecorBase, SortingBands.OrdersPerMetre,
                                           SortingBands.DecorFloor, SortingBands.DecorCeiling);
                MeshRenderer renderer = Renderer(root, p.id, mesh, _pieceMaterial, order);
                _block.Clear();
                _block.SetVector(IdMirrorSpan, new Vector4(p.mirrorFrom, p.mirrorTo, p.y, MirrorRisePerMetre));
                _block.SetTexture(IdUnlit, page.Index);
                _block.SetTexture(IdNormal, page.Normal);
                _block.SetTexture(IdMask, page.Mask);
                _block.SetTexture(IdUnlitVariant, page.Colour);
                if (_banks.RedPalette != null) _block.SetTexture(IdPalette, _banks.RedPalette);
                if (_banks.TanPalette != null) _block.SetTexture(IdPaletteVariant, _banks.TanPalette);
                _block.SetFloat(IdPxDecal, 0f);
                _block.SetFloat(IdBaseTexelScale, 1f);
                _block.SetFloat(IdVariantOn, 1f);
                _block.SetFloat(IdVariantFaceOn, 0f);
                _block.SetVector(IdFaultB, Vector4.zero);
                _block.SetVector(IdSkinLine, new Vector4(0f, 0f, 0f, 1f));
                _block.SetVector(IdSolidEdge, EdgeOf(mix, p));
                _block.SetFloat(IdWallAzimuth, FacesTheViewer);
                _block.SetFloat(IdTileMetresS, w / ShoreBanksMath.TexelsPerMetre);
                _block.SetFloat(IdTileMetresT, h / ShoreBanksMath.TexelsPerMetre);
                var growth = CliffWaterlineMath.CliffGrowth.From(mix, FacesTheViewer);
                _block.SetVector(IdGrowth, growth.ShaderA);
                _block.SetVector(IdGrowthB, growth.ShaderB);
                _block.SetVector(IdGrowthC, growth.ShaderC(mix != null ? mix.GrowthReferenceLuma : 1f));
                if (mix != null)
                {
                    _block.SetColor(IdGrowthWeed, mix.GrowthWeedColour);
                    _block.SetColor(IdGrowthWeedGreen, mix.GrowthWeedGreenColour);
                    _block.SetColor(IdGrowthMussel, mix.GrowthMusselColour);
                    _block.SetColor(IdGrowthBarnacle, mix.GrowthBarnacleColour);
                }
                renderer.SetPropertyBlock(_block);
                if (p.frames != null && p.frames.Length >= 3)
                {
                    var frames = new List<List<Vector2>> { ShoreBanksMath.PageCorners(p, strips, p.box[0], p.box[1], w, h) };
                    for (int f = 0; f + 2 < p.frames.Length; f += 3)
                        if (p.frames[f] == p.page) frames.Add(ShoreBanksMath.PageCorners(p, strips, p.frames[f + 1], p.frames[f + 2], w, h));
                    _moving.Add(new Moving { Mesh = mesh, Renderer = renderer, Frames = frames.ToArray() });
                }
                PieceCount++;
            }
        }

        /// <summary>The shader's edge numbers for a piece; z tells a loose stone (2), which steps down with the cliff
        /// after sunset, and a brook's fall (3), whose water does, from any other piece (1).</summary>
        public static Vector4 EdgeOf(CliffFaceMixDef mix, ShoreBanksDef.PieceRow p)
        {
            Vector4 edge = CliffWallSurface.SolidEdgeOf(mix, bankPiece: true);
            if (p.IsLooseStone) edge.z = 2f;
            else if (p.kind == "brook") edge.z = 3f;
            return edge;
        }

        private void BuildLips(ShoreBanksDef.Rows rows, CliffFaceMixDef mix)
        {
            if (rows.lips == null || _banks.LipMaterial == null) return;
            // An edge that lies on the grass is ground to the calm water, never a thing that stands and is mirrored.
            _lipMaterial = new Material(_banks.LipMaterial) { name = "HHShoreBankLip", hideFlags = HideFlags.HideAndDontSave };
            _lipMaterial.SetFloat(IdSrcBlendAlpha, (float)BlendMode.Zero);
            _lipMaterial.SetFloat(IdDstBlendAlpha, (float)BlendMode.One);
            Transform root = null;
            var corners = new Vector2[4];
            void Lay(ShoreBanksDef.Strip strip, ShoreBanksDef.LipRow only)
            {
                var verts = new List<Vector3>();
                var uvs = new List<Vector2>();
                var tris = new List<int>();
                // The sides first, then the brows that face up the screen, which lie over them at a corner.
                for (int pass = 0; pass < 2; pass++)
                    foreach (ShoreBanksDef.LipRow lip in rows.lips)
                    {
                        if (only != null && lip != only) continue;
                        if (lip.strip != strip.Name || !_banks.IsLaid(lip.group) || (lip.faces == "up") != (pass == 1)) continue;
                        foreach (ShoreBanksMath.LipPart p in ShoreBanksMath.LipParts(lip, strip.Texels.y, strip.LineRow, only != null))
                        {
                            ShoreBanksMath.LipCorners(lip.faces, p, corners);
                            int at = verts.Count;
                            foreach (Vector2 c in corners) verts.Add(c);
                            float u0 = p.U0 / (float)strip.Texels.x, u1 = p.U1 / (float)strip.Texels.x;
                            float v0 = 1f - p.V0 / (float)strip.Texels.y, v1 = 1f - p.V1 / (float)strip.Texels.y;
                            uvs.Add(new Vector2(u0, v0)); uvs.Add(new Vector2(u1, v0));
                            uvs.Add(new Vector2(u0, v1)); uvs.Add(new Vector2(u1, v1));
                            tris.Add(at); tris.Add(at + 2); tris.Add(at + 1);
                            tris.Add(at + 1); tris.Add(at + 2); tris.Add(at + 3);
                        }
                        if (only == null) LipCount++;
                    }
                if (verts.Count == 0) return;
                root ??= Child(LipsName).transform;
                Mesh mesh = NewMesh(only != null ? only.id : strip.Name);
                if (verts.Count > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(verts);
                var white = new Color[verts.Count];
                for (int i = 0; i < white.Length; i++) white[i] = Color.white;
                mesh.SetColors(white);
                mesh.SetUVs(0, uvs);
                // A channel the shader reads is always written: one left out does not read as zero.
                mesh.SetUVs(1, new Vector2[verts.Count]);
                mesh.SetUVs(2, new Vector2[verts.Count]);
                mesh.SetUVs(3, new Vector2[verts.Count]);
                mesh.SetUVs(4, new Vector4[verts.Count]);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateBounds();
                int order = only == null ? SortingBands.UnderHulls
                    : YSortSprite.OrderFor(only.sortY, SortingBands.DecorBase, SortingBands.OrdersPerMetre,
                                           SortingBands.DecorFloor, SortingBands.DecorCeiling);
                MeshRenderer renderer = Renderer(root, only != null ? only.id : strip.Name, mesh, _lipMaterial, order);
                _block.Clear();
                _block.SetTexture(IdUnlit, strip.Art);
                _block.SetFloat(IdPxDecal, 1f);
                _block.SetFloat(IdBaseTexelScale, 1f);
                _block.SetFloat(IdVariantOn, 0f);
                _block.SetFloat(IdVariantFaceOn, 0f);
                _block.SetVector(IdFaultB, Vector4.zero);
                _block.SetVector(IdSolidEdge, CliffWallSurface.SolidEdgeOf(mix, bankPiece: false));
                renderer.SetPropertyBlock(_block);
            }
            foreach (ShoreBanksDef.Strip strip in _banks.Strips)
            {
                if (strip.Art == null) continue;
                Lay(strip, null);
                // A corner's turf lies on the ground like the rest, and its edge once more over the wall, each sorted at its own place.
                foreach (ShoreBanksDef.LipRow lip in rows.lips)
                    if (lip.over) Lay(strip, lip);
            }
        }

        /// <summary>Nobody walks down a face: the ground between brow and foot is solid, open at every way up. One path a
        /// collider, as the walls do it, because overlapping paths on one collider turn into holes.</summary>
        private void BuildBlocker(ShoreBanksDef.Rows rows)
        {
            if (rows.blocks == null) return;
            GameObject go = null;
            foreach (ShoreBanksDef.BlockRow b in rows.blocks)
            {
                if (!_banks.IsLaid(b.group)) continue;
                foreach (Vector2[] quad in ShoreBanksMath.BlockQuads(b))
                {
                    if (go == null) { go = Child(BlockerName); go.layer = CliffWallSurface.BlockerLayer; }
                    var solid = go.AddComponent<PolygonCollider2D>();
                    solid.pathCount = 1;
                    solid.SetPath(0, quad);
                    BlockerCount++;
                }
            }
        }

        private GameObject Child(string name)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false);
            // Everything below is laid in world metres.
            go.transform.position = Vector3.zero;
            _made.Add(go);
            return go;
        }

        private Mesh NewMesh(string name)
        {
            var mesh = new Mesh { name = "HHShoreBank_" + name, hideFlags = HideFlags.HideAndDontSave };
            _meshes.Add(mesh);
            return mesh;
        }

        private static MeshRenderer Renderer(Transform parent, string name, Mesh mesh, Material material, int order)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.allowOcclusionWhenDynamic = false;
            renderer.sortingOrder = order;
            return renderer;
        }

        private void Teardown()
        {
            // Children of an earlier session are not in the list: find them by name too.
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject c = transform.GetChild(i).gameObject;
                if (!_made.Contains(c) && (c.name == PiecesName || c.name == LipsName || c.name == BlockerName)) _made.Add(c);
            }
            foreach (GameObject go in _made) Kill(go);
            foreach (Mesh mesh in _meshes) Kill(mesh);
            Kill(_pieceMaterial);
            _pieceMaterial = null;
            Kill(_lipMaterial);
            _lipMaterial = null;
            _made.Clear();
            _meshes.Clear();
            _moving.Clear();
            _shown = -1;
            PieceCount = LipCount = BlockerCount = 0;
        }

        private static void Kill(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }
    }
}