using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.UI;

namespace HiddenHarbours.UI
{
    /// <summary>What every race's card has, on the water or ashore: a small panel of four lines that keeps out of the way,
    /// an arrow by the player that points at what is next, a notice when something is wrong, and a tag over the other
    /// racer when there is one. A race's own card says the words. Strings are made only when what they say changes.</summary>
    public abstract class RaceCard : MonoBehaviour
    {
        /// <summary>With the viewfinder: above the HUD, under the pause menu.</summary>
        public const int SortingOrder = 255;
        private const int PlateSortingOrder = 30000;    // over the night and the lamps, which sort high in the world
        protected const int BigSize = 32, SmallSize = 24;
        private const float PanelHeight = 168f, Edge = 12f, NoticeY = 610f;
        private const int StayFrames = 40, Corners = 4;
        private const float ArrowOut = 150f, ArrowLength = 26f, ArrowThick = 6f, TagBelow = 80f;
        private static readonly Color Panel = new Color(0.035f, 0.055f, 0.082f, 0.72f);

        /// <summary>Where the things the card points at, or must not cover, are in the world.</summary>
        protected struct Places
        {
            public bool Shown, PointsAtNext, KeepsNextClear, HasOther;
            public Vector2 Player, Next, Other;
        }

        protected virtual float PanelWidth => 356f;
        protected virtual float NoticeWidth => 560f;
        private Canvas _canvas;
        private Camera _view;
        protected RectTransform Page => _host;
        private RectTransform _host, _panel, _arrow, _tag, _noticePlate;
        private Text _tagWords;
        private int _corner, _stay;
        protected Text Big, Turn, Small, Foot, Notice;

        public string BigLine => Big.text;
        public string TurnLine => Turn.text;
        public string SmallLine => Small.text;
        public string FootLine => Foot.text;
        public string NoticeLine => Notice.text;
        public bool Shown => _host.gameObject.activeSelf;

        /// <summary>How near the next thing is when the arrow has nothing left to say.</summary>
        protected abstract float ArrowHidesMetres { get; }
        /// <summary>What the panel keeps clear of, in the page's units about a racer or a mark: half its width, below, above.</summary>
        protected abstract Vector3 RacerRoom { get; }
        protected abstract Vector3 MarkRoom { get; }
        /// <summary>True once the race it tells of is gone; the card goes with it.</summary>
        protected abstract bool Over { get; }
        /// <summary>Write the lines that have changed and say where things are. False leaves the card as it was.</summary>
        protected abstract bool Say(out Places places);

        protected static T Make<T>(string name, Camera view) where T : RaceCard
        {
            T card = new GameObject(name).AddComponent<T>();
            card._view = view;
            return card;
        }

        protected void NameTheOther(string words) => _tagWords.text = words;

        /// <summary>A plate's view: draw into this camera's own picture instead of on the screen.</summary>
        public void DrawThrough(Camera cam)
        {
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = cam;
            _canvas.planeDistance = cam.nearClipPlane + 1f;
            _canvas.sortingOrder = PlateSortingOrder;
            SortingLayer[] layers = SortingLayer.layers;
            _canvas.sortingLayerID = layers[layers.Length - 1].id;
        }

        protected virtual void Awake()
        {
            _host = PaperUi.MakeScreen(transform, name + "_Canvas", SortingOrder, pixelFace: true);
            _canvas = _host.parent.GetComponent<Canvas>();
            var clicks = _host.parent.GetComponent<GraphicRaycaster>();
            if (clicks != null) clicks.enabled = false;
            _panel = Fill("Panel", _host, Vector2.zero, new Vector2(PanelWidth, PanelHeight), Panel);
            Big = PanelLine(BigSize, 6f, 44f, PaperUi.Chalk);
            Turn = PanelLine(BigSize, 48f, 44f, PaperUi.Chalk);
            Small = PanelLine(SmallSize, 92f, 36f, PaperUi.Chalk);
            Foot = PanelLine(SmallSize, 126f, 36f, PaperUi.ChalkFaint);
            Stand(0);
            _noticePlate = Fill("Notice", _host, new Vector2((PaperUi.ReferenceResolution.x - NoticeWidth) * 0.5f, -NoticeY), new Vector2(NoticeWidth, 44f), Panel);
            Notice = Line(BigSize, NoticeY, 44f, PaperUi.WarnInk);

            _tagWords = Line(SmallSize, 0f, 30f, PaperUi.WarnInk);
            _tag = _tagWords.rectTransform;
            _tag.anchorMin = _tag.anchorMax = _tag.pivot = new Vector2(0.5f, 0.5f);
            _tag.sizeDelta = new Vector2(120f, 30f);

            _arrow = new GameObject("Pointer", typeof(RectTransform)).GetComponent<RectTransform>();
            _arrow.SetParent(_host, false);
            _arrow.anchorMin = _arrow.anchorMax = _arrow.pivot = new Vector2(0.5f, 0.5f);
            _arrow.sizeDelta = Vector2.zero;
            Barb(35f); Barb(-35f);
        }

