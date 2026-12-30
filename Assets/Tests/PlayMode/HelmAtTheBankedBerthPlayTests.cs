using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// ⭐ <b>The owner's press, on the boat he was pressing it on.</b> (Playtest, St Peters,
    /// 2026-09-07: <i>"still when i mount it i cant operate them — i immediately jump ashore with a
    /// rope … its when i mount the dory and try to push e at the helm, im also close to the dock so i
    /// understand why it happens but this will be an everyday occurance when docking so we need a smooth
    /// solution"</i>.)
    ///
    /// <para><b>The berth is the point.</b> The starter dory lies alongside the pier's NORTH face on the
    /// pier's own axis — <see cref="StPetersBuilder.DoryMooredPos"/> at
    /// <see cref="StPetersBuilder.DoryMooredHeadingDegrees"/>, which is bow-WEST. Every defect here needed
    /// that heading: a helm spot measured in world axes lands abeam of a boat lying athwart the screen,
    /// and the press then falls through the deck ladder to a step-ashore that is perfectly available
    /// because she really is tied up to a wharf.</para>
    ///
    /// <para><b>Three presses, one boat</b>: at the tiller E takes the helm; on the deck facing the pier
    /// E steps her ashore with the line; on the deck facing away E does nothing and the line stays
    /// stowed. ⚠ The facing is injected, never acted out — a virtual keypress is undeliverable headless,
    /// and it is the FACING that is injectable, never the decision.</para>
    ///
    /// <para>⚠ This fixture builds its own world and loads no scene, so it never touches the player's
    /// savegame.</para>
    /// </summary>
    public class HelmAtTheBankedBerthPlayTests
    {
        private sealed class FixedTide : IEnvironmentService
        {
            public float Level;
            public int WorldSeed => 0;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double totalSeconds) => Level;
            public float WaterLevelAt(double totalSeconds) => Level;
        }

        private readonly List<Object> _spawned = new List<Object>();
        private ControlSwitcher _switcher;
        private BoatDeckDef _deck;
        private DeckWalkController _walk;

        private BoatController _boat;
        private BoatMooring _mooring;
        private GameObject _playerGo;
        private GameConfig _config;
        private WharfLadder _ladder;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            StandableSurfaces.Clear();
            InteractionGate.Reset();

            GameServices.Environment = new FixedTide { Level = StPetersBuilder.TideMean };

            var terrainGo = Spawn("TidalTerrain");
            var terrain = terrainGo.AddComponent<TidalTerrain>();
            StPetersBuilder.ConfigureTidalTerrain(terrain);
            GameServices.TidalTerrain = terrain;

            _config = ScriptableObject.CreateInstance<GameConfig>();
            _spawned.Add(_config);
            GameServices.Config = _config;

            _playerGo = Spawn("Player");
            _playerGo.AddComponent<SpriteRenderer>();
            var playerWalk = _playerGo.AddComponent<PlayerWalkController>();
            _walk = _playerGo.AddComponent<DeckWalkController>();
            _playerGo.AddComponent<DeckRiderVisual>();      // the shipping facing source, overridden below
            GameServices.PlayerTransform = _playerGo.transform;

            var boatGo = Spawn("Boat");
            boatGo.transform.position = StPetersBuilder.DoryMooredPos;
            boatGo.transform.rotation =
                Quaternion.Euler(0f, 0f, -StPetersBuilder.DoryMooredHeadingDegrees);
            _boat = boatGo.AddComponent<BoatController>();
            var input = boatGo.AddComponent<DevBoatInput>();

            // ⚠ RESOLVED, never added. BoatController carries [RequireComponent(typeof(BoatMooring))],
            // so adding the controller already put her rope on her. An AddComponent<BoatMooring>() here
            // makes a SECOND one — and `ControlSwitcher.Mooring` resolves with GetComponent, which
            // returns the FIRST. The switcher then hands the painter to a component the fixture is not
            // looking at, and the fixture asserts on one that can never leave Stowed: the "he is holding
            // her line" case fails, and — worse — the two "the line stayed stowed" cases PASS for no
            // reason at all. A duplicate component is a fixture that measures the wrong instance.
            BoatMooring[] ropes = boatGo.GetComponents<BoatMooring>();
            Assert.AreEqual(1, ropes.Length,
                "harness: she must carry exactly ONE BoatMooring — the one her controller requires");
            _mooring = ropes[0];

            var hull = ScriptableObject.CreateInstance<BoatHullDef>();
            hull.Id = "boat.dory";
            hull.LengthMeters = StPetersBuilder.DoryLengthMetres;
            hull.DraughtMeters = 0.3f;
            hull.CameraWorldHeightMeters = 14f;
            hull.Propulsion = PropulsionType.Oars;
            _spawned.Add(hull);
            _boat.SetHull(hull);
            _boat.enabled = false; input.enabled = false;

            // Her authored deck — the floor the fisher walks and the box the tiller sits abaft of.
            string path = "Assets/_Project/Data/Boats/Decks/DoryIso.asset";
            _deck = UnityEditor.AssetDatabase.LoadAssetAtPath<BoatDeckDef>(path);
            Assert.IsNotNull(_deck, $"the authored deck {path} must exist");
            Assert.IsTrue(_deck.HasHelmStation,
                "premise: since 2026-09-09 the dory publishes her own helm station (her after thwart). " +
                "Without it this fixture is measuring the shared tuned offset again and the case below " +
                "is not about her seat at all.");
            boatGo.AddComponent<BoatDeckAreas>().Configure(_deck);


            // The pier she is tied to, as a standable surface — this is what makes stepping ashore
            // available from her deck at all, and it is the whole reason the old press ended on the planks.
            var pier = Spawn("Wharf").AddComponent<StandablePlatform>();
            pier.Configure("wharf.st_peters", StPetersWharf.WholeFootprint() /* the scene's one floor: landing and extension */,
                           StPetersWharf.DeckElevationFrom(GameServices.TidalTerrain));
            AddThePiersLadder();

            // ⚠ The dock zone is the ARRIVAL's berth on the SOUTH face, far off — exactly as the region
            // authors it. Her step ashore is therefore the PLANKS probe, not the authored landing.
            var dockZone = Spawn("DockZone");
            dockZone.transform.position = StPetersBuilder.DockZonePos;
            var disembark = Spawn("Disembark");
            disembark.transform.position = StPetersBuilder.DisembarkPos;

            _switcher = Spawn("Switcher").AddComponent<ControlSwitcher>();
            _switcher.Configure(playerWalk, _boat, input, dockZone.transform,
                                StPetersBuilder.DockZoneRadius, disembark.transform);
        }

        [TearDown]
        public void TearDown()
        {
            StandableSurfaces.Clear();
            InteractionGate.Reset();
            GameServices.PlayerTransform = null;
            GameServices.Config = null;
            GameServices.Reset();
            foreach (var o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
        }

        // ---- the cases ---------------------------------------------------------------------------

        /// <summary>
        /// ⭐ <b>THE DEFECT, as he met it.</b> Aboard the banked dory, walk aft to her helm, press E
        /// once: she takes the HELM. Before the fix the helm spot lay 2.4 m away abeam of her, so this
        /// same press stepped the fisher onto the pier with the painter in his hand.
        ///
        /// <para>⚠ <b>Her helm MOVED on 2026-09-09, and this case moved with it.</b> It used to walk
        /// her to the after end of her floor — deck-frame <c>(0, −1.8)</c> — because with no published
        /// station she was steered from a tuned offset 2.02 m abaft amidships, astern of the floor
        /// entirely. The owner then ruled she <i>"sits at the helm with e"</i>, and her sidecar's
        /// <c>STATIONS[id=helm]</c> put that seat on her AFTER THWART, 0.72 m abaft amidships. The old
        /// spot is now 1.08 m of hull abaft her seat, which on this berth (she lies bow-west) is
        /// 1.10 drawn metres — outside a 0.9 m reach, and the press would have fallen through to a
        /// step-ashore, which is the very defect this case exists to catch. Walking her to the aft end
        /// of a box is not walking her to the helm; the helm is a published point, so walk to it.</para>
        /// </summary>
        [UnityTest]
        public IEnumerator AtHerTiller_OnTheBankedBerth_EPressTakesTheHelm()
        {
            yield return BoardHer();
            Assert.IsTrue(_switcher.CanStepAshore(),
                "premise: she IS alongside a wharf — that is what made the old press so easy to lose");

            yield return WalkToHerThwart();

            Assert.IsTrue(_switcher.WithinHelmReach(),
                "standing at her published helm station, the fisher is at the helm — the whole of " +
                "defect A is that this was false on every heading but north");


            Assert.IsTrue(_switcher.BeginInteract(), "E must do something");
            yield return SettleAnyMove();

            Assert.AreEqual(ControlMode.Aboard, _switcher.Mode, "he took the helm");
            Assert.AreEqual(MooringState.Stowed, _mooring.State,
                "…and no line went into his hand: the rope is stowed while anyone is aboard");
            Assert.IsTrue(_walk.transform == _playerGo.transform, "harness: it is the same fisher");
        }

        /// <summary>Facing the pier, the everyday docking press still puts him on the planks — with the
        /// line, which is correct and stays (<i>"tie up your boat so the sea doesn't take it"</i>).</summary>
        [UnityTest]
        public IEnumerator OnHerDeckFacingThePier_EPressStepsAshoreWithTheLine()
        {
            yield return BoardHer();
            FaceTheWharf();
            yield return null;

            AssertTheLadderServesThisExit();
            Assert.IsTrue(_switcher.BeginInteract(), "E must step him off");
            yield return SettleAnyMove();

            Assert.AreEqual(ControlMode.OnFoot, _switcher.Mode, "he is ashore");
            Assert.IsTrue(StPetersWharf.WholeFootprint().Contains((Vector2)_playerGo.transform.position),
                $"…on the planks (he is at {_playerGo.transform.position})");
            Assert.IsTrue(_mooring.IsHeld, "…holding her painter, which is the ruled behaviour");
        }

        /// <summary>
        /// ⭐ <b>Defect B.</b> The same fisher, on the same deck, turned AWAY from the planks: the press
        /// does not put him ashore and hands him no line. That is the whole of the owner's complaint —
        /// <i>"i immediately jump ashore with a rope"</i> — and it is what must stop happening.
        ///
        /// <para><b>What the press does instead is the RAIL</b>, and that is the ladder working rather
        /// than a gap in it (corrected after CI, 2026-09-07). A rung that stands down passes the press
        /// down the ladder; turned away from the planks he has declined them, and E then means what it
        /// has meant since the owner's 2026-09-02 ruling — one press onto the washboard, and the next
        /// one over the side if he is still looking at the sea. He can step straight back inboard. The
        /// one thing that cannot happen is the thing he complained about.</para>
        /// </summary>
        [UnityTest]
        public IEnumerator OnHerDeckFacingAwayFromThePlanks_EPressDoesNotPutHimAshore()
        {
            yield return BoardHer();
            FaceAwayFromTheWharf();
            yield return null;

            Assert.IsTrue(_switcher.CanStepAshore(), "the planks are still there");
            Assert.IsFalse(_switcher.FacesTheStepAshore(), "…but he is not looking at them");

            _switcher.BeginInteract();
            yield return SettleAnyMove();

            Assert.AreNotEqual(ControlMode.OnFoot, _switcher.Mode,
                "he was put ashore by a press he made looking away from the wharf — the defect");
            Assert.IsFalse(StPetersWharf.WholeFootprint().Contains((Vector2)_playerGo.transform.position),
                $"…he is standing on the planks at {_playerGo.transform.position}");
            Assert.AreEqual(MooringState.Stowed, _mooring.State,
                "and no line was handed over: the painter goes into his hand on a step ASHORE, and he " +
                "did not make one");
        }

        // ---- the rig -----------------------------------------------------------------------------

        private GameObject Spawn(string name)
        {
            var go = new GameObject(name);
            _spawned.Add(go);
            return go;
        }

        private sealed class Purse : IWallet
        {
            public int Money { get; private set; }
            public void Add(int amount) => Money += amount;
            public bool TrySpend(int amount)
            {
                if (amount > Money) return false;
                Money -= amount;
                return true;
            }
        }

        [UnityTest]
        public IEnumerator BuyPunt_BoardAtLadder_SetDownBucket_TakeHelmAndMakeFast()
        {
            var root = _boat.gameObject;
            var fleet = root.AddComponent<OwnedFleet>();
            var hold = root.AddComponent<ShipHold>();
            var basic = UnityEditor.AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/Punt.asset");
            fleet.Configure(new[] { _boat.Hull, basic }, _boat, hold, root.AddComponent<SpriteRenderer>());
            yield return null;
            var offer = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Economy.ShipwrightOffer>(
                "Assets/_Project/Data/Resources/Catalog/Shipwright/PuntUpgradedOffer.asset");
            var counter = Spawn("Counter");
            counter.SetActive(false);
            var yard = counter.AddComponent<HiddenHarbours.Economy.Shipwright>();
            var purse = new Purse();
            Assert.False(yard.TryBuy(offer, purse));
            Assert.AreEqual("boat.dory", _boat.Hull.Id);
            purse.Add(offer.Price);
            Assert.True(yard.TryBuy(offer, purse));
            Assert.Zero(purse.Money);
            Assert.AreEqual(offer.BoatId, _boat.Hull.Id);
            Assert.AreSame(_boat.Hull, hold.Hull);
            yield return CheckAlongside();
        }

        [UnityTest]
        public IEnumerator WorkingBoat_ClimbAboardAndReturnToTheWharf(
            [Values("MusselBoat", "LobsterCarrier")] string boatName, [Values(-1, 0, 1)] int tide)
        {
            ((FixedTide)GameServices.Environment).Level = StPetersBuilder.TideMean + tide * StPetersBuilder.TideAmplitude;
            var hull = UnityEditor.AssetDatabase.LoadAssetAtPath<BoatHullDef>($"Assets/_Project/Data/Boats/{boatName}.asset");
            var root = _boat.gameObject;
            _boat.SetHull(hull);
            BoatHullSkinner.ApplyHull(root, root.AddComponent<SpriteRenderer>(), hull, _boat);
            _deck = hull.Visual.Deck;
            yield return null;
            // The ladder meets the open waist, beside the wheelhouse.
            root.transform.position = _ladder.transform.position + Vector3.down *
                (hull.Visual.HullMesh.WatertightHalfBeamMeters + StPetersBuilder.AlongsideFenderGapMetres);
            _playerGo.transform.position = _ladder.transform.position;
            yield return null;
            Assert.IsTrue(_switcher.BeginInteract(), "board");
            yield return SettleAnyMove();
            Assert.AreEqual(ControlMode.OnDeck, _switcher.Mode);
            FaceTheWharf();
            yield return null;
            Assert.IsTrue(_switcher.BeginInteract(), "return");
            yield return SettleAnyMove();
            Assert.AreEqual(ControlMode.OnFoot, _switcher.Mode);
            Assert.IsTrue(StPetersWharf.WholeFootprint().Contains(_playerGo.transform.position));
            Assert.IsTrue(_mooring.IsHeld);
        }

        private static readonly string[] OtherHullFiles = { "Dory", "DoryOutboard", "Punt" };

        [UnityTest]
        public IEnumerator RegisteredBoat_AtTheWharf([ValueSource(nameof(OtherHullFiles))] string file)
        {
            var hull = UnityEditor.AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/" + file + ".asset");
            _boat.SetHull(hull);
            BoatHullSkinner.ApplyHull(_boat.gameObject, _boat.gameObject.AddComponent<SpriteRenderer>(), hull, _boat);
            yield return CheckAlongside();
        }

        private IEnumerator CheckAlongside()
        {
            var root = _boat.gameObject;
            _deck = _boat.Hull.Visual.Deck;
            yield return null;
            // The ladder hangs from the south face. The banked starter lies across the pier on the north.
            root.transform.position = _ladder.transform.position + Vector3.down *
                (_boat.Hull.Visual.HullMesh.WatertightHalfBeamMeters + StPetersBuilder.AlongsideFenderGapMetres);
            _playerGo.transform.position = _ladder.transform.position;
            yield return null;
            Assert.True(_switcher.BeginInteract(), "board from the wharf ladder");
            Assert.True(_switcher.IsLadderBoarding);
            yield return SettleAnyMove();
            Assert.AreEqual(ControlMode.OnDeck, _switcher.Mode);
            var pail = Spawn("Bucket");
            var bucket = pail.AddComponent<CarriableBucket>();
            bucket.Configure(20, pail.AddComponent<SpriteRenderer>(), "container.bucket#punt");
            var host = root.GetComponent<DeckSetDownHost>();
            var clear = new Vector2(0f, 1f);
            Assert.AreEqual(DeckSetDownRefusal.None, host.TryPlace(bucket,
                new Vector3(clear.x, clear.y, _deck.HeightAt(0, clear)), 0f, null));
            yield return WalkToHerThwart();
            FaceAwayFromTheWharf();
            Assert.True(_switcher.TakesTheHelmOnThisPress());
            Assert.True(_switcher.BeginInteract());
            yield return SettleAnyMove();
            Assert.AreEqual(ControlMode.Aboard, _switcher.Mode);
            Assert.True(host.Holds(bucket));
            var bollard = Spawn("Bollard").AddComponent<ShoreCleat>();
            bollard.transform.position = _ladder.transform.position;
            bollard.Configure("shore.pier", _ladder.TopElevationMeters);
            var cleats = root.GetComponent<BoatCleats>().Published;
            Assert.True(_mooring.MakeFast(cleats[0], bollard, _mooring.RopeLength));
            Assert.True(_mooring.IsMadeFast);
            Assert.True(_mooring.CastOff());
        }

        /// <summary>Put him aboard the way the shipping verb does, from alongside her.</summary>
        private IEnumerator BoardHer()
        {
            _playerGo.transform.position = _boat.transform.position;
            yield return null;
            Assert.IsTrue(_switcher.BeginInteract(), "he must be able to board from alongside");
            yield return SettleAnyMove();
            Assert.AreEqual(ControlMode.OnDeck, _switcher.Mode, "premise: he is on deck");
        }

        /// <summary>
        /// Walk him aft to HER AFTER THWART — the seat her rig publishes, read off her own deck asset.
        /// Placed in the DECK frame, which is the frame a walk actually happens in; the projection to
        /// screen is the hull's.
        ///
        /// <para><b>⚠ And then check he is standing where the fixture thinks he is.</b> The walk clamps
        /// to her floor polygons every tick, so a seat that fell outside them would be silently dragged
        /// inboard and the reach assertion below would be measuring a spot nobody asked for. Her floor
        /// is 0.45 m wide amidships and tapers to 0.14 m at the ends, so this is not a formality.</para>
        /// </summary>
        private IEnumerator WalkToHerThwart()
        {
            Vector3 station = _deck.HelmStationLocalMeters;
            var seat = new Vector2(station.x, station.y);

            Assert.IsTrue(_walk.TryDeckBox(_boat.transform, out Vector2 centre, out Vector2 half),
                          "harness: her walkable box");
            Assert.Less(Mathf.Abs(seat.y - centre.y), half.y,
                $"harness: her helm station {seat} is outside the floor she can walk (centre {centre}, " +
                $"half {half}) — he cannot stand at a seat that is not on her deck");

            _walk.SnapToDeckLocal(seat);
            yield return null;

            Assert.AreEqual(seat.x, _walk.DeckLocalPosition.x, 0.05f,
                $"harness: the deck clamp moved him abeam of her seat (he is at {_walk.DeckLocalPosition})");
            Assert.AreEqual(seat.y, _walk.DeckLocalPosition.y, 0.05f,
                $"harness: the deck clamp moved him along her keel (he is at {_walk.DeckLocalPosition})");
        }


        private void AddThePiersLadder()
        {
            var go = Spawn("Ladder_0");
            go.SetActive(false);
            go.transform.position = StPetersWharf.PlayerLadderPosition();   // the ladder nearest her berth off the extension head
            _ladder = go.AddComponent<WharfLadder>();
            _ladder.Configure("wharf.st_peters.ladder_0", StPetersWharf.DeckElevationFrom(GameServices.TidalTerrain),
                StPetersWharf.MooringFaceHeadingDegrees, LadderBoardingMath.RigRungMetres,
                LadderBoardingMath.RigStandoffMetres);
            go.SetActive(true); // the configured component publishes itself through OnEnable
        }

        private void AssertTheLadderServesThisExit()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            object[] shore = { Vector3.zero };
            Assert.IsTrue((bool)typeof(ControlSwitcher).GetMethod("TryShoreLanding", flags).Invoke(_switcher, shore));
            float deck = (float)typeof(ControlSwitcher).GetMethod("BoatDeckElevationNow", flags).Invoke(_switcher, null);
            Vector2 point = (Vector3)shore[0];
            float gap = _ladder.TopElevationMeters - deck;
            var settings = GameServices.LadderBoarding;
            Debug.Log($"[Ruling22 Helm] gap={gap:R} clamp={settings.BoardClampMetres:R} shore={point} " +
                $"ladder={_ladder.WorldPosition} distance={Vector2.Distance(point, _ladder.WorldPosition):R} " +
                $"reach={settings.LadderReachMetres:R}");
            Assert.Greater(gap, settings.BoardClampMetres, "the retired step fixture must really exceed the clamp");
            Assert.IsTrue(BoardingLadders.TryFindNearestNow(point, settings.LadderReachMetres, out var found),
                "the game's ladder must serve the fixture's actual shore point");
            Assert.AreSame(_ladder, found);
        }

        private IEnumerator SettleAnyMove()
        {
            // The move's climb duration follows the configured gap, rungs and loop seconds.
            while (_switcher.IsBoardingMove) yield return null;
            yield return null;
        }

        /// <summary>Point his drawn figure at the pier. The bearing is read off the geometry rather
        /// than written down — a literal here would stop being true the day the berth moved.</summary>
        private void FaceTheWharf() => FaceCompass(CompassToTheWharf());

        private void FaceAwayFromTheWharf() => FaceCompass(CompassToTheWharf() + 180f);

        /// <summary>
        /// The bearing to the NEAREST PLANK — the point on the wharf's deck closest to where he stands.
        ///
        /// <para>⚠ This read <c>deck.center</c> until CI reddened it, and the failure is worth keeping
        /// written down: this pier is 31 m long and she lies at its HEAD, so its centre is 15 m west of
        /// her. Facing the middle of a wharf you are moored at the end of is a bearing <b>73° off</b> the
        /// planks beside you — outside a 120° cone, and the fixture then reported the production rule as
        /// broken when what was broken was where the fixture was looking. A pier is not a point.</para>
        /// </summary>
        private float CompassToTheWharf()
        {
            Rect deck = StPetersWharf.WholeFootprint();
            Vector2 here = _playerGo.transform.position;
            var nearest = new Vector2(Mathf.Clamp(here.x, deck.xMin, deck.xMax),
                                      Mathf.Clamp(here.y, deck.yMin, deck.yMax));
            Vector2 toPlanks = nearest - here;
            return Mathf.Atan2(toPlanks.x, toPlanks.y) * Mathf.Rad2Deg;
        }

        /// <summary>Inject the deck bearing that DRAWS along a compass heading on this hull — the
        /// composition <see cref="DeckRiderFacingMath"/> owns, inverted, so the fixture can speak in the
        /// bearings a player would recognise on screen.</summary>
        private void FaceCompass(float compassDegrees)
        {
            float hull = DeckWalkController.DrawnHeadingDegreesOf(_boat.transform);
            float deckBearing = DeckRiderFacingMath.DeckBearingFor(compassDegrees, hull);
            _switcher.ConfigureDeckFacing(() => deckBearing);
        }
    }
}
