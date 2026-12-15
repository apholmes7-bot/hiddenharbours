using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>The roof keeps the sun off the room the player is in.</b> The cutaway hides a building's roof so the
    /// room can be seen, but the sun's shade is a screen-space multiply over the whole frame
    /// (<see cref="SpriteShadowProfile.ScreenSpaceShade"/>), so with the roof gone every outdoor caster's shadow
    /// ran straight across the floor: at 17:30 the trees west of the tavern laid long diagonal bands over the
    /// barroom, and at noon a lamp post's stripe and the player's own sun shadow lay on the planks
    /// (recording 2026-12-14). Under a roof there is no sun shadow at all.
    ///
    /// <para><b>How.</b> While <see cref="PlayerStorey.Room"/> shows a room sheet, this draws that sheet once more
    /// with the <c>HiddenHarbours/RoomAmbient</c> material at factor 1 (a multiply by one: the colour is
    /// untouched), in the <see cref="RoomAmbient.SortingOrder"/> rung under the sun shade. The material's
    /// stencil claims every pixel of the sheet for the sun shade's one-shade-per-pixel test, so every sun-shade
    /// draw after it (sprite casters, plant fields, hulls) is refused there and nowhere else: the ground outside
    /// the walls keeps its shadows, the floor and far walls get none. The lamps' own shadows are drawn by
    /// another pass and are untouched.</para>
    ///
    /// <para>One pooled renderer, one shared material, one property block; nothing allocated per frame, nothing
    /// saved. Outdoors (or the switch off) it is disabled and costs one check. Visual only.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(RoomAmbient.ExecutionOrder)]
    public sealed class RoomRoofShade : MonoBehaviour
    {
        private static readonly int IdRoomFactor = Shader.PropertyToID("_RoomFactor");
        private static readonly int IdCutoff = Shader.PropertyToID("_Cutoff");

        private static RoomRoofShade s_Instance;
        private SpriteRenderer _mask;
        private MaterialPropertyBlock _mpb;

        /// <summary>The live system (null before install).</summary>
        public static RoomRoofShade Instance => s_Instance;

        /// <summary>The sheet it is keeping the sun off now (null when it draws nothing).</summary>
        public SpriteRenderer Covering { get; private set; }

        /// <summary>The pooled mask renderer (null until first needed). Tests.</summary>
        public SpriteRenderer Mask => _mask;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            var host = new GameObject("RoomRoofShade") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<RoomRoofShade>();
        }

        private void Awake() => s_Instance = this;

        private void OnDisable() => Hide();

        private void OnDestroy()
        {
            if (s_Instance == this) s_Instance = null;
        }

        private void LateUpdate() => Publish(PlayerStorey.Room, SpriteShadow.SharedProfile);

        /// <summary>
        /// The sheet the roof should keep the sun off, or null: the shown room's sheet while it is drawn, the
        /// switch is on and the sun is a screen-space shade (the legacy arm sorts under its casters and has no
        /// stencil to claim).
        /// </summary>
        public static SpriteRenderer SheetToCover(IRoofedRoom room, SpriteShadowProfile profile)
        {
            if (room == null || profile == null || !profile.RoofKeepsSunOffRoom || !profile.ScreenSpaceShade) return null;
            SpriteRenderer sheet = room.ShownRoomSheet;
            if (sheet == null || !sheet.enabled || !sheet.gameObject.activeInHierarchy || sheet.sprite == null) return null;
            return sheet;
        }

        /// <summary>One frame: cover the shown room's sheet, or stand down. Public so a fixture can drive it.</summary>
        public void Publish(IRoofedRoom room, SpriteShadowProfile profile)
        {
            SpriteRenderer sheet = SheetToCover(room, profile);
            if (sheet == null || !EnsureMask())
            {
                Hide();
                return;
            }
            Transform from = sheet.transform, to = _mask.transform;
            to.SetPositionAndRotation(from.position, from.rotation);
            to.localScale = from.lossyScale;
            if (_mask.sprite != sheet.sprite) _mask.sprite = sheet.sprite;
            _mask.flipX = sheet.flipX;
            _mask.flipY = sheet.flipY;
            _mask.GetPropertyBlock(_mpb);
            _mpb.SetVector(IdRoomFactor, Vector4.one);   // a multiply by one: only the stencil claim is wanted
            _mpb.SetFloat(IdCutoff, RoomAmbient.Profile().RoomLightMaskCutoff);
            _mask.SetPropertyBlock(_mpb);
            if (!_mask.enabled) _mask.enabled = true;
            Covering = sheet;
        }

        private void Hide()
        {
            Covering = null;
            if (_mask != null && _mask.enabled) _mask.enabled = false;
        }

        private bool EnsureMask()
        {
            if (_mask != null) return true;
            Material mat = RoomAmbient.SharedMaterial();
            if (mat == null) return false;
            var go = new GameObject("RoomRoofShadeMask") { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetParent(transform, false);
            _mask = go.AddComponent<SpriteRenderer>();
            _mask.sharedMaterial = mat;
            _mask.sortingLayerID = 0;   // the day/night overlay's layer, as RoomAmbient
            _mask.sortingOrder = RoomAmbient.SortingOrder;
            _mask.enabled = false;
            _mpb ??= new MaterialPropertyBlock();
            return true;
        }
    }
}
