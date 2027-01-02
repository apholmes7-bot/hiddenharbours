using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// A hand signed on to a skipper's pot boat rides her day: on the real NMC Def and the real owner's hull over
    /// a flat deep bed, he steps aboard at the berth, goes out with her when she casts off, stays on her deck
    /// (and can walk it) at a pot, cannot step off at sea, and steps onto the top of her ladder once she is home.
    /// Her track is the clock's the whole time: the hull is where <see cref="NpcPotDay.PoseAt"/> says with him
    /// aboard exactly as without him.
    /// </summary>
    [CheckPlayModeState]
    public class NpcPotCrewRidePlayTests
    {
        const string DefPath = "Assets/_Project/Data/Traps/NmcDoironYvettePotDay.asset";
        const string OwnersFolder = "Assets/_Project/Data/Boats/Owners";
        const string PlayerId = "player.test";
        const float BedElevation = -6f;
        const double Day = GameConfig.DefaultSecondsPerDay;
        const int WorkedDay = 2;
        const float OnDeckSlackMetres = 0.02f;
        const float DrawnLiftSlackMetres = 1f;   // a deck point is drawn lifted by its height above the keel
        // No ladder stands in this fixture, so he hops the whole way from the wharf's top to her deck: some five
        // seconds, now that she lies at the wall as it is drawn.
        const float StepTimeoutSeconds = 7f;

        sealed class Sea : IEnvironmentService
        {
            public float Level;
            public Vector2 Wind;
            public int WorldSeed => 4242;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => Wind == Vector2.zero ? default : new EnvironmentSample(Wind, Vector2.zero, Level, SeaState.Gale, 1f);
            public float TideHeightAt(double totalSeconds) => Level;
            public float WaterLevelAt(double totalSeconds) => Level;
        }

        sealed class SetClock : IGameClock
        {
            public double T;
            public double TotalSeconds => T;
            public GameTime Now => new GameTime(T);
            public bool IsPaused { get; set; } = true;
            public float TimeScale { get; set; }
            public int DayIndex => (int)System.Math.Floor(T / Day);
            public Season Season => Season.EarlySpring;
            public int Year => 1;
            public int DayOfSeason => 1;
            public Weekday Weekday => Weekday.Monday;
            public bool IsMarketDay => false;
            public float DayFraction => (float)((T / Day) % 1.0);
            public float HourOfDay => DayFraction * 24f;
            public void SeekTo(double totalSeconds) => T = totalSeconds;
        }

        sealed class FlatBed : ITidalTerrain
        {
            public float ElevationAt(Vector2 worldPos) => BedElevation;
        }

        readonly List<Object> _spawned = new();
        SetClock _clock;
        NpcPotDayDef _def;
        BoatOwnerDef _owner;
        MooredBoat _hull;
        NpcPotBoats _boats;
        NpcPotCrewRide _ride;
        NpcPotDay _today;
        Transform _player;
        Rigidbody2D _body;
        bool _autoBindWas;
        readonly List<string> _lines = new();
        void OnSpeech(AmbientSpeechRequested e) => _lines.Add(e.Line);

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            Boarding.Reset();
            _lines.Clear();
            EventBus.Subscribe<AmbientSpeechRequested>(OnSpeech);
            _clock = new SetClock { T = WorkedDay * Day + 5.0 };
            GameServices.Environment = new Sea();
            GameServices.Clock = _clock;
            GameServices.TidalTerrain = new FlatBed();

            _autoBindWas = NpcPotBoats.AutoBind;
            NpcPotBoats.AutoBind = false;

#if UNITY_EDITOR
            _def = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(DefPath);
            Assert.IsNotNull(_def, DefPath);
            foreach (string guid in AssetDatabase.FindAssets("t:BoatOwnerDef", new[] { OwnersFolder }))
            {
                var o = AssetDatabase.LoadAssetAtPath<BoatOwnerDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (o != null && o.Id == _def.OwnerId) _owner = o;
            }
            Assert.IsNotNull(_owner, _def.OwnerId);

            var go = new GameObject($"Moored_{_owner.Id}");
            go.SetActive(false);
            _spawned.Add(go);
            go.transform.position = new Vector3(_def.BerthPosition.x, _def.BerthPosition.y, 0f);
            _hull = go.AddComponent<MooredBoat>();
            _hull.Configure(_owner, _def.BerthHeadingDegrees);
            go.SetActive(true);
            BoatVoyageRegistration.RegisterOwner(_owner);

            foreach (string guid in AssetDatabase.FindAssets("t:FishSpeciesDef", new[] { "Assets/_Project/Data/Fish" }))
            {
                var fish = AssetDatabase.LoadAssetAtPath<FishSpeciesDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (fish != null) FishSpeciesRegistry.Register(fish);
            }
#else
            Assert.Ignore("Needs the AssetDatabase: this drives the real committed Def and owner.");
#endif

            _boats = NpcPotBoats.Instance;
            if (_boats == null)
            {
                var host = new GameObject("[NpcPotBoats] (test)");
                _spawned.Add(host);
                _boats = host.AddComponent<NpcPotBoats>();
            }
            _ride = _boats.GetComponent<NpcPotCrewRide>();
            Assert.IsNotNull(_ride, "the presenter installs the rider beside itself");
            _ride.ConfigureActingPlayer(PlayerId);
            _ride.ConfigureWalkInput(new HeldDeckIntents());   // no device: the test walks him

            var player = new GameObject("Player (test)");
            _spawned.Add(player);
            _body = player.AddComponent<Rigidbody2D>();
            _body.bodyType = RigidbodyType2D.Kinematic;
            _body.gravityScale = 0f;
            _player = player.transform;
            Vector2 wharf = _def.LandingRoute[0];
            _player.position = new Vector3(wharf.x, wharf.y, 0f);
            GameServices.PlayerTransform = _player;

            _today = NpcPotDay.Build(_def, 4242, WorkedDay, Day);
        }

        [TearDown]
        public void TearDown()
        {
            if (_ride != null) { _ride.ConfigureActingPlayer(null); _ride.ConfigureWalkInput(null); }
            if (_boats != null && _def != null) _boats.Unbind(_def.Id);
            foreach (var o in _spawned)
                if (o != null) Object.Destroy(o);
            _spawned.Clear();
            NpcPotBoats.AutoBind = _autoBindWas;
            EventBus.Unsubscribe<AmbientSpeechRequested>(OnSpeech);
            Boarding.Reset();
            GameServices.Reset();
        }

        IEnumerator At(double clockSeconds)
        {
            _clock.T = clockSeconds;
            float until = Time.unscaledTime + 0.3f;
            while (Time.unscaledTime < until) yield return null;
            yield return null;
            yield return null;
        }

        IEnumerator Until(System.Func<bool> done, string what, float within = StepTimeoutSeconds)
        {
            // NpcPotCrewRide advances in Update by deltaTime. A stalled frame spends only
            // maximumDeltaTime of this budget, just as it does of the hop.
            double until = Time.timeAsDouble + within;
            while (!done() && Time.timeAsDouble < until)
            {
                Assert.That(Time.timeScale, Is.EqualTo(1f), "the crew hop needs a running simulation");
                yield return null;
            }
            Assert.IsTrue(done(), what);
        }

        Vector2 Hull => _hull.transform.position;

        BoatDeckDef Deck => BoatDeckAreas.Resolve(_hull.gameObject);

        /// <summary>The hull is skinned in Start; a bare fixture with no rig still gets her measured deck.</summary>
        void EnsureDeck()
        {
            if (Deck == null && _owner.Boat != null && _owner.Boat.Visual != null && _owner.Boat.Visual.Deck != null)
                BoatDeckAreas.Write(_hull.gameObject, _owner.Boat.Visual.Deck);
            Assert.IsNotNull(Deck, "her hull has a measured deck");
            Assert.IsTrue(Deck.HasWalkableDeck(), "her deck is walkable");
        }

        void AssertOnHerDeck(string when)
        {
            Assert.IsTrue(_ride.IsAboard, $"{when}: he is aboard");
            Vector2 local = _ride.DeckLocalPosition;
            int hint = -1;
            Vector2 clamped = Deck.ClampToWalkable(local, ref hint, out _);
            Assert.That((clamped - local).magnitude, Is.LessThan(OnDeckSlackMetres),
                        $"{when}: he stands on her walkable deck (local {local})");
            float half = _owner.Boat.LengthMeters * 0.5f + DrawnLiftSlackMetres;
            Assert.That(((Vector2)_player.position - Hull).magnitude, Is.LessThan(half),
                        $"{when}: he is drawn on her, not beside her");
        }

        void AssertOnHerTrack(double t, string when)
        {
            NpcPotBoatPose pose = _today.PoseAt(t);
            Assert.That((Hull - pose.Position).magnitude, Is.LessThan(0.01f),
                        $"{when}: the hull is where her day puts her, with him aboard");
        }

        IInteractable Offer(string id)
        {
            IReadOnlyList<IInteractable> all = Interactables.Active;
            for (int i = 0; i < all.Count; i++) if (all[i].Id == id) return all[i];
            return null;
        }

        /// <summary>A gale over her berth, with the clock running, till she has been thrown and swung by it.</summary>
        IEnumerator BlowTillSheIsThrown(MooredTug tug)
        {
            ((Sea)GameServices.Environment).Wind = new Vector2(11f, -11f);
            _clock.IsPaused = false;
            yield return Until(() => tug.Offset.magnitude > 0.12f && Mathf.Abs(tug.YawDegrees) > 0.8f, "the gale throws her at her line", 20f);
        }

        [UnityTest]
        public IEnumerator InAGale_SheLiesStillUnderHim_AndStirsAgainWhenHeHasGone()
        {
            _boats.Unbind(_def.Id);
            Assert.IsTrue(_boats.TryBind(_def, _hull));
            double berth = _today.DayStartSeconds + 5.0;
            yield return At(berth);
            EnsureDeck();
            Assert.IsTrue(GameServices.CrewAboard.SignOnPlayer(_def.OwnerId, PlayerId).Allowed);
            yield return At(berth);
            var tug = _hull.GetComponent<MooredTug>();
            yield return BlowTillSheIsThrown(tug);

            Assert.IsTrue(_ride.TryBoard(_def.Id));
            yield return Until(() => _ride.IsAboard, "the hop aboard lands");
            yield return Wait(0.3f);
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                Assert.AreEqual(0f, tug.Offset.magnitude, 1e-5f, "she slides about under his feet");
                Assert.AreEqual(0f, tug.YawDegrees, 1e-5f, "she swings under his feet");
                yield return null;
            }

            Assert.IsTrue(_ride.TryStepAshore());
            yield return Until(() => !_ride.IsRiding, "the hop ashore lands");
            yield return BlowTillSheIsThrown(tug);
        }

        [UnityTest]
        public IEnumerator InAGale_WhatIsDrawnOnHerDeck_TurnsWithHerPicture()
        {
            _boats.Unbind(_def.Id);
            Assert.IsTrue(_boats.TryBind(_def, _hull));
            yield return At(_today.DayStartSeconds + 5.0);
            EnsureDeck();
            var tug = _hull.GetComponent<MooredTug>();
            yield return BlowTillSheIsThrown(tug);
            _clock.IsPaused = true;   // as she is thrown, she holds
            yield return null;
            yield return null;
            var drawn = _hull.GetComponentInChildren<HiddenHarbours.Art.IsoFacetHullRenderer>();
            Assert.IsNotNull(drawn, "harness: a mesh hull");
            Assert.Greater(Mathf.Abs(tug.YawDegrees), 0.5f, "control: her head is off");
            NpcPotDeck deck = _boats.DeckOf(_def.Id);
            for (int g = 0; g < deck.GradeCount; g++)
            {
                Vector2 at = deck.CrateDeckMeters(g);
                int hint = 0;
                Vector2 on = Deck.ClampToWalkable(at, ref hint, out float height);
                Vector2 picture = drawn.PosedMesh.TransformPoint(new Vector3(on.x, on.y, height));
                Assert.Less(Vector2.Distance(deck.DrawnStandFeet(at), picture), 0.02f, $"where a man stands by crate {g} slides on her deck");
            }
        }

        IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        [UnityTest]
        public IEnumerator SignedOnAndAboard_HeGoesOutWithHer_StaysOnDeckAtAPot_AndStepsOffAtTheWharf()
        {
            _boats.Unbind(_def.Id);   // an earlier class's binding may outlive its scene until the next slow tick
            Assert.IsTrue(_boats.TryBind(_def, _hull));
            double berth = _today.DayStartSeconds + 5.0;
            Assume.That(berth, Is.LessThan(_today.DepartSeconds));
            yield return At(berth);
            EnsureDeck();

            Assert.IsFalse(_ride.CanBoard(_def.Id), "not signed on: no step aboard");
            VoyageVerdict verdict = GameServices.CrewAboard.SignOnPlayer(_def.OwnerId, PlayerId);
            Assert.IsTrue(verdict.Allowed, $"sign on refused: {verdict.Reason} {verdict.Detail}");
            yield return At(berth);   // a slow tick: the offer is synced

            IInteractable offer = Offer(NpcPotCrewRide.StepAboardIdPrefix + _def.Id);
            Assert.IsNotNull(offer, "a step-aboard offer stands on her");
            Assert.IsTrue(offer.IsAvailable, "and is open to a signed-on hand at her berth");
            Assert.That(Vector2.Distance(offer.WorldPosition, _player.position), Is.LessThanOrEqualTo(offer.ReachMeters),
                        "and reaches the top of her ladder");

            offer.Interact(default);
            Assert.IsTrue(_ride.IsRiding);
            yield return Until(() => _ride.IsAboard, "the hop aboard lands");
            AssertOnHerDeck("at the berth before she leaves");
            Assert.IsFalse(_body.simulated, "his body is held while he is carried");
            Assert.IsTrue(_ride.CanStepAshore, "at her berth he may still step back off");

            double passage = _today.DepartSeconds + 30.0;
            yield return At(passage);
            Assert.That(_today.PoseAt(passage).Stage, Is.EqualTo(NpcPotBoatStage.PassageOut));
            AssertOnHerTrack(passage, "on passage");
            Assert.That((Hull - _def.BerthPosition).magnitude, Is.GreaterThan(10f), "she has left the wharf");
            AssertOnHerDeck("on passage");
            Assert.IsFalse(_ride.CanStepAshore, "no stepping off under way");
            Assert.IsFalse(_ride.TryStepAshore());

            double hauling = _today.HaulStart[0] + 1.0;
            yield return At(hauling);
            Assert.That(_today.PoseAt(hauling).Stage, Is.EqualTo(NpcPotBoatStage.Hauling));
            AssertOnHerTrack(hauling, "at the first pot");
            AssertOnHerDeck("at the first pot");
            Vector2 before = _ride.DeckLocalPosition;
            for (int i = 0; i < 20; i++) _ride.WalkTheDeck(Vector2.right, 0.1f);
            for (int i = 0; i < 40; i++) _ride.WalkTheDeck(Vector2.up, 0.1f);   // into her rail and held there
            yield return null;
            yield return null;
            Assert.That((_ride.DeckLocalPosition - before).magnitude, Is.GreaterThan(0.1f), "he can walk her deck");
            AssertOnHerDeck("after walking into her rail at the pot");
            AssertOnHerTrack(hauling, "after he walked");
            Assert.IsFalse(_ride.TryStepAshore(), "no stepping off at a pot");

            double home = _today.ReturnSeconds + 5.0;
            yield return At(home);
            Assert.That(_today.PoseAt(home).Stage, Is.EqualTo(NpcPotBoatStage.AtBerth));
            Assert.That((Hull - _def.BerthPosition).magnitude, Is.LessThan(0.01f), "she is home");
            AssertOnHerDeck("home at the berth");
            Assert.IsNotNull(Offer(NpcPotCrewRide.StepAshoreId), "a step-ashore offer goes with him");
            Assert.IsTrue(_ride.CanStepAshore, "at her berth he may step off");
            Assert.IsTrue(_ride.TryStepAshore());
            yield return Until(() => !_ride.IsRiding, "the hop ashore lands");
            Assert.That(((Vector2)_player.position - _def.LandingRoute[0]).magnitude, Is.LessThan(0.01f),
                        "he lands on the top of her ladder");
            Assert.IsTrue(_body.simulated, "his body is his own again");
        }

        /// <summary>His rig as a region's stand-in builds it: a body sprite, then the real player's deck rider
        /// added by <see cref="HiddenHarbours.Player.DeckRiderVisual.EnsureOn"/>.</summary>
        HiddenHarbours.Player.DeckRiderVisual DressThePlayer(out SpriteRenderer body)
        {
            var tex = new Texture2D(8, 16) { filterMode = FilterMode.Point };
            _spawned.Add(tex);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, 8, 16), new Vector2(0.5f, 0f), 32f);
            _spawned.Add(sprite);
            body = _player.gameObject.AddComponent<SpriteRenderer>();
            body.sprite = sprite;
            body.sortingOrder = 10;   // the stand-in rig's fixed order, far under any hull
            return HiddenHarbours.Player.DeckRiderVisual.EnsureOn(_player.gameObject);
        }

        void AssertHeIsDrawnOnHer(HiddenHarbours.Player.DeckRiderVisual rider, SpriteRenderer body, string when)
        {
            var drawn = rider.RiderTransform.GetComponent<SpriteRenderer>();
            var group = _hull.GetComponent<UnityEngine.Rendering.SortingGroup>();
            Assert.IsNotNull(group, $"{when}: her hull sorts as one group");
            Assert.IsTrue(rider.IsCarried && rider.IsDrawing, $"{when}: his rider draws him");
            Assert.IsTrue(drawn.enabled && drawn.gameObject.activeInHierarchy, $"{when}: a renderer for his body is on");
            Assert.AreSame(body.sprite, drawn.sprite, $"{when}: it carries his own cell");
            Assert.IsFalse(body.enabled, $"{when}: one figure, not two");
            Assert.AreEqual(group.sortingLayerID, drawn.sortingLayerID, $"{when}: on her sorting layer");
            Assert.Greater(drawn.sortingOrder, group.sortingOrder, $"{when}: drawn over her deck and cockpit sole");
            // Under her house where it stands between him and the camera: her own geometry, per pixel. The hull
            // holds his slot at his feet and hands back a non-empty fore-id range his shader discards against.
            Assert.GreaterOrEqual(rider.DeckOccupantSlot, 0, $"{when}: her hull holds a deck slot for him");
            Assert.Greater(rider.DeckOccluderId, 0f, $"{when}: her nearer geometry has an id to hide him behind");
            Assert.GreaterOrEqual(rider.DeckOccluderIdTop, rider.DeckOccluderId, $"{when}: a non-empty hiding range");
            Vector3 stand = rider.DeckStandRigLocal;
            Vector2 deck = _ride.DeckLocalPosition;
            Assert.That(Vector2.Distance(new Vector2(stand.x, stand.y), deck), Is.LessThan(OnDeckSlackMetres),
                        $"{when}: his slot is where he stands");
        }

        [UnityTest]
        public IEnumerator Riding_HeIsDrawnOverHerDeck_AndHiddenByHerHouse_OnPassageAndAtAPot()
        {
            HiddenHarbours.Player.DeckRiderVisual rider = DressThePlayer(out SpriteRenderer body);
            _boats.Unbind(_def.Id);
            Assert.IsTrue(_boats.TryBind(_def, _hull));
            double berth = _today.DayStartSeconds + 5.0;
            yield return At(berth);
            EnsureDeck();
            Assert.IsTrue(GameServices.CrewAboard.SignOnPlayer(_def.OwnerId, PlayerId).Allowed);
            Assert.IsTrue(body.enabled && !rider.IsDrawing, "ashore his body draws and the rider is dark");

            Assert.IsTrue(_ride.TryBoard(_def.Id));
            yield return Until(() => _ride.IsAboard, "the hop aboard lands");
            yield return null;
            AssertHeIsDrawnOnHer(rider, body, "at the berth");

            double passage = _today.DepartSeconds + 30.0;
            yield return At(passage);
            AssertHeIsDrawnOnHer(rider, body, "on passage");

            int midPot = _today.PotCount / 2;
            double hauling = (_today.HaulStart[midPot] + _today.HaulEnd[midPot]) * 0.5;
            yield return At(hauling);
            Assert.That(_today.PoseAt(hauling).Stage, Is.EqualTo(NpcPotBoatStage.Hauling));
            AssertHeIsDrawnOnHer(rider, body, "at a hauling stop");
            for (int i = 0; i < 30; i++) _ride.WalkTheDeck(Vector2.up, 0.1f);   // forward, toward her house
            yield return null;
            yield return null;
            AssertHeIsDrawnOnHer(rider, body, "after walking forward to her house");

            yield return At(_today.ReturnSeconds + 5.0);
            Assert.IsTrue(_ride.TryStepAshore());
            yield return Until(() => !_ride.IsRiding, "the hop ashore lands");
            yield return null;
            Assert.IsFalse(rider.IsCarried || rider.IsDrawing, "set down: the rider is dark");
            Assert.IsTrue(body.enabled, "and his body draws again");
            Assert.AreEqual(-1, rider.DeckOccupantSlot, "and her deck slot is given back");
        }

        [UnityTest]
        public IEnumerator AStranger_IsToldOnce_AndStaysOnTheWharf()
        {
            Begin();
            yield return At(_today.DayStartSeconds + 5.0);
            IInteractable offer = Offer(NpcPotCrewRide.StepAboardIdPrefix + _def.Id);
            Assert.IsTrue(offer.IsAvailable, "he can ask");
            Assert.AreEqual(InteractPriority.LastResort, offer.Priority, "and it takes no press from anything else");
            offer.Interact(default);
            offer.Interact(default);
            yield return null;
            Assert.IsFalse(_ride.IsRiding);
            CollectionAssert.AreEqual(new[] { Boarding.Rules.NotFriends }, _lines, "one line, once");
        }

        [UnityTest]
        public IEnumerator AVisitor_IsTold_WalkedAshoreBeforeSheLeaves_AndSheLeavesOnTime()
        {
            yield return VisitHer();
            double minute = Day / 1440.0;
            yield return At(_today.DepartSeconds - 31.0 * minute);
            CollectionAssert.IsEmpty(_lines, "not yet");
            yield return At(_today.DepartSeconds - 29.0 * minute);
            CollectionAssert.AreEqual(new[] { Boarding.Rules.HopOff }, _lines);
            Assert.IsTrue(_ride.IsAboard && _ride.CanStepAshore, "he may still go himself");

            int called = 0, cuts = 0;
            System.Action<CalledAshore> onCall = _ => called++;
            System.Action<PlaceCut> onCut = _ => cuts++;
            EventBus.Subscribe(onCall);
            EventBus.Subscribe(onCut);
            _clock.T = _today.DepartSeconds - 9.9 * minute;
            yield return Until(() => !_ride.IsRiding, "he is walked ashore");
            EventBus.Unsubscribe(onCall);
            EventBus.Unsubscribe(onCut);
            Assert.AreEqual(1, called, "his line comes in and his talk closes, once");
            Assert.AreEqual(_hasGoodLanding ? 0 : 1, cuts);
            AssertOnTheWharf();

            double passage = _today.DepartSeconds + 30.0;
            yield return At(passage);
            AssertOnHerTrack(passage, "as if he had never been aboard");
            Assert.IsFalse(_ride.IsRiding);
            Assert.AreEqual(1, _lines.Count, "said once");
        }

        [UnityTest]
        public IEnumerator AVisitor_OverASkippedMorning_StandsOnTheWharf_AndNotAtSea()
        {
            yield return VisitHer();
            int cuts = 0;
            System.Action<PlaceCut> onCut = _ => cuts++;
            EventBus.Subscribe(onCut);
            yield return At(_today.DepartSeconds + 60.0);
            EventBus.Unsubscribe(onCut);
            Assert.IsFalse(_ride.IsRiding);
            Assert.AreEqual(1, cuts, "the screen is covered for it");
            AssertOnTheWharf();
        }

        [UnityTest]
        public IEnumerator WhatHeSetDownOnHer_ComesAshoreWithHim()
        {
            yield return VisitHer();
            var thing = new GameObject("Bucket (test)").AddComponent<Thing>();
            _spawned.Add(thing.gameObject);
            var deck = DeckSetDownHost.EnsureOn(_hull.gameObject);
            _player.gameObject.AddComponent<HiddenHarbours.Player.CarryHands>();
            Vector2 stand = _ride.DeckLocalPosition;
            deck.CanPlace(new Vector3(stand.x, stand.y, 0f), out Vector3 spot);
            deck.Restore(thing, spot, 0f, null);
            Assert.IsTrue(deck.Holds(thing), "it lies on her");

            yield return At(_today.DepartSeconds + 60.0);
            Assert.AreEqual(0, deck.Count, "nothing of his went with her");
            Assert.IsTrue(thing.Placed);
            Assert.That(Vector2.Distance(thing.transform.position, _player.position), Is.LessThan(1.5f), "it lies beside him");
        }

        sealed class Thing : MonoBehaviour, IDeckSetDownItem
        {
            public bool Placed;
            public string DefId => "test.bucket";
            public bool IsCarriable => true;
            public Transform Transform => transform;
            public int BakedFacings => 1;
            public SpriteRenderer DeckRenderer => null;
            public void ShowFacing(int facingIndex) { }
            public void RideSortingBand(int sortingLayerId, int sortingOrder) { }
            public void OnLifted(ICarrier carrier) { }
            public void OnPlaced() => Placed = true;
            public void OnSetDownOnDeck(IDeckSetDown deck) { }
            public void ShowDeckHeading(float compassDegrees) { }
        }

        bool _hasGoodLanding;

        void Begin()
        {
            _boats.Unbind(_def.Id);
            Assert.IsTrue(_boats.TryBind(_def, _hull));
        }

        /// <summary>A guest who is not to sail: aboard her at the berth, long before she leaves. On a quay, not over
        /// the fixture's flat bed.</summary>
        IEnumerator VisitHer()
        {
            GameServices.TidalTerrain = new Quay { Edge = _def.LandingRoute[0].y - 0.5f };
            Begin();
            Boarding.Invite(_def.OwnerId, PlayerId, sailsToo: false);
            yield return At(_today.DayStartSeconds + 5.0);
            EnsureDeck();
            _hasGoodLanding = QuaySpot.IsGood(_def.LandingRoute[0], _def.LandingRoute[0], _player);
            Assert.IsTrue(_hasGoodLanding, "her landing is dry and free");
            Assert.IsTrue(_ride.TryBoard(_def.Id), $"he may board: {_ride.AnswerFor(_def.Id)}");
            yield return Until(() => _ride.IsAboard, "the hop aboard lands");
            _lines.Clear();
        }

        sealed class Quay : ITidalTerrain
        {
            public float Edge;
            public float ElevationAt(Vector2 p) => p.y >= Edge ? 3f : BedElevation;
        }

        void AssertOnTheWharf()
        {
            Assert.That(StandableSurfaces.OnFootDepthNow(_player.position), Is.LessThanOrEqualTo(0f), "on dry planks");
            Assert.That(Vector2.Distance(_player.position, _def.LandingRoute[0]), Is.LessThan(0.05f), "her own landing");
            Assert.IsTrue(_body.simulated, "his body is his own again");
        }

        [UnityTest]
        public IEnumerator SignedOnButAshoreWhenSheLeaves_SheGoesWithoutHim()
        {
            _boats.Unbind(_def.Id);   // an earlier class's binding may outlive its scene until the next slow tick
            Assert.IsTrue(_boats.TryBind(_def, _hull));
            yield return At(_today.DayStartSeconds + 5.0);
            Assert.IsTrue(GameServices.CrewAboard.SignOnPlayer(_def.OwnerId, PlayerId).Allowed);
            Vector3 wharf = _player.position;

            double passage = _today.DepartSeconds + 30.0;
            yield return At(passage);
            AssertOnHerTrack(passage, "on passage without him");
            Assert.IsFalse(_ride.IsRiding, "he did not go");
            Assert.That(Vector3.Distance(_player.position, wharf), Is.LessThan(1e-4f), "he is where he stood");
            Assert.IsFalse(_ride.CanBoard(_def.Id), "and he cannot get on her at sea");
            Assert.IsFalse(_ride.TryBoard(_def.Id));
        }
    }
}
