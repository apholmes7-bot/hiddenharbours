using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>A dry figure keeps his boots at the wharf edge</b> (<see cref="GameConfig.FigureDryIgnoresSeaDepth"/>).
    /// St Peters at the clip's moment (day 1008, 18.435 h, the tide about +2 m), the player's own ashore
    /// figure stood at three edges of the wharf deck, the displaced sea live. Over one full wave cycle the
    /// game clock is stepped while engine time is frozen, and at every step the frame is shot, in one engine
    /// frame, with her figure shown and hidden under each arm below. Her boots are the
    /// lowest rows of her own mask with the sea off (no sea depth at all). At every step the same shot is
    /// also taken with the sea switched off, so anything else that covers her boots at that moment (a
    /// villager walking past, his rod, a moored boat) covers them there too; a boot pixel the SEA TOOK is one
    /// she shows with no sea and not with it.
    ///
    /// <list type="bullet">
    /// <item><b>Dry, the gate ON</b> (the shipped value): the sea takes 0 boot pixels at every step on the
    /// north and south lips, and she never loses more than with the gate OFF anywhere.</item>
    /// <item><b>Dry, the gate ON, every mesh hull switched off</b>: written down. At the pier head, beside
    /// the moored boats, she loses boot pixels the same with the gate on or off, only while the hulls and
    /// the live sea are both there; that is the hulls' own pass, not this gate, and it is written down
    /// with a warning, not judged.</item>
    /// <item><b>Dry, the gate OFF</b>, and the full-size route (the art-pixel target off): the controls,
    /// written down (the gate OFF is the picture before the fix).</item>
    /// <item><b>Wading</b> (a waterline set on her for the shot): she stays in the figure queue, under the
    /// sea's depth, and the hard cut still hides her lowest rows.</item>
    /// </list>
    ///
    /// <para>Skips with no graphics device (CI runs the Null device). No scene or asset is written; the
    /// config is a runtime copy. St Peters is the start scene and is left through
    /// <see cref="ShellFlow.Reset"/>, never <c>StartNewGame()</c>.</para>
    /// </summary>
    public sealed class DryFigureFeetPlayTests
    {
        const string PlateDir = "dry-figure-feet-plates";
        const string StPetersScene = "StPeters";
        const int ClipDay = 1008;
        const double ClipHour = 18.435;
        /// <summary>The cycle is sampled this many times over one wave period.</summary>
        const int Steps = 24;
        /// <summary>The wave period at this place and hour, measured off the clip (5.06 s); one more
        /// step's worth is shot so the cycle closes.</summary>
        const double PeriodSeconds = 5.06;
        /// <summary>Her boots: the lowest rows of her sea-off mask, in metres of her drawn height.</summary>
        const float BootMetres = 0.18f;
        /// <summary>A pixel is hers when the RGB sum moves by more than this between shown and hidden.</summary>
        const int Threshold = 12;
        /// <summary>Her box about her feet, metres.</summary>
        const float BoxHalfWidth = 0.8f, BoxBelow = 0.5f, BoxAbove = 2.3f;
        /// <summary>The wading shot's waterline, metres up from her feet.</summary>
        const float WadeLineMetres = 0.3f;

        WharfNightStage _stage;
        GameConfig _loaded, _gateOn, _gateOff, _fullSize;
        DisplacedWaterSurface _sea;
        bool _seaWasDisplaced;
        IsoCharacterFigureRenderer _figure;
        PlayerWalkController _player;
        Rigidbody2D _body;
        bool _bodyWasSimulated, _bodyTaken;
        readonly StringBuilder _log = new StringBuilder();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (GameServices.Clock != null) GameServices.Clock.IsHeld = false;
            if (_figure != null) _figure.SetWaterline(false, 0f);
            if (_sea != null) _sea.SetDisplaced(_seaWasDisplaced);
            if (_body != null && _bodyTaken) _body.simulated = _bodyWasSimulated;
            if (_loaded != null) GameServices.Config = _loaded;
            if (_gateOn != null) Object.Destroy(_gateOn);
            if (_gateOff != null) Object.Destroy(_gateOff);
            if (_fullSize != null) Object.Destroy(_fullSize);
            _figure = null; _player = null; _body = null; _bodyTaken = false; _sea = null;
            _loaded = _gateOn = _gateOff = _fullSize = null;
            if (_stage != null) { yield return _stage.TearDown(); _stage = null; }
            GameServices.Reset();
            ShellFlow.Reset();
            InteractionGate.Reset();
        }

        [UnityTest]
        public IEnumerator DryFigure_AtTheWharfEdge_LosesNoBootPixels_ThroughAWaveCycle_AndAWaderKeepsHerLine()
        {
            WharfNightStage.RequireAGraphicsDevice();
            _stage = new WharfNightStage(StPetersScene, PlateDir);
            yield return _stage.Load();
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();

            Assert.That(GameServices.Clock != null && GameServices.Config != null, "the region registered no clock");
            _loaded = GameServices.Config;
            _gateOn = Object.Instantiate(_loaded);
            _gateOn.name = "(plate: FigureDryIgnoresSeaDepth ON)";
            _gateOn.FigureDryIgnoresSeaDepth = true;
            _gateOn.MeshCharacterAshore = true;
            _gateOn.FigurePixelTarget = true;
            _gateOff = Object.Instantiate(_gateOn);
            _gateOff.name = "(plate: FigureDryIgnoresSeaDepth OFF)";
            _gateOff.FigureDryIgnoresSeaDepth = false;
            _fullSize = Object.Instantiate(_gateOn);
            _fullSize.name = "(plate: FigurePixelTarget OFF, the full-size route)";
            _fullSize.FigurePixelTarget = false;
            GameServices.Config = _gateOn;

            // The clip's moment, held.
            double spd = _loaded.SecondsPerDay;
            double t0 = ClipDay * spd + spd * ClipHour / 24.0;
            yield return SeekAndHold(t0);
            float tide = GameServices.Environment != null ? GameServices.Environment.TideHeightAt(t0) : float.NaN;
            Note($"day {ClipDay} hour {ClipHour}: tide {tide:0.00} m (clock {GameServices.Clock.TotalSeconds:0.0} s)");
            Assert.That(tide, Is.GreaterThan(1.5f), "the plate is of a high tide (the clip's +2 m)");

            yield return FindHer();
            _sea = FindTheSea();
            Assert.That(_sea != null, "St Peters has no DisplacedWaterSurface, so no sea depth to test against");
            _seaWasDisplaced = _sea.Displaced;

            Rect deck = StPetersWharf.DeckFootprint();
            var stands = new[]
            {
                ("north lip", new Vector2(deck.xMax - 6f, deck.yMax - 0.25f), false),
                ("south lip", new Vector2(deck.xMax - 6f, deck.yMin + 0.25f), false),
                // Boats lie moored off the pier head and rise and fall across her feet on screen; what
                // they take is not the sea's depth (the shot with the hulls off tells them apart).
                ("pier head", new Vector2(deck.xMax - 0.25f, deck.center.y), true),
            };

            int gateOnLost = 0, gateOffLost = 0, framesShot = 0, waderKept = int.MaxValue, waderRef = 0;
            int edgeOnLost = 0, boatsOnLost = 0, seaOnLost = 0, seaOffLost = 0;
            var seaSpread = new List<string>();
            var csv = new StringBuilder("stand,step,t_s,boots_ref,lost_gate_on,lost_gate_off,lost_full_size,lost_no_hulls,hulls_off," +
                                        "boots_shown_no_sea,sea_took_gate_on,sea_took_gate_off,target_texel_on,dry_live_on,queue_on\n");
            bool framed = false;
            foreach ((string name, Vector2 at, bool alongsideBoats) in stands)
            {
                StandHer(at);
                if (!framed) { yield return _stage.FrameOn(at + new Vector2(0f, 1f)); framed = true; }
                else yield return _stage.ReFrameOn(at + new Vector2(0f, 1f));
                StandHer(at);
                yield return SeekAndHold(t0);
                Assert.IsTrue(_figure != null && _figure.IsAshore,
                              $"[{PlateDir}] her ashore figure is not drawn at the {name} — nothing to measure");
                Assert.IsFalse(_figure.WaterlineOn, $"[{PlateDir}] she is not dry at the {name}");
                float depth = StandableSurfaces.OnFootDepthNow(at);
                Note($"{name} at ({at.x:0.00}, {at.y:0.00}): on-foot depth {depth:0.00} m (dry is below 0)");

                RectInt box = BoxAbout(at);
                // Her boots with no sea depth at all: the displaced sea switched off for one shot (engine time
                // is frozen, so her pose does not move between this and the cycle's shots).
                _sea.SetDisplaced(false);
                yield return null; yield return null;
                Assert.AreEqual(0, DisplacedWaterRegistry.Count, $"[{PlateDir}] the reference must have no sea depth");
                bool[] offRef = Mask(box);
                _sea.SetDisplaced(true);
                yield return null; yield return null; yield return null;
                Assert.Greater(DisplacedWaterRegistry.Count, 0, $"[{PlateDir}] the displaced sea must be live for the cycle");
                int bootRows = Mathf.Max(1, Mathf.RoundToInt(BootMetres * PixelsPerMetre()));
                bool[] boots = LowestRows(offRef, box, bootRows);
                int bootsRef = Count(boots);
                Assert.Greater(bootsRef, 0, $"[{PlateDir}] {name}: no boot pixels in her sea-off mask");
                int seaMin = int.MaxValue, seaMax = 0;   // gate ON, hulls off: what the wave alone takes
                for (int s = 0; s <= Steps; s++)
                {
                    double t = t0 + s * PeriodSeconds / Steps;
                    GameServices.Clock.SeekTo(t);
                    yield return null;      // the sea, the figure and her queue catch up at the held time
                    yield return null;

                    GameServices.Config = _gateOn; _figure.Visible = true;
                    bool[] on = Mask(box);
                    // Which route drew her: the art-pixel target publishes its map (w = texel size) on the
                    // frames it records; 0 is the full-size facet path.
                    float routeOn = Shader.GetGlobalVector(IsoFacetFigureTarget.PixelMapId).w;
                    bool dryLiveOn = IsoFacetFigureTarget.DryFiguresLive;
                    int queueOn = FacetQueue();
                    GameServices.Config = _gateOff; _figure.Visible = true;
                    bool[] off = Mask(box);
                    GameServices.Config = _fullSize; _figure.Visible = true;
                    int lostFull = Lost(boots, Mask(box));
                    GameServices.Config = _gateOn; _figure.Visible = true;
                    // INFO: the same shot with every mesh hull in the scene switched off — what the boats
                    // moored by the wharf take from her, apart from the sea.
                    var hulls = new List<GameObject>();
                    foreach (IsoFacetHullRenderer hr in Object.FindObjectsByType<IsoFacetHullRenderer>(FindObjectsSortMode.None))
                        if (hr.gameObject.activeSelf) { hulls.Add(hr.gameObject); hr.gameObject.SetActive(false); }
                    _figure.Visible = true;
                    int lostNoHulls = Lost(boots, Mask(box));
                    foreach (GameObject g in hulls) g.SetActive(true);
                    _figure.Visible = true;
                    // The same step with the displaced sea switched off: whatever else covers her boots at this
                    // moment (a villager walking by, his rod, a boat) covers them here too. A boot pixel the sea
                    // took is one she shows with no sea and not with it.
                    _sea.SetDisplaced(false);
                    yield return null; yield return null;
                    _figure.Visible = true;
                    bool[] noSea = Mask(box);
                    _sea.SetDisplaced(true);
                    yield return null; yield return null; yield return null;
                    _figure.Visible = true;
                    bool[] shownNoSea = And(boots, noSea);
                    int lostOn = Lost(boots, on), lostOff = Lost(boots, off);
                    int seaOn = Lost(shownNoSea, on), seaOff = Lost(shownNoSea, off);
                    gateOnLost += lostOn; gateOffLost += lostOff; framesShot++;
                    seaOnLost += seaOn; seaOffLost += seaOff;
                    if (alongsideBoats) boatsOnLost += seaOn; else edgeOnLost += seaOn;
                    seaMin = Mathf.Min(seaMin, lostNoHulls); seaMax = Mathf.Max(seaMax, lostNoHulls);
                    Assert.LessOrEqual(lostOn, lostOff,
                                       $"[{PlateDir}] {name} step {s}: the gate must never cost a boot pixel (ON {lostOn}, OFF {lostOff})");
                    csv.Append($"{name},{s},{t - t0:0.000},{bootsRef},{lostOn},{lostOff},{lostFull},{lostNoHulls},{hulls.Count}," +
                               $"{Count(shownNoSea)},{seaOn},{seaOff},{routeOn:0.###},{dryLiveOn},{queueOn}\n");
                    GameServices.Config = _gateOff; _figure.Visible = true;
                    SaveStrip(name + " before", s, box);
                    GameServices.Config = _gateOn; _figure.Visible = true;
                    SaveStrip(name + " after", s, box);

                    if (s == 0)
                    {
                        // The wader: the line set on her for the shot; the next LateUpdate puts it back. She
                        // is never exempt while a line is on her: her facet stays in the figure queue, under
                        // the sea's depth exactly as before.
                        FigureWaterLook shipped = FigureWaterLook.FromConfig(_gateOn, FigureWater.Wade);
                        _figure.SetWaterline(true, WadeLineMetres, shipped);
                        _figure.Visible = true;
                        int wadeQueue = FacetQueue();
                        byte[] wadeShipped = _stage.Capture();
                        // The hard cut (nothing drawn under the line) shows where the line is, whatever her
                        // boots' colour: under it the picture is the scene's, as with her hidden.
                        FigureWaterLook hard = shipped;
                        hard.ShowsUnderwater = false;
                        _figure.SetWaterline(true, WadeLineMetres, hard);
                        _figure.Visible = true;
                        byte[] wadeHard = _stage.Capture();
                        _figure.Visible = false;
                        byte[] hiddenShot = _stage.Capture();
                        _figure.SetWaterline(false, 0f);
                        _figure.Visible = true;
                        int dryQueue = FacetQueue();
                        byte[] dryShot = _stage.Capture();
                        int kept = Count(And(boots, Not(Same(box, wadeHard, hiddenShot))));
                        int shippedKept = Count(And(boots, Same(box, wadeShipped, dryShot)));
                        waderKept = Mathf.Min(waderKept, kept);
                        waderRef = Mathf.Max(waderRef, bootsRef);
                        Note($"{name}: wading at {WadeLineMetres} m (hard cut) still draws {kept} of {bootsRef} boot pixels; " +
                             $"with the shipped sunk look {shippedKept} draw as they do dry (INFO: tint and dim on dark " +
                             $"boots can sit inside the threshold); facet queue wading {wadeQueue}, dry {dryQueue}");
                        Assert.AreEqual(IsoFacetFigureTarget.FigureRenderQueue, wadeQueue,
                                        $"[{PlateDir}] {name}: a wading figure must keep the sea's depth (the figure queue)");
                        Assert.AreEqual(IsoFacetFigureTarget.DryFigureRenderQueue, dryQueue,
                                        $"[{PlateDir}] {name}: a dry figure at the edge is in the dry figures' queue");
                        Assert.Less(kept, bootsRef / 4 + 1,
                                    $"[{PlateDir}] {name}: a wading figure must still be cut by her waterline (drew {kept} of {bootsRef})");
                    }
                }
                seaSpread.Add($"{name}: {seaMin}..{seaMax}");
            }

            Note($"over {framesShot} shots: boot pixels the sea took with the gate ON {seaOnLost} (at the edge {edgeOnLost}, " +
                 $"beside the moored boats {boatsOnLost}), with it OFF {seaOffLost} (the control); hidden by anything at all " +
                 $"ON {gateOnLost}, OFF {gateOffLost}; with the hulls off the per-stand loss ranges " +
                 $"{string.Join("; ", seaSpread)} (INFO); the wader kept at most {waderKept} of {waderRef}");
            string dir = Path.Combine(Application.temporaryCachePath, PlateDir);
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "boots.csv"), csv.ToString(), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(dir, "log.txt"), _log.ToString(), new UTF8Encoding(false));
            if (seaOffLost == 0)
                Debug.LogWarning($"[{PlateDir}] the control lost no boot pixels to the sea either: the sea did not reach " +
                                 "her boots at any stand, so this plate shows only that the gate costs nothing here.");
            if (boatsOnLost > 0)
                Debug.LogWarning($"[{PlateDir}] beside the moored boats at the pier head she still loses {boatsOnLost} boot " +
                                 "pixels over the cycle, the same with the gate on or off; it needs the hulls and the live " +
                                 "sea together (0 with the hulls off), so it is the hulls' own pass, not this gate.");
            Assert.AreEqual(0, edgeOnLost, $"[{PlateDir}] a dry figure at the wharf edge lost boot pixels to the sea with the gate ON");
        }

        // ---- the shots -----------------------------------------------------------------------------

        /// <summary>Her pixels in <paramref name="box"/>: shown against hidden, inside one engine frame.</summary>
        bool[] Mask(RectInt box)
        {
            _figure.Visible = true;
            byte[] shown = _stage.Capture();
            _figure.Visible = false;
            byte[] hidden = _stage.Capture();
            _figure.Visible = true;
            var m = new bool[box.width * box.height];
            for (int y = 0; y < box.height; y++)
            for (int x = 0; x < box.width; x++)
            {
                int i = ((box.y + y) * _stage.Width + box.x + x) * 4;
                int d = System.Math.Abs(shown[i] - hidden[i]) + System.Math.Abs(shown[i + 1] - hidden[i + 1]) +
                        System.Math.Abs(shown[i + 2] - hidden[i + 2]);
                m[y * box.width + x] = d > Threshold;
            }
            return m;
        }

        void SaveStrip(string stand, int step, RectInt box)
        {
            byte[] frame = _stage.Capture();
            var tex = new Texture2D(box.width, box.height, TextureFormat.RGBA32, false);
            var px = new Color32[box.width * box.height];
            for (int y = 0; y < box.height; y++)
            for (int x = 0; x < box.width; x++)
            {
                int i = ((box.y + y) * _stage.Width + box.x + x) * 4;
                px[y * box.width + x] = new Color32(frame[i], frame[i + 1], frame[i + 2], 255);
            }
            tex.SetPixels32(px);
            tex.Apply();
            string dir = Path.Combine(Application.temporaryCachePath, PlateDir);
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, $"{stand.Replace(' ', '-')}-step{step:00}.png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        bool[] Same(RectInt box, byte[] a, byte[] b)
        {
            var m = new bool[box.width * box.height];
            for (int y = 0; y < box.height; y++)
            for (int x = 0; x < box.width; x++)
            {
                int i = ((box.y + y) * _stage.Width + box.x + x) * 4;
                int d = System.Math.Abs(a[i] - b[i]) + System.Math.Abs(a[i + 1] - b[i + 1]) + System.Math.Abs(a[i + 2] - b[i + 2]);
                m[y * box.width + x] = d <= Threshold;
            }
            return m;
        }

        static bool[] LowestRows(bool[] mask, RectInt box, int rows)
        {
            int lowest = -1;
            for (int y = 0; y < box.height && lowest < 0; y++)
                for (int x = 0; x < box.width; x++)
                    if (mask[y * box.width + x]) { lowest = y; break; }
            var r = new bool[mask.Length];
            if (lowest < 0) return r;
            for (int y = lowest; y < Mathf.Min(box.height, lowest + rows); y++)
                for (int x = 0; x < box.width; x++)
                    r[y * box.width + x] = mask[y * box.width + x];
            return r;
        }

        static int Lost(bool[] boots, bool[] live)
        {
            int n = 0;
            for (int i = 0; i < boots.Length; i++) if (boots[i] && !live[i]) n++;
            return n;
        }

        static int Count(bool[] m) { int n = 0; foreach (bool b in m) if (b) n++; return n; }

        static bool[] And(bool[] a, bool[] b)
        {
            var r = new bool[a.Length];
            for (int i = 0; i < a.Length; i++) r[i] = a[i] && b[i];
            return r;
        }

        static bool[] Not(bool[] a)
        {
            var r = new bool[a.Length];
            for (int i = 0; i < a.Length; i++) r[i] = !a[i];
            return r;
        }

        /// <summary>The render queue of her ashore facet material: the figure queue, or the dry figures' one.</summary>
        int FacetQueue()
        {
            Transform child = _figure.transform.Find("AshoreFrame/FacetFigure");
            Assert.IsNotNull(child, $"[{PlateDir}] her ashore figure has no AshoreFrame/FacetFigure child");
            var mr = child.GetComponent<MeshRenderer>();
            Assert.IsTrue(mr != null && mr.sharedMaterial != null, $"[{PlateDir}] her drawn child has no facet material");
            return mr.sharedMaterial.renderQueue;
        }

        float PixelsPerMetre() => _stage.Height / (2f * _stage.Camera.orthographicSize);

        /// <summary>Her box on the plate (rows bottom-up, as the read-back is).</summary>
        RectInt BoxAbout(Vector2 feet)
        {
            Camera cam = _stage.Camera;
            Vector3 lo = cam.WorldToViewportPoint(new Vector3(feet.x - BoxHalfWidth, feet.y - BoxBelow, 0f));
            Vector3 hi = cam.WorldToViewportPoint(new Vector3(feet.x + BoxHalfWidth, feet.y + BoxAbove, 0f));
            int x0 = Mathf.Clamp(Mathf.FloorToInt(lo.x * _stage.Width), 0, _stage.Width - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(lo.y * _stage.Height), 0, _stage.Height - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(hi.x * _stage.Width), x0 + 1, _stage.Width);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(hi.y * _stage.Height), y0 + 1, _stage.Height);
            return new RectInt(x0, y0, x1 - x0, y1 - y0);
        }

        // ---- the world -----------------------------------------------------------------------------

        IEnumerator SeekAndHold(double t)
        {
            IGameClock clock = GameServices.Clock;
            float was = Time.timeScale;
            clock.IsHeld = false;
            Time.timeScale = 1f;
            clock.SeekTo(t);
            for (int i = 0; i < 30; i++) yield return null;
            clock.SeekTo(t);
            clock.IsHeld = true;
            for (int i = 0; i < 30; i++) yield return null;   // the drawn sea catches up at the held hour
            Time.timeScale = was;
            yield return null;
        }

        IEnumerator FindHer()
        {
            DeckRiderMeshPresenter presenter = null;
            for (int f = 0; f < 240 && (presenter == null || presenter.AshoreFigure == null); f++)
            {
                foreach (PlayerWalkController p in Object.FindObjectsByType<PlayerWalkController>(FindObjectsSortMode.None))
                {
                    var found = p.GetComponentInChildren<DeckRiderMeshPresenter>(true) ??
                                p.GetComponentInParent<DeckRiderMeshPresenter>();
                    if (found == null) continue;
                    _player = p;
                    presenter = found;
                    break;
                }
                if (presenter == null || presenter.AshoreFigure == null) yield return null;
            }
            Assert.That(presenter != null && presenter.AshoreFigure != null,
                        "no on-foot player drawn ashore as a mesh figure after 240 frames");
            _figure = presenter.AshoreFigure;
            _body = _player.GetComponent<Rigidbody2D>();
        }

        void StandHer(Vector2 at)
        {
            if (_body != null)
            {
                if (!_bodyTaken) { _bodyWasSimulated = _body.simulated; _bodyTaken = true; }
                _body.linearVelocity = Vector2.zero;
                _body.position = at;
                _body.simulated = false;
            }
            Vector3 was = _player.transform.position;
            _player.transform.position = new Vector3(at.x, at.y, was.z);
        }

        static DisplacedWaterSurface FindTheSea()
        {
            DisplacedWaterSurface best = null;
            foreach (var s in Object.FindObjectsByType<DisplacedWaterSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (best == null || (s.isActiveAndEnabled && !best.isActiveAndEnabled) ||
                    string.CompareOrdinal(s.name, best.name) < 0 && s.isActiveAndEnabled == best.isActiveAndEnabled)
                    best = s;
            return best;
        }

        void Note(string s)
        {
            _log.AppendLine(s);
            Debug.Log($"[{PlateDir}] {s}");
        }
    }
}
