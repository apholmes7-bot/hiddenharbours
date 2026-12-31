using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// Reserve a sorting layer above the whole world, including lamps at short.MaxValue.
    /// Screen overlays also bypass the camera grade. Keep the layer when a camera plate
    /// redirects them to its target.
    /// <para>Never draw words in the world: the calm water mirrors every picture the camera takes, so a bubble in
    /// it is seen upside down in the sea. A mark that belongs to a place is laid over the screen with
    /// <see cref="PinAt"/>.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas))]
    public sealed class ReadingSurface : MonoBehaviour
    {
        public const string Layer = "Reading";
        public const int DeckMark = 88;
        public const int Chatter = 90;
        public const int Tasks = 94;
        public const int Notice = 96;
        public const int Hud = 100;
        public const int Ambient = 109;
        public const int Dialogue = 110;
        public const int Offer = 208;
        public const int Chooser = 209;

        public static void Configure(Canvas canvas, int order, RenderMode mode = RenderMode.ScreenSpaceOverlay)
        {
            canvas.renderMode = mode;
            canvas.sortingOrder = order;
            if (!canvas.TryGetComponent<ReadingSurface>(out _))
                canvas.gameObject.AddComponent<ReadingSurface>();
        }

        /// <summary>Lay a mark at a point of the camera's picture (<see cref="Camera.WorldToScreenPoint(Vector3)"/>).
        /// <paramref name="mark"/> is a child of a screen canvas.</summary>
        public static void PinAt(RectTransform mark, Vector2 screenPoint)
        {
            mark.anchorMin = mark.anchorMax = Vector2.zero;
            mark.anchoredPosition = screenPoint;
        }

        Canvas _canvas;
        int _layerId;

        void OnEnable()
        {
            _canvas = GetComponent<Canvas>();
            _layerId = SortingLayer.NameToID(Layer);
            ProtectLayer();
            Canvas.preWillRenderCanvases += ProtectLayer;
        }

        void OnDisable() => Canvas.preWillRenderCanvases -= ProtectLayer;

        // Unity resets the layer to Default on a switch out of overlay mode.
        // Check before layout and rendering, including a manual Camera.Render().
        // The overlay compositor itself uses only sortingOrder.
        void ProtectLayer()
        {
            if (_canvas.renderMode != RenderMode.ScreenSpaceOverlay && _canvas.sortingLayerID != _layerId)
                _canvas.sortingLayerID = _layerId;
        }
    }
}
