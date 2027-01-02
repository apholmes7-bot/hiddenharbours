#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The player's boats in the loaded St Peters scene (save v36, ADR 0072): two of them at once, each where he
    /// left her, with what lies in and on her; put back on a load where they all lay at the last rest; and never
    /// lost, wherever a bad save says she is. The save is held in memory: nothing is written to a save on disk.
    /// </summary>
    public class BoatsRememberPlacesPlayTests
    {
        const string SceneName = "StPeters", Region = "region.st_peters";
        const string Dory = "boat.dory", Dinghy = "boat.sailing_dinghy", Cod = "fish.atlantic_cod";
        static readonly Vector2 BySlip = new Vector2(202.25f, -5.8f);
        static readonly Vector2 Mooring = new Vector2(237.5f, 7.502202f);
        // As the scene lays her there.
        const float MooringHeading = 270f;

        readonly HashSet<GameObject> _residentBefore = new HashSet<GameObject>();
        MemorySave _save;

        sealed class MemorySave : ISaveService
        {
            public MemorySave(SaveData data) { Current = data; }
            public SaveData Current { get; private set; }
            public bool LoadedExistingSave => true;
            public bool GetFlag(string key) => Current.OnboardingFlags.Any(f => f.Key == key && f.Value);
            public void SetFlag(string key, bool value)
            {
                Current.OnboardingFlags.RemoveAll(f => f.Key == key);
                Current.OnboardingFlags.Add(new SaveFlag(key, value));
            }
            public void Save() => EventBus.Publish(new SaveSnapshotting());
            public void BeginNewGame() => Current = SaveMigration.NewGame();
        }

        static List<GameObject> PersistentRoots()
        {
            var probe = new GameObject("__ddolProbe");
            Object.DontDestroyOnLoad(probe);
            Scene s = probe.scene;
            Object.DestroyImmediate(probe);
            return s.IsValid() ? s.GetRootGameObjects().ToList() : new List<GameObject>();
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            foreach (GameObject go in PersistentRoots()) _residentBefore.Add(go);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return LeaveTheIsland();
            _residentBefore.Clear();
        }

        IEnumerator LeaveTheIsland()
        {
            LogAssert.ignoreFailingMessages = false;
            Time.captureDeltaTime = 0f;
            GameServices.PendingArrivalKey = null;
            var clean = SceneManager.CreateScene("BoatsCleanup" + Time.frameCount);
            SceneManager.SetActiveScene(clean);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s != clean && s.name == SceneName) yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(s);
            }
            foreach (GameObject go in PersistentRoots())
                if (go != null && !_residentBefore.Contains(go)) Object.DestroyImmediate(go);
            GameServices.Reset();
            yield return null;
        }

        /// <summary>As the title page does it: the island first, then the game in the save.</summary>
        IEnumerator Load(SaveData data, Vector2? heWakesAt = null)
        {
            _save = new MemorySave(data);
            LogAssert.ignoreFailingMessages = true;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load(SceneName, LoadSceneMode.Single);
            for (int i = 0; i < 4; i++) yield return null;
            GameServices.Save = _save;
            GameServices.CatchFactory ??= new SpeciesCatchItemFactory();     // an earlier case's reset clears it
            LetTheFleetKnowTheDinghy();
            if (heWakesAt != null) yield return WalkTo(heWakesAt.Value);
            Time.captureDeltaTime = 1f / 60f;       // a slow frame would let the sea turn her before she is looked at
            if (ShellFlow.AtTitle) ShellFlow.ContinueGame();
            else EventBus.Publish(new GameLoaded());
            for (int i = 0; i < 3; i++) yield return null;
            Time.captureDeltaTime = 0f;
            LogAssert.ignoreFailingMessages = false;
        }

        // Nobody sells the dinghy in this scene yet, so its fleet is not told of her; whoever sells her tells it.
        static void LetTheFleetKnowTheDinghy()
        {
            if (Fleet.HullById(Dinghy) != null) return;
            var hull = UnityEditor.AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/SailingDinghy.asset");
            var fleet = new UnityEditor.SerializedObject(Fleet);
            UnityEditor.SerializedProperty known = fleet.FindProperty("_registry");
            known.arraySize++;
            known.GetArrayElementAtIndex(known.arraySize - 1).objectReferenceValue = hull;
            fleet.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsNotNull(Fleet.HullById(Dinghy), "the fleet knows the dinghy");
        }

        /// <summary>A game begun before his first rest wakes him at the pier head, within reach of the dory's mooring,
        /// so the dory is at hand there. The boat he sailed last is still his boat, and he walks back to her.</summary>
        IEnumerator BackTo(string boat, Vector2 lies)
        {
            Assert.AreEqual(boat, _save.Current.ActiveHullId, "the boat he sailed last, loaded");
            yield return WalkTo(lies + new Vector2(-2f, 0f));
            Assert.AreEqual(boat, InUse.Hull.Id, "she is there for him");
        }

        IEnumerator CloseAndLoadAgain()
        {
            _save.Save();
            string file = SaveSerialization.ToJson(_save.Current);
            yield return LeaveTheIsland();
            yield return Load(SaveSerialization.FromJson(file));
        }

        /// <summary>A game he has begun before: the boat that first brings him over does not sail again.</summary>
        static SaveData AfterHisArrival()
        {
            SaveData save = SaveMigration.NewGame();
            save.OnboardingFlags.Add(new SaveFlag(ArrivalOpening.ArrivedFlagKey, true));
            return save;
        }

        static SaveData TwoBoats(string inUse = Dory)
        {
            SaveData save = AfterHisArrival();
            save.OwnedBoats = new List<string> { Dory, Dinghy };
            save.RepairedBoats = new List<string> { Dory, Dinghy };
            save.ActiveHullId = inUse;
            return save;
        }

        static BoatPlaceDto At(string boat, Vector2 at, float heading = 0f) =>
            new BoatPlaceDto { BoatId = boat, RegionId = Region, X = at.x, Y = at.y, Heading = heading };

        static SaveData With(SaveData save, params BoatPlaceDto[] places)
        {
            foreach (BoatPlaceDto p in places) Assert.IsTrue(BoatPlaceRows.Put(save, p));
            return save;
        }

        static PlayerBoats Boats => Object.FindFirstObjectByType<PlayerBoats>();
        static OwnedFleet Fleet => Object.FindFirstObjectByType<OwnedFleet>(FindObjectsInactive.Include);
        static BoatController InUse => Fleet.GetComponent<BoatController>();
        static Transform Player => GameServices.PlayerTransform;

        static void Lies(Transform boat, Vector2 at, float heading, string why)
        {
            Assert.Less(Vector2.Distance(at, boat.position), 0.02f, why + $": she is at {(Vector2)boat.position}, not {at}");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(-heading, boat.eulerAngles.z)), 0.1f, why + ": her heading");
        }

        static IEnumerator WalkTo(Vector2 at)
        {
            Player.position = new Vector3(at.x, at.y, Player.position.z);
            Physics2D.SyncTransforms();
            for (int i = 0; i < 2; i++) yield return null;
        }

        void Rest()
        {
            GameSaved kept = RestSaveResponder.Fulfil(new RestSaveRequested("the camper", Player.position, 0, "bed.test"));
            Assert.IsTrue(kept.Ok, "the rest is kept");
        }

        static CatchItem Fish()
        {
            Assert.IsTrue(GameServices.CatchFactory.TryCreate(Cod, out CatchItem fish), "the game knows a cod");
            return fish;
        }

        static float HighestWater() =>
            GameServices.Environment.ActiveTideProfile.MeanLevel + GameServices.Environment.ActiveTideProfile.Amplitude;

        // -------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator BothBoats_LieWhereTheyLay_AtTheLastRest()
        {
            var bar = new Vector2(214f, -30f);
            yield return Load(With(TwoBoats(), At(Dory, bar, 200f), At(Dinghy, BySlip, 180f)));
            Lies(InUse.transform, bar, 200f, "the boat in use, loaded");
            Lies(Boats.DrawingOf(Dinghy).transform, BySlip, 180f, "the other, loaded");
            Assert.AreEqual(1, Object.FindObjectsByType<OwnedFleet>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length,
                "still one boat he can board");

            // Both somewhere else by the next rest.
            var cove = new Vector2(208f, -24f);
            GameServices.Whereabouts.RestoreBoat(new Whereabouts(Region, cove, -90f));
            yield return null;
            Rest();
            // And elsewhere again by midday, saved by the game's own hand and not by a rest.
            GameServices.Whereabouts.RestoreBoat(new Whereabouts(Region, new Vector2(250f, -40f), 0f));
            yield return null;
            yield return CloseAndLoadAgain();

            Assert.AreEqual(Dory, InUse.Hull.Id);
            Lies(InUse.transform, cove, 90f, "a midday save does not move her");
            Lies(Boats.DrawingOf(Dinghy).transform, BySlip, 180f, "nor the other");
        }

        [UnityTest]
        public IEnumerator WalkingUpToTheOther_ChangesTheBoatInUse_AndNothingIsSeenToMove()
        {
            yield return Load(With(TwoBoats(), At(Dory, Mooring, 90f), At(Dinghy, BySlip, 180f)));
            GameServices.Clock.IsPaused = true;     // the swell stands still, so whatever moves now is a jump
            yield return null;
            LaidUpBoat drawn = Boats.DrawingOf(Dinghy);
            (string, Bounds)[] before = Seen(drawn.gameObject), doryBefore = Seen(InUse.gameObject);

            // As the very first frame after the change is drawn, and not only once all has settled.
            FirstFrame first = FirstFrame.WithInUse(Dinghy);
            yield return WalkTo(BySlip + new Vector2(-2f, 0f));
            Assert.IsTrue(first.Seen, "the change was watched");
            Same(before, first.InUseIs, "the dinghy's picture in the first frame");
            Same(doryBefore, first.LeftIs, "the dory's picture in the first frame");
            Assert.AreEqual(Dinghy, InUse.Hull.Id, "she is the one he can board now");
            Assert.AreEqual(Dory, _save.Current.ActiveHullId, "but standing beside her does not make her his boat");
            Lies(InUse.transform, BySlip, 180f, "exactly where she lay");
            Assert.IsNull(Boats.DrawingOf(Dinghy), "and she is not there twice");
            LaidUpBoat dory = Boats.DrawingOf(Dory);
            Lies(dory.transform, Mooring, 90f, "the one he left");
            Same(before, Seen(InUse.gameObject), "the dinghy's picture");
            Same(doryBefore, Seen(dory.gameObject), "the dory's picture");

            // Between two boats he does not change back and forth, and he can go back to the first.
            yield return WalkTo(BySlip + new Vector2(-3f, 0f));
            Assert.AreEqual(Dinghy, InUse.Hull.Id);
            first = FirstFrame.WithInUse(Dory);
            yield return WalkTo(Mooring + new Vector2(0f, -2f));
            Assert.IsTrue(first.Seen, "the change back was watched");
            Same(doryBefore, first.InUseIs, "the dory's picture in the first frame, back in her,");
            Same(before, first.LeftIs, "the dinghy's picture in the first frame, left again,");
            Assert.AreEqual(Dory, InUse.Hull.Id);
            Lies(InUse.transform, Mooring, 90f, "back in the dory");
            Same(doryBefore, Seen(InUse.gameObject), "the dory's picture, back in her,");
            Same(before, Seen(Boats.DrawingOf(Dinghy).gameObject), "the dinghy's picture, left again,");
            Lies(Boats.DrawingOf(Dinghy).transform, BySlip, 180f, "the dinghy stays");
        }

        // Runs after everything that poses a boat in the frame, which is how that frame is drawn.
        [DefaultExecutionOrder(32000)]
        sealed class FirstFrame : MonoBehaviour
        {
            string _boat;
            public bool Seen { get; private set; }
            public (string, Bounds)[] InUseIs, LeftIs;

            public static FirstFrame WithInUse(string boat)
            {
                var watch = new GameObject("FirstFrame").AddComponent<FirstFrame>();
                watch._boat = boat;
                return watch;
            }

            void LateUpdate()
            {
                if (Seen || InUse.Hull.Id != _boat) return;
                Seen = true;
                InUseIs = BoatsRememberPlacesPlayTests.Seen(InUse.gameObject);
                LeftIs = BoatsRememberPlacesPlayTests.Seen(Boats.DrawingOf(_boat == Dory ? Dinghy : Dory).gameObject);
                Destroy(gameObject);
            }
        }

        // Every part of her picture, and where each lit lamp of hers stands: its light itself is drawn as wide as the
        // sea, which says nothing of where it is.
        static (string, Bounds)[] Seen(GameObject boat)
        {
            Transform picture = boat.transform.Find(BoatHullSkinner.VisualChildName);
            Assert.IsNotNull(picture, boat.name + " has no picture");
            Renderer[] drawn = picture.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is LineRenderer)).ToArray();
            (string, Bounds)[] parts = drawn.Where(r => r.bounds.size.x < 1000f).Select(r => (r.name, r.bounds))
                .Concat(drawn.Where(r => r.bounds.size.x >= 1000f).Select(r => r.transform.parent).Distinct()
                    .Select(l => (l.name, new Bounds(l.position, Vector3.zero))).OrderBy(l => l.name)).ToArray();
            Assert.IsNotEmpty(parts, boat.name + " is not drawn");
            return parts;
        }

        static void Same((string Name, Bounds Is)[] a, (string Name, Bounds Is)[] b, string what)
        {
            string All((string Name, Bounds Is)[] p) => string.Join(" ", p.Select(x => $"{x.Name}@{(Vector2)x.Is.center}x{(Vector2)x.Is.size}"));
            string both = $" (before: {All(a)}; now: {All(b)})";
            CollectionAssert.AreEqual(a.Select(p => p.Name), b.Select(p => p.Name), what + " has the same parts" + both);
            for (int i = 0; i < a.Length; i++)
            {
                Assert.Less(Vector2.Distance(a[i].Is.center, b[i].Is.center), 0.35f, $"{what} {a[i].Name} moved" + both);
                Assert.Less(Vector2.Distance(a[i].Is.size, b[i].Is.size), 0.5f, $"{what} {a[i].Name} changed its size" + both);
            }
        }

        static IEnumerator StepAboard()
        {
            Assert.IsTrue(Object.FindFirstObjectByType<ControlSwitcher>().WakeAboard(), "he is on her deck");
            for (int i = 0; i < 2; i++) yield return null;
        }

        static IHold ShownToABuyer(out GameObject counter)
        {
            counter = new GameObject("Counter");
            var proxy = counter.AddComponent<PersistentHoldProxy>();
            proxy.Bind(InUse.GetComponent<ShipHold>());
            return proxy;
        }

        [UnityTest]
        public IEnumerator SheIsHisBoat_WhenHeStepsAboard_AndNotWhenHeStandsBesideHer()
        {
            yield return Load(With(TwoBoats(), At(Dory, Mooring, 90f), At(Dinghy, BySlip, 180f)));
            IHold shown = ShownToABuyer(out GameObject counter);
            Assert.IsTrue(InUse.GetComponent<ShipHold>().TryAdd(Fish()));
            Assert.IsTrue(InUse.GetComponent<ShipHold>().TryAdd(Fish()));
            Assert.AreEqual(2, shown.UsedUnits);

            yield return WalkTo(BySlip + new Vector2(-2f, 0f));
            Assert.IsTrue(InUse.GetComponent<ShipHold>().TryAdd(Fish()));
            Assert.AreEqual(2, shown.UsedUnits, "beside the dinghy, a buyer still sees what he came in with");
            Assert.AreEqual(2, _save.Current.BoatHoldCatch.Sum(c => c.Quantity), "and so does the save");
            Assert.AreEqual(Dory, _save.Current.ActiveHullId);

            yield return StepAboard();
            Assert.AreEqual(Dinghy, _save.Current.ActiveHullId, "aboard, she is his boat");
            Assert.AreEqual(1, shown.UsedUnits, "and hers is the catch he sells");
            Assert.AreEqual(1, _save.Current.BoatHoldCatch.Sum(c => c.Quantity));
            Object.Destroy(counter);

            yield return CloseAndLoadAgain();
            yield return BackTo(Dinghy, BySlip);
            Assert.AreEqual(1, InUse.GetComponent<ShipHold>().UsedUnits);
            Assert.AreEqual(2, Boats.DrawingOf(Dory).Hold.UsedUnits);
        }

        [UnityTest]
        public IEnumerator WhatLiesInAndOnABoat_StaysWithHer_ThroughChangingRestingAndLoading(
            [Values(true, false)] bool heStepsAboard)
        {
            yield return Load(With(TwoBoats(), At(Dory, Mooring, 90f), At(Dinghy, BySlip, 180f)));
            CarriableBucket bucket = Object.FindObjectsByType<CarriableBucket>(FindObjectsSortMode.None)
                .First(b => !string.IsNullOrEmpty(((ISavedCarriable)b).SaveInstanceId));
            string bucketId = ((ISavedCarriable)bucket).SaveInstanceId;
            Assert.IsTrue(InUse.GetComponent<ShipHold>().TryAdd(Fish()));
            Assert.IsTrue(InUse.GetComponent<ShipHold>().TryAdd(Fish()));
            Assert.IsTrue(bucket.TryAdd(Fish()));
            InUse.GetComponent<DeckSetDownHost>().Restore(bucket, new Vector3(0f, -0.4f, 0.3f), 0f, bucket.transform.parent);
            int fish = AllFish();
            Rest();

            yield return WalkTo(BySlip + new Vector2(-2f, 0f));
            LaidUpBoat dory = Boats.DrawingOf(Dory);
            Assert.AreEqual(2, dory.Hold.UsedUnits, "her catch stays in her");
            Assert.IsTrue(dory.Deck.Holds(bucket), "and her bucket on her");
            Assert.AreEqual(0, InUse.GetComponent<ShipHold>().UsedUnits, "none of it is in the dinghy");
            Assert.IsTrue(InUse.GetComponent<ShipHold>().TryAdd(Fish()));
            Assert.AreEqual(fish + 1, AllFish());
            if (heStepsAboard) yield return StepAboard();

            yield return CloseAndLoadAgain();
            Assert.AreEqual(heStepsAboard ? Dinghy : Dory, _save.Current.ActiveHullId, "the boat he was aboard last");
            yield return WalkTo(BySlip + new Vector2(-2f, 0f));
            Assert.AreEqual(1, InUse.GetComponent<ShipHold>().UsedUnits);
            dory = Boats.DrawingOf(Dory);
            Assert.AreEqual(2, dory.Hold.UsedUnits, "loaded with her catch");
            bucket = Object.FindObjectsByType<CarriableBucket>(FindObjectsSortMode.None)
                .Single(b => ((ISavedCarriable)b).SaveInstanceId == bucketId);
            Assert.IsTrue(dory.Deck.Holds(bucket), "loaded with her bucket");
            Assert.AreEqual(1, bucket.UsedUnits);
            Assert.AreEqual(fish + 1, AllFish(), "none lost, none doubled");

            yield return WalkTo(Mooring + new Vector2(0f, -2f));
            Assert.AreEqual(2, InUse.GetComponent<ShipHold>().UsedUnits, "there when he takes her out");
            Assert.IsTrue(InUse.GetComponent<DeckSetDownHost>().Holds(bucket));
            Assert.AreEqual(1, Boats.DrawingOf(Dinghy).Hold.UsedUnits);
            Assert.AreEqual(fish + 1, AllFish());
        }

        static int AllFish() =>
            Object.FindObjectsByType<ShipHold>(FindObjectsInactive.Include, FindObjectsSortMode.None).Sum(h => h.UsedUnits)
            + Object.FindObjectsByType<CarriableBucket>(FindObjectsInactive.Include, FindObjectsSortMode.None).Sum(b => b.UsedUnits);

        // Out of reach of every boat, so that he changes none by standing there.
        static readonly Vector2 FarAshore = new Vector2(60f, 60f);
        const string APunt = "boat.punt";

        [UnityTest]
        public IEnumerator ASaleHeardTwice_LeavesHisOldBoatWhereSheLay()
        {
            yield return Load(With(TwoBoats(), At(Dory, Mooring, 90f), At(Dinghy, BySlip, 180f)), FarAshore);
            Assert.AreEqual(Dory, InUse.Hull.Id);
            _save.Current.OwnedBoats.Add(APunt);
            _save.Current.ActiveHullId = APunt;
            Assert.IsNotNull(Fleet.ApplyDeliveredPurchase(APunt));
            GameServices.Whereabouts.RestoreBoat(new Whereabouts(Region, new Vector2(214f, -30f), 0f));
            Assert.IsNotNull(Fleet.ApplyPurchase(APunt));
            for (int i = 0; i < 2; i++) yield return null;
            BoatPlaceDto dory = Boats.PlaceOf(Dory);
            Assert.IsNotNull(dory, "the dory is still his");
            Assert.Less(Vector2.Distance(Mooring, new Vector2(dory.X, dory.Y)), 0.5f, "and lies where she lay");
        }

        [UnityTest]
        public IEnumerator WhereHisBoatLayAtASale_IsForgottenAfterIt()
        {
            yield return Load(With(TwoBoats(), At(Dory, Mooring, 90f), At(Dinghy, BySlip, 180f)), FarAshore);
            Assert.IsNotNull(Fleet.ApplyPurchase(Dory), "a sale that changes no hull");
            for (int i = 0; i < 2; i++) yield return null;
            var cove = new Vector2(214f, -30f);
            GameServices.Whereabouts.RestoreBoat(new Whereabouts(Region, cove, 0f));
            _save.Current.OwnedBoats.Add(APunt);
            _save.Current.ActiveHullId = APunt;
            Assert.IsNotNull(Fleet.ApplyDelivery(APunt));
            for (int i = 0; i < 2; i++) yield return null;
            BoatPlaceDto dory = Boats.PlaceOf(Dory);
            Assert.IsNotNull(dory, "the dory is still his");
            // The punt has her very place, so the dory lies as close beside as there is room; the sale was 40 m from there.
            Assert.Greater(Vector2.Distance(cove, Mooring), 40f);
            Assert.Less(Vector2.Distance(cove, new Vector2(dory.X, dory.Y)), 5f, "she lies where he left her, not where she lay at the sale");
        }

        [UnityTest]
        public IEnumerator TheSearchForRoomBesideAnotherBoat_WaitsAboutASecond()
        {
            SaveData start = TwoBoats(Dinghy);
            start.OwnedBoats.Remove(Dory);
            yield return Load(With(start, At(Dinghy, Mooring, MooringHeading)), FarAshore);
            Assert.AreEqual(Dinghy, InUse.Hull.Id, "the dinghy lies at the dory's home");
            Assert.Less(Vector2.Distance(Mooring, InUse.transform.position), 0.5f);

            // Nothing but rock for as far as it looks. It touches nobody: only the search sees it.
            var rock = new GameObject("Rock").AddComponent<BoxCollider2D>();
            rock.transform.position = Mooring;
            rock.size = new Vector2(120f, 120f);
            rock.excludeLayers = ~0;
            Physics2D.SyncTransforms();
            _save.Current.OwnedBoats.Add(Dory);
            Time.captureDeltaTime = 1f / 20f;
            yield return null;
            yield return null;
            Assert.IsNotNull(Boats.PlaceOf(Dory), "she is his");
            Assert.IsNull(Boats.DrawingOf(Dory), "and there is no room for her");
            Object.DestroyImmediate(rock.gameObject);
            Physics2D.SyncTransforms();

            float waited = 0f;
            while (Boats.DrawingOf(Dory) == null && waited < 3f)
            {
                yield return null;
                waited += WallFrame.DeltaSeconds;
            }
            Time.captureDeltaTime = 0f;
            Assert.Greater(waited, 0.8f, "not looked for every frame");
            Assert.Less(waited, 1.2f, "and not forgotten");
        }

        [UnityTest]
        public IEnumerator FuelIsEachBoatsOwn_AndIsNotTurnedBackByALoad()
        {
            const string outboard = "boat.dory_outboard";
            SaveData start = TwoBoats(outboard);
            start.OwnedBoats.Add(outboard);
            start.RepairedBoats.Add(outboard);
            yield return Load(With(start, At(outboard, new Vector2(214f, -30f)), At(Dory, Mooring, 90f), At(Dinghy, BySlip, 180f)));
            yield return BackTo(outboard, new Vector2(214f, -30f));
            var tank = InUse.GetComponent<BoatFuelTank>();
            Assert.IsTrue(tank.HasTank, "a boat with a motor");
            Rest();
            tank.SetLitres(tank.CapacityLitres * 0.25f);
            float left = tank.Litres;
            yield return WalkTo(BySlip + new Vector2(-2f, 0f));
            Assert.AreEqual(Dinghy, InUse.Hull.Id);
            yield return StepAboard();
            yield return CloseAndLoadAgain();
            yield return BackTo(Dinghy, BySlip);
            yield return WalkTo(new Vector2(211f, -30f));
            Assert.AreEqual(outboard, InUse.Hull.Id);
            Assert.AreEqual(left, InUse.GetComponent<BoatFuelTank>().Litres, 0.01f);
        }

        [UnityTest]
        public IEnumerator ABadPlace_PutsHerAtHome_AndNeverLosesHer(
            [Values("inland", "in the wharf", "no such region")] string what, [Values(true, false)] bool inUse)
        {
            Vector2 at = what == "in the wharf" ? new Vector2(210f, 4f) : new Vector2(60f, 60f);
            BoatPlaceDto bad = At(Dory, at);
            if (what == "no such region") bad.RegionId = "region.never_was";
            yield return Load(With(TwoBoats(inUse ? Dory : Dinghy), bad, At(Dinghy, BySlip, 180f)),
                              inUse ? (Vector2?)null : BySlip + new Vector2(-2f, 0f));
            if (what == "inland") Assert.Greater(GameServices.TidalTerrain.ElevationAt(at), HighestWater() + 1f, "the test's own ground");
            CollectionAssert.Contains(_save.Current.OwnedBoats, Dory);
            Transform dory = inUse ? InUse.transform : Boats.DrawingOf(Dory).transform;
            Assert.IsTrue(dory.gameObject.activeInHierarchy, "she is there to be seen");
            Lies(dory, Mooring, MooringHeading, "at her home");
            Rest();
            BoatPlaceDto kept = BoatPlaceRows.Find(_save.Current, Dory);
            Assert.AreEqual(Region, kept.RegionId, "the next rest keeps a good place");
            Assert.Less(Vector2.Distance(Mooring, new Vector2(kept.X, kept.Y)), 0.1f);
        }

        [UnityTest]
        public IEnumerator AnOlderSave_StartsTheOtherBoatAtHome_AndTheFirstRestKeepsBoth()
        {
            yield return Load(With(TwoBoats(Dinghy), At(Dinghy, BySlip, 180f)), BySlip + new Vector2(-2f, 0f));
            Lies(Boats.DrawingOf(Dory).transform, Mooring, MooringHeading, "at her home place");
            Rest();
            Assert.AreEqual(2, _save.Current.BoatPlaces.Count);
        }

        [UnityTest]
        public IEnumerator LeftOnTheFlats_SheDriesOutAndFloatsAgain_AndDoesNotDrift()
        {
            yield return Load(TwoBoats());
            Vector2 flat = default;
            for (float y = -8f; y > -60f && flat == default; y -= 1f)
                for (float x = 196f; x < 206f; x += 0.25f)
                    if (Mathf.Abs(GameServices.TidalTerrain.ElevationAt(new Vector2(x, y))) < 0.15f) { flat = new Vector2(x, y); break; }
            Assert.AreNotEqual(default(Vector2), flat, "there is ground the tide covers and leaves");
            string file = SaveSerialization.ToJson(With(_save.Current, At(Dinghy, flat, 30f)));
            yield return LeaveTheIsland();
            yield return Load(SaveSerialization.FromJson(file));

            LaidUpBoat dinghy = Boats.DrawingOf(Dinghy);
            double from = GameServices.Clock.TotalSeconds;
            float day = GameServices.Config.SecondsPerDay;
            bool dry = false, wet = false;
            for (int hour = 0; hour < 50; hour++)
            {
                double now = from + day * hour / 24.0;
                GameServices.Clock.SeekTo(now);
                for (int i = 0; i < 2; i++) yield return null;
                float depth = GameServices.Environment.WaterLevelAt(now) - GameServices.TidalTerrain.ElevationAt(flat);
                dry |= depth < 0f;
                wet |= depth > dinghy.Hull.DraughtMeters;
                Assert.AreSame(dinghy, Boats.DrawingOf(Dinghy));
                Lies(dinghy.transform, flat, 30f, $"after {hour} hours");
            }
            Assert.IsTrue(dry && wet, "two days of tides left her dry and set her afloat");
            yield return WalkTo(flat + new Vector2(-2f, 0f));
            Assert.AreEqual(Dinghy, InUse.Hull.Id, "and she can be had again");
            Lies(InUse.transform, flat, 30f, "from where she lies");
        }

        [UnityTest]
        public IEnumerator WhatHoldsHer_HoldsHerStill_AfterALoadAndAfterHeComesBackToHer(
            [Values(BoatLie.LineToTheGround, BoatLie.Anchored)] BoatLie lie)
        {
            var end = new Vector2(199.75f, -5.8f);
            BoatPlaceDto held = At(Dinghy, BySlip, 180f);
            held.Lies = (int)lie;
            held.HeldX = lie == BoatLie.Anchored ? BySlip.x : end.x;
            held.HeldY = BySlip.y;
            yield return Load(With(TwoBoats(), At(Dory, Mooring, 90f), held));
            LaidUpBoat dinghy = Boats.DrawingOf(Dinghy);
            Assert.IsTrue(lie == BoatLie.Anchored ? dinghy.GetComponent<BoatAnchor>().IsDown : dinghy.GetComponent<BoatMooring>().IsRooted);
            yield return WalkTo(BySlip + new Vector2(-2f, 0f));
            Assert.AreEqual(Dinghy, InUse.Hull.Id);
            Assert.IsTrue(lie == BoatLie.Anchored ? InUse.GetComponent<BoatAnchor>().IsDown : InUse.GetComponent<BoatMooring>().IsRooted);
            Rest();
            BoatPlaceDto kept = BoatPlaceRows.Find(_save.Current, Dinghy);
            Assert.AreEqual(lie, kept.Lie);
            Assert.Less(Vector2.Distance(new Vector2(held.HeldX, held.HeldY), new Vector2(kept.HeldX, kept.HeldY)), 0.05f);
        }

        [UnityTest]
        public IEnumerator TiedToACleat_SheIsTiedToTheSameOne_AfterALoad()
        {
            yield return Load(TwoBoats());
            BoatMooring line = InUse.GetComponent<BoatMooring>();
            IMooringCleat hers = InUse.GetComponent<BoatCleats>().Published.First();
            IMooringCleat ashore = MooringCleats.Active.Where(c => c.Side == CleatSide.Shore)
                .OrderBy(c => Vector2.Distance(c.WorldPosition, hers.WorldPosition)).First();
            Assert.IsTrue(line.MakeFast(hers, ashore, 4f));
            for (int i = 0; i < 3; i++) yield return null;
            Rest();
            yield return CloseAndLoadAgain();
            line = InUse.GetComponent<BoatMooring>();
            Assert.IsTrue(line.IsMadeFast, "she is tied");
            Assert.AreEqual(hers.Id, line.BoatCleat.Id);
            Assert.AreEqual(ashore.Id, line.ShoreCleat.Id);
            Assert.AreEqual(4f, line.ScopeMetres, 0.01f);
        }

        [UnityTest]
        public IEnumerator TiedToACleatThatIsGone_SheLiesWhereSheLay_OnHerLine([Values(true, false)] bool sheIsTheOneInUse)
        {
            BoatPlaceDto tied = At(Dory, Mooring, MooringHeading);
            tied.Lies = (int)BoatLie.MadeFast;
            tied.BoatCleatId = "cleat.of_no_boat";
            tied.TiedToId = "cleat.of_no_wharf";
            tied.HeldX = Mooring.x;
            tied.HeldY = Mooring.y + 3f;
            tied.LineMetres = 4f;
            yield return Load(With(TwoBoats(sheIsTheOneInUse ? Dory : Dinghy), tied, At(Dinghy, BySlip, 180f)),
                              sheIsTheOneInUse ? (Vector2?)null : BySlip + new Vector2(-2f, 0f));
            GameObject dory = sheIsTheOneInUse ? InUse.gameObject : Boats.DrawingOf(Dory).gameObject;
            LogAssert.ignoreFailingMessages = false;
            for (int i = 0; i < 30; i++) yield return null;
            BoatMooring line = dory.GetComponent<BoatMooring>();
            Assert.IsFalse(line.IsMadeFast, "there is no cleat to be tied to");
            Assert.IsTrue(line.IsRooted, "her line holds to the ground where the cleat was");
            Assert.Less(Vector2.Distance(Mooring, dory.transform.position), 0.5f, "and she lies where she lay");
            Rest();
            yield return CloseAndLoadAgain();
            dory = InUse.Hull.Id == Dory ? InUse.gameObject : Boats.DrawingOf(Dory).gameObject;
            Assert.Less(Vector2.Distance(Mooring, dory.transform.position), 0.5f, "and again after a load");
        }

        [UnityTest]
        public IEnumerator SleptAboard_HeWakesOnHerDeck_WhereSheLies([Values(true, false)] bool sheIsTheOneInUse)
        {
            var out_ = new Vector2(260f, -60f);
            SaveData save = With(TwoBoats(sheIsTheOneInUse ? Dory : Dinghy), At(Dory, out_, 120f), At(Dinghy, BySlip, 180f));
            RestLocker.StampPlace(save, new SleepPlace(new RestAnchor(Region, out_, 0), "bunk", 100.0, true, Dory, Region, out_, -120f));
            yield return Load(save);
            var switcher = Object.FindFirstObjectByType<ControlSwitcher>();
            Assert.AreEqual(Dory, InUse.Hull.Id);
            Lies(InUse.transform, out_, 120f, "the boat he slept aboard");
            Assert.AreEqual(ControlMode.OnDeck, switcher.Mode, "he is aboard, not ashore without a boat");
            Assert.Less(Vector2.Distance(Player.position, InUse.transform.position), 4f);
        }

        [UnityTest]
        public IEnumerator LeftInAnotherRegion_SheIsNotSeenHere_AndIsNotForgotten()
        {
            BoatPlaceDto away = At(Dinghy, new Vector2(10f, 20f), 10f);
            away.RegionId = "region.nine_mile_creek";
            yield return Load(With(TwoBoats(), At(Dory, Mooring, 90f), away));
            Assert.IsNull(Boats.DrawingOf(Dinghy));
            Rest();
            yield return CloseAndLoadAgain();
            BoatPlaceDto kept = Boats.PlaceOf(Dinghy);
            Assert.AreEqual((away.RegionId, 10f, 20f), (kept.RegionId, kept.X, kept.Y));
        }

        [UnityTest]
        public IEnumerator BothBoats_KeepTheirOwnIce_OverALoad_AndWhenHeChangesBoats()
        {
            const string Punt = "boat.punt";
            var cove = new Vector2(208f, -24f);
            SaveData save = AfterHisArrival();
            save.OwnedBoats = new List<string> { Dory, Punt };
            save.RepairedBoats = new List<string> { Dory, Punt };
            save.ActiveHullId = Dory;
            yield return Load(With(save, At(Dory, Mooring, 90f), At(Punt, cove, 0f)));
            Assert.AreEqual(Dory, InUse.Hull.Id);
            DeckIceBox dorys = InUse.GetComponent<DeckIceBox>(), punts = Boats.DrawingOf(Punt).GetComponent<DeckIceBox>();
            Assert.IsTrue(InUse.GetComponent<ShipHold>().TryAdd(Fish()));
            Assert.IsTrue(dorys.TryAddIce(1));
            Assert.IsTrue(punts.TryAddIce(2));
            punts.SetLid(true);
            double doryEnds = dorys.ProtectionEndsAtGameSeconds, puntEnds = punts.ProtectionEndsAtGameSeconds;
            Assert.AreNotEqual(doryEnds, puntEnds);

            yield return CloseAndLoadAgain();
            dorys = InUse.GetComponent<DeckIceBox>();
            punts = Boats.DrawingOf(Punt).GetComponent<DeckIceBox>();
            Assert.AreEqual((doryEnds, false), (dorys.ProtectionEndsAtGameSeconds, dorys.LidOn), "the dory's, loaded");
            Assert.AreEqual((puntEnds, true), (punts.ProtectionEndsAtGameSeconds, punts.LidOn), "the punt's, loaded");
            Assert.AreEqual(StorageMode.Iced, InUse.GetComponent<ShipHold>().Items[0].Freshness.Mode, "the fish is still on it");

            yield return WalkTo(cove + new Vector2(-2f, 0f));
            Assert.AreEqual(Punt, InUse.Hull.Id);
            yield return StepAboard();
            yield return CloseAndLoadAgain();
            yield return BackTo(Punt, cove);
            punts = InUse.GetComponent<DeckIceBox>();
            dorys = Boats.DrawingOf(Dory).GetComponent<DeckIceBox>();
            Assert.AreEqual((puntEnds, true), (punts.ProtectionEndsAtGameSeconds, punts.LidOn), "the punt's, now the one in use");
            Assert.AreEqual((doryEnds, false), (dorys.ProtectionEndsAtGameSeconds, dorys.LidOn), "the dory's, where he left her");

            // The game has no sale of a boat yet; this is what one would do to the save.
            _save.Current.OwnedBoats.Remove(Dory);
            for (int i = 0; i < 2; i++) yield return null;
            Assert.IsNull(BoatIceRows.Find(_save.Current, Dory), "sold, her ice goes with her");
            Assert.AreEqual(puntEnds, BoatIceRows.Find(_save.Current, Punt).EndsAtGameSeconds, "and the punt's stays");
            _save.Current.OwnedBoats.Add(Dory);
            for (int i = 0; i < 2; i++) yield return null;
            Assert.IsFalse(Boats.DrawingOf(Dory).GetComponent<DeckIceBox>().ProtectionActive, "bought again, she has none");
        }

        [UnityTest]
        public IEnumerator ThePotOnEachDeck_StaysThere_OverALoad_AndWhenHeChangesBoats()
        {
            const string Punt = "boat.punt";
            var cove = new Vector2(208f, -24f);
            SaveData save = AfterHisArrival();
            save.OwnedBoats = new List<string> { Dory, Punt };
            save.RepairedBoats = new List<string> { Dory, Punt };
            save.ActiveHullId = Dory;
            PotLocker.AddOwned(save, "trap.lobster", 3);
            DeckPotRows.Write(save, PotOn(Dory, "dorys", 3));
            DeckPotRows.Write(save, PotOn(Punt, "punts", 2));
            yield return Load(With(save, At(Dory, Mooring, 90f), At(Punt, cove, 0f)));

            for (int pass = 0; pass < 2; pass++)
            {
                PotDeckWorkController deck = InUse.GetComponent<PotDeckWorkController>();
                Assert.IsNotNull(deck, "the deck work is there without a haul");
                Assert.AreEqual("dorys", deck.Pot?.InstanceId, "pass " + pass);
                Assert.AreEqual((2, 1), (deck.Pot.InPotCount, deck.Pot.OnDeckCount), "two in her and one on the deck");
                Assert.AreEqual(1.25f, deck.Pot.Animals[1].Item.WeightKg);
                Assert.AreEqual(2, deck.CountAboardOf("trap.lobster"), "the one on the punt is his too");
                Assert.AreEqual(1, PlayerPotStacks.Unplaced(_save.Current, "trap.lobster"), "of three, one is in the locker");
                Assert.IsEmpty(InUse.GetComponent<ShipHold>().Items, "nothing of hers was stowed for him");
                if (pass == 0) yield return CloseAndLoadAgain();
            }

            yield return WalkTo(cove + new Vector2(-2f, 0f));
            Assert.AreEqual(Punt, InUse.Hull.Id);
            Assert.AreEqual("punts", InUse.GetComponent<PotDeckWorkController>().Pot?.InstanceId, "the punt has her own");
            Assert.IsNotNull(DeckPotRows.Find(_save.Current, Dory), "and the dory keeps hers");
            yield return StepAboard();
            yield return CloseAndLoadAgain();
            yield return BackTo(Punt, cove);
            Assert.AreEqual("punts", InUse.GetComponent<PotDeckWorkController>().Pot?.InstanceId, "the punt's, loaded");
            Assert.AreEqual(2, DeckPotRows.Find(_save.Current, Dory).Animals.Count(a => a.Fate == (int)DeckAnimalFate.InPot));

            // The game has no sale of a boat yet; this is what one would do to the save.
            _save.Current.OwnedBoats.Remove(Dory);
            for (int i = 0; i < 2; i++) yield return null;
            Assert.IsNull(DeckPotRows.Find(_save.Current, Dory));
            Assert.AreEqual(2, PlayerPotStacks.Unplaced(_save.Current, "trap.lobster"), "sold, his pot is in the locker again");
        }

        // One of them picked out and waiting on the deck, the rest still in her; every one a keeper by its rule.
        static DeckPotDto PotOn(string boat, string id, int animals)
        {
            var pot = new DeckPotDto { BoatId = boat, InstanceId = id, TrapDefId = "trap.lobster", RegionId = Region, PlacedAtGameSeconds = 100d };
            for (int i = 0; i < animals; i++)
                pot.Animals.Add(new DeckPotAnimalDto { SpeciesId = Cod, WeightKg = 1f + i * 0.25f, Fate = (int)(i == 0 ? DeckAnimalFate.OnDeck : DeckAnimalFate.InPot),
                                                       DeckSlot = i == 0 ? 0 : -1 });
            return pot;
        }

        [UnityTest]
        public IEnumerator AfterTheRest_SheIsFetchedFromAFarBeach_AndNobodyIsStuck()
        {
            // The day that was feared: the dory left on a far shore, the dinghy taken there, the dory sailed home, and the
            // game closed before a rest.
            var far = new Vector2(230f, -60f);
            yield return Load(With(TwoBoats(Dinghy), At(Dory, far, 0f), At(Dinghy, BySlip, 180f)));
            GameServices.Whereabouts.RestoreBoat(new Whereabouts(Region, far + new Vector2(8f, 0f), 0f));
            yield return WalkTo(far + new Vector2(-2f, 0f));
            Assert.AreEqual(Dory, InUse.Hull.Id, "with the dinghy there he can take the dory again");
            yield return StepAboard();
            GameServices.Whereabouts.RestoreBoat(new Whereabouts(Region, Mooring, -90f));
            yield return null;
            yield return CloseAndLoadAgain();
            Lies(Boats.DrawingOf(Dinghy).transform, BySlip, 180f, "the dinghy is by the slip, as at the rest");
            Lies(InUse.transform, far, 0f, "the dory is out there, as at the rest");
            yield return WalkTo(BySlip + new Vector2(-2f, 0f));
            Assert.AreEqual(Dinghy, InUse.Hull.Id, "and he has a boat to fetch her with");
        }
    }
}
#endif
