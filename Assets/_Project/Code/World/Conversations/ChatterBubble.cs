using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.UI;

namespace HiddenHarbours.World
{
    // World-space, unlit UI. One art pixel spans a whole number of camera pixels,
    // including at the normal wide lens. Animate at the tail tip, never at the feet.
    internal sealed class ChatterBubble
    {
        readonly ChatterArt _art;
        readonly RectTransform _root;
        readonly Text _words;
        readonly RawImage _icon;
        readonly RectTransform _panel;
        readonly int _tailHeight = DialogueBubbleKit.TailHeights[1];

        public ChatterBubble(Transform parent, ChatterArt art, Texture2D strip, int order)
        {
            _art = art;
            var canvas = Child<Canvas>(parent, "Chatter");
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = short.MaxValue - DialogueBubbleKit.AmbientBubbleCap + order;
            canvas.referencePixelsPerUnit = DialogueBubbleKit.PixelsPerUnit * DialogueBubbleKit.ArtScale;
            _root = (RectTransform)canvas.transform;
            _root.sizeDelta = Vector2.zero;

            var panel = Child<Image>(_root, "Paper");
            _panel = panel.rectTransform;
            panel.sprite = art.Panel;
            panel.type = Image.Type.Sliced;
            _panel.pivot = new Vector2(0.5f, 0);
            _panel.anchoredPosition = Vector2.up * ((_tailHeight - 1) * DialogueBubbleKit.ArtScale);

            var tail = Child<Image>(_root, "Tail");
            tail.sprite = art.Tail;
            tail.rectTransform.pivot = new Vector2(0.5f, 0);
            tail.rectTransform.sizeDelta = new Vector2(DialogueBubbleKit.TailWidth, _tailHeight) * DialogueBubbleKit.ArtScale;

            _words = Child<ChatterText>(_panel, "Words");
            BubbleFace.Wear(_words);
            // The icon is nine rows high, the face eight. Align glyph edges to
            // whole pixels so point sampling never borrows the next atlas row.
            _words.rectTransform.anchoredPosition = Vector2.down *
                ((ChatterArt.Height - HarbourType.GlyphHeight) * DialogueBubbleKit.ArtScale * 0.5f);
            _words.color = art.Ink;
            _words.supportRichText = false;
            _words.alignment = TextAnchor.MiddleCenter;
            _words.horizontalOverflow = HorizontalWrapMode.Overflow;
            _words.verticalOverflow = VerticalWrapMode.Overflow;
            _icon = Child<RawImage>(_panel, "Icon");
            _icon.texture = strip;
            _icon.rectTransform.sizeDelta = new Vector2(ChatterArt.Width, ChatterArt.Height) * DialogueBubbleKit.ArtScale;
            Hide();
        }

        static T Child<T>(Transform parent, string name) where T : Component
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(T));
            go.transform.SetParent(parent, false);
            var component = go.GetComponent<T>();
            if (component is Graphic graphic) graphic.raycastTarget = false;
            return component;
        }

        public void Hide() => _root.gameObject.SetActive(false);

        public void Show(string words, ChatterIcon icon)
        {
            bool picture = icon != ChatterIcon.None;
            _icon.enabled = picture;
            _words.enabled = !picture;
            if (picture)
            {
                float cell = 1f / _art.Strip.Length;
                // Sample just inside the edge texels even during the pop.
                float inset = cell / (ChatterArt.Width * 8);
                _icon.uvRect = new Rect(((int)icon - 1) * cell + inset, 0, cell - 2 * inset, 1);
            }
            else _words.text = words;
            int width = picture ? ChatterArt.Width : words.Length * HarbourType.Advance;
            _panel.sizeDelta = new Vector2(width + DialogueBubbleKit.PanelInsetL + DialogueBubbleKit.PanelInsetR,
                ChatterArt.Height + DialogueBubbleKit.PanelInsetT + DialogueBubbleKit.PanelInsetB) * DialogueBubbleKit.ArtScale;
            _root.gameObject.SetActive(true);
        }

        public void Place(Camera camera, Vector3 head, float elapsed, float duration)
        {
            float pixels = Mathf.Max(1, Mathf.RoundToInt((float)camera.pixelHeight / _art.ReferenceHeight));
            float units = camera.orthographicSize * 2 / camera.pixelHeight;
            float pop = Mathf.Clamp01(Mathf.Min(elapsed, duration - elapsed) / _art.PopSeconds);
            _root.localScale = Vector3.one * (pixels * units * pop / DialogueBubbleKit.ArtScale);
            Vector3 point = camera.WorldToScreenPoint(head);
            float halfWidth = _panel.sizeDelta.x * pixels / (2 * DialogueBubbleKit.ArtScale);
            point.x = Mathf.Round(point.x - halfWidth) + halfWidth;
            point.y = Mathf.Round(point.y) + DialogueBubbleKit.TailGap * pixels;
            _root.position = camera.ScreenToWorldPoint(point);
        }
    }
}
