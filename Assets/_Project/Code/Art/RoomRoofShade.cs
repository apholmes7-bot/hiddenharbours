using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>The roof keeps the sun off a room the cutaway shows.</b> The cutaway hides a building's roof so the
    /// room can be seen, but the sun's shade is a screen-space multiply over the whole frame
    /// (<see cref="SpriteShadowProfile.ScreenSpaceShade"/>), so with the roof gone every outdoor caster's shadow
    /// ran straight across the floor: at 17:30 the trees west of the tavern laid long diagonal bands over the
    /// barroom, and at noon a lamp post's stripe and a sun shadow lay on the planks (recording 2026-12-14).
    /// Under a roof there is no sun shadow at all.
    ///
    /// <para><b>How.</b> For every room in <see cref="ShownRoofedRooms"/> (the rooms the cutaway is showing on
    /// this screen, announced by whoever opened it) that shows a room sheet, this draws that sheet once more
    /// with the <c>HiddenHarbours/RoomAmbient</c> material at factor 1 (a multiply by one: the colour is
    /// untouched), in the <see cref="RoomAmbient.SortingOrder"/> rung under the sun shade. The material's
    /// stencil claims every pixel of the sheet for the sun shade's one-shade-per-pixel test, so every sun-shade
    /// draw after it (sprite casters, plant fields, hulls) is refused there and nowhere else: the ground outside
    /// the walls keeps its shadows, the floor and far walls get none. The lamps' own shadows are drawn by
    /// another pass and are untouched.</para>
    ///
    /// <para>A grow-only pool of renderers (one per shown room, usually one), one shared material, one property
    /// block; nothing allocated per frame once the pool fits, nothing saved. With no room shown (or the switch
    /// off) every mask is disabled. Visual only.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(RoomAmbient.ExecutionOrder)]
    public sealed class RoomRoofShade : MonoBehaviour
    {
        private static readonly int IdRoomFactor = Shader.PropertyToID("_RoomFactor");
        private static readonly int IdCutoff = Shader.PropertyToID("_Cutoff");

        private readonly List<SpriteRenderer> _masks = new List<SpriteRenderer>(2);
        private readonly List<SpriteRenderer> _covering = new List<SpriteRenderer>(2);
        private MaterialPropertyBlock _mpb;

        /// <summary>How many sheets it is keeping the sun off now.</summary>
        public int CoveredCount => _covering.Count;

        /// <summary>The i-th sheet it is keeping the sun off now.</summary>
        public SpriteRenderer CoveringAt(int i) => _covering[i];

        /// <summary>The i-th pooled mask renderer (tests).</summary>
        public SpriteRenderer MaskAt(int i) => _masks[i];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            var host = new GameObject("RoomRoofShade") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<RoomRoofShade>();
        }

        private void OnDisable() => HideFrom(0);

        private void LateUpdate() => Publish(SpriteShadow.SharedProfile);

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

        /// <summary>One frame: cover every shown room's sheet, and stand the rest of the pool down. Public so a
        /// fixture can drive it.</summary>
        public void Publish(SpriteShadowProfile profile)
        {
            _covering.Clear();
            int rooms = ShownRoofedRooms.Count;
            for (int i = 0; i < rooms; i++)
            {
                SpriteRenderer sheet = SheetToCover(ShownRoofedRooms.Get(i), profile);
                if (sheet == null || _covering.Contains(sheet)) continue;
                if (!Cover(_covering.Count, sheet)) break;
                _covering.Add(sheet);
            }
            HideFrom(_covering.Count);
        }

        private bool Cover(int slot, SpriteRenderer sheet)
        {
            SpriteRenderer mask = EnsureMask(slot);
            if (mask == null) return false;
            Transform from = sheet.transform, to = mask.transform;
            to.SetPositionAndRotation(from.position, from.rotation);
            to.localScale = from.lossyScale;
            if (mask.sprite != sheet.sprite) mask.sprite = sheet.sprite;
            mask.flipX = sheet.flipX;
            mask.flipY = sheet.flipY;
            mask.GetPropertyBlock(_mpb);
            _mpb.SetVector(IdRoomFactor, Vector4.one);   // a multiply by one: only the stencil claim is wanted
            _mpb.SetFloat(IdCutoff, RoomAmbient.Profile().RoomLightMaskCutoff);
            mask.SetPropertyBlock(_mpb);
            if (!mask.enabled) mask.enabled = true;
            return true;
        }

        private void HideFrom(int first)
        {
            if (first == 0) _covering.Clear();
            for (int i = first; i < _masks.Count; i++)
                if (_masks[i] != null && _masks[i].enabled) _masks[i].enabled = false;
        }

        private SpriteRenderer EnsureMask(int slot)
        {
            if (slot < _masks.Count && _masks[slot] != null) return _masks[slot];
            Material mat = RoomAmbient.SharedMaterial();
            if (mat == null) return null;
            var go = new GameObject("RoomRoofShadeMask") { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetParent(transform, false);
            var mask = go.AddComponent<SpriteRenderer>();
            mask.sharedMaterial = mat;
            mask.sortingLayerID = 0;   // the day/night overlay's layer, as RoomAmbient
            mask.sortingOrder = RoomAmbient.SortingOrder;
            mask.enabled = false;
            _mpb ??= new MaterialPropertyBlock();
            if (slot < _masks.Count) _masks[slot] = mask;
            else _masks.Add(mask);
            return mask;
        }
    }
}
