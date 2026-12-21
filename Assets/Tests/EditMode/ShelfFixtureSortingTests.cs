using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.Tests.EditMode
{
    public class ShelfFixtureSortingTests
    {
        [Test]
        public void FoodSharesTheGondolaFootAndTheIceChestHasItsOwn()
        {
            var data = AssetDatabase.LoadAssetAtPath<ShopShelfSlotsDef>(
                "Assets/_Project/Data/Resources/ShopShelfSlots/StPetersGeneralShelfSlots.asset");
            var go = new GameObject("store");
            try
            {
                go.transform.position = new Vector3(2.5f, 35.422f, 0);
                var signs = go.AddComponent<SoldOutSigns>();
                signs.Configure(data, null);
                SortingGroup Group(string id)
                {
                    for (int i = 0; i < data.Slots.Count; i++)
                        if (data.Slots[i].Id == id) return signs.Cards[i].GetComponentInParent<SortingGroup>();
                    Assert.Fail(id);
                    return null;
                }
                var food = Group("slot.groceries");
                Assert.IsNotNull(food);
                Assert.AreSame(food, Group("slot.bread"));
                Assert.AreSame(food, Group("slot.oatcakes"));
                Assert.AreSame(food, Group("slot.beans"));
                Assert.IsNotNull(Group("slot.ice"));
                Assert.AreNotSame(food, Group("slot.ice"));
                Assert.Greater(food.sortingOrder, EffectSorting.BandOrderAt(35.3f));
                Assert.Less(food.sortingOrder, EffectSorting.BandOrderAt(33f));
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
