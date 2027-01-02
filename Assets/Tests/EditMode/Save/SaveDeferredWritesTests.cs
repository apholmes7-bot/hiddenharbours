using System;
using System.IO;
using HiddenHarbours.Core;
using System.Linq;
using System.Text.RegularExpressions;
using HiddenHarbours.Economy;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    public class SaveDeferredWritesTests
    {
        private SaveService _service;
        private GameObject _host;
        private string _path;
        private string _previousPath;
        private Action<string> _previousHook;
        private int _writes;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Path.GetTempPath(), "hh_deferred_" + Guid.NewGuid().ToString("N"), "fixture.json");
            _previousPath = System.Environment.GetEnvironmentVariable(SaveStore.TestRunSaveVariable);
            System.Environment.SetEnvironmentVariable(SaveStore.TestRunSaveVariable, _path);
            GameServices.Reset();
            ShellFlow.Reset();
            _host = new GameObject(nameof(SaveDeferredWritesTests));
            _host.SetActive(false);
            _service = _host.AddComponent<SaveService>();
            _service.Open(_path);
            GameServices.Save = _service;
            _service.Save();
            _previousHook = SaveStore.BeforeReplaceForTests;
            SaveStore.BeforeReplaceForTests = path => { if (path == _path) _writes++; };
            _writes = 0;
        }

        [TearDown]
        public void TearDown()
        {
            SaveStore.BeforeReplaceForTests = _previousHook;
            if (_host != null) Object.DestroyImmediate(_host);
            GameServices.Reset();
            ShellFlow.Reset();
            System.Environment.SetEnvironmentVariable(SaveStore.TestRunSaveVariable, _previousPath);
        }

        // Keep this fixture inactive so Awake cannot replace the isolated save service.
        private void Quit()
        {
            typeof(SaveService).GetMethod("OnApplicationQuit",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(_service, null);
        }

        [Test]
        public void Quit_CompletesReplacementBeforeServiceTeardown()
        {
            _service.Current.PlayerName = "Homeward";
            Quit();
            Assert.AreEqual(1, _writes);
            Assert.IsFalse(File.Exists(_path + ".tmp"));
            Assert.AreEqual("Homeward", SaveStore.Read(_path).PlayerName);
            Object.DestroyImmediate(_host);
            Assert.AreEqual(1, _writes);
        }

        [Test]
        public void QuitAtTitle_LeavesTheExistingSlotAlone()
        {
            byte[] before = File.ReadAllBytes(_path);
            ShellFlow.EnterTitle();
            _service.Current.PlayerName = "Unapplied";
            Quit();
            Assert.AreEqual(0, _writes);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(_path));
        }

        [Test]
        public void TwoSaveCalls_WriteNothingInsideScope_AndWriteOnceOnDispose()
        {
            byte[] before = File.ReadAllBytes(_path);
            using (_service.DeferWrites())
            {
                _service.Current.PlayerName = "First";
                _service.Save();
                _service.Current.PlayerName = "Last";
                _service.Save();
                Assert.AreEqual(0, _writes);
                CollectionAssert.AreEqual(before, File.ReadAllBytes(_path));
            }
            Assert.AreEqual(1, _writes);
            Assert.AreEqual("Last", SaveStore.Read(_path).PlayerName);
        }

        [Test]
        public void ScopeWithoutSave_WritesNothingOnDispose()
        {
            using (_service.DeferWrites()) { }
            Assert.AreEqual(0, _writes);
        }

        [Test]
        public void NestedScopes_WriteOnceAtOutermostDispose()
        {
            using (_service.DeferWrites())
            {
                _service.Save();
                using (_service.DeferWrites()) _service.Save();
                Assert.AreEqual(0, _writes);
            }
            Assert.AreEqual(1, _writes);
        }

        [Test]
        public void SaveAfterDispose_WritesImmediatelyAgain()
        {
            using (_service.DeferWrites()) _service.Save();
            _service.Current.PlayerName = "After";
            _service.Save();
            Assert.AreEqual(2, _writes);
            Assert.AreEqual("After", SaveStore.Read(_path).PlayerName);
        }

        [Test]
        public void SecondDispose_IsANoOp()
        {
            IDisposable scope = _service.DeferWrites();
            _service.Save();
            scope.Dispose();
            scope.Dispose();
            Assert.AreEqual(1, _writes);
            _service.Save();
            Assert.AreEqual(2, _writes);
        }

        private sealed class Purse : IWallet
        {
            public int Money { get; private set; } = 100000;
            public void Add(int amount) => Money += amount;
            public bool TrySpend(int amount)
            {
                if (amount > Money) return false;
                Money -= amount;
                _save.Current.Money = Money;
                return true;
            }
            private readonly SaveService _save;
            public Purse(SaveService save) => _save = save;
        }

        // The repair of old saves takes a skipper's boat off him unless she was bought, which is known by her mark.
        [Test]
        public void ASkippersBoatBought_IsHis_InEveryFileTheSaleWrites()
        {
            const string boat = "boat.cape_islander";
            _service.Current.Money = 100000;
            _service.Save();
            _writes = 0;
            var heard = (Action<BoatPurchased>)Delegate.CreateDelegate(typeof(Action<BoatPurchased>), _service,
                typeof(SaveService).GetMethod("OnBoatPurchased", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic));
            var files = new System.Collections.Generic.List<string>();
            SaveStore.BeforeReplaceForTests = path => { if (path != _path) return; _writes++; files.Add(File.ReadAllText(path + ".tmp")); };
            var offer = ScriptableObject.CreateInstance<ShipwrightOffer>();
            var yard = new GameObject("Yard");
            EventBus.Subscribe(heard);
            try
            {
                offer.BoatId = boat;
                offer.DisplayName = boat;
                offer.Price = 500;
                Assert.IsTrue(yard.AddComponent<Shipwright>().TryBuy(offer, new Purse(_service)));
            }
            finally
            {
                EventBus.Unsubscribe(heard);
                Object.DestroyImmediate(yard);
                Object.DestroyImmediate(offer);
            }
            Assert.IsNotEmpty(files, "the sale is written");
            foreach (string file in files)
            {
                SaveData read = SaveSerialization.FromJson(file);
                SkippersBoatRepair.Apply(read);
                CollectionAssert.Contains(read.OwnedBoats, boat, "bought, she stays his");
                Assert.AreEqual(boat, read.ActiveHullId);
                Assert.AreEqual(99500, read.Money, "and is paid for");
            }
            Assert.AreEqual(1, _writes, "one sale, one file");
        }

        private sealed class PurseThatSaves : IWallet
        {
            private readonly ISaveService _save;
            public PurseThatSaves(ISaveService save) => _save = save;
            public int Money => _save.Current.Money;
            public void Add(int amount) => _save.Current.Money += amount;
            public bool TrySpend(int amount)
            {
                if (amount > Money) return false;
                _save.Current.Money -= amount;
                _save.Save();
                return true;
            }
        }

        /// <summary>One of the three sales of a boat, ready to be pressed as often as the test likes.</summary>
        private void WithASale(string which, Action<Func<bool>, string, int> test)
        {
            _service.Current.Money = 100000;
            var purse = new PurseThatSaves(_service);
            if (which == "slip")
            {
                var slip = UnityEditor.AssetDatabase.LoadAssetAtPath<SlipBoatSaleDef>(
                    "Assets/_Project/Data/Regions/StPetersVillage/slipsale.basils_dory.asset");
                SlipDoryStory.BeginForNewGame(_service);
                Assert.IsTrue(SlipDoryStory.IsOnTheSlip(_service));
                _service.Save();
                _writes = 0;
                test(() => SlipBoatSale.TryBuy(slip, _service, purse) == SlipBoatSaleResult.Bought, slip.BoatId, slip.Price);
                return;
            }
            if (which == "sign")
            {
                BoatForSaleDef sign = Resources.LoadAll<BoatForSaleDef>(BoatForSaleDef.ResourcesFolder).First();
                _service.Save();
                _writes = 0;
                test(() => BoatForSale.TryBuy(sign, _service, purse), sign.BoatId, sign.Price);
                return;
            }
            var heard = (Action<BoatPurchased>)Delegate.CreateDelegate(typeof(Action<BoatPurchased>), _service,
                typeof(SaveService).GetMethod("OnBoatPurchased", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic));
            var offer = ScriptableObject.CreateInstance<ShipwrightOffer>();
            var yard = new GameObject("Yard");
            EventBus.Subscribe(heard);
            try
            {
                offer.BoatId = "boat.cape_islander";
                offer.DisplayName = offer.BoatId;
                offer.Price = 500;
                Shipwright counter = yard.AddComponent<Shipwright>();
                _service.Save();
                _writes = 0;
                test(() => counter.TryBuy(offer, purse), offer.BoatId, offer.Price);
            }
            finally
            {
                EventBus.Unsubscribe(heard);
                Object.DestroyImmediate(yard);
                Object.DestroyImmediate(offer);
            }
        }

        [Test]
        public void ASaleOfABoat_IsOneFile_WithThePriceAndTheBoatInIt([Values("yard", "slip", "sign")] string which) =>
            WithASale(which, (press, boat, price) =>
            {
                Assert.IsTrue(press());
                Assert.AreEqual(1, _writes, "one sale, one file");
                SaveData read = SaveStore.Read(_path);
                Assert.AreEqual(100000 - price, read.Money);
                CollectionAssert.Contains(read.OwnedBoats, boat);
            });

        [Test]
        public void ABoatHeHas_IsNotSoldToHimAgain([Values("yard", "slip", "sign")] string which) =>
            WithASale(which, (press, boat, price) =>
            {
                Assert.IsTrue(press());
                Assert.IsFalse(press(), "she is his");
                Assert.AreEqual(100000 - price, _service.Current.Money, "and he paid once");
                Assert.AreEqual(1, _service.Current.OwnedBoats.Count(b => b == boat));
            });

        [Test]
        public void AFileThatCannotBeWritten_IsLogged_AndTheSaleStands([Values("yard", "slip", "sign")] string which) =>
            WithASale(which, (press, boat, price) =>
            {
                bool full = true;
                SaveStore.BeforeReplaceForTests = path =>
                {
                    if (path == _path && full) throw new IOException("the disk is full");
                };
                LogAssert.Expect(LogType.Exception, new Regex("the disk is full"));
                Assert.IsTrue(press(), "the money is paid and she is his");
                CollectionAssert.Contains(_service.Current.OwnedBoats, boat);
                Assert.IsFalse(press(), "a second press sells him nothing");
                Assert.AreEqual(100000 - price, _service.Current.Money, "and takes nothing");

                full = false;
                _service.Save();
                SaveData read = SaveStore.Read(_path);
                Assert.AreEqual(100000 - price, read.Money, "the next write has the sale in it");
                CollectionAssert.Contains(read.OwnedBoats, boat);
            });
    }
}
