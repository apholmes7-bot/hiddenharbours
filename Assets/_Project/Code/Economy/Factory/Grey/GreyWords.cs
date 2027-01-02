using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.UI;

namespace HiddenHarbours.Economy.Factory
{
    /// <summary>One piece of writing of a plain test program. It keeps its place in the picture, and is as shown or hidden
    /// as the thing it hangs on; <see cref="GreyWords"/> draws it.</summary>
    public sealed class GreyWord
    {
        internal Transform Place;
        internal Text Drawn;
        internal Color Colour;
        internal float High;
        internal bool Dims;
        internal string Words = "";

        /// <summary>Its place in the picture.</summary>
        public Transform transform => Place;
        public GameObject gameObject => Place.gameObject;

        /// <summary>What it says. Setting the same words again costs nothing.</summary>
        public string text
        {
            get => Words;
            set => Words = value ?? "";
        }
    }

    /// <summary>
    /// The writing of the plain test programs, laid over the screen and never drawn in the world (<see cref="ReadingSurface"/>).
    /// A word keeps its height in squares of the floor, so it is as large beside the things on any screen. Words under an open
    /// card are not shown, as the card would hide them.
    /// </summary>
    public sealed class GreyWords : MonoBehaviour
    {
        private struct Card { public Transform Is; public Vector2 Half; }

        private readonly List<GreyWord> _words = new List<GreyWord>();
        private readonly List<Card> _cards = new List<Card>();
        private Camera _camera;
        private Font _font;

        /// <summary>How dark the night is, 0 to 1. What people say goes dark with them.</summary>
        public float Night { get; set; }

        public IReadOnlyList<GreyWord> All => _words;

        public static GreyWords Open(Transform parent, Camera camera)
        {
            var canvas = new GameObject("Words over the screen").AddComponent<Canvas>();
            canvas.transform.SetParent(parent, false);
            ReadingSurface.Configure(canvas, ReadingSurface.DeckMark);
            var it = canvas.gameObject.AddComponent<GreyWords>();
            it._camera = camera;
            it._font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return it;
        }

        /// <summary>Whether this word is on the screen now.</summary>
        public static bool IsShown(GreyWord word) => word?.Drawn != null && word.Drawn.enabled;

        /// <summary>A card of this size, in squares, stands in front of every word that does not hang on it.</summary>
        public void StandsInFront(Transform card, float wide, float high)
            => _cards.Add(new Card { Is = card, Half = new Vector2(wide, high) * 0.5f });

        public GreyWord Write(Transform parent, string words, float x, float y, float high, Color colour, TextAnchor anchor, bool dims = false)
        {
            var word = new GreyWord { Place = new GameObject("Words").transform, Colour = colour, High = high, Dims = dims, Words = words };
            word.Place.SetParent(parent, false);
            word.Place.localPosition = new Vector3(x, y, 0f);
            var drawn = new GameObject("Word").AddComponent<Text>();
            drawn.transform.SetParent(transform, false);
            drawn.font = _font;
            drawn.alignment = anchor;
            drawn.rectTransform.pivot = Text.GetTextAnchorPivot(anchor);
            drawn.rectTransform.sizeDelta = Vector2.zero;
            drawn.horizontalOverflow = HorizontalWrapMode.Overflow;
            drawn.verticalOverflow = VerticalWrapMode.Overflow;
            drawn.lineSpacing = 1.05f;
            drawn.supportRichText = false;
            drawn.raycastTarget = false;
            drawn.color = colour;
            drawn.enabled = false;
            word.Drawn = drawn;
            _words.Add(word);
            return word;
        }

        /// <summary>After the camera and the things have moved.</summary>
        private void LateUpdate() => Lay();

        /// <summary>Put every word where its place is in the camera's picture now.</summary>
        public void Lay()
        {
            if (_camera == null) return;
            float dots = _camera.pixelHeight / (_camera.orthographicSize * 2f);
            for (int i = 0; i < _words.Count; i++)
            {
                GreyWord word = _words[i];
                Text drawn = word.Drawn;
                bool shown = word.Words.Length > 0 && word.Place != null && word.Place.gameObject.activeInHierarchy;
                if (shown)
                {
                    int size = Mathf.Max(1, Mathf.RoundToInt(word.High * dots));
                    if (drawn.fontSize != size) drawn.fontSize = size;
                    if (drawn.text != word.Words) drawn.text = word.Words;
                    shown = !IsBehindACard(word, dots);
                }
                if (drawn.enabled != shown) drawn.enabled = shown;
                if (!shown) continue;
                Color colour = word.Colour;
                if (word.Dims) colour.a *= 1f - Night;
                if (drawn.color != colour) drawn.color = colour;
                ReadingSurface.PinAt(drawn.rectTransform, _camera.WorldToScreenPoint(word.Place.position));
            }
        }

        private bool IsBehindACard(GreyWord word, float dots)
        {
            for (int i = 0; i < _cards.Count; i++)
            {
                Transform card = _cards[i].Is;
                if (card == null || !card.gameObject.activeInHierarchy || word.Place.IsChildOf(card)) continue;
                Vector2 away = card.InverseTransformPoint(word.Place.position), half = _cards[i].Half;
                Vector2 size = new Vector2(word.Drawn.preferredWidth, word.Drawn.preferredHeight) / dots, pivot = word.Drawn.rectTransform.pivot;
                Vector2 low = away - Vector2.Scale(size, pivot), top = low + size;
                if (low.x < half.x && top.x > -half.x && low.y < half.y && top.y > -half.y) return true;
            }
            return false;
        }
    }
}
