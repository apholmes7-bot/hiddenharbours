using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.Core.Placing;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.Art
{
    public sealed partial class PlantField : MonoBehaviour
    {
        public PlantFieldDefinition Definition;
        public MonoBehaviour GroundSource;
        public Vector2 Origin;
        public int Width, Height, Seed = 9109;
        [Min(0.1f)] public float CellSize = 0.5f;
        [Min(0.1f)] public float GroundMetresPerY = 1.5557238f;
        [Min(1)] public float ChunkWidth = 8;
        [Min(0.1f)] public float SlowTickSeconds = 0.5f;
        public float HeightProjection = 0.76604444f, WindMargin = 0.75f;
        [Min(0)] public float SunShadowStrength = 1;
        public int SubmergedOrder = -8;
        public BiomeRecipeDef[] Recipes = Array.Empty<BiomeRecipeDef>();
        public PlantSpeciesDef[] Species = Array.Empty<PlantSpeciesDef>();
        public Material Material;
        // The clump law the recipe scatter grows under (PlantClumpLaw). Taken from the Definition at
        // Rebuild; none, or strength 0, is the scatter exactly as it shipped. Authored sites never read it.
        [NonSerialized] public PlantClumpDef Clump;
        // Where plants sort against a hull (PlantHullSorting); taken from the Definition at Rebuild.
        [Min(0)] public float GroundCoverMaxHeightM = 0.5f;
        public string[] LyingHabitats = { "fringe", "mid" };
        [Min(0)] public float HullPictureRiseM = 6f;
        // The weed under the water (JoinsUnderWater); taken from the Definition at Rebuild.
        public bool UnderWater = true;
        [Min(0)] public float UnderWaterSwayM = PlantFieldDefinition.DefaultUnderWaterSwayM;
        [Min(PlantFieldDefinition.MinUnderWaterSwaySpan)] public float UnderWaterSwayPeriodS = PlantFieldDefinition.DefaultUnderWaterSwayPeriodS;
        [Min(PlantFieldDefinition.MinUnderWaterSwaySpan)] public float UnderWaterSwayWavelengthM = PlantFieldDefinition.DefaultUnderWaterSwayWavelengthM;

        public int PlantCount => _sites.Count;
        /// <summary>How many of this field's chunks are in the sea's under-water list now.</summary>
        public int UnderWaterChunkCount => _underWater.Count;
        public int ChunkCount => _chunks.Count;
        public GameObject ShadowRoot => _shadowRoot;
        public int ShadowDrawCount
        {
            get
            {
                if (_shadowRoot == null || !_shadowRoot.activeSelf) return 0;
                int count = 0;
                foreach (var chunk in _shadowChunks.Values) if (chunk.Renderer.enabled) count++;
                return count;
            }
        }
        public int MissingCells { get; private set; }
        public int DormantCells { get; private set; }
        public int AuthoredPlantCount => Definition != null ? Definition.Authored.Length : 0;
        public int CurrentSeason => _season;
        /// <summary>Every built site's root, grass or not, scattered or authored.</summary>
        public void CopyRootsTo(List<Vector2> destination)
        {
            foreach (var site in _sites) destination.Add(new Vector2(site.X, site.Y));
        }
        public void CopyGrassRootsTo(List<Vector2> destination)
        {
            foreach (var site in _sites)
                if (site.Def.Family == "grass") destination.Add(new Vector2(site.X, site.Y));
        }
        public string EncodeCurrentField() => PlantFieldCodec.Encode(_plane);
        readonly List<Site> _sites = new List<Site>();
        readonly Dictionary<(int, int, int, int), Chunk> _chunks = new Dictionary<(int, int, int, int), Chunk>();
        readonly PlantSpeciesDef[] _codes = new PlantSpeciesDef[64];
        readonly HashSet<(int, int, int, int)> _dirty = new HashSet<(int, int, int, int)>();
        readonly Dictionary<(int, int, int, int, int), PlantCell> _cells = new Dictionary<(int, int, int, int, int), PlantCell>();
        // The atlas bake uses 32 pixels per metre, as the standing chunks below do.
        const float PlantPixelsPerMetre = 32;
        readonly Dictionary<(int, int, int), ShadowChunk> _shadowChunks = new Dictionary<(int, int, int), ShadowChunk>();
        readonly HashSet<(int, int, int)> _shadowDirty = new HashSet<(int, int, int)>();
        static readonly int SunDirectionId = Shader.PropertyToID("_SunDir"), SunElevationId = Shader.PropertyToID("_SunElevation");
        static readonly int ShadowStrengthId = Shader.PropertyToID("_ShadowStrength"), ShadowDirectionId = Shader.PropertyToID("_ShadowDir");
        static readonly int ShadowLengthId = Shader.PropertyToID("_ShadowLen"), ShadowColorId = Shader.PropertyToID("_ShadowColor");
        static readonly int MainTextureId = Shader.PropertyToID("_MainTex"), ShadowUvPerUnitId = Shader.PropertyToID("_ShadowUVPerUnit");
        static readonly int SwayId = Shader.PropertyToID("_Sway");
        static readonly int ThroughId = Shader.PropertyToID("_PlantThrough");
        static readonly int ToneTableId = Shader.PropertyToID("_PlantTone");
        static readonly int UnderWaterSwayId = Shader.PropertyToID("_UnderWaterSway");
        static readonly int UnderWaterSwayPeriodId = Shader.PropertyToID("_UnderWaterSwayPeriod");
        static readonly int UnderWaterSwayWavelengthId = Shader.PropertyToID("_UnderWaterSwayWavelength");
        static readonly int UnderWaterTintId = Shader.PropertyToID("_UnderWaterTint");
        static readonly int UnderWaterTintAmountId = Shader.PropertyToID("_UnderWaterTintAmount");
        static readonly int UnderWaterShadeId = Shader.PropertyToID("_UnderWaterShade");
        // The chunks in the sea's under-water list, so a chunk cleared after its object died still leaves it.
        readonly Dictionary<(int, int, int, int), MeshRenderer> _underWater = new Dictionary<(int, int, int, int), MeshRenderer>();
        // GameConfig.ShallowsSubmergedProps as the chunks were last built against; a flip re-applies.
        bool _propsOn;
        // The shader's tone table: entry 0 is "no step" and is never read, 1..7 are the law's steps.
        readonly Vector4[] _toneTable = new Vector4[PlantClumpDef.MaxToneSteps + 1];
        bool _toned;
        GameObject _shadowRoot;
        Material _shadowMaterial;
        bool _shadowMeshes;
        IPlantFieldGround _ground;
        byte[] _plane = Array.Empty<byte>();
        float _nextTick;
        int _season = -1;
        double _seasonAge;
        int _yearSeed;
        void ReadCalendar()
        {
            _season = _ground.PlantSeason;
            _seasonAge = 1;
            if (!TreeSeasonBridge.IsOverridden && GameServices.Clock == null) return;
            double phase = TreeSeasonBridge.CurrentDayOfYear() / Math.Max(1, TreeSeasonBridge.DaysPerSeason) % 4;
            if (TreeSeasonBridge.IsOverridden) _season = (int)phase;
            if (_season != (int)phase) return;
            _seasonAge = phase - _season;
            _yearSeed = TreeSeasonBridge.WorldSeed;
        }
        sealed class Site
        {
            public float X, Y, Z;
            public int Stage, Variant, Tide, Order;
            public int Tone; // 0 = as drawn; n = the clump law's tone step n - 1
            public PlantSpeciesDef Def;
            public int Col, Row, DrawId;
            public PlantGroupDef Group;
            // Both vertex passes square the normalised height to bend from a fixed foot.
            public float Bend => Group == null ? 1 : Mathf.Sqrt(Group.WindScale);
            public int Sheet => Group == null ? Def.Code : DrawId;
            public PlantSheetPage[] Pages => Group == null ? Def.Pages : Group.Pages;
            public PlantCell Cell;
            public bool CastsSun;
            public PlantGiveKind Kind;
            public Chunk Chunk; // the one that draws it now, or null
            public bool Near;
        }
        sealed class ShadowChunk
        {
            public readonly List<Site> Sites = new List<Site>();
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector2> Uv = new List<Vector2>();
            public readonly List<Vector4> Roots = new List<Vector4>(), Cells = new List<Vector4>();
            public readonly List<int> Triangles = new List<int>();
            public Mesh Mesh;
            public MeshRenderer Renderer;
            public bool Near;
        }

        // Root coverage is deliberately stricter than full-height submerged sorting.
        public static bool CanCastSun(PlantCell cell, float waterOverRoot) =>
            cell != null && !cell.Dormant && waterOverRoot <= 0;

        void Start() { if (GroundSource != null) Rebuild(); }
        void OnEnable()
        {
            Fields.Add(this); PlantSlowing.Register(this);
            if (Application.isPlaying) { GroundClearings.Changed -= OnClearings; GroundClearings.Changed += OnClearings; }
            if (_ground != null) Rebuild();
        }
        void OnDisable()
        {
            Fields.Remove(this); PlantSlowing.Unregister(this); GroundClearings.Changed -= OnClearings;
            ClearChunks(); ClearShadows(); ClearGive(); ForgetSceneBushes();
        }
        void OnDestroy() { ClearShadows(); }

        // What is not grown because its ground is laid out for something else just now.
        readonly List<Site> _cleared = new List<Site>();
        static bool OnClearedGround(Site s) => GroundClearings.Covers(new Vector2(s.X, s.Y));

        // Only what stands on this ground goes or comes back, and only its chunks are made again.
        void OnClearings(Rect ground)
        {
            if (_ground == null) return;
            _dirty.Clear();
            _shadowDirty.Clear();
            int kept = _cleared.Count;
            _sites.RemoveAll(s =>
            {
                if (!ground.Contains(new Vector2(s.X, s.Y)) || !OnClearedGround(s)) return false;
                _dirty.Add(Key(s));
                Unlist(s);
                if (_shadowMeshes && s.CastsSun && _shadowChunks.TryGetValue(ShadowKey(s), out var shade) && shade.Sites.Remove(s)) _shadowDirty.Add(ShadowKey(s));
                _cleared.Add(s);
                return true;
            });
            if (_cleared.Count > kept) ThinOut();
            for (int i = kept - 1; i >= 0; i--)
            {
                Site s = _cleared[i];
                if (OnClearedGround(s)) continue;
                _cleared.RemoveAt(i);
                RefreshSite(s);
                _sites.Add(s);
                List(s);
                _dirty.Add(Key(s));
                if (_shadowMeshes && s.CastsSun) { ShadowGroup(ShadowKey(s), s).Sites.Add(s); _shadowDirty.Add(ShadowKey(s)); }
            }
            if (_dirty.Count > 0) { BuildChunks(_dirty); _drawn++; }
            foreach (var key in _shadowDirty)
                if (_shadowChunks.TryGetValue(key, out var chunk)) RebuildShadowChunk(chunk);
        }

        // Called once after a region has made its terrain available, or after an explicit edit.
        public void Rebuild() => Rebuild(true);
        public void Rebuild(bool createMeshes)
        {
            ClearShadows();
            if (Definition != null)
            {
                Origin = Definition.Origin; Width = Definition.Width; Height = Definition.Height; Seed = Definition.Seed;
                CellSize = Definition.CellSize; GroundMetresPerY = Definition.GroundMetresPerY;
                ChunkWidth = Definition.ChunkWidth; SlowTickSeconds = Definition.SlowTickSeconds;
                HeightProjection = Definition.HeightProjection; WindMargin = Definition.WindMargin;
                SunShadowStrength = Definition.SunShadowStrength;
                SubmergedOrder = Definition.SubmergedOrder; Recipes = Definition.Recipes;
                Species = Definition.Species; Material = Definition.Material;
                Clump = Definition.Clump; Give = Definition.Give;
                GroundCoverMaxHeightM = Definition.GroundCoverMaxHeightM;
                LyingHabitats = Definition.LyingHabitats; HullPictureRiseM = Definition.HullPictureRiseM;
                UnderWater = Definition.UnderWater; UnderWaterSwayM = Definition.UnderWaterSwayM;
                UnderWaterSwayPeriodS = Definition.UnderWaterSwayPeriodS;
                UnderWaterSwayWavelengthM = Definition.UnderWaterSwayWavelengthM;
            }
            _propsOn = GameServices.ShallowsSubmergedProps;
            _ground = GroundSource as IPlantFieldGround;
            if (_ground == null) throw new InvalidOperationException("Plant field needs IPlantFieldGround");
            if (Width < 1 || Height < 1 || (long)Width * Height > PlantFieldCodec.MaxCells || CellSize <= 0 || GroundMetresPerY <= 0 || ChunkWidth < 1)
                throw new InvalidOperationException("Invalid plant field grid");
            Array.Clear(_codes, 0, _codes.Length);
            _cells.Clear();
            foreach (var sp in Species)
            {
                if (sp == null || sp.Code < 1 || sp.Code > 63 || _codes[sp.Code] != null) throw new InvalidOperationException("Invalid plant code table");
                _codes[sp.Code] = sp;
                foreach (var cell in sp.Cells)
                    _cells.Add((sp.Code, cell.Stage, cell.Season, cell.Variant, cell.Tide), cell);
            }
            _zones = Definition?.Clearance?.Decode(Width * Height);
            RegisterGroups();
            _sites.Clear(); _cleared.Clear(); _plane = new byte[Width * Height];
            ReadCalendar(); MissingCells = 0; DormantCells = 0;
            // The clump law acts here, where the scatter is derived, and nowhere else: it scales a cell's
            // density, steps its growth stage and names its tone. Nothing baked or authored is read or moved.
            bool clumped = PlantClumpLaw.IsOn(Clump);
            _toned = clumped && Clump.ToneSteps != null && Clump.ToneSteps.Length > 0;
            for (int i = 0; i < _toneTable.Length; i++)
                _toneTable[i] = _toned && i > 0 ? (Vector4)PlantClumpLaw.ToneColor(i - 1, Clump) : Vector4.one;
            for (int y = 0; y < Height; y++) for (int x = 0; x < Width; x++)
            {
                float px = Origin.x + (x + 0.5f) * CellSize + PlantFieldScatter.Offset(x, y, Seed, false, CellSize);
                float py = Origin.y + (y + 0.5f) * CellSize + PlantFieldScatter.Offset(x, y, Seed, true, CellSize);
                var g = _ground.Sample(px, py);
                if (g.Excluded || g.Recipe < 0) continue;
                if (g.Recipe >= Recipes.Length || Recipes[g.Recipe] == null) throw new InvalidOperationException("Unknown biome recipe");
                var recipe = Recipes[g.Recipe];
                var row = recipe.ForMaterial(g.Material);
                var meadow = Definition?.Meadow;
                if (meadow != null && IsMeadow(px,py,g,meadow))
                {
                    var zone = Zone(x,y);
                    if ((zone & PlantZone.Wood) != 0) row = meadow.Shade ?? row;
                    else if ((zone & PlantZone.Edge) != 0) row = meadow.Bank ?? row;
                }
                double clump = clumped && row != null ? PlantClumpLaw.Field(px, py, Seed, Clump) : 0;
                byte code = PlantFieldScatter.Choose(row, g.Elevation,
                    CellSize * CellSize * GroundMetresPerY, x, y, Seed, recipe.YoungChance,
                    clumped && row != null ? PlantClumpLaw.DensityGain(clump, Clump) : 1.0);
                if (code != 0 && clumped)
                    code = PlantFieldScatter.Pack(PlantFieldScatter.Species(code),
                        PlantClumpLaw.StageFor(PlantFieldScatter.Stage(code), clump, x, y, Seed, Clump));
                _plane[y * Width + x] = code; if (code == 0) continue;
                var def = _codes[PlantFieldScatter.Species(code)];
                if (def == null) throw new InvalidOperationException("Unbound plant code");
                var s = new Site { Col = x, Row = y, X = px, Y = py, Z = g.Elevation, Def = def,
                    Stage = PlantFieldScatter.Stage(code), Variant = PlantFieldScatter.Variant(x, y, Seed),
                    Tone = _toned ? PlantClumpLaw.ToneFor(clump, px, py, x, y, Seed, Clump) + 1 : 0 };
                _sites.Add(s);
            }
            ComposePatches();
            GrowMeadow();
            foreach (var s in _sites) RefreshSite(s);
            if (Definition != null)
            {
                var ids = new HashSet<string>();
                foreach (var row in Definition.Authored)
                {
                    if (row == null || string.IsNullOrEmpty(row.Id) || !ids.Add(row.Id) ||
                        row.Species < 1 || row.Species >= _codes.Length || _codes[row.Species] == null ||
                        row.Stage < 0 || row.Stage > 2 || row.Variant < 0 || row.Variant > 3)
                        throw new InvalidOperationException("Invalid authored plant site");
                    var g = _ground.Sample(row.At.x, row.At.y);
                    var site = new Site { X = row.At.x, Y = row.At.y, Z = g.Elevation,
                        Def = _codes[row.Species], Stage = row.Stage, Variant = row.Variant };
                    RefreshSite(site); _sites.Add(site);
                }
            }
            ClearSightLines();
            // Nothing wild on ground somebody has laid out for himself; usually there is none.
            if (Application.isPlaying && GroundClearings.Any) _sites.RemoveAll(s => { if (!OnClearedGround(s)) return false; _cleared.Add(s); return true; });
            FindSceneBushes();
            IndexSites();
            if (createMeshes) BuildChunks(); else ClearChunks();
            if (createMeshes && SunShadowStrength > 0) BuildShadows();
            _nextTick = Time.unscaledTime + SlowTickSeconds;
        }
        void Update()
        {
            if (_ground == null || Time.unscaledTime < _nextTick) return;
            _nextTick = Time.unscaledTime + SlowTickSeconds;
            RefreshAppearance();
        }
        public void RefreshAppearance()
        {
            if (_ground == null) return;
            ReadCalendar();
            _dirty.Clear();
            _shadowDirty.Clear();
            foreach (var s in _sites)
            {
                var old = Key(s);
                var oldShadow = ShadowKey(s);
                var oldCell = s.Cell; bool oldCast = s.CastsSun;
                if (RefreshSite(s)) { _dirty.Add(old); _dirty.Add(Key(s)); }
                if (_shadowMeshes && (oldCell != s.Cell || oldCast != s.CastsSun))
                {
                    var next = ShadowKey(s);
                    if (oldShadow != next && _shadowChunks.TryGetValue(oldShadow, out var previous)) previous.Sites.Remove(s);
                    if (s.CastsSun)
                    {
                        var group = ShadowGroup(next, s);
                        if (!group.Sites.Contains(s)) group.Sites.Add(s);
                    }
                    _shadowDirty.Add(oldShadow); _shadowDirty.Add(next);
                }
            }
            if (_dirty.Count > 0) { BuildChunks(_dirty); _drawn++; }
            bool propsOn = GameServices.ShallowsSubmergedProps;
            if (propsOn != _propsOn)
            {
                _propsOn = propsOn;
                foreach (var chunk in _chunks)
                    if (chunk.Value.Go != null) ApplyUnderWater(chunk.Key, chunk.Value);
            }
            foreach (var key in _shadowDirty)
                if (_shadowChunks.TryGetValue(key, out var chunk)) RebuildShadowChunk(chunk);
            FeedShadowSun();
        }
        bool RefreshSite(Site s)
        {
            float over = ShorePlantTideMath.OverGround(_ground.WaterLevelAt(s.X, s.Y), s.Z);
            int tide = s.Def.TideLadder.Length == 0 ? 0 : ShorePlantTideMath.StateFor(over, s.Def.TideLadder);
            int season = _season;
            if (_seasonAge < .125 && season != (int)Season.HighSummer)
                season = PlantYear.FieldSeason(season, _seasonAge, PlantFieldScatter.Hash(
                    Mathf.RoundToInt(s.X * TreeSeasonClock.PlacementPixelsPerMetre),
                    Mathf.RoundToInt(s.Y * TreeSeasonClock.PlacementPixelsPerMetre), _yearSeed, s.Def.Code));
            _cells.TryGetValue((s.Sheet, s.Stage, season, s.Variant, s.Group == null ? tide : 0), out var cell);
            bool under = s.Def.TideLadder.Length != 0 && ShorePlantTideMath.IsSubmerged(over, cell != null ? cell.HeightM : s.Def.StandingHeightM);
            // Under every hull if it lies flat; under a hull it stands behind (PlantHullSorting).
            // A mown-height strip has a much shorter silhouette than its parent species.
            // Share the ground-cover order only for the low strip and rim art.
            bool flat = s.Group != null && s.Group.Role != PlantRole.Patch
                ? cell != null && cell.HeightM <= GroundCoverMaxHeightM
                : PlantHullSorting.LiesFlat(s.Def, GroundCoverMaxHeightM, LyingHabitats);
            bool behind = !under && !flat &&
                PlantHullSorting.BehindAHull(new Vector2(s.X, s.Y), HullPresences.Active, HullPictureRiseM);
            int order = PlantHullSorting.OrderFor(s.Y, under, SubmergedOrder, flat, behind);
            bool changed = s.Cell != cell || s.Order != order;
            s.CastsSun = CanCastSun(cell, over);
            s.Cell = cell; s.Tide = tide; s.Order = order; return changed;
        }
        int ChunkColumn(Site s) => Mathf.FloorToInt(s.X /
            (s.Group != null && s.Group.Role != PlantRole.Patch ? Definition.Meadow.DrawWidth : ChunkWidth));
        (int, int, int, int) Key(Site s) =>
            (ChunkColumn(s), s.Order, s.Sheet, s.Cell != null ? s.Cell.Page : -1);
        void BuildChunks(HashSet<(int, int, int, int)> dirty = null)
        {
            if (dirty == null) ClearChunks();
            else foreach (var key in dirty) ClearChunk(key);
            MissingCells = 0; DormantCells = 0;
            var groups = new Dictionary<(int, int, int, int), List<Site>>();
            foreach (var s in _sites)
            {
                if (s.Cell == null) { MissingCells++; continue; }
                if (s.Cell.Dormant) { DormantCells++; continue; }
                var k = Key(s);
                if (dirty != null && !dirty.Contains(k)) continue;
                if (!groups.TryGetValue(k, out var list)) groups[k] = list = new List<Site>();
                list.Add(s);
            }
            foreach (var group in groups) BuildChunk(group.Key, group.Value);
        }
        void BuildChunk((int, int, int, int) key, List<Site> sites)
        {
            // Growth under the hulls shares ONE order, so within its chunk it is drawn far rows first and
            // the nearer row covers the one behind it, as the band's Y-sort would have.
            if (sites[0].Order == SortingBands.UnderHulls) sites.Sort((a, b) => b.Y.CompareTo(a.Y));
            var first = sites[0]; var page = first.Pages[first.Cell.Page];
            if (Material == null || page.Albedo == null || page.Normal == null || page.Light == null || page.Detail == null)
                throw new InvalidOperationException("Plant bake maps are incomplete");
            var verts = new List<Vector3>(); var uv = new List<Vector2>();
            var roots = new List<Vector4>(); var triangles = new List<int>();
            foreach (var s in sites) AddSite(s, page.Albedo, 1, verts, null, uv, roots, triangles);
            var mesh = new Mesh { name = "PlantChunk", hideFlags = HideFlags.DontSave };
            if (verts.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts); mesh.SetUVs(0, uv); mesh.SetUVs(1, roots); mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds();
            var b = mesh.bounds; b.Expand(WindMargin * 2); mesh.bounds = b;
            var go = new GameObject("PlantChunk") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false); go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = Material; mr.sortingOrder = first.Order;
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            go.AddComponent<SortingGroup>().sortingOrder = first.Order;
            var props = new MaterialPropertyBlock(); WriteChunk(props, first);
            mr.SetPropertyBlock(props);
            var chunk = new Chunk { Go = go, Mesh = mesh, Renderer = mr, Sites = sites };
            _chunks.Add(key, chunk);
            foreach (var s in sites) { s.Chunk = chunk; if (s.Near) _touched.Add(chunk); }
            ApplyUnderWater(key, chunk);
        }

        // Near somebody a plant is cut finer across and carries how it stands (giveUv); everywhere else uv is enough.
        void AddSite(Site s, Texture2D albedo, int columns, List<Vector3> verts, List<Vector3> giveUv, List<Vector2> uv, List<Vector4> roots, List<int> triangles)
        {
            const int strips = 8;
            int wide = columns + 1;
            var c = s.Cell; int start = verts.Count;
            float rootY = s.Y + s.Z * HeightProjection;
            // z: the plant's height in the unit scale of the light map's b, and how it stands to a mover in tens above.
            float stands = c.HeightM + 10 * StandingOf(s, KindOf(s));
            for (int row = 0; row <= strips; row++) for (int col = 0; col < wide; col++)
            {
                float cx = col * c.Rect.width / columns, cy = row * c.Rect.height / strips;
                verts.Add(new Vector3(s.X + (cx - c.Pivot.x) / 32, rootY + (cy - c.Pivot.y) / 32, 0));
                var at = new Vector2((c.Rect.x + cx) / albedo.width, (c.Rect.y + cy) / albedo.height);
                if (giveUv != null) giveUv.Add(new Vector3(at.x, at.y, stands)); else uv.Add(at);
                // w: 1 for all but shrubs in the unit, the tone step in twos above it (HiddenHarboursPlant.shader).
                roots.Add(new Vector4(s.X, rootY, s.Bend * Mathf.Max(0, (cy - c.Pivot.y) / Math.Max(1, c.Rect.height - c.Pivot.y)), (s.Def.Family == "shrub" ? 0 : 1) + 2 * s.Tone));
            }
            for (int row = 0; row < strips; row++) for (int col = 0; col < columns; col++)
            {
                int a = start + row * wide + col; triangles.Add(a); triangles.Add(a + wide); triangles.Add(a + 1);
                triangles.Add(a + 1); triangles.Add(a + wide); triangles.Add(a + wide + 1);
            }
        }

        // What a chunk's shader reads, the same whether it is drawn whole or in parts round somebody.
        void WriteChunk(MaterialPropertyBlock props, Site first)
        {
            var page = first.Pages[first.Cell.Page];
            props.SetTexture("_MainTex", page.Albedo);
            props.SetTexture("_NormalTex", page.Normal); props.SetTexture("_LightTex", page.Light); props.SetTexture("_DetailTex", page.Detail);
            props.SetVector(ThroughId, page.Through);
            if (_toned) props.SetVectorArray(ToneTableId, _toneTable);
            // The under-water pass's rows (HHPlantUnderWater): read only while the chunk is in the sea's list.
            props.SetFloat(UnderWaterSwayId, UnderWaterSwayM);
            props.SetFloat(UnderWaterSwayPeriodId, Mathf.Max(PlantFieldDefinition.MinUnderWaterSwaySpan, UnderWaterSwayPeriodS));
            props.SetFloat(UnderWaterSwayWavelengthId, Mathf.Max(PlantFieldDefinition.MinUnderWaterSwaySpan, UnderWaterSwayWavelengthM));
            props.SetColor(UnderWaterTintId, first.Def.UnderWaterTint);
            props.SetFloat(UnderWaterTintAmountId, Mathf.Clamp01(first.Def.UnderWaterTintAmount));
            props.SetFloat(UnderWaterShadeId, Mathf.Clamp01(first.Def.UnderWaterShade));
        }

        /// <summary>
        /// Whether a chunk is drawn by the sea's own under-water pass (<see cref="UnderWaterRegistry"/>), so the
        /// sea reads it through its column over the floor, as it reads a placed shore plant. A chunk joins when
        /// it sorts under the sea plane (<paramref name="order"/> is the field's submerged order, or the lying
        /// order <see cref="SortingBands.UnderHulls"/>, which also sits under the Sea), its species follows the
        /// tide (has a tide ladder; dry-land ground cover lies at the same order and never joins), and both
        /// switches are on: the field's own (<see cref="PlantFieldDefinition.UnderWater"/>) and
        /// <c>GameConfig.ShallowsSubmergedProps</c>, which also gates the pass itself. A lying chunk on dry mud
        /// costs one draw into the pass's target and changes no pixel: the sea draws nothing there.
        /// </summary>
        public static bool JoinsUnderWater(int order, int submergedOrder, bool tidal, bool fieldOn, bool propsOn) =>
            fieldOn && propsOn && tidal && (order == submergedOrder || order == SortingBands.UnderHulls);

        /// <summary>The C# twin of the Plant shader's <c>PlantUnderWaterSurge</c>: how far a frond tip at
        /// <paramref name="root"/> is rocked at <paramref name="time"/>, along the wind (east when it is calm),
        /// one sine of the swell's period travelling one wavelength across the bed. The shader multiplies it by
        /// the height bend (0 at the holdfast). Change one, change the other in the same commit.</summary>
        public static Vector2 UnderWaterSurge(Vector2 root, float time, Vector2 windWorld, float sway, float period, float wavelength)
        {
            Vector2 dir = windWorld.sqrMagnitude > 1e-8f ? windWorld.normalized : Vector2.right;
            float span = PlantFieldDefinition.MinUnderWaterSwaySpan;
            float phase = 2f * Mathf.PI * (time / Mathf.Max(period, span) - Vector2.Dot(root, dir) / Mathf.Max(wavelength, span));
            return dir * (sway * Mathf.Sin(phase));
        }

        /// <summary>The C# twin of the Plant shader's <c>PlantUnderWaterTint</c>: the species' hue at the
        /// pixel's own brightness (Rec. 601 weights), <paramref name="amount"/> of the way from the baked colour,
        /// then times its <paramref name="shade"/> (1 as bright as the sheet; less toward a dark silhouette, so a
        /// kelp bed reads as a dark mass over the lighter floor). Change one, change the other in the same commit.</summary>
        public static Color UnderWaterTint(Color albedo, Color tint, float amount, float shade = 1f)
        {
            const float r = 0.299f, g = 0.587f, b = 0.114f;
            float luma = albedo.r * r + albedo.g * g + albedo.b * b;
            float scale = luma / Mathf.Max(tint.r * r + tint.g * g + tint.b * b, 1e-3f);
            var hue = new Color(Mathf.Clamp01(tint.r * scale), Mathf.Clamp01(tint.g * scale), Mathf.Clamp01(tint.b * scale), albedo.a);
            Color tinted = Color.Lerp(albedo, hue, Mathf.Clamp01(amount));
            float k = Mathf.Clamp01(shade);
            return new Color(tinted.r * k, tinted.g * k, tinted.b * k, albedo.a);
        }

        // The one place this field puts a drawing on the sea's list: a whole chunk, or the near part of one.
        static void ListUnderWater(Renderer r) => UnderWaterRegistry.Register(r);

        void ApplyUnderWater((int, int, int, int) key, Chunk chunk)
        {
            var mr = chunk.Renderer;
            if (mr == null) return;
            if (chunk.Near != null) { PlainAgain(chunk); _touched.Add(chunk); } // its near mesh, if it has one, joins or leaves with it
            var species = key.Item3 > 0 && key.Item3 < _codes.Length ? _codes[key.Item3] :
                key.Item3 >= _codes.Length ? Definition.Groups[key.Item3 - _codes.Length].Main : null;
            bool tidal = species != null && species.TideLadder != null && species.TideLadder.Length > 0;
            bool under = JoinsUnderWater(key.Item2, SubmergedOrder, tidal, UnderWater, _propsOn);
            uint mask = ShorePlantTideMath.UnderWaterMask(mr.renderingLayerMask, under, true);
            if (mask != mr.renderingLayerMask) mr.renderingLayerMask = mask;
            chunk.Under = under;
            if (under) { ListUnderWater(mr); _underWater[key] = mr; }
            else if (_underWater.Remove(key)) UnderWaterRegistry.Unregister(mr);
        }

        void ClearChunk((int, int, int, int) key)
        {
            if (_underWater.TryGetValue(key, out var listed)) { UnderWaterRegistry.Unregister(listed); _underWater.Remove(key); }
            if (!_chunks.TryGetValue(key, out var chunk)) return;
            DropNear(chunk); _touched.Remove(chunk);
            foreach (var s in chunk.Sites) if (s.Chunk == chunk) s.Chunk = null;
            if (chunk.Go != null) { chunk.Go.SetActive(false); if (Application.isPlaying) Destroy(chunk.Go); else DestroyImmediate(chunk.Go); }
            if (chunk.Mesh != null) { if (Application.isPlaying) Destroy(chunk.Mesh); else DestroyImmediate(chunk.Mesh); }
            _chunks.Remove(key);
        }
        void ClearChunks()
        {
            foreach (var key in new List<(int, int, int, int)>(_chunks.Keys)) ClearChunk(key);
        }

        (int, int, int) ShadowKey(Site site) =>
            (ChunkColumn(site), site.Sheet, site.Cell != null ? site.Cell.Page : -1);

        void BuildShadows()
        {
            // Merged order groups support the shipped shade arm; legacy needs per-plant sorting.
            if (Material == null || !SpriteShadow.SharedProfile.ScreenSpaceShade) return;
            var asset = Resources.Load<Material>("PlantFieldSunShadow");
            if (asset == null) return;
            _shadowMaterial = new Material(asset) { name = "PlantFieldSunShadow", hideFlags = HideFlags.DontSave };
            _nearShadowMaterial = new Material(_shadowMaterial) { name = "PlantFieldSunShadow (near)", hideFlags = HideFlags.DontSave };
            _nearShadowMaterial.EnableKeyword(GiveKeyword);
            _shadowRoot = new GameObject("PlantFieldSunShadows") { hideFlags = HideFlags.DontSave };
            _shadowRoot.transform.SetParent(transform, false);
            _shadowRoot.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            _shadowRoot.transform.localScale = Vector3.one;
            _shadowMeshes = true;
            foreach (var site in _sites)
                if (site.CastsSun) ShadowGroup(ShadowKey(site), site).Sites.Add(site);
            foreach (var chunk in _shadowChunks.Values) RebuildShadowChunk(chunk);
            FeedShadowSun();
        }

        ShadowChunk ShadowGroup((int, int, int) key, Site site)
        {
            if (_shadowChunks.TryGetValue(key, out var found)) return found;
            var page = site.Pages[site.Cell.Page];
            var go = new GameObject("PlantSunShadowChunk") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(_shadowRoot.transform, false);
            var mesh = new Mesh { name = "PlantSunShadowChunk", hideFlags = HideFlags.DontSave };
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _shadowMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            renderer.sortingOrder = SortingBands.SunShade;
            go.AddComponent<SortingGroup>().sortingOrder = SortingBands.SunShade;
            var properties = new MaterialPropertyBlock(); properties.SetTexture(MainTextureId, page.Albedo);
            properties.SetVector(ShadowUvPerUnitId, new Vector4(PlantPixelsPerMetre / page.Albedo.width, PlantPixelsPerMetre / page.Albedo.height, 0, 0));
            renderer.SetPropertyBlock(properties);
            var chunk = new ShadowChunk { Mesh = mesh, Renderer = renderer };
            _shadowChunks.Add(key, chunk); return chunk;
        }

        void RebuildShadowChunk(ShadowChunk chunk)
        {
            // Reuse memberships, mesh and staging buffers when the slow tide/season tick dirties a key.
            chunk.Vertices.Clear(); chunk.Uv.Clear(); chunk.Roots.Clear(); chunk.Cells.Clear(); chunk.Triangles.Clear();
            float tallest = 0;
            foreach (var site in chunk.Sites)
            {
                if (site.Near || chunk.Near) _touchedShadows.Add(chunk);
                if (!site.CastsSun) continue;
                var cell = site.Cell; var page = site.Pages[cell.Page]; int first = chunk.Vertices.Count;
                float rootY = site.Y + site.Z * HeightProjection;
                var rect = new Vector4(cell.Rect.x / page.Albedo.width, cell.Rect.y / page.Albedo.height,
                    cell.Rect.width / page.Albedo.width, cell.Rect.height / page.Albedo.height);
                for (int row = 0; row < 2; row++) for (int col = 0; col < 2; col++)
                {
                    float cx = col * cell.Rect.width, cy = row * cell.Rect.height;
                    float height = (cy - cell.Pivot.y) / PlantPixelsPerMetre;
                    chunk.Vertices.Add(new Vector3(site.X + (cx - cell.Pivot.x) / PlantPixelsPerMetre, rootY + height, 0));
                    chunk.Uv.Add(new Vector2((cell.Rect.x + cx) / page.Albedo.width, (cell.Rect.y + cy) / page.Albedo.height));
                    chunk.Roots.Add(new Vector4(site.X, rootY, site.Bend * Mathf.Max(0, (cy - cell.Pivot.y) / Math.Max(1, cell.Rect.height - cell.Pivot.y)), cell.HeightM));
                    chunk.Cells.Add(rect); tallest = Mathf.Max(tallest, Mathf.Abs(height));
                }
                chunk.Triangles.Add(first); chunk.Triangles.Add(first + 2); chunk.Triangles.Add(first + 1);
                chunk.Triangles.Add(first + 1); chunk.Triangles.Add(first + 2); chunk.Triangles.Add(first + 3);
            }
            chunk.Mesh.Clear();
            if (chunk.Vertices.Count > 65535) chunk.Mesh.indexFormat = IndexFormat.UInt32;
            chunk.Mesh.SetVertices(chunk.Vertices); chunk.Mesh.SetUVs(0, chunk.Uv); chunk.Mesh.SetUVs(1, chunk.Roots);
            chunk.Mesh.SetUVs(2, chunk.Cells); chunk.Mesh.SetTriangles(chunk.Triangles, 0); chunk.Mesh.RecalculateBounds();
            var bounds = chunk.Mesh.bounds;
            float margin = tallest * SpriteShadow.SharedProfile.MaxLength + WindMargin;
            bounds.Expand(new Vector3(margin * 2, margin * 2, 0)); chunk.Mesh.bounds = bounds;
            chunk.Renderer.enabled = chunk.Vertices.Count > 0;
        }

        void FeedShadowSun()
        {
            if (_shadowRoot == null || _shadowMaterial == null) return;
            var look = SpriteShadow.SharedProfile;
            float elevation = Shader.GetGlobalFloat(SunElevationId), strength = Shader.GetGlobalFloat(ShadowStrengthId);
            float alpha = DayNightMath.ShadowAlpha(look.MaxAlpha, strength) * Mathf.Max(0, SunShadowStrength);
            bool active = look.ScreenSpaceShade && elevation > 0 && alpha > 0;
            if (_shadowRoot.activeSelf != active) _shadowRoot.SetActive(active);
            if (!active) return;
            Vector4 light = Shader.GetGlobalVector(SunDirectionId);
            Vector2 direction = new Vector2(-light.x, -light.y);
            if (direction.sqrMagnitude > 1e-6f) direction.Normalize(); else direction = Vector2.up;
            float length = DayNightMath.ShadowLength(elevation, look.LengthAtNoon, look.LengthAtHorizon, look.MaxLength);
            Color tint = look.ShadowColor;
            FeedShadowSun(_shadowMaterial, direction, length, new Color(tint.r, tint.g, tint.b, alpha));
            FeedShadowSun(_nearShadowMaterial, direction, length, new Color(tint.r, tint.g, tint.b, alpha));
        }

        void FeedShadowSun(Material shade, Vector2 direction, float length, Color tint)
        {
            shade.SetVector(ShadowDirectionId, new Vector4(direction.x, direction.y, 0, 0));
            shade.SetFloat(ShadowLengthId, length);
            shade.SetColor(ShadowColorId, tint);
            shade.SetFloat(SwayId, Material.HasProperty(SwayId) ? Material.GetFloat(SwayId) : 0);
        }

        void ClearShadows()
        {
            _shadowMeshes = false;
            if (_shadowRoot != null) _shadowRoot.SetActive(false);
            foreach (var chunk in _shadowChunks.Values)
                if (chunk.Mesh != null) { if (Application.isPlaying) Destroy(chunk.Mesh); else DestroyImmediate(chunk.Mesh); }
            _shadowChunks.Clear(); _shadowDirty.Clear();
            if (_shadowRoot != null) { if (Application.isPlaying) Destroy(_shadowRoot); else DestroyImmediate(_shadowRoot); }
            if (_shadowMaterial != null) { if (Application.isPlaying) Destroy(_shadowMaterial); else DestroyImmediate(_shadowMaterial); }
            Scrap(_nearShadowMaterial); _touchedShadows.Clear();
            _shadowRoot = null; _shadowMaterial = null; _nearShadowMaterial = null;
        }
    }
}
