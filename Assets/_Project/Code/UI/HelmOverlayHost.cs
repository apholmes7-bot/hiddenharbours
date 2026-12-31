using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using HiddenHarbours.Core;

namespace HiddenHarbours.UI
{
    /// <summary>
    /// The screen-space HELM OVERLAY (ADR 0025 S1, the band since H2): while the player pilots a
    /// motorised hull, the hull's diegetic controls draw at the bottom of the screen. A hull with a
    /// console draws the HELM BAND (the owner's 2026-09-24 ruling): a full-width strip 144·k tall
    /// whose pieces are the dash's own renders, laid out by <see cref="HelmBandLayout"/> and painted
    /// by <see cref="HelmBandController"/>. A hull without one draws a single card at the bottom
    /// centre: the outboard TILLER, or the lone binnacle LEVER.
    ///
    /// <para><b>Her own dash.</b> A hull the index names (<see cref="HelmDashLibrary"/>) draws her own
    /// tiller card (<see cref="HelmTillerCard"/>) or her own strip (<see cref="HelmOwnStrip"/>). One dash
    /// is loaded, from the moment she is boarded and never in one frame, and let go when she is left, with every picture only she uses. The
    /// shared strips' pixel copies stay for the next helm, until a strip that draws from other art is up.</para>
    ///
    /// <para><b>No focus.</b> The click-to-focus state (owner addition 2026-08-03) retired with the
    /// dash card: the band's wheel, lever and anchor switch are live at the band's own scale, and a
    /// press on the tiller starts its throttle drag: on her own card the arm's cell alone, on the shared
    /// card anywhere. A fitted instrument's housing in
    /// the band raises that instrument's own card (<see cref="HelmInstrumentExpansion"/>); while one
    /// is raised a press on the band away from every housing lowers it, and the card's own host
    /// takes Esc and every press inside the card.</para>
    ///
    /// <para><b>One state, one owner.</b> The band and the card render <see cref="IHelmControl.Drive"/>
    /// — the controller's own throttle — every frame; mouse input goes back as intents
    /// (<c>DragDrive</c>/<c>EndDrag</c>, detent semantics in Core). The overlay stores NO drive.
    /// Reads/writes ride <see cref="GameServices.HelmControl"/> only — this assembly references only
    /// Core, so it structurally cannot reach the Boats module (rule 4).</para>
    ///
    /// <para><b>Self-installing</b> (the SaveService/AudioDirector pattern): a
    /// <see cref="RuntimeInitializeOnLoadMethod"/> spawns one persistent host per play session, so
    /// every already-built scene shows the helm with no builder re-run. Headless-safe and inert
    /// without a registered helm service (EditMode/PlayMode tests, on foot, rowing).</para>
    ///
    /// <para><b>Perf (rule 7):</b> the band's pieces repaint and upload only on their own change keys
    /// (<see cref="HelmBandController"/>); the panel (and any cap without art) are untextured tinted quads, retinted
    /// only when the panel lights switch; piece rects move only when the screen or the rig does. The
    /// lone lever redraws only when its 1/48th-quantised drive or finish changes; the tiller only when
    /// a band segment or the gear flips (steering rotates the RectTransform, no re-raster). Zero
    /// per-frame allocation in the steady state.</para>
    /// </summary>
    // -45: BEFORE the instrument card hosts (-40), which read BandUp and the press routing this host
    // settles each frame — an ordering, not a race.
    [DefaultExecutionOrder(-45)]
    public sealed class HelmOverlayHost : MonoBehaviour
    {
        [Header("Canvas")]
        [Tooltip("Sorting order of the overlay canvas. Above the HUD band; below the raised " +
                 "instrument cards (62-64) and modal shells.")]
        [SerializeField] private int _sortingOrder = 60;

        private static HelmOverlayHost _instance;

        // True on a frame the band is drawn; cleared at the top of every Update, so a card host that
        // runs after this one never reads a band that is no longer on screen.
        private static bool _bandUp;

        private Canvas _canvas;
        private GameObject _cardGo;          // the card rect (position/size; never rotates)
        private RectTransform _cardRect;
        private RawImage _image;             // the instrument picture (tiller rotates about its clamp)
        private RectTransform _imageRect;

        private DrawSurface _surface;
        private Texture2D _texture;

        // The band: a tinted panel under one image per piece (a cap without art is tinted, untextured).
        private GameObject _bandGo;
        private RawImage _panel;
        private RectTransform _panelRect;
        private readonly RawImage[] _pieceImages = new RawImage[HelmBandGeometry.MaxPieces];
        private readonly RectTransform[] _pieceRects = new RectTransform[HelmBandGeometry.MaxPieces];

        // The radar's and the plotter's small buttons, where the strip has no room for their housings: day, night each.
        private readonly RawImage[] _cardButtons = new RawImage[2];
        private readonly Texture2D[] _cardButtonPictures = new Texture2D[4];
        private readonly Rect[] _cardButtonAt = new Rect[2];

        // What the band's images show (applied only when these move).
        private int _appliedW = -1, _appliedH = -1;
        private ConsoleRigKind _appliedRig = ConsoleRigKind.None;
        private HelmBand _appliedBand;
        private int _appliedUploads = -1;
        private int _appliedNight = -1;

        // Change-detection state (what the card's texture shows).
        private HelmControlStyle _shownStyle = HelmControlStyle.None;
        private int _shownLeverKey = int.MinValue;
        private HelmLeverFinish _shownFinish = (HelmLeverFinish)(-1);
        private int _shownBandLit = -1;
        private bool _shownForward = true;

