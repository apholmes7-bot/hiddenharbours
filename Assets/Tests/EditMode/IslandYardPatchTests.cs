using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HiddenHarbours.App.Editor;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The island-yard pieces: the three site Defs, their prefabs, and the St Peters patch step that stands
    /// them. The committed scene must already hold exactly what the step writes (so it plans nothing), the
    /// step must rebuild those objects byte for byte on a scene without them, and a second run must change
    /// nothing.
    /// </summary>
    public class IslandYardPatchTests
    {
        private static readonly (string Path, string Id, string Name, string Prefab)[] Sites =
        {
            (StPetersIslandYardBuilder.FuelSitePath, "yardsite.st_peters_fuel_shed", "fuel_shed", StPetersIslandYardBuilder.FuelShedPrefab),
            (StPetersIslandYardBuilder.HenSitePath, "yardsite.st_peters_henhouse", "henhouse", StPetersIslandYardBuilder.HenYardPrefab),
            (StPetersIslandYardBuilder.GardenSitePath, "yardsite.st_peters_kitchen_garden", "kitchen_garden", StPetersIslandYardBuilder.GardenPrefab),
        };

        private static Vector2 BuilderSpot(string id) => id switch
        {
            "yardsite.st_peters_fuel_shed" => StPetersIslandYardBuilder.FuelShedAt,
            "yardsite.st_peters_henhouse" => StPetersIslandYardBuilder.HenhouseAt,
            _ => StPetersIslandYardBuilder.GardenAt,
        };

        [Test]
        public void TheThreeSites_AreAuthored_WithPrefabsAndReasons()
        {
            List<IslandYardSiteDef> placed = StPetersLayerRefresh.PlacedIslandYardSites();
            CollectionAssert.AreEqual(Sites.Select(s => s.Id), placed.Select(p => p.Id), "three pieces, ordinal order");
            foreach (var s in Sites)
            {
                var site = AssetDatabase.LoadAssetAtPath<IslandYardSiteDef>(s.Path);
                Assert.IsNotNull(site, s.Path);
                Assert.AreEqual(s.Id, site.Id);
                Assert.AreEqual(s.Name, site.ObjectName, "the scene object's name");
                Assert.AreEqual(StPetersIslandYardBuilder.RegionId, site.RegionId);
                Assert.AreEqual(s.Prefab, AssetDatabase.GetAssetPath(site.Prefab));
                Assert.AreEqual(BuilderSpot(s.Id), site.Position);
                Assert.That(site.Why, Is.Not.Null.And.Length.GreaterThan(40), s.Id + " says why it stands there");
                foreach (Collider2D c in site.Prefab.GetComponentsInChildren<Collider2D>(true))
                    Assert.IsFalse(c.isTrigger, s.Id + ": the footprint blocks");
                Assert.IsNotEmpty(site.Prefab.GetComponentsInChildren<Collider2D>(true), s.Id + " has a footprint");
            }
        }

        private static string SceneText() => File.ReadAllText(StPetersLayerRefresh.ScenePath);

        private static List<StPetersLayerRefresh.YardPiece> Pieces() =>
            StPetersLayerRefresh.IslandYardPieces(StPetersLayerRefresh.PlacedIslandYardSites());

        /// <summary>The committed scene with the island-yard root, its pieces and its SceneRoots entry taken out.</summary>
        private static string WithoutTheYard(string text)
        {
            var scene = StPetersLayerRefresh.SceneYaml.Parse(text);
            var root = scene.RootNamed(StPetersLayerRefresh.IslandYardRootName);
            var tr = scene.TransformOf(root);
            var docs = new List<StPetersLayerRefresh.Doc> { root, tr };
            foreach (Match m in Regex.Matches(tr.Text, @"\n  - \{fileID: (\d+)\}"))
            {
                var child = scene.Get(long.Parse(m.Groups[1].Value));
                docs.Add(child);
                docs.Add(scene.Get(child.FieldRef("m_PrefabInstance")));
            }
            Assert.AreEqual(8, docs.Count, "a root, its transform, and an instance and a stripped transform per piece");
            foreach (var d in docs)
            {
                Assert.AreEqual(1, Regex.Matches(text, Regex.Escape(d.Text + "\n")).Count);
                text = text.Replace(d.Text + "\n", "");
            }
            string listed = "  - {fileID: " + tr.FileId + "}\n";
            Assert.AreEqual(1, Regex.Matches(text, Regex.Escape(listed)).Count, "the root is listed once in SceneRoots");
            return text.Replace(listed, "");
        }

        [Test]
        public void TheCommittedScene_HoldsTheYard_SoTheStepPlansNothing()
        {
            string text = SceneText();
            StringAssert.Contains("m_Name: " + StPetersLayerRefresh.IslandYardRootName + "\n", text);
            var patch = StPetersLayerRefresh.IslandYard(StPetersLayerRefresh.SceneYaml.Parse(text), Pieces());
            Assert.IsTrue(patch.IsEmpty, "the committed scene is what the step writes");
            foreach (var s in Sites)
            {
                Vector2 at = BuilderSpot(s.Id);
                StringAssert.Contains("propertyPath: m_Name\n      value: " + s.Name + "\n", text);
                StringAssert.Contains("value: " + at.x.ToString(System.Globalization.CultureInfo.InvariantCulture), text);
            }
        }

        /// <summary>The committed scene without the layers a later step appended after the yard (the cliff-foot shore
        /// growth): the yard step appends its documents and its root at the end, so it can only write the committed
        /// text byte for byte on the scene as it stood when the yard was last.</summary>
        private static string WithoutLaterLayers(string text)
        {
            var scene = StPetersLayerRefresh.SceneYaml.Parse(text);
            if (!scene.Docs.Any(d => d.ClassId == 1 && d.Field("m_Name") == StPetersLayerRefresh.ShoreGrowthRootName)) return text;
            var root = scene.RootNamed(StPetersLayerRefresh.ShoreGrowthRootName);
            long tr = scene.TransformOf(root).FileId;
            foreach (long id in scene.SubtreeOf(root.FileId))
            {
                string doc = scene.Get(id).Text + "\n";
                Assert.AreEqual(1, Regex.Matches(text, Regex.Escape(doc)).Count);
                text = text.Replace(doc, "");
            }
            string listed = "  - {fileID: " + tr + "}\n";
            Assert.AreEqual(1, Regex.Matches(text, Regex.Escape(listed)).Count, "the growth root is listed once in SceneRoots");
            return text.Replace(listed, "");
        }

        [Test]
        public void OnASceneWithoutTheYard_TheStepAddsOnlyIt_ByteForByte_AndASecondRunChangesNothing()
        {
            string committed = WithoutLaterLayers(SceneText());
            string before = WithoutTheYard(committed);
            var pieces = Pieces();
            var patch = StPetersLayerRefresh.IslandYard(StPetersLayerRefresh.SceneYaml.Parse(before), pieces);
            Assert.AreEqual(8, patch.Ops.Count(o => o.Kind == StPetersLayerRefresh.OpKind.Add));
            Assert.AreEqual(1, patch.Ops.Count(o => o.Kind == StPetersLayerRefresh.OpKind.Edit), "only SceneRoots is edited");
            Assert.AreEqual(0, patch.Ops.Count(o => o.Kind == StPetersLayerRefresh.OpKind.Delete));
            string after = patch.ApplyTo(before);
            Assert.AreEqual(committed, after, "the step writes exactly the committed objects");
            var again = StPetersLayerRefresh.IslandYard(StPetersLayerRefresh.SceneYaml.Parse(after), pieces);
            Assert.IsTrue(again.IsEmpty, "a second run changes nothing");
        }

        [Test]
        public void MovingAPiece_EditsOnlyItsInstance()
        {
            string text = SceneText();
            var pieces = Pieces();
            var moved = pieces[0];
            moved.At += new Vector2(1.5f, -0.25f);
            pieces[0] = moved;
            var patch = StPetersLayerRefresh.IslandYard(StPetersLayerRefresh.SceneYaml.Parse(text), pieces);
            Assert.AreEqual(1, patch.Ops.Count, "one instance changes");
            Assert.AreEqual(StPetersLayerRefresh.OpKind.Edit, patch.Ops[0].Kind);
            string after = patch.ApplyTo(text);
            StringAssert.Contains("value: " + moved.At.x.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "\n", after);
            Assert.IsTrue(StPetersLayerRefresh.IslandYard(StPetersLayerRefresh.SceneYaml.Parse(after), pieces).IsEmpty);
        }
    }
}