        private Text PanelLine(int size, float y, float height, Color ink) =>
            PaperUi.MakeText(_panel, "", size, TextAnchor.MiddleCenter, 0f, -y, PanelWidth, height, ink);

        private Text Line(int size, float y, float height, Color ink) => PaperUi.MakeText(_host, "", size, TextAnchor.MiddleCenter,
            0f, -y, PaperUi.ReferenceResolution.x, height, ink);

        protected static RectTransform Fill(string name, RectTransform parent, Vector2 at, Vector2 size, Color ink)
        {
            var rt = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = at; rt.sizeDelta = size;
            var image = rt.GetComponent<Image>();
            image.color = ink; image.raycastTarget = false;
            return rt;
        }

        // One side of the arrowhead, its tip at the pointer's own middle.
        private void Barb(float degrees)
        {
            RectTransform rt = Fill("Barb", _arrow, Vector2.zero, new Vector2(ArrowThick, ArrowLength), PaperUi.Chalk);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.localRotation = Quaternion.Euler(0f, 0f, degrees);
        }

        private void LateUpdate() => Paint();

        /// <summary>Say what the race says now.</summary>
        public void Paint()
        {
            if (Over) { Destroy(gameObject); return; }
            if (_view == null) _view = Camera.main;
            if (!Say(out Places places)) return;
            if (_host.gameObject.activeSelf != places.Shown) _host.gameObject.SetActive(places.Shown);
            if (!places.Shown) return;
            bool noticed = Notice.text.Length > 0;
            if (_noticePlate.gameObject.activeSelf != noticed) _noticePlate.gameObject.SetActive(noticed);
            PaintArrow(in places);
            PaintTag(in places);
            KeepClear(in places);
        }

        // ---- where the panel stands -------------------------------------------------------------

        private Vector2 Corner(int corner) => new Vector2(
            corner % 2 == 0 ? Edge : PaperUi.ReferenceResolution.x - PanelWidth - Edge,
            corner < 2 ? Edge : PaperUi.ReferenceResolution.y - PanelHeight - Edge);

        private void Stand(int corner)
        {
            _corner = corner;
            Vector2 at = Corner(corner);
            _panel.anchoredPosition = new Vector2(at.x, -at.y);
        }

        /// <summary>Move to another corner when what is next, or a racer, comes under the panel.</summary>
        private void KeepClear(in Places p)
        {
            if (_view == null || _stay-- > 0) return;
            int best = _corner, least = Covers(_corner, in p);
            for (int i = 0; i < Corners && least > 0; i++)
            {
                int covers = Covers(i, in p);
                if (covers < least) { least = covers; best = i; }
            }
            if (best == _corner) return;
            Stand(best);
            _stay = StayFrames;
        }

        // What is next counts for more than a racer: it is what the player is looking for.
        private int Covers(int corner, in Places p)
        {
            Vector2 at = Corner(corner) - PaperUi.ReferenceResolution * 0.5f;
            var panel = new Rect(at.x, -at.y - PanelHeight, PanelWidth, PanelHeight);
            int covers = 0;
            if (p.KeepsNextClear && panel.Overlaps(About(p.Next, MarkRoom))) covers += 4;
            if (panel.Overlaps(About(p.Player, RacerRoom))) covers += 2;
            if (p.HasOther && panel.Overlaps(About(p.Other, RacerRoom))) covers += 1;
            return covers;
        }

        private Rect About(Vector2 world, Vector3 room)
        {
            Vector2 at = OnPage(world);
            return new Rect(at.x - room.x, at.y - room.y, 2f * room.x, room.y + room.z);
        }

        private void PaintTag(in Places p)
        {
            Vector2 at = p.HasOther ? OnPage(p.Other) + Vector2.down * TagBelow : Vector2.zero;
            bool shown = p.HasOther && Mathf.Abs(at.x) < PaperUi.ReferenceResolution.x * 0.5f
                && Mathf.Abs(at.y) < PaperUi.ReferenceResolution.y * 0.5f;
            if (_tag.gameObject.activeSelf != shown) _tag.gameObject.SetActive(shown);
            if (shown) _tag.anchoredPosition = at;
        }

        /// <summary>A place in the world, from the middle of the page in the page's own units.</summary>
        private Vector2 OnPage(Vector2 world)
        {
            if (_view == null) return Vector2.zero;
            Vector2 seen = _view.WorldToViewportPoint(world);
            return Vector2.Scale(seen - new Vector2(0.5f, 0.5f), PaperUi.ReferenceResolution);
        }

        private void PaintArrow(in Places p)
        {
            Vector2 to = p.Next - p.Player;
            bool shown = p.PointsAtNext && to.magnitude > ArrowHidesMetres;
            if (_arrow.gameObject.activeSelf != shown) _arrow.gameObject.SetActive(shown);
            if (!shown) return;
            Vector2 way = to.normalized;
            _arrow.anchoredPosition = OnPage(p.Player) + way * ArrowOut;
            _arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg - 90f);
        }
    }
}
