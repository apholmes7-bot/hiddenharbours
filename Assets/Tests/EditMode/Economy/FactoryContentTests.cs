using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.Economy
{
    /// <summary>The authored pieces and the grey test floor say what the plan says, and nothing ships them.</summary>
    public sealed class FactoryContentTests
    {
        private const string Root = "Assets/_Project/Data/Factory";
        private const string TestFloor = Root + "/GreyTestFloor.asset", Apart = Root + "/GreyTestFloorApart.asset";
        private const string TestScene = "Assets/Tests/Scenes/FactoryGreyFloor.unity";

        private static IEnumerable<FactoryPieceDef> Pieces() => AssetDatabase.FindAssets("t:FactoryPieceDef", new[] { Root })
            .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<FactoryPieceDef>);

        [Test]
        public void EveryKindOfPieceHasOneAsset()
        {
            var kinds = Pieces().Select(piece => piece.Kind).ToArray();
            // A fixture only takes up squares, so there may be a table and a cupboard; of every machine there is one.
            Assert.That(kinds.Where(kind => kind != FactoryPieceKind.Fixture), Is.Unique);
            Assert.That(kinds.Distinct().Count(), Is.EqualTo(System.Enum.GetValues(typeof(FactoryPieceKind)).Length));
            Assert.That(Pieces().Select(piece => piece.Id), Is.Unique);
            foreach (FactoryPieceDef piece in Pieces())
            {
                Assert.That(piece.Id, Does.Match(@"^factorypiece\.[a-z][a-z0-9_]*$"));
                Assert.DoesNotThrow(() => piece.BuildSpec(), piece.name);
            }
        }

        [Test]
        public void TheTestFloorStandsAsDrawn()
        {
            var def = AssetDatabase.LoadAssetAtPath<FactoryFloorDef>(TestFloor);
            Assert.That(def, Is.Not.Null);
            FactoryFloor floor = def.BuildFloor(12);
            Assert.That(new[] { floor.Spec.Cols, floor.Spec.Rows }, Is.EqualTo(new[] { 12, 5 }));
            FactoryPiece at = floor.On(new FloorCell(1, 1));
            var line = new List<FactoryPieceKind>();
            for (; at != null; at = at.Next) line.Add(at.Kind);
            Assert.That(line, Is.EqualTo(new[]
            {
                FactoryPieceKind.WashTrough, FactoryPieceKind.Belt, FactoryPieceKind.Belt, FactoryPieceKind.Belt,
                FactoryPieceKind.Belt, FactoryPieceKind.Belt, FactoryPieceKind.PackingTable, FactoryPieceKind.CrateStand
            }));
            Assert.That(floor.On(new FloorCell(11, 0)).Kind, Is.EqualTo(FactoryPieceKind.Crank));
        }

        [Test]
        public void TheFloorApartIsTheSameFloorThreeMovesAway()
        {
            var def = AssetDatabase.LoadAssetAtPath<FactoryFloorDef>(Apart);
            Assert.That(def, Is.Not.Null);
            FactoryFloor floor = def.BuildFloor(12);
            FactoryFloor whole = AssetDatabase.LoadAssetAtPath<FactoryFloorDef>(TestFloor).BuildFloor(12);
            Assert.That(floor.PieceCount, Is.EqualTo(whole.PieceCount));
            int away = 0;
            for (int i = 0; i < floor.PieceCount; i++)
            {
                Assert.That(floor.PieceAt(i).Kind, Is.EqualTo(whole.PieceAt(i).Kind));
                if (!floor.PieceAt(i).At.Equals(whole.PieceAt(i).At) || floor.PieceAt(i).Facing != whole.PieceAt(i).Facing) away++;
            }
            Assert.That(away, Is.EqualTo(3));
        }

        [Test]
        public void TheFloorWhereThingsWearStartsGood()
        {
            FactoryFloor floor = AssetDatabase.LoadAssetAtPath<FactoryFloorDef>(Root + "/GreyTestFloorWears.asset").BuildFloor(12);
            Assert.That(floor.Spec.Wears, Is.True);
            for (int i = 0; i < floor.PieceCount; i++) Assert.That(floor.PeopleCanCome(floor.PieceAt(i)), Is.True, floor.PieceAt(i).Spec.Id);
            Assert.That(floor.PieceCount, Is.EqualTo(10));
        }

        [Test]
        public void TheTestSceneIsInNoBuild()
        {
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(TestScene), Is.Not.Null);
            Assert.That(EditorBuildSettings.scenes.Select(scene => scene.path), Has.No.Member(TestScene));
        }

        [Test]
        public void NothingInTheGameLoadsIt()
        {
            Assert.That(Root, Does.Not.Contain("Resources"));
            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            string[] used = AssetDatabase.GetDependencies(scenes, true);
            Assert.That(used.Where(path => path.StartsWith(Root)).ToArray(), Is.Empty);
        }
    }
}
