using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>One pass for the region, after movers have published this frame's sorting orders.
    /// An intact panel gives the same ordering unless a mover can cross one of its rows.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class FenceStripSorting : MonoBehaviour
    {
        sealed class Panel
        {
            readonly SpriteRenderer _source;
            readonly List<SpriteRenderer> _strips;
            readonly float _left, _right;
            public readonly int Low, High;
            bool _split;
            public bool Needed;

            public Panel(SpriteRenderer source, List<SpriteRenderer> strips)
            {
                _source = source;
                _strips = strips;
                Bounds bounds = source.bounds;
                _left = bounds.min.x;
                _right = bounds.max.x;
                Low = High = source.sortingOrder;
                foreach (var strip in strips)
                {
                    Low = Mathf.Min(Low, strip.sortingOrder);
                    High = Mathf.Max(High, strip.sortingOrder);
                }
            }

            public void Consider(float x, float radius)
            {
                if (radius <= 0f) radius = (_right - _left) * 0.5f;
                if (x + radius >= _left && x - radius <= _right)
                    Needed = true;
            }

            public void Show(bool split)
            {
                Needed = false;
                if (_split == split || _source == null) return;
                _split = split;
                _source.forceRenderingOff = split;
                foreach (var strip in _strips) strip.forceRenderingOff = !split;
            }
        }

        readonly List<Panel> _panels = new List<Panel>();

        readonly Dictionary<int, List<Panel>> _rows = new Dictionary<int, List<Panel>>();

        internal void Add(SpriteRenderer source, List<SpriteRenderer> strips)
        {
            var panel = new Panel(source, strips);
            _panels.Add(panel);
            for (int order = panel.Low; order <= panel.High; order++)
            {
                if (!_rows.TryGetValue(order, out var row)) _rows.Add(order, row = new List<Panel>());
                row.Add(panel);
            }
        }

        void OnEnable() => YSortSprite.MoverSorted += Consider;

        void OnDisable()
        {
            YSortSprite.MoverSorted -= Consider;
            foreach (var panel in _panels) panel.Show(false);
        }

        void Consider(SpriteRenderer mover)
        {
            if (!_rows.TryGetValue(mover.sortingOrder, out var row)) return;
            // A figure can replace the sprite, leaving the sprite renderer hidden.
            // Use its authored cell width even then, with a panel-width fallback for an empty cell.
            float x = mover.transform.position.x;
            var cell = mover.sprite;
            float radius = cell == null ? 0f : cell.bounds.extents.x * Mathf.Abs(mover.transform.lossyScale.x);
            foreach (var panel in row) panel.Consider(x, radius);
        }

        void LateUpdate()
        {
            foreach (var panel in _panels) panel.Show(panel.Needed);
        }
    }
}
