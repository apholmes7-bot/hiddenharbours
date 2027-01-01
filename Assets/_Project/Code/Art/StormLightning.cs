using UnityEngine;
using UnityEngine.Rendering;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>Lightning in the worst of a storm</b>: now and then the cloud on the weather's side lights up, the picture
    /// lifts softly from that side, and seldom a bolt is drawn over open water. Seen only: it touches nothing and is
    /// never saved. When it comes is <see cref="LightningMath"/>'s, from the world's seed and the game's time.
    ///
    /// <para>Soft on the eyes: one swell of light each time, a lift of what is already there and never a white
    /// screen, at least a second between two, and the player's own setting (<see cref="GameSettings.StormFlashes"/>).
    /// The thunder hears <see cref="LightningSeen"/>, which is raised whatever that setting is.</para>
    ///
    /// <para>Installs itself. Between strikes it does one division a frame; its three sprites are off.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StormLightning : MonoBehaviour
    {
        /// <summary>Over the day and night's cover, under the lamps' own light.</summary>
        public const int SortingOrder = SortingBands.SunShade + 1;
        private const string MaterialPath = "Weather/StormFlash", GlowMaterialPath = "Weather/StormGlow";
        private const float DepthOffset = 0.03f, Overscan = 1.25f;
        private const int Bolts = 5, BoltWide = 192, BoltTall = 448, CrossWide = 384, CrossTall = 232, CrossFrom = 24, PixelsPerMetre = 32, Tries = 14;
        /// <summary>A step longer than this is a sleep, a load or a skipped hour, not time passing before his eyes.</summary>
        private const double LongestStepSeconds = 1.0;

        private static readonly int IdLevel = Shader.PropertyToID("_FlashLevel");
        private static readonly int IdLook = Shader.PropertyToID("_FlashLook");
        private static readonly int IdToward = Shader.PropertyToID("_FlashToward");
        private static readonly int IdTint = Shader.PropertyToID("_FlashTint");

        private static bool _installed;
        public static StormLightning Instance { get; private set; }

        private StormLightningDef _def;
        private Renderer _lift, _glow;
        private SpriteRenderer _bolt, _landing;
        private Sprite _landed;
        private Mesh _quad;
        private readonly Sprite[] _bolts = new Sprite[Bolts * 2];   // the ones that stand, then the ones that cross
        private MaterialPropertyBlock _block;
        private double _last = double.NaN;
        private float _age = -1f, _sinceFlash = float.MaxValue;
        private LightningStrike _strike;
        private Vector2 _toward;
        private float _share;
        private bool _boltUp;

        public StormLightningDef Def { get => _def; set => _def = value; }
        /// <summary>The light on the picture now, 0 .. 1 of a near strike's.</summary>
        public float Light { get; private set; }
        public bool Showing => _lift != null && _lift.enabled;
        public bool BoltShowing => _bolt != null && _bolt.enabled;
        public int Flashes { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (_installed) return;
            _installed = true;
            var host = new GameObject("StormLightning") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<StormLightning>();
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            _def = Resources.Load<StormLightningDef>(StormLightningDef.ResourcePath);
            _block = new MaterialPropertyBlock();
            gameObject.AddComponent<SortingGroup>().sortingOrder = SortingOrder;
            _quad = Quad();
            _lift = Part("lift", Resources.Load<Material>(MaterialPath), 0);
            _glow = Part("glow", Resources.Load<Material>(GlowMaterialPath), 1);
            var go = new GameObject("bolt");
            go.transform.SetParent(transform, false);
            _bolt = go.AddComponent<SpriteRenderer>();
            _bolt.sortingOrder = SortingBands.SunShade + 2;   // so high that the sun's shade passes it over: light throws no shadow
            _bolt.enabled = false;
            go = new GameObject("landing");
            go.transform.SetParent(transform, false);
            _landing = go.AddComponent<SpriteRenderer>();
            _landing.sortingOrder = SortingBands.SunShade + 1;
            _landing.enabled = false;
        }

        private void OnEnable() => RenderPipelineManager.beginCameraRendering += OnCamera;

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnCamera;
            Hide();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Discard(_quad);
            foreach (Sprite s in _bolts) DiscardSheet(s);
            DiscardSheet(_landed);
        }

        private static void DiscardSheet(Sprite s)
        {
            if (s == null) return;
            Texture2D t = s.texture;
            Discard(s);
            Discard(t);
        }

        private static void Discard(Object made)
        {
            if (made == null) return;
            if (Application.isPlaying) Destroy(made); else DestroyImmediate(made);
        }

        private void Update() => Step(WallFrame.DeltaSeconds);

        /// <summary>One frame. The strike's own light runs in real time, so a pause never holds the picture lit.</summary>
        public void Step(float wallSeconds)
        {
            if (_sinceFlash < float.MaxValue) _sinceFlash += wallSeconds;
            if (_age >= 0f)
            {
                _age += wallSeconds;
                float light = LightningMath.Light01(_age, _def);
                if (light <= 0f && _age > _def.RiseSeconds) Hide();
                else Light = light * _share;
            }

            IGameClock clock = GameServices.Clock;
            if (_def == null || clock == null) { _last = double.NaN; return; }
            double now = clock.TotalSeconds, before = _last;
            _last = now;
            if (clock.IsPaused || !(now > before) || now - before > LongestStepSeconds) return;

            long slot = LightningMath.SlotOf(now, _def);
            Look(slot, before, now);
            long earlier = LightningMath.SlotOf(before, _def);
            if (earlier != slot) Look(earlier, before, now);
        }

        private void Look(long slot, double before, double now)
        {
            IEnvironmentService env = GameServices.Environment;
            if (env == null) return;
            LightningStrike strike = LightningMath.InSlot(slot, env.WorldSeed, _def);
            if (strike.AtSeconds <= before || strike.AtSeconds > now) return;

            Vector2 wind = LocalWeather.Shade(env.Sample()).WindVector;
            LocalSquall squall = LocalWeather.Squall;
            float front = squall.Darkness01 > 0f ? squall.Loom01 : 0f;
            float storm = LightningMath.Storm01(VisibleRain.Intensity01, wind.magnitude, _def);
            if (!LightningMath.Seen(in strike, storm, front, _def, out strike)) return;
            // The weather lies where the front stands; with no front, where the wind comes from.
            Vector2 toward = squall.Loom01 > 0f && squall.Toward != Vector2.zero ? squall.Toward
                           : wind.sqrMagnitude > 0.01f ? -wind.normalized : Vector2.up;
            Strike(in strike, toward);
        }

        /// <summary>Make a strike now. False when the last flash is too close behind.</summary>
        public bool Strike(in LightningStrike strike, Vector2 weatherToward)
        {
            if (_def == null || _sinceFlash < Mathf.Max(LightningMath.GapFloorSeconds, _def.LeastGapSeconds)) return false;
            _sinceFlash = 0f;
            _strike = strike;
            _toward = Turn(weatherToward.sqrMagnitude > 0f ? weatherToward.normalized : Vector2.up, strike.Aside * _def.SpreadDegrees);
            EventBus.Publish(new LightningSeen(strike, _toward, LightningMath.ThunderAfterSeconds(strike.DistanceMetres, _def)));

            _share = LightningMath.SettingShare(GameSettings.StormFlashes, _def) * LightningMath.DistanceShare(strike.DistanceMetres, _def)
                   * (PlayerStorey.Indoors ? _def.IndoorsShare : 1f);
            if (_share <= 0f) return true;
            Flashes++;
            _age = 0f;
            Light = 0f;
            _boltUp = strike.Bolt && !PlayerStorey.Indoors && PlaceBolt(AmbientGlobals.ResolveCamera());
            return true;
        }

        private static Vector2 Turn(Vector2 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        private void Hide()
        {
            _age = -1f;
            Light = 0f;
            _boltUp = false;
            if (_lift != null) _lift.enabled = false;
            if (_glow != null) _glow.enabled = false;
            if (_bolt != null) _bolt.enabled = false;
            if (_landing != null) _landing.enabled = false;
        }

        private void LateUpdate() => Place(AmbientGlobals.ResolveCamera());

        private void OnCamera(ScriptableRenderContext context, Camera cam)
        {
            if (_age >= 0f && cam != null && cam.cameraType == CameraType.Game) Place(cam);
        }

        /// <summary>Lay the light over what the camera sees.</summary>
        public void Place(Camera cam)
        {
            if (_age < 0f || Light <= 0f || cam == null || !cam.orthographic || _lift == null || _glow == null) return;
            Transform ct = cam.transform;
            float halfHeight = cam.orthographicSize, halfWidth = halfHeight * cam.aspect;
            transform.SetPositionAndRotation(ct.position + ct.forward * (cam.nearClipPlane + DepthOffset), ct.rotation);
            var scale = new Vector3(2f * halfWidth * Overscan, 2f * halfHeight * Overscan, 1f);
            _lift.transform.localScale = scale;
            _glow.transform.localScale = scale;

            float along = Mathf.Abs(_toward.x) * halfWidth + Mathf.Abs(_toward.y) * halfHeight;
            float lift = Mathf.Lerp(_def.NightLift, _def.DayLift, AmbientGlobals.Brightness);
            _block.Clear();
            _block.SetColor(IdTint, _def.Tint);
            _block.SetVector(IdToward, new Vector4(_toward.x, _toward.y, Mathf.Max(0.01f, along), _strike.Seed % 977));
            _block.SetVector(IdLook, new Vector4(_def.AwaySide, 1f / Mathf.Max(0.5f, _def.CloudMetres), PixelsPerMetre, 0f));
            _block.SetFloat(IdLevel, lift * Light);
            _lift.SetPropertyBlock(_block);
            _block.SetFloat(IdLevel, _def.CloudGlow * Light);
            _glow.SetPropertyBlock(_block);
            _lift.enabled = true;
            _glow.enabled = true;

            _bolt.enabled = _boltUp;
            _landing.enabled = _boltUp && _lands;
            if (_boltUp)
            {
                Color c = _def.BoltTint;
                c.a = Mathf.Clamp01(_def.BoltAlpha * Light);
                _bolt.color = c;
                _bolt.transform.position = new Vector3(_boltFoot.x, _boltFoot.y, transform.position.z);
                _landing.color = c;
                _landing.transform.position = _bolt.transform.position + new Vector3(_bolt.flipX ? -_footAside : _footAside, 0f, 0f);
            }
        }

        /// <summary>Stand the bolt over open water in the far part of the view, clear of the player. No such water in
        /// view: no bolt, only the light.</summary>
        private bool PlaceBolt(Camera cam)
        {
            ITidalTerrain ground = GameServices.TidalTerrain;
            IEnvironmentService env = GameServices.Environment;
            IGameClock clock = GameServices.Clock;
            if (cam == null || !cam.orthographic || ground == null || env == null || clock == null) return false;
            float level = env.WaterLevelAt(clock.TotalSeconds);
            Vector2 centre = cam.transform.position;
            float halfHeight = cam.orthographicSize, halfWidth = halfHeight * cam.aspect, tall = BoltTall / (float)PixelsPerMetre;
            Transform who = GameServices.PlayerTransform;
            Vector2 he = who != null ? (Vector2)who.position : centre;
            _lands = _def.BoltLands;
            for (int i = 0; i < Tries; i++)
            {
                float x = AmbientParticleMath.Hash01(_strike.Seed & 0xffff, 11 + i) * 2f - 1f;
                float y = AmbientParticleMath.Hash01(_strike.Seed & 0xffff, 47 + i);
                bool left = _toward.x < 0f;
                Vector2 foot, over;
                if (_lands)
                {
                    // Far up the view, and never lower than the top of the bolt can reach the top of it.
                    float lowest = Mathf.Max(0.22f * halfHeight, halfHeight - tall + 0.5f);
                    over = foot = centre + new Vector2(x * 0.85f * halfWidth, Mathf.Lerp(lowest, Mathf.Max(lowest, 0.5f * halfHeight), y));
                }
                else
                {
                    // Across the far corner on the weather's side: in at the top of the view and out at its side.
                    float reach = Mathf.Lerp(4.5f, 6.5f, y), side = left ? -1f : 1f;
                    foot = centre + new Vector2(side * (halfWidth - reach), halfHeight + 0.25f);
                    over = centre + new Vector2(side * (halfWidth - reach * 0.5f), halfHeight - reach * 0.4f);
                }
                if ((over - he).sqrMagnitude < _def.BoltClearMetres * _def.BoltClearMetres) continue;
                if (!Open(ground, over, level)) continue;
                int which = _strike.Seed % Bolts + (_lands ? 0 : Bolts);
                if (_bolts[which] == null) _bolts[which] = Sheet(which % Bolts, !_lands, out _footOf[which]);
                _footAside = _footOf[which];
                if (_landed == null) _landed = LandingSheet();
                _landing.sprite = _landed;
                _bolt.sprite = _bolts[which];
                _bolt.flipX = _lands ? (_strike.Seed & 1024) != 0 : left;
                float snap = PixelsPerMetre;
                _boltFoot = new Vector2(Mathf.Round(foot.x * snap) / snap, Mathf.Round(foot.y * snap) / snap);
                return true;
            }
            return false;
        }

        private bool _lands;
        private float _footAside;   // metres the trunk's foot stands to the side of the sheet's middle
        private readonly float[] _footOf = new float[Bolts * 2];
        private Vector2 _boltFoot;
        /// <summary>Where the last bolt drawn stood, for tests.</summary>
        public Vector2 BoltFoot => _boltFoot;

        private static bool Open(ITidalTerrain ground, Vector2 at, float level)
        {
            const float Deep = 0.4f, Room = 2.5f;
            return ground.ElevationAt(at) < level - Deep
                && ground.ElevationAt(at + new Vector2(Room, 0f)) < level - Deep
                && ground.ElevationAt(at - new Vector2(Room, 0f)) < level - Deep
                && ground.ElevationAt(at - new Vector2(0f, Room)) < level - Deep;
        }

        // ==== the drawing ===================================================================================

        private Renderer Part(string partName, Material material, int order)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = _quad;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.sortingOrder = order;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.enabled = false;
            return r;
        }

        private static Mesh Quad()
        {
            var mesh = new Mesh { name = "StormFlash" };
            mesh.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);
            return mesh;
        }

        private static Sprite Sheet(int which, bool crossing, out float footAside)
        {
            byte[] px = DrawBolt(which, crossing, out int wide, out int tall);
            int foot = System.Array.IndexOf(px, (byte)255, 0, wide);
            footAside = crossing || foot < 0 ? 0f : (foot + 1 - wide * 0.5f) / PixelsPerMetre;
            return Drawn("Storm.Bolt" + which, px, wide, tall,
                         crossing ? new Vector2(CrossFrom / (float)CrossWide, 1f) : new Vector2(0.5f, 0f));
        }

        private static Sprite Drawn(string sheet, byte[] px, int wide, int tall, Vector2 pivot)
        {
            var tex = new Texture2D(wide, tall, TextureFormat.RGBA32, false, true)
            {
                name = sheet, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
            };
            var colours = new Color32[px.Length];
            for (int i = 0; i < px.Length; i++) colours[i] = new Color32(255, 255, 255, px[i]);
            tex.SetPixels32(colours);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, wide, tall), pivot, PixelsPerMetre, 0, SpriteMeshType.FullRect);
        }

        /// <summary>A bolt on the game's own pixels, rows from the bottom up: a jagged trunk two pixels wide, and a few
        /// short crooked branches that leave it low down, so the root of each is in view with it. One that stands
        /// reaches its foot; one that crosses runs out at the side.</summary>
        public static byte[] DrawBolt(int which, bool crossing, out int wide, out int tall)
        {
            wide = crossing ? CrossWide : BoltWide;
            tall = crossing ? CrossTall : BoltTall;
            var px = new byte[wide * tall];
            if (crossing) Run(px, wide, which * 31 + 7, CrossFrom, 0, tall - 1, -1.2f, true, false, 60, tall - 30);
            else Run(px, wide, which * 31 + 7, wide * 0.5f, 0, tall - 1, AmbientParticleMath.Hash01(which, 3) * 0.5f - 0.25f, true, true, 34, 118);
            return px;
        }

        // From the top down, in short legs that change their minds.
        private static void Run(byte[] px, int wide, int seed, float x, int bottom, int top, float drift, bool trunk, bool home, int branchLow, int branchHigh)
        {
            float side = AmbientParticleMath.Hash01(seed, 999) < 0.5f ? 1f : -1f;
            int tall = Mathf.Max(1, top - bottom);
            for (int y = top, leg = 0; y >= bottom;)
            {
                int length = trunk ? 5 + (int)(AmbientParticleMath.Hash01(seed, leg * 4) * 17f) : 3 + (int)(AmbientParticleMath.Hash01(seed, leg * 4) * 8f);
                float turn = AmbientParticleMath.Hash01(seed, leg * 4 + 1), slope = drift;
                if (trunk) slope += (turn * 2f - 1f) * 1.25f - (home ? (wide * 0.5f - x) / wide * 2.4f : 0f);   // it comes back to its own line
                else { side = -side; slope += side * (0.35f + 0.8f * turn); }
                for (int k = 0; k < length && y >= bottom; k++, y--, x -= slope)
                {
                    float down = (top - y) / (float)tall;
                    int width = trunk || down < 0.55f ? 2 : 1;
                    float bright = trunk ? 1f : 0.85f - 0.35f * down;
                    // A leg flatter than one pixel a row is filled along the row, so the line never breaks.
                    int fill = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(slope)));
                    for (int gap = 0; gap < fill; gap++) Put(px, wide, (int)(x - Mathf.Sign(slope) * gap), y, width, bright);
                }
                leg++;
                if (trunk && y > bottom + branchLow && y < bottom + branchHigh && AmbientParticleMath.Hash01(seed, leg * 4 + 2) < 0.5f)
                    Run(px, wide, seed + 101 * leg, x, y - 22 - (int)(AmbientParticleMath.Hash01(seed, leg * 4 + 3) * 34f), y,
                        (home ? 0f : drift) + (slope > drift ? -1f : 1f), false, false, 0, 0);
            }
        }

        // Where it meets the sea: a flat lit patch, and under it the bolt's own light broken up on the chop.
        private static Sprite LandingSheet()
        {
            const int Wide = 128, Tall = 96, Middle = 78;
            var px = new byte[Wide * Tall];
            for (int y = 0; y < Tall; y++)
                for (int x = 0; x < Wide; x++)
                {
                    float dx = (x - Wide * 0.5f) / 52f, dy = (y - Middle) / 11f, lit = 1f - Mathf.Sqrt(dx * dx + dy * dy);
                    float order = ((x & 1) == (y & 1) ? (x & 1) * 0.25f : 0.5f + (y & 1) * 0.25f);
                    if (lit > 0f) px[y * Wide + x] = (byte)(200f * Mathf.Clamp01(Mathf.Floor(lit * lit * 7f + order) / 7f));
                }
            for (int y = Middle - 4; y > 2; y -= 2)
            {
                float down = (Middle - y) / (float)Middle;
                if (AmbientParticleMath.Hash01(y, 71) < 0.15f + 0.45f * down) continue;   // the chop breaks it, more the nearer
                int half = 1 + (int)(AmbientParticleMath.Hash01(y, 73) * (2f + 5f * down));
                int at = Wide / 2 + (int)((AmbientParticleMath.Hash01(y, 79) - 0.5f) * (3f + 12f * down));
                byte lit = (byte)(190f * (1f - down) * (1f - down * 0.5f));
                for (int x = at - half; x < at + half; x++)
                    for (int thick = 0; thick < 2; thick++)
                        if (x >= 0 && x < Wide) px[(y + thick) * Wide + x] = (byte)Mathf.Max(px[(y + thick) * Wide + x], lit);
            }
            return Drawn("Storm.Landing", px, Wide, Tall, new Vector2(0.5f, Middle / (float)Tall));
        }

        private static void Put(byte[] px, int wide, int x, int y, int width, float bright)
        {
            for (int c = -1; c <= width; c++)
            {
                int at = x + c;
                if (at < 0 || at >= wide || y < 0 || (y + 1) * wide > px.Length) continue;
                bool core = c >= 0 && c < width;
                if (!core && width < 2) continue;
                byte v = (byte)(255f * bright * (core ? 1f : 0.35f));
                int i = y * wide + at;
                if (px[i] < v) px[i] = v;
            }
        }
    }
}
