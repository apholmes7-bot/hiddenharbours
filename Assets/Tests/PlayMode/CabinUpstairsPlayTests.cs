using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using HiddenHarbours.Core;
using HiddenHarbours.Tests.Support;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The storey above, driven rather than reasoned about.</b> A real two-level
    /// <see cref="BuildingInterior"/> in a real scene, entered by walking a transform across the
    /// threshold, climbed with the real interact verb, and slept in through the real Core save seam.
    ///
    /// <para><b>What this proves that EditMode cannot.</b> Three things, and they are the three that
    /// would otherwise be assumed. (1) <c>Update</c> runs for real, so the footprint test — not a test
    /// poking a setter — is what decides you are inside. (2) The PHYSICS is real, so the doorway plug
    /// and the partition are asked whether they actually block: a collider that exists in the hierarchy
    /// but never reaches the physics world looks identical from EditMode. (3) <c>OnEnable</c> and
    /// <c>OnDisable</c> run for real, which is the mechanism that un-registers the storey you are NOT on
    /// from <see cref="Interactables"/> — what makes the press unable to reach the wrong stair, or a bed
    /// through a ceiling.</para>
    ///
    /// <para><b>Blocking is proved by CASTING, not by shoving.</b> Pushing a rigidbody at a wall and
    /// asserting it did not get through is a timing test wearing a physics costume — how far it travels
    /// depends on the step count, and headless frames are nowhere near real ones. A
    /// <see cref="Physics2D.Linecast(Vector2, Vector2)"/> asks the physics world the question directly
    /// and gets the same answer on any machine.</para>
    ///
    /// <para><b>⚠ Why this file does NOT read Ginny's plan.</b> The plan lives in
    /// <c>StPetersInteriors</c>, which is an EDITOR assembly: a PlayMode test cannot reference it, and
    /// should not — the placement table is authored content and its coordinates are pinned in
    /// <c>CabinUpstairsTests</c>, where the editor assembly IS visible. What is under test here is the
    /// MECHANISM. So this house is built from this file's own numbers, and every collider it stands is
    /// derived from the same <see cref="InteriorFootprint"/> the assertions cast against — the two
    /// cannot drift apart, because there is only one of each.</para>
    ///
    /// <para><b>⚠ The save service is FAKED on purpose.</b> The real <c>SaveService</c> bootstraps itself
    /// into play mode and writes the developer's actual save file. A test that let a rest reach it would
    /// overwrite the owner's game. <see cref="GameServices.Save"/> is pointed at a fake for the duration
    /// and <see cref="GameServices.Reset"/> puts it back.</para>
    ///
    /// <para><b>The scene is created here and unloaded in teardown.</b> A scene left resident reds other
    /// files with failures that read like gameplay bugs.</para>
    /// </summary>
    public class CabinUpstairsPlayTests
    {
        const string SceneName = "CabinUpstairs_Test";

        // sageCottage's own numbers — the cottage Ginny's plan was authored against. Restated here
        // because App.Editor is not visible from a player assembly (see the class remarks).
        const float FloorWidth = 6.6f;
        const float FloorLength = 8.05f;
        const float WallThickness = 0.3f;
        const float DoorwayWidth = 1.4f;
        const int Facing = 0;
        const int Facings = 8;
        const float GroundDepthScale = 0.6427876f;   // sin 40° at the shared bake camera

        /// <summary>How far apart sageCottage's two floors are, in metres of HEIGHT — the declared
        /// <c>storeyZ</c> of the room rig before the village return (its ceiling plus 0.34 m of joists),
        /// which Ginny's placed cottage still stands at. The returned rig of drop 14 measures 2.65 m and
        /// the contract carries that since #898; the mechanism under test is the same at either. Restated
        /// here for the same reason the footprint is: this assembly cannot see the editor-side kit that
        /// reads it.</summary>
        const float StoreyHeightMetres = 3.1025f;

        // The upstairs, in the room's model frame. A landing up the right-hand side, a bedroom either
        // side of an east–west partition. The same SHAPE as the shipped plan; the shipped plan's own
        // coordinates are pinned in EditMode.
        static readonly Vector2 StairPoint = new Vector2(2.50f, -0.90f);
        static readonly Vector2 PlayerBedPoint = new Vector2(-2.10f, -2.30f);
        static readonly Vector2 OwnerBedPoint = new Vector2(-2.10f, 2.30f);
        static readonly Vector2 WardrobePoint = new Vector2(0.35f, -0.60f);

        // x0, x1, y0, y1 — the partition between the two bedrooms, and the landing's own wall.
        static readonly Vector4[] Partitions =
        {
            new Vector4(0.90f, 1.20f, -4.025f, -3.10f),
            new Vector4(0.90f, 1.20f, -1.90f, 1.40f),
            new Vector4(0.90f, 1.20f, 2.60f, 4.025f),
            new Vector4(-3.30f, 1.20f, 0.40f, 0.70f),
        };

        const string OwnerName = "Ginny";

        /// <summary>The region this test's cottage stands in. Any stable id will do — what matters is
        /// that ONE has reported, because an anchor with no region is no anchor (ADR 0037).</summary>
        const string Region = "region.play_test";

        static readonly Vector3 CottageGround = new Vector3(30f, 30f, 0f);

        sealed class FakeSaveService : ISaveService
        {
            public int Saves;
            public SaveData Current { get; } = new SaveData();
            public bool LoadedExistingSave { get; private set; }
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
            public void Save() { Saves++; LoadedExistingSave = true; }
        }

        Scene _origin, _scene;
        GameObject _cottage, _player;
        BuildingInterior _interior;
        SpriteRenderer _shell, _ground, _upper;
        GameObject _groundProps, _upperProps, _upperWalls;
        FakeSaveService _save;
        bool _answered, _woken;   // the launch installs both once, and a later class needs them
        readonly LastingListeners _lasting = new LastingListeners();
        readonly List<GameSaved> _outcomes = new List<GameSaved>();
        readonly List<DevNotice> _notices = new List<DevNotice>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _origin = SceneManager.GetActiveScene();
            _scene = SceneManager.CreateScene(SceneName);
            SceneManager.SetActiveScene(_scene);
            SleepFlow.Reset();   // no chooser: these rests are the instant night (a booted core may have left one)

            Interactables.Clear();

            _outcomes.Clear();
            _notices.Clear();
            _lasting.Take<GameSaved>().Take<DevNotice>().Keep<PlayerWokeAt>().Keep<GameLoaded>();
            EventBus.Subscribe<GameSaved>(_outcomes.Add);
            EventBus.Subscribe<DevNotice>(_notices.Add);

            _save = new FakeSaveService();
            GameServices.Save = _save;
            _answered = RestSaveResponder.Installed;
            _woken = RestWakeRestorer.Installed;
            RestSaveResponder.Install();
            RestWakeRestorer.Install();

            _player = new GameObject("player");
            SceneManager.MoveGameObjectToScene(_player, _scene);
            _player.transform.position = CottageGround + new Vector3(0f, -20f, 0f);

            // The two Core relays a rest anchor is written and read through. A region must have reported
            // or the responder records nothing at all — see RestSaveResponder.AnchorFor.
            GameServices.CurrentRegionId = Region;
            GameServices.PlayerTransform = _player.transform;

            StandCottage();

            yield return null;   // let Update run once with the occupant outside
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Interactables.Clear();
            if (!_answered) RestSaveResponder.Uninstall();
            if (!_woken) RestWakeRestorer.Uninstall();
            _lasting.PutBack();

            if (_origin.IsValid() && _origin.isLoaded) SceneManager.SetActiveScene(_origin);
            if (_scene.IsValid() && _scene.isLoaded) yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(_scene);

            GameServices.Reset();
        }

        /// <summary>
        /// A two-storey cottage, wired the way <c>StPetersInteriors.Stand</c> wires one — configured
        /// while INACTIVE and enabled afterwards, which is the order the builder uses and the order that
        /// keeps <c>OnEnable</c> from running against null references.
        /// </summary>
        void StandCottage()
        {
            _cottage = new GameObject("cottage");
            _cottage.SetActive(false);
            SceneManager.MoveGameObjectToScene(_cottage, _scene);
            _cottage.transform.position = CottageGround;

            _shell = Child<SpriteRenderer>("Shell");
            _ground = Child<SpriteRenderer>("Interior");
            _upper = Child<SpriteRenderer>("InteriorUpper");
            _groundProps = ChildGo("Furniture");
            _upperProps = ChildGo("FurnitureUpper");
            _upperWalls = ChildGo("WallsUpper");

            _interior = _cottage.AddComponent<BuildingInterior>();
            _interior.Configure(_shell, _ground, _groundProps.transform,
                                FloorWidth, FloorLength, Facing, Facings, GroundDepthScale,
                                WallThickness, DoorwayWidth);
            _interior.SetOccupant(_player.transform);

            InteriorFootprint footprint = _interior.Footprint;

            // ⭐ The storey above stands a storey UP (ADR 0036 as amended), so everything on it is placed
            //    from the same rectangle lifted by the rig's declared height — exactly as the builder
            //    does it. Deriving both from one footprint is what stops the fixtures and the assertions
            //    drifting onto different floors.
            float upperY = InteriorLevelLayout.UpperLevelY(StoreyHeightMetres);
            var upstairs = new InteriorFootprint(footprint.Centre + new Vector2(0f, upperY),
                                                 FloorWidth, FloorLength, Facing, Facings,
                                                 GroundDepthScale,
                                                 footprint.DoorSign, footprint.DoorAcrossMetres);

            // The house's own walls — always on, both storeys, exactly as BuildWalls stands them.
            var wallsGo = ChildGo("Walls");
            foreach (Vector2[] quad in footprint.WallQuads(WallThickness, DoorwayWidth))
                AddQuad(wallsGo, quad);

            // What exists only upstairs: the partitions, and the plug over the front door.
            foreach (Vector4 r in Partitions)
                AddQuad(_upperWalls, upstairs.Quad(r.x, r.y, r.z, r.w));
            AddQuad(_upperWalls, upstairs.DoorwayPlugQuad(WallThickness, DoorwayWidth));

            // The stairwell, placed TWICE on one model point — the foot downstairs, the head upstairs.
            // Same footprint COORDINATE, one storey apart: that is what makes the climb a straight rise
            // and the way back a press where you land.
            var up = Fixture(_groundProps, "stair up", footprint, StairPoint)
                .AddComponent<InteriorStair>();
            up.Configure(_interior, "fixture.play.stair_up", 0, 1, 1.2f, "up");

            var down = Fixture(_upperProps, "stair down", upstairs, StairPoint)
                .AddComponent<InteriorStair>();
            down.Configure(_interior, "fixture.play.stair_down", 1, 0, 1.2f, "down");

            // The interior comes along so each bed can report the STOREY it is on when the player turns
            // in — which is what makes the wake land in this room and not the one below it (ADR 0037).
            Fixture(_upperProps, "player bed", upstairs, PlayerBedPoint)
                .AddComponent<InteriorBed>()
                .Configure("fixture.play.bed_player", true, "", "your bed at Ginny's", 1.4f, _interior);

            Fixture(_upperProps, "ginny bed", upstairs, OwnerBedPoint)
                .AddComponent<InteriorBed>()
                .Configure("fixture.play.bed_owner", false, OwnerName, "", 1.4f, _interior);

            Fixture(_upperProps, "wardrobe", upstairs, WardrobePoint)
                .AddComponent<InteriorWardrobe>()
                .Configure("fixture.play.wardrobe", 1.2f);

            _interior.ConfigureUpperLevel(_upper, _upperProps.transform, _upperWalls.transform, upperY);
            _cottage.SetActive(true);
        }

        /// <summary>The storey above's footprint — the one every upstairs coordinate in this file is
        /// measured from. Asked of the component rather than rebuilt, so a test can never measure against
        /// a floor the house does not think it has.</summary>
        InteriorFootprint Upstairs => _interior.FootprintFor(InteriorLevelLayout.UpperLevel);

        static GameObject Fixture(GameObject root, string name, in InteriorFootprint footprint,
                                  Vector2 modelMetres)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, worldPositionStays: false);
            Vector2 world = footprint.ModelToWorld(modelMetres);
            go.transform.position = new Vector3(world.x, world.y, 0f);
            return go;
        }

        T Child<T>(string name) where T : Component => ChildGo(name).AddComponent<T>();

        GameObject ChildGo(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_cottage.transform, worldPositionStays: false);
            go.transform.localPosition = Vector3.zero;
            return go;
        }

        static void AddQuad(GameObject host, Vector2[] worldQuad)
        {
            var c = host.AddComponent<PolygonCollider2D>();
            c.pathCount = 1;
            var local = new Vector2[worldQuad.Length];
            Vector2 origin = host.transform.position;
            for (int i = 0; i < worldQuad.Length; i++) local[i] = worldQuad[i] - origin;
            c.SetPath(0, local);
        }

        /// <summary>Put the occupant somewhere and let one frame of <c>Update</c> see it.</summary>
        IEnumerator WalkTo(Vector2 world)
        {
            _player.transform.position = new Vector3(world.x, world.y, 0f);
            yield return null;
        }

        /// <summary>Press the interact verb where the player stands, exactly as the runtime driver does:
        /// resolve one candidate over the LIVE registry, then act on it.</summary>
        bool Press()
        {
            var actor = new InteractActor(_player.transform.position, Vector2.zero,
                                          InteractContext.OnFoot);
            if (!InteractResolver.TryResolveNow(actor, 120f, out IInteractable best)) return false;
            best.Interact(actor);
            return true;
        }

        /// <summary>Walk in, cross to the foot of the stairs, and go up — waiting out the climb, because
        /// the fisher now walks between the storeys and everything upstairs is a storey above where they
        /// pressed. Asserts its own preconditions so a failure downstream is never a silent mis-setup.</summary>
        IEnumerator GoUpstairs()
        {
            InteriorFootprint f = _interior.Footprint;
            yield return WalkTo(f.ModelToWorld(Vector2.zero));
            Assert.IsTrue(_interior.IsInside, "precondition: indoors");
            yield return WalkTo(f.ModelToWorld(StairPoint));
            Assert.IsTrue(Press(), "precondition: the stairwell is the candidate at the stair");
            yield return null;
            Assert.AreEqual(1, _interior.Level, "precondition: upstairs");
            yield return WaitForTheClimb();
        }

        /// <summary>
        /// Let the walk between storeys play out. Bounded rather than open-ended: a climb that never
        /// finishes is a bug worth a failed assertion, not a hung suite.
        ///
        /// <para>⚠️ <b>Bounded by the CLOCK, never by a frame count.</b> A batchmode frame renders
        /// nothing and can take a fraction of a millisecond, so several hundred of them need not add up
        /// to the half second the climb is measured in — this waited 600 frames first time out and every
        /// test that used it went red on a climb that was running perfectly well. The climb is advanced
        /// by <c>Time.deltaTime</c>, so the only honest budget is the same clock, with slack for a slow
        /// runner.</para>
        /// </summary>
        IEnumerator WaitForTheClimb()
        {
            float deadline = Time.time + GameServices.StairClimbSeconds * 4f + 1f;
            while (_interior.IsClimbing && Time.time < deadline) yield return null;
            Assert.IsFalse(_interior.IsClimbing,
                           "the climb between storeys finishes on its own, well inside four times its " +
                           "own duration");
        }

        // =============================================================================

        [UnityTest]
        public IEnumerator WalkingIn_ThenUpTheStairs_SwapsTheStoreyWithNoLoad_AndWalksYouUpOneStorey()
        {
            InteriorFootprint f = _interior.Footprint;

            Assert.IsFalse(_interior.IsInside, "we start in the dooryard");
            Assert.IsTrue(_shell.enabled);

            yield return WalkTo(f.ModelToWorld(Vector2.zero));
            Assert.IsTrue(_interior.IsInside, "walking through the door is the whole of entering");
            Assert.AreEqual(0, _interior.Level);
            Assert.IsTrue(_ground.enabled);
            Assert.IsFalse(_upper.enabled);

            yield return WalkTo(f.ModelToWorld(StairPoint));
            Vector3 foot = _player.transform.position;

            Assert.IsTrue(Press(), "the interact verb finds the stairwell");
            yield return null;

            Assert.AreEqual(1, _interior.Level, "you are upstairs on the frame of the press");
            Assert.IsTrue(_upper.enabled);
            Assert.IsFalse(_ground.enabled, "and the ground floor is switched off, not sorted behind");
            Assert.IsTrue(_upperProps.activeSelf);
            Assert.IsTrue(_interior.IsInside, "and you are still inside the same building");

            // ⭐ THE AMENDED BEHAVIOUR (ADR 0036, 2026-08-23). The storey above is DRAWN a storey up, so
            //    the head of the stairs is a real distance from the foot of them — and the fisher walks
            //    it. Before the amendment both floors were drawn at the same transform, this assertion
            //    read "NOTHING MOVED", and going upstairs did not look like going anywhere.
            Assert.IsTrue(_interior.IsClimbing, "the body is on the stairs, not already at the top");
            Assert.Greater(_interior.UpperLevelY, 1f, "and the two floors are a real storey apart");

            yield return WaitForTheClimb();

            Vector3 head = _player.transform.position;
            Assert.AreEqual(foot.x, head.x, 0.001f,
                            "the stairwell is the same footprint COORDINATE on both storeys — which is " +
                            "still why the way back is a press where you land, and not a search");
            Assert.AreEqual(foot.y + _interior.UpperLevelY, head.y, 0.01f,
                            "and you have climbed exactly one storey");
            Assert.AreEqual(1, _interior.Level, "the walk changed no state; it only carried the body");
            Assert.IsTrue(_interior.IsInside,
                          "and the threshold test followed you up — the inside test knows which storey " +
                          "it is asking about");

            Assert.IsTrue(Press(), "the head of the stairs is now the candidate");
            yield return null;
            Assert.AreEqual(0, _interior.Level);
            Assert.IsTrue(_ground.enabled);

            yield return WaitForTheClimb();
            Assert.AreEqual(foot.y, _player.transform.position.y, 0.01f, "and back down where you began");
        }

        [UnityTest]
        public IEnumerator TheFrontDoorwayIsOpenDownstairsAndPluggedUpstairs()
        {
            InteriorFootprint f = _interior.Footprint;
            yield return WalkTo(f.ModelToWorld(Vector2.zero));

            // A line from just inside the doorway out through it, and a little beyond.
            Vector2 inside = f.ModelToWorld(new Vector2(0f, -FloorLength * 0.5f + 1.0f));
            Vector2 outside = f.ModelToWorld(new Vector2(0f, -FloorLength * 0.5f - 1.0f));

            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            Assert.IsNull(Physics2D.Linecast(inside, outside).collider,
                          "downstairs the doorway is a gap you can walk out of");

            yield return GoUpstairs();

            // The SAME line through the SAME doorway, one storey up — where the plug now stands, because
            // the upper level's colliders were built from the lifted footprint along with everything else
            // on that floor.
            InteriorFootprint u = Upstairs;
            Vector2 insideUp = u.ModelToWorld(new Vector2(0f, -FloorLength * 0.5f + 1.0f));
            Vector2 outsideUp = u.ModelToWorld(new Vector2(0f, -FloorLength * 0.5f - 1.0f));

            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            Assert.IsNotNull(Physics2D.Linecast(insideUp, outsideUp).collider,
                             "upstairs the SAME doorway is solid — there is nothing outside a " +
                             "first-floor door but air, and the plug is what says so");
        }

        [UnityTest]
        public IEnumerator ThePartitionDividesTheTwoBedroomsUpstairsAndNotDownstairs()
        {
            InteriorFootprint f = _interior.Footprint;

            // From deep in the player's room to deep in Ginny's, crossing the partition well west of
            // the landing door.
            Vector2 south = f.ModelToWorld(PlayerBedPoint);
            Vector2 north = f.ModelToWorld(OwnerBedPoint);

            yield return WalkTo(f.ModelToWorld(Vector2.zero));
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            Assert.IsNull(Physics2D.Linecast(south, north).collider,
                          "downstairs it is one room and nothing divides it");

            yield return GoUpstairs();

            // The same two points on the floor ABOVE — the partition stands with the storey it belongs to.
            InteriorFootprint u = Upstairs;
            south = u.ModelToWorld(PlayerBedPoint);
            north = u.ModelToWorld(OwnerBedPoint);

            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            Assert.IsNotNull(Physics2D.Linecast(south, north).collider,
                             "upstairs the two bedrooms are separated — the bed you may sleep in is not " +
                             "in the same room as the one you may not");
        }

        [UnityTest]
        public IEnumerator SleepingInYourOwnBedSavesAndGinnysDoesNot()
        {
            yield return GoUpstairs();
            InteriorFootprint f = Upstairs;   // the beds are on the floor you are now standing on

            // Ginny's bed first — a refusal must never write.
            yield return WalkTo(f.ModelToWorld(OwnerBedPoint));
            Assert.IsTrue(Press(), "her bed is still something you can walk up to and try");
            yield return null;
            Assert.AreEqual(0, _save.Saves, "and trying must not keep the day in somebody else's room");
            Assert.Greater(_notices.Count, 0, "you are told whose bed it is");
            StringAssert.Contains(OwnerName, _notices[_notices.Count - 1].Text);

            // The player's own.
            yield return WalkTo(f.ModelToWorld(PlayerBedPoint));
            Assert.IsTrue(Press());
            yield return null;

            Assert.AreEqual(1, _save.Saves,
                            "your own bed is the manual save — the first one the game has had");
            Assert.AreEqual(1, _outcomes.Count);
            Assert.IsTrue(_outcomes[0].Ok);
        }

        [UnityTest]
        public IEnumerator TheStoreyYouAreNotOnIsNotEvenACandidateForThePress()
        {
            InteriorFootprint f = _interior.Footprint;
            yield return WalkTo(f.ModelToWorld(Vector2.zero));

            foreach (IInteractable c in Interactables.Active)
                Assert.IsNotInstanceOf<InteriorBed>(
                    c, "no bed is reachable from the ground floor: the storey above is switched off, " +
                       "and OnDisable is what takes its fixtures out of the registry");

            yield return WalkTo(f.ModelToWorld(StairPoint));
            Assert.IsTrue(Press());
            yield return null;
            yield return WaitForTheClimb();

            int beds = 0, stairs = 0;
            foreach (IInteractable c in Interactables.Active)
            {
                if (c is InteriorBed) beds++;
                if (c is InteriorStair) stairs++;
            }
            Assert.AreEqual(2, beds, "upstairs both beds are candidates");
            Assert.AreEqual(1, stairs,
                            "and exactly ONE half of the stairwell is in the room at a time — the other " +
                            "half's root is switched off, so OnDisable has taken it out of the registry " +
                            "altogether. This is the hook EditMode cannot see.");
        }

        [UnityTest]
        public IEnumerator BeingMovedOutOfTheHouseResetsTheStorey()
        {
            InteriorFootprint f = _interior.Footprint;
            yield return GoUpstairs();

            // A spawn, a region hop or a dev teleport can all put an occupant outside without using the
            // door. The storey must not survive that.
            yield return WalkTo(f.ModelToWorld(new Vector2(0f, -FloorLength * 0.5f - 20f)));

            Assert.IsFalse(_interior.IsInside);
            Assert.AreEqual(0, _interior.Level,
                            "the house opens on its ground floor next time, never on the bedroom");
            Assert.IsTrue(_shell.enabled);
            Assert.IsFalse(_upper.enabled);
            Assert.IsFalse(_upperWalls.activeSelf);
        }

        // =============================================================================
        //  waking up where you slept (ADR 0037)
        // =============================================================================

        /// <summary>
        /// <b>The whole feature, end to end, in one test.</b> Sleep in your own bed upstairs; come back
        /// to a session that starts you in the dooryard; load. You should be standing at your own bed,
        /// in your own room, with the storey above drawn.
        ///
        /// <para><b>Three things here are provable ONLY in PlayMode.</b> That the interior really
        /// subscribes to the wake — that is <c>OnEnable</c>, which EditMode never fires on a plain
        /// MonoBehaviour, so EditMode can only drive the rule by hand. That the ORDERING works: the wake
        /// lands while the house still believes nobody is inside, so the storey has to be remembered and
        /// spent a frame later rather than set. And that <c>Update</c>, not a setter, is what notices the
        /// player has appeared indoors.</para>
        /// </summary>
        [UnityTest]
        public IEnumerator SleepingUpstairsThenLoading_WakesYouAtYourOwnBed_UpstairsNotUnderIt()
        {
            InteriorFootprint f = _interior.Footprint;

            yield return GoUpstairs();
            Vector2 bedside = Upstairs.ModelToWorld(PlayerBedPoint);
            yield return WalkTo(bedside);
            Assert.IsTrue(Press(), "precondition: your own bed is the candidate");
            yield return null;
            Assert.AreEqual(1, _save.Saves, "precondition: the day was kept");

            RestAnchor written = RestLocker.Anchor(_save.Current);
            Assert.IsTrue(written.IsSet, "the save now knows where you slept");
            Assert.AreEqual(Region, written.Region);
            Assert.AreEqual(1, written.Level,
                            "AND WHICH STOREY — without this the wake lands in the room below the bed");
            Assert.AreEqual(bedside.x, written.Position.x, 0.01f,
                            "at the spot you were standing on, not the middle of the mattress");
            Assert.AreEqual(bedside.y, written.Position.y, 0.01f);

            // ---- come back to a fresh session: outside, on the ground floor, nothing remembered -----
            yield return WalkTo(f.ModelToWorld(new Vector2(0f, -FloorLength * 0.5f - 20f)));
            Assert.IsFalse(_interior.IsInside, "precondition: a new session starts you in the dooryard");
            Assert.AreEqual(0, _interior.Level, "precondition: and the house opens on its ground floor");

            // ⚠️ SUBSCRIBE, NEVER Clear-then-subscribe. EventBus.Clear<T>() drops EVERY handler on the
            // channel — including the cottage's own, registered in its OnEnable — so clearing here would
            // silently unsubscribe the very component under test and the storey would never change.
            // (It did, once: this test failed with Level 0 while its sibling below, which does not clear,
            // passed. TearDown owns the cleanup.)
            var wakes = new List<PlayerWokeAt>();
            EventBus.Subscribe<PlayerWokeAt>(wakes.Add);

            EventBus.Publish(new GameLoaded());          // the edge the real load restores on

            Assert.AreEqual(1, wakes.Count, "the load announced a wake");
            Assert.AreEqual(bedside.x, _player.transform.position.x, 0.01f, "and put you at your bed");
            Assert.AreEqual(bedside.y, _player.transform.position.y, 0.01f);
            Assert.AreEqual(0, _interior.Level,
                            "the storey is REMEMBERED, not set: the house has not seen you inside yet, " +
                            "and TryGoToLevel would rightly refuse someone standing in the dooryard");

            yield return null;                            // the frame Update notices you are indoors

            Assert.IsTrue(_interior.IsInside);
            Assert.AreEqual(1, _interior.Level, "you wake upstairs, in your own room");
            Assert.IsTrue(_upper.enabled, "and it is the storey above that is drawn");
            Assert.IsFalse(_ground.enabled);
        }

        /// <summary>
        /// ...and it is spent. Waking upstairs must not turn the front door into a staircase for the rest
        /// of the session — which is the bug ADR 0036's "the level resets on the way out" exists to
        /// prevent, and the one a remembered storey could quietly reintroduce.
        /// </summary>
        [UnityTest]
        public IEnumerator TheWokenStoreyIsAOneShot_AndTheFrontDoorStillOpensOnTheGroundFloor()
        {
            InteriorFootprint f = _interior.Footprint;
            Vector2 dooryard = f.ModelToWorld(new Vector2(0f, -FloorLength * 0.5f - 20f));

            yield return GoUpstairs();
            Vector2 bedside = Upstairs.ModelToWorld(PlayerBedPoint);
            yield return WalkTo(bedside);
            Assert.IsTrue(Press());
            yield return null;

            yield return WalkTo(dooryard);
            EventBus.Publish(new GameLoaded());
            yield return null;
            Assert.AreEqual(1, _interior.Level, "precondition: the wake landed upstairs");

            // Walk out and back in the ordinary way.
            yield return WalkTo(dooryard);
            Assert.AreEqual(0, _interior.Level);
            yield return WalkTo(f.ModelToWorld(Vector2.zero));

            Assert.IsTrue(_interior.IsInside);
            Assert.AreEqual(0, _interior.Level,
                            "you come in through the front door onto the ground floor, as always");
            Assert.IsTrue(_ground.enabled);
        }

        /// <summary>A player who has never turned in is not moved and not announced — the behaviour the
        /// game had before any of this existed, which is what every save older than v13 must still get.
        /// </summary>
        [UnityTest]
        public IEnumerator LoadingWithNoAnchor_LeavesYouAtTheSpawn()
        {
            var wakes = new List<PlayerWokeAt>();     // subscribe only — see the note above on Clear
            EventBus.Subscribe<PlayerWokeAt>(wakes.Add);

            Vector3 spawn = _player.transform.position;
            EventBus.Publish(new GameLoaded());
            yield return null;

            Assert.AreEqual(spawn, _player.transform.position, "nothing moved");
            Assert.AreEqual(0, wakes.Count, "and nothing was announced");
            Assert.IsFalse(_interior.IsInside);
        }

        [UnityTest]
        public IEnumerator TheWardrobeAnswersUpstairsAndRaisesItsSignal()
        {
            var asked = new List<WardrobeRequested>();
            _lasting.Take<WardrobeRequested>();
            EventBus.Subscribe<WardrobeRequested>(asked.Add);

            yield return GoUpstairs();

            yield return WalkTo(Upstairs.ModelToWorld(WardrobePoint));
            Assert.IsTrue(Press(), "the wardrobe is a candidate in the player's room");
            yield return null;

            Assert.AreEqual(1, asked.Count, "the customization lane's seam fires from the real press");
            Assert.AreEqual(0, _save.Saves, "and opening a wardrobe is not a save");
        }
    }
}
