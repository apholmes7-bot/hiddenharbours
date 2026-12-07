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

        /// <summary>The island-yard's own documents as a scene text holds them, wherever in the file they sit: the
        /// root, its transform, and an instance and a stripped transform per piece (walked from the root's children,
        /// so the order does not depend on the file), and the root's SceneRoots line.</summary>
        private static (List<StPetersLayerRefresh.Doc> Docs, string Listed) YardDocs(string text)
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
            return (docs, "  - {fileID: " + tr.FileId + "}\n");
        }

        /// <summary>The scene text with the island-yard's own documents and its SceneRoots line taken out, wherever
        /// they sit; every other byte (any layer written before or after the yard) is left as it was.</summary>
        private static string WithoutTheYard(string text)
        {
            var (docs, listed) = YardDocs(text);
            foreach (var d in docs)
            {
                Assert.AreEqual(1, Regex.Matches(text, Regex.Escape(d.Text + "\n")).Count);
                text = text.Replace(d.Text + "\n", "");
            }
            Assert.AreEqual(1, Regex.Matches(text, Regex.Escape(listed)).Count, "the root is listed once in SceneRoots");
            return text.Replace(listed, "");
        }

        /// <summary>The yard's document ids in the order the file holds them.</summary>
        private static List<long> InFileOrder(string text, List<StPetersLayerRefresh.Doc> docs) =>
            docs.OrderBy(d => text.IndexOf(d.Text + "\n", System.StringComparison.Ordinal)).Select(d => d.FileId).ToList();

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
            // Later layers (written after the yard) follow the yard's documents in the committed file, and the step
            // appends, so the whole file is not compared as one string: the yard's own documents are compared to the
            // committed ones byte for byte, and everything else in the file must come back byte for byte untouched.
            var (wrote, wroteListed) = YardDocs(after);
            var (held, heldListed) = YardDocs(committed);
            CollectionAssert.AreEqual(held.Select(d => d.Text), wrote.Select(d => d.Text), "the step writes exactly the committed yard documents");
            CollectionAssert.AreEqual(InFileOrder(committed, held), InFileOrder(after, wrote), "in the committed order");
            Assert.AreEqual(heldListed, wroteListed, "and lists the same root in SceneRoots");
            Assert.AreEqual(before, WithoutTheYard(after), "and changes nothing else in the scene, byte for byte");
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
