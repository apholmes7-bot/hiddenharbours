using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HiddenHarbours.UI
{
    /// <summary>
    /// Cells of one sheet drawn as one mesh: a panel, a row of repeated tiles, a set of plates. The sheet
    /// is sampled where it lies (no pixel copying, so its Read/Write can stay off), and the mesh is built
    /// again only when the list of cells is.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SheetCuts : MaskableGraphic
    {
        private readonly List<Rect> _at = new List<Rect>();
        private readonly List<Rect> _uv = new List<Rect>();
        private Texture2D _sheet;

        public override Texture mainTexture => _sheet != null ? _sheet : s_WhiteTexture;

        /// <summary>How many cells are drawn.</summary>
        public int Count => _at.Count;

        /// <summary>The <paramref name="i"/>th cell's place, in screen px.</summary>
        public Rect PlaceOf(int i) => _at[i];

        public static SheetCuts New(Transform parent, string name)
        {
            var cuts = new GameObject(name, typeof(RectTransform)).AddComponent<SheetCuts>();
            RectTransform rect = cuts.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            cuts.raycastTarget = false;     // the host hit-tests; never block other UI
            return cuts;
        }

        /// <summary>Start a new list of cells from <paramref name="sheet"/> (null = draw nothing).</summary>
        public void Begin(Texture2D sheet)
        {
            _at.Clear();
            _uv.Clear();
            if (!ReferenceEquals(sheet, _sheet)) { _sheet = sheet; SetMaterialDirty(); }
            SetVerticesDirty();
        }

        /// <summary>Draw the cell whose top-left is (x, y) in the sheet, top-down px, at
        /// <paramref name="place"/> on screen.</summary>
        public void Add(Rect place, int x, int y, Vector2Int cell)
        {
            if (_sheet == null) return;
            float w = _sheet.width, h = _sheet.height;
            _at.Add(place);
            _uv.Add(new Rect(x / w, 1f - (y + cell.y) / h, cell.x / w, cell.y / h));
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Color32 c = color;
            for (int i = 0; i < _at.Count; i++)
            {
                Rect p = _at[i], u = _uv[i];
                int v = vh.currentVertCount;
                vh.AddVert(new Vector3(p.xMin, p.yMin), c, new Vector2(u.xMin, u.yMin));
                vh.AddVert(new Vector3(p.xMin, p.yMax), c, new Vector2(u.xMin, u.yMax));
                vh.AddVert(new Vector3(p.xMax, p.yMax), c, new Vector2(u.xMax, u.yMax));
                vh.AddVert(new Vector3(p.xMax, p.yMin), c, new Vector2(u.xMax, u.yMin));
                vh.AddTriangle(v, v + 1, v + 2);
                vh.AddTriangle(v + 2, v + 3, v);
            }
        }
    }
}