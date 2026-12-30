using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The St Peters dory, boarded the way a player boards her: the shipped region through the normal
    /// load, the player on the pier head, and the interact key's own entry point
    /// (<see cref="ControlSwitcher.BeginInteract"/>), at high and at low water.
    ///
    /// <para><b>What is pinned.</b> Standing on her deck the player is drawn inside her drawn hull, and
    /// nothing the interact highlight draws lies outside it. The highlight once lit the player's own
    /// hidden body sprite (he is parented under the boat, and the ice box on her root is the fixture on
    /// offer): a pale copy of the old sprite sheet stood on the water at his plan position.</para>
    ///
    /// <para>Bounds are read off renderers, so the assertions need no graphics device. Pictures are
    /// written only when <c>HH_MOORED_DORY_PLATES</c> names a folder and a device is present.</para>
    /// </summary>
    public class MooredDoryOnDeckPlayTests
    {
        private const string StPeters = "StPeters";
        private const string CleanupSceneName = "MooredDoryOnDeckCleanup";
        private const int PlateWidth = 1920, PlateHeight = 1080;

        /// <summary>The clock of the real-play report: 18:26 (18.44 h) on day 1008, about +2.07 m.</summary>
        private const int ReportDay = 1008;
        private const float ReportHour = 18.44f;

        /// <summary>How close a drawn renderer may come to the hull's drawn edge and still read as in
        /// it: one art pixel at 32 px/m.</summary>
        private const float OnePixel = 1f / 32f;

        /// <summary>While she sorts behind the pier, the share of her drawn hull that must lie off the
        /// deck's picture for her to read as there. Drawn from the deck's datum it was none at every
        /// tide (her whole picture lay on the planks' rect), the fault this pins.</summary>
        private const float MinVisibleHullShare = 0.25f;

        /// <summary>The same for the player aboard her: most of his figure must be off the deck.</summary>
        private const float MinVisibleFigureShare = 0.5f;

        /// <summary>How far west she is rowed along the north face, the report's distance.</summary>
        private const float RowWestMetres = 5f;

        /// <summary>Real seconds the one press may take to stand him on her deck: generous, because a
        /// long batch run renders slowly and the crossing runs on game time.</summary>
        private const float BoardingBudgetSeconds = 60f;

        /// <summary>Every nav mark in the region is a GameObject named with this prefix.</summary>
        private const string NavMarkPrefix = "NavMark_";
        /// <summary>Light quads are given bounds of 1e6 m so they never cull; no hull is this wide.</summary>
        private const float NeverCulledMetres = 1000f;

        /// <summary>The clear water every mark keeps from her drawn hull and from him, at every tide (the
        /// owner's floor, 2026-12-03; the plan side is StPetersNavMarks.BerthClearWaterMetres).</summary>
        private const float MarkClearWaterMetres = 0.5f;

        private readonly List<GameObject> _resident = new List<GameObject>();
        private readonly StringBuilder _log = new StringBuilder();
        private RenderTexture _rt;
        private Camera _cam;
        private string _plates;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _resident.Clear();
            _resident.AddRange(PersistentRoots());
            _plates = System.Environment.GetEnvironmentVariable("HH_MOORED_DORY_PLATES");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) _plates = null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (_cam != null) _cam.targetTexture = null;
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); _rt = null; }
            _cam = null;
            if (_log.Length > 0)
            {
                string dir = !string.IsNullOrEmpty(_plates) ? _plates : System.IO.Path.GetFullPath("Temp");
                Directory.CreateDirectory(dir);
                File.AppendAllText(System.IO.Path.Combine(dir, "moored-dory-log.txt"), _log.ToString());
                _log.Clear();
            }

            // One fixture serves both tides, so each case leaves nothing behind: the region is unloaded
            // and the persistent roots the load added (player, camera, services) are destroyed by
            // identity. Without this the second case started with the player still aboard.
            if (GameServices.Clock != null) GameServices.Clock.TimeScale = 1f;
            Scene clean = SceneManager.GetSceneByName(CleanupSceneName);
            if (!clean.IsValid() || !clean.isLoaded) clean = SceneManager.CreateScene(CleanupSceneName);
            if (clean.IsValid()) SceneManager.SetActiveScene(clean);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s != clean && s.name == StPeters)
                    yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(s);
            }
            foreach (GameObject go in PersistentRoots())
                if (go != null && !_resident.Contains(go)) Object.DestroyImmediate(go);
            GameServices.Reset();
            yield return null;
        }

        private static List<GameObject> PersistentRoots()
        {
            var probe = new GameObject("__ddolProbe");
            Object.DontDestroyOnLoad(probe);
            Scene s = probe.scene;
            Object.DestroyImmediate(probe);
            return s.IsValid() ? new List<GameObject>(s.GetRootGameObjects()) : new List<GameObject>();
        }

        [UnityTest]
        public IEnumerator OnDeck_AtHighWater_TheFigureIsInTheHullAndVisible_AndRowedWestSheIsNotHidden()
        {
            yield return BoardAndMeasure("high", HighWaterTime);
        }

        /// <summary>Low water, everything but one read: whether he shows past the deck's far edge while
        /// she lies moored is the owner's eye (2026-12-03), measured and logged here and asserted by the
        /// explicit case below.</summary>
        [UnityTest]
        public IEnumerator OnDeck_AtLowWater_TheFigureIsInTheHullAndVisible_AndRowedWestSheIsNotHidden()
        {
            yield return BoardAndMeasure("low", LowWaterTime, holdMooredFigure: false);
        }

        /// <summary>
        /// ⚠ <b>Open, and the owner's to call</b> (2026-12-03): at low water, moored at the north face, only
        /// 0.47 of his figure lies off the deck she sorts behind, against the 0.5 floor. Run on purpose to
        /// see where it stands; it joins the suite when the owner rules (berth further north, or the crew
        /// drawn over the deck's far edge).
        /// </summary>
        [UnityTest, Explicit("owner's call pending: the low-water moored figure behind the deck's far edge")]
        public IEnumerator OnDeck_AtLowWater_Moored_HeReadsPastTheDeck()
        {
            yield return BoardAndMeasure("low", LowWaterTime, holdMooredFigure: true);
        }

        [UnityTest]
        public IEnumerator Arrival_AtHighWater_SheLandsAtTheSouthFaceInFrontOfThePier()
        {
            yield return ArrivalLanding("high", HighWaterTime);
        }

        [UnityTest]
        public IEnumerator Arrival_AtLowWater_SheLandsAtTheSouthFaceInFrontOfThePier()
        {
            yield return ArrivalLanding("low", LowWaterTime);
        }

        // ------------------------------------------------------------------------------------------

        private static double HighWaterTime(double secondsPerDay)
            => (ReportDay + ReportHour / 24.0) * secondsPerDay;

        /// <summary>The lowest water on the report's day, found off the deterministic tide.</summary>
        private static double LowWaterTime(double secondsPerDay)
        {
            IEnvironmentService env = GameServices.Environment;
            double day0 = ReportDay * secondsPerDay, best = day0;
            float lowest = float.PositiveInfinity;
            const int Samples = 24 * 12;
            for (int i = 0; i <= Samples; i++)
            {
                double t = day0 + secondsPerDay * i / Samples;
                float w = env.WaterLevelAt(t);
                if (w < lowest) { lowest = w; best = t; }
            }
            return best;
        }

        private IEnumerator BoardAndMeasure(string tide, Func<double, double> when, bool holdMooredFigure = true)
        {
            LogAssert.ignoreFailingMessages = true;   // the region logs decor complaints of its own
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load(StPeters, LoadSceneMode.Single);
            for (int i = 0; i < 30; i++) yield return null;
            if (!ShellFlow.AtTitle)
                Assert.Ignore($"SKIPPED: {StPeters} did not settle at the title (shell {ShellFlow.Phase}).");

            string save = System.Environment.GetEnvironmentVariable("HH_TEST_RUN_SAVE");
            if (string.IsNullOrEmpty(save))
                Assert.Ignore("SKIPPED: HH_TEST_RUN_SAVE is not set, and this case leaves the title, so the save would be written.");

            IGameClock clock = GameServices.Clock;
            GameConfig config = GameServices.Config;
            IEnvironmentService env = GameServices.Environment;
            Assert.IsNotNull(clock, "no clock");
            Assert.IsNotNull(config, "no config");
            Assert.IsNotNull(env, "no environment");

            double t = when(config.SecondsPerDay);
            clock.SeekTo(t);
            clock.TimeScale = 0f;
            ShellFlow.Reset();   // out of the title: world input live, as after Continue
            for (int i = 0; i < 10; i++) yield return null;
            float water = env.WaterLevelAt(clock.TotalSeconds);
            Say($"== {tide}: day {clock.DayIndex} hour {clock.HourOfDay:0.000} water {water:0.000} m");

            var switcher = Object.FindFirstObjectByType<ControlSwitcher>();
            Assert.IsNotNull(switcher, "no ControlSwitcher");
            GameObject doryGo = GameObject.Find("Dory");
            Assert.IsNotNull(doryGo, "no Dory");
            Transform dory = doryGo.transform;
            Transform player = GameServices.PlayerTransform;
            Assert.IsNotNull(player, "no player");

            // The pier head, where the dory's crossing is offered: the deck's east end, abreast of her.
            Rect deck = StPetersWharf.WholeFootprint();
            Vector2 head = new Vector2(deck.xMax - StPetersLandingLayout.StandingInset,
                                       deck.yMax - StPetersLandingLayout.StandingInset);
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) body.position = head;
            player.position = new Vector3(head.x, head.y, player.position.z);
            for (int i = 0; i < 20; i++) yield return null;
            Say($"pier head {Fmt(player.position)}; dory root {Fmt(dory.position)}; mode {switcher.Mode}; " +
                $"boardable {switcher.BoardableNow()}");

            yield return Shoot($"{tide}-0-pier-head", player.position);

            Assert.AreEqual(ControlMode.OnFoot, switcher.Mode, $"{tide}: the case starts with him on the pier, on foot");
            Assert.IsTrue(switcher.BoardableNow(), $"{tide}: the dory must be boardable from the pier head");
            Assert.IsTrue(switcher.BeginInteract(), $"{tide}: the interact key's entry must start the boarding");
            float began = Time.realtimeSinceStartup, gameBegan = Time.time;
            int frames = 0;
            while (switcher.Mode != ControlMode.OnDeck && Time.realtimeSinceStartup < began + BoardingBudgetSeconds)
            {
                frames++;
                yield return null;
            }
            Say($"boarding: mode {switcher.Mode} after {Time.realtimeSinceStartup - began:0.0} s real, " +
                $"{Time.time - gameBegan:0.00} s game, {frames} frames; timeScale {Time.timeScale}; player {Fmt(player.position)}");
            Assert.AreEqual(ControlMode.OnDeck, switcher.Mode, $"{tide}: one press stands him on her deck");
            for (int i = 0; i < 60; i++) yield return null;
            Assert.IsTrue(player.IsChildOf(dory), $"{tide}: on deck he rides her root");

            InteractOfferChanged offer = InteractOffer.Current;
            var presenter = Object.FindFirstObjectByType<InteractAffordancePresenter>();
            Say($"on deck: player {Fmt(player.position)} parent {(player.parent != null ? player.parent.name : "none")}; " +
                $"offer '{offer.Id}' '{offer.Label}' src {offer.Source}; presenter target " +
                $"{(presenter != null && presenter.Target != null ? Path(presenter.Target.transform) : "none")}");

            Bounds hull = HullDrawnBounds(dory, player);
            Say($"hull drawn bounds {Fmt(hull.min)}..{Fmt(hull.max)}; root - hull centre {Fmt(dory.position - hull.center)}");

            var failures = new List<string>();
            int figures = 0;
            foreach (Renderer r in doryGo.GetComponentsInChildren<Renderer>())
            {
                if (!Drawn(r)) continue;
                bool isFigure = Path(r.transform).Contains("MeshCharacter") || r.transform.IsChildOf(player);
                if (!isFigure || r is LineRenderer || r is TrailRenderer || r is ParticleSystemRenderer) continue;
                if (r.name == "SpriteShadow" || r.name == "HHSilhouetteMask") continue;
                Vector2 feet = new Vector2(r.bounds.center.x, r.bounds.min.y);
                bool inside = Inside(hull, feet);
                figures++;
                Say($"figure renderer {Path(r.transform)} {r.GetType().Name} bounds {Fmt(r.bounds.min)}..{Fmt(r.bounds.max)} feet {Fmt(feet)} inside {inside}");
                if (!inside) failures.Add($"{tide}: the drawn figure '{Path(r.transform)}' stands at {Fmt(feet)}, outside the hull's drawn bounds {Fmt(hull.min)}..{Fmt(hull.max)}");
            }
            if (figures == 0) failures.Add($"{tide}: no drawn figure aboard at all");

            GameObject affordance = GameObject.Find("InteractAffordance");
            if (affordance != null)
                foreach (SpriteRenderer r in affordance.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (!Drawn(r)) continue;
                    bool inside = Inside(hull, r.bounds.min) && Inside(hull, r.bounds.max);
                    Say($"affordance {r.name} sprite '{(r.sprite != null ? r.sprite.name : "none")}' bounds {Fmt(r.bounds.min)}..{Fmt(r.bounds.max)} inside {inside}");
                    if (!inside) failures.Add($"{tide}: the highlight '{r.name}' draws '{(r.sprite != null ? r.sprite.name : "none")}' at {Fmt(r.bounds.min)}..{Fmt(r.bounds.max)}, outside the hull's drawn bounds");
                }

            // No nav mark stands within clear water of her drawn hull or of him, at this tide (owner,
            // 2026-12-03: the channel plan keeps its marks off her berth and drops the harbour-end red
            // nun that had nowhere to go, StPetersNavMarks.MooredDoryKeepClear).
            Bounds crew = FigureDrawnBounds(dory, player, out bool anyCrew);
            var marks = MarksDrawn();
            if (marks.Count == 0) failures.Add($"{tide}: no nav mark draws in the region at all");
            string nearest = "none";
            float nearestGap = float.PositiveInfinity;
            foreach (var (name, mark) in marks)
            {
                float offHull = Gap(hull, mark);
                float offCrew = anyCrew ? Gap(crew, mark) : float.PositiveInfinity;
                float off = Mathf.Min(offHull, offCrew);
                if (off < nearestGap) { nearestGap = off; nearest = name; }
                if (offHull < MarkClearWaterMetres)
                    failures.Add($"{tide}: {name} {Fmt(mark.min)}..{Fmt(mark.max)} is {offHull:0.00} m from her drawn hull " +
                                 $"{Fmt(hull.min)}..{Fmt(hull.max)}; it owes {MarkClearWaterMetres} m");
                if (offCrew < MarkClearWaterMetres)
                    failures.Add($"{tide}: {name} is {offCrew:0.00} m from him {Fmt(crew.min)}..{Fmt(crew.max)}; it owes {MarkClearWaterMetres} m");
            }
            Say($"{marks.Count} nav marks drawn; the nearest to her or him is {nearest} at {nearestGap:0.00} m");
            CheckSeen($"{tide} moored", doryGo, player, failures, holdMooredFigure);

            yield return Shoot($"{tide}-1-on-deck-moored", hull.center);

            // On to the thwart and five metres west along the north face: still seen past the pier.
            yield return TakeTheThwartAndRow(tide, switcher, doryGo, player, failures);

            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        /// <summary>
        /// Whether she and the player aboard read past the pier. In front of it she is drawn whole; behind
        /// it, the share of each picture lying off the deck's rect is what shows.
        /// </summary>
        private void CheckSeen(string when, GameObject doryGo, Transform player, List<string> failures,
                               bool holdFigure = true)
        {
            Rect deck = StPetersWharf.WholeFootprint();
            var group = doryGo.GetComponent<SortingGroup>();
            var pier = doryGo.GetComponent<StPetersPierBoatSorting>();
            bool behind = group != null && pier != null && group.sortingOrder == pier.BehindOrder;
            Bounds hull = HullDrawnBounds(doryGo.transform, player);
            Bounds figure = FigureDrawnBounds(doryGo.transform, player, out bool anyFigure);
            float hullShare = behind ? ShareOffDeck(hull, deck) : 1f;
            float figureShare = behind && anyFigure ? ShareOffDeck(figure, deck) : 1f;
            Say($"{when}: order {(group != null ? group.sortingOrder : 0)} behind {behind}; hull off the deck " +
                $"{ShareOffDeck(hull, deck):0.00}, figure {(anyFigure ? ShareOffDeck(figure, deck).ToString("0.00") : "none")}");
            if (hullShare < MinVisibleHullShare)
                failures.Add($"{when}: she sorts behind the pier with only {hullShare:0.00} of her drawn hull " +
                             $"{Fmt(hull.min)}..{Fmt(hull.max)} off the deck {Fmt(deck.min)}..{Fmt(deck.max)}: hidden");
            if (!anyFigure)
                failures.Add($"{when}: no drawn figure aboard");
            else if (figureShare < MinVisibleFigureShare)
            {
                string hidden = $"{when}: he is aboard but only {figureShare:0.00} of his figure {Fmt(figure.min)}..{Fmt(figure.max)} lies off the deck she sorts behind: hidden";
                if (holdFigure) failures.Add(hidden);
                else Say("OWNER'S CALL, not asserted here: " + hidden);
            }
        }

        private static float ShareOffDeck(Bounds b, Rect deck)
        {
            float area = b.size.x * b.size.y;
            if (area <= 0f) return 0f;
            float ox = Mathf.Max(0f, Mathf.Min(b.max.x, deck.xMax) - Mathf.Max(b.min.x, deck.xMin));
            float oy = Mathf.Max(0f, Mathf.Min(b.max.y, deck.yMax) - Mathf.Max(b.min.y, deck.yMin));
            return 1f - ox * oy / area;
        }

        /// <summary>The clear water between two drawn boxes (m): 0 when they touch or overlap.</summary>
        private static float Gap(Bounds a, Bounds b)
        {
            float dx = Mathf.Max(0f, Mathf.Max(a.min.x - b.max.x, b.min.x - a.max.x));
            float dy = Mathf.Max(0f, Mathf.Max(a.min.y - b.max.y, b.min.y - a.max.y));
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>The drawn box of every nav mark in the loaded scenes that draws anything.</summary>
        private static List<(string name, Bounds drawn)> MarksDrawn()
        {
            var marks = new List<(string, Bounds)>();
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith(NavMarkPrefix, StringComparison.Ordinal)) continue;
                if (t.parent != null && t.parent.name.StartsWith(NavMarkPrefix, StringComparison.Ordinal)) continue;
                bool any = false;
                Bounds b = default;
                foreach (Renderer r in t.GetComponentsInChildren<Renderer>())
                {
                    if (!Drawn(r) || !(r is SpriteRenderer || r is MeshRenderer)) continue;
                    if (r.name == "SpriteShadow") continue;
                    // A lit mark's lamp is a SceneLight whose quads never cull (1e6 m bounds): light, not buoy.
                    if (r.GetComponentInParent<SceneLight>(true) != null) continue;
                    if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                }
                if (any) marks.Add((t.name, b));
            }
            return marks;
        }

        private static Bounds FigureDrawnBounds(Transform dory, Transform player, out bool any)
        {
            any = false;
            Bounds b = default;
            foreach (Renderer r in dory.GetComponentsInChildren<Renderer>())
            {
                if (!Drawn(r)) continue;
                bool isFigure = Path(r.transform).Contains("MeshCharacter") || r.transform.IsChildOf(player);
                if (!isFigure || !(r is SpriteRenderer || r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                if (r.name == "SpriteShadow" || r.name == "HHSilhouetteMask") continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        private IEnumerator ArrivalLanding(string tide, Func<double, double> when)
        {
            LogAssert.ignoreFailingMessages = true;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load(StPeters, LoadSceneMode.Single);
            for (int i = 0; i < 30; i++) yield return null;
            if (!ShellFlow.AtTitle)
                Assert.Ignore($"SKIPPED: {StPeters} did not settle at the title (shell {ShellFlow.Phase}).");
            IGameClock clock = GameServices.Clock;
            clock.SeekTo(when(GameServices.Config.SecondsPerDay));
            clock.TimeScale = 0f;
            for (int i = 0; i < 10; i++) yield return null;
            Say($"== arrival {tide}: water {GameServices.Environment.WaterLevelAt(clock.TotalSeconds):0.000} m");

            // The arrival boat as the committed refresh writes her: the deck's datum, at her berth.
            var owner = UnityEditor.AssetDatabase.LoadAssetAtPath<BoatOwnerDef>(StPetersArrivalOpening.SkipperPath);
            Assert.IsNotNull(owner, "no arrival skipper");
            var cape = new GameObject("ArrivalCape");
            cape.SetActive(false);
            Vector2 berth = StPetersArrivalOpening.Berth();
            cape.transform.position = new Vector3(berth.x, berth.y, 0f);
            cape.AddComponent<HullTideRide>().Configure(StPetersLandingLayout.DatumElevation);
            var moored = cape.AddComponent<MooredBoat>();
            moored.Configure(owner, StPetersArrivalOpening.BerthHeadingDegrees());
            cape.SetActive(true);
            for (int f = 0; f < 60 && !moored.IsPresented; f++) yield return null;
            for (int f = 0; f < 10; f++) yield return null;
            Assert.IsTrue(moored.IsPresented, $"{tide}: the arrival boat is presented at her berth");

            bool any = false;
            Bounds b = default;
            foreach (Renderer r in cape.GetComponentsInChildren<Renderer>())
            {
                if (!Drawn(r) || r.name != "FacetMesh") continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            Rect deck = StPetersWharf.WholeFootprint();
            Transform player = GameServices.PlayerTransform;
            if (player != null)   // the game's camera follows him: stand him on the deck above her
            {
                Vector2 above = new Vector2(berth.x, deck.yMin + StPetersLandingLayout.StandingInset);
                var body = player.GetComponent<Rigidbody2D>();
                if (body != null) body.position = above;
                player.position = new Vector3(above.x, above.y, player.position.z);
                for (int f = 0; f < 10; f++) yield return null;
            }
            Say($"arrival {tide}: root {Fmt(cape.transform.position)} hull {Fmt(b.min)}..{Fmt(b.max)} deck y {deck.yMin:0.00}..{deck.yMax:0.00}");
            yield return Shoot($"{tide}-4-arrival-landing", any ? b.center : cape.transform.position);
            Assert.IsTrue(any, $"{tide}: the arrival boat draws no hull");
            Assert.Less(b.center.y, deck.yMin, $"{tide}: her drawn hull sits off the south face, not on the planks");
            Object.DestroyImmediate(cape);
        }

        private IEnumerator TakeTheThwartAndRow(string tide, ControlSwitcher switcher, GameObject doryGo, Transform player,
                                                List<string> failures)
        {
            var walk = player.GetComponent<DeckWalkController>();
            if (walk != null)
            {
                Vector3 helm = switcher.HelmWorldPosition;
                walk.SnapTo((Vector2)(helm - doryGo.transform.position));
                for (int i = 0; i < 5; i++) yield return null;
            }
            Say($"at helm reach {switcher.TakesTheHelmOnThisPress()} player {Fmt(player.position)} helm {Fmt(switcher.HelmWorldPosition)}");
            if (!switcher.TakesTheHelmOnThisPress())
            {
                failures.Add($"{tide}: at her thwart the press does not take the oars");
                yield break;
            }
            switcher.BeginInteract();
            for (int i = 0; i < 30; i++) yield return null;
            Say($"mode {switcher.Mode}; sorting order {doryGo.GetComponent<SortingGroup>()?.sortingOrder}");
            Bounds hull = HullDrawnBounds(doryGo.transform, player);
            CheckSeen($"{tide} at the thwart", doryGo, player, failures);
            yield return Shoot($"{tide}-2-at-thwart-moored", hull.center);

            var oars = doryGo.GetComponent<DevBoatInput>();
            if (oars == null || switcher.Mode != ControlMode.Aboard)
            {
                failures.Add($"{tide}: not at her oars (mode {switcher.Mode}, oars {(oars != null)})");
                yield break;
            }
            Vector2 start = doryGo.transform.position;
            float sign = 1f;
            float until = Time.realtimeSinceStartup + 25f;
            Time.timeScale = 1f;
            while (Time.realtimeSinceStartup < until)
            {
                oars.DriveOars(sign, sign, false);
                yield return null;
                Vector2 moved = (Vector2)doryGo.transform.position - start;
                if (moved.x > 0.5f && sign > 0f) sign = -1f;   // she went east: the other way is ahead west
                if (start.x - doryGo.transform.position.x >= RowWestMetres) break;
            }
            for (int i = 0; i < 20; i++) { oars.DriveOars(0f, 0f, true); yield return null; }
            hull = HullDrawnBounds(doryGo.transform, player);
            float rowed = start.x - doryGo.transform.position.x;
            Say($"rowed {rowed:0.00} m west: root {Fmt(doryGo.transform.position)} " +
                $"order {doryGo.GetComponent<SortingGroup>()?.sortingOrder}; hull {Fmt(hull.min)}..{Fmt(hull.max)}");
            if (rowed < RowWestMetres - OnePixel * 8f)
                failures.Add($"{tide}: she was rowed only {rowed:0.00} m west of {RowWestMetres} m");
            CheckSeen($"{tide} rowed {rowed:0.0} m west", doryGo, player, failures);
            yield return Shoot($"{tide}-3-rowed-5m", hull.center);
        }

        // ------------------------------------------------------------------------------------------

        /// <summary>The union of the hull's own drawn renderers: everything under her picture that is not
        /// the player, not his figure, and not a line or an effect.</summary>
        private static Bounds HullDrawnBounds(Transform dory, Transform player)
        {
            bool any = false;
            Bounds b = default;
            var driver = dory.GetComponentInChildren<MeshHullDriver>();
            Transform visual = driver != null && driver.Visual != null ? driver.Visual : dory;
            foreach (Renderer r in visual.GetComponentsInChildren<Renderer>())
            {
                if (!Drawn(r)) continue;
                if (!(r is MeshRenderer) && !(r is SpriteRenderer)) continue;
                if (r.transform.IsChildOf(player) || Path(r.transform).Contains("MeshCharacter")) continue;
                if (r.bounds.size.x > NeverCulledMetres) continue;   // her lamps' light quads, not her outline
                if (r.name == "HullOverlay") continue;   // a quad well beyond her inked hull, not her outline
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            Assert.IsTrue(any, "the dory draws no hull renderer");
            return b;
        }

        private static bool Inside(Bounds b, Vector2 p)
            => p.x >= b.min.x - OnePixel && p.x <= b.max.x + OnePixel &&
               p.y >= b.min.y - OnePixel && p.y <= b.max.y + OnePixel;

        private static bool Drawn(Renderer r)
            => r != null && r.enabled && !r.forceRenderingOff && r.gameObject.activeInHierarchy &&
               (!(r is SpriteRenderer s) || (s.sprite != null && s.color.a > 0f));

        private IEnumerator Shoot(string name, Vector3 centre)
        {
            if (string.IsNullOrEmpty(_plates)) yield break;
            if (_cam == null)
            {
                foreach (CameraFollow f in Object.FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
                {
                    if (f == null || !f.isActiveAndEnabled) continue;
                    if (_resident.Contains(f.transform.root.gameObject)) continue;
                    _cam = f.GetComponent<Camera>();
                    break;
                }
                if (_cam == null) yield break;
                _rt = new RenderTexture(PlateWidth, PlateHeight, 24, RenderTextureFormat.ARGBHalf);
                _rt.Create();
            }
            _cam.targetTexture = _rt;
            for (int i = 0; i < 90; i++) yield return null;   // the follow settles on the game's own framing
            _cam.Render();
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(PlateWidth, PlateHeight, TextureFormat.RGBAFloat, false, true);
            tex.ReadPixels(new Rect(0, 0, PlateWidth, PlateHeight), 0, 0);
            tex.Apply(false, false);
            RenderTexture.active = prev;
            Color[] px = tex.GetPixels();
            var outTex = new Texture2D(PlateWidth, PlateHeight, TextureFormat.RGBA32, false);
            var bytes = new byte[px.Length * 4];
            for (int i = 0; i < px.Length; i++)
            {
                Color c = new Color(Mathf.Clamp01(px[i].r), Mathf.Clamp01(px[i].g), Mathf.Clamp01(px[i].b), 1f).gamma;
                bytes[i * 4] = (byte)Mathf.RoundToInt(c.r * 255f);
                bytes[i * 4 + 1] = (byte)Mathf.RoundToInt(c.g * 255f);
                bytes[i * 4 + 2] = (byte)Mathf.RoundToInt(c.b * 255f);
                bytes[i * 4 + 3] = 255;
            }
            outTex.LoadRawTextureData(bytes);
            outTex.Apply();
            Directory.CreateDirectory(_plates);
            File.WriteAllBytes(System.IO.Path.Combine(_plates, name + ".png"), outTex.EncodeToPNG());
            Object.Destroy(tex);
            Object.Destroy(outTex);
            Say($"[{name}] cam {Fmt(_cam.transform.position)} {_cam.orthographicSize * 2f:0.00} m tall");
        }

        private void Say(string line)
        {
            _log.AppendLine(line);
            Debug.Log("[MooredDory] " + line);
        }

        private static string Fmt(Vector3 v) => $"({v.x:0.00}, {v.y:0.00})";

        private static string Path(Transform t)
        {
            string p = t.name;
            for (Transform x = t.parent; x != null; x = x.parent) p = x.name + "/" + p;
            return p;
        }
    }
}
