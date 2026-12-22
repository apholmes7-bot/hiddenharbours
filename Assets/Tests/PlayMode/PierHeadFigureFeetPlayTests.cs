using System.Collections;
using System.Collections.Generic;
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
    /// <b>A dry figure at the pier head keeps his boots beside a moored boat</b>
    /// (<see cref="GameConfig.FigureDryStandsAtDeckHeight"/>). St Peters at the clip's moment (day 1008,
    /// 18.435 h, tide about +2 m, a sea running), the player's own ashore figure stood at the pier head with
    /// the dory lying alongside under the head. The hulls and the figures share one depth buffer; a hull is
    /// placed in it at her heave, and a figure ashore used to be placed at the still water, so the dory's
    /// picture beat the boots of a figure standing three metres above her on the planks, more or less with
    /// every wave. With the switch ON she stands at her deck height in that depth.
    ///
    /// <list type="number">
    /// <item><b>The pier head over one wave cycle</b>: the game clock stepped 25 times over one 5.06 s wave
    /// with engine time frozen. At every step her boots are measured with the switch ON and OFF against the
    /// same shot with every mesh hull switched off. ON: the hulls take 0 boot pixels at every step; ON never
    /// loses more than OFF.</item>
    /// <item><b>Stepping across</b>: the real boarding move onto the dory, ticked in fixed steps; at every
    /// tick her drawn pixels are counted ON and OFF. ON's largest tick-to-tick change is no larger than
    /// OFF's: the switch adds no pop.</item>
    /// <item><b>Aboard, moored and under way</b>: once she is the dory's rider (drawn by the hull, under its
    /// gunwales) the picture about the boat is byte-equal ON and OFF at every step of the cycle, and again
    /// with the boat moving.</item>
    /// </list>
    ///
    /// <para>Skips with no graphics device (CI runs the Null device). No scene or asset is written; the
    /// config is a runtime copy. Strips and a csv go to <c>PIERHEAD_OUT</c> when set, else the temporary
    /// cache.</para>
    /// </summary>
    public sealed class PierHeadFigureFeetPlayTests
    {
        const string PlateDir = "pier-head-figure-feet-plates";
        const string StPetersScene = "StPeters";
        const int ClipDay = 1008;
        const double ClipHour = 18.435;
        /// <summary>The cycle is sampled this many times over one wave period (and once more to close it).</summary>
        const int Steps = 24;
        /// <summary>The wave period at this place and hour, measured off the clip.</summary>
        const double PeriodSeconds = 5.06;
        /// <summary>Her boots: the lowest rows of her hulls-off mask, in metres of her drawn height.</summary>
        const float BootMetres = 0.18f;
        /// <summary>A pixel is hers when the RGB sum moves by more than this between shown and hidden.</summary>
        const int Threshold = 12;
        /// <summary>Her box about her feet, metres.</summary>
        const float BoxHalfWidth = 0.8f, BoxBelow = 0.5f, BoxAbove = 2.3f;
        /// <summary>The picture compared aboard: this far about her, metres.</summary>
        const float AboardHalfWidth = 3f, AboardBelow = 2f, AboardAbove = 3f;
        /// <summary>The boarding move is ticked at this step (s).</summary>
        const float MoveTick = 1f / 30f;
        /// <summary>Under way: the speed (m/s) and the engine frames she is given to get going.</summary>
        const float UnderWaySpeed = 1.5f;
        const int UnderWayFrames = 40;

        WharfNightStage _stage;
        GameConfig _loaded, _on, _off;
        IsoCharacterFigureRenderer _figure;
        PlayerWalkController _player;
        Rigidbody2D _body;
        bool _bodyWasSimulated, _bodyTaken;
        string _out;
        readonly StringBuilder _log = new StringBuilder();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (GameServices.Clock != null) GameServices.Clock.IsHeld = false;
            if (_body != null && _bodyTaken) _body.simulated = _bodyWasSimulated;
            if (_loaded != null) GameServices.Config = _loaded;
            if (_on != null) Object.Destroy(_on);
            if (_off != null) Object.Destroy(_off);
            _figure = null; _player = null; _body = null; _bodyTaken = false;
            _loaded = _on = _off = null;
            if (_stage != null) { yield return _stage.TearDown(); _stage = null; }
            GameServices.Reset();
            ShellFlow.Reset();
            InteractionGate.Reset();
        }

        [UnityTest, Timeout(1500000)]
        public IEnumerator DryFigure_AtThePierHead_KeepsHerBoots_AndARiderAboardIsUnchanged()
        {
            WharfNightStage.RequireAGraphicsDevice();
            _out = System.Environment.GetEnvironmentVariable("PIERHEAD_OUT");
            if (string.IsNullOrEmpty(_out)) _out = Path.Combine(Application.temporaryCachePath, PlateDir);
            Directory.CreateDirectory(_out);
            _stage = new WharfNightStage(StPetersScene, PlateDir);
            yield return _stage.Load();
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();

            Assert.That(GameServices.Clock != null && GameServices.Config != null, "the region registered no clock");
            _loaded = GameServices.Config;
            _on = Object.Instantiate(_loaded);
            _on.name = "(plate: FigureDryStandsAtDeckHeight ON)";
            _on.FigureDryStandsAtDeckHeight = true;
            _on.MeshCharacterAshore = true;
            _on.FigurePixelTarget = true;
            _off = Object.Instantiate(_on);
            _off.name = "(plate: FigureDryStandsAtDeckHeight OFF)";
            _off.FigureDryStandsAtDeckHeight = false;
            GameServices.Config = _on;

            double spd = _loaded.SecondsPerDay;
            double t0 = ClipDay * spd + spd * ClipHour / 24.0;
            yield return SeekAndHold(t0);
            float tide = GameServices.Environment != null ? GameServices.Environment.TideHeightAt(t0) : float.NaN;
            Note($"day {ClipDay} hour {ClipHour}: tide {tide:0.00} m");
            Assert.That(tide, Is.GreaterThan(1.5f), "the plate is of a high tide (the clip's +2 m)");
            yield return FindHer();

            // The boat lies at the end of the extension. The original deck ends
            // more than twenty metres short of today's boarding point.
            Rect deck = StPetersWharf.WholeFootprint();
            var at = new Vector2(deck.xMax - 0.25f, deck.center.y);
            StandHer(at);
            yield return _stage.FrameOn(at + new Vector2(0f, 1f));
            StandHer(at);
            yield return SeekAndHold(t0);
            Assert.IsTrue(_figure != null && _figure.IsAshore, $"[{PlateDir}] her ashore figure is not drawn at the pier head");
            Assert.IsFalse(_figure.WaterlineOn, $"[{PlateDir}] she is not dry at the pier head");
            float depth = StandableSurfaces.OnFootDepthNow(at);
            float stand = CharacterFigureWaterline.DeckStandingHeight(FigureWater.Dry, depth, true,
                _on.FigureDeckClearanceMetres, _on.FigureDeckStandingMaxMetres);
            Note($"pier head at ({at.x:0.00}, {at.y:0.00}): on-foot depth {depth:0.00} m; she stands {stand:0.00} m up in the hulls' depth");
            Assert.That(stand, Is.GreaterThan(0f), "a figure on the pier head stands above the still water");

            var hulls = new List<IsoFacetHullRenderer>();
            foreach (IsoFacetHullRenderer hr in Object.FindObjectsByType<IsoFacetHullRenderer>(FindObjectsSortMode.None))
                if (hr.gameObject.activeInHierarchy && Vector2.Distance(hr.transform.position, at) < 15f) hulls.Add(hr);
            Assert.Greater(hulls.Count, 0, $"[{PlateDir}] no mesh hull lies near the pier head: nothing to measure against");
            foreach (IsoFacetHullRenderer h in hulls)
                Note($"hull near her: {h.transform.root.name}/{h.name} at ({h.transform.position.x:0.00}, {h.transform.position.y:0.00}), " +
                     $"{Vector2.Distance(h.transform.position, at):0.00} m");

            // ---- 1. the pier head over one wave cycle -------------------------------------------------
            RectInt box = BoxAbout(at);
            SetHulls(hulls, false);
            Use(_on);
            bool[] refMask = Mask(box);
            SetHulls(hulls, true);
            int bootRows = Mathf.Max(1, Mathf.RoundToInt(BootMetres * PixelsPerMetre()));
            bool[] boots = LowestRows(refMask, box, bootRows);
            int bootsRef = Count(boots);
            Assert.Greater(bootsRef, 0, $"[{PlateDir}] no boot pixels in her hulls-off mask");

            var csv = new StringBuilder("part,step,t_s,boots_ref,boots_shown_no_hulls,lost_on,lost_off,hulls_took_on,hulls_took_off,dory_heave_px\n");
            int tookOn = 0, tookOff = 0, maxOff = 0;
            for (int s = 0; s <= Steps; s++)
            {
                double t = t0 + s * PeriodSeconds / Steps;
                GameServices.Clock.SeekTo(t);
                yield return null; yield return null;
                SetHulls(hulls, false);
                Use(_on);
                bool[] noHulls = Mask(box);
                SetHulls(hulls, true);
                yield return null;        // the hulls pose again at the held time
                Use(_on);
                bool[] on = Mask(box);
                SaveStrip("after", s, box);
                if (s == 0) SaveRect("pier-head-wide.png", new RectInt(0, 0, _stage.Width, _stage.Height), _stage.Capture());
                Use(_off);
                bool[] off = Mask(box);
                SaveStrip("before", s, box);
                Use(_on);
                bool[] shown = And(boots, noHulls);
                int lostOn = Lost(boots, on), lostOff = Lost(boots, off);
                int hOn = Lost(shown, on), hOff = Lost(shown, off);
                tookOn += hOn; tookOff += hOff; maxOff = Mathf.Max(maxOff, hOff);
                csv.Append($"pier-head,{s},{t - t0:0.000},{bootsRef},{Count(shown)},{lostOn},{lostOff},{hOn},{hOff},{hulls[0].HeavePixels:0.0}\n");
                Assert.LessOrEqual(lostOn, lostOff, $"[{PlateDir}] step {s}: the switch must never cost a boot pixel (ON {lostOn}, OFF {lostOff})");
            }
            Note($"pier head over {Steps + 1} steps: boot pixels the hulls took ON {tookOn}, OFF {tookOff} (worst step OFF {maxOff})");
            Flush(csv);

            // ---- 2. stepping across: the real boarding move, ticked -----------------------------------
            ControlSwitcher switcher = Object.FindFirstObjectByType<ControlSwitcher>();
            Assert.IsNotNull(switcher, $"[{PlateDir}] St Peters has no ControlSwitcher");
            double tBoard = t0;
            GameServices.Clock.SeekTo(tBoard);
            yield return null; yield return null;
            Use(_on);
            Assert.IsTrue(switcher.BeginInteract(), $"[{PlateDir}] boarding the boat beside the pier head did not start (mode {switcher.Mode})");
            var board = new MoveRecord("boarding");
            yield return Move(switcher, board, csv, hulls[0]);
            Flush(csv);
            Assert.LessOrEqual(board.JumpOn, board.JumpOff, $"[{PlateDir}] the switch adds a pop while boarding (ON {board.JumpOn}, OFF {board.JumpOff})");
            yield return null; yield return null;
            Assert.IsFalse(_figure.Visible, $"[{PlateDir}] after boarding the ashore figure is still shown (mode {switcher.Mode})");
            // ---- 3. aboard, moored: byte-equal over the cycle -----------------------------------------
            int aboardDiff = 0, aboardCompared = 0, noise = 0;
            for (int s = 0; s <= Steps; s++)
            {
                double t = t0 + s * PeriodSeconds / Steps;
                GameServices.Clock.SeekTo(t);
                yield return null; yield return null;
                RectInt aboard = BoxAbout(_player.transform.position, AboardHalfWidth, AboardBelow, AboardAbove);
                var shot = new Shots();
                yield return ShootOnOff(aboard, shot);
                byte[] a = shot.On;
                int d = shot.Differ;
                noise += shot.Noise;
                aboardDiff += d; aboardCompared += aboard.width * aboard.height;
                csv.Append($"aboard-moored,{s},{t - t0:0.000},,,,,{d},,{hulls[0].HeavePixels:0.0}\n");
                if (s == 0 || s == 3) SaveRect($"aboard-moored-step{s:00}.png", aboard, a);
                if (s == 0) SaveRect("aboard-moored-wide.png", new RectInt(0, 0, _stage.Width, _stage.Height), a);
            }
            Note($"aboard: player at ({_player.transform.position.x:0.00}, {_player.transform.position.y:0.00}); hull {hulls[0].transform.root.name} visual at ({hulls[0].transform.position.x:0.00}, {hulls[0].transform.position.y:0.00}), root at ({hulls[0].transform.root.position.x:0.00}, {hulls[0].transform.root.position.y:0.00}), active {hulls[0].isActiveAndEnabled}; ashore figure visible {_figure.Visible}");
            Note($"aboard, moored: {aboardDiff} differing pixels ON against OFF over {aboardCompared} compared (ON against ON a frame later: {noise})");
            Flush(csv);
            Assert.AreEqual(0, aboardDiff, $"[{PlateDir}] the picture about her aboard the moored boat changed with the switch (frame noise {noise})");

            // ---- 2b. stepping off onto the pier, then back aboard ------------------------------------
            GameServices.Clock.SeekTo(t0);
            yield return null; yield return null;
            // On the dory she lands by the helm, where the key takes the helm; the step ashore itself is
            // started directly (the same move the key starts from the rail, without the key's routing).
            Assert.IsTrue(StartStepAshore(switcher), $"[{PlateDir}] stepping off the moored boat did not start (mode {switcher.Mode})");
            var stepOff = new MoveRecord("stepping-off");
            yield return Move(switcher, stepOff, csv, hulls[0]);
            Flush(csv);
            Assert.LessOrEqual(stepOff.JumpOn, stepOff.JumpOff, $"[{PlateDir}] the switch adds a pop while stepping off (ON {stepOff.JumpOn}, OFF {stepOff.JumpOff})");
            yield return null; yield return null;
            Assert.IsTrue(switcher.BeginInteract(), $"[{PlateDir}] boarding again did not start (mode {switcher.Mode})");
            while (switcher.IsBoardingMove) { switcher.TickBoardingMove(MoveTick); yield return null; }
            yield return null; yield return null;
            Assert.IsFalse(_figure.Visible, $"[{PlateDir}] aboard again, the ashore figure is still shown (mode {switcher.Mode})");

            // ---- 4. aboard, under way -----------------------------------------------------------------
            Rigidbody2D boatBody = null;
            float nearest = float.MaxValue;
            foreach (HiddenHarbours.Boats.BoatController bc in Object.FindObjectsByType<HiddenHarbours.Boats.BoatController>(FindObjectsSortMode.None))
            {
                float d = Vector2.Distance(bc.transform.position, _player.transform.position);
                Rigidbody2D rb = bc.GetComponent<Rigidbody2D>();
                if (rb != null && d < nearest) { nearest = d; boatBody = rb; }
            }
            Assert.IsNotNull(boatBody, $"[{PlateDir}] her boat has no Rigidbody2D to get her under way");
            GameServices.Clock.IsHeld = false;
            Time.timeScale = 1f;
            for (int f = 0; f < UnderWayFrames; f++)
            {
                boatBody.linearVelocity = new Vector2(UnderWaySpeed, 0f);
                yield return null;
            }
            float speed = boatBody.linearVelocity.magnitude;
            Vector2 boatAt = boatBody.position;
            Time.timeScale = 0f;   // her speed is taken; the frames between the ON and OFF shots move nothing
            yield return _stage.ReFrameOn(boatAt + new Vector2(0f, 1f));
            GameServices.Clock.IsHeld = true;
            int wayDiff = 0;
            noise = 0;
            for (int s = 0; s <= Steps; s += 4)
            {
                double t = GameServices.Clock.TotalSeconds + PeriodSeconds / 6.0;
                GameServices.Clock.SeekTo(t);
                yield return null; yield return null;
                RectInt aboard = BoxAbout(_player.transform.position, AboardHalfWidth, AboardBelow, AboardAbove);
                var shot = new Shots();
                yield return ShootOnOff(aboard, shot);
                byte[] a = shot.On;
                int d = shot.Differ;
                noise += shot.Noise;
                wayDiff += d;
                csv.Append($"aboard-under-way,{s},,,,,,{d},,{hulls[0].HeavePixels:0.0}\n");
                if (s == 0) SaveRect("aboard-under-way.png", aboard, a);
            }
            Note($"aboard, under way at {speed:0.00} m/s by ({boatAt.x:0.00}, {boatAt.y:0.00}): {wayDiff} differing pixels ON against OFF (ON against ON a frame later: {noise})");

            Flush(csv);
            Assert.Greater(speed, 0.1f, $"[{PlateDir}] the boat was not under way");
            Assert.IsFalse(_figure.Visible, $"[{PlateDir}] the ashore figure came back while under way");
            Assert.AreEqual(0, wayDiff, $"[{PlateDir}] the picture about her aboard the moving boat changed with the switch");
            if (tookOff == 0)
                Debug.LogWarning($"[{PlateDir}] the control lost no boot pixels to the hulls either: the boat did not reach her boots, " +
                                 "so this plate shows only that the switch costs nothing here.");
            Assert.AreEqual(0, tookOn, $"[{PlateDir}] the hulls took boot pixels from a dry figure at the pier head with the switch ON");
        }

        // ---- the shots -----------------------------------------------------------------------------

        /// <summary>Hand in a config and place her for it, as her LateUpdate would.</summary>
        void Use(GameConfig config)
        {
            GameServices.Config = config;
            if (_figure != null && _figure.IsAshore && _figure.Visible) _figure.WriteAshoreProperties();
        }

        sealed class MoveRecord
        {
            public readonly string Part;
            public readonly List<int> On = new List<int>(), Off = new List<int>();
            public int TicksDiffering;
            public MoveRecord(string part) { Part = part; }
            public int JumpOn => MaxJump(On);
            public int JumpOff => MaxJump(Off);
        }

        /// <summary>Tick a boarding move started by the caller; at every tick she is shown ashore, count her
        /// drawn pixels ON and OFF (a tick the presenter hides her counts 0 for both).</summary>
        IEnumerator Move(ControlSwitcher switcher, MoveRecord rec, StringBuilder csv, IsoFacetHullRenderer hull)
        {
            RectInt box = BoxAbout(_player.transform.position, AboardHalfWidth, AboardBelow, AboardAbove);
            int ticks = 0;
            while (switcher.IsBoardingMove && ticks < 2400)
            {
                switcher.TickBoardingMove(MoveTick);
                yield return null;
                ticks++;
                int pOn = 0, pOff = 0;
                if (_figure.Visible && _figure.IsAshore)
                {
                    Use(_on);
                    pOn = Count(Mask(box));
                    Use(_off);
                    pOff = Count(Mask(box));
                    Use(_on);
                }
                rec.On.Add(pOn); rec.Off.Add(pOff);
                if (pOn != pOff) rec.TicksDiffering++;
                csv.Append($"{rec.Part},{ticks},{ticks * MoveTick:0.000},,,{pOn},{pOff},,,{hull.HeavePixels:0.0}\n");
            }
            Assert.IsFalse(switcher.IsBoardingMove, $"[{PlateDir}] the {rec.Part} move never finished");
            Note($"{rec.Part}: {ticks} ticks; largest tick-to-tick change in her drawn pixels ON {rec.JumpOn}, OFF {rec.JumpOff}; " +
                 $"ticks differing ON against OFF {rec.TicksDiffering}");
        }

        static void SetHulls(List<IsoFacetHullRenderer> hulls, bool on)
        {
            foreach (IsoFacetHullRenderer h in hulls) h.gameObject.SetActive(on);
        }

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

        int Differ(RectInt box, byte[] a, byte[] b)
        {
            int n = 0;
            for (int y = 0; y < box.height; y++)
            for (int x = 0; x < box.width; x++)
            {
                int i = ((box.y + y) * _stage.Width + box.x + x) * 4;
                if (a[i] != b[i] || a[i + 1] != b[i + 1] || a[i + 2] != b[i + 2]) n++;
            }
            return n;
        }

        void SaveStrip(string arm, int step, RectInt box) => SaveRect($"pier-head-{arm}-step{step:00}.png", box, _stage.Capture());

        void SaveRect(string name, RectInt box, byte[] frame)
        {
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
            File.WriteAllBytes(Path.Combine(_out, name), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        static int MaxJump(List<int> counts)
        {
            int m = 0;
            for (int i = 1; i < counts.Count; i++) m = Mathf.Max(m, Mathf.Abs(counts[i] - counts[i - 1]));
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

        float PixelsPerMetre() => _stage.Height / (2f * _stage.Camera.orthographicSize);

        RectInt BoxAbout(Vector2 feet) => BoxAbout(feet, BoxHalfWidth, BoxBelow, BoxAbove);

        /// <summary>A box about a point on the plate (rows bottom-up, as the read-back is).</summary>
        RectInt BoxAbout(Vector2 feet, float halfWidth, float below, float above)
        {
            Camera cam = _stage.Camera;
            Vector3 lo = cam.WorldToViewportPoint(new Vector3(feet.x - halfWidth, feet.y - below, 0f));
            Vector3 hi = cam.WorldToViewportPoint(new Vector3(feet.x + halfWidth, feet.y + above, 0f));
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
            for (int i = 0; i < 30; i++) yield return null;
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

        static bool StartStepAshore(ControlSwitcher switcher)
        {
            System.Reflection.MethodInfo begin = typeof(ControlSwitcher).GetMethod("BeginBoardingMove",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(begin, "ControlSwitcher.BeginBoardingMove is gone: update the plate");
            System.Type kindType = begin.GetParameters()[0].ParameterType;
            object kind = System.Enum.Parse(kindType, "Disembarking");
            return (bool)begin.Invoke(switcher, new[] { kind }) && switcher.IsBoardingMove;
        }

        sealed class Shots { public byte[] On; public int Differ, Noise; }

        /// <summary>ON, a frame (her LateUpdate runs with it), shot; OFF, a frame, shot; ON again, a frame,
        /// shot. Differ is ON against OFF; Noise is ON against ON again (anything a frame alone moves).</summary>
        IEnumerator ShootOnOff(RectInt box, Shots shot)
        {
            Use(_on); yield return null;
            byte[] a = _stage.Capture();
            Use(_off); yield return null;
            byte[] b = _stage.Capture();
            Use(_on); yield return null;
            byte[] c = _stage.Capture();
            shot.On = a;
            shot.Differ = Differ(box, a, b);
            shot.Noise = Differ(box, a, c);
        }

        void Flush(StringBuilder csv)
        {
            File.WriteAllText(Path.Combine(_out, "pier-head.csv"), csv.ToString(), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(_out, "log.txt"), _log.ToString(), new UTF8Encoding(false));
        }

        void Note(string s)
        {
            _log.AppendLine(s);
            Debug.Log($"[{PlateDir}] {s}");
        }
    }
}
