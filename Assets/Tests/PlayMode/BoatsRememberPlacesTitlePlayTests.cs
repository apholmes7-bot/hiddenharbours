#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The player's boats over the way every game is opened: the island stands behind the title with his save already
    /// read, and only Continue or New Game begins it. The save is a file of the test's own.
    /// </summary>
    public class BoatsRememberPlacesTitlePlayTests
    {
        const string Region = "region.st_peters", Dory = "boat.dory", Punt = "boat.punt", Cod = "fish.atlantic_cod";
        static readonly Vector2 PuntLies = new Vector2(214f, -30f), Mooring = new Vector2(237.5f, 7.502202f);

        string _path, _previousPath;
        SaveService _saveService;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Path.GetTempPath(), "hh_boats_title_" + Guid.NewGuid().ToString("N"), "fixture.json");
            Directory.CreateDirectory(Path.GetDirectoryName(_path));
            _previousPath = System.Environment.GetEnvironmentVariable(SaveStore.TestRunSaveVariable);
            Assert.IsNotEmpty(_previousPath, "the test runner must redirect saves before the fixture starts");
            System.Environment.SetEnvironmentVariable(SaveStore.TestRunSaveVariable, _path);
            GameServices.CatchFactory ??= new SpeciesCatchItemFactory();     // an earlier fixture's reset clears it
            _saveService = Object.FindAnyObjectByType<SaveService>();
            Assert.IsNotNull(_saveService, "the running game's save service must be available");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            ShellPause.Resume();
            ShellRestart.DestroyPersistentCore();
            yield return null;
            Scene empty = SceneManager.CreateScene("AfterBoatsTitle" + Time.frameCount);
            SceneManager.SetActiveScene(empty);
            foreach (string name in new[] { "EastWater", "NineMileCreek", "StPeters" })
            {
                Scene scene = SceneManager.GetSceneByName(name);
                if (scene.IsValid() && scene.isLoaded) yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(scene);
            }
            GameServices.Reset();
            ShellFlow.Reset();
            System.Environment.SetEnvironmentVariable(SaveStore.TestRunSaveVariable, _previousPath);
            if (_saveService != null && !string.IsNullOrEmpty(_previousPath))
            {
                _saveService.Open(_previousPath);
                GameServices.Save = _saveService;
            }
        }

        static SaveData PuntAndDory()
        {
            SaveData save = SaveMigration.NewGame();
            save.OwnedBoats = new List<string> { Dory, Punt };
            save.RepairedBoats = new List<string> { Dory, Punt };
            save.ActiveHullId = Punt;
            save.OnboardingFlags.Add(new SaveFlag(ArrivalOpening.ArrivedFlagKey, true));
            return save;
        }

        void Write(SaveData save) => File.WriteAllText(_path, SaveSerialization.ToJson(save));

        static string Now => SaveSerialization.ToJson(GameServices.Save.Current);

        /// <summary>The game as it is started: the island behind the title, with the file read.</summary>
        IEnumerator StartAtTheTitle(float secondsBetween = 0f)
        {
            ShellRestart.DestroyPersistentCore();
            yield return null;
            _saveService.Open(_path);
            GameServices.Save = _saveService;
            string read = Now;
            // However long the island takes to load: until its title is up the phase still says that somebody is playing.
            for (float until = Time.realtimeSinceStartup + secondsBetween; Time.realtimeSinceStartup < until;)
            {
                Assert.AreEqual(ShellPhase.Playing, ShellFlow.Phase, "premise");
                yield return null;
            }
            LogAssert.ignoreFailingMessages = true;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load("StPeters", LoadSceneMode.Single);
            for (int i = 0; i < 40; i++) yield return null;
            Assert.IsTrue(ShellFlow.AtTitle, "the title is up");
            Assert.AreEqual(read, Now, "nothing of the save has changed while the title is up");
        }

        static IEnumerator Continue()
        {
            ShellFlow.ContinueGame();
            for (int i = 0; i < 6; i++) yield return null;
            LogAssert.ignoreFailingMessages = false;
        }

        /// <summary>The notebook outlives the world: between a game that is over and the next title nobody stands anywhere,
        /// and where the last one stood is not written into the save that is open by then.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator BetweenTwoGames_TheShoreOfTheLastOne_IsNotWrittenInTheNext()
        {
            Write(PuntAndDory());
            yield return StartAtTheTitle();
            yield return Continue();
            for (float until = Time.realtimeSinceStartup + 30f; NotebookPresenter.Instance.Whereabouts.ShoreRegion != Region
                 && Time.realtimeSinceStartup < until;) yield return null;
            Assert.AreEqual(Region, NotebookPresenter.Instance.Whereabouts.ShoreRegion, "he has stood ashore in the first game");
            string reached = ReachedRegions.FlagFor(Region);
            for (float until = Time.realtimeSinceStartup + 10f; !GameServices.Save.GetFlag(reached)
                 && Time.realtimeSinceStartup < until;) yield return null;
            Assert.IsTrue(GameServices.Save.GetFlag(reached), "and that is written down in it");

            Write(PuntAndDory());                                   // another game, which has been nowhere yet
            yield return StartAtTheTitle(secondsBetween: 3f);       // longer than the book waits between two looks
            Assert.IsFalse(GameServices.Save.GetFlag(reached), "nobody has stood anywhere in this one");
        }

        /// <summary>On her deck already if he slept aboard; else he wakes ashore, and walks to where she lies.</summary>
        static IEnumerator ToThePunt(bool sleptAboard)
        {
            Assert.AreEqual(Punt, GameServices.Save.Current.ActiveHullId, "his boat is the one he sailed last");
            if (!sleptAboard)
            {
                GameServices.PlayerTransform.position = PuntLies + new Vector2(-2f, 0f);
                Physics2D.SyncTransforms();
                for (int i = 0; i < 3; i++) yield return null;
            }
            Assert.AreEqual(Punt, InUse.Hull.Id, "the boat he sailed last");
        }

        static OwnedFleet Fleet => Object.FindObjectsByType<OwnedFleet>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single();
        static BoatController InUse => Fleet.GetComponent<BoatController>();
        static PlayerBoats Boats => Object.FindFirstObjectByType<PlayerBoats>();

        static CarriableBucket BucketWith(string id) => Object
            .FindObjectsByType<CarriableBucket>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Single(b => ((ISavedCarriable)b).SaveInstanceId == id);

        /// <summary>A day's game with the punt: two cod in her, a bucket with one more on her deck, and a rest.</summary>
        IEnumerator APlayedDay(Action<string> bucketId, bool sleptAboard)
        {
            SaveData save = PuntAndDory();
            BoatPlaceRows.Put(save, new BoatPlaceDto { BoatId = Punt, RegionId = Region, X = PuntLies.x, Y = PuntLies.y });
            BoatPlaceRows.Put(save, new BoatPlaceDto { BoatId = Dory, RegionId = Region, X = Mooring.x, Y = Mooring.y, Heading = 90f });
            if (sleptAboard)
                RestLocker.StampPlace(save, new SleepPlace(new RestAnchor(Region, PuntLies, 0), "bunk", 100.0, true, Punt,
                                                           Region, PuntLies, 0f));
            Write(save);
            yield return StartAtTheTitle();
            yield return Continue();
            yield return ToThePunt(sleptAboard);
            var hold = InUse.GetComponent<ShipHold>();
            for (int i = 0; i < 2; i++)
            {
                Assert.IsTrue(GameServices.CatchFactory.TryCreate(Cod, out CatchItem fish));
                Assert.IsTrue(hold.TryAdd(fish));
            }
            CarriableBucket bucket = Object.FindObjectsByType<CarriableBucket>(FindObjectsSortMode.None)
                .First(b => !string.IsNullOrEmpty(((ISavedCarriable)b).SaveInstanceId));
            Assert.IsTrue(GameServices.CatchFactory.TryCreate(Cod, out CatchItem another));
            Assert.IsTrue(bucket.TryAdd(another));
            InUse.GetComponent<DeckSetDownHost>().Restore(bucket, new Vector3(0f, -0.4f, 0.3f), 0f, bucket.transform.parent);
            bucketId(((ISavedCarriable)bucket).SaveInstanceId);
            GameServices.Save.Save();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Continue_KeepsTheCatchAndTheDeck_OfABoatThatIsNotTheDory([Values(true, false)] bool sleptAboard)
        {
            string id = null;
            yield return APlayedDay(b => id = b, sleptAboard);
            for (int session = 0; session < 2; session++)
            {
                yield return StartAtTheTitle();
                yield return Continue();
                Assert.AreEqual(2, GameServices.Save.Current.BoatHoldCatch.Sum(c => c.Quantity), "her catch is in the save");
                yield return ToThePunt(sleptAboard);
                Assert.AreEqual(2, InUse.GetComponent<ShipHold>().UsedUnits, "her catch is in her");
                CarriableBucket bucket = BucketWith(id);
                Assert.IsTrue(InUse.GetComponent<DeckSetDownHost>().Holds(bucket), "her bucket is on her deck");
                Assert.AreEqual(1, bucket.UsedUnits, "with the fish in it");
                Assert.Less(Vector2.Distance(PuntLies, InUse.transform.position), 0.05f, "and she lies where she lay");
                Assert.IsNotNull(Boats.DrawingOf(Dory), "and so does the dory");
                GameServices.Save.Save();
            }
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator ABucketOnTheBoatHeIsNotUsing_IsThereOnce_AfterTheTitle()
        {
            string id = null;
            yield return APlayedDay(b => id = b, false);
            GameServices.PlayerTransform.position = Mooring + new Vector2(0f, -2f);
            Physics2D.SyncTransforms();
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(Dory, InUse.Hull.Id, "he is beside the dory");
            Assert.IsTrue(Boats.DrawingOf(Punt).Deck.Holds(BucketWith(id)), "his bucket is on the punt");
            GameServices.Save.Save();
            yield return StartAtTheTitle();
            yield return Continue();
            CarriableBucket bucket = BucketWith(id);    // one, and only one
            yield return ToThePunt(false);
            Assert.IsTrue(InUse.GetComponent<DeckSetDownHost>().Holds(bucket), "still on the punt");
            Assert.AreEqual(1, bucket.UsedUnits, "with its fish");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheBoatThatBringsHimOver_DoesNotBecomeHis()
        {
            SaveData save = PuntAndDory();
            save.OnboardingFlags.Clear();
            Write(save);
            yield return StartAtTheTitle();
            yield return Continue();
            for (int i = 0; i < 600 && !(GameServices.OpeningCinematicRunning
                 && Object.FindFirstObjectByType<ControlSwitcher>() != null && Skippers() != null); i++) yield return null;
            Assert.IsNotNull(Skippers(), "he is being brought over");
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(Punt, GameServices.Save.Current.ActiveHullId, "his boat is still the one he sailed last");
            CollectionAssert.AreEquivalent(new[] { Dory, Punt }, GameServices.Save.Current.OwnedBoats, "and hers is not among his");
        }

        static BoatController Skippers() => Object.FindObjectsByType<BoatController>(FindObjectsSortMode.None)
            .FirstOrDefault(b => b.name.StartsWith("ArrivalBoat_", StringComparison.Ordinal));

        [UnityTest, Timeout(300000)]
        public IEnumerator NewGame_FromATitleWithAnotherGameBehindIt_BeginsWithNothingOfIts()
        {
            string id = null;
            yield return APlayedDay(b => id = b, true);
            yield return StartAtTheTitle();
            ShellFlow.StartNewGame();
            for (int i = 0; i < 6; i++) yield return null;
            LogAssert.ignoreFailingMessages = false;
            Assert.AreEqual(Dory, InUse.Hull.Id, "the hull a new game begins with");
            Assert.AreEqual(0, InUse.GetComponent<ShipHold>().UsedUnits);
            Assert.AreEqual(0, GameServices.Save.Current.BoatHoldCatch.Count);
            Assert.IsFalse(GameServices.Save.Current.OwnedBoats.Contains(Punt));
            Assert.IsEmpty(GameServices.Save.Current.BoatPlaces);
            Assert.IsEmpty(GameServices.Save.Current.DeckItems);
            Assert.IsNull(Boats.DrawingOf(Punt));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheDinghyAndTheDory_BothKeepTheirPlaces_OverANightAndALoad([Values(true, false)] bool doryOnTheSlip)
        {
            const string dinghy = "boat.sailing_dinghy";
            BoatHomeDef home = Resources.LoadAll<BoatHomeDef>(BoatHomeDef.ResourcesFolder).Single(h => h.BoatId == dinghy);
            SaveData save = SaveMigration.NewGame();
            save.OwnedBoats = doryOnTheSlip ? new List<string> { dinghy } : new List<string> { Dory, dinghy };
            save.RepairedBoats = new List<string>(save.OwnedBoats);
            save.ActiveHullId = doryOnTheSlip ? "" : Dory;      // bought, and not yet stepped aboard
            save.OnboardingFlags.Add(new SaveFlag(ArrivalOpening.ArrivedFlagKey, true));
            Write(save);
            if (doryOnTheSlip)
            {
                _saveService.Open(_path);
                SlipDoryStory.BeginForNewGame(_saveService);
                _saveService.Save();
            }
            for (int session = 0; session < 3; session++)
            {
                yield return StartAtTheTitle();
                yield return Continue();
                Vector2 at = InUse.Hull.Id == dinghy ? (Vector2)InUse.transform.position : new Vector2(Boats.PlaceOf(dinghy).X, Boats.PlaceOf(dinghy).Y);
                Assert.Less(Vector2.Distance(home.Position, at), 0.3f, "the dinghy lies by the slip");
                Assert.AreEqual(doryOnTheSlip ? dinghy : Dory, InUse.Hull.Id);
                Assert.IsTrue(InUse.gameObject.activeInHierarchy);
                Assert.AreEqual(doryOnTheSlip, SlipDoryStory.IsOnTheSlip(GameServices.Save));
                FishingAsANewPlayerPlayTests.FittingsAreDrawn(InUse.Hull.Id == dinghy ? InUse.gameObject : Boats.DrawingOf(dinghy).gameObject,
                    "after load " + session, FishingAsANewPlayerPlayTests.HerSail);
                if (!doryOnTheSlip) Assert.Less(Vector2.Distance(Mooring, InUse.transform.position), 1f, "the dory at the pier head");
                GameServices.Clock.SeekTo(GameServices.Clock.TotalSeconds + GameServices.Config.SecondsPerDay * 0.77f);
                for (int i = 0; i < 20; i++) yield return null;
                GameServices.Save.Save();
            }
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator ABoatBoughtAndLeftBeforeTheFirstRest_IsStillSomewhere()
        {
            // As if the punt had been bought yesterday: no place kept, no rest since, and he walks up to the dory.
            Write(PuntAndDory());
            yield return StartAtTheTitle();
            yield return Continue();
            Assert.IsTrue(GameServices.CatchFactory.TryCreate(Cod, out CatchItem fish));
            Assert.IsTrue(InUse.GetComponent<ShipHold>().TryAdd(fish));
            GameServices.Whereabouts.RestoreBoat(new Whereabouts(Region, PuntLies, 0f));
            for (int i = 0; i < 3; i++) yield return null;
            GameServices.PlayerTransform.position = Mooring + new Vector2(0f, -2f);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(Dory, InUse.Hull.Id, "beside the dory");
            GameServices.Save.Current.ActiveHullId = Dory;      // aboard her
            GameServices.Save.Save();

            yield return StartAtTheTitle();
            yield return Continue();
            Assert.IsNotNull(Boats.PlaceOf(Punt), "the punt is somewhere");
            CollectionAssert.Contains(GameServices.Save.Current.OwnedBoats, Punt);
            int cod = GameServices.Save.Current.BoatHoldCatch.Sum(c => c.Quantity)
                      + GameServices.Save.Current.StoredContainers.Sum(c => c.Catch.Sum(h => h.Quantity));
            Assert.AreEqual(1, cod, "with the cod that was in her");
        }

        // ---- a boat is bought --------------------------------------------------------------------------

        static void PutAboard(ShipHold hold, int cod)
        {
            for (int i = 0; i < cod; i++)
            {
                Assert.IsTrue(GameServices.CatchFactory.TryCreate(Cod, out CatchItem fish));
                Assert.IsTrue(hold.TryAdd(fish));
            }
        }

        static int FishAboard => Object.FindObjectsByType<ShipHold>(FindObjectsInactive.Include, FindObjectsSortMode.None).Sum(h => h.UsedUnits);

        static int FishInTheSave => (GameServices.Save.Current.BoatHoldCatch?.Sum(c => c.Quantity) ?? 0)
            + (GameServices.Save.Current.StoredContainers?.Sum(c => c.Catch?.Sum(h => h.Quantity) ?? 0) ?? 0);

        static void AllTheFish(int expected, string when)
        {
            Assert.AreEqual(expected, FishAboard, when + ": in his boats");
            Assert.AreEqual(expected, FishInTheSave, when + ": in the save");
        }

        static IEnumerator Beside(Vector2 at)
        {
            GameServices.PlayerTransform.position = at;
            Physics2D.SyncTransforms();
            for (int i = 0; i < 3; i++) yield return null;
        }

        /// <summary>The dory in use and the punt, each at her place, both his.</summary>
        IEnumerator BothHis(Action<SaveData> also = null)
        {
            SaveData save = PuntAndDory();
            also?.Invoke(save);
            save.ActiveHullId = Dory;
            BoatPlaceRows.Put(save, new BoatPlaceDto { BoatId = Punt, RegionId = Region, X = PuntLies.x, Y = PuntLies.y });
            BoatPlaceRows.Put(save, new BoatPlaceDto { BoatId = Dory, RegionId = Region, X = Mooring.x, Y = Mooring.y, Heading = 270f });
            Write(save);
            yield return StartAtTheTitle();
            yield return Continue();
            yield return Beside(Mooring + new Vector2(0f, -2f));
            Assert.AreEqual(Dory, InUse.Hull.Id);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator ABoatBought_WhileHeStandsBesideAnother_TakesNothingOfHers_AndDoublesNoFish(
            [Values(true, false)] bool toABerth)
        {
            yield return BothHis(s =>
            {
                PotLocker.AddOwned(s, "trap.lobster", 2);
                DeckPotRows.Write(s, HalfWorked(Dory, "dorys"));
                DeckPotRows.Write(s, HalfWorked(Punt, "punts"));
            });
            PutAboard(InUse.GetComponent<ShipHold>(), 2);
            Assert.IsTrue(InUse.GetComponent<DeckIceBox>().TryAddIce(1));
            PutAboard(Boats.DrawingOf(Punt).Hold, 1);
            yield return Beside(PuntLies + new Vector2(-2f, 0f));
            Assert.AreEqual(Punt, InUse.Hull.Id, "he stands beside the punt");
            Assert.AreEqual(Dory, GameServices.Save.Current.ActiveHullId, "and the dory is his boat");
            AllTheFish(3, "before");
            CarriableBucket bucket = Object.FindObjectsByType<CarriableBucket>(FindObjectsSortMode.None)
                .First(b => !string.IsNullOrEmpty(((ISavedCarriable)b).SaveInstanceId));
            string bucketId = ((ISavedCarriable)bucket).SaveInstanceId;
            InUse.GetComponent<DeckSetDownHost>().Restore(bucket, new Vector3(0f, -0.4f, 0.3f), 0f, bucket.transform.parent);
            var tank = InUse.GetComponent<BoatFuelTank>();
            Assert.IsTrue(tank.HasTank, "the punt has a motor");
            float fuel = tank.CapacityLitres * 0.25f;
            tank.SetLitres(fuel);
            ThePuntHasHerThings(bucketId, fuel, "before");

            ShipwrightOffer offer = UnityEditor.AssetDatabase.FindAssets("t:ShipwrightOffer")
                .Select(g => UnityEditor.AssetDatabase.LoadAssetAtPath<ShipwrightOffer>(UnityEditor.AssetDatabase.GUIDToAssetPath(g)))
                .Where(o => Fleet.HullById(o.BoatId) != null && o.BoatId != Dory && o.BoatId != Punt && !o.StartsDamaged
                            && string.IsNullOrEmpty(o.DeliveryBerthId) != toABerth)
                .OrderBy(o => o.BoatId, StringComparer.Ordinal).First();
            var yard = new GameObject("Yard").AddComponent<Shipwright>();
            GameServices.Wallet.TrySpend(GameServices.Wallet.Money);
            GameServices.Wallet.Add(offer.Price - 1);
            Assert.IsFalse(yard.TryBuy(offer, GameServices.Wallet), "one short, and the sale is refused");
            for (int i = 0; i < 5; i++) yield return null;
            Assert.AreEqual(offer.Price - 1, GameServices.Wallet.Money);
            Assert.AreEqual(Punt, InUse.Hull.Id, "he still stands beside the punt");
            Assert.AreEqual(Dory, GameServices.Save.Current.ActiveHullId, "and the dory is still his boat");
            CollectionAssert.AreEquivalent(new[] { Dory, Punt }, GameServices.Save.Current.OwnedBoats);
            AllTheFish(3, "after the refused sale");
            ThePuntHasHerThings(bucketId, fuel, "after the refused sale");

            GameServices.Wallet.Add(1);
            Assert.IsTrue(yard.TryBuy(offer, GameServices.Wallet), "he buys " + offer.BoatId);
            Object.Destroy(yard.gameObject);
            for (int i = 0; i < 5; i++) yield return null;

            AllTheFish(3, "after the sale");
            ThePuntHasHerThings(bucketId, fuel, "after the sale");
            Assert.AreEqual(1, GameServices.Save.Current.BoatIce.Count, "and his ice is there once");
            LaidUpBoat punt = Boats.DrawingOf(Punt);
            Transform hers = punt != null ? punt.transform : InUse.transform;
            Assert.IsTrue(punt != null || InUse.Hull.Id == Punt, "the punt is there");
            Assert.Less(Vector2.Distance(PuntLies, hers.position), 0.05f, "the boat he only stood beside lies where she lay");
            Assert.AreEqual(1, hers.GetComponent<ShipHold>().UsedUnits, "with her own fish in her");
            BoatPlaceDto dory = Boats.PlaceOf(Dory);
            Assert.AreEqual(Region, dory.RegionId, "the dory did not leave the island");
            Assert.Less(Vector2.Distance(Mooring, new Vector2(dory.X, dory.Y)), toABerth ? 0.5f : 41f, "she lies where she lay, or close by");
            CollectionAssert.IsSubsetOf(new[] { Dory, Punt, offer.BoatId }, GameServices.Save.Current.OwnedBoats);
            Assert.AreEqual(offer.BoatId, GameServices.Save.Current.ActiveHullId);

            for (int session = 0; session < 2; session++)
            {
                GameServices.Save.Save();
                yield return StartAtTheTitle();
                yield return Continue();
                AllTheFish(3, "after load " + session);
                Assert.AreEqual(1, GameServices.Save.Current.BoatIce.Count, "his ice, after load " + session);
                yield return Beside(PuntLies + new Vector2(-2f, 0f));
                Assert.AreEqual(Punt, InUse.Hull.Id);
                Assert.AreEqual(1, InUse.GetComponent<ShipHold>().UsedUnits, "the punt has her own fish, after load " + session);
                AllTheFish(3, "beside the punt, after load " + session);
                ThePuntHasHerThings(bucketId, fuel, "after load " + session);
            }
        }

        /// <summary>Her pot with one picked out of two, her bucket and her fuel. The pot from the dory is on his own boat,
        /// which after a sale is the bought one: what he was working on comes with him, as his catch does.</summary>
        static void ThePuntHasHerThings(string bucketId, float fuel, string when)
        {
            LaidUpBoat laid = Boats.DrawingOf(Punt);
            Assert.IsTrue(laid != null || InUse.Hull.Id == Punt, when + ": the punt is there");
            DeckSetDownHost deck = laid != null ? laid.Deck : InUse.GetComponent<DeckSetDownHost>();
            Assert.IsTrue(deck.Holds(BucketWith(bucketId)), when + ": her bucket is on her");
            SaveData save = GameServices.Save.Current;
            Assert.AreEqual(fuel, save.HullFuel.Single(f => f.HullId == Punt).Litres, 0.01f, when + ": her fuel");
            if (laid == null) Assert.AreEqual(fuel, InUse.GetComponent<BoatFuelTank>().Litres, 0.01f, when + ": in her tank");
            CollectionAssert.AreEquivalent(new[] { "dorys", "punts" }, save.DeckPots.Select(p => p.InstanceId), when + ": both pots");
            foreach ((string boat, string pot) in new[] { (save.ActiveHullId, "dorys"), (Punt, "punts") })
            {
                DeckPotDto row = DeckPotRows.Find(save, boat);
                Assert.AreEqual(pot, row?.InstanceId, when + ": the pot on " + boat);
                Assert.AreEqual(1, row.Animals.Count(a => a.Fate == (int)DeckAnimalFate.InPot), when + ": half worked");
            }
            PotDeckWorkController work = InUse.GetComponent<PotDeckWorkController>();
            string here = work != null ? work.Pot?.InstanceId : null;
            Assert.AreEqual(InUse.Hull.Id == Punt ? "punts" : InUse.Hull.Id == save.ActiveHullId ? "dorys" : null, here, when + ": on the deck he can work");
        }

        static DeckPotDto HalfWorked(string boat, string id)
        {
            var pot = new DeckPotDto { BoatId = boat, InstanceId = id, TrapDefId = "trap.lobster", RegionId = Region, PlacedAtGameSeconds = 100d };
            pot.Animals.Add(new DeckPotAnimalDto { SpeciesId = Cod, WeightKg = 1f, Fate = (int)DeckAnimalFate.OnDeck, DeckSlot = 0 });
            pot.Animals.Add(new DeckPotAnimalDto { SpeciesId = Cod, WeightKg = 1.25f, Fate = (int)DeckAnimalFate.InPot, DeckSlot = -1 });
            return pot;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheDinghyBought_ArrivesAtHerOwnPlace_AndTakesNothingFromAnyBoat(
            [Values(true, false)] bool besideABoatHeDidNotSail)
        {
            const string dinghy = "boat.sailing_dinghy";
            Vector2 hers = Resources.LoadAll<BoatHomeDef>(BoatHomeDef.ResourcesFolder).Single(h => h.BoatId == dinghy).Position;
            yield return BothHis();
            PutAboard(InUse.GetComponent<ShipHold>(), 2);
            Assert.IsTrue(InUse.GetComponent<DeckIceBox>().TryAddIce(1));
            PutAboard(Boats.DrawingOf(Punt).Hold, 1);
            if (besideABoatHeDidNotSail)
            {
                yield return Beside(PuntLies + new Vector2(-2f, 0f));
                Assert.AreEqual(Punt, InUse.Hull.Id, "he stands beside the punt");
            }
            string inUse = InUse.Hull.Id;
            AllTheFish(3, "before");

            BoatForSaleDef sale = Resources.LoadAll<BoatForSaleDef>(BoatForSaleDef.ResourcesFolder).Single(d => d.BoatId == dinghy);
            GameServices.Wallet.Add(sale.Price);
            Assert.IsTrue(BoatForSale.TryBuy(sale, GameServices.Save, GameServices.Wallet));
            for (int i = 0; i < 5; i++) yield return null;
            Assert.AreEqual(inUse, InUse.Hull.Id, "the boat at hand is the same");
            EachHasHerOwn(dinghy, hers, "after the sale");

            for (int session = 0; session < 2; session++)
            {
                GameServices.Save.Save();
                yield return StartAtTheTitle();
                yield return Continue();
                EachHasHerOwn(dinghy, hers, "after load " + session);
                yield return Beside(hers + new Vector2(-2f, 0f));
                Assert.AreEqual(dinghy, InUse.Hull.Id, "he has come to the dinghy");
                EachHasHerOwn(dinghy, hers, "beside her, after load " + session);
            }
        }

        static void EachHasHerOwn(string dinghy, Vector2 dinghyLies, string when)
        {
            AllTheFish(3, when);
            Assert.AreEqual(1, GameServices.Save.Current.BoatIce.Count, when + ": his ice, once");
            Assert.AreEqual(Dory, GameServices.Save.Current.ActiveHullId, when + ": the dory is still the boat he sailed last");
            CollectionAssert.AreEquivalent(new[] { Dory, Punt, dinghy }, GameServices.Save.Current.OwnedBoats, when);
            foreach ((string boat, Vector2 at, int fish) in new[] { (Dory, Mooring, 2), (Punt, PuntLies, 1), (dinghy, dinghyLies, 0) })
            {
                GameObject she = InUse.Hull.Id == boat ? InUse.gameObject : Boats.DrawingOf(boat)?.gameObject;
                Assert.IsNotNull(she, when + ": " + boat + " is there");
                Assert.Less(Vector2.Distance(at, she.transform.position), 0.5f, when + ": " + boat + " lies at her own place");
                Assert.AreEqual(fish, she.GetComponent<ShipHold>().UsedUnits, when + ": " + boat + " has her own fish");
                FishingAsANewPlayerPlayTests.FittingsAreDrawn(she, when + ": " + boat, boat == dinghy ? FishingAsANewPlayerPlayTests.HerSail : Array.Empty<string>());
            }
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator BuyingAndLaunchingTheDoryOnTheSlip_ChangesNothingOfTheBoatInUse()
        {
            SaveData save = PuntAndDory();
            save.OwnedBoats.Remove(Dory);
            save.RepairedBoats.Remove(Dory);
            BoatPlaceRows.Put(save, new BoatPlaceDto { BoatId = Punt, RegionId = Region, X = PuntLies.x, Y = PuntLies.y });
            Write(save);
            _saveService.Open(_path);
            SlipDoryStory.BeginForNewGame(_saveService);
            _saveService.Save();
            yield return StartAtTheTitle();
            yield return Continue();
            yield return Beside(PuntLies + new Vector2(-2f, 0f));
            Assert.AreEqual(Punt, InUse.Hull.Id);
            PutAboard(InUse.GetComponent<ShipHold>(), 2);

            var sale = UnityEditor.AssetDatabase.LoadAssetAtPath<SlipBoatSaleDef>(
                "Assets/_Project/Data/Regions/StPetersVillage/slipsale.basils_dory.asset");
            GameServices.Wallet.Add(sale.Price);
            Assert.AreEqual(SlipBoatSaleResult.Bought, SlipBoatSale.TryBuy(sale, GameServices.Save, GameServices.Wallet));
            for (int i = 0; i < 5; i++) yield return null;
            ThePuntIsUntouched("after the sale");
            Assert.IsNull(Boats.DrawingOf(Dory), "the dory is on the slip, not on the water");

            GameServices.Save.Current.RepairedBoats.Add(Dory);
            Assert.AreEqual(SlipDoryLaunchResult.Launched, SlipDoryStory.TryLaunch(GameServices.Save, Dory, true));
            for (int i = 0; i < 5; i++) yield return null;
            ThePuntIsUntouched("after the launch");
            Assert.IsNotNull(Boats.PlaceOf(Dory), "the dory is his, and lies somewhere");

            yield return StartAtTheTitle();
            yield return Continue();
            yield return Beside(PuntLies + new Vector2(-2f, 0f));
            ThePuntIsUntouched("after a load");
            Assert.IsNotNull(Boats.PlaceOf(Dory));
        }

        static void ThePuntIsUntouched(string when)
        {
            Assert.AreEqual(Punt, InUse.Hull.Id, when);
            Assert.AreEqual(Punt, GameServices.Save.Current.ActiveHullId, when);
            Assert.IsTrue(InUse.gameObject.activeInHierarchy, when);
            Assert.Less(Vector2.Distance(PuntLies, InUse.transform.position), 0.5f, when + ": where she lay");
            Assert.AreEqual(2, InUse.GetComponent<ShipHold>().UsedUnits, when + ": with her fish");
            AllTheFish(2, when);
        }

        // ---- another region ----------------------------------------------------------------------------

        /// <summary>On foot over the bar, as its passage takes him: the boat in use stays where she lies.</summary>
        static IEnumerator CrossTo(string region, string sceneName)
        {
            RegionDef to = UnityEditor.AssetDatabase.FindAssets("t:RegionDef")
                .Select(g => UnityEditor.AssetDatabase.LoadAssetAtPath<RegionDef>(UnityEditor.AssetDatabase.GUIDToAssetPath(g)))
                .First(r => r.Id == region);
            LogAssert.ignoreFailingMessages = true;
            GameServices.PendingArrivalKey = "bar";
            Assert.IsTrue(Object.FindObjectsByType<RegionSceneLoader>(FindObjectsSortMode.None)[0].Travel(to));
            float until = Time.realtimeSinceStartup + 240f;
            while (SceneManager.GetActiveScene().name != sceneName && Time.realtimeSinceStartup < until) yield return null;
            Assert.AreEqual(sceneName, SceneManager.GetActiveScene().name);
            for (int i = 0; i < 20; i++) yield return null;
            LogAssert.ignoreFailingMessages = false;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ABoatInEachRegion_IsSeenOnlyWhereSheLies_AndKeepsHerFish_ThereAndBack()
        {
            const string creek = "region.nine_mile_creek";
            SaveData save = PuntAndDory();
            save.ActiveHullId = Dory;
            BoatPlaceRows.Put(save, new BoatPlaceDto { BoatId = Dory, RegionId = Region, X = Mooring.x, Y = Mooring.y, Heading = 270f });
            Write(save);
            yield return StartAtTheTitle();
            yield return Continue();
            yield return Beside(Mooring + new Vector2(0f, -2f));
            PutAboard(InUse.GetComponent<ShipHold>(), 2);
            Assert.AreEqual(creek, Boats.PlaceOf(Punt).RegionId, "the punt lies at the yard in the other region");
            Assert.IsNull(Boats.DrawingOf(Punt), "and is not seen here");

            yield return CrossTo(creek, "NineMileCreek");
            LaidUpBoat punt = Boats.DrawingOf(Punt);
            Assert.IsNotNull(punt, "here she is");
            Assert.IsTrue(punt.gameObject.activeInHierarchy);
            Vector2 puntLies = punt.transform.position;
            Assert.IsFalse(InUse.Hull.Id == Dory && InUse.gameObject.activeInHierarchy, "the dory stayed on the island");
            PutAboard(punt.Hold, 1);
            yield return Beside(puntLies);
            Assert.AreEqual(Punt, InUse.Hull.Id, "he has come to the punt");
            Assert.Less(Vector2.Distance(puntLies, InUse.transform.position), 0.5f);
            Assert.AreEqual(1, InUse.GetComponent<ShipHold>().UsedUnits);
            LaidUpBoat dory = Boats.DrawingOf(Dory);
            Assert.IsTrue(dory == null || !dory.gameObject.activeInHierarchy, "the dory is not seen here");
            AllTheFish(3, "in the creek");

            yield return CrossTo(Region, "StPeters");
            yield return Beside(Mooring + new Vector2(0f, -2f));
            Assert.AreEqual(Dory, InUse.Hull.Id, "back on the island, the dory");
            Assert.IsTrue(InUse.gameObject.activeInHierarchy);
            Assert.Less(Vector2.Distance(Mooring, InUse.transform.position), 0.5f, "where she lay");
            Assert.AreEqual(2, InUse.GetComponent<ShipHold>().UsedUnits, "with her fish");
            LaidUpBoat there = Boats.DrawingOf(Punt);
            Assert.IsTrue(there == null || !there.gameObject.activeInHierarchy, "and the punt is not seen on the island");
            Assert.AreEqual(creek, Boats.PlaceOf(Punt).RegionId, "she lies in the creek");
            AllTheFish(3, "back on the island");
        }
    }
}
#endif
