#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Tests.Support;
using UnityEngine.SceneManagement;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Key = UnityEngine.InputSystem.Key;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>NINE MILE CREEK'S VENDORS ARE TALKABLE.</b> In the committed scene, the player walks up to each of the
    /// three counters (the harbour office, the yard's catalogue, Hector at his barrel), the interactor offers that
    /// counter, one press starts the conversation, and its browse row opens that seller's wares book with the
    /// conversation holding under it. The yard journey also buys a boat on a case-local save and sails her.
    /// </summary>
    public class NmcVendorAnchorsPlayTests
    {
        /// <summary>Distances are the player's transform to the anchor, which is what the interactor measures;
        /// the walk may run up to <see cref="Overshoot"/> past <see cref="Arrived"/> before it settles.</summary>
        const float Standoff = 2.6f, Arrived = 1.5f, Overshoot = 0.6f;

        WharfNightStage stage;
        PlayerWalkController player;
        HeldWalkIntents held;

        string proof;
        SaveService ledger;
        string priorPath;
        ISaveService priorSave;

        [UnityTest, Timeout(600000)]
        public IEnumerator YardBookAndBerth() => BuyAtYard(false);

        [UnityTest]
        public IEnumerator BuyWithDoryAtStPeters() => BuyAtYard(true);

        /// <summary>
        /// He walks over to the Creek with his dory tied up at St Peters and buys a hull whose offer names no
        /// berth. She is his boat when he walks home, she is still his after he takes her wheel, and a Continue
        /// puts him back in her. She lies where a sale with his boat in sight lays her: the outboard hull at the
        /// mooring he left, the longer punt at the wharf head, because at that mooring she would cut the deck.
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator ThePunt_BoughtWithTheDoryAtStPeters() =>
            BuyOutOfSight(TheYard_WalkUpAndTalk_OpensTheBoatBook(), "boat.punt", true);

        [UnityTest, Timeout(600000)]
        public IEnumerator HectorsOutboard_BoughtWithTheDoryAtStPeters() =>
            BuyOutOfSight(Hector_WalkUpAndTalk_OpensTheOutboardBook(), "boat.dory_outboard", false);

        IEnumerator BuyOutOfSight(IEnumerator toTheBook, string id, bool atTheHead)
        {
            purchase = walkedOver = true;
            proof = System.Environment.GetEnvironmentVariable("HH_SALE_PROOF");
            yield return toTheBook;
            BoatController boat = HisBoat();
            Vector3 mooring = boat.transform.position;
            Assert.AreEqual(Dory, boat.Hull.Id);
            Assert.AreEqual(Island, GameServices.Whereabouts.Boat.RegionId, "he left her at St Peters");
            Assert.IsFalse(boat.gameObject.activeSelf);
            Buy(Object.FindAnyObjectByType<CatalogBookPresenter>(), id);
            Debug.Log($"Yard sale out of sight: {id} is paid for; his boat is at {GameServices.Whereabouts.Boat} and is {boat.Hull.Id}");
            yield return HomeToTheIsland();
            Assert.IsTrue(boat.gameObject.activeSelf, "his boat is where he left her");
            yield return Picture($"bought-{id.Substring(5)}-at-the-island.png", boat.transform.position + new Vector3(-3, -1));
            yield return TakeHerWheel(boat);
            Debug.Log($"Yard sale out of sight: at the wheel of {boat.Hull.Id}; owned {string.Join(", ", ledger.Current.OwnedBoats)}; in use {ledger.Current.ActiveHullId}");
            Assert.AreEqual(id, ledger.Current.ActiveHullId, "the hull he paid for is not the boat he sails");
            Assert.AreEqual(id, boat.Hull.Id);
            CollectionAssert.AreEquivalent(new[] { Dory, id }, ledger.Current.OwnedBoats);
            Vector2 berth = atTheHead ? Resources.Load<PlayerBerth>("PlayerBerths/StPetersHead").Centre(boat.Hull) : (Vector2)mooring;
            Assert.That(Vector2.Distance(berth, boat.transform.position), Is.LessThan(1), $"she lies at {boat.transform.position}");

            ledger.Save();
            yield return LoadFromDisk("a purchase out of sight", id);
            Assert.AreEqual(id, restored.Hull.Id);
            Assert.AreEqual(Island, GameServices.Whereabouts.Boat.RegionId);
            Assert.IsTrue(restored.gameObject.activeSelf);
            Assert.That(Vector2.Distance(berth, restored.transform.position), Is.LessThan(1), $"after a Continue she lies at {restored.transform.position}");
            yield return TakeHerWheel(restored);
            Assert.AreEqual(id, ledger.Current.ActiveHullId);
        }

        /// <summary>
        /// A new game, with the first dory still on the slip: the yard sells that dory and no other hull. He
        /// pays for her and for the repair out of the yard's book, walks home, launches her at the slip, and
        /// she is his one boat, at her mooring, there and after a Continue.
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator TheYardsDory_BoughtBeforeTheLaunch_IsMendedAndLaunched()
        {
            beforeLaunch = purchase = walkedOver = true;
            proof = System.Environment.GetEnvironmentVariable("HH_SALE_PROOF");
            yield return TheYard_WalkUpAndTalk_OpensTheBoatBook();
            BoatController boat = HisBoat();
            Assert.IsFalse(boat.gameObject.activeSelf, "a new game keeps his boat out of the world");
            var book = Object.FindAnyObjectByType<CatalogBookPresenter>();
            TurnTo(book, Dory);
            if (Pictures) yield return BookPicture(book, "before-launch-dory.png", 1);
            OnlyTheDoryIsForSale(book);
            Buy(book, Dory);
            CollectionAssert.AreEqual(new[] { Dory }, ledger.Current.OwnedBoats);
            Assert.AreEqual(BuyRowKind.BoatRepair, TurnTo(book, Dory).Quote.Kind);
            OnlyTheDoryIsForSale(book);
            Buy(book, Dory);
            Assert.IsTrue(RepairLedger.IsRepaired(ledger.Current, Dory));
            OnlyTheDoryIsForSale(book);
            Assert.IsFalse(boat.gameObject.activeSelf, "she is still on the slip");

            yield return HomeToTheIsland();
            Assert.IsFalse(boat.gameObject.activeSelf);
            var station = Object.FindAnyObjectByType<SlipDory>().GetComponent<DoryMendingStation>();
            DoryMendingStationDef slip = station.Station;
            Assert.IsTrue(station.IsAvailable);
            Assert.AreEqual(slip.LaunchLabel, station.VerbLabel, "mended at the yard, so the slip offers the launch");
            Assert.AreEqual(DoryMendingStationResult.Launched, station.Press(player.transform, GameServices.BagHands));
            yield return SceneSettle.Frames();
            void HerBerth(BoatController his)
            {
                Assert.IsFalse(SlipDoryStory.IsOnTheSlip(ledger));
                Assert.IsTrue(his.gameObject.activeSelf);
                Assert.AreEqual(Dory, his.Hull.Id);
                Assert.AreEqual(slip.LaunchRegionId, GameServices.Whereabouts.Boat.RegionId);
                Assert.That(Vector2.Distance(slip.LaunchBerth, his.transform.position), Is.LessThan(.5f));
                Assert.AreEqual(Dory, ledger.Current.ActiveHullId);
                CollectionAssert.AreEqual(new[] { Dory }, ledger.Current.OwnedBoats);
            }
            HerBerth(boat);
            yield return Picture("after-launch.png", boat.transform.position + new Vector3(-3, -1));
            yield return TakeHerWheel(boat);
            HerBerth(boat);

            ledger.Save();
            yield return LoadFromDisk("the launch of the yard's dory", Dory);
            HerBerth(restored);
        }

        static BoatController HisBoat() =>
            Object.FindObjectsByType<OwnedFleet>(FindObjectsInactive.Include).Single().GetComponent<BoatController>();

        /// <summary>Turn the open book's pages to a boat.</summary>
        static BuyRow TurnTo(CatalogBookPresenter book, string id)
        {
            for (int i = 0; i < book.Book.Shelf.Count && book.Book.Current.Id != id; i++)
            {
                book.Book.Move(-1);
                book.Book.Move(0);
            }
            Assert.AreEqual(id, book.Book.Current.Id);
            return book.Book.Current;
        }

        /// <summary>Confirm a boat's row, and pay just its price.</summary>
        static void Buy(CatalogBookPresenter book, string id)
        {
            BuyRow row = TurnTo(book, id);
            int purse = GameServices.Wallet.Money;
            Assert.IsTrue(row.Quote.CanBuy, $"{id}: {book.Book.StatusFor(row)}");
            Assert.IsTrue(book.Confirm());
            Assert.AreEqual(purse - row.Quote.Price, GameServices.Wallet.Money);
        }

        void OnlyTheDoryIsForSale(CatalogBookPresenter book)
        {
            int purse = GameServices.Wallet.Money;
            string held = "";
            foreach (BuyRow row in book.Book.Shelf.ToArray())
            {
                if (row.Id == Dory) continue;
                Assert.AreEqual(CatalogBook.HeldBackStatus, book.Book.StatusFor(TurnTo(book, row.Id)));
                Assert.IsFalse(book.Confirm(), $"{row.Id} was sold with the dory still on the slip");
                CollectionAssert.DoesNotContain(ledger.Current.OwnedBoats, row.Id);
                held += row.Id + " ";
            }
            Assert.AreEqual(purse, GameServices.Wallet.Money);
            Debug.Log($"Yard before the launch: held back {held}");
        }

        /// <summary>Shut the book and go home on foot: his boat is not brought and not moved.</summary>
        IEnumerator HomeToTheIsland()
        {
            Object.FindAnyObjectByType<CatalogBookPresenter>().Close();
            Object.FindAnyObjectByType<DialoguePresenter>().Close();
            Time.timeScale = 1;
            yield return WalkOver(Island, "StPeters", StPetersBuilder.FromNineMileCreekArrivalKey);
        }

        /// <summary>The other region by the bar's own way in, as the walk between them has it.</summary>
        static IEnumerator WalkOver(string regionId, string scene, string wayIn)
        {
            yield return SceneSettle.Frames();
            var loader = Object.FindAnyObjectByType<RegionSceneLoader>();
            Assert.IsTrue(loader.Registry.TryGet(regionId, out RegionDef to));
            GameServices.PendingArrivalKey = wayIn;
            Assert.IsTrue(loader.Travel(to));
            for (float end = Time.realtimeSinceStartup + 90; SceneManager.GetActiveScene().name != scene &&
                Time.realtimeSinceStartup < end;) yield return null;
            Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
            yield return SceneSettle.Frames();
            Assert.AreEqual(regionId, GameServices.CurrentRegionId);
        }

        /// <summary>Aboard from the wharf beside her, and to the wheel or the oars.</summary>
        IEnumerator TakeHerWheel(BoatController boat)
        {
            void Put(Vector2 at)
            {
                player.transform.position = at;
                player.GetComponent<Rigidbody2D>().position = at;
                Physics2D.SyncTransforms();
            }
            Time.timeScale = 1;
            var control = Object.FindAnyObjectByType<ControlSwitcher>();
            Put((Vector2)boat.transform.position + new Vector2(0, -1.6f));
            yield return SceneSettle.Frames();
            Assert.IsTrue(control.WithinBoardReach(), $"player {player.transform.position}, boat {boat.transform.position}");
            Assert.IsTrue(TimedBoarding.Interact(control));
            Assert.AreEqual(ControlMode.OnDeck, control.Mode);
            BoatDeckDef deck = BoatDeckAreas.Resolve(boat.gameObject);
            player.GetComponent<DeckWalkController>().SnapToDeckLocal(
                new Vector2(deck.HelmStationLocalMeters.x, deck.HelmStationLocalMeters.y));
            yield return SceneSettle.Frames();
            Assert.IsTrue(TimedBoarding.Interact(control));
            Assert.AreEqual(ControlMode.Aboard, control.Mode, $"player {player.transform.position}, wheel {control.HelmWorldPosition}");
            yield return null;
        }

        IEnumerator Picture(string name, Vector3 at)
        {
            if (!Pictures) yield break;
            Time.timeScale = 1;
            yield return stage.FrameOn(at);
            yield return SceneSettle.Frames();
            stage.SavePlate(name, stage.Capture());
            Time.timeScale = 1;
            stage.Camera.GetComponent<CameraFollow>().Target = player.transform;
        }

        const string Dory = "boat.dory";
        const string Mussel = "boat.mussel_boat";
        const string Island = "region.st_peters";
        const string WhereSheLies = "The Mussel Boat is at the Nine Mile Creek wharf.";

        Keyboard keyboard;
        KeyboardState keys;
        InputSettings previousSettings, settings;
        float priorDelta;
        BoatController restored;

        // Change the test keyboard at the dynamic input update. A background editor can discard
        // queued device events. The game's own readers still see the press, hold and release.
        void SendKeys()
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
            keyboard.MakeCurrent();
            InputState.Change(keyboard, keys);
        }

        void PlugInTheKeyboard()
        {
            previousSettings = InputSystem.settings;
            settings = Object.Instantiate(previousSettings);
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = settings;
            keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.EnableDevice(keyboard);
            InputSystem.onAfterUpdate += SendKeys;
            priorDelta = Time.captureDeltaTime;
        }

        IEnumerator Tap(Key key)
        {
            keys = new KeyboardState(key);
            yield return null;
            Assert.IsTrue(keyboard[key].isPressed, $"No {key} press reached the game");
            keys = default;
            yield return null;
        }

        /// <summary>
        /// The whole promise of the sale, on the real scenes and with real key presses: buy her, load the
        /// save from the start, walk from St Peters over the bared bar to the Creek, climb aboard, take the
        /// wheel and sail. Then the other saves that can hold her (a night's sleep aboard at sea, asked for by
        /// the call a bunk makes, a quit at sea, and one written with her put down in another region) are loaded
        /// in turn, and each time she lies at the Creek berth and he is ashore on the island that berth can be
        /// walked to from.
        /// </summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator ContinueAcrossTheBar()
        {
            PlugInTheKeyboard();
            yield return BuyAtYard(true);
            ledger.SetFlag(ArrivalOpening.ArrivedFlagKey, true);
            ledger.Save();
            yield return ContinueFromDisk("the purchase");
            var slot = Resources.Load<PlayerBerth>("PlayerBerths/NineMileCreekApron");

            // ---- over the bar on foot: the lowest daylight water of a month, held for the walk ----------------
            double day = GameServices.Config.SecondsPerDay;
            double low = 9 / 24d * day;
            for (int d = 0; d < 28; d++)
            for (int m = 9 * 60; m < 16 * 60; m++)
            {
                double t = day * (d + m / 1440d);
                if (GameServices.Environment.WaterLevelAt(t) < GameServices.Environment.WaterLevelAt(low)) low = t;
            }
            var clock = GameServices.Clock;
            clock.SeekTo(low);
            clock.TimeScale = 0;
            Time.captureDeltaTime = .1f;
            yield return SceneSettle.Frames();
            Assert.Less(GameServices.Environment.WaterLevelAt(low), -1.9f);
            yield return WalkTo(StPetersBuilder.FromNineMileCreekWalkArrivalPos, 2);
            // The drawn bar ends short of the seam on both sides, so the middle is a swim even at this tide.
            float deepest = 0;
            bool Over() => GameServices.CurrentRegionId == slot.RegionId &&
                player.transform.position.x < NineMileCreekMainland.BarTo.x;
            keys = new KeyboardState(Key.A, Key.LeftShift);
            for (int i = 0; i < 1500 && !Over(); i++)
            {
                deepest = Mathf.Max(deepest, TidalWalkability.DepthNow(player.transform.position));
                yield return null;
            }
            keys = default;
            yield return SceneSettle.Frames();
            Debug.Log($"Yard bar crossing: deepest water {deepest:0.00} m, wade {player.WadeDepth} m");
            Assert.IsTrue(Over(), $"Crossing stopped in {GameServices.CurrentRegionId} at {player.transform.position}");
            Assert.IsTrue(restored.gameObject.activeSelf, "She is there when he walks into the Creek");
            Assert.AreEqual(Mussel, restored.Hull.Id);

            // ---- down the ladder, to the wheel, and off -----------------------------------------------------
            yield return WalkTo(NineMileCreekMainland.BarFrom, 2);
            yield return WalkTo(NineMileCreekBuilder.DisembarkPos, .65f);
            var control = Object.FindAnyObjectByType<ControlSwitcher>();
            Assert.IsTrue(control.WithinBoardReach(), $"player {player.transform.position}, boat {restored.transform.position}");
            Assert.That(Vector2.Distance(slot.Centre(restored.Hull), restored.transform.position), Is.LessThan(.5f));
            if (Pictures)
            {
                yield return stage.FrameOn(new Vector2(90, 84));
                yield return SceneSettle.Frames();
                stage.SavePlate("after-continue.png", stage.Capture());
                stage.Camera.GetComponent<CameraFollow>().Target = player.transform;
                Time.timeScale = 1;
            }
            yield return Tap(Key.E);
            for (int i = 0; i < 400 && control.IsBoardingMove; i++) yield return null;
            Assert.AreEqual(ControlMode.OnDeck, control.Mode, $"player {player.transform.position}, boat {restored.transform.position}");
            // Her wheel is inside the wheelhouse: aft along the side deck, round the house, in by its door.
            Time.captureDeltaTime = 1 / 60f;
            yield return WalkOnDeck(new Vector2(-1.5f, .66f));
            yield return WalkOnDeck(new Vector2(-.57f, .45f));
            var door = restored.GetComponentInChildren<BoatCabinDoor>();
            if (!door.IsOpen) yield return Tap(Key.E);
            for (int i = 0; i < 240 && (!door.IsOpen || door.IsCueing); i++) yield return null;
            Assert.IsTrue(door.IsOpen, "E at the wheelhouse door opens it");
            yield return WalkOnDeck(new Vector2(-.57f, 1.35f));
            yield return WalkOnDeck(new Vector2(-.05f, 1.6f));
            Assert.IsTrue(control.TakesTheHelmOnThisPress(), $"player {player.transform.position}, wheel {control.HelmWorldPosition}");
            yield return Tap(Key.E);
            Assert.AreEqual(ControlMode.Aboard, control.Mode);
            Time.captureDeltaTime = .1f;
            Vector2 start = restored.transform.position;
            keys = new KeyboardState(Key.S);
            for (int i = 0; i < 150 && restored.transform.position.x > start.x - 4; i++) yield return null;
            yield return Tap(Key.Z);
            Assert.Less(restored.transform.position.x, start.x - 3);
            keys = new KeyboardState(Key.W, Key.D);
            for (int i = 0; i < 300 && restored.transform.up.y > -.8f; i++) yield return null;
            keys = new KeyboardState(Key.W);
            for (int i = 0; i < 250 && restored.transform.position.y > 65; i++) yield return null;
            keys = default;
            Assert.Less(restored.transform.position.y, 70f, $"Under way at {restored.transform.position}");
            Assert.IsFalse(restored.IsAground);
            float litres = restored.GetComponent<BoatFuelTank>().Litres;
            Assert.Less(litres, 65f, "The run burned fuel");
            Debug.Log($"Yard at sea {restored.transform.position}, {litres} L");
            ledger.Save();
            string atSea = System.IO.Path.ChangeExtension(ledger.SavePath, "sea.json");
            System.IO.File.Copy(ledger.SavePath, atSea, true);

            // ---- the other ways to leave her ----------------------------------------------------------------
            // Asleep aboard: the bunk's request made here, then the real sleep clock and its own write.
            clock.TimeScale = 1;
            Assert.IsTrue(SleepFlow.Begin(new RestSaveRequested("bunk", player.transform.position, 0,
                false, "bunk", true, Mussel, restored.transform.position, restored.transform.eulerAngles.z)));
            SleepFlow.Confirm();
            Assert.IsTrue(SleepFlow.InProgress);
            for (int i = 0; i < 60 && SleepFlow.InProgress; i++) SleepFlow.Tick(1);
            Assert.IsFalse(SleepFlow.InProgress);
            Assert.Greater(SaveStore.Read(ledger.SavePath).GameTimeSeconds, SaveStore.Read(atSea).GameTimeSeconds);
            yield return ContinueFromDisk("a night aboard");

            ledger.Open(atSea);
            yield return ContinueFromDisk("a quit at sea");
            Assert.AreEqual(litres, restored.GetComponent<BoatFuelTank>().Litres, .01f, "What the run burned is still gone");

            // Not sailed or made fast there: the travel code is told she is, and the save is written.
            GameServices.Whereabouts.RestoreBoat(new Whereabouts("region.rice_point", Vector2.zero, 0));
            Assert.AreEqual("region.rice_point", GameServices.Whereabouts.Boat.RegionId);
            ledger.Save();
            yield return ContinueFromDisk("a save with her in another region");
        }

        /// <summary>Continue the save on disk. She must lie at the Creek berth, out of sight, and he must be
        /// told so once.</summary>
        IEnumerator ContinueFromDisk(string from)
        {
            yield return LoadFromDisk(from, Mussel);
            var slot = Resources.Load<PlayerBerth>("PlayerBerths/NineMileCreekApron");
            Assert.AreEqual(Mussel, restored.Hull.Id);
            Assert.AreEqual(slot.RegionId, GameServices.Whereabouts.Boat.RegionId, "She lies in the Creek");
            Assert.That(Vector2.Distance(slot.Centre(restored.Hull), GameServices.Whereabouts.Boat.LocalPosition), Is.LessThan(.01f));
            Assert.IsFalse(restored.gameObject.activeSelf, "She is not in St Peters");
            Assert.AreEqual(1, notices.Count(n => n == WhereSheLies), string.Join(" | ", notices));
        }

        readonly System.Collections.Generic.List<string> notices = new System.Collections.Generic.List<string>();

        /// <summary>Put the core away, load the save on disk from the start scene and press Continue.</summary>
        IEnumerator LoadFromDisk(string from, string inUse)
        {
            string path = ledger.SavePath;
            keys = default;
            held?.Release();
            yield return stage.TearDown();
            stage = new WharfNightStage("StPeters", proof ?? "YardContinue", 640);
            ledger.Open(path);
            Assert.AreEqual(inUse, ledger.Current.ActiveHullId);
            GameServices.Save = ledger;
            notices.Clear();
            void Notice(DevNotice e) => notices.Add(e.Text);
            EventBus.Subscribe<DevNotice>(Notice);
            try
            {
                yield return stage.Load();
                if (ShellFlow.AtTitle) ShellFlow.ContinueGame();
                yield return SceneSettle.Frames();
            }
            finally { EventBus.Unsubscribe<DevNotice>(Notice); }
            player = Object.FindAnyObjectByType<PlayerWalkController>();
            restored = HisBoat();
            Debug.Log($"Yard Continue after {from}: player {GameServices.Whereabouts.Player}, boat {GameServices.Whereabouts.Boat}, notices {string.Join(" | ", notices)}");
            Assert.AreEqual(Island, GameServices.CurrentRegionId);
            Assert.AreEqual(ControlMode.OnFoot, Object.FindAnyObjectByType<ControlSwitcher>().Mode);
            Assert.Less(TidalWalkability.DepthNow(player.transform.position), player.WadeDepth, "He stands ashore");
            Assert.IsFalse(notices.Contains(PlayerBerth.NoticeTooBig) || notices.Contains(PlayerBerth.NoticeAtTheRoads));
        }

        /// <summary>Walk her deck with the keys to a point in her own frame (x to starboard, y to the bow).</summary>
        IEnumerator WalkOnDeck(Vector2 goal)
        {
            const float sole = .8f, near = .05f;
            Transform her = restored.transform;
            float heading = DeckWalkController.DrawnHeadingDegreesOf(her), look = DeckWalkController.BakeElevationDegreesOf(her);
            Vector2 left = goal;
            for (int i = 0; i < 240; i++)
            {
                left = goal - DeckAreaMath.WorldToDeck(player.transform.position - her.position, sole, heading, look);
                if (Mathf.Abs(left.x) < near && Mathf.Abs(left.y) < near) break;
                Vector2 way = DeckAreaMath.DeckToWorld(left, 0, heading, look);
                keys = new KeyboardState();
                if (Mathf.Abs(way.x) > near / 2) keys.Set(way.x > 0 ? Key.D : Key.A, true);
                if (Mathf.Abs(way.y) > near / 2) keys.Set(way.y > 0 ? Key.W : Key.S, true);
                yield return null;
            }
            keys = default;
            yield return null;
            Debug.Log($"Yard deck walk to {goal}, {left} short");
            Assert.Less(left.magnitude, .2f, $"Stopped on deck {left} short of {goal}");
        }

        static KeyboardState Direction(Vector2 delta, bool sprint)
        {
            var state = new KeyboardState();
            if (sprint) state.Set(Key.LeftShift, true);
            if (Mathf.Abs(delta.x) > .4f * Mathf.Abs(delta.y)) state.Set(delta.x > 0 ? Key.D : Key.A, true);
            if (Mathf.Abs(delta.y) > .4f * Mathf.Abs(delta.x)) state.Set(delta.y > 0 ? Key.W : Key.S, true);
            return state;
        }

        /// <summary>Walk with the keys along a planned path: water no deeper than a wade, and clear of walls.</summary>
        IEnumerator WalkTo(Vector2 goal, float arrive)
        {
            var body = player.GetComponent<Rigidbody2D>();
            var foot = player.GetComponent<CircleCollider2D>();
            // A hair under her foot's radius, as the creek loop's own planner has it.
            var planner = new NineMileCreekLoopPlayTests.Planner(body, foot.offset, foot.radius - .02f, player.WadeDepth);
            for (int attempt = 0; attempt < 5; attempt++)
            {
                string why = "";
                var path = attempt == 0 ? planner.Plan(body.position, goal, arrive, 1f, 90, 220000, out why) : null;
                float cell = path != null ? 1f : .5f;
                path ??= planner.Plan(body.position, goal, arrive, .5f, 90, 600000, out why);
                Assert.IsNotNull(path, $"From {body.position}: {why}");
                int k = 0;
                Vector2 checkpoint = body.position;
                for (int i = 0; i < 2500 && Vector2.Distance(body.position, goal) > arrive; i++)
                {
                    float look = cell < 1 ? .7f : 1.7f;
                    while (k + 1 < path.Count && Vector2.Distance(body.position, path[k]) < look) k++;
                    Vector2 aim = k + 1 == path.Count ? goal : path[k];
                    keys = Direction(aim - body.position, Vector2.Distance(body.position, goal) > 3);
                    yield return null;
                    if (i % 30 != 29) continue;
                    if (Vector2.Distance(checkpoint, body.position) < .4f) break;
                    checkpoint = body.position;
                }
                keys = default;
                yield return null;
                Debug.Log($"Yard walk from Continue {body.position} toward {goal} on attempt {attempt}");
                if (Vector2.Distance(body.position, goal) < arrive + .4f) yield break;
            }
            Assert.Fail($"Stalled at {body.position} toward {goal}");
        }

        /// <summary>While the first dory is still on the slip the yard sells no other hull: the book says what to
        /// do first and the purse is not touched.</summary>
        [UnityTest]
        public IEnumerator YardBeforeLaunch()
        {
            beforeLaunch = true;
            yield return BuyAtYard(false);
        }

        bool beforeLaunch;
        bool purchase;
        bool walkedOver;
        // HH_SALE_PROOF names a folder for pictures. It decides about pictures and nothing else.
        bool Pictures => !string.IsNullOrEmpty(proof) && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;
        IEnumerator BuyAtYard(bool island)
        {
            purchase = true;
            proof = System.Environment.GetEnvironmentVariable("HH_SALE_PROOF");
            bool pictures = !island && Pictures;
            yield return TheYard_WalkUpAndTalk_OpensTheBoatBook();
            var book = Object.FindAnyObjectByType<CatalogBookPresenter>();
            const string id = "boat.mussel_boat";
            var boat = Object.FindAnyObjectByType<OwnedFleet>(FindObjectsInactive.Include).GetComponent<BoatController>();
            var slot = Resources.Load<PlayerBerth>("PlayerBerths/NineMileCreekApron");
            if (island)
            {
                GameServices.Whereabouts.RestoreBoat(new Whereabouts("region.st_peters",
                    StPetersBuilder.DoryMooredPos, -StPetersBuilder.DoryMooredHeadingDegrees));
                Assert.IsFalse(boat.gameObject.activeSelf);
            }
            Assert.AreEqual(4, book.Book.Shelf.Count);
            for (int i = 0; i < 4 && book.Book.Current.Id != id; i++)
            {
                book.Book.Move(-1);
                book.Book.Move(0);
            }
            Assert.AreEqual(id, book.Book.Current.Id);
            if (pictures) yield return BookPicture(book, beforeLaunch ? "before-launch.png" : "03-yard-mussel-boat.png");
            int purse = GameServices.Wallet.Money;
            if (beforeLaunch)
            {
                foreach (BuyRow row in book.Book.Shelf)
                    Assert.AreEqual(row.Id == Dory, row.Quote.CanBuy, $"{row.Id} with the dory still on the slip");
                Assert.IsFalse(book.Confirm());
                Assert.AreEqual(CatalogBook.HeldBackStatus, book.Book.StatusFor(book.Book.Current));
                Assert.AreEqual(purse, GameServices.Wallet.Money);
                CollectionAssert.DoesNotContain(ledger.Current.OwnedBoats, id);
                yield break;
            }
            if (keyboard == null) Assert.IsTrue(book.Confirm());
            else yield return Tap(Key.E);
            Assert.AreEqual(purse - 15800, GameServices.Wallet.Money);
            Assert.AreEqual(id, boat.Hull.Id);
            Assert.AreEqual(65, boat.GetComponent<BoatFuelTank>().Litres);
            Assert.That(Vector2.Distance(slot.Centre(boat.Hull), boat.transform.position), Is.LessThan(.1f));
            yield return SceneSettle.Frames();
            Assert.IsTrue(boat.gameObject.activeSelf);
            if (pictures) stage.SavePlate("04-yard-owned.png", stage.Capture());
            Assert.IsTrue(book.Book.Shelf.Single(b => b.Id == id).Quote.Owned);
            book.Close();
            Object.FindAnyObjectByType<DialoguePresenter>().Close();
            Time.timeScale = 1;
            if (island) yield break;
            if (pictures)
            {
                var follow = stage.Camera.GetComponent<CameraFollow>();
                follow.FramingHeld = true;
                follow.SetFraming(boat.Hull.CameraWorldHeightMeters, false);
                yield return BerthPicture(boat, true, true);
                yield return BerthPicture(boat, true, false);
                yield return BerthPicture(boat, false, true);
            }
            yield return BerthPicture(boat, false, false);
            Time.timeScale = 1;
            if (pictures) stage.Camera.GetComponent<CameraFollow>().Target = player.transform;
            yield return NineMileCreekLoopPlayTests.WalkFromYard(player, held, NineMileCreekBuilder.DisembarkPos);
            var control = Object.FindAnyObjectByType<ControlSwitcher>();
            Debug.Log($"Yard walk {player.transform.position} boat {boat.transform.position} reach {control.WithinBoardReach()}");
            Assert.IsTrue(control.BeginInteract());
            Assert.IsTrue(control.IsLadderBoarding);
            Time.timeScale = 3;
            for (float t = 0; t < 35 && control.IsBoardingMove; t += Time.deltaTime) yield return null;
            Assert.AreEqual(ControlMode.OnDeck, control.Mode);
            // As in MusselBoatPlayTests, put the rider on the authored wheel for the helm press.
            player.transform.position = control.HelmWorldPosition;
            control.ConfigureDeckFacing(() => DeckRiderFacingMath.DeckBearingFor(180,
                DeckWalkController.DrawnHeadingDegreesOf(boat.transform)));
            Assert.IsTrue(control.TakesTheHelmOnThisPress(), $"wheel {control.HelmWorldPosition} player {player.transform.position} ladder {control.LooksAtALadderAshore()}");
            Assert.IsTrue(control.BeginInteract());
            Assert.AreEqual(ControlMode.Aboard, control.Mode);
            boat.GetComponent<DevBoatInput>().enabled = false;
            var line = boat.GetComponent<BoatMooring>();
            Assert.IsTrue(MooringCleats.TryFindNearestNow(slot.Face, CleatSide.Shore, boat.Hull.LengthMeters, out var ring));
            void Tie()
            {
                var cleat = boat.GetComponent<BoatCleats>().Published.OrderBy(c =>
                    Vector2.Distance(c.WorldPosition, ring.WorldPosition)).First();
                Assert.IsTrue(line.MakeFast(cleat, ring, boat.Hull.PainterLengthMeters));
                Assert.IsTrue(line.IsMadeFast);
            }
            Tie();
            Assert.IsTrue(line.CastOff());
            // Back up before swinging the bow out of the pocket. Clear the working row
            // under power, then back down to the ladder on the return.
            yield return Sail(boat, new Vector2(82, slot.Centre(boat.Hull).y), -1);
            boat.Stop();
            yield return Sail(boat, new Vector2(110, 71), 1);
            boat.Stop();
            yield return Sail(boat, new Vector2(slot.Face.x, 82), -1);
            boat.Stop();
            Assert.IsTrue(slot.Approach.Contains(boat.transform.position));
            Tie();
            Debug.Log($"Yard return made fast {boat.transform.position}");
            line.CastOff();
        }

        IEnumerator BookPicture(CatalogBookPresenter book, string name, float size = 2)
        {
            typeof(CatalogBookPresenter).GetMethod("Draw", System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance).Invoke(book, null);
            Time.timeScale = 1;
            yield return stage.FrameOn(player.transform.position + Vector3.down);
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>())
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                if (canvas.name != "Catalog_Canvas") continue;
                canvas.GetComponent<UnityEngine.UI.CanvasScaler>().scaleFactor = size;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = stage.Camera;
                canvas.planeDistance = 1;
                canvas.sortingLayerID = SortingLayer.layers.Last().id;
                canvas.sortingOrder += 30000;
            }
            yield return SceneSettle.Frames();
            stage.SavePlate(name, stage.Capture());
        }

        IEnumerator Sail(BoatController boat, Vector2 target, int thrust)
        {
            var body = boat.GetComponent<Rigidbody2D>();
            Time.timeScale = 3;
            for (int i = 0; i < 2400; i++)
            {
                Vector2 offset = target - body.position;
                if (thrust > 0 ? body.position.x >= target.x : offset.magnitude < 1.25f) yield break;
                float angle = Vector2.SignedAngle(boat.transform.up, offset * thrust);
                float desired = thrust > 0 && body.position.y > 78 ? -150 : body.rotation + angle;
                angle = Mathf.DeltaAngle(body.rotation, desired);
                boat.SetControl(thrust * Mathf.Clamp(offset.magnitude / 6, .35f, .8f),
                    Mathf.Clamp((-angle + body.angularVelocity * .35f) / 18, -1, 1));
                Assert.IsFalse(boat.IsAground, $"Grounded at {body.position} on the way to {target}");
                yield return new WaitForFixedUpdate();
            }
            Assert.Fail($"Did not reach {target} from {body.position}");
        }

        IEnumerator BerthPicture(BoatController boat, bool night, bool high)
        {
            string name = (night ? (high ? "08-night-high" : "07-night-low") : (high ? "06-day-high" : "05-day-low")) + "-berth.png";
            var clock = GameServices.Clock;
            double day = GameServices.Config.SecondsPerDay;
            double best = 0;
            float extreme = float.NegativeInfinity;
            for (int i = 0; i < 56; ++i)
            for (int j = night ? 0 : 8 * 60; j <= (night ? 4 : 17) * 60; ++j)
            {
                double t = day * (i + j / 1440.0);
                float value = (high ? 1 : -1) * GameServices.Environment.WaterLevelAt(t);
                if (value > extreme) { best = t; extreme = value; }
            }
            Time.timeScale = 1;
            clock.TimeScale = 1;
            clock.SeekTo(best);
            yield return new WaitForSeconds(.45f);
            clock.TimeScale = 0;
            clock.SeekTo(best);
            yield return SceneSettle.Frames();
            if (!Pictures || stage.Camera == null) yield break;
            yield return stage.ReFrameOn(new Vector2(92, 84));
            yield return SceneSettle.Frames();
            stage.SavePlate(name, stage.Capture());
            Debug.Log($"Yard proof {name} water {GameServices.Environment.WaterLevelAt(best)} time {best} boat {boat.transform.position}");
            Assert.IsFalse(boat.GetComponentInChildren<HullTideRide>().IsAgroundNow());
        }

        IEnumerator Load()
        {
            Assert.That(System.Environment.GetEnvironmentVariable(SaveStore.TestRunSaveVariable), Is.Not.Null.And.Not.Empty,
                "the run must save under its own path, never the shared save");
            stage = !purchase ? new WharfNightStage("NineMileCreek", "NmcVendorAnchors")
                : new WharfNightStage("StPeters", proof ?? "YardSale", 640);
            yield return stage.Load();
            if (purchase)
            {
                if (!walkedOver)
                {
                    yield return SceneSettle.Load("NineMileCreek", LoadSceneMode.Single);
                    ShellFlow.Reset();
                    GameServices.OpeningCinematicRunning = false;
                    yield return stage.SetNight(14f);
                    var boat = Object.FindAnyObjectByType<OwnedFleet>(FindObjectsInactive.Include).GetComponent<BoatController>();
                    var slot = Resources.Load<PlayerBerth>("PlayerBerths/NineMileCreekApron");
                    GameServices.Whereabouts.RestoreBoat(new Whereabouts(slot.RegionId, slot.Centre(boat.Hull), -slot.Heading));
                }
                ledger = Object.FindAnyObjectByType<SaveService>();
                Assert.IsNotNull(ledger);
                priorPath = ledger.SavePath;
                Assert.AreEqual(SaveStore.ActivePath, priorPath);
                Assert.AreNotEqual(SaveStore.DefaultPath, priorPath);
                priorSave = GameServices.Save;
                GameServices.Save = ledger;
                ledger.Open(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(priorPath),
                    "yard-" + TestContext.CurrentContext.Test.MethodName + ".json"));
                var record = (Action<BoatPurchased>)Delegate.CreateDelegate(typeof(Action<BoatPurchased>), ledger, "OnBoatPurchased");
                EventBus.Unsubscribe(record);
                EventBus.Subscribe(record);
                if (beforeLaunch) SlipDoryStory.BeginForNewGame(ledger);
                if (walkedOver)
                {
                    // The game as he plays it: Continue on the island, then over to the Creek on foot, with
                    // the island and whatever boat he has there still loaded behind him.
                    var helm = (Action<ActiveBoatChanged>)Delegate.CreateDelegate(typeof(Action<ActiveBoatChanged>), ledger, "OnActiveBoatChanged");
                    EventBus.Unsubscribe(helm);
                    EventBus.Subscribe(helm);
                    if (!beforeLaunch) (ledger.Current.OwnedBoats, ledger.Current.ActiveHullId) =
                        (new System.Collections.Generic.List<string> { Dory }, Dory);
                    ledger.SetFlag(ArrivalOpening.ArrivedFlagKey, true);
                    if (ShellFlow.AtTitle) ShellFlow.ContinueGame();
                    else EventBus.Publish(new GameLoaded());
                    yield return SceneSettle.Frames();
                    yield return stage.SetNight(14f);
                    yield return WalkOver("region.nine_mile_creek", "NineMileCreek", NineMileCreekBuilder.BarArrivalKey);
                }
                else if (beforeLaunch) EventBus.Publish(new GameLoaded());
                GameServices.Wallet.Add(20000);
            }
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();
            player = Object.FindAnyObjectByType<PlayerWalkController>();
            Assert.That(player, Is.Not.Null, "the creek has a player on foot");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (keyboard != null)
            {
                InputSystem.onAfterUpdate -= SendKeys;
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings = previousSettings;
                Object.Destroy(settings);
                keyboard = null;
                Time.captureDeltaTime = priorDelta;
            }
            beforeLaunch = false;
            purchase = false;
            walkedOver = false;
            held?.Release();
            if (player != null) player.ConfigureWalkInput(null);
            Time.timeScale = 1f;
            if (stage != null) yield return stage.TearDown();
            if (ledger != null && priorPath != null)
            {
                ledger.Open(priorPath);
                GameServices.Save = priorSave;
                ledger = null;
                priorPath = null;
            }
            proof = null; stage = null; player = null; held = null;
        }

        [UnityTest]
        public IEnumerator TheHarbourOffice_WalkUpAndTalk_OpensTheLicenceBook() =>
            WalkUpTalkAndBrowse(NineMileCreekWharfLandSide.OfficeVendorName, "seller.nmc_harbourmaster", "Harbourmaster", CatalogSection.Gear);

        [UnityTest]
        public IEnumerator TheYard_WalkUpAndTalk_OpensTheBoatBook() =>
            WalkUpTalkAndBrowse(NineMileCreekWharfYard.CatalogueName, "seller.nmc_yard", "Yard hand", CatalogSection.Boats);

        [UnityTest]
        public IEnumerator Hector_WalkUpAndTalk_OpensTheOutboardBook() =>
            WalkUpTalkAndBrowse("HectorBernard", "seller.hectors_barrel", "Hector Bernard", CatalogSection.Boats);

        IEnumerator WalkUpTalkAndBrowse(string anchorName, string sellerId, string speaker, CatalogSection section)
        {
            yield return Load();
            Interactable anchor = Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude)
                .SingleOrDefault(i => i.gameObject.name == anchorName);
            Assert.That(anchor, Is.Not.Null, $"{anchorName} carries a live Interactable");
            var interactor = Object.FindAnyObjectByType<WorldInteractor>();
            Assert.That(interactor, Is.Not.Null, "the creek has a dialogue driver");
            var bubble = Object.FindAnyObjectByType<DialoguePresenter>();
            var book = Object.FindAnyObjectByType<CatalogBookPresenter>();
            Assert.That(bubble != null && book != null, Is.True, "the creek's DialogueUI carries the bubble and the wares book");

            // ---- walk up: a real foot walk from a clear standoff, facing the counter ---------------------------
            var body = player.GetComponent<Rigidbody2D>();
            var foot = player.GetComponent<CircleCollider2D>();
            Vector2 at = anchor.transform.position;
            Vector2 toward = ClearApproach(at, anchor.transform, foot.offset, foot.radius + 0.05f);
            body.position = at - toward * Standoff; body.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms(); yield return null;
            Time.timeScale = 4f;
            held = new HeldWalkIntents(); player.ConfigureWalkInput(held);
            int steps = 0, still = 0;
            Vector2 last = body.position;
            while (Vector2.Distance(body.position, at) > Arrived && steps++ < 900 && still < 30)
            {
                held.Walk(toward); yield return new WaitForFixedUpdate();
                still = (body.position - last).sqrMagnitude < 1e-6f ? still + 1 : 0;
                last = body.position;
            }
            held.Release(); Time.timeScale = 1f;
            for (int i = 0; i < 3; i++) yield return null;
            float d = Vector2.Distance(player.transform.position, at);
            TestContext.WriteLine($"{anchorName}: walked {steps} steps toward ({toward.x:0}, {toward.y:0}); " +
                                  $"{d:0.###} m from the counter, facing {player.CurrentFacing}");
            Assert.That(interactor.Nearest, Is.SameAs(anchor), $"the interactor offers {anchorName} once the walk arrives ({d:0.###} m)");

            // ---- interact: one press, the role speaks -------------------------------------------------------
            Assert.That(interactor.BeginInteract(), Is.True, "the press is spent on the counter");
            yield return null;
            Assert.That(bubble.IsShowing, Is.True, "the conversation is up");
            Assert.That(anchor.Speaker, Is.EqualTo(speaker), "the nameplate is the role");
            for (int press = 0; press < 12 && !bubble.IsChoosing; press++) { interactor.BeginInteract(); yield return null; }
            Assert.That(bubble.IsChoosing, Is.True, "the lines reach the rows");
            int browse = bubble.Options.ToList().FindIndex(o => o.CatalogSellerId == sellerId);
            Assert.That(browse, Is.GreaterThanOrEqualTo(0), $"a row browses {sellerId}");
            for (int guard = 0; guard < 16 && bubble.SelectedOption != browse; guard++)
            {
                bubble.MoveSelection(-1f); bubble.MoveSelection(0f);
            }
            Assert.That(bubble.SelectedOption, Is.EqualTo(browse), "the cursor reaches the browse row");

            // ---- the trade menu opens ------------------------------------------------------------------------
            interactor.BeginInteract();
            yield return null; yield return null;
            Assert.That(CatalogBookPresenter.IsOpen, Is.True, "the wares book opens");
            Assert.That(book.SellerId, Is.EqualTo(sellerId), "it is this counter's book");
            Assert.That(book.Book.Shelf.Count, Is.GreaterThan(0), "the book has wares on it");
            Assert.That(book.Book.Section, Is.EqualTo(section), "it opens on the counter's shelf");
            Assert.That(bubble.IsAwaitingCatalog, Is.True, "the conversation holds under the book");
            TestContext.WriteLine($"{anchorName}: {sellerId} book open on {book.Book.Section}, {book.Book.Shelf.Count} rows");
        }

        /// <summary>The first side (south, north, west, east) from which a body-wide walk to the counter is clear of
        /// walls for the whole standoff, overshoot included, so the walk tests reach, not a path finder. The check
        /// follows the feet: the foot circle sits at <paramref name="footOffset"/> from the transform, so walking
        /// south the feet lead and walking north they trail. Bumping the counter's own body ends the walk, and
        /// the reach assertion then judges where it ended.</summary>
        Vector2 ClearApproach(Vector2 at, Transform counter, Vector2 footOffset, float radius)
        {
            foreach (Vector2 toward in new[] { Vector2.up, Vector2.down, Vector2.right, Vector2.left })
            {
                bool clear = true;
                for (float s = Arrived - Overshoot; s <= Standoff && clear; s += 0.1f)
                    clear = !Physics2D.OverlapCircleAll(at - toward * s + footOffset, radius)
                        .Any(c => !c.isTrigger && !c.transform.IsChildOf(player.transform) && !c.transform.IsChildOf(counter));
                if (clear) return toward;
            }
            Assert.Fail($"no side of ({at.x:0.##}, {at.y:0.##}) has a clear {Standoff} m approach");
            return Vector2.zero;
        }
    }
}
#endif
