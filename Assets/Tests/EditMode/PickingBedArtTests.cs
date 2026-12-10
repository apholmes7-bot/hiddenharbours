using System.Collections.Generic;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Fishing;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The shellfish bed art as the beds use it: every bed the island shows resolves a picture for each of its
    /// states, from the bed art folder, imported to the shore's pixel rules (32 per metre, point filter, no
    /// compression) and drawn at its own pixel size. A bed with no picture at all stays unplaced.
    /// </summary>
    public class PickingBedArtTests
    {
        private const string BedArtFolder = "Assets/_Project/Art/Sprites/Shore/ShellfishBeds/";
        private const float PixelsPerMetre = 32f;

        private static List<PickingBedDef> AllBeds()
        {
            var beds = new List<PickingBedDef>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(PickingBedDef), new[] { StPetersLayerRefresh.PickingBedsFolder }))
                beds.Add(AssetDatabase.LoadAssetAtPath<PickingBedDef>(AssetDatabase.GUIDToAssetPath(guid)));
            return beds;
        }

        [Test]
        public void EveryShownBed_ResolvesItsOwnArtForEveryState()
        {
            List<PickingBedDef> placed = StPetersLayerRefresh.PlacedPickingBeds();
            Assert.IsNotEmpty(placed);
            foreach (PickingBedDef bed in placed)
            {
                Assert.IsTrue(bed.HasStateLook, bed.Id + " shows the bed art, not the stand-in");
                Assert.IsTrue(bed.HasValidLookTuning, bed.Id);
                Assert.AreEqual(1f, bed.MarkerDrawScale, bed.Id + " draws the art at its own pixel size");
                var seen = new HashSet<Sprite>();
                foreach (PickingBedLookState state in new[] { PickingBedLookState.Full, PickingBedLookState.PartPicked, PickingBedLookState.Bare })
                {
                    Sprite sprite = bed.LookSpriteFor(state);
                    Assert.IsNotNull(sprite, $"{bed.Id} {state}");
                    Assert.AreNotSame(bed.MarkerSprite, sprite, $"{bed.Id} {state} is not the stand-in");
                    Assert.IsTrue(seen.Add(sprite), $"{bed.Id} {state} has its own picture");
                    string path = AssetDatabase.GetAssetPath(sprite);
                    StringAssert.StartsWith(BedArtFolder, path, $"{bed.Id} {state}");
                    Assert.AreEqual(PixelsPerMetre, sprite.pixelsPerUnit, $"{bed.Id} {state}");
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    Assert.AreEqual(FilterMode.Point, importer.filterMode, path);
                    Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, path);
                    Assert.IsFalse(importer.mipmapEnabled, path);
                }
            }
        }

        [Test]
        public void EveryBedDef_ResolvesAPictureOrStaysUnplaced()
        {
            var placed = new HashSet<PickingBedDef>(StPetersLayerRefresh.PlacedPickingBeds());
            List<PickingBedDef> beds = AllBeds();
            Assert.IsNotEmpty(beds);
            foreach (PickingBedDef bed in beds)
            {
                Sprite full = bed.LookSpriteFor(PickingBedLookState.Full);
                if (placed.Contains(bed)) Assert.IsNotNull(full, bed.Id);
                else Assert.IsNull(full, bed.Id + " has no picture, so the island does not stand it");
            }
        }
    }
}
