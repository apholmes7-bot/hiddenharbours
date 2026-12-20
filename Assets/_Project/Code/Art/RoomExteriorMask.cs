using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// An exterior prop can stand well to the south of a room and still reach over its floor.
    /// Clip static scenery to the outside of the revealed room sheet, keeping its normal rank
    /// everywhere else. Leave the occupants and the room's own furniture on their shared Y axis.
    /// </summary>
    public sealed class RoomExteriorMask : MonoBehaviour
    {
        readonly List<SpriteRenderer> _sheets = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> _clipped = new List<SpriteRenderer>();
        readonly List<SpriteMask> _masks = new List<SpriteMask>();
        readonly List<GameObject> _roots = new List<GameObject>();
        readonly List<YSortSprite> _decor = new List<YSortSprite>();
        readonly List<FenceStrip> _strips = new List<FenceStrip>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            var host = new GameObject("Room exterior masks") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<RoomExteriorMask>();
        }

        void OnDisable() => Clear();

        void Clear()
        {
            foreach (var renderer in _clipped)
                if (renderer != null) renderer.maskInteraction = SpriteMaskInteraction.None;
            foreach (var mask in _masks)
                if (mask != null) mask.enabled = false;
            _sheets.Clear();
            _clipped.Clear();
        }

        void LateUpdate() => Refresh();

        // Only look for scenery on a cutaway transition, including a change of storey.
        public void Refresh()
        {
            int count = ShownRoofedRooms.Count;
            int slot = 0;
            while (slot < count && slot < _sheets.Count &&
                   _sheets[slot] == ShownRoofedRooms.Get(slot).ShownRoomSheet) slot++;
            if (slot == count && count == _sheets.Count) return;
            Clear();
            for (int i = 0; i < count; i++)
            {
                var sheet = ShownRoofedRooms.Get(i).ShownRoomSheet;
                _sheets.Add(sheet);
                if (sheet == null || sheet.sprite == null) continue;
                while (_masks.Count <= i) _masks.Add(null);
                if (_masks[i] == null)
                {
                    var go = new GameObject("Room silhouette");
                    go.transform.SetParent(transform, false);
                    _masks[i] = go.AddComponent<SpriteMask>();
                }
                var mask = _masks[i];
                mask.transform.SetPositionAndRotation(sheet.transform.position, sheet.transform.rotation);
                mask.transform.localScale = sheet.transform.lossyScale;
                mask.sprite = sheet.sprite;
                mask.enabled = true;

                sheet.gameObject.scene.GetRootGameObjects(_roots);
                foreach (var root in _roots)
                {
                    root.GetComponentsInChildren(false, _decor);
                    foreach (var sort in _decor)
                        if (!sort.Dynamic && sort.TryGetComponent(out SpriteRenderer renderer))
                            Clip(renderer, sheet);
                    root.GetComponentsInChildren(false, _strips);
                    foreach (var strip in _strips)
                    {
                        if (strip.TryGetComponent(out SpriteRenderer draw)) Clip(draw, sheet, true);
                        if (strip.transform.parent != null && strip.transform.parent.TryGetComponent(out SpriteRenderer panel))
                            Clip(panel, sheet, true);
                    }
                }
                _roots.Clear();
                _decor.Clear();
                _strips.Clear();
            }
        }

        // Either representation of a fence can become visible while the room stays open.
        void Clip(SpriteRenderer renderer, SpriteRenderer sheet, bool fence = false)
        {
            if (!renderer.enabled || (renderer.forceRenderingOff && !fence) || renderer.sprite == null ||
                renderer.maskInteraction != SpriteMaskInteraction.None ||
                !sheet.bounds.Intersects(renderer.bounds) || renderer == sheet ||
                (sheet.transform.parent != null && renderer.transform.IsChildOf(sheet.transform.parent))) return;
            renderer.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
            _clipped.Add(renderer);
        }
    }
}
