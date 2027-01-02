using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>A lit room's even light.</b> The day/night overlay multiplies the whole frame by the evening or
    /// night tint, and a lamp's ground pool only scales what is already there, so a lit room seen through
    /// its cutaway carried the full outdoor tint everywhere between its pools: deep orange at dusk, near
    /// black at midnight. This gives the room's own pixels an ambient of their own while its lamps are lit
    /// (<see cref="LightMath.RoomAmbientFactor"/>): part of the tint's hue taken out toward a pale warm room
    /// light, and a floor of brightness on dark nights. The lamps' pools still add their brighter patches on
    /// top, and spend no extra slots.
    ///
    /// <para><b>It stops at the walls because it is drawn THROUGH THE ROOM SHEET.</b> It sits on the room's
    /// own sprite (the floor and far walls the cutaway shows) and draws that same sprite once more, just
    /// above the day/night overlay, with a multiply that clips on the sheet's alpha. So exactly the pixels
    /// the room sheet covers (with the furniture and the people standing on them) take the room light, and
    /// not one pixel of the ground outside. It knows nothing of the building that owns the room: it watches
    /// the one renderer it was put on, and is lit by the lamps marked <see cref="SceneLight.Indoor"/> whose
    /// foot stands on it.</para>
    ///
    /// <para><b>Lamps out, nothing.</b> No lit indoor lamp on the room, or the room not shown (the player
    /// outside, the roof on), and its renderer is off and it does no work beyond that one check. It eases
    /// in by the lamps' own night gate, so the room follows the outdoor grade until they come on. Visual
    /// only; nothing saved, nothing allocated per frame. Dialled on the <see cref="LampShadowProfile"/>.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class RoomAmbient : MonoBehaviour
    {
        /// <summary>One rung over the day/night tint (<see cref="SortingBands.WorldTint"/>) and under the sun's
        /// shade and the lamps: a multiply that commutes with the tint and must not dim a lamp's glow.</summary>
        public const int SortingOrder = SortingBands.WorldTint + 1;

        /// <summary>Before the lamp pools' LateUpdate (default order 0), so a pool reads this frame's room.</summary>
        public const int ExecutionOrder = -10;

        private const string ShaderName = "HiddenHarbours/RoomAmbient";
        private const string MaterialPath = "RoomAmbient";              // Resources/RoomAmbient.mat
        private const string ProfileResourcePath = "LampShadowProfile";
        private const float CycleActiveLuminance = 0.001f;              // LampPoolSystem's "no cycle running"

        private static readonly int IdDayNightTint = Shader.PropertyToID("_DayNightTint");
        private static readonly int IdRoomFactor = Shader.PropertyToID("_RoomFactor");
        private static readonly int IdCutoff = Shader.PropertyToID("_Cutoff");

        private static readonly int IdFigureLight = Shader.PropertyToID("_HHRoomFigure");
        private static readonly int IdFigureSheet = Shader.PropertyToID("_HHRoomSheet");
        private static readonly int IdFigureFoot = Shader.PropertyToID("_HHRoomFoot");
        private static readonly int IdStagePool = Shader.PropertyToID("_StagePool");
        private static readonly int IdStageLift = Shader.PropertyToID("_StageLift");

        private static readonly List<RoomAmbient> s_Lit = new List<RoomAmbient>();
        private static Material s_Material;
        private static LampShadowProfile s_Profile;

        [Tooltip("The room sheet this lights (the cutaway's floor and far walls). Empty = the sprite on this " +
                 "same GameObject.")]
        [SerializeField] private SpriteRenderer _room;

        [Tooltip("While this room is lit its walls stop lamps both ways: no lamp or lamp shadow from outdoors falls on " +
                 "the room's picture, and none of its own falls on the ground outside. For a room with a road lamp close " +
                 "by its front, whose pool is worked out for the dark road and washes a lit room out white.")]
        [SerializeField] private bool _wallsStopLamps;

#if UNITY_EDITOR
        /// <summary>Per-room filming choice. Set to null to resume the shared profile.</summary>
        public LampShadowProfile.FigureLook? CaptureFigureLook { get; set; }
#endif

        private SpriteRenderer _light;
        private MaterialPropertyBlock _mpb;
        private Bounds _bounds;
        private Sprite _boundsSprite;
        private string _sheetName;
        private Vector4 _figureLight;
        private Vector2 _localLo, _localHi;
        private Texture2D _sheetTexture;
        private Vector4 _sheetUv, _sheetUvNow;
        private float _cutoff;
        private Color _ambientTint;
        private Vector3 _factor = Vector3.one;

        /// <summary>The room sheet this lights.</summary>
        public SpriteRenderer Room => _room;
        /// <summary>While the room is lit its walls stop lamps both ways: lamps outdoors and their shadows stay off its
        /// picture, its own lamps and theirs stay on it.</summary>
        public bool WallsStopLamps { get => _wallsStopLamps; set => _wallsStopLamps = value; }
        /// <summary>The factor its pixels were last multiplied by (1,1,1 while unlit).</summary>
        public Vector3 Factor => _factor;
        /// <summary>The world rectangle of the room sheet (its whole texture rect), as last measured.</summary>
        public Bounds Edge => _bounds;
        /// <summary>The room's ambient: the tint times this room's factor (what a lamp in it sits on).</summary>
        public Color AmbientTint => _ambientTint;
        /// <summary>The sheet's texture, for an exact alpha test (null: test the rectangle only).</summary>
        public Texture2D SheetTexture => _sheetTexture;
        /// <summary>UV min (xy) and max (zw) of <see cref="Edge"/> on <see cref="SheetTexture"/>, flips applied.</summary>
        public Vector4 SheetUv => _sheetUvNow;
        /// <summary>The sheet alpha above which a pixel is the room's (the same cut the room light draws by).</summary>
        public float MaskCutoff => _cutoff;
        /// <summary>Is it lighting its room now?</summary>
        public bool IsLit => _light != null && _light.enabled;
        /// <summary>The rooms lit this frame (read by the lamp pools).</summary>
        public static IReadOnlyList<RoomAmbient> Lit => s_Lit;

        /// <summary>Put a room light on <paramref name="room"/> (once). For a room builder or a fixture.</summary>
        public static RoomAmbient Attach(SpriteRenderer room)
        {
            if (room == null) return null;
            var ambient = room.GetComponent<RoomAmbient>();
            if (ambient == null) ambient = room.gameObject.AddComponent<RoomAmbient>();
            ambient._room = room;
            return ambient;
        }

        /// <summary>
        /// The lit room a lamp standing at <paramref name="foot"/> is in: its <see cref="AmbientTint"/> is what
        /// the lamp should treat as its night INSIDE the room, and its sheet (<see cref="Edge"/>,
        /// <see cref="SheetTexture"/>, <see cref="SheetUv"/>, <see cref="MaskCutoff"/>) says exactly where
        /// inside is, so the pool's spill on the ground outside is untouched. False anywhere else.
        /// </summary>
        public static bool TryRoomAt(Vector2 foot, out RoomAmbient room)
        {
            for (int i = 0; i < s_Lit.Count; i++)
            {
                RoomAmbient r = s_Lit[i];
                if (r != null && Contains2D(r._bounds, foot))
                {
                    room = r;
                    return true;
                }
            }
            room = null;
            return false;
        }

        /// <summary>The lit room whose walls stop an outdoor lamp at <paramref name="lamp"/> reaching
        /// <paramref name="reach"/> metres (<see cref="WallsStopLamps"/>). False when it reaches none.</summary>
        public static bool TryRoomClosedTo(Vector2 lamp, float reach, out RoomAmbient room)
        {
            for (int i = 0; i < s_Lit.Count; i++)
            {
                RoomAmbient r = s_Lit[i];
                if (r == null || !r._wallsStopLamps || !Reaches(r._bounds, lamp, reach)) continue;
                room = r;
                return true;
            }
            room = null;
            return false;
        }

        /// <summary>The lit room whose walls cut a lamp shadow drawn over this box. <paramref name="keepIn"/>: the lamp
        /// hangs in that room, so its shadows stay on the room's picture; otherwise they stay off it.</summary>
        public static bool TryRoomCutting(bool indoor, Vector2 lamp, Vector2 min, Vector2 max, out RoomAmbient room, out bool keepIn)
        {
            keepIn = indoor;
            for (int i = 0; i < s_Lit.Count; i++)
            {
                room = s_Lit[i];
                if (room == null || !room._wallsStopLamps) continue;
                Bounds b = room._bounds;
                if (indoor ? Contains2D(b, lamp) : max.x > b.min.x && min.x < b.max.x && max.y > b.min.y && min.y < b.max.y)
                    return true;
            }
            room = null;
            return false;
        }

        /// <summary>Does a pool of <paramref name="reach"/> metres round <paramref name="lamp"/> touch the rectangle?</summary>
        public static bool Reaches(Bounds bounds, Vector2 lamp, float reach)
        {
            float dx = Mathf.Max(bounds.min.x - lamp.x, 0f, lamp.x - bounds.max.x);
            float dy = Mathf.Max(bounds.min.y - lamp.y, 0f, lamp.y - bounds.max.y);
            return dx * dx + dy * dy < reach * reach;
        }

        /// <summary>How lit a room is by its indoor lamps: the strongest night gate among the live lamps
        /// marked indoor whose foot stands inside <paramref name="bounds"/> (0 = none lit).</summary>
        public static float LitBy(Bounds bounds, IReadOnlyList<SceneLight> lights, float tintLuminance, bool cycleActive)
        {
            float lit = 0f;
            for (int i = 0; i < lights.Count; i++)
            {
                SceneLight light = lights[i];
                if (light == null || !light.Indoor || !light.isActiveAndEnabled || light.Intensity <= 0f) continue;
                if (!Contains2D(bounds, light.WorldOrigin)) continue;
                float gate = light.NightGateNow(tintLuminance, cycleActive);
                if (gate > lit) lit = gate;
            }
            return Mathf.Clamp01(lit);
        }

        private static bool Contains2D(Bounds b, Vector2 p) =>
            p.x >= b.min.x && p.x <= b.max.x && p.y >= b.min.y && p.y <= b.max.y;

        private void Awake()
        {
            if (_room == null) _room = GetComponent<SpriteRenderer>();
        }

        private void OnDisable()
        {
            Hide();
        }

        private void OnDestroy()
        {
            s_Lit.Remove(this);
            if (_light != null) Destroy(_light.gameObject);
        }

        private void LateUpdate()
        {
            if (_room == null || !_room.enabled || !_room.gameObject.activeInHierarchy || _room.sprite == null)
            {
                Hide();
                return;
            }
            LampShadowProfile p = Profile();
            if (!p.RoomLightEnabled)
            {
                Hide();
                return;
            }
            _bounds = SheetRect();
            _cutoff = p.RoomLightMaskCutoff;
            Color tint = Shader.GetGlobalColor(IdDayNightTint);
            float luma = LightMath.Luminance(tint);
            float lit = LitBy(_bounds, LampShadowSystem.LiveLights, luma, luma >= CycleActiveLuminance);
            if (lit <= 0f)
            {
                Hide();
                return;
            }
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            _factor = LightMath.RoomAmbientFactor(tint, p.RoomLightColour, p.RoomLightShare,
                                                  p.RoomLightFloorLuminance, p.RoomLightMaxLift, lit, linear);
            _ambientTint = LightMath.RoomAmbientTint(tint, _factor, linear);
            var look = p.RoomFigures;
#if UNITY_EDITOR
            look = CaptureFigureLook ?? look;
#endif
            _figureLight = FigureLight(p, lit, look);
            Show(p, lit, look);
        }

        /// <summary>The world rectangle of the room sheet's whole texture rect, and the UV rectangle that maps
        /// it onto the sheet's texture, so a lamp pool can test the sheet's own ALPHA (the drawn room, not its
        /// transparent margin over the ground outside). Read once per sprite; flips swap the UV ends.</summary>
        private Bounds SheetRect()
        {
            Sprite sprite = _room.sprite;
            if (sprite != _boundsSprite)
            {
                _boundsSprite = sprite;
                _sheetName = sprite.name;
                RoomSheetMap.Local(sprite, out _localLo, out _localHi, out _sheetTexture, out _sheetUv);
            }
            return RoomSheetMap.World(_room, _localLo, _localHi, _sheetUv, out _sheetUvNow);
        }

        public static Vector4 FigureLight(LampShadowProfile p, float lit) => FigureLight(p, lit, p.RoomFigures);

        private static Vector4 FigureLight(LampShadowProfile p, float lit, LampShadowProfile.FigureLook look)
        {
            if (look == LampShadowProfile.FigureLook.Now || lit <= 0f) return Vector4.zero;
            Vector3 fill = look == LampShadowProfile.FigureLook.RoomPools
                ? Vector3.zero : Vector3.Max(p.FigureFill, Vector3.zero);
            return new Vector4(fill.x, fill.y, fill.z, Mathf.Clamp01(lit));
        }

        // Written only to the ashore overlay. A room's transparent margins can cover the street,
        // so pass the foot UV for the same alpha test as the pool. Clear the switch on leaving.
        internal static void SetFigureLight(MaterialPropertyBlock props, Vector2 foot)
        {
            if (!TryRoomAt(foot, out RoomAmbient r) || r._figureLight.w <= 0f || r._sheetTexture == null)
            {
                props.SetVector(IdFigureLight, Vector4.zero);
                return;
            }
            Vector2 local = foot - (Vector2)r._bounds.min;
            Vector3 size = r._bounds.size;
            Vector4 uv = r._sheetUvNow;
            props.SetTexture(IdFigureSheet, r._sheetTexture);
            props.SetVector(IdFigureFoot, new Vector4(Mathf.Lerp(uv.x, uv.z, local.x / size.x),
                Mathf.Lerp(uv.y, uv.w, local.y / size.y), r._cutoff, 0f));
            props.SetVector(IdFigureLight, r._figureLight);
        }

        private void Show(LampShadowProfile p, float lit, LampShadowProfile.FigureLook look)
        {
            if (!EnsureLight()) return;
            if (_light.sprite != _room.sprite) _light.sprite = _room.sprite;
            _light.flipX = _room.flipX;
            _light.flipY = _room.flipY;
            _light.GetPropertyBlock(_mpb);
            _mpb.SetVector(IdRoomFactor, new Vector4(_factor.x, _factor.y, _factor.z, 1f));
            _mpb.SetFloat(IdCutoff, p.RoomLightMaskCutoff);
            Vector4 pool = p.StagePool;
            bool stage = look == LampShadowProfile.FigureLook.Stage && _sheetName == p.StageSheet
                         && pool.z > 0f && pool.w > 0f;
            if (stage)
            {
                Vector3 centre = _room.transform.TransformPoint(pool.x, pool.y, 0f);
                pool.x = centre.x;
                pool.y = centre.y;
            }
            _mpb.SetVector(IdStagePool, stage ? pool : Vector4.zero);
            _mpb.SetVector(IdStageLift, stage ? Vector3.Max(p.StageLift, Vector3.zero) * lit : Vector3.zero);
            _light.SetPropertyBlock(_mpb);
            if (!_light.enabled) _light.enabled = true;
            if (!s_Lit.Contains(this)) s_Lit.Add(this);
        }

        private void Hide()
        {
            _factor = Vector3.one;
            if (_light != null && _light.enabled) _light.enabled = false;
            s_Lit.Remove(this);
        }

        private bool EnsureLight()
        {
            if (_light != null) return true;
            Material mat = SharedMaterial();
            if (mat == null) return false;
            var go = new GameObject("RoomLight") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(_room.transform, false);
            _light = go.AddComponent<SpriteRenderer>();
            _light.sharedMaterial = mat;
            _light.sortingLayerID = 0;   // the day/night overlay's layer, so the order below is honoured against it
            _light.sortingOrder = SortingOrder;
            _light.enabled = false;
            _mpb ??= new MaterialPropertyBlock();
            return true;
        }

        internal static Material SharedMaterial()
        {
            if (s_Material != null) return s_Material;
            s_Material = Resources.Load<Material>(MaterialPath);
            if (s_Material != null) return s_Material;
            Shader sh = Shader.Find(ShaderName);
            if (sh != null) s_Material = new Material(sh) { name = "RoomAmbient (runtime shared)" };
            return s_Material;
        }

        internal static LampShadowProfile Profile()
        {
            if (s_Profile != null) return s_Profile;
            s_Profile = Resources.Load<LampShadowProfile>(ProfileResourcePath);
            if (s_Profile == null) s_Profile = LampShadowProfile.CreateDefault();
            return s_Profile;
        }
    }
}
