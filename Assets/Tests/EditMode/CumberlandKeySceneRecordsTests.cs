using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Cumberland's key-scene records (docs/design/cmb-key-scenes): nine scenes written from the ground plan,
    /// every row unplaced, each naming the art group that draws it. Placement is a later, named step; these hold the data.</summary>
    public class CumberlandKeySceneRecordsTests
    {
        const string Folder = "Assets/_Project/Data/KeyScenes";
        const string Region = "region.cumberland";

        static readonly string[] Expected =
        {
            "keyscene.cmb_clubhouse", "keyscene.cmb_course", "keyscene.cmb_fork", "keyscene.cmb_marina", "keyscene.cmb_marina_ashore",
            "keyscene.cmb_north_beach", "keyscene.cmb_resort", "keyscene.cmb_route_91", "keyscene.cmb_village",
        };

        static readonly string[] Groups = { "A", "B", "C", "D", "E", "none", "other" };
        static readonly string[] Statuses = { "missing", "reuse" };
        static readonly string[] SignPieces = { "signBoard", "gateSign", "postSign", "roadSign", "holeSign" };

        static List<KeySceneDef> All() => AssetDatabase.FindAssets("t:KeySceneDef", new[] { Folder })
            .Select(g => AssetDatabase.LoadAssetAtPath<KeySceneDef>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(s => s != null).ToList();

        static List<KeySceneDef> Cumberland() => All().Where(s => s.RegionId == Region).OrderBy(s => s.Id, StringComparer.Ordinal).ToList();

        static string Option(KeyScenePiece piece, string key) => piece.Options?.FirstOrDefault(o => o.Key == key)?.Value;

        [Test]
        public void TheNineScenes_AreUnplacedData_InCumberland()
        {
            var scenes = Cumberland();
            CollectionAssert.AreEqual(Expected, scenes.Select(s => s.Id).ToArray());
            foreach (var scene in scenes)
            {
                Assert.That(scene.Placed, Is.False, scene.Id + " is placed: placement is a later, named step");
                Assert.That(scene.PlacementIds, Is.Empty, scene.Id);
                Assert.That(scene.Source, Does.Contain("plan.json, sha256"), scene.Id);
                Assert.That(scene.Pieces, Is.Not.Empty, scene.Id);
            }
        }

        [Test]
        public void EveryRow_HasAStableUniqueId_AKit_AnOwner_AndAPlaceInTheFrame()
        {
            var seen = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var scene in All())
                foreach (var piece in scene.Pieces)
                    if (scene.RegionId != Region) seen[piece.Id] = scene.Id;
            foreach (var scene in Cumberland())
                foreach (var piece in scene.Pieces)
                {
                    StringAssert.IsMatch(@"^[a-z][a-z0-9_]*\.cmb_[a-z0-9_]+$", piece.Id);
                    Assert.That(seen.ContainsKey(piece.Id), Is.False, piece.Id + " repeats in " + scene.Id + " and " + (seen.TryGetValue(piece.Id, out var o) ? o : ""));
                    seen[piece.Id] = scene.Id;
                    Assert.That(piece.Kit, Is.Not.Empty, piece.Id);
                    Assert.That(piece.Owner, Is.Not.Empty, piece.Id);
                    Assert.That(piece.Piece, Is.Not.Empty, piece.Id);
                    Assert.That(piece.Variants, Is.Not.Empty, piece.Id);
                    Assert.That(piece.Words, Is.Empty, "no words table entry exists for Cumberland yet: " + piece.Id);
                    Assert.That(piece.At.x, Is.InRange(-380f, 380f), piece.Id);
                    Assert.That(piece.At.y, Is.InRange(-280f, 280f), piece.Id);
                    Assert.That(piece.Z, Is.InRange(-6f, 12f), piece.Id);
                    Assert.That(piece.Dir, Is.InRange(0, 7), piece.Id);
                    Assert.That(System.Array.IndexOf(scene.RetiredIds, piece.Id), Is.EqualTo(-1), piece.Id);
                }
        }

        [Test]
        public void EveryRow_NamesItsArtGroupAndStatus_AndAReuseNamesItsSource()
        {
            foreach (var scene in Cumberland())
                foreach (var piece in scene.Pieces)
                {
                    string group = Option(piece, "cmb.artGroup"), status = Option(piece, "cmb.status");
                    Assert.That(group, Is.Not.Null, piece.Id);
                    Assert.That(Groups, Does.Contain(group.Trim('"')), piece.Id + " group " + group);
                    Assert.That(Statuses, Does.Contain((status ?? "").Trim('"')), piece.Id + " status " + status);
                    if (status == "\"reuse\"") Assert.That(Option(piece, "cmb.reuse"), Is.Not.Null.And.Not.Empty, piece.Id + " reuses nothing named");
                    Assert.That(Option(piece, "cmb.ownerScene"), Is.EqualTo("\"" + scene.Id + "\""), piece.Id);
                }
        }

        [Test]
        public void NoSignCarriesAnInventedName()
        {
            // The marina, the resort and the club have no names yet. A board carries plain working words or waits.
            var names = new Regex(@"heron\s*view", RegexOptions.IgnoreCase);
            foreach (var scene in Cumberland())
            {
                Assert.That(names.IsMatch(scene.DisplayName), Is.False, scene.Id);
                foreach (var piece in scene.Pieces)
                {
                    foreach (var option in piece.Options) Assert.That(names.IsMatch(option.Value ?? ""), Is.False, piece.Id + " " + option.Key);
                    if (System.Array.IndexOf(SignPieces, piece.Piece) < 0) continue;
                    Assert.That(Option(piece, "cmb.lettering") != null || Option(piece, "cmb.signWaiting") != null, Is.True,
                        piece.Id + " is a sign with neither working words nor a waiting name");
                }
            }
        }

        [Test]
        public void EveryLight_HangsOnARowOfItsScene()
        {
            foreach (var scene in Cumberland())
                foreach (var light in scene.Lights)
                    Assert.That(scene.Pieces.Any(p => p.Id == light.PieceId), Is.True, scene.Id + ": " + light.PieceId);
        }
    }
}
