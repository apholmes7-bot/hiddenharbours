using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// Publishes the Core calendar's daily cover to trees, ground and exposed facets.
    ///
    /// <para><b>Self-installing</b>, like <see cref="GrassWindBridge"/>: a
    /// <see cref="RuntimeInitializeOnLoadMethod"/> spawns one hidden <c>[DontDestroyOnLoad]</c> host
    /// before the first scene, so nobody has to place anything.</para>
    ///
    /// <para><b>Once a day, never per frame (rule 7).</b> The cover changes a step a day, so the bridge has no
    /// <c>Update</c>. It publishes when a day starts (<see cref="DayStarted"/>, whose payload IS the day),
    /// when the season turns (<see cref="SeasonChanged"/>), and when a save lands (<see cref="GameLoaded"/> —
    /// a restore SEEKS the clock without replaying the day events, so without this a load would keep the
    /// snow of the session before it). Setting a global float allocates nothing.</para>
    ///
    /// <para><b>Recomputed, never saved (rule 5).</b> The value is a pure function of the clock's
    /// <c>(Season, DayOfSeason)</c> and the owner's <see cref="FoliageSnowSettings"/>. Seam discipline
    /// (rule 4): the clock, the calendar length and the curve come through <see cref="GameServices"/> only.
    /// With no clock (EditMode, pre-boot, an art scene with no services) it publishes nothing, so the global
    /// keeps its default of 0 and the trees draw bare — exactly as they drew before this bridge existed.</para>
    ///
    /// <para><b>The plate hook.</b> <see cref="OverrideCoverage"/> pins the cover for a screenshot or a test
    /// (snow at 0 / 50 / 100 % without touching the save or the clock); <see cref="ClearOverride"/> hands the
    /// global back to the calendar.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FoliageSnowBridge : MonoBehaviour
    {
        /// <summary>The global the foliage shaders read, 0 (bare) .. 1 (full cover).</summary>
        public const string CoverageProperty = "_FoliageSnow";

        private static readonly int CoverageId = Shader.PropertyToID(CoverageProperty);

        private static readonly int Surfaces = Shader.PropertyToID("_SnowSurfaces");
        private static readonly int Dusk = Shader.PropertyToID("_SnowDusk");
        private static readonly int Coast = Shader.PropertyToID("_SnowCoast");
        private static readonly int Ground = Shader.PropertyToID("_SnowGround");
        private static readonly int EdgeGrade = Shader.PropertyToID("_SnowEdgeGrade");
        private static readonly int Shade = Shader.PropertyToID("_SnowShade");
        private static readonly int Middle = Shader.PropertyToID("_SnowMiddle");
        private static readonly int Light = Shader.PropertyToID("_SnowLight");

        private static bool _installed;
        private static bool _listening;
        private static bool _overridden;
        private static float _override;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _listening = false;
            _overridden = false;
            _override = 0f;
        }

        /// <summary>
        /// Spawn the single self-installing host before the first scene. Guarded so it never double-installs.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (_installed) return;
            _installed = true;
            var host = new GameObject("FoliageSnowBridge") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<FoliageSnowBridge>();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += SceneLoaded;
            SceneManager.sceneUnloaded += SceneUnloaded;
            Listen();
            PublishFromClock();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= SceneLoaded;
            SceneManager.sceneUnloaded -= SceneUnloaded;
            StopListening();
            RestoreSurfaceMaterials();
            if (_snowMaterial != null) Destroy(_snowMaterial);
        }

        // The yard and wharf kits ship on the default sprite material. Only swap eligible panels
        // while there is cover. Scan once at first snow, then only newly loaded scenes.
        private static readonly Dictionary<SpriteRenderer, Material> SurfaceMaterials = new();
        private static readonly int Mask = Shader.PropertyToID("_SnowMask");
        private static Material _snowMaterial;
        private static bool _snowing;
        // Seasonal colliders read the same clock decision even on a machine without a graphics device.
        internal static bool SnowOnGround => _snowing;

        // A small, transient shelter map. Rasterize north banks and hedge
        // footprints only on a scene change or first snow, never per frame.
        private static readonly List<SpriteRenderer> Shelter = new();
        private static Texture2D _banks;
        private static readonly int Banks = Shader.PropertyToID("_SnowBanks");
        private static readonly int BankRect = Shader.PropertyToID("_SnowBankRect");

        private static bool StreetFoot(string sheet) =>
            sheet.StartsWith("nmTown_", System.StringComparison.Ordinal) ||
            sheet.StartsWith("nmShed_", System.StringComparison.Ordinal) ||
            sheet.StartsWith("msBlock_", System.StringComparison.Ordinal) ||
            sheet.StartsWith("nmc_boardwalkLamp", System.StringComparison.Ordinal) ||
            sheet.StartsWith("NmcWharf_", System.StringComparison.Ordinal) ||
            sheet == "SetPiece_restaurant" || sheet == "NmcMissing_restaurantBar";

        private static void RebuildShelter()
        {
            if (_banks != null) Destroy(_banks);
            Shader.SetGlobalVector(BankRect, Vector4.zero);
            Shelter.RemoveAll(sr => sr == null || sr.sprite == null);
            if (Shelter.Count == 0) return;
            Bounds bounds = Shelter[0].bounds;
            foreach (var sr in Shelter) bounds.Encapsulate(sr.bounds);
            bounds.Expand(8);
            // Green records snow trapped against the foot of a facade or post.
            // Double resolution only when the narrow street features are present.
            bool street = Shelter.Exists(sr => StreetFoot(sr.sprite.texture.name));
            int size = street ? 1024 : 512;
            int channels = street ? 2 : 1;
            _banks = new Texture2D(size, size, street ? TextureFormat.RG16 : TextureFormat.R8, false, true)
                { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = _banks.GetRawTextureData<byte>();
            for (int i = 0; i < pixels.Length; i++) pixels[i] = 0;
            Vector2 scale = new Vector2(size / bounds.size.x, size / bounds.size.y);
            foreach (var sr in Shelter)
            {
                var b = sr.bounds;
                bool hedge = sr.sprite.texture.name.IndexOf("hedge", System.StringComparison.OrdinalIgnoreCase) >= 0;
                Vector2 centre = b.center;
                if (!hedge) centre.y = b.max.y;
                Vector2 radius = new Vector2(b.extents.x + .75f, hedge ? b.extents.y + .5f : 2f);
                bool foot = StreetFoot(sr.sprite.texture.name);
                if (foot)
                {
                    centre.y = sr.transform.position.y;
                    // Wharf sheets pad every facing to the broadest view.
                    // The footprint follows the actual wall at this heading.
                    if ((sr.sprite.texture.name.StartsWith("NmcWharf_", System.StringComparison.Ordinal) ||
                         sr.sprite.texture.name.StartsWith("nmShed_", System.StringComparison.Ordinal))
                        && sr.TryGetComponent<PolygonCollider2D>(out var wall) && wall.bounds.size.x > 0)
                    {
                        b = wall.bounds;
                        centre = new Vector2(b.center.x, b.min.y);
                    }
                    radius = new Vector2(b.extents.x + .4f, .9f);
                }
                centre = Vector2.Scale(centre - (Vector2)bounds.min, scale);
                radius = Vector2.Scale(radius, scale);
                for (int y = Mathf.Max(0, Mathf.FloorToInt(centre.y-radius.y)); y < Mathf.Min(size, centre.y+radius.y); y++)
                for (int x = Mathf.Max(0, Mathf.FloorToInt(centre.x-radius.x)); x < Mathf.Min(size, centre.x+radius.x); x++)
                {
                    float dx = (x + .5f - centre.x) / radius.x;
                    float dy = (y + .5f - centre.y) / radius.y;
                    int i = (y * size + x) * channels + (foot ? 1 : 0);
                    pixels[i] = (byte)Mathf.Max(pixels[i], 255 * Mathf.Clamp01(1 - dx*dx - dy*dy));
                }
            }
            _banks.Apply(false,true);
            Shader.SetGlobalTexture(Banks, _banks);
            Shader.SetGlobalVector(BankRect, new Vector4(bounds.min.x,bounds.min.y,1/bounds.size.x,1/bounds.size.y));
        }

        private static void RestoreSurfaceMaterials()
        {
            foreach (var pair in SurfaceMaterials)
                if (pair.Key != null && pair.Key.sharedMaterial == _snowMaterial)
                    pair.Key.sharedMaterial = pair.Value;
            SurfaceMaterials.Clear();
            Shelter.Clear();
            RebuildShelter();
            _snowing = false;
        }

        private static void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!_snowing) return;
            BindMasks(scene);
            RebuildShelter();
        }

        private static void SceneUnloaded(Scene scene)
        {
            if (Shelter.RemoveAll(sr => sr == null || sr.gameObject.scene == scene) > 0)
                RebuildShelter();
            if (SurfaceMaterials.Count == 0) return;
            var gone = new List<SpriteRenderer>();
            foreach (var sr in SurfaceMaterials.Keys)
                if (sr == null || sr.gameObject.scene == scene) gone.Add(sr);
            foreach (var sr in gone) SurfaceMaterials.Remove(sr);
        }

        private static void BindMasks(Scene scene)
        {
            bool creek = scene.name == "NineMileCreek";
            var masks = new Dictionary<Texture2D, Texture2D>();
            var sprites = new List<SpriteRenderer>();
            var block = new MaterialPropertyBlock();
            foreach (var root in scene.GetRootGameObjects())
            {
                root.GetComponentsInChildren(true, sprites);
                foreach (var sr in sprites)
                {
                    if (sr.sprite == null || sr.sprite.texture == null) continue;
                    Texture2D source = sr.sprite.texture;
                    if (StreetFoot(source.name) && !source.name.EndsWith("_glow", System.StringComparison.Ordinal)
                        && !source.name.EndsWith("_night", System.StringComparison.Ordinal))
                        Shelter.Add(sr);
                    if (!masks.TryGetValue(source, out var mask))
                    {
                        string sheet = source.name;
                        if (sheet == "CmbYard_CanteenShut") sheet = "CmbShore_Canteen";
                        if (creek || sheet.StartsWith("Cmb", System.StringComparison.Ordinal) ||
                            sheet.StartsWith("Rpt", System.StringComparison.Ordinal) ||
                            sheet.StartsWith("Village_", System.StringComparison.Ordinal) ||
                            sheet.StartsWith("Yard_", System.StringComparison.Ordinal) ||
                            sheet.StartsWith("NmcCreek_creekHouse_", System.StringComparison.Ordinal) ||
                            sheet.StartsWith("TavernStreet_", System.StringComparison.Ordinal))
                            mask = Resources.Load<Texture2D>("HouseSnow/" + sheet);
                        masks.Add(source, mask);
                    }
                    // Town masks span the entire sheet in normalized UV space,
                    // including padding. Large, multi-facing sheets use fewer texels.
                    if (mask == null || (!creek && (mask.width != source.width || mask.height != source.height))) continue;
                    bool yard = !sr.TryGetComponent<SpriteLightBinder>(out _);
                    if (!creek && yard && !sr.TryGetComponent<YSortSprite>(out _))
                        continue;
                    if (yard && !SurfaceMaterials.ContainsKey(sr))
                    {
                        if (_snowMaterial == null)
                            _snowMaterial = new Material(Shader.Find("HiddenHarbours/LitSprite"));
                        SurfaceMaterials.Add(sr, sr.sharedMaterial);
                        sr.sharedMaterial = _snowMaterial;
                    }
                    if (mask.name.StartsWith("Village_", System.StringComparison.Ordinal) ||
                        mask.name.StartsWith("NmcCreek_", System.StringComparison.Ordinal) ||
                        mask.name.IndexOf("hedge", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        mask.name == "TavernStreet_smokehouse")
                        Shelter.Add(sr);
                    sr.GetPropertyBlock(block);
                    block.SetTexture(Mask, mask);
                    sr.SetPropertyBlock(block);
                }
            }
        }

        /// <summary>Subscribe the day events, once. Internal so a test can drive the event path without a
        /// frame (EditMode never calls <c>OnEnable</c>).</summary>
        internal static void Listen()
        {
            if (_listening) return;
            _listening = true;
            EventBus.Subscribe<DayStarted>(OnDayStarted);
            EventBus.Subscribe<SeasonChanged>(OnSeasonChanged);
            EventBus.Subscribe<GameLoaded>(OnGameLoaded);
        }

        internal static void StopListening()
        {
            if (!_listening) return;
            _listening = false;
            EventBus.Unsubscribe<DayStarted>(OnDayStarted);
            EventBus.Unsubscribe<SeasonChanged>(OnSeasonChanged);
            EventBus.Unsubscribe<GameLoaded>(OnGameLoaded);
        }

        private static void OnDayStarted(DayStarted e) => Publish(e.Season, e.DayOfSeason, e.Year);
        private static void OnSeasonChanged(SeasonChanged _) => PublishFromClock();
        private static void OnGameLoaded(GameLoaded _) => PublishFromClock();

        /// <summary>
        /// The cover the trees wear on this calendar day: the owner's curve through
        /// <see cref="GameServices.FoliageSnow"/> and <see cref="GameServices.DaysPerSeason"/>, unless a plate
        /// has pinned it with <see cref="OverrideCoverage"/>.
        /// </summary>
        public static float CoverageFor(Season season, int dayOfSeason)
        {
            if (_overridden) return _override;
            return GameServices.SnowFor(season, dayOfSeason, GameServices.Clock?.Year ?? 1).Cover;
        }

        /// <summary>Publish the cover for a calendar day. What <see cref="DayStarted"/> calls, with its own payload.</summary>
        public static void Publish(Season season, int dayOfSeason)
            => Publish(season, dayOfSeason, GameServices.Clock?.Year ?? 1);

        private static void Publish(Season season, int day, int year)
            => SetCover(_overridden ? _override : GameServices.SnowFor(season, day, year).Cover);

        private static void SetCover(float cover)
        {
            Shader.SetGlobalFloat(CoverageId, cover);
            PlantYear.Apply();
            if (Application.isPlaying && (cover > 0f) != _snowing)
            {
                if (cover <= 0f) RestoreSurfaceMaterials();
                else
                {
                    _snowing = true;
                    for (int i = 0; i < SceneManager.sceneCount; i++)
                    {
                        var scene = SceneManager.GetSceneAt(i);
                        if (scene.isLoaded) BindMasks(scene);
                    }
                    RebuildShelter();
                }
            }
            if (cover <= 0f)
            {
                Shader.SetGlobalVector(EdgeGrade, Vector4.zero);
                return;
            }
            var s = GameServices.FoliageSnow;
            Shader.SetGlobalVector(Coast, new Vector4(s.SpringHighWater, s.TideMargin, 1f / Mathf.Max(0.1f, s.DriftMetres), 0));
            Shader.SetGlobalVector(Ground, new Vector4(s.SandCover, s.StoneCover, s.TrackWeight, s.BuriedPlantMetres));
            Shader.SetGlobalVector(Surfaces, new Vector4(s.RoofOpacity, s.DeckOpacity, s.ClearedFraction, s.MinFacetUp));
            Shader.SetGlobalVector(Dusk, s.DuskSnow.linear);
            GradeSnow(Shader.GetGlobalColor("_DayNightTint"));
        }

        // The overlay multiplies after the snow has been drawn. Cancel its warm cast
        // on snow alone, using the sky's brightest channel for the available light.
        // Local lamp pools and the unmodified world tint still do their own work.
        internal static void GradeSnow(Color tint)
        {
            if (Published <= 0f) return;
            var s = GameServices.FoliageSnow;
            Color gain = Color.white;
            if (tint.r > tint.b && tint.b > 0f)
            {
                Color sky = Color.Lerp(Color.white, s.DuskSnow, (tint.r - tint.b) / tint.r);
                Color linear = tint.linear;
                gain = sky.linear * new Color(1f, linear.r / Mathf.Max(linear.g, 1e-4f),
                                              linear.r / Mathf.Max(linear.b, 1e-4f));
            }
            // Preserve each rig's snow ramp. Zero is the identity before first publish.
            Shader.SetGlobalVector(EdgeGrade, gain - Color.white);
            Shader.SetGlobalVector(Shade, s.SnowShade.linear * gain);
            Shader.SetGlobalVector(Middle, s.SnowMiddle.linear * gain);
            Shader.SetGlobalVector(Light, s.SnowLight.linear * gain);
        }

        /// <summary>
        /// Publish the cover for the day the clock is on. With no clock this publishes nothing (the global
        /// keeps what it had, 0 unless something set it) — unless a plate override is live, which wins.
        /// </summary>
        public static void PublishFromClock()
        {
            var clock = GameServices.Clock;
            if (clock != null) Publish(clock.Season, clock.DayOfSeason);
            else if (_overridden) SetCover(_override);
        }

        /// <summary>
        /// Pin the cover for a plate or a test (clamped to 0..1), and publish it now. The clock and the
        /// save are untouched; the day events keep firing but publish the pinned value until
        /// <see cref="ClearOverride"/>.
        /// </summary>
        public static void OverrideCoverage(float coverage01)
        {
            _overridden = true;
            _override = Mathf.Clamp01(coverage01);
            SetCover(_override);
        }

        /// <summary>
        /// Hand the global back to the calendar: republish from the clock, or back to the bare 0 when there
        /// is no clock (the pinned value must not outlive the plate that set it).
        /// </summary>
        public static void ClearOverride()
        {
            _overridden = false;
            if (GameServices.Clock != null) PublishFromClock();
            else SetCover(0f);
        }

        /// <summary>True while a plate has the cover pinned.</summary>
        public static bool IsOverridden => _overridden;

        /// <summary>The value the shaders read right now.</summary>
        public static float Published => Shader.GetGlobalFloat(CoverageId);
    }
}
