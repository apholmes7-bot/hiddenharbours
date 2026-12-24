using System;
using UnityEngine;

namespace HiddenHarbours.UI
{
    /// <summary>
    /// Which painting stands behind the title page, and how it moves: the hour it shows, its layers from
    /// back to front, how far each slides, and how fast. Another hour is another folder of layers under
    /// the title's art and a different word here; no code changes.
    ///
    /// <para>The layers are named rather than referenced, on purpose. A referenced picture is in memory for
    /// as long as this asset is; a named one is loaded when the page opens and let go when it closes.</para>
    /// </summary>
    [CreateAssetMenu(fileName = "TitlePicture", menuName = "Shell/Title Picture")]
    public sealed class TitlePictureDef : ScriptableObject
    {
        /// <summary>Where the shipped one is, for <c>Resources.Load</c> (no extension).</summary>
        public const string ResourcesPath = "Title/TitlePicture";

        /// <summary>The folder, inside a Resources root, that holds one folder of layers per hour.</summary>
        public const string PicturesFolder = "Title";

        [Serializable]
        public struct Layer
        {
            [Tooltip("The picture's file name in the hour's folder.")]
            public string Name;
            [Tooltip("How far it slides to each side, in picture pixels. A minus sign starts it the other way.")]
            public int SlidePixels;
        }

        public string Id;

        [Tooltip("The hour the title shows: the name of a folder of layers under Art/UI/Resources/Title.")]
        public string Hour;

        [Tooltip("Back to front.")]
        public Layer[] Layers = Array.Empty<Layer>();

        [Tooltip("The part of the picture that is kept in the middle of the window, in picture pixels from the top left.")]
        public RectInt SafeMiddle;

        [Tooltip("Picture row the moored boat starts at. Where too little of her would show, the front layer ends here.")]
        [Min(0)] public int BoatTop;

        [Tooltip("The foot bar must stand at or below this picture row for the boat to be worth showing.")]
        [Min(0)] public int BoatLine;

        [Tooltip("The window may slide down to show the boat, but never past this row: the top of the lighthouse and some air.")]
        [Min(0)] public int LightTop;

        [Tooltip("How far each layer is painted past the window's edge. No layer may slide further than this.")]
        [Min(0)] public int SpareEdge;

        [Tooltip("Average speed of the layer that slides furthest, in picture pixels a second. 0 stops the picture.")]
        [Min(0f)] public float DriftPixelsPerSecond;

        public static TitlePictureDef Load() => Resources.Load<TitlePictureDef>(ResourcesPath);

        /// <summary>The runtime key of one layer's picture.</summary>
        public string LayerKey(int layer) => PicturesFolder + "/" + Hour + "/" + Layers[layer].Name;

        /// <summary>How long the layers take to slide out both ways and back; 0 when the picture stands still.</summary>
        public float SwingSeconds()
        {
            int furthest = 0;
            for (int i = 0; i < Layers.Length; i++) furthest = Mathf.Max(furthest, Mathf.Abs(Layers[i].SlidePixels));
            return DriftPixelsPerSecond > 0f ? 4f * furthest / DriftPixelsPerSecond : 0f;
        }

        /// <summary>Where a layer stands after <paramref name="seconds"/>, in whole picture pixels from its middle.</summary>
        public static int SlideAt(int slidePixels, float swingSeconds, float seconds)
            => swingSeconds > 0f
                ? Mathf.RoundToInt(slidePixels * Mathf.Sin(2f * Mathf.PI * Mathf.Repeat(seconds / swingSeconds, 1f)))
                : 0;

        public string ValidationError()
        {
            if (string.IsNullOrEmpty(Id) || !Id.StartsWith("title_picture.", StringComparison.Ordinal))
                return "Expected a title_picture.* id.";
            if (string.IsNullOrEmpty(Hour)) return "The title needs an hour.";
            if (Layers == null || Layers.Length == 0) return "The title needs at least one layer.";
            foreach (Layer layer in Layers)
            {
                if (string.IsNullOrEmpty(layer.Name)) return "A layer has no name.";
                if (Mathf.Abs(layer.SlidePixels) > SpareEdge)
                    return layer.Name + " slides past the edge it is painted to.";
            }
            if (SafeMiddle.width <= 0 || SafeMiddle.height <= 0) return "The safe middle is empty.";
            if (BoatLine < BoatTop) return "The boat cannot be seen before she starts.";
            if (!(DriftPixelsPerSecond >= 0f)) return "The drift cannot run backwards.";
            return null;
        }
    }
}