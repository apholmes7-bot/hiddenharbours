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

        private static readonly List<RoomAmbient> s_Lit = new List<RoomAmbient>();
        private static Material s_Material;
        private static LampShadowProfile s_Profile;

        [Tooltip("The room sheet this lights (the cutaway's floor and far walls). Empty = the sprite on this " +
                 "same GameObject.")]
        [SerializeField] private SpriteRenderer _room;

        private SpriteRenderer _light;
        private MaterialPropertyBlock _mpb;
        private Bounds _bounds;
        private Sprite _boundsSprite;
        private Vector2 _localLo, _localHi;
        private Color _ambientTint;
        private Vector3 _factor = Vector3.one;

        /// <summary>The room sheet this lights.</summary>
        public SpriteRenderer Room => _room;
        /// <summary>The factor its pixels were last multiplied by (1,1,1 while unlit).</summary>
        public Vector3 Factor => _factor;
        /// <summary>The world rectangle of the room sheet's drawn pixels, as last measured.</summary>
        public Bounds Edge => _bounds;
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
        /// The ambient a lamp standing at <paramref name="foot"/> should treat as its night INSIDE its room: the
        /// tint times the room light of the lit room it stands in, and that room's world rectangle (the lamp
        /// pool uses the room's numbers only inside it, so its spill on the ground outside is untouched).
        /// False anywhere else.
        /// </summary>
        public static bool TryAmbientAt(Vector2 foot, out Color ambientTint, out Bounds roomBounds)
        {
            for (int i = 0; i < s_Lit.Count; i++)
            {
                RoomAmbient room = s_Lit[i];
                if (room != null && Contains2D(room._bounds, foot))
                {
                    ambientTint = room._ambientTint;
                    roomBounds = room._bounds;
                    return true;
                }
            }
            ambientTint = default;
            roomBounds = default;
            return false;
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
                float gate = LightMath.NightGateWithFallback(tintLuminance, light.GateThreshold, light.GateSoftness,
                                                             cycleActive, light.GateFallback);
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
            _bounds = OpaqueBounds();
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
            Show(p);
        }

        /// <summary>The world rectangle of the room sheet's DRAWN pixels: the sprite's own mesh (an imported
        /// sheet's tight outline), not its texture rectangle, whose transparent margin lies over the ground
        /// outside. The lamp pools use it as the room's edge. The local box is read once per sprite.</summary>
        private Bounds OpaqueBounds()
        {
            Sprite sprite = _room.sprite;
            if (sprite != _boundsSprite)
            {
                _boundsSprite = sprite;
                Vector2[] v = sprite.vertices;   // once per sprite, not per frame
                Vector2 lo = v.Length > 0 ? v[0] : Vector2.zero, hi = lo;
                for (int i = 1; i < v.Length; i++) { lo = Vector2.Min(lo, v[i]); hi = Vector2.Max(hi, v[i]); }
                if (_room.flipX) { float t = lo.x; lo.x = -hi.x; hi.x = -t; }
                if (_room.flipY) { float t = lo.y; lo.y = -hi.y; hi.y = -t; }
                _localLo = lo;
                _localHi = hi;
            }
            Transform t0 = _room.transform;
            Vector3 a = t0.TransformPoint(_localLo), b = t0.TransformPoint(_localHi);
            var bounds = new Bounds(a, Vector3.zero);
            bounds.Encapsulate(b);
            return bounds;
        }

        private void Show(LampShadowProfile p)
        {
            if (!EnsureLight()) return;
            if (_light.sprite != _room.sprite) _light.sprite = _room.sprite;
            _light.flipX = _room.flipX;
            _light.flipY = _room.flipY;
            _light.GetPropertyBlock(_mpb);
            _mpb.SetVector(IdRoomFactor, new Vector4(_factor.x, _factor.y, _factor.z, 1f));
            _mpb.SetFloat(IdCutoff, p.RoomLightMaskCutoff);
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

        private static Material SharedMaterial()
        {
            if (s_Material != null) return s_Material;
            s_Material = Resources.Load<Material>(MaterialPath);
            if (s_Material != null) return s_Material;
            Shader sh = Shader.Find(ShaderName);
            if (sh != null) s_Material = new Material(sh) { name = "RoomAmbient (runtime shared)" };
            return s_Material;
        }

        private static LampShadowProfile Profile()
        {
            if (s_Profile != null) return s_Profile;
            s_Profile = Resources.Load<LampShadowProfile>(ProfileResourcePath);
            if (s_Profile == null) s_Profile = LampShadowProfile.CreateDefault();
            return s_Profile;
        }
    }
}
