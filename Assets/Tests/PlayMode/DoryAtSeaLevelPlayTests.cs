using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The player's own boat is drawn where she really is (director's yes, 2026-12-03: "draw her from sea
    /// level, datum 0, like every other region").
    ///
    /// <para><b>The fault this pins.</b> The St Peters scene struck her picture at the landing deck's height
    /// (5.354 m), so she was drawn 4.1 m below every neighbour's boat, at every tide and in every region she
    /// was taken to, because the persistent boat carries the number with her. Standing on her deck the player
    /// was at the bottom of the view, or out of it at low water.</para>
    ///
    /// <para>The shipped scene, the interact key's own boarding, the game's own travel. Heights are read off
    /// transforms and renderer bounds, so the assertions need no graphics device. Pictures are written only
    /// by the explicit cases, and only when <c>HH_DORY_LEVEL_PLATES</c> names a folder.</para>
    /// </summary>
    [CheckPlayModeState]
    public partial class DoryAtSeaLevelPlayTests
    {
        private const string StPeters = "StPeters", NineMileCreek = "NineMileCreek";
        private const string StPetersId = "region.st_peters", NineMileCreekId = "region.nine_mile_creek";
        private const string RicePointId = "region.rice_point", RicePoint = "RicePoint";
        private const string CleanupSceneName = "DoryAtSeaLevelCleanup";
        private const string NeighbourPath = "Assets/_Project/Data/Boats/Skippers/StPetersLandryMonique.asset";
        private const string NavMarkPrefix = "NavMark_";
        private const int PlateWidth = 1920, PlateHeight = 1080;

        /// <summary>Spring low, mean and spring high at St Peters.</summary>
        private static readonly float[] Waters = { -2.2f, 0f, 2.2f };

        /// <summary>North and south of the buoy, on its own line.</summary>
        private const float LineSpacingMetres = 12f;

        /// <summary>Deep enough that no hull here takes the ground at spring low.</summary>
        private const float DeepBedMetres = -4.5f;

        /// <summary>Two art pixels at 32 px/m: what a flat sea may leave between two hulls' pictures.</summary>
        private const float SameHeightMetres = 2f / 32f;
        private const float ArrivalDriftMetres = 0.3f;

        /// <summary>The deck view's half height at 1080 lines, five screen pixels to an art pixel (the framing
        /// the follow settles on when he stands on her deck).</summary>
        private const float HalfViewMetres = 1080f / (5f * 32f) * 0.5f;

        /// <summary>"Well inside": his whole figure in the middle three quarters of the view's height.</summary>
        private const float WellInsideHalfView = 0.75f;

        private readonly List<GameObject> _resident = new List<GameObject>();
        private readonly StringBuilder _log = new StringBuilder();
        private RenderTexture _rt;
        private Camera _cam;
        private string _plates;
        private IEnvironmentService _sea;
        private ControlSwitcher _switcher;
        private GameObject _dory;
        private Transform _player;
        private float _captureBefore;
        /// <summary>This case waits on the real clock (see <see cref="Stepped"/>).</summary>
        private bool _realClock;

        /// <summary>The region's own weather with the water held at one level, flat and without a stream.</summary>
        private sealed class HeldWater : IEnvironmentService
        {
            private readonly IEnvironmentService _inner;
            private readonly float _level;
            public HeldWater(IEnvironmentService inner, float level) { _inner = inner; _level = level; }
            public int WorldSeed => _inner.WorldSeed;
            public TideProfile ActiveTideProfile { get => _inner.ActiveTideProfile; set => _inner.ActiveTideProfile = value; }
            public EnvironmentSample Sample()
            {
                EnvironmentSample s = _inner.Sample();
                return new EnvironmentSample(Vector2.zero, Vector2.zero, _level, default, s.Visibility, 0f);
            }
            public float TideHeightAt(double seconds) => _level;
            public float WaterLevelAt(double seconds) => _level;
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _captureBefore = Time.captureDeltaTime;
            _realClock = false;
            _resident.Clear();
            _resident.AddRange(PersistentRoots());
            _plates = System.Environment.GetEnvironmentVariable("HH_DORY_LEVEL_PLATES");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) _plates = null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = _captureBefore;   // a case that failed inside a stepped wait left it set
            Time.timeScale = 1f;
            if (_cam != null) _cam.targetTexture = null;
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); _rt = null; }
            _cam = null; _sea = null; _switcher = null; _dory = null; _player = null;
            if (_log.Length > 0)
            {
                string dir = !string.IsNullOrEmpty(_plates) ? _plates : Path.GetFullPath("Temp");
                Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "dory-sea-level-log.txt"), _log.ToString());
                _log.Clear();
            }
            if (GameServices.Clock != null) GameServices.Clock.TimeScale = 1f;
            Scene clean = SceneManager.GetSceneByName(CleanupSceneName);
            if (!clean.IsValid() || !clean.isLoaded) clean = SceneManager.CreateScene(CleanupSceneName);
            if (clean.IsValid()) SceneManager.SetActiveScene(clean);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s != clean && (s.name == StPeters || s.name == NineMileCreek || s.name == RicePoint))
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

        // ------------------------------------------------------------------------------------------

        [UnityTest, Timeout(1_200_000)]
        public IEnumerator AtThreeWaters_SheIsDrawnAsHighAsANeighboursBoat_AndHeIsWellInsideTheView()
        {
            yield return Begin();
            var failures = new List<string>();

            // The dory, a neighbour's boat and a buoy on one north-south line.
            Transform buoy = DeepWaterBuoy(out Vector2 mark);
            GameObject neighbour = Neighbour(mark + Vector2.up * LineSpacingMetres);
            PutHer(mark - Vector2.up * LineSpacingMetres);
            float buoyBase = 0f;
            foreach (float water in Waters)
            {
                yield return Hold(water);
                float hers = PictureHeight(_dory), theirs = PictureHeight(neighbour);
                float drawnBuoy = DrawnBottom(buoy) - buoy.position.y;
                if (water == Waters[0]) buoyBase = drawnBuoy;
                Say($"water {water:0.0}: picture height less plan height: hers {hers:0.00} m, the neighbour's {theirs:0.00} m, " +
                    $"the buoy's {drawnBuoy - buoyBase:0.00} m");
                if (Mathf.Abs(hers - theirs) > SameHeightMetres)
                    failures.Add($"water {water:0.0}: she is drawn {theirs - hers:0.00} m below the neighbour's boat on her own line");
                float tide = (water - Waters[0]) * IsoGround.HeightScale;
                if (Mathf.Abs(drawnBuoy - buoyBase - tide) > SameHeightMetres)
                    failures.Add($"water {water:0.0}: the buoy's picture rose {drawnBuoy - buoyBase:0.00} m, the tide {tide:0.00} m");
            }

            // On her deck, at her berth and out on the water, his figure is well inside the view.
            yield return BoardAtThePier();
            foreach (float water in Waters)
            {
                yield return Hold(water);
                yield return CheckInView($"on deck at the pier, water {water:0.0}", failures);
            }
            PutHer(mark - Vector2.up * LineSpacingMetres);
            foreach (float water in Waters)
            {
                yield return Hold(water);
                yield return CheckInView($"on deck in open water, water {water:0.0}", failures);
                yield return CheckTheHaulRope($"hauling, water {water:0.0}", failures);
            }
            Object.Destroy(neighbour);
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        [UnityTest, Timeout(1_200_000)]
        public IEnumerator TakenToNineMileCreek_AndOutOnTheOpenWater_NothingBringsTheOldHeightBack()
        {
            yield return Begin();
            var failures = new List<string>();
            yield return BoardAtThePier();
            yield return TakeTheOars();
            DeepWaterBuoy(out Vector2 mark);
            PutHer(mark - Vector2.up * LineSpacingMetres);
            yield return CheckHerOwnHeight("open water off St Peters", failures);

            yield return TravelTo(NineMileCreekId, NineMileCreek);
            PutHer(DeepWaterNear(_dory.transform.position));
            yield return CheckHerOwnHeight("Nine Mile Creek", failures);
            yield return TravelTo(StPetersId, StPeters);
            PutHer(mark - Vector2.up * LineSpacingMetres);
            yield return CheckHerOwnHeight("back at St Peters", failures);
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        /// <summary>Her hull, the foam round it, her wake and the man on her deck all read the one height, in the dory
        /// and in a larger boat, at St Peters, Nine Mile Creek and Rice Point.</summary>
        [UnityTest, Timeout(2_400_000)]
        public IEnumerator AtThreePlaces_InTwoHulls_HullFoamWakeAndRiderStandAtOneHeight()
        {
            _realClock = true;   // stepped, one reading of the rider fell 0.07 m outside what the real clock gives
            yield return Begin();
            var failures = new List<string>();
            yield return BoardAtThePier();
            yield return TakeTheOars();
            DeepWaterBuoy(out Vector2 mark);
            Vector2 atSea = mark - Vector2.up * LineSpacingMetres;
            foreach (string hull in new[] { "Dory", "LobsterBoat" })
            {
                PutHer(atSea);
                yield return Wear(hull);
                yield return CheckReaders("st-peters", hull, failures);
                yield return TravelTo(NineMileCreekId, NineMileCreek);
                yield return ShootArrival("nine-mile-creek", hull, failures);
                PutHer(DeepWaterNear(_dory.transform.position));
                yield return CheckReaders("nine-mile-creek", hull, failures);
                yield return TravelTo(RicePointId, RicePoint);
                yield return ShootArrival("rice-point", hull, failures);
                PutHer(DeepWaterNear(_dory.transform.position));
                yield return CheckReaders("rice-point", hull, failures);
                yield return TravelTo(StPetersId, StPeters);
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        private IEnumerator ShootArrival(string where, string hull, List<string> failures)
        {
            Say($"{where}, {hull}: arrived at {Fmt(_dory.transform.position)}");
            float lowFeet = float.NaN;
            foreach (float water in new[] { Waters[0], Waters[2] })
            {
                string tide = water < 0f ? "low" : "high";
                yield return Hold(water);
                yield return Shoot($"readers-{where}-arrived-{hull}-{tide}");

                // Ashore and aboard again, by the interact key's own entries.
                yield return Press(ControlMode.OnDeck);
                if (LooksAshore()) yield return Press(ControlMode.OnFoot);
                _switcher.ConfigureDeckFacing(null);
                bool ashore = _switcher.Mode == ControlMode.OnFoot;
                yield return Press(ControlMode.OnDeck);
                yield return Frames(30);
                if (!ashore || _switcher.Mode != ControlMode.OnDeck)
                {
                    Say($"{where}, {hull}, {tide}: no way ashore and back from here (ashore {ashore}, mode {_switcher.Mode})");
                    if (_switcher.Mode != ControlMode.OnDeck) Assert.Fail($"{where}, {hull}, {tide}: he is not back aboard");
                }
                else
                {
                    float feet = FigureDrawnBounds().min.y - _player.position.y;
                    Say($"{where}, {hull}, {tide}: boarded; his feet are drawn {feet:0.00} m from his place on her deck");
                    yield return Shoot($"readers-{where}-boarded-{hull}-{tide}");
                    float tideRise = (Waters[2] - Waters[0]) * IsoGround.HeightScale;
                    if (water < 0f) lowFeet = feet;
                    else if (!float.IsNaN(lowFeet) && Mathf.Abs(feet - lowFeet - tideRise) > RiderMetres)
                        failures.Add($"{where}, {hull}: boarded at high water he stands {feet - lowFeet:0.00} m above low, the tide {tideRise:0.00} m");
                }
                _player.GetComponent<DeckWalkController>().SnapTo((Vector2)(_switcher.HelmWorldPosition - _dory.transform.position));
                yield return Frames(5);
                if (_switcher.TakesTheHelmOnThisPress()) yield return Press(ControlMode.Aboard);
            }
        }

        /// <summary>Walk him along her deck, out of the helm's reach, till he stands where the press steps ashore, looking
        /// at the step-off.</summary>
        private bool LooksAshore()
        {
            var walk = _player.GetComponent<DeckWalkController>();
            Vector2 fore = _dory.transform.up;
            // Let go of a wheel in a house, he is counted inside it; the way ashore is from her open deck.
            var rooms = _dory.GetComponent<BoatInterior>();
            if (rooms != null && rooms.IsInside) rooms.TryExit();
            for (float along = -4f; along <= 2f; along += 0.5f)
            {
                walk.SnapTo(fore * along);
                for (float bearing = 0f; bearing < 360f; bearing += 30f)
                {
                    float held = bearing;
                    _switcher.ConfigureDeckFacing(() => held);
                    if (_switcher.StepAshoreOnThisPress() && !_switcher.TakesTheHelmOnThisPress()) return true;
                }
            }
            return false;
        }

        /// <summary>Press the interact key once and wait for the mode it leads to; stay as he is if it leads nowhere.</summary>
        private IEnumerator Press(ControlMode wanted)
        {
            if (_switcher.Mode == wanted) yield break;
            _switcher.BeginInteract();
            float until = Time.time + 30f;
            yield return Stepped(() => _switcher.Mode != wanted && Time.time < until &&
                   (_switcher.IsBoardingMove || Time.time < until - 27f));
            yield return Frames(10);
        }
        /// <summary>Swap her for another hull on the same object, as a purchase does: feel, hold, picture, framing.</summary>
        private IEnumerator Wear(string asset)
        {
            var def = AssetDatabase.LoadAssetAtPath<BoatHullDef>($"Assets/_Project/Data/Boats/{asset}.asset");
            Assert.IsNotNull(def, asset);
            var picker = _dory.GetComponent<DevBoatPicker>();
            Assert.IsNotNull(picker, "no DevBoatPicker on the dory");
            picker.Show(def);
            yield return Frames(30);
            Assert.AreEqual(def.Id, _dory.GetComponent<BoatController>().Hull.Id, $"she wears {asset}");
        }

        private IEnumerator CheckReaders(string where, string hull, List<string> failures)
        {
            Vector2 at = _dory.transform.position;
            float lowRider = 0f;
            foreach (float water in new[] { Waters[0], Waters[2] })
            {
                PutHer(at);
                // Heading east at every place: his stroke then runs across the picture and is not read as height.
                _dory.transform.rotation = Quaternion.Euler(0f, 0f, -90f);
                yield return Hold(water);
                string when = $"{where}, {hull}, water {water:0.0}";
                var ride = _dory.GetComponent<HullTideRide>();
                float owed = water * IsoGround.HeightScale;
                float foam = _dory.GetComponent<IHullPresence>().PictureRise;
                float picture = PictureHeight(_dory);
                yield return HeHasTakenHisPlace(when);
                // From his seat by plan, so that a swing of her stern is not read as height.
                float rider = FigureDrawnBounds().min.y - _switcher.HelmWorldPosition.y;
                float off = MetresOffHisPlace();

                var body = _dory.GetComponent<Rigidbody2D>();
                for (int i = 0; i < 180; i++)
                {
                    body.linearVelocity = (Vector2)_dory.transform.up * 3f;
                    yield return null;
                }
                float wake = WakeHeight(out int puffs);
                Say($"{when}: water {owed:0.00}, datum {ride.BakedWaterlineElevation:0.000}, hull {picture:0.00}, foam {foam:0.00}, " +
                    $"wake {wake:0.00} ({puffs} puffs), rider {rider:0.00}, {off:0.00} off his place");
                yield return Shoot($"readers-{where}-{hull}-{(water < 0f ? "low" : "high")}", 0);
                body.linearVelocity = Vector2.zero;
                if (ride.BakedWaterlineElevation != 0f) failures.Add($"{when}: datum {ride.BakedWaterlineElevation}");
                if (Mathf.Abs(picture - owed) > SameHeightMetres) failures.Add($"{when}: hull at {picture:0.00}, water at {owed:0.00}");
                if (Mathf.Abs(foam - owed) > SameHeightMetres) failures.Add($"{when}: foam at {foam:0.00}, water at {owed:0.00}");
                // With the water's own hull waves on, the painted puffs are retired and the water draws her wake from the foam
                // reading above; the puffs are read only where they are drawn.
                if (puffs > 0 && Mathf.Abs(wake - owed) > WakeLaneMetres) failures.Add($"{when}: wake at {wake:0.00}, water at {owed:0.00}");
                if (off > RiderMetres) failures.Add($"{when}: he is drawn {off:0.00} m from the deck he stands on");
                float rose = rider - lowRider, tide = (Waters[2] - Waters[0]) * IsoGround.HeightScale;
                if (water < 0f) lowRider = rider;
                else if (Mathf.Abs(rose - tide) > RiderMetres) failures.Add($"{when}: he rose {rose:0.00} m from low water, the tide {tide:0.00} m");
            }
            PutHer(at);
        }
        /// <summary>
        /// Wait till he stands at his place. Taking the helm walks him there from where he stood on the deck, in seconds,
        /// not frames: on a fast machine <see cref="Hold"/>'s frames end with him still on the way, and the low reading is
        /// of another place on her deck than the high one (Rice Point, larger boat: 0.4 m higher up her foredeck).
        /// </summary>
        private IEnumerator HeHasTakenHisPlace(string when)
        {
            DeckRiderMeshPresenter figure = Figure();
            float until = Time.realtimeSinceStartup + 30f;
            while (figure.HelmMove.Active && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsFalse(figure.HelmMove.Active, $"{when}: he is still on his way to the helm");
        }

        private DeckRiderMeshPresenter Figure()
        {
            var figure = _player.GetComponent<DeckRiderMeshPresenter>();
            Assert.IsNotNull(figure, "no figure presenter on the player");
            return figure;
        }

        /// <summary>How far he is drawn from the spot of her deck he stands on, in her own metres, so her tide, swell, roll
        /// and pitch are in neither side. The spot is the stand's, not the figure's: a figure put down elsewhere is found out.</summary>
        private float MetresOffHisPlace()
        {
            Transform root = Figure().PresentationRoot;
            Assert.IsTrue(root != null && root.parent != null, "no figure standing on her deck");
            Vector3 drawn = root.parent.InverseTransformPoint(root.position);
            return Vector3.Distance(drawn, _player.GetComponent<DeckRiderVisual>().DeckStandRigLocal);
        }

        /// <summary>The live wake foam's mean drawn height over the line she runs along (she runs east or west).</summary>
        private float WakeHeight(out int puffs)
        {
            float sum = 0f;
            puffs = 0;
            GameObject rig = GameObject.Find($"Wake[{_dory.name}]");
            if (rig == null) return 0f;
            foreach (SpriteRenderer r in rig.GetComponentsInChildren<SpriteRenderer>())
            {
                if (r.name != "foam" || !r.enabled || r.color.a <= 0.01f) continue;
                sum += r.transform.position.y - _dory.transform.position.y;
                puffs++;
            }
            return puffs > 0 ? sum / puffs : 0f;
        }

        /// <summary>His stroke and her motion stir his picture this much between two readings.</summary>
        private const float RiderMetres = 0.3f;
        /// <summary>The foam's lanes lie either side of her track; their mean strays this far at most.</summary>
        private const float WakeLaneMetres = 0.6f;
        /// <summary>The pictures: the same places, hour and water, for a before and an after.</summary>
        [UnityTest, Timeout(3_600_000), Explicit("pictures; run by name with HH_DORY_LEVEL_PLATES set")]
        public IEnumerator Plates_AtLowWater() { yield return Plates("low", Waters[0]); }

        [UnityTest, Timeout(3_600_000), Explicit("pictures; run by name with HH_DORY_LEVEL_PLATES set")]
        public IEnumerator Plates_AtMiddleWater() { yield return Plates("middle", Waters[1]); }

        [UnityTest, Timeout(3_600_000), Explicit("pictures; run by name with HH_DORY_LEVEL_PLATES set")]
        public IEnumerator Plates_AtHighWater() { yield return Plates("high", Waters[2]); }

        private IEnumerator Plates(string tide, float water)
        {
            if (string.IsNullOrEmpty(_plates)) Assert.Ignore("SKIPPED: HH_DORY_LEVEL_PLATES is not set, or no graphics device.");
            yield return Begin();
            DeepWaterBuoy(out Vector2 mark);
            Vector2 atSea = mark - Vector2.up * 5f;

            PutHer(StPetersBuilder.DoryMooredPos);
            yield return Hold(water);
            yield return StandAtThePierHead();
            yield return Shoot($"{tide}-01-pier-head-on-foot");
            Assert.IsTrue(_switcher.BeginInteract(), $"{tide}: the interact key's entry must start the boarding");
            bool climbed = false;
            float until = Time.realtimeSinceStartup + 60f;
            while (_switcher.Mode != ControlMode.OnDeck && Time.realtimeSinceStartup < until)
            {
                if (!climbed && _switcher.IsBoardingMove && _switcher.BoardingMoveProgress > 0.5f)
                {
                    climbed = true;
                    Say($"{tide}: boarding by ladder {_switcher.IsLadderBoarding}, gap {_switcher.LadderGapMetres:0.00}");
                    yield return Shoot($"{tide}-02-half-way-down-to-her", 0);
                }
                yield return null;
            }
            Assert.AreEqual(ControlMode.OnDeck, _switcher.Mode);
            yield return Frames(60);
            yield return Shoot($"{tide}-03-on-deck-at-the-pier");

            PutHer(Station().LaunchBerth);
            yield return Shoot($"{tide}-04-on-deck-at-the-slip-berth");

            // Laid by the player along the pier's south side, where only the arrival's own boat is berthed.
            PutHer(new Vector2(StPetersBuilder.AlongsideBerthX, StPetersBuilder.AlongsideBerthY));
            yield return Shoot($"{tide}-14-on-deck-along-the-piers-south-side");
            PutHer(atSea);
            GameObject neighbour = Neighbour(atSea + Vector2.right * 8f);
            yield return Shoot($"{tide}-05-on-deck-at-sea-beside-a-neighbour");
            Object.Destroy(neighbour);
            yield return HaulAPot($"{tide}-06-hauling-a-pot");

            yield return TakeTheOars();
            yield return Shoot($"{tide}-07-at-the-oars");
            yield return RowAndShoot($"{tide}-08-rowing");

            // The other boats he can own by the shipped fleet component's own swap, and two bigger ones by the
            // dev picker's.
            var fleet = _dory.GetComponent<OwnedFleet>();
            var picker = _dory.GetComponent<DevBoatPicker>();
            Assert.IsNotNull(fleet, "no OwnedFleet on the dory");
            int n = 0;
            foreach (string id in new[] { "boat.dory_outboard", "boat.punt_upgraded", "LobsterBoat", "CapeIslander" })
            {
                PutHer(atSea);
                if (id.StartsWith("boat.", System.StringComparison.Ordinal)) fleet.OnBoatPurchased(new BoatPurchased(id, 0));
                else if (picker != null) picker.Show(AssetDatabase.LoadAssetAtPath<BoatHullDef>($"Assets/_Project/Data/Boats/{id}.asset"));
                yield return Frames(30);
                string worn = _dory.GetComponent<BoatController>().Hull.Id;
                Say($"asked for {id}, wearing {worn}");
                yield return Shoot($"{tide}-09-helm-{(char)('a' + n++)}-{worn.Replace("boat.", "")}");
            }
            fleet.OnBoatPurchased(new BoatPurchased("boat.dory", 0));
            yield return Frames(30);

            yield return TravelTo(NineMileCreekId, NineMileCreek);
            yield return Hold(water);
            Say($"arrived at the creek: {Fmt(_dory.transform.position)}");
            yield return Shoot($"{tide}-10-nine-mile-creek-arrived");
            GameObject wall = CreekBerthNeighbour();
            if (wall != null)
            {
                PutHer((Vector2)wall.transform.position - Vector2.up * 4f);
                yield return Shoot($"{tide}-11-nine-mile-creek-beside-{wall.name.Replace("Moored_owner.", "")}");
            }
            _switcher.BeginInteract();   // leaves the oars for the deck
            yield return Frames(60);
            Say($"after the oars: {_switcher.Mode}");
            yield return Shoot($"{tide}-12-nine-mile-creek-on-deck");
            yield return CastFromTheDeck($"{tide}-13-cast-from-the-deck");
        }

        // ------------------------------------------------------------------------------------------

        private IEnumerator Begin()
        {
            LogAssert.ignoreFailingMessages = true;   // the region logs decor complaints of its own
            if (string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("HH_TEST_RUN_SAVE")))
                Assert.Ignore("SKIPPED: HH_TEST_RUN_SAVE is not set, and this case leaves the title, so the save would be written.");
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load(StPeters, LoadSceneMode.Single);
            yield return Frames(30);
            if (!ShellFlow.AtTitle)
                Assert.Ignore($"SKIPPED: {StPeters} did not settle at the title (shell {ShellFlow.Phase}).");
            IGameClock clock = GameServices.Clock;
            clock.SeekTo((30 + 11.0 / 24.0) * GameServices.Config.SecondsPerDay);
            clock.TimeScale = 0f;
            ShellFlow.Reset();   // out of the title: world input live, as after Continue
            yield return Frames(10);
            _sea = GameServices.Environment;
            _switcher = Object.FindFirstObjectByType<ControlSwitcher>();
            _dory = GameObject.Find("Dory");
            _player = GameServices.PlayerTransform;
            Assert.IsNotNull(_switcher, "no ControlSwitcher");
            Assert.IsNotNull(_dory, "no Dory");
            Assert.IsNotNull(_player, "no player");
            Say($"== {TestContext.CurrentContext.Test.Name}: dory {Fmt(_dory.transform.position)} datum " +
                $"{_dory.GetComponent<HullTideRide>().BakedWaterlineElevation:0.000}");
        }

        /// <summary>Waits out a boarding move or a ride with the clock stepped, one physics step a frame, as fast as
        /// the machine can run them. Only the wait is stepped: the frames that settle and the frames that are
        /// measured (<see cref="WatchHer"/>, the gale, the wake) keep the real clock and its uneven frames.</summary>
        private IEnumerator Stepped(System.Func<bool> waiting)
        {
            float before = Time.captureDeltaTime;
            if (!_realClock) Time.captureDeltaTime = Time.fixedDeltaTime;
            try { while (waiting()) yield return null; }
            finally { Time.captureDeltaTime = before; }
        }

        private static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        /// <summary>Hold the water, and give the picture its frames to take it.</summary>
        private IEnumerator Hold(float level)
        {
            if (!(GameServices.Environment is HeldWater)) _sea = GameServices.Environment;
            GameServices.Environment = new HeldWater(_sea, level);
            yield return Frames(20);
        }

        private void PutHer(Vector2 at)
        {
            _dory.transform.position = new Vector3(at.x, at.y, _dory.transform.position.z);
            var body = _dory.GetComponent<Rigidbody2D>();
            if (body != null) { body.position = at; body.linearVelocity = Vector2.zero; body.angularVelocity = 0f; }
        }

        private static float PictureHeight(GameObject boat)
        {
            var driver = boat.GetComponentInChildren<MeshHullDriver>();
            Assert.IsNotNull(driver, $"{boat.name} draws no mesh hull");
            return driver.Visual.position.y - boat.transform.position.y;
        }

        private static float DrawnBottom(Transform mark)
        {
            float low = float.PositiveInfinity;
            foreach (Renderer r in mark.GetComponentsInChildren<Renderer>())
                if (r is SpriteRenderer s && s.enabled && s.sprite != null && r.name != "SpriteShadow" &&
                    r.GetComponentInParent<HiddenHarbours.Art.SceneLight>(true) == null)
                    low = Mathf.Min(low, r.bounds.min.y);
            Assert.IsFalse(float.IsInfinity(low), $"{mark.name} draws nothing");
            return low;
        }

        /// <summary>A copy of the region's first nav mark (by name) stood in the nearest water deep enough for a
        /// boat's room north and south of it: the marks themselves stand at the channels' shoal edges.</summary>
        private static Transform DeepWaterBuoy(out Vector2 at)
        {
            Transform first = null;
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (t.name.StartsWith(NavMarkPrefix, System.StringComparison.Ordinal) &&
                    (t.parent == null || !t.parent.name.StartsWith(NavMarkPrefix, System.StringComparison.Ordinal)) &&
                    (first == null || string.CompareOrdinal(t.name, first.name) < 0))
                    first = t;
            Assert.IsNotNull(first, "the region stands no nav mark");
            at = DeepWaterNear(first.position);
            return Object.Instantiate(first.gameObject, new Vector3(at.x, at.y, first.position.z), first.rotation).transform;
        }
        private static bool Deep(Vector2 p) =>
            GameServices.TidalTerrain != null && GameServices.TidalTerrain.ElevationAt(p) <= DeepBedMetres;

        private static Vector2 DeepWaterNear(Vector2 from)
        {
            for (float r = 0f; r <= 400f; r += 5f)
                for (int k = 0; k < 24; k++)
                {
                    float a = k * Mathf.PI / 12f;
                    Vector2 p = from + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (Deep(p) && Deep(p + Vector2.up * LineSpacingMetres) && Deep(p - Vector2.up * LineSpacingMetres)) return p;
                }
            Assert.Fail($"no deep water within 400 m of {Fmt(from)}");
            return from;
        }

        /// <summary>A neighbour's boat, made the way the region builders make one.</summary>
        private static GameObject Neighbour(Vector2 at)
        {
            var owner = AssetDatabase.LoadAssetAtPath<BoatOwnerDef>(NeighbourPath);
            Assert.IsNotNull(owner, NeighbourPath);
            var go = new GameObject("NeighbourForTheLine");
            go.SetActive(false);
            go.transform.position = new Vector3(at.x, at.y, 0f);
            go.AddComponent<MooredBoat>().Configure(owner, 270f);
            go.SetActive(true);
            return go;
        }

        /// <summary>The creek's first moored neighbour, by name.</summary>
        private static GameObject CreekBerthNeighbour()
        {
            GameObject found = null;
            foreach (MooredBoat m in Object.FindObjectsByType<MooredBoat>(FindObjectsSortMode.None))
                if (m.gameObject.scene.name == NineMileCreek && m.IsPresented &&
                    (found == null || string.CompareOrdinal(m.name, found.name) < 0))
                    found = m.gameObject;
            return found;
        }

        private static HiddenHarbours.Economy.DoryMendingStationDef Station()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:DoryMendingStationDef"))
            {
                var d = AssetDatabase.LoadAssetAtPath<HiddenHarbours.Economy.DoryMendingStationDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (d != null && d.Id == "slipmend.basils_dory") return d;
            }
            Assert.Fail("no slipmend.basils_dory");
            return null;
        }

        private IEnumerator StandAtThePierHead()
        {
            Rect deck = StPetersWharf.WholeFootprint();
            var head = new Vector2(deck.xMax - StPetersLandingLayout.StandingInset, deck.yMax - StPetersLandingLayout.StandingInset);
            var body = _player.GetComponent<Rigidbody2D>();
            if (body != null) body.position = head;
            _player.position = new Vector3(head.x, head.y, _player.position.z);
            yield return Frames(20);
        }

        private IEnumerator BoardAtThePier()
        {
            PutHer(StPetersBuilder.DoryMooredPos);
            yield return Hold(0f);
            yield return StandAtThePierHead();
            Assert.IsTrue(_switcher.BoardableNow(), "the dory must be boardable from the pier head");
            Assert.IsTrue(_switcher.BeginInteract(), "the interact key's entry must start the boarding");
            float until = Time.time + 60f;
            yield return Stepped(() => _switcher.Mode != ControlMode.OnDeck && Time.time < until);
            Assert.AreEqual(ControlMode.OnDeck, _switcher.Mode, "one press stands him on her deck");
            yield return Frames(60);
        }

        private IEnumerator TakeTheOars()
        {
            var walk = _player.GetComponent<DeckWalkController>();
            walk.SnapTo((Vector2)(_switcher.HelmWorldPosition - _dory.transform.position));
            yield return Frames(5);
            Assert.IsTrue(_switcher.TakesTheHelmOnThisPress(), "at her thwart the press takes the oars");
            _switcher.BeginInteract();
            yield return Frames(30);
            Assert.AreEqual(ControlMode.Aboard, _switcher.Mode, "at her oars");
        }

        private IEnumerator TravelTo(string regionId, string sceneName)
        {
            GameServices.Environment = _sea;
            RegionDef destination = null;
            foreach (string guid in AssetDatabase.FindAssets("t:RegionDef"))
            {
                var r = AssetDatabase.LoadAssetAtPath<RegionDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (r != null && r.Id == regionId) destination = r;
            }
            Assert.IsNotNull(destination, $"no region '{regionId}'");
            var loaders = Object.FindObjectsByType<RegionSceneLoader>(FindObjectsSortMode.None);
            Assert.IsNotEmpty(loaders, "no RegionSceneLoader");
            Assert.IsTrue(loaders[0].Travel(destination), $"the game declined to travel to {regionId}");
            float until = Time.realtimeSinceStartup + 240f;
            while (SceneManager.GetActiveScene().name != sceneName && Time.realtimeSinceStartup < until) yield return null;
            Assert.AreEqual(sceneName, SceneManager.GetActiveScene().name);
            yield return Frames(60);
            GameServices.Clock.TimeScale = 0f;
        }

        private IEnumerator CheckHerOwnHeight(string where, List<string> failures)
        {
            var ride = _dory.GetComponent<HullTideRide>();
            foreach (float water in Waters)
            {
                yield return Hold(water);
                float hers = PictureHeight(_dory), owed = ride.WaterlineNow() * IsoGround.HeightScale;
                Say($"{where}, water {water:0.0}: hers {hers:0.00} m, the water's {owed:0.00} m, datum {ride.BakedWaterlineElevation:0.000}, " +
                    $"aground {ride.IsAgroundNow()}, mode {_switcher.Mode}");
                if (Mathf.Abs(hers - owed) > SameHeightMetres)
                    failures.Add($"{where}, water {water:0.0}: she is drawn at {hers:0.00} m, and the water she lies on at {owed:0.00} m");
            }
        }

        private IEnumerator CheckInView(string when, List<string> failures)
        {
            var follow = Object.FindFirstObjectByType<CameraFollow>();
            yield return Frames(90);
            Bounds figure = FigureDrawnBounds();
            float camera = follow.transform.position.y;
            float edge = Mathf.Max(Mathf.Abs(figure.min.y - camera), Mathf.Abs(figure.max.y - camera)) / HalfViewMetres;
            Say($"{when}: figure y {figure.min.y:0.00}..{figure.max.y:0.00}, camera y {camera:0.00}, its far edge at {edge:0.00} of the half view");
            if (edge > WellInsideHalfView)
                failures.Add($"{when}: his figure reaches {edge:0.00} of the way from the middle of the view to its edge");
        }

        /// <summary>The haul's rope starts at his drawn hands: as far above his plan point as her picture is above
        /// her plan, and the reach of his arms.</summary>
        private IEnumerator CheckTheHaulRope(string when, List<string> failures)
        {
            var service = Object.FindFirstObjectByType<PlacedTrapService>();
            var haul = Object.FindFirstObjectByType<TrapHaulController>();
            var trap = AssetDatabase.LoadAssetAtPath<TrapDef>("Assets/_Project/Data/Traps/LobsterTrap.asset");
            PlacedTrap pot = service.PlaceTrap(trap, null, (Vector2)_player.position + new Vector2(1.2f, 1f), StPetersId);
            yield return Frames(5);
            Assert.IsTrue(haul.TryStartHaul(), $"{when}: a pot in reach starts a haul");
            haul.TickHaul(1f / 60f, true);
            LineRenderer rope = null;
            foreach (LineRenderer line in haul.GetComponentsInChildren<LineRenderer>(true))
                if (line.name == "HaulRope") rope = line;
            Assert.IsNotNull(rope, "the haul draws no rope");
            float hands = rope.GetPosition(0).y - FigureDrawnBounds().min.y;
            Say($"{when}: the rope starts {hands:0.00} m above the foot of his figure");
            if (hands < 0f || hands > FigureDrawnBounds().size.y)
                failures.Add($"{when}: the rope starts {hands:0.00} m above the foot of his figure, off him");
            haul.CancelHaul();

            PotDeckWorkController deck = PotOnDeck(service, haul, pot);
            yield return Frames(5);
            float drawn = PotPicture(haul).position.y - _dory.transform.position.y - trap.DeckWork.PotDeckOffset.y;
            float hers = _dory.GetComponent<HullTideRide>().ScreenRiseNow();
            Say($"{when}: the pot on her deck is drawn {drawn:0.00} m above its plan point, she {hers:0.00} m");
            if (Mathf.Abs(drawn - hers) > SameHeightMetres)
                failures.Add($"{when}: the pot on her deck is drawn {drawn:0.00} m above its plan point and her deck {hers:0.00} m");
            deck.ClearPot();
            service.RemoveTrap(pot);
            yield return Frames(5);
        }

        /// <summary>The surfaced pot stood on her deck with one lobster in it, by the haul's own deck controller.</summary>
        private PotDeckWorkController PotOnDeck(PlacedTrapService service, TrapHaulController haul, PlacedTrap pot)
        {
            var deck = haul.GetComponent<PotDeckWorkController>();
            if (deck == null) deck = haul.gameObject.AddComponent<PotDeckWorkController>();
            deck.Configure(service, null, _dory.transform, _player);
            Assert.IsTrue(deck.BringAboard(pot, new[] { new CatchItem("fish.lobster", "Lobster", FishCategory.Shellfish, 0.7f, 28, 0.35f) }),
                "the pot comes aboard");
            return deck;
        }

        private static Transform PotPicture(TrapHaulController haul)
        {
            foreach (SpriteRenderer r in haul.GetComponentsInChildren<SpriteRenderer>(true))
                if (r.name == "DeckPot") return r.transform;
            Assert.Fail("the pot aboard draws nothing");
            return null;
        }
        private Bounds FigureDrawnBounds()
        {
            bool any = false;
            Bounds b = default;
            foreach (Renderer r in _dory.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy) continue;
                bool his = r.transform.IsChildOf(_player) || HierarchyPath(r.transform).Contains("MeshCharacter");
                if (!his || !(r is SpriteRenderer || r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                if (r is SpriteRenderer s && (s.sprite == null || s.color.a <= 0f)) continue;
                if (r.name == "SpriteShadow" || r.name == "HHSilhouetteMask") continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            Assert.IsTrue(any, "no drawn figure aboard");
            return b;
        }

        private static string HierarchyPath(Transform t)
        {
            string p = t.name;
            for (Transform x = t.parent; x != null; x = x.parent) p = x.name + "/" + p;
            return p;
        }

        // ---- the pictures' own steps --------------------------------------------------------------

        private IEnumerator CastFromTheDeck(string name)
        {
            var input = Object.FindFirstObjectByType<DevFishingInput>();
            var fishing = Object.FindFirstObjectByType<FishingController>();
            if (fishing == null) { Say("no FishingController"); yield break; }
            if (input != null) input.enabled = false;
            Vector2 at = _player.position;
            for (int i = 0; i <= 20; i++)   // wind back to the south-west, then flick north-east
            {
                float k = i < 12 ? -1.5f * i / 12f : Mathf.Lerp(-1.5f, 3f, (i - 12) / 8f);
                fishing.Tick(1f / 60f, true, at + new Vector2(k, k), true);
                yield return null;
            }
            for (int i = 0; i < 90; i++) { fishing.Tick(1f / 60f, false, at, true); yield return null; }
            Say($"{name}: fishing phase {fishing.Phase}");
            yield return Shoot(name);
            if (input != null) input.enabled = true;
        }

        private IEnumerator HaulAPot(string name)
        {
            var service = Object.FindFirstObjectByType<PlacedTrapService>();
            var haul = Object.FindFirstObjectByType<TrapHaulController>();
            var trap = AssetDatabase.LoadAssetAtPath<TrapDef>("Assets/_Project/Data/Traps/LobsterTrap.asset");
            if (service == null || haul == null) { Say("no trap service or haul"); yield break; }
            PlacedTrap pot = service.PlaceTrap(trap, null, (Vector2)_player.position + new Vector2(1.2f, 1f), StPetersId);
            yield return Frames(10);
            bool began = haul.TryStartHaul();
            Say($"{name}: haul began {began}, pot {pot != null}");
            for (int i = 0; i < 12; i++) { haul.TickHaul(1f / 60f, true); yield return null; }
            yield return Shoot(name, 5);
            haul.CancelHaul();
            PotDeckWorkController deck = PotOnDeck(service, haul, pot);
            yield return Shoot(name + "-then-aboard", 5);
            deck.ClearPot();
            if (pot != null) service.RemoveTrap(pot);
            yield return Frames(5);
        }

        private IEnumerator RowAndShoot(string name)
        {
            var oars = _dory.GetComponent<DevBoatInput>();
            if (oars == null) yield break;
            for (int i = 0; i < 240; i++) { oars.DriveOars(1f, 1f, false); yield return null; }
            yield return Shoot(name, 0);
            for (int i = 0; i < 60; i++) { oars.DriveOars(0f, 0f, true); yield return null; }
        }

        private IEnumerator Shoot(string name, int settle = 90)
        {
            if (string.IsNullOrEmpty(_plates)) yield break;
            if (_cam == null)
            {
                foreach (CameraFollow f in Object.FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
                {
                    if (f == null || !f.isActiveAndEnabled || _resident.Contains(f.transform.root.gameObject)) continue;
                    _cam = f.GetComponent<Camera>();
                    break;
                }
                if (_cam == null) yield break;
                _rt = new RenderTexture(PlateWidth, PlateHeight, 24, RenderTextureFormat.ARGBHalf);
                _rt.Create();
            }
            _cam.targetTexture = _rt;
            yield return Frames(settle);   // the follow settles on the game's own framing
            _cam.Render();
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(PlateWidth, PlateHeight, TextureFormat.RGBAFloat, false, true);
            tex.ReadPixels(new Rect(0, 0, PlateWidth, PlateHeight), 0, 0);
            tex.Apply(false, false);
            RenderTexture.active = prev;
            Color[] px = tex.GetPixels();
            var bytes = new byte[px.Length * 4];
            for (int i = 0; i < px.Length; i++)
            {
                Color c = new Color(Mathf.Clamp01(px[i].r), Mathf.Clamp01(px[i].g), Mathf.Clamp01(px[i].b), 1f).gamma;
                bytes[i * 4] = (byte)Mathf.RoundToInt(c.r * 255f);
                bytes[i * 4 + 1] = (byte)Mathf.RoundToInt(c.g * 255f);
                bytes[i * 4 + 2] = (byte)Mathf.RoundToInt(c.b * 255f);
                bytes[i * 4 + 3] = 255;
            }
            var outTex = new Texture2D(PlateWidth, PlateHeight, TextureFormat.RGBA32, false);
            outTex.LoadRawTextureData(bytes);
            outTex.Apply();
            Directory.CreateDirectory(_plates);
            File.WriteAllBytes(Path.Combine(_plates, name + ".png"), outTex.EncodeToPNG());
            Object.Destroy(tex);
            Object.Destroy(outTex);
            Say($"[{name}] cam {Fmt(_cam.transform.position)} {_cam.orthographicSize * 2f:0.00} m tall; dory {Fmt(_dory.transform.position)} " +
                $"rise {_dory.GetComponent<HullTideRide>().ScreenRiseNow():0.00}; mode {_switcher.Mode}");
        }

        private void Say(string line)
        {
            _log.AppendLine(line);
            Debug.Log("[DorySeaLevel] " + line);
        }

        private static string Fmt(Vector3 v) => $"({v.x:0.00}, {v.y:0.00})";
    }
}
