using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>Where a room sheet lies in the world, and where on its texture.</b> The room light
    /// (<see cref="RoomAmbient"/>) and the village recede (<see cref="VillageRecede"/>) both test a pixel against the
    /// shown room's own drawn alpha, not its bounding box, so they need the same two facts: the world rectangle the
    /// sprite's whole texture rect covers, and the UV rectangle that maps it onto the sheet's texture, flips applied.
    /// Pure arithmetic on the sprite and its transform; nothing allocated, nothing saved.
    /// </summary>
    public static class RoomSheetMap
    {
        /// <summary>
        /// The sprite's whole rect in its own metres from the pivot (<paramref name="lo"/>, <paramref name="hi"/>),
        /// and the texture and UV rectangle (min xy, max zw) it is cut from. A tightly packed atlas sprite has no
        /// rectangle to map: its texture comes back null (test the rectangle alone) and its UV zero.
        /// </summary>
        public static void Local(Sprite sprite, out Vector2 lo, out Vector2 hi, out Texture2D texture, out Vector4 uv)
        {
            float ppu = Mathf.Max(sprite.pixelsPerUnit, 1e-4f);
            Rect r = sprite.rect;
            Vector2 pivot = sprite.pivot;
            lo = -pivot / ppu;
            hi = (r.size - pivot) / ppu;
            Texture2D tex = sprite.texture;
            bool mappable = tex != null && !(sprite.packed && sprite.packingMode == SpritePackingMode.Tight);
            texture = mappable ? tex : null;
            uv = Vector4.zero;
            if (!mappable) return;
            Rect t = sprite.packed ? sprite.textureRect : r;
            uv = new Vector4(t.xMin / tex.width, t.yMin / tex.height, t.xMax / tex.width, t.yMax / tex.height);
        }

        /// <summary>The world rectangle of <paramref name="room"/>'s local rect (<see cref="Local"/>) as it is drawn now,
        /// and the UV rectangle with the renderer's flips applied (a flip swaps the ends).</summary>
        public static Bounds World(SpriteRenderer room, Vector2 lo, Vector2 hi, Vector4 uv, out Vector4 uvNow)
        {
            if (room.flipX) { float t = lo.x; lo.x = -hi.x; hi.x = -t; uv = new Vector4(uv.z, uv.y, uv.x, uv.w); }
            if (room.flipY) { float t = lo.y; lo.y = -hi.y; hi.y = -t; uv = new Vector4(uv.x, uv.w, uv.z, uv.y); }
            uvNow = uv;
            Transform t0 = room.transform;
            Vector3 a = t0.TransformPoint(lo), b = t0.TransformPoint(hi);
            var bounds = new Bounds(a, Vector3.zero);
            bounds.Encapsulate(b);
            return bounds;
        }
    }
}