        // Interaction state (the card).
        private bool _dragging;              // a live control drag session (lever grip / tiller band)
        private float _dragStartDrive;
        private float _dragStartScreenY;
        private bool _dragIsTiller;

        // The band (H2): painter + per-piece interaction.
        private const int AheadPaints = 2;          // the steps before the painting: her places, her screens
        private int _aheadStep;                     // how far she is, while she is made ready ahead of the wheel
        private string _coming;                      // the hull whose dash is being loaded ahead (null = none)
        private float _helmSeconds;                 // how long she has been steered: the drawn screens' own clock
        private readonly HelmBandController _bandCtl = new HelmBandController();
        private bool _bandShown;
        // The plain strip of her helm, shown at the wheel while her own is still coming. It has a painter of its own,
        // so that hers goes on being painted behind it and takes its place whole, in one frame. It is one picture, since
        // it has to be there whole in the very frame he takes the wheel.
        private readonly HelmBandController _standIn = new HelmBandController(joined: true);
        private HelmBandController _applied;         // whose pictures the images show
        private HelmBand _artKept;                   // the strip whose pixel copies were last kept

        // Her own dash: the hull it was looked up for (null = no boat), what was found, and its card.
        private HelmTillerCard _tillerCard;
        private HelmOwnStrip _ownStrip;
        private bool _appliedOwn;
        private string _dashHull;
        private HelmDashDef _dash;
        private readonly HashSet<Object> _ownArt = new HashSet<Object>();

        // True while what the Core footprint seam says is this host's statement (ADR 0050). Only an
        // owner clears it, so a host with no card up never stomps on anybody else's.
        private bool _footprintOwned;

        /// <summary>Which card the overlay shows right now (test seam).</summary>
        public enum HelmCardKind { None, Tiller, Lever, Band }

        /// <summary>The card currently shown. Exposed for tests.</summary>
        public HelmCardKind CardKind { get; private set; }

        /// <summary>The dash of the hull at whose helm the player is, or was last (null when she has none).</summary>
        public HelmDashDef Dash => _dash;
        /// <summary>True when the helm of the boat he is by or aboard can be drawn whole in the next frame.</summary>
        public bool HelmReady { get; private set; }

        /// <summary>The hull's own tiller card (test seam: the lean, the lit steps and the lamps).</summary>
        public HelmTillerCard TillerCard => _tillerCard;

        /// <summary>What stands behind the pieces of the hull's own strip (test seam).</summary>
        public HelmOwnStrip OwnStrip => _ownStrip;

        /// <summary>The band's painter and controls (test seam: pieces, wheel angle, steer session).</summary>
        public HelmBandController BandController => _bandCtl;

        /// <summary>True while the plain strip of her helm stands in at the wheel for her own, which is still coming.</summary>
        public bool StandInShown { get; private set; }

        /// <summary>The live host instance (test seam — the bootstrap spawns exactly one).</summary>
        public static HelmOverlayHost Instance => _instance;

        /// <summary>
        /// True while the helm band is on screen this frame. The instrument card hosts read it: with
        /// the band up, a press away from a raised card is the band's to route (a housing raises its
        /// own card, anywhere else lowers it), so the card host does not also treat it as its
        /// click-away. Static because the hosts are independent self-installing singletons; set from
        /// <see cref="Update"/>, which runs FIRST by execution order, so a reader never sees a stale
        /// band.
        /// </summary>
        public static bool BandUp => _bandUp;

        /// <summary>
        /// What the helm covers, as the Core footprint seam states it (ADR 0050): a wheel helm's band
        /// is a full-width band 144k tall on the bottom edge; the tiller's or the lone lever's card is
        /// that card alone (the title strip above it retired with the windows, H2). Nothing for no
        /// card, or for a card the screen gave no room. Pure, so EditMode pins it.
        /// </summary>
        public static HelmFootprintArea FootprintOf(HelmCardKind kind, Rect card, int screenH)
        {
            switch (kind)
            {
                case HelmCardKind.Band:
                    return HelmFootprintArea.FullWidthBand(HelmBandLayout.BandHeightPx(screenH));
                case HelmCardKind.Tiller:
                case HelmCardKind.Lever:
                    return HelmFootprintArea.OfCard(card);
                default:
                    return HelmFootprintArea.None;
            }
        }

