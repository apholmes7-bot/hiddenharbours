using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// The splat-shaded GROUND of a region (ADR 0028): one full-region quad carrying
    /// <c>HiddenHarbours/TerrainSplat</c>, fed the SAME painted height data the water shader and
    /// the walk gate read, so the picture and the gameplay can never disagree (rule 5). Replaces
    /// the per-cell ground/fringe tilemaps whose visible repetition motivated the ADR.
    ///
    /// <para>Pure look: drives no sim, saves nothing. All region-specific numbers (the band
    /// ladder, the meander, the weather sector, the sandbar) arrive through the <c>Configure*</c>
    /// calls — the builder pushes <c>StPetersShoreMap</c>'s constants so the CPU classifier stays
    /// the single source of truth; nothing here re-declares a design number (rule 6).</para>
    ///
    /// <para>The mesh child is created on enable with <see cref="HideFlags.DontSave"/> (the
    /// ADR 0023 overlay pattern): the scene stores only this component and its config, and the
    /// quad sorts through a SortingGroup — mesh renderers do not compete with sprites by
    /// sortingOrder on their own — at <see cref="DefaultSortingOrder"/>, BELOW the Sea plane's −5
    /// so the ADR 0012 tide reveal keeps working unchanged.</para>
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class TerrainSplatSurface : MonoBehaviour
    {
        /// <summary>Below the tile band (ground −20/fringe −19/contact −18) and far below the Sea
        /// plane (−5). A test pins this under both (TerrainSplatBandPinTests).</summary>
        public const int DefaultSortingOrder = -21;

        /// <summary>A relight map's side in texels: the kit's tile, the detail array's slice size
        /// (terrain pass 9). The shader masks every relight load to it (TL6_TILE in
        /// Include/TerrainLight6.hlsl).</summary>
        public const int RelightTileTexels = 256;

        /// <summary>The relight ramp's width: sixteen palettes of five bands at x = palette * 5 + band,
        /// then the slice's parameters at x = 80 (TL6_RAMP_PARAMS in Include/TerrainLight6.hlsl).</summary>
        public const int RelightRampWidth = 81;
        public const int RampSets = 4;
        static readonly int IdGroundYear = Shader.PropertyToID("_GroundYear");

        // The turn lasts the final quarter of each season, including the wrap from spring to summer.
        public static Vector4 GroundYear(double day, int daysPerSeason, int depth)
        {
            float season = (float)(day / Mathf.Max(1, daysPerSeason));
            int whole = Mathf.FloorToInt(season);
            int from = (whole + 3) % 4;
            float turn = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.75f, 1f, season - whole));
            return new Vector4(from * depth, ((from + 1) % 4) * depth, turn, 0);
        }

        void PushGroundYear()
        {
            bool seasonal = RelightLoaded && _relightRamp.height == RampSets * _detailArray256.depth;
            _mpb.SetVector(IdGroundYear, seasonal
                ? GroundYear(TreeSeasonBridge.CurrentDayOfYear(), TreeSeasonBridge.DaysPerSeason, _detailArray256.depth)
                : Vector4.zero);
        }

        [Header("Extent (the region rectangle, from RegionDef)")]
        [SerializeField] private Vector2 _worldCenter;
        [SerializeField] private Vector2 _worldSize = new Vector2(160f, 120f);
        [SerializeField] private Material _material;
        [SerializeField] private int _sortingOrder = DefaultSortingOrder;

        [Header("Height field (the shared painted data)")]
        [SerializeField] private Texture2D _heightTexture;
        [SerializeField] private float _heightMin = -4f;
        [SerializeField] private float _heightMax = 6f;

        [Header("Detail arrays (derived — TerrainTexArrayBuilder) + painted splat maps")]
        [SerializeField] private Texture2DArray _detailArray256;   // the ONE array since the px flip (the 512 retired)
        [SerializeField] private Texture2D _splatA;   // r grass, g marram, b sand, a shingle
        [SerializeField] private Texture2D _splatB;   // r ripple, g shelf, b silt, a dirt
        [SerializeField] private Texture2D _splatC;   // r marsh, g sedge, b foreshore, a talus
        [SerializeField] private Texture2D _splatD;   // r ledge, g rockweed, b musselbed, a oysterreef
        [SerializeField] private Texture2D _splatE;   // r eelgrass, g irishmoss, b lawn, a mud
        [SerializeField] private Texture2D _splatF;   // r path (terrain pass 9; read once Path's tiles join the array)

        [Header("Terrain light 6 (terrain pass 9): the kit's baked maps — derived, TerrainTexArrayBuilder")]
        [SerializeField] private Texture2DArray _relightNormal;   // normal, pond depth
        [SerializeField] private Texture2DArray _relightLight;    // sky visibility, porosity, height, palette and band
        [SerializeField] private Texture2DArray _relightDetail;   // mark id, class, tips
        [SerializeField] private Texture2D _relightRamp;          // palettes and each slice's parameters

        // NMC H4: the road floor (road / path kit v4), bound while a RoadFloorStreamer runs, never saved.
        [System.NonSerialized] private Texture2DArray _roadNormal, _roadLight, _roadDetail;
        [System.NonSerialized] private Texture2D _roadRamp, _roadIndex;
        [System.NonSerialized] private Vector4 _roadOrigin;

        [Header("Bands (builder-pushed from StPetersShoreMap — not owned here)")]
        [SerializeField] private float _floorPaint = -2.6f;
        [SerializeField] private float _floorRipple = -1.7f;
        [SerializeField] private float _floorSand = -0.4f;
        [SerializeField] private float _floorMarram = 1.6f;
        [SerializeField] private float _floorGrass = 4.2f;
        [SerializeField] private float _floorShingle = -0.4f;
        [SerializeField] private float _bandWiggleMetres = 0.8f;
        [SerializeField] private float _bandWiggleScale = 16f;
        [SerializeField] private float _bandDetailMetres = 0.3f;
        [SerializeField] private float _bandDetailScale = 6f;

        [Header("Weather sector")]
        [SerializeField] private Vector2 _islandCenter;
        [SerializeField] private float _islandAspect = 1f;
        [SerializeField] private Vector2 _weatherFacing = new Vector2(1f, -1f);
        [SerializeField] private float _sectorFeather = 0.12f;

        [Header("Sandbar (half width 0 = no bar)")]
        [SerializeField] private Vector2 _barFrom;
        [SerializeField] private Vector2 _barTo;
        [SerializeField] private float _barHalfWidth;
        [SerializeField] private float _barSpineHalfWidth = 8f;
        [SerializeField] private float _barSpineFloor = 0.6f;

        [Header("Tide (edit-mode preview mirrors WaterSurface's)")]
        [SerializeField] private bool _previewInEditMode = true;
        [SerializeField, Range(-6f, 6f)] private float _previewTideLevel = 0.5f;
        [SerializeField] private float _refreshHz = 8f;

        private GameObject _meshGo;
        private Mesh _mesh;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _mpb;
        private Material _runtimeMaterial;
        private float _timer;
        private bool _relightMisfitWarned;
        private TerrainShoreLineBinding _shoreLines;
        private GameObject _shoreBrowLip;

        private static readonly int IdHeightTex = Shader.PropertyToID("_HeightTex");
        private static readonly int IdHeightMin = Shader.PropertyToID("_HeightMin");
        private static readonly int IdHeightMax = Shader.PropertyToID("_HeightMax");
        private static readonly int IdHWorldMin = Shader.PropertyToID("_HeightWorldMin");
        private static readonly int IdHWorldSize = Shader.PropertyToID("_HeightWorldSize");
        private static readonly int IdWaterLevel = Shader.PropertyToID("_WaterLevel");
        private static readonly int IdFloorPaint = Shader.PropertyToID("_FloorPaint");
        private static readonly int IdFloorRipple = Shader.PropertyToID("_FloorRipple");
        private static readonly int IdFloorSand = Shader.PropertyToID("_FloorSand");
        private static readonly int IdFloorMarram = Shader.PropertyToID("_FloorMarram");
        private static readonly int IdFloorGrass = Shader.PropertyToID("_FloorGrass");
        private static readonly int IdFloorShingle = Shader.PropertyToID("_FloorShingle");
        private static readonly int IdWiggleMetres = Shader.PropertyToID("_BandWiggleMetres");
        private static readonly int IdWiggleScale = Shader.PropertyToID("_BandWiggleScale");
        private static readonly int IdDetailMetres = Shader.PropertyToID("_BandDetailMetres");
        private static readonly int IdDetailScale = Shader.PropertyToID("_BandDetailScale");
        private static readonly int IdIslandCenter = Shader.PropertyToID("_IslandCenter");
        private static readonly int IdIslandAspect = Shader.PropertyToID("_IslandAspect");
        private static readonly int IdWeatherFacing = Shader.PropertyToID("_WeatherFacing");
        private static readonly int IdSectorFeather = Shader.PropertyToID("_SectorFeather");
        private static readonly int IdDetailArr256 = Shader.PropertyToID("_DetailArr256");
        private static readonly int IdDetailLoaded = Shader.PropertyToID("_DetailLoaded");
        private static readonly int IdSplatA = Shader.PropertyToID("_SplatA");
        private static readonly int IdSplatB = Shader.PropertyToID("_SplatB");
        private static readonly int IdSplatC = Shader.PropertyToID("_SplatC");
        private static readonly int IdSplatD = Shader.PropertyToID("_SplatD");
        private static readonly int IdSplatE = Shader.PropertyToID("_SplatE");
        private static readonly int IdSplatF = Shader.PropertyToID("_SplatF");
        private static readonly int IdRelightNormal = Shader.PropertyToID("_RelightNormal");
        private static readonly int IdRelightLight = Shader.PropertyToID("_RelightLight");
        private static readonly int IdRelightDetail = Shader.PropertyToID("_RelightDetail");
        private static readonly int IdRelightRamp = Shader.PropertyToID("_RelightRamp");
        private static readonly int IdRelightLoaded = Shader.PropertyToID("_RelightLoaded");
        private static readonly int IdRoadNormal = Shader.PropertyToID("_RoadNormal");
        private static readonly int IdRoadLight = Shader.PropertyToID("_RoadLight");
        private static readonly int IdRoadDetail = Shader.PropertyToID("_RoadDetail");
        private static readonly int IdRoadRamp = Shader.PropertyToID("_RoadRamp");
        private static readonly int IdRoadIndex = Shader.PropertyToID("_RoadIndex");
        private static readonly int IdRoadLoaded = Shader.PropertyToID("_RoadLoaded");
        private static readonly int IdRoadOrigin = Shader.PropertyToID("_RoadOrigin");
        private static readonly int IdRoadGrid = Shader.PropertyToID("_RoadGrid");
        private static readonly int IdBarFrom = Shader.PropertyToID("_BarFrom");
        private static readonly int IdBarTo = Shader.PropertyToID("_BarTo");
        private static readonly int IdBarHalfWidth = Shader.PropertyToID("_BarHalfWidth");
        private static readonly int IdBarSpineHalfWidth = Shader.PropertyToID("_BarSpineHalfWidth");
        private static readonly int IdBarSpineFloor = Shader.PropertyToID("_BarSpineFloor");

        // W4-4: the values the terrain MATERIAL carries (its Properties defaults; no push writes them)
        // that Include/TerrainSplatAlbedo.hlsl also reads. The sea's floor copies them from this
        // ground's own material on each bind (WriteGroundFloor), so one retune reaches both.
        private static readonly int[] s_GroundMaterialFloats =
        {
            Shader.PropertyToID("_DetailOffsetCellMetres"),
            Shader.PropertyToID("_EdgeFadeMetres"),
            Shader.PropertyToID("_BandBlendMetres"),
            Shader.PropertyToID("_SectorBlend"),
            Shader.PropertyToID("_BarEdgeBlend"),
            Shader.PropertyToID("_MacroScale"),
            Shader.PropertyToID("_MacroStrength"),
            Shader.PropertyToID("_WetBandMetres"),
            Shader.PropertyToID("_WetStrength"),
            Shader.PropertyToID("_PixelsPerMetre"),
        };
        private static readonly int[] s_GroundMaterialColors =
        {
            Shader.PropertyToID("_MacroTint"),
            Shader.PropertyToID("_WetTint"),
        };

        // W4-4: the live grounds, so the sea of the same region can find the ground it is drawn over
        // (FindSharing) and bind that ground's look to its floor (WriteGroundFloor). LiveVersion moves on
        // every enable, disable and full push, so a sea re-binds only when something changed.
        private static readonly List<TerrainSplatSurface> s_Live = new List<TerrainSplatSurface>();

        /// <summary>Moves whenever a ground enables, disables or pushes its whole look (never on the
        /// throttled water-level push). A sea re-binds its floor only when this has moved since its
        /// last bind (W4-4).</summary>
        public static int LiveVersion { get; private set; }

        /// <summary>The builder's one-call wiring (the WaterSurface Configure convention).</summary>
        public void Configure(Vector2 worldCenter, Vector2 worldSize, Material material, int sortingOrder)
        {
            _worldCenter = worldCenter;
            _worldSize = worldSize;
            _material = material;
            _sortingOrder = sortingOrder;
        }

        /// <summary>The shared painted height data — raw Unity types only, exactly like
        /// <c>WaterSurface.ConfigurePaintedHeightMap</c> (the builder unwraps the asset).</summary>
        public void ConfigureHeightMap(Texture2D heightTexture, float minElevation, float maxElevation)
        {
            _heightTexture = heightTexture;
            _heightMin = minElevation;
            _heightMax = maxElevation;
        }

        /// <summary>The kit's packed detail array (a derived asset — TerrainTexArrayBuilder). Null
        /// leaves the PR-1 flat-colour fallback active (_DetailLoaded stays 0).
        ///
        /// <para>⚠ <paramref name="array512"/> is IGNORED. The 512-class array retired with the px
        /// flip (2026-09-17, owner ruling A2); the parameter stays only so the two region builders —
        /// exporter-tracked, left untouched on purpose — compile as they are. Drop it at their next
        /// API cleanup; callers now pass null and load detail through TerrainArrayAssets.</para></summary>
        public void ConfigureDetail(Texture2DArray array256, Texture2DArray array512)
        {
            _detailArray256 = array256;
        }

        /// <summary>The painted splat maps (a material channel each, across six RGBA textures,
        /// same world rect as the height map). Null channels fall back to a transparent 1x1 —
        /// painted nothing — NOT Unity's default "black" whose alpha of 1 would read as a painted
        /// channel (the WaterSurface ClearSeabedFallback lesson). D carries the kit-v2 pair plus two
        /// of v3's beds and E the other two: passing null for either is legal and simply means
        /// nothing is painted with those materials. F is terrain pass 9's: its r is the kit's Path,
        /// which the shader reads once Path's tiles join the detail array.
        ///
        /// <para>⚠ <paramref name="splatE"/> and <paramref name="splatF"/> are REQUIRED rather than
        /// defaulted. A caller that forgets a map does not get a compile error from an optional
        /// parameter — it silently renders every eelgrass meadow and moss turf as bare band ground,
        /// which looks like a painting bug rather than a wiring one.</para></summary>
        public void ConfigureSplat(Texture2D splatA, Texture2D splatB, Texture2D splatC,
            Texture2D splatD, Texture2D splatE, Texture2D splatF)
        {
            _splatA = splatA;
            _splatB = splatB;
            _splatC = splatC;
            _splatD = splatD;
            _splatE = splatE;
            _splatF = splatF;
        }

        /// <summary>The five-map form from before terrain pass 9: nothing painted with Path (F binds
        /// the transparent 1x1). It stays only so the two region builders — exporter-tracked, left
        /// untouched on purpose — compile as they are; drop it at their next legitimate edit, the
        /// same debt as <see cref="ConfigureDetail"/>'s array512.</summary>
        public void ConfigureSplat(Texture2D splatA, Texture2D splatB, Texture2D splatC,
            Texture2D splatD, Texture2D splatE)
            => ConfigureSplat(splatA, splatB, splatC, splatD, splatE, null);

        /// <summary>Terrain pass 9: TerrainLight6's inputs, the kit's baked maps (normal and pond,
        /// sky visibility and height, marks and tips) and its palette ramp, all four derived by
        /// TerrainTexArrayBuilder in the detail array's slice order. When all four are bound and fit
        /// the detail array (<see cref="RelightLoaded"/>), the shader relights every material whose
        /// tiles have maps and keeps the albedo for the rest; otherwise _RelightLoaded stays 0 and
        /// the ground is exactly the albedo ground.
        ///
        /// <para>All or nothing, and checked rather than trusted: the shader LOADs the maps by
        /// slice and texel, so a missing or mis-shaped one would be read out of bounds, which on
        /// some graphics APIs is undefined rather than merely wrong.</para></summary>
        public void ConfigureRelight(Texture2DArray normal, Texture2DArray light, Texture2DArray detail,
                                     Texture2D ramp)
        {
            _relightNormal = normal;
            _relightLight = light;
            _relightDetail = detail;
            _relightRamp = ramp;
            _relightMisfitWarned = false;
        }

        /// <summary>True when the detail array and all four relight maps are bound and the maps fit
        /// it: every map as deep as the array with <see cref="RelightTileTexels"/>-square slices, and
        /// the ramp <see cref="RelightRampWidth"/> wide with one row per slice in each of four seasonal banks (or one legacy bank).</summary>
        public bool RelightLoaded
        {
            get
            {
                if (_detailArray256 == null || _relightRamp == null) return false;
                int depth = _detailArray256.depth;
                return Fits(_relightNormal, depth) && Fits(_relightLight, depth) && Fits(_relightDetail, depth)
                    && _relightRamp.width == RelightRampWidth && (_relightRamp.height == depth || _relightRamp.height == depth * RampSets);
            }
        }

        private static bool Fits(Texture2DArray map, int depth) =>
            map != null && map.depth == depth && map.width == RelightTileTexels && map.height == RelightTileTexels;

        /// <summary>NMC H4: the road floor's pool, from <see cref="RoadFloorStreamer"/>: its three arrays of
        /// <see cref="RoadFloorMaps.ChunkTexels"/>-square slots, the ramp (<see cref="RoadFloorMaps.RampWidth"/> wide,
        /// a row per slot), the index (a texel per chunk of the grid, the slot + 1 of a resident one), the grid's
        /// north-west corner in world metres and its pixels per metre. The streamer binds them when it opens a bake
        /// and passes nulls when it closes; a ground no streamer feeds (every region but Nine Mile Creek) never
        /// binds them and reads _RoadLoaded 0, its picture unchanged.
        ///
        /// <para>All or nothing and checked, as the relight's are (<see cref="RoadFloorLoaded"/>). The slots' and
        /// the index's contents change in place as chunks stream; only the binding comes through here.</para></summary>
        public void ConfigureRoadFloor(Texture2DArray normal, Texture2DArray light, Texture2DArray detail,
                                       Texture2D ramp, Texture2D index, Vector2 originMetres, float pixelsPerMetre)
        {
            _roadNormal = normal;
            _roadLight = light;
            _roadDetail = detail;
            _roadRamp = ramp;
            _roadIndex = index;
            _roadOrigin = new Vector4(originMetres.x, originMetres.y, pixelsPerMetre, 0f);
            if (_renderer != null && _mpb != null) PushAll();
        }

        /// <summary>True when the road floor's pool is bound and fits: three arrays as deep as the ramp is tall with
        /// <see cref="RoadFloorMaps.ChunkTexels"/>-square slots, the ramp <see cref="RoadFloorMaps.RampWidth"/> wide,
        /// an index and a scale.</summary>
        public bool RoadFloorLoaded
        {
            get
            {
                if (_roadRamp == null || _roadIndex == null || _roadOrigin.z <= 0f) return false;
                int depth = _roadRamp.height;
                return FitsRoad(_roadNormal, depth) && FitsRoad(_roadLight, depth) && FitsRoad(_roadDetail, depth)
                    && _roadRamp.width == RoadFloorMaps.RampWidth;
            }
        }

        private static bool FitsRoad(Texture2DArray map, int depth) => map != null && map.depth == depth
            && map.width == RoadFloorMaps.ChunkTexels && map.height == RoadFloorMaps.ChunkTexels;

        /// <summary>The band ladder + meander, pushed from the CPU classifier's constants.</summary>
        public void ConfigureBands(
            float floorPaint, float floorRipple, float floorSand, float floorMarram,
            float floorGrass, float floorShingle,
            float wiggleMetres, float wiggleScale, float detailMetres, float detailScale)
        {
            _floorPaint = floorPaint;
            _floorRipple = floorRipple;
            _floorSand = floorSand;
            _floorMarram = floorMarram;
            _floorGrass = floorGrass;
            _floorShingle = floorShingle;
            _bandWiggleMetres = wiggleMetres;
            _bandWiggleScale = wiggleScale;
            _bandDetailMetres = detailMetres;
            _bandDetailScale = detailScale;
        }

        /// <summary>The weather/sheltered split (aspect = radiusX / radiusY).</summary>
        public void ConfigureWeatherSector(Vector2 islandCenter, float islandAspect,
                                           Vector2 weatherFacing, float sectorFeather)
        {
            _islandCenter = islandCenter;
            _islandAspect = islandAspect;
            _weatherFacing = weatherFacing;
            _sectorFeather = sectorFeather;
        }

        /// <summary>The bar's wiggle-exempt vocabulary (a path is signage, not scenery).</summary>
        public void ConfigureSandbar(Vector2 from, Vector2 to, float halfWidth,
                                     float spineHalfWidth, float spineFloor)
        {
            _barFrom = from;
            _barTo = to;
            _barHalfWidth = halfWidth;
            _barSpineHalfWidth = spineHalfWidth;
            _barSpineFloor = spineFloor;
        }

        // A single byte per cell instead of another six RGBA maps. Only the surface draws
        // this layer. ShoreLineDerivation, the sea and gameplay retain the original maps.
        [System.Serializable] sealed class PaintRoads { public string folder; public int chunks; }
        Texture2D _groundPaint;
        static readonly int IdGroundPaint = Shader.PropertyToID("_GroundPaint");

        void LoadGroundPaint()
        {
            if (_splatA == null || !Application.isPlaying) return;
            TextAsset encoded = Resources.Load<TextAsset>("GroundPaint/" + _splatA.name);
            if (encoded == null) return;
            using var bytes = new System.IO.MemoryStream(System.Convert.FromBase64String(encoded.text));
            using var stream = new System.IO.Compression.GZipStream(bytes, System.IO.Compression.CompressionMode.Decompress);
            using var reader = new System.IO.BinaryReader(stream);
            int cells = _splatA.width * _splatA.height;
            byte[] pixels = reader.ReadBytes(cells);
            if (pixels.Length != cells || stream.ReadByte() != -1)
                throw new System.IO.InvalidDataException("Ground paint size does not match " + _splatA.name);
            _groundPaint = new Texture2D(_splatA.width, _splatA.height, TextureFormat.R8, false, true)
            {
                name = encoded.name + " cover", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            _groundPaint.LoadRawTextureData(pixels);
            _groundPaint.Apply(false, true);
        }

        private void OnEnable()
        {
            _mpb ??= new MaterialPropertyBlock();
            EnsureBuilt();
            LoadGroundPaint();
            _shoreLines?.Dispose();
            _shoreLines = null;
            PushAll();
            if (!s_Live.Contains(this)) s_Live.Add(this);
            LiveVersion++;
        }

        private void Start()
        {
            // Attach only the small village bake. Existing authored road floors take precedence.
            if (_groundPaint != null && GetComponent<RoadFloorStreamer>() == null)
            {
                var plan = Resources.Load<TextAsset>("GroundPaint/" + _splatA.name + "Roads");
                if (plan != null)
                {
                    var roads = JsonUtility.FromJson<PaintRoads>(plan.text);
                    var host = new GameObject("Village road floor") { hideFlags = HideFlags.DontSave };
                    host.SetActive(false);
                    host.transform.SetParent(transform, false);
                    host.AddComponent<RoadFloorStreamer>().Configure(this, roads.folder, roads.chunks,
                        RoadFloorStreamer.DefaultUploadsPerFrame, RoadFloorStreamer.DefaultDecodesInFlight,
                        RoadFloorStreamer.DefaultRingChunks, null);
                    host.SetActive(true);
                }
            }
            // seat ruling s12, 11-07: all wall meshes must exist before the load-only footprint
            // qualifies the cliff coast. Start follows every scene component's OnEnable.
            if (_shoreLines == null)
                _shoreLines = TerrainShoreLineBinding.Create(_heightTexture, _heightMin, _heightMax, _worldCenter, _worldSize,
                    gameObject.scene, _splatA, _splatB, _splatC, _splatD, _splatE, _splatF);
            // The banks that own no cliff wall hang their turf lip from the ground itself (ShoreBrowLipMath).
            if (_shoreBrowLip == null && _shoreLines != null)
                _shoreBrowLip = ShoreBrowLipSurface.Create(transform, CliffFaceMixDef.ForScene(gameObject.scene.name),
                                                           _shoreLines.BrowLipRuns, _shoreLines.BrowEdgeLipRuns);
            PushAll();
        }

        private void OnDisable()
        {
            if (_meshGo != null) _meshGo.SetActive(false);
            _shoreLines?.Dispose();
            _shoreLines = null;
            ShoreBrowLipSurface.Destroy(_shoreBrowLip);
            _shoreBrowLip = null;
            if (_groundPaint != null) Destroy(_groundPaint);
            _groundPaint = null;
            s_Live.Remove(this);
            LiveVersion++;
        }

        private void OnDestroy()
        {
            static void Kill(Object o)
            {
                if (o == null) return;
                if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
            }
            Kill(_meshGo);
            Kill(_mesh);
            Kill(_runtimeMaterial);
            _meshGo = null;
            _mesh = null;
            _runtimeMaterial = null;
            _renderer = null;
        }

        private void OnValidate()
        {
            // Safe subset only: no object creation in OnValidate. The mesh rebuild (extent edits)
            // happens on the next enable; the uniform push keeps the Inspector live.
            if (_renderer != null && _mpb != null) PushAll();
        }

        private void Update()
        {
            if (!Application.isPlaying)
                return;   // edit mode pushes on enable/validate; the preview level is static
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = _refreshHz > 0f ? 1f / _refreshHz : 0.2f;
            PushWaterLevel();
        }

        private void EnsureBuilt()
        {
            if (_meshGo != null)
            {
                _meshGo.SetActive(true);
                return;
            }

            Material mat = _material;
            if (mat == null)
            {
                var shader = Shader.Find("HiddenHarbours/TerrainSplat");
                if (shader == null)
                {
                    Debug.LogWarning("[TerrainSplatSurface] HiddenHarbours/TerrainSplat shader " +
                                     "missing — ground stays on whatever sits beneath (no quad built).");
                    return;
                }
                _runtimeMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                mat = _runtimeMaterial;
            }

            // World-metre offsets from this transform (parent scale compensated) — the ADR 0023
            // overlay-quad pattern verbatim, so a scaled parent cannot distort the ground.
            Vector3 origin = transform.position;
            Vector2 min = _worldCenter - _worldSize * 0.5f;
            Vector2 max = _worldCenter + _worldSize * 0.5f;

            _mesh = new Mesh { name = "HHTerrainSplatQuad", hideFlags = HideFlags.HideAndDontSave };
            _mesh.SetVertices(new[]
            {
                new Vector3(min.x - origin.x, min.y - origin.y, 0f),
                new Vector3(max.x - origin.x, min.y - origin.y, 0f),
                new Vector3(max.x - origin.x, max.y - origin.y, 0f),
                new Vector3(min.x - origin.x, max.y - origin.y, 0f),
            });
            _mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);

            _meshGo = new GameObject("TerrainSplatQuad") { hideFlags = HideFlags.DontSave };
            _meshGo.transform.SetParent(transform, false);
            _meshGo.transform.localScale = InverseScale(transform.lossyScale);
            _meshGo.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = _meshGo.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = mat;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.lightProbeUsage = LightProbeUsage.Off;
            _renderer.allowOcclusionWhenDynamic = false;

            // Mesh renderers do not compete with sprites by sortingOrder on their own — the
            // SortingGroup ("sort as 2D") is the documented workaround (ADR 0023).
            var group = _meshGo.AddComponent<SortingGroup>();
            group.sortingOrder = _sortingOrder;
            _renderer.sortingOrder = _sortingOrder;
        }

        private void PushAll()
        {
            if (_renderer == null) return;

            _renderer.GetPropertyBlock(_mpb);
            if (_heightTexture != null)
            {
                Vector2 min = _worldCenter - _worldSize * 0.5f;
                _mpb.SetTexture(IdHeightTex, _heightTexture);
                _mpb.SetFloat(IdHeightMin, _heightMin);
                _mpb.SetFloat(IdHeightMax, _heightMax);
                _mpb.SetVector(IdHWorldMin, new Vector4(min.x, min.y, 0f, 0f));
                _mpb.SetVector(IdHWorldSize, new Vector4(_worldSize.x, _worldSize.y, 0f, 0f));
            }

            WriteLook(_mpb);
            TerrainShoreLineBinding.Disable(_mpb);
            _shoreLines?.Bind(_mpb);

            // Terrain pass 9: the relight, only when all four maps fit the detail array. A map given
            // but refused is a stale or partial build: say so once, and keep the albedo.
            bool relight = RelightLoaded;
            if (relight)
            {
                _mpb.SetTexture(IdRelightNormal, _relightNormal);
                _mpb.SetTexture(IdRelightLight, _relightLight);
                _mpb.SetTexture(IdRelightDetail, _relightDetail);
                _mpb.SetTexture(IdRelightRamp, _relightRamp);
            }
            else if (!_relightMisfitWarned && (_relightNormal != null || _relightLight != null
                                               || _relightDetail != null || _relightRamp != null))
            {
                _relightMisfitWarned = true;
                Debug.LogWarning("[TerrainSplatSurface] the relight maps do not fit the detail array " +
                                 $"(all four, as deep as the array, {RelightTileTexels}-square slices, the ramp " +
                                 $"{RelightRampWidth} wide with one or four rows per slice) — rebuild them with " +
                                 "TerrainTexArrayBuilder. The ground keeps the albedo.");
            }
            _mpb.SetFloat(IdRelightLoaded, relight ? 1f : 0f);

            // NMC H4: the road floor, only while a streamer's pool is bound and fits (no warning: a ground without
            // roads binds none, and the streamer says why it did not open).
            bool road = RoadFloorLoaded;
            if (road)
            {
                _mpb.SetTexture(IdRoadNormal, _roadNormal);
                _mpb.SetTexture(IdRoadLight, _roadLight);
                _mpb.SetTexture(IdRoadDetail, _roadDetail);
                _mpb.SetTexture(IdRoadRamp, _roadRamp);
                _mpb.SetTexture(IdRoadIndex, _roadIndex);
                _mpb.SetVector(IdRoadOrigin, _roadOrigin);
                _mpb.SetVector(IdRoadGrid, new Vector4(_roadIndex.width, _roadIndex.height, 0f, 0f));
            }
            _mpb.SetFloat(IdRoadLoaded, road ? 1f : 0f);

            PushGroundYear();
            _mpb.SetFloat(IdWaterLevel, ResolveWaterLevel());
            _renderer.SetPropertyBlock(_mpb);
            LiveVersion++;
        }

        /// <summary>The ground's look, less its height, relight and water level: the kit, the six
        /// splats, the band ladder and its meander, the weather sector and the sandbar. The ONE writer
        /// of these, for this ground's own block (<see cref="PushAll"/>) and for the sea's floor
        /// (<see cref="WriteGroundFloor"/>), so the two can never bind different values (W4-4).</summary>
        private void WriteLook(MaterialPropertyBlock mpb)
        {
            mpb.SetTexture(IdGroundPaint, _groundPaint != null ? _groundPaint : ClearSplat());
            bool detailLoaded = _detailArray256 != null;
            if (detailLoaded)
                mpb.SetTexture(IdDetailArr256, _detailArray256);
            mpb.SetFloat(IdDetailLoaded, detailLoaded ? 1f : 0f);
            mpb.SetTexture(IdSplatA, _splatA != null ? _splatA : ClearSplat());
            mpb.SetTexture(IdSplatB, _splatB != null ? _splatB : ClearSplat());
            mpb.SetTexture(IdSplatC, _splatC != null ? _splatC : ClearSplat());
            mpb.SetTexture(IdSplatD, _splatD != null ? _splatD : ClearSplat());
            mpb.SetTexture(IdSplatE, _splatE != null ? _splatE : ClearSplat());
            mpb.SetTexture(IdSplatF, _splatF != null ? _splatF : ClearSplat());

            mpb.SetFloat(IdFloorPaint, _floorPaint);
            mpb.SetFloat(IdFloorRipple, _floorRipple);
            mpb.SetFloat(IdFloorSand, _floorSand);
            mpb.SetFloat(IdFloorMarram, _floorMarram);
            mpb.SetFloat(IdFloorGrass, _floorGrass);
            mpb.SetFloat(IdFloorShingle, _floorShingle);
            mpb.SetFloat(IdWiggleMetres, _bandWiggleMetres);
            mpb.SetFloat(IdWiggleScale, _bandWiggleScale);
            mpb.SetFloat(IdDetailMetres, _bandDetailMetres);
            mpb.SetFloat(IdDetailScale, _bandDetailScale);

            mpb.SetVector(IdIslandCenter, new Vector4(_islandCenter.x, _islandCenter.y, 0f, 0f));
            mpb.SetFloat(IdIslandAspect, _islandAspect);
            mpb.SetVector(IdWeatherFacing, new Vector4(_weatherFacing.x, _weatherFacing.y, 0f, 0f));
            mpb.SetFloat(IdSectorFeather, _sectorFeather);

            mpb.SetVector(IdBarFrom, new Vector4(_barFrom.x, _barFrom.y, 0f, 0f));
            mpb.SetVector(IdBarTo, new Vector4(_barTo.x, _barTo.y, 0f, 0f));
            mpb.SetFloat(IdBarHalfWidth, _barHalfWidth);
            mpb.SetFloat(IdBarSpineHalfWidth, _barSpineHalfWidth);
            mpb.SetFloat(IdBarSpineFloor, _barSpineFloor);
        }

        /// <summary>
        /// The live ground the sea of the same region is drawn over: the one holding the SAME height
        /// texture over the same world rectangle and elevation range (<see cref="ShallowsFloorMath.SameFrame"/>),
        /// so the floor the sea draws is this ground's own, by construction, and never a guess. Null when no
        /// live ground shares the frame (a baked sea, a region with no splat ground, two regions mid-hop).
        /// </summary>
        public static TerrainSplatSurface FindSharing(Texture heightTexture, Vector2 worldMin, Vector2 worldSize,
                                                      float heightMin, float heightMax)
        {
            if (heightTexture == null) return null;
            for (int i = 0; i < s_Live.Count; i++)
            {
                TerrainSplatSurface ground = s_Live[i];
                if (ground == null || ground._heightTexture != heightTexture) continue;
                if (ShallowsFloorMath.SameFrame(ground._worldCenter - ground._worldSize * 0.5f, ground._worldSize,
                                                ground._heightMin, ground._heightMax,
                                                worldMin, worldSize, heightMin, heightMax))
                    return ground;
            }
            return null;
        }

        /// <summary>
        /// Bind this ground's look to the SEA's block (W4-4b), so the sea's floor reads the same kit,
        /// splats and ladder the ground draws with: <see cref="WriteLook"/>, the one writer, plus the
        /// values the terrain material carries, copied from this ground's own material. Never the height
        /// (the sea feeds its own, the same texture by <see cref="FindSharing"/>), never
        /// <c>_WaterLevel</c> (the sea's own) and never the relight (the floor is albedo only). With no
        /// built renderer it writes <c>_DetailLoaded</c> 0, which keeps the sea's floor off.
        /// </summary>
        public void WriteGroundFloor(MaterialPropertyBlock mpb)
        {
            Material ground = _renderer != null ? _renderer.sharedMaterial : null;
            if (ground == null)
            {
                mpb.SetFloat(IdDetailLoaded, 0f);
                return;
            }
            WriteLook(mpb);
            for (int i = 0; i < s_GroundMaterialFloats.Length; i++)
                mpb.SetFloat(s_GroundMaterialFloats[i], ground.GetFloat(s_GroundMaterialFloats[i]));
            for (int i = 0; i < s_GroundMaterialColors.Length; i++)
                mpb.SetColor(s_GroundMaterialColors[i], ground.GetColor(s_GroundMaterialColors[i]));
        }

        private void PushWaterLevel()
        {
            if (_renderer == null) return;
            _renderer.GetPropertyBlock(_mpb);
            PushGroundYear();
            _mpb.SetFloat(IdWaterLevel, ResolveWaterLevel());
            _renderer.SetPropertyBlock(_mpb);
        }

        private float ResolveWaterLevel()
        {
            if (!Application.isPlaying)
                return _previewInEditMode ? _previewTideLevel : 0f;
            var env = GameServices.Environment;
            if (env == null) return 0f;
            double now = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0;
            return env.WaterLevelAt(now);
        }

        private static Texture2D s_clearSplat;

        /// <summary>A shared 1x1 fully-transparent texture — "nothing painted". Unity's built-in
        /// blackTexture is (0,0,0,1): its alpha channel would read as material 4/8 painted at full
        /// weight everywhere. Never that.</summary>
        private static Texture2D ClearSplat()
        {
            if (s_clearSplat == null)
            {
                s_clearSplat = new Texture2D(1, 1, TextureFormat.RGBA32, false)
                {
                    name = "HHTerrainSplatClear",
                    hideFlags = HideFlags.HideAndDontSave,
                };
                s_clearSplat.SetPixel(0, 0, Color.clear);
                s_clearSplat.Apply(false, false);
            }
            return s_clearSplat;
        }

        private static Vector3 InverseScale(Vector3 s) => new Vector3(
            Mathf.Abs(s.x) > 1e-5f ? 1f / s.x : 1f,
            Mathf.Abs(s.y) > 1e-5f ? 1f / s.y : 1f,
            Mathf.Abs(s.z) > 1e-5f ? 1f / s.z : 1f);
    }
}
