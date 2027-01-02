using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HiddenHarbours.Core;
using NUnit.Framework;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>In-memory production JSON and migration coverage for every persisted system.
    /// Each list has two distinct, populated rows so loss, reordering and defaulting are observable.
    /// No SaveStore, live services or player save files are touched.</summary>
    public class SavedSystemRoundTripTests
    {
        private static FieldInfo[] Fields(Type type) => type
            .GetFields(BindingFlags.Instance | BindingFlags.Public)
            .Where(field => !Attribute.IsDefined(field, typeof(NonSerializedAttribute)))
            .OrderBy(field => field.Name, StringComparer.Ordinal).ToArray();

        public static IEnumerable<TestCaseData> SavedSystems()
        {
            foreach (var field in Fields(typeof(SaveData)))
                yield return new TestCaseData(field.Name).SetName("SavedSystemRoundTrip_" + field.Name);
        }

        [TestCaseSource(nameof(SavedSystems))]
        public void SaveLoad_PreservesEveryValueInSystem(string fieldName)
        {
            var original = (SaveData)Populated(typeof(SaveData), "save", 0);
            original.SchemaVersion = SaveMigration.CurrentVersion;
            original.PlayerRecipe.SchemaVersion = CharacterRecipe.Version;
            string json = SaveSerialization.ToJson(original);

            SaveData loaded = SaveSerialization.FromJson(json);

            Assert.That(loaded, Is.Not.Null);
            var field = typeof(SaveData).GetField(fieldName);
            Compare(field.GetValue(original), field.GetValue(loaded), fieldName);
        }

        [Test]
        public void SaveLoad_ProducesIndependentNestedObjects()
        {
            var original = (SaveData)Populated(typeof(SaveData), "save", 0);
            original.SchemaVersion = SaveMigration.CurrentVersion;
            original.PlayerRecipe.SchemaVersion = CharacterRecipe.Version;
            var loaded = SaveSerialization.FromJson(SaveSerialization.ToJson(original));

            foreach (var field in Fields(typeof(SaveData)))
            {
                if (field.FieldType == typeof(string) || field.FieldType.IsValueType) continue;
                Assert.That(field.GetValue(loaded), Is.Not.SameAs(field.GetValue(original)), field.Name);
            }
            loaded.PlayerRecipe.Hair = "changed.after_load";
            loaded.OwnedBoats.Clear();
            Assert.That(original.PlayerRecipe.Hair, Is.Not.EqualTo(loaded.PlayerRecipe.Hair));
            Assert.That(original.OwnedBoats.Count, Is.EqualTo(2));
        }

        [Test]
        public void SaveSchema_RecursivelyExcludesTideWindAndWeather()
        {
            var visited = new HashSet<Type>();
            Visit(typeof(SaveData), "SaveData", visited);
            var populated = (SaveData)Populated(typeof(SaveData), "save", 0);
            populated.SchemaVersion = SaveMigration.CurrentVersion;
            populated.PlayerRecipe.SchemaVersion = CharacterRecipe.Version;
            string json = SaveSerialization.ToJson(populated);
            foreach (string forbidden in new[] { "tide", "wind", "weather" })
                Assert.That(json.IndexOf(forbidden, StringComparison.OrdinalIgnoreCase), Is.EqualTo(-1), forbidden);
            Assert.That(json, Does.Contain("\"WorldSeed\""));
            Assert.That(json, Does.Contain("\"GameTimeSeconds\""));
        }

        private static void Visit(Type type, string path, HashSet<Type> visited)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
                type = type.GetGenericArguments()[0];
            foreach (string forbidden in new[] { "tide", "wind", "weather" })
            {
                Assert.That(path.IndexOf(forbidden, StringComparison.OrdinalIgnoreCase), Is.EqualTo(-1), path);
                Assert.That(type.Name.IndexOf(forbidden, StringComparison.OrdinalIgnoreCase), Is.EqualTo(-1), type.Name);
            }
            if (type.IsPrimitive || type.IsEnum || type == typeof(string) || !visited.Add(type)) return;
            foreach (var field in Fields(type)) Visit(field.FieldType, path + "." + field.Name, visited);
        }

        private static object Populated(Type type, string path, int variant)
        {
            if (type == typeof(string)) return "audit." + path.Replace('.', '_') + "_" + variant;
            if (type == typeof(int)) return 1 + variant;
            if (type == typeof(double)) return 12345.625 + variant;
            if (type == typeof(float)) return 11.25f + variant;
            if (type == typeof(bool)) return variant == 0;
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
            {
                var list = (IList)Activator.CreateInstance(type);
                Type element = type.GetGenericArguments()[0];
                list.Add(Populated(element, path, 0));
                list.Add(Populated(element, path, 1));
                return list;
            }
            Assert.That(type.IsSerializable && !type.IsEnum, Is.True,
                "Add an explicit fixture for a new save field type: " + path);
            object value = Activator.CreateInstance(type);
            foreach (var field in Fields(type))
                field.SetValue(value, Populated(field.FieldType, path + "." + field.Name, variant));
            // A Loran waypoint is read on two DIFFERENT secondaries; the generic fill gives both the same
            // index, a row the load repair rightly drops as unusable. Keep every other value generic.
            if (value is PalletRowDto pallet) pallet.SupportKind = (int)LoadSupportKind.VehicleBed;
            if (value is LoranWaypointDto loran) loran.SecondaryB = loran.SecondaryA + 1;
            // A stored world object is in ONE container (the load repair keeps its first occurrence and drops
            // every repeat). The generic fill gives both containers' item lists the same instance ids, an
            // impossible save; give each container its own objects.
            if (value is StoredContainerDto stored)
                foreach (StoredItemDto item in stored.Items)
                    if (item.IsInstance) item.InstanceId += "_in_container_" + variant;
            // The goods in a shopping bag are goods he OWNS, set aside (the load repair holds a bag to his
            // supplies and drops one left empty). The generic fill names bag goods he owns none of, an
            // impossible save; put every bagged good in his supplies as well.
            // A garment he has on is a garment he OWNS (the load repair adds a worn id missing from the owned
            // list). The generic fill names worn ids he owns none of; own them as well, in the repair's order.
            if (value is PlayerClothingDto clothes)
                foreach (string worn in clothes.WornClothing)
                    if (!clothes.OwnedClothing.Contains(worn)) clothes.OwnedClothing.Add(worn);
            // A picture's thumbnail is an image, not free text (the load repair clears one that does not
            // decode). The generic fill's string is no image; store a real one, each variant its own colour.
            if (value is PhotoRecordDto photo)
            {
                byte shade = (byte)(variant == 0 ? 0 : 255);
                var pixels = new UnityEngine.Color32[4];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = new UnityEngine.Color32(shade, shade, shade, 255);
                photo.Thumbnail = PhotoThumbnail.Encode(pixels, 2, 2);
            }
            if (value is SaveData whole)
                foreach (ShoppingBagDto bag in whole.ShoppingBags)
                    foreach (BagItemDto item in bag.Items)
                        SupplyLocker.Add(whole, item.SupplyId, item.Count);
            // A stacked pot is a pot he OWNS and has not set (the load repair trims a stack to that). The generic fill
            // stacks traps he owns none of; own them as well.
            if (value is SaveData owner)
                foreach (PotStackRecord stack in owner.PotStacks)
                    PotLocker.AddOwned(owner, stack.TrapDefId, stack.Count);
            // The ice, the pot on deck and the cabin lights are of boats he OWNS (the load repair drops the rows of any
            // other). The generic fill names boats that are not his; name his instead, one row for each.
            if (value is SaveData skipper)
                for (int i = 0; i < skipper.OwnedBoats.Count; i++)
                {
                    skipper.BoatIce[i].BoatId = skipper.OwnedBoats[i];
                    skipper.DeckPots[i].BoatId = skipper.OwnedBoats[i];
                    skipper.BoatLights[i].BoatId = skipper.OwnedBoats[i];
                }
            return value;
        }

        private static void Compare(object expected, object actual, string path)
        {
            Assert.That(actual, Is.Not.Null, path);
            Assert.That(actual.GetType(), Is.EqualTo(expected.GetType()), path);
            if (expected is IList list)
            {
                var other = (IList)actual;
                Assert.That(other.Count, Is.EqualTo(list.Count), path);
                for (int i = 0; i < list.Count; i++) Compare(list[i], other[i], path + "[" + i + "]");
            }
            else if (expected is string || expected.GetType().IsPrimitive || expected.GetType().IsEnum)
                Assert.That(actual, Is.EqualTo(expected), path);
            else
                foreach (var field in Fields(expected.GetType()))
                    Compare(field.GetValue(expected), field.GetValue(actual), path + "." + field.Name);
        }
    }
}
