using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>A moved pallet's save row</b> (save v31): what a pallet writes, when it writes, and what it takes back.
    /// The shipped pallet kind (<c>pallet.gma</c>) and the shipped goods table, so the good ids are the real ones
    /// and a load finds the goods through <see cref="IslandGoodsCatalog"/>. The pallet's methods are called
    /// directly (no scene, no save service): the live lifecycle is the PlayMode test's.
    /// </summary>
    public class PalletSaveTests
    {
        const string PalletPath = "Assets/_Project/Data/Vehicles/Pallets/PalletGma.asset";
        const string GroceriesPath = "Assets/_Project/Data/Resources/IslandSupply/Goods/Groceries.asset";
        const string PropanePath = "Assets/_Project/Data/Resources/IslandSupply/Goods/Propane.asset";
        const string Key = "pallet.test_save_1";

        readonly List<Object> _made = new List<Object>();
        PalletDef _kind;
        IslandGoodDef _groceries, _propane;
        ISaveService _previousSave;

        [SetUp]
        public void SetUp()
        {
            Liftables.Clear();
            IslandGoodsCatalog.Reset();
            _previousSave = GameServices.Save;
            GameServices.Save = null;   // the methods are called with the save in hand
            _kind = Load<PalletDef>(PalletPath);
            _groceries = Load<IslandGoodDef>(GroceriesPath);
            _propane = Load<IslandGoodDef>(PropanePath);
        }

        [TearDown]
        public void TearDown()
        {
            Liftables.Clear();
            IslandGoodsCatalog.Reset();
            GameServices.Save = _previousSave;
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        static T Load<T>(string path) where T : Object
        {
            var t = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(t, Is.Not.Null, path);
            return t;
        }

        Pallet Build(string key, Vector2 at, float heading = 0f, PalletDef kind = null)
        {
            var go = new GameObject("Pallet_" + key);
            _made.Add(go);
            go.transform.SetPositionAndRotation(new Vector3(at.x, at.y, 0f), Quaternion.Euler(0f, 0f, heading));
            var p = go.AddComponent<Pallet>();
            p.Configure(kind != null ? kind : _kind, key);
            return p;
        }

        // ---- what it writes -----------------------------------------------------------------------------

        [Test]
        public void AnUntouchedPallet_WritesNothing()
        {
            Pallet p = Build(Key, new Vector2(2f, 3f));
            Assert.That(p.HasSavedState, Is.False);
            Assert.That(p.ToSaveRow(), Is.Null, "a pallet nobody moved stands where its scene puts it");
            SaveData save = SaveMigration.NewGame();
            p.WriteToSave(save);
            Assert.That(save.Pallets, Is.Empty);
        }

        [Test]
        public void ALoadedPallet_WritesItsSpotBearingKindAndGoods()
        {
            Pallet p = Build(Key, new Vector2(2.5f, -3.25f), 30f);
            Assert.That(p.TryLoad(_groceries, 120f), Is.True);
            Assert.That(p.TryLoad(_propane, 40f), Is.True);
            Assert.That(p.HasSavedState, Is.True, "goods loaded onto it are the player's doing");

            PalletRowDto row = p.ToSaveRow();
            Assert.That(row, Is.Not.Null);
            Assert.That(row.PalletId, Is.EqualTo(Key));
            Assert.That(row.KindId, Is.EqualTo("pallet.gma"));
            Assert.That(row.X, Is.EqualTo(2.5f));
            Assert.That(row.Y, Is.EqualTo(-3.25f));
            Assert.That(row.Bearing, Is.EqualTo(30f).Within(1e-4f));
            Assert.That(row.Goods.Count, Is.EqualTo(2));
            Assert.That(row.Goods[0].GoodId, Is.EqualTo("islandgood.groceries"));
            Assert.That(row.Goods[0].Units, Is.EqualTo(120f));
            Assert.That(row.Goods[1].GoodId, Is.EqualTo("islandgood.propane"));
            Assert.That(row.Goods[1].Units, Is.EqualTo(40f));
        }

        [Test]
        public void ALiftedPallet_WritesTheForkPoint_AndNoLift()
        {
            Pallet p = Build(Key, new Vector2(0f, 6f));
            p.SetSupport(LoadSupportKind.Forks);
            p.SetPose(new Vector2(4f, 9.5f), 75f, 0.8f);   // the forks carry it up and along
            Assert.That(p.HasSavedState, Is.True, "a lift is the player's doing");

            PalletRowDto row = p.ToSaveRow();
            Assert.That(row.X, Is.EqualTo(4f));
            Assert.That(row.Y, Is.EqualTo(9.5f));
            Assert.That(row.Bearing, Is.EqualTo(75f).Within(1e-4f));
            Assert.That(UnityEngine.JsonUtility.ToJson(row).IndexOf("0.8", System.StringComparison.Ordinal), Is.EqualTo(-1),
                "the height on the forks is not kept: it comes back standing on the ground");
        }

        [Test]
        public void APalletWithNoKey_IsNeverWritten()
        {
            Pallet p = Build("", Vector2.zero);
            Assert.That(p.TryLoad(_groceries, 10f), Is.True);
            Assert.That(p.ToSaveRow(), Is.Null, "a pallet with no key cannot be found again");
        }

        [Test]
        public void WriteToSave_KeepsOneRowPerPallet()
        {
            SaveData save = SaveMigration.NewGame();
            Pallet p = Build(Key, new Vector2(1f, 1f));
            Assert.That(p.TryLoad(_groceries, 10f), Is.True);
            p.WriteToSave(save);
            p.SetPose(new Vector2(7f, 8f), 0f, 0f);
            p.WriteToSave(save);
            Assert.That(save.Pallets.Count, Is.EqualTo(1));
            Assert.That(save.Pallets[0].X, Is.EqualTo(7f));
        }

        // ---- what it takes back -------------------------------------------------------------------------

        [Test]
        public void ARow_RoundTripsThroughTheSaveFile_OntoAFreshPallet()
        {
            Pallet before = Build(Key, new Vector2(0f, 6f));
            Assert.That(before.TryLoad(_groceries, 120f), Is.True);
            Assert.That(before.TryLoad(_propane, 40f), Is.True);
            before.SetSupport(LoadSupportKind.Forks);
            before.SetPose(new Vector2(15.25f, 21.5f), -42f, 0f);
            before.SetSupport(LoadSupportKind.Ground);
            SaveData save = SaveMigration.NewGame();
            before.WriteToSave(save);

            SaveData loaded = SaveSerialization.FromJson(SaveSerialization.ToJson(save));
            Pallet after = Build(Key, new Vector2(0f, 6f));   // the scene puts it back at its authored spot, bare
            Assert.That(after.ApplySaveRow(PalletRows.Find(loaded, Key)), Is.True);

            Assert.That(after.Position.x, Is.EqualTo(15.25f).Within(1e-5f));
            Assert.That(after.Position.y, Is.EqualTo(21.5f).Within(1e-5f));
            Assert.That(Mathf.DeltaAngle(after.HeadingDegrees, -42f), Is.EqualTo(0f).Within(1e-3f));
            Assert.That(after.Support, Is.EqualTo(LoadSupportKind.Ground));
            Assert.That(after.LiftMeters, Is.EqualTo(0f));
            Assert.That(after.LineCount, Is.EqualTo(2));
            Assert.That(after.LineAt(0).Good, Is.SameAs(_groceries), "found again in the goods table");
            Assert.That(after.LineAt(0).Units, Is.EqualTo(120f));
            Assert.That(after.LineAt(1).Good, Is.SameAs(_propane));
            Assert.That(after.LineAt(1).Units, Is.EqualTo(40f));
            Assert.That(after.GrossMassKg, Is.EqualTo(before.GrossMassKg).Within(1e-3f));
            Assert.That(after.HasSavedState, Is.True, "a put-back pallet keeps writing its row");
        }

        [Test]
        public void ARow_ReplacesTheGoods_ItDoesNotAddToThem()
        {
            Pallet p = Build(Key, Vector2.zero);
            Assert.That(p.TryLoad(_propane, 30f), Is.True);
            var row = new PalletRowDto { PalletId = Key, KindId = "pallet.gma", X = 1f, Y = 2f };
            row.Goods.Add(new PalletGoodsDto("islandgood.groceries", 50f));
            Assert.That(p.ApplySaveRow(row), Is.True);
            Assert.That(p.LineCount, Is.EqualTo(1));
            Assert.That(p.LineAt(0).Good, Is.SameAs(_groceries));
            Assert.That(p.LineAt(0).Units, Is.EqualTo(50f));
        }

        [Test]
        public void ARowOfAnotherKeyOrKind_OrWhileOnTheForks_IsRefused_AndNothingMoves()
        {
            Pallet p = Build(Key, new Vector2(3f, 4f));
            var otherKey = new PalletRowDto { PalletId = "pallet.someone_else", KindId = "pallet.gma", X = 9f };
            var otherKind = new PalletRowDto { PalletId = Key, KindId = "pallet.euro", X = 9f };
            Assert.That(p.ApplySaveRow(otherKey), Is.False);
            Assert.That(p.ApplySaveRow(otherKind), Is.False);
            Assert.That(p.ApplySaveRow(null), Is.False);

            p.SetSupport(LoadSupportKind.Forks);
            Assert.That(p.ApplySaveRow(new PalletRowDto { PalletId = Key, KindId = "pallet.gma", X = 9f }), Is.False,
                "a pallet on the forks stays with the machine");
            Assert.That(p.Position.x, Is.EqualTo(3f));
        }

        [Test]
        public void AGoodTheTableNoLongerHas_IsLeftOff_AndTheRestComesBack()
        {
            Pallet p = Build(Key, Vector2.zero);
            var row = new PalletRowDto { PalletId = Key, KindId = "pallet.gma" };
            row.Goods.Add(new PalletGoodsDto("islandgood.no_such_good", 5f));
            row.Goods.Add(new PalletGoodsDto("islandgood.propane", 12f));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("no_such_good"));
            Assert.That(p.ApplySaveRow(row), Is.True);
            Assert.That(p.LineCount, Is.EqualTo(1));
            Assert.That(p.LineAt(0).GoodId, Is.EqualTo("islandgood.propane"));
        }

        [Test]
        public void TheGoodsTable_FindsEveryShippedGoodById()
        {
            foreach (IslandGoodDef g in Resources.LoadAll<IslandGoodDef>(IslandGoodsCatalog.ResourcesFolder))
                Assert.That(IslandGoodsCatalog.Find(g.Id), Is.SameAs(g), g.Id);
            Assert.That(IslandGoodsCatalog.Find("islandgood.groceries"), Is.SameAs(_groceries));
            Assert.That(IslandGoodsCatalog.Find(""), Is.Null);
            Assert.That(IslandGoodsCatalog.Find("islandgood.no_such_good"), Is.Null);
        }

        [Test]
        public void TheSameMovesGiveTheSameRow()
        {
            string RowAfterMoves()
            {
                Pallet p = Build(Key, new Vector2(0f, 6f));
                p.TryLoad(_groceries, 33f);
                p.SetSupport(LoadSupportKind.Forks);
                p.SetPose(new Vector2(5.5f, 7.25f), 12.5f, 0.3f);
                p.SetSupport(LoadSupportKind.Ground);
                p.SetPose(new Vector2(5.5f, 7.25f), 12.5f, 0f);
                return UnityEngine.JsonUtility.ToJson(p.ToSaveRow());
            }
            Assert.That(RowAfterMoves(), Is.EqualTo(RowAfterMoves()), "nothing random, nothing from the clock");
        }
    }
}