        // Say what the helm covers, as this host. Change-detected in Core, so a band at rest costs one
        // struct compare a frame.
        private void PublishFootprint(in HelmFootprintArea area)
        {
            if (area.IsNone && !_footprintOwned) return;
            _footprintOwned = !area.IsNone;
            HelmFootprint.Publish(in area);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("HelmOverlayHost");
            _instance = go.AddComponent<HelmOverlayHost>();
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;

            var canvasGo = new GameObject("HelmOverlayCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = _sortingOrder;
            canvasGo.AddComponent<CanvasScaler>();   // constant pixel size — the rigs are pixel art

            _cardGo = new GameObject("InstrumentCard");
            _cardGo.transform.SetParent(canvasGo.transform, false);
            _cardRect = _cardGo.AddComponent<RectTransform>();
            _cardRect.anchorMin = _cardRect.anchorMax = new Vector2(0f, 0f);
            _cardRect.pivot = new Vector2(0f, 0f);

            var imageGo = new GameObject("Instrument");
            imageGo.transform.SetParent(_cardGo.transform, false);
            _imageRect = imageGo.AddComponent<RectTransform>();
            _image = imageGo.AddComponent<RawImage>();
            _image.raycastTarget = false;   // we hit-test ourselves; never block other UI

            _cardGo.SetActive(false);
            _tillerCard = new HelmTillerCard(canvasGo.transform);

            _bandGo = new GameObject("HelmBand");
            _bandGo.transform.SetParent(canvasGo.transform, false);
            var bandRect = _bandGo.AddComponent<RectTransform>();
            bandRect.anchorMin = bandRect.anchorMax = Vector2.zero;
            bandRect.pivot = Vector2.zero;
            bandRect.anchoredPosition = Vector2.zero;
            bandRect.sizeDelta = Vector2.zero;
            _panel = NewBandImage("Panel", out _panelRect);
            _ownStrip = new HelmOwnStrip(_bandGo.transform);
            for (int i = 0; i < _pieceImages.Length; i++)
            {
                _pieceImages[i] = NewBandImage("Piece" + i, out _pieceRects[i]);
                _pieceImages[i].gameObject.SetActive(false);
            }
            for (int b = 0; b < _cardButtons.Length; b++)
            {
                _cardButtons[b] = NewBandImage("CardButton" + b, out _);
                _cardButtons[b].gameObject.SetActive(false);
            }
            _bandGo.SetActive(false);
        }

        private RawImage NewBandImage(string name, out RectTransform rect)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_bandGo.transform, false);
            rect = go.AddComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            var image = go.AddComponent<RawImage>();
            image.raycastTarget = false;    // we hit-test ourselves; never block other UI
            return image;
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
                // The publication is only refreshed by Update, so a host that stops updating would
                // otherwise leave its band standing for the card hosts and keep a card raised over a
                // helm that is no longer drawn.
                _bandUp = false;
                HelmInstrumentExpansion.Collapse();
            }
            PublishFootprint(HelmFootprintArea.None);   // and for the footprint (a no-op unless ours)
            if (_texture != null) Destroy(_texture);
            foreach (Texture2D picture in _cardButtonPictures) if (picture != null) Destroy(picture);
            _bandCtl.ReleaseTextures();
            _standIn.ReleaseTextures();
            LeaveDash();
        }

        // A disabled host draws nothing, so it covers nothing.
        private void OnDisable()
        {
            if (_instance == this) _bandUp = false;
            PublishFootprint(HelmFootprintArea.None);
        }

        // Load the boat's dash behind the scenes and make room for it a picture a frame, so that no frame waits for
        // it: from the moment he comes near her berth, and at the wheel too where he went straight to it. True once
        // she can be drawn. No boat (gone from her berth, driving, back at the title): nothing is held.
        private bool GetReady(string hullId)
        {
            if (string.IsNullOrEmpty(hullId)) { LeaveDash(); return true; }
            if (string.Equals(hullId, _dashHull, System.StringComparison.Ordinal))
                return !_bandCtl.MakeRoom(_ownStrip.Layout);
            if (string.Equals(hullId, _coming, System.StringComparison.Ordinal)) return false;
            LeaveDash();
            ResourceRequest request = HelmDashLibrary.LoadAhead(hullId);
            if (request == null) { FindDash(hullId); return true; }     // none of her own, or one lent by a test
            _coming = hullId;
            request.completed += _ => Arrived(hullId, request.asset as HelmDashDef);
            return false;
        }

        private void Arrived(string hullId, HelmDashDef dash)
        {
            if (this != null && string.Equals(_coming, hullId, System.StringComparison.Ordinal)) { FindDash(hullId); return; }
            // She was left, or the wheel taken, before it came. Held or awaited by a sister, it stays.
            if (dash == null || ReferenceEquals(dash, _dash)) return;
            if (this != null && _coming != null && HelmDashLibrary.NameFor(_coming) == dash.name) return;
            HelmDashLibrary.Unload(dash, this != null ? _dash : null);
        }

        // Find this hull's own dash, once per hull. The last one is let go first, so two are never held.
        private void FindDash(string hullId)
        {
            if (string.Equals(hullId, _dashHull, System.StringComparison.Ordinal)) return;
            LeaveDash();
            _dashHull = hullId;
            _aheadStep = 0;
            _dash = HelmDashLibrary.Load(hullId);
            _tillerCard.Bind(_dash);
            _ownStrip.Bind(_dash, hullId);
        }

        // She is left: free her dash, and the pixel copies of what only she uses. What the shared strips
        // draw from stays, so the next helm is up at once.
        private void LeaveDash()
        {
            _coming = null;
            if (_dashHull == null) return;
            _dashHull = null;
            _tillerCard.Unbind();
            if (_ownStrip.Layout != null) _bandCtl.ForgetArt();
            _ownStrip.Unbind();
            _ownArt.Clear();
            HelmDashLibrary.OwnArt(_dash, _ownArt);
            foreach (Object art in _ownArt)
                if (art is Texture2D sheet) HelmPieceBlit.Forget(sheet);
            _ownArt.Clear();
            HelmDashLibrary.Unload(_dash);
            _dash = null;
        }

        // Lay the band out for this fit, read what it shows and paint what changed.
        private void PaintBand(HelmBandController band, IHelmControl helm, IHelmInstruments seat, in HelmFit fit, bool own,
                               int sw, int sh, in HelmOverlaySettings cfg, int sentAtMost = int.MaxValue)
        {
            band.Layout(fit.Rig, fit.BandLayout, sw, sh);
            if (band == _bandCtl && !ReferenceEquals(band.Band, _artKept)) { band.KeepOnlyItsArt(); _artKept = band.Band; }
            HelmBandGlance glance = own || HelmDashGeometry.IsPilothouse(fit.Rig) ? Glance(seat) : HelmBandGlance.None;
            glance = WithFuel(in glance, seat);
            // One kinematics sample feeds the compass and the speed log.
            float heading = SampleHeadingDegrees(out BoatKinematics motion);
            // The wind and the speed are read only for a band that carries a piece to show them.
            if (band.ReadsWind) glance = WithWind(in glance, seat);
            if (band.ReadsSpeed) glance = WithSpeed(in glance, in motion);
            if (band == _bandCtl) _helmSeconds += Time.deltaTime;
            if (own) band.ReadScreens(seat, in fit, heading, _helmSeconds, in cfg);
            band.MostSentAFrame = own ? Mathf.Min(sentAtMost, cfg.PicturesSentAFrame) : 0;
            band.UpdateAndPaint(helm, in fit, heading, Time.deltaTime, in glance);
        }

        // Her own strip, painted, sent and laid out out of sight while he walks up to her or stands on her deck, so
        // that the frame he takes the wheel in asks for no new memory and sends only what changed. One thing a frame,
        // for nobody waits for it: the places, the screens, the painting, then its pictures one by one, because a busy
        // graphics card can hold up a whole frame over a single one. Once it is done a frame costs a few compares,
        // until the panel lights or the screen change. True when nothing is left to do.
        private bool PaintedAhead(HelmSlot slot)
        {
            HelmBandLayoutDef layout = _ownStrip.Layout;
            if (layout == null || !slot.TryHelmToMakeReady(out IHelmControl helm, out IHelmInstruments seat)) return true;
            int sw = HudScreen.Width, sh = HudScreen.Height;
            if (_bandShown && _appliedOwn && _applied == _bandCtl && _bandCtl.Shown(layout) && ReferenceEquals(_bandCtl.Band, _appliedBand)
                && _bandCtl.NightShown == HelmPanelLight.IsNight() && sw == _appliedW && sh == _appliedH) return true;
            HelmFit fit = helm.Fit;
            if (!HelmBandGeometry.CanDraw(fit.Rig, layout)) return true;
            fit = fit.WithBandLayout(layout);
            HelmOverlaySettings cfg = GameServices.HelmOverlay;
            CrossTo(true, helm);
            if (_aheadStep < AheadPaints)
            {
                _bandCtl.Layout(fit.Rig, fit.BandLayout, sw, sh);
                if (_aheadStep++ > 0) _bandCtl.ReadScreens(seat, in fit, SampleHeadingDegrees(out _), _helmSeconds, in cfg);
                return false;
            }
            PaintBand(_bandCtl, helm, seat, in fit, true, sw, sh, in cfg, sentAtMost: 1);
            if (!_bandCtl.Whole) return false;
            ApplyBand(_bandCtl, sw, sh, true);
            _ownStrip.Draw(_bandCtl, in fit, sw, sh, _bandCtl.NightShown, seat);
            return true;
        }

        // Crossing the band boundary invalidates the other path's change-detection keys.
        private void CrossTo(bool band, IHelmControl helm)
        {
            if (band == _bandShown) return;
            _bandCtl.Invalidate();
            if (!band) _bandCtl.Deactivate(helm);
            if (_dragging) { helm.EndDrag(); _dragging = false; }
            _shownStyle = HelmControlStyle.None;
            _shownLeverKey = int.MinValue;
            _shownBandLit = -1;
            _appliedRig = ConsoleRigKind.None;
            _appliedBand = null;
            _bandShown = band;
        }

        // Nothing half drawn at the wheel: her own strip is no card yet. The plain one stands in its room till then; it
        // only shows, and is worked by the keys.
        private void NotYetUp(IHelmControl helm, IHelmInstruments seat, HelmControlStyle style, in HelmOverlaySettings cfg)
        {
            if (_dragging) { helm.EndDrag(); _dragging = false; }
            _bandCtl.Deactivate(helm);
            _shownStyle = HelmControlStyle.None;
            CardKind = HelmCardKind.None;
            if (_cardGo.activeSelf) _cardGo.SetActive(false);
            StandInShown = style == HelmControlStyle.Lever && DrawStandIn(helm, seat, in cfg);
            if (_bandGo.activeSelf != StandInShown) _bandGo.SetActive(StandInShown);
            _tillerCard.Hide();
            PublishFootprint(style == HelmControlStyle.Lever
                ? FootprintOf(HelmCardKind.Band, default, HudScreen.Height) : HelmFootprintArea.None);
        }

        private bool DrawStandIn(IHelmControl helm, IHelmInstruments seat, in HelmOverlaySettings cfg)
        {
            HelmFit fit = helm.Fit;
            if (!HelmBandGeometry.CanDraw(fit.Rig, fit.BandLayout) && !HelmBandGeometry.HasBand(fit.Rig)) return false;
            int sw = HudScreen.Width, sh = HudScreen.Height;
            PaintBand(_standIn, helm, seat, in fit, false, sw, sh, in cfg);
            ApplyBand(_standIn, sw, sh, false);
            _ownStrip.Show(false);
            ShowCardButtons(_standIn, in fit);
            return true;
        }

        private void Update()
        {
            // ⚠ IsPlayerHelm, not HasHelm — the helm is drawn for the hand ON the wheel. HasHelm only
            // says an engine hull is under way, which is equally true of a boat somebody else is
            // steering (the owner's 2026-08-21 playtest: wheel and gauges drawn to a passenger).
            HelmSlot slot = GameServices.Helm;      // the wheel, her instruments and the boat underfoot, from one place
            IHelmControl helm = slot.Control;
            IHelmInstruments seat = slot.Instruments;
            HelmControlStyle style = helm != null && helm.IsPlayerHelm ? helm.Style : HelmControlStyle.None;
            _bandUp = false;       // republished below only if the band actually draws this frame

            // No helm, or hide-all (M): stand down. With hide-all the helm itself — drive, steer,
            // keys — keeps working, and one more press brings the band back.
            if (style == HelmControlStyle.None || BoatUiWindows.AllHidden)
            {
                if (_dragging && helm != null) helm.EndDrag();
                _dragging = false;
                _bandCtl.Deactivate(helm);
                HelmInstrumentExpansion.Collapse();   // nothing raised over a helm that is not drawn
                _shownStyle = HelmControlStyle.None;
                CardKind = HelmCardKind.None;
                PublishFootprint(HelmFootprintArea.None);
                if (_cardGo.activeSelf) _cardGo.SetActive(false);
                if (_bandGo.activeSelf) _bandGo.SetActive(false);
                StandInShown = false;
                _tillerCard.Hide();
                HelmReady = GetReady(seat != null ? seat.HullId : slot.BoatToMakeReadyId) && _dashHull != null
                            && PaintedAhead(slot);
                return;
            }

            HelmOverlaySettings cfg = GameServices.HelmOverlay;
            HelmReady = GetReady(seat != null ? seat.HullId : "");
            if (!HelmReady)
            {
                // He went straight to the wheel: she steers at once, and the plain strip of her helm stands there till her
                // own is all there. The room on screen is the same, so the camera does not move twice.
                NotYetUp(helm, seat, style, in cfg);
                return;
            }

            // A lever hull with a console draws the BAND (every rig the fleet has); a hull only falls
            // back to the lone lever card if it has no console at all.
            HelmFit fit = helm.Fit;
            // Her own places, where her dash lists them and the strip can draw them; else her helm's.
            bool own = HelmBandGeometry.CanDraw(fit.Rig, _ownStrip.Layout);
            if (own) fit = fit.WithBandLayout(_ownStrip.Layout);
            bool band = style == HelmControlStyle.Lever
                        && (HelmBandGeometry.CanDraw(fit.Rig, fit.BandLayout) || HelmBandGeometry.HasBand(fit.Rig));
            CrossTo(band, helm);

            if (band)
            {
                int sw = HudScreen.Width, sh = HudScreen.Height;
                PaintBand(_bandCtl, helm, seat, in fit, own, sw, sh, in cfg);
                if (!_bandCtl.Whole) { NotYetUp(helm, seat, style, in cfg); return; }      // up in a frame or two, and then whole
                CardKind = HelmCardKind.Band;
                if (_cardGo.activeSelf) _cardGo.SetActive(false);
                _tillerCard.Hide();
                if (!_bandGo.activeSelf) _bandGo.SetActive(true);
                ApplyBand(_bandCtl, sw, sh, own);
                StandInShown = false;
                if (own) _ownStrip.Draw(_bandCtl, in fit, sw, sh, _bandCtl.NightShown, seat);
                else _ownStrip.Show(false);
                ShowCardButtons(_bandCtl, in fit);

                _bandUp = true;
                PublishFootprint(FootprintOf(HelmCardKind.Band, default, sh));
                ReadBandPointer(helm, in fit, in cfg);
                return;
            }

            if (_bandGo.activeSelf) _bandGo.SetActive(false);
            CardKind = style == HelmControlStyle.Lever ? HelmCardKind.Lever : HelmCardKind.Tiller;

            if (style == HelmControlStyle.Tiller && _tillerCard.Dash != null)
            {
                if (_cardGo.activeSelf) _cardGo.SetActive(false);
                DrawOwnTiller(helm, seat, in cfg);
                return;
            }
            _tillerCard.Hide();
            if (!_cardGo.activeSelf) _cardGo.SetActive(true);

            int rigW = style == HelmControlStyle.Lever ? LeverRigRender.W : TillerRigRender.W;
            int rigH = style == HelmControlStyle.Lever ? LeverRigRender.H : TillerRigRender.H;

            Rect card = HelmOverlayLayout.CardRect(rigW, rigH, in cfg, HudScreen.Width, HudScreen.Height);
            if (HelmHullView.TryScreenRect(helm as Component, Camera.main, HudScreen.Width, HudScreen.Height, out Rect hull))
                card = HelmOverlayLayout.ClearHull(card, hull, HudScreen.Width);
            PublishFootprint(FootprintOf(CardKind, card, HudScreen.Height));

            LayoutCard(style, card, helm.Steer);
            Repaint(style, helm);
            ReadPointer(style, helm, card, card.height / rigH, in cfg);
        }

        // Her own tiller: at the strip's whole-number scale, moved aside or a whole step smaller when she lies under it.
        private void DrawOwnTiller(IHelmControl helm, IHelmInstruments instruments, in HelmOverlaySettings cfg)
        {
            int sw = HudScreen.Width, sh = HudScreen.Height;
            HelmHullView.TryScreenRect(helm as Component, Camera.main, sw, sh, out Rect hull);
            TillerCardShape shape = _tillerCard.Shape;
            Rect card = HelmOverlayLayout.PlaceOwnCard(in shape, HelmBandLayout.K(sh), in cfg, sw, hull, _tillerCard.Rect, out int k);
            PublishFootprint(FootprintOf(HelmCardKind.Tiller, card, sh));
            if (instruments == null || !instruments.TryReadFuel(out float fuel01)) fuel01 = -1f;
            var reading = new TillerReading(helm.Steer, helm.Drive, HelmPanelLight.IsNight(), fuel01);
            _tillerCard.Draw(card, k, in reading);
            ReadPointer(HelmControlStyle.Tiller, helm, _tillerCard.ArmRect, k, in cfg);
        }

        /// <summary>The compass's heading source: the PHYSICS ROOT's bow through the Core kinematics
        /// seam (<see cref="GameServices.ActiveBoat"/> — 0 = N, clockwise; never the counter-rotating
        /// visual child). 0 (North) when no probe is registered. The sample is handed back for the band's
        /// speed log (default, no boat, when there is no probe).</summary>
        private static float SampleHeadingDegrees(out BoatKinematics k)
        {
            IActiveBoatService probe = GameServices.ActiveBoat;
            if (probe == null) { k = default; return 0f; }
            k = probe.Sample();
            return k.HasBoat ? k.HeadingDegrees : 0f;
        }

        /// <summary>What the pilot bands' sounder housing shows: the depth through the Core instrument
        /// seam (the sounder's own throttled read), the hull's units, and the shallow alarm's blink —
        /// the same three things the sounder's glass draws, so the housing and the raised card cannot
        /// disagree.</summary>
        private static HelmBandGlance Glance(IHelmInstruments instruments)
        {
            if (instruments == null || instruments.Fit.Sounder == SounderKind.None
                || !instruments.TryReadDepth(out float depth))
                return HelmBandGlance.None;
            SounderPrefs prefs = instruments.SounderPrefs;
            bool lit = DepthSounder.ShallowAlarm(depth, in prefs)
                       && DepthSounder.BlinkPhase(Time.time, GameServices.DepthSounder.AlarmBlinkHz);
            return new HelmBandGlance(true, depth, prefs.Feet, lit);
        }

        /// <summary>Lay the hull's tank over the band's glance: the fuel gauge on every dash reads the
        /// real tank through the Core instrument seam (<see cref="IHelmInstruments.TryReadFuel"/>), and
        /// shows the unread face when there is no seam or no tank. Public and static so the reading can
        /// be proven without a canvas.</summary>
        public static HelmBandGlance WithFuel(in HelmBandGlance glance, IHelmInstruments instruments)
        {
            if (instruments == null || !instruments.TryReadFuel(out float fuel01))
                return glance.WithFuel(false, 0f);
            return glance.WithFuel(true, fuel01);
        }

        /// <summary>Lay the fitted wind instrument's reading over the band's glance, through the Core
        /// instrument seam (<see cref="IHelmInstruments.TryReadWind"/>, itself on the instruments'
        /// throttled tick). No seam, no instrument or no reading leaves the wind unread.</summary>
        public static HelmBandGlance WithWind(in HelmBandGlance glance, IHelmInstruments instruments)
        {
            if (instruments == null || !instruments.TryReadWind(out HelmWindReading reading))
                return glance.WithWind(false, default);
            return glance.WithWind(true, in reading);
        }

        /// <summary>Lay the hull's speed over the ground over the band's glance: the physics root's
        /// velocity from the same kinematics sample the compass reads. No boat leaves the speed unread.</summary>
        public static HelmBandGlance WithSpeed(in HelmBandGlance glance, in BoatKinematics k)
            => glance.WithSpeed(k.HasBoat, k.SpeedOverGround);

        // ---- layout -------------------------------------------------------------------------------

        // Hand the band's pieces to their images: rects only when the screen or the rig moved,
        // textures only when something was uploaded, tints only when the panel lights switched.
        private void ApplyBand(HelmBandController band, int sw, int sh, bool own)
        {
            int count = band.PieceCount;
            bool moved = sw != _appliedW || sh != _appliedH || band.Rig != _appliedRig || band.Band != _appliedBand
                         || own != _appliedOwn || band != _applied;
            if (moved)
            {
                Place(_panelRect, HelmBandLayout.BandRect(sw, sh));
                _panel.enabled = !own;         // her own panel, and the sea over an open boat's rail
                for (int i = 0; i < _pieceImages.Length; i++)
                {
                    // Her end caps are cut from her own sheet, behind the pieces.
                    bool on = i < count && band.Shows(i) && !(own && band.Piece(i).Kind == HelmBandPieceKind.Cap);
                    GameObject go = _pieceImages[i].gameObject;
                    if (go.activeSelf != on) go.SetActive(on);
                    if (!on) continue;
                    Place(_pieceRects[i], band.PieceRect(i));
                    bool cap = TintedCap(band, i);
                    if (cap) _pieceImages[i].texture = null;
                    else _pieceImages[i].color = Color.white;
                }
                _appliedW = sw;
                _appliedH = sh;
                _appliedRig = band.Rig;
                _appliedBand = band.Band;
                _applied = band;
                _appliedOwn = own;
                _appliedUploads = -1;
                _appliedNight = -1;
            }

            if (band.UploadCount != _appliedUploads)
            {
                for (int i = 0; i < count; i++)
                {
                    if (TintedCap(band, i)) continue;
                    Texture2D t = band.TextureOf(i);
                    if (_pieceImages[i].texture != t) _pieceImages[i].texture = t;
                    _pieceImages[i].uvRect = band.UvOf(i);
                }
                _appliedUploads = band.UploadCount;
            }

            int night = band.NightShown ? 1 : 0;
            if (night != _appliedNight)
            {
                bool lit = night == 1;
                _panel.color = HelmBandPlateRender.Panel(lit);
                Color32 capTint = HelmBandPlateRender.Cap(lit);
                for (int i = 0; i < count; i++)
                    if (TintedCap(band, i)) _pieceImages[i].color = capTint;
                _appliedNight = night;
            }
        }

        // The buttons of the instruments a narrow screen has no room for: made when the first is needed.
        private void ShowCardButtons(HelmBandController band, in HelmFit fit)
        {
            int night = band.NightShown ? 1 : 0;
            for (int b = 0; b < _cardButtons.Length; b++)
            {
                RawImage image = _cardButtons[b];
                Rect at = band.CardButton(b == 0 ? HelmBandPieceKind.RadarPlate : HelmBandPieceKind.GpsPlate, in fit);
                bool on = at.width > 0f;
                if (image.gameObject.activeSelf != on) image.gameObject.SetActive(on);
                if (!on) continue;
                int picture = b * 2 + night;
                if (_cardButtonPictures[picture] == null)
                {
                    var s = new DrawSurface(HelmBandLayout.CardButtonW, HelmBandLayout.CardButtonH);
                    HelmBandPlateRender.CardButton(s, b == 1, night == 1);
                    s.ToTexture(ref _cardButtonPictures[picture]);
                }
                if (image.texture != _cardButtonPictures[picture]) image.texture = _cardButtonPictures[picture];
                if (_cardButtonAt[b] != at) { Place(image.rectTransform, at); _cardButtonAt[b] = at; }
            }
        }

        // An end cap with no art of its own is an untextured quad, tinted by the panel lights; a cap the
        // layout names art for is drawn like any other piece.
        private static bool TintedCap(HelmBandController band, int i)
            => band.Piece(i).Kind == HelmBandPieceKind.Cap && !band.ArtShown(i);

        private static void Place(RectTransform rt, Rect r)
        {
            rt.anchoredPosition = new Vector2(r.xMin, r.yMin);
            rt.sizeDelta = new Vector2(r.width, r.height);
        }

        private void LayoutCard(HelmControlStyle style, Rect card, float steer)
        {
            _cardRect.anchoredPosition = new Vector2(card.xMin, card.yMin);
            _cardRect.sizeDelta = new Vector2(card.width, card.height);

            _imageRect.anchorMin = Vector2.zero;
            _imageRect.anchorMax = Vector2.one;
            _imageRect.offsetMin = Vector2.zero;
            _imageRect.offsetMax = Vector2.zero;

            if (style == HelmControlStyle.Tiller)
            {
                // The rig draws the tiller STRAIGHT UP; the caller rotates it about the clamp pivot
                // (tillerRig.js:37-45). Pivot in UI space: x centred, y measured from the BOTTOM.
                _imageRect.pivot = new Vector2(TillerRigRender.PivotX / (float)TillerRigRender.W,
                                               1f - TillerRigRender.PivotY / (float)TillerRigRender.H);
                // The PHYSICAL tiller sense (owner fix 2026-08-03): steer to starboard = handle to
                // port — the deliberate inverse of the preview harness's display-joystick rotation.
                // See HelmOverlayLayout.TillerHandleAngleZDeg for the full convention citation.
                _imageRect.localEulerAngles =
                    new Vector3(0f, 0f, HelmOverlayLayout.TillerHandleAngleZDeg(steer));
            }
            else
            {
                _imageRect.pivot = new Vector2(0.5f, 0.5f);
                _imageRect.localEulerAngles = Vector3.zero;
            }
        }

        // ---- painting (change-detected, rule 7) ----------------------------------------------------

        private void Repaint(HelmControlStyle style, IHelmControl helm)
        {
            float drive = helm.Drive;
            if (style == HelmControlStyle.Lever)
            {
                int key = LeverRigGeometry.QuantizeKey(drive);
                HelmLeverFinish finish = helm.LeverFinish;
                if (style == _shownStyle && key == _shownLeverKey && finish == _shownFinish) return;
                EnsureSurface(LeverRigRender.W, LeverRigRender.H);
                LeverRigRender.Render(_surface, drive, finish);
                _surface.ToTexture(ref _texture);
                _image.texture = _texture;
                _shownStyle = style;
                _shownLeverKey = key;
                _shownFinish = finish;
            }
            else
            {
                // The band lights round(|drive|*10) segments (tillerRig.js:80) — repaint on that,
                // the gear side, or first show. running is true at a manned helm (no engine start/stop
                // state exists yet); warn/press/blink stay off in S1.
                float throttle = Mathf.Abs(drive);
                int lit = DrawSurface.JsRound(Mathf.Clamp01(throttle) * 10.0);
                bool forward = drive >= 0f;
                if (style == _shownStyle && lit == _shownBandLit && forward == _shownForward) return;
                EnsureSurface(TillerRigRender.W, TillerRigRender.H);
                TillerRigRender.Render(_surface, throttle, running: true, press: false,
                                       forward: forward, warn: false, blink: false);
                _surface.ToTexture(ref _texture);
                _image.texture = _texture;
                _shownStyle = style;
                _shownBandLit = lit;
                _shownForward = forward;
            }
        }

        private void EnsureSurface(int w, int h)
        {
            if (_surface == null || _surface.Width != w || _surface.Height != h)
                _surface = new DrawSurface(w, h);
        }

        // ---- pointer -------------------------------------------------------------------------------

        /// <summary>
        /// The band's pointer routing (H2). A live wheel or lever drag finishes on its own terms, off
        /// the band or not, unless something is opened over the helm (<see cref="HelmPointer"/>), which
        /// ends it. Otherwise a press goes, in order: nowhere while such a thing is open or the press
        /// is on a window's chrome; to the raised card's own host when it lands inside
        /// that card; to a fitted housing, which raises its card (or lowers it, pressed again); to
        /// lowering the raised card, anywhere else; and only then to the band's controls. This host
        /// reads no keyboard: Esc is the raised card's, and the keys steer through the controller.
        /// </summary>
        private void ReadBandPointer(IHelmControl helm, in HelmFit fit, in HelmOverlaySettings cfg)
        {
            var mouse = Mouse.current;
            if (HelmPointer.StandsDown)
            {
                if (_bandCtl.Interacting) _bandCtl.Track(helm, Vector2.zero, held: false, Time.deltaTime);
                return;
            }
            if (mouse == null) return;
            Vector2 pos = mouse.position.ReadValue();

            if (_bandCtl.Interacting)
            {
                _bandCtl.Track(helm, pos, mouse.leftButton.isPressed, Time.deltaTime);
                return;
            }

            if (!mouse.leftButton.wasPressedThisFrame) return;

            // A raised card typing a name holds the keyboard (the plotter's editor): it owns the
            // pointer outright, so its click commits the edit rather than this one lowering it.
            if (HelmKeyCapture.IsCapturing) return;

            // A press on ANY window's chrome (the watch's ×) is that window's business — never this
            // band's (2026-08-07 ruling).
            if (BoatUiWindows.OverAnyChrome(pos)) return;

            // Inside a raised card the card's controls are live; its host routes the press.
            if (HelmInstrumentExpansion.TryRaisedCard(out Rect raised) && raised.Contains(pos)) return;

            HelmInstrumentSlot slot = _bandCtl.PlateAt(in fit, pos);
            if (slot != HelmInstrumentSlot.None)
            {
                HelmInstrumentExpansion.Click(slot);   // raise it, switch to it, or lower it again
                return;
            }
            if (HelmInstrumentExpansion.AnyExpanded)
            {
                HelmInstrumentExpansion.Collapse();    // the click-away
                return;
            }
            if (_bandCtl.Contains(pos)) _bandCtl.PressControls(helm, pos, in cfg);
        }

        /// <summary>
        /// The card's pointer (a tiller hull, or a lever hull with no console). No focus: a press inside
        /// <paramref name="card"/> starts the tiller's throttle drag (her own card hands in the arm's cell
        /// alone, the shared one its whole card), and a press on the lone lever is a grip drag or a
        /// travel-guide jump, live at the card's own scale (<paramref name="scale"/>, screen px per rig px).
        /// </summary>
        private void ReadPointer(HelmControlStyle style, IHelmControl helm, Rect card, float scale,
                                 in HelmOverlaySettings cfg)
        {
            var mouse = Mouse.current;
            if (HelmPointer.StandsDown)
            {
                if (_dragging) { helm.EndDrag(); _dragging = false; }
                return;
            }
            if (mouse == null) return;
            Vector2 pos = mouse.position.ReadValue();
            bool down = mouse.leftButton.wasPressedThisFrame;
            bool held = mouse.leftButton.isPressed;

            if (_dragging)
            {
                if (held)
                {
                    if (_dragIsTiller)
                    {
                        // The drag is measured in the card's own px, so it divides by the scale the
                        // card is DRAWN at, HUD factor included.

                        helm.DragDrive(HelmOverlayLayout.TillerDragDrive(
                            _dragStartDrive, pos.y - _dragStartScreenY, scale, cfg.TillerDragFullDrivePx));
                    }
                    else
                    {
                        // Off-card during a drag still tracks (the JS preview's behaviour: the grip
                        // follows the pointer's nearest travel point) — ScreenToRig's rigPx stays
                        // valid outside 0..1, only the containment bool goes false.
                        HelmOverlayLayout.ScreenToRig(pos, card, LeverRigRender.W, LeverRigRender.H,
                                                      out Vector2 rigPx);
                        helm.DragDrive(HelmOverlayLayout.LeverSigAt(rigPx));
                    }
                }
                else
                {
                    helm.EndDrag();
                    _dragging = false;
                }
                return;
            }

            if (!down || !card.Contains(pos)) return;

            // A press on ANY window's chrome belongs to that window, never to this card
            // (2026-08-07 ruling).
            if (BoatUiWindows.OverAnyChrome(pos)) return;

            if (style == HelmControlStyle.Lever)
            {
                HelmOverlayLayout.ScreenToRig(pos, card, LeverRigRender.W, LeverRigRender.H, out Vector2 rigPx);
                if (HelmOverlayLayout.IsOnGrip(rigPx, helm.Drive, cfg.GrabRadiusPx))
                {
                    _dragging = true;          // drag the grip — continuous drive, live while dragging
                    _dragIsTiller = false;
                    helm.DragDrive(HelmOverlayLayout.LeverSigAt(rigPx));
                }
                else
                {
                    // Click the travel guide: jump-to-sig, then the lever holds (neutral snap applies).
                    helm.DragDrive(HelmOverlayLayout.LeverSigAt(rigPx));
                    helm.EndDrag();
                }
            }
            else
            {
                _dragging = true;              // tiller: vertical drag over the card walks the drive
                _dragIsTiller = true;
                _dragStartDrive = helm.Drive;
                _dragStartScreenY = pos.y;
            }
        }
    }
}
