using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.UI;

namespace HiddenHarbours.World
{
    // The baked HarbourType atlas has no gutters. A world-space quad can hit a
    // neighbouring glyph exactly at a texel boundary (especially while popping).
    // Pull UVs an eighth of a texel inside their own glyph, keeping the advance.
    internal sealed class ChatterText : Text
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            base.OnPopulateMesh(mesh);
            if (!BubbleFace.IsFace(font)) return;
            const float inset = 0.125f;
            UIVertex first = default, opposite = default, vertex = default;
            for (int i = 0; i + 3 < mesh.currentVertCount; i += 4)
            {
                mesh.PopulateUIVertex(ref first, i);
                mesh.PopulateUIVertex(ref opposite, i + 2);
                var middle = (first.uv0 + opposite.uv0) * 0.5f;
                for (int j = i; j < i + 4; j++)
                {
                    mesh.PopulateUIVertex(ref vertex, j);
                    var uv = vertex.uv0;
                    uv.x = Mathf.Lerp(uv.x, middle.x, 2 * inset / HarbourType.GlyphWidth);
                    uv.y = Mathf.Lerp(uv.y, middle.y, 2 * inset / HarbourType.GlyphHeight);
                    vertex.uv0 = uv;
                    mesh.SetUIVertex(vertex, j);
                }
            }
        }
    }
}
