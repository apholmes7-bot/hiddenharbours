using UnityEngine;
using UnityEngine.UI;

namespace HiddenHarbours.UI
{
    /// <summary>
    /// The painted harbour behind the title: its layers, back to front, each sliding a few picture pixels
    /// to and fro. A layer only ever stands on whole picture pixels, and its place is written only when it
    /// steps to another one, so the picture never shimmers and a still frame costs nothing.
    ///
    /// <para>On a canvas of its own, so a step of the picture does not rebuild the words over it, and so it
    /// can stay up behind the settings sheet.</para>
    /// </summary>
    public sealed class TitleHarbour : MonoBehaviour
    {
        // The longest step one frame may take, so a hitch while loading does not make the picture jump.
        private const float LongestFrame = 0.1f;

        private TitlePictureDef _def;
        private Image[] _layers;
        private int[] _slides;
        private float _swing, _seconds;
        private TitleLayout.PictureWindow _window;

        /// <summary>Put the painting up. False when the data or any layer is missing.</summary>
        internal bool Show(TitlePictureDef def, TitlePaper paper, Transform canvas)
        {
            if (def == null || def.Layers == null || def.Layers.Length == 0) return false;
            var sprites = new Sprite[def.Layers.Length];
            for (int i = 0; i < sprites.Length; i++)
                if ((sprites[i] = paper.Picture(def.LayerKey(i))) == null) return false;

            _def = def;
            _swing = def.SwingSeconds();
            _slides = new int[sprites.Length];
            _layers = new Image[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
                _layers[i] = TitlePaper.MakePicture(canvas, "Layer_" + def.Layers[i].Name, sprites[i], 0, 0, 1);
            return true;
        }

        /// <summary>Fit the painting to a window of this size.</summary>
        public void Fit(TitleLayout layout)
        {
            if (_layers == null) return;
            Vector2 picture = _layers[0].sprite.rect.size;
            _window = layout.Window((int)picture.x, (int)picture.y, _def);
            for (int i = 0; i < _layers.Length; i++)
            {
                _layers[i].rectTransform.sizeDelta = _layers[i].sprite.rect.size * _window.Scale;
                Place(i);
            }

            // The boat is the lowest thing on the front layer, so leaving her out is drawing it only that far down.
            Image front = _layers[_layers.Length - 1];
            front.type = _window.Boat ? Image.Type.Simple : Image.Type.Filled;
            front.fillMethod = Image.FillMethod.Vertical;
            front.fillOrigin = (int)Image.OriginVertical.Top;
            front.fillAmount = _def.BoatTop / picture.y;
        }

        private void Update() => Drift(Mathf.Min(Time.unscaledDeltaTime, LongestFrame));

        /// <summary>Move the picture on by some seconds.</summary>
        public void Drift(float seconds)
        {
            if (_layers == null || !(_swing > 0f)) return;
            _seconds = Mathf.Repeat(_seconds + seconds, _swing);
            for (int i = 0; i < _layers.Length; i++)
            {
                int slide = TitlePictureDef.SlideAt(_def.Layers[i].SlidePixels, _swing, _seconds);
                if (slide == _slides[i]) continue;
                _slides[i] = slide;
                Place(i);
            }
        }

        private void Place(int i) => _layers[i].rectTransform.anchoredPosition =
            new Vector2((_slides[i] - _window.Shown.x) * _window.Scale, _window.Shown.y * _window.Scale);
    }
}