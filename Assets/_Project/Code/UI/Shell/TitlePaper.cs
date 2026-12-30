using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.UI;

namespace HiddenHarbours.UI
{
    /// <summary>
    /// The title page's pictures and the builders that place them. One screen pixel is one canvas unit
    /// here, so every rectangle is the one <see cref="TitleLayout"/> gave.
    ///
    /// <para>It keeps the list of what it loaded, because the painting is 14.6 MiB that nothing needs once
    /// play begins: <see cref="LetGo"/> hands all of it back at once instead of waiting for a scene change
    /// to sweep it up.</para>
    /// </summary>
    internal sealed class TitlePaper
    {
        private const string PaperFolder = TitlePictureDef.PicturesFolder + "/Paper/";
        private const float PixelsPerUnit = 32f;

        public static readonly Color Ink      = new Color32(0x22, 0x30, 0x3c, 0xff);
        public static readonly Color InkSoft  = new Color32(0x43, 0x4b, 0x54, 0xff);
        public static readonly Color Warn     = new Color32(0x7e, 0x2f, 0x22, 0xff);
        public static readonly Color Chalk    = new Color32(0xef, 0xe9, 0xda, 0xff);
        public static readonly Color ChalkSoft = new Color32(0xc9, 0xc6, 0xbb, 0xff);
        // The two see-through ones are denser than the kit's numbers: the game blends in linear light, and
        // these come out as dark as the kit drew them.
        public static readonly Color Bar      = new Color32(0x0b, 0x11, 0x19, 0xf7);
        public static readonly Color BarEdge  = new Color32(0x2b, 0x3a, 0x4a, 0xff);
        public static readonly Color Shade    = new Color32(0x09, 0x0e, 0x15, 0xcc);

        private readonly Dictionary<string, Sprite> _loaded = new Dictionary<string, Sprite>();
        private Font _face;

        /// <summary>A picture by its runtime key; null, and said once, when it is missing.</summary>
        public Sprite Picture(string key)
        {
            if (_loaded.TryGetValue(key, out Sprite sprite)) return sprite;
            sprite = Resources.Load<Sprite>(key);
            if (sprite == null) Debug.LogWarning("[Shell] The title has no picture at " + key);
            _loaded.Add(key, sprite);
            return sprite;
        }

        public Sprite Part(string name) => Picture(PaperFolder + name);

        /// <summary>Give every picture's memory back. Nothing may still be drawing them.</summary>
        public void LetGo()
        {
            foreach (Sprite sprite in _loaded.Values)
            {
                if (sprite == null) continue;
                Texture2D texture = sprite.texture;
                Resources.UnloadAsset(sprite);
                if (texture != null) Resources.UnloadAsset(texture);
            }
            _loaded.Clear();
        }

        // ---- builders ---------------------------------------------------------------------------------

        /// <summary>A canvas over the whole window on which one unit is one screen pixel.</summary>
        public static Canvas MakeCanvas(Transform parent, string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(Canvas));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            ReadingSurface.Configure(canvas, sortingOrder);
            canvas.scaleFactor = 1f;
            canvas.referencePixelsPerUnit = PixelsPerUnit;
            return canvas;
        }

        /// <summary>A rectangle pinned to its parent's top left; y runs down.</summary>
        public static RectTransform MakeRect(Transform parent, string name, int x, int y, int w, int h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static Image MakeFill(Transform parent, string name, int x, int y, int w, int h, Color color)
        {
            var image = MakeRect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A picture enlarged by a whole number.</summary>
        public static Image MakePicture(Transform parent, string name, Sprite sprite, int x, int y, int scale)
        {
            Vector2 size = sprite != null ? sprite.rect.size : Vector2.zero;
            Image image = MakeFill(parent, name, x, y, (int)size.x * scale, (int)size.y * scale, Color.white);
            image.sprite = sprite;
            image.enabled = sprite != null;
            return image;
        }

        /// <summary>A sheet of paper: its corners are kept and its edges and middle repeat, never stretch.</summary>
        public static Image MakeSheet(Transform parent, string name, Sprite sheet, RectInt at, int scale)
        {
            Image image = MakeFill(parent, name, at.x, at.y, at.width, at.height, Color.white);
            image.type = Image.Type.Tiled;
            image.pixelsPerUnitMultiplier = 1f / scale;
            image.sprite = sheet;
            return image;
        }

        /// <summary>Words in the game's one face, each letter pixel <paramref name="letter"/> screen pixels wide.</summary>
        public Text MakeWords(Transform parent, string name, string words, int letter,
                              int x, int y, int w, int h, Color color, bool fold = false)
        {
            if (_face == null) _face = PaperUi.DefaultFont();
            var text = MakeRect(parent, name, x, y, w, h).gameObject.AddComponent<Text>();
            text.font = _face;
            text.fontSize = HarbourType.GlyphHeight * letter;
            text.text = words;
            text.color = color;
            text.alignment = TextAnchor.UpperLeft;
            text.horizontalOverflow = fold ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>One line to choose, with its words, its pointing pencil and, on a line that destroys
        /// something, a cross at the far end.</summary>
        public TitleLine MakeLine(Transform parent, string name, string words, RectInt at, TitleLayout layout,
                                  bool onPaper, bool danger, UnityEngine.Events.UnityAction onClick)
        {
            int k = layout.Paper, t = layout.Letter, middle = at.height / 2;
            Image paper = MakeSheet(parent, name, null, at, k);
            paper.raycastTarget = true;

            Image mark = MakePicture(paper.transform, "Mark", Part("mark_point"), 2 * k, middle - 3 * k, k);
            if (danger)
                MakePicture(paper.transform, "Cross", Part("mark_cross"), at.width - 14 * k, middle - 3 * k, k);
            Text label = MakeWords(paper.transform, "Text", words, t, 20 * k, (at.height - TitleLayout.Tall * t) / 2,
                                   at.width - 20 * k, TitleLayout.Line * t, Ink);

            var line = paper.gameObject.AddComponent<TitleLine>();
            line.Bind(paper, mark, label, danger ? 0 : k, danger,
                      danger ? Part("paper_warnIdle") : null,
                      Part(danger ? "paper_warn" : "paper_slip"),
                      Part(danger ? "paper_warn" : "paper_slipPressed"),
                      danger ? Warn : onPaper ? Ink : Chalk, danger ? Warn : Ink);
            line.onClick.AddListener(onClick);
            return line;
        }
    }
}