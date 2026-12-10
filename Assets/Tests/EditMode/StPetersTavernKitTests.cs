using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.World;
using Kit = HiddenHarbours.App.Editor.StPetersTavernKit;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The tavern furniture kit, placed.</b> Every kit piece the tavern names is a Def on disk with a picture
    /// for its facing; each stands once in the prefab under its storey's furniture root, found by its placement
    /// id, exactly where the step plans it (so a second run of the step changes nothing); every solid piece keeps
    /// clear of the seats, the keeper's posts, the door and the staff doorway and of the tavern's own furniture;
    /// and the kit's alternatives to pieces the bar already has are not stood beside them.
    /// </summary>
    public sealed class StPetersTavernKitTests
    {
        static GameObject Prefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
            Assert.That(prefab, Is.Not.Null, StPetersTavern.PrefabPath);
            return prefab;
        }

        static Vector2 Lift(GameObject tavern) => StPetersTavern.UpperLift(tavern.GetComponent<BuildingInterior>());

        [Test]
        public void EveryKitPiece_IsADefOnDisk_WithAPictureForItsFacing_AndAStableId()
        {
            foreach (Kit.KitPiece p in Kit.Furniture)
            {
                var def = AssetDatabase.LoadAssetAtPath<SetPieceDef>(p.DefPath);
                Assert.That(def, Is.Not.Null, p.DefPath);
                Assert.That(def.Id, Does.StartWith("prop.tavern_"), p.Name);
                Assert.That(def.SpriteFor(SetPieceDef.FrameForRigDir(p.RigDir)), Is.Not.Null, p.Name);
            }
            Assert.That(Kit.Furniture.Select(p => p.PlacementId).Distinct().Count(), Is.EqualTo(Kit.Furniture.Length),
                        "one placement id per piece");
        }

        [Test]
        public void ThePlan_KeepsClearOfEverySeatPostDoorAndTheTavernsOwnFurniture()
        {
            var go = Object.Instantiate(Prefab());
            try
            {
                var plan = Kit.Plan(new Kit.EditorKitAssets(), Lift(go));
                Assert.DoesNotThrow(() => Kit.CheckClearances(plan));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void ThePrefabStandsEveryPieceOnce_WhereThePlanSays_SoASecondRunChangesNothing()
        {
            var go = Object.Instantiate(Prefab());
            try
            {
                Transform ground = go.transform.Find(BuildingInteriorStander.PropsChildName);
                Transform upper = go.transform.Find(BuildingInteriorStander.UpperPropsChildName);
                Assert.That(ground, Is.Not.Null);
                Assert.That(upper, Is.Not.Null);
                var plan = Kit.Plan(new Kit.EditorKitAssets(), Lift(go));
                var stood = Kit.Stand(ground, upper, plan, apply: false);
                foreach (var (s, change) in stood)
                    Assert.That(change, Is.EqualTo(Kit.Change.Unchanged), s.Piece.Name + " differs from the plan");
                foreach (Kit.KitPiece p in Kit.Furniture)
                {
                    Transform root = p.Level == 1 ? upper : ground;
                    int n = root.GetComponentsInChildren<SetPiecePlacement>(true).Count(x => x.PlacementId == p.PlacementId);
                    Assert.That(n, Is.EqualTo(1), p.Name + " stands once on its own storey");
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheBarKeepsItsOwnShelfTablesAndStools_TheKitsAlternativesAreNotStoodBesideThem()
        {
            string[] alternatives = { "backBar", "pubTable", "pubStool" };
            Assert.That(Kit.Furniture.Where(p => alternatives.Contains(p.Key)), Is.Empty);
            Assert.That(StPetersTavern.Furniture.Count(p => p.Name == "back shelf"), Is.EqualTo(1));
        }

        [Test]
        public void WallPieces_HangOnTheBackWall_AndRankBehindTheRoom()
        {
            var go = Object.Instantiate(Prefab());
            try
            {
                foreach (Kit.Stood s in Kit.Plan(new Kit.EditorKitAssets(), Lift(go)).Where(s => s.Piece.How == Kit.Mount.Wall))
                {
                    Assert.That(s.Piece.Offset.y, Is.EqualTo(Kit.BackWallY).Within(1e-4f), s.Piece.Name);
                    Assert.That(s.Local.y + s.SortPivotYOffset, Is.EqualTo(Kit.BackWallY).Within(1e-4f),
                                s.Piece.Name + " is ranked at the wall's foot");
                    Assert.That(s.Walls, Is.Empty, s.Piece.Name + " blocks nobody");
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Indoors there is no sun: the kit's pictures throw no sun shadow, as the tavern's own furniture
        /// (its <c>Interior*</c> sheets) throws none.</summary>
        [Test]
        public void TheKitsPieces_ThrowNoSunShadowIndoors()
        {
            var rules = Resources.Load<SunCasterRules>(nameof(SunCasterRules));
            Assert.That(rules, Is.Not.Null);
            foreach (Kit.KitPiece p in Kit.Furniture)
            {
                var def = AssetDatabase.LoadAssetAtPath<SetPieceDef>(p.DefPath);
                Sprite sprite = def.SpriteFor(SetPieceDef.FrameForRigDir(p.RigDir));
                Assert.That(rules.IsExcludedSprite(sprite), Is.True, sprite.name);
            }
        }

        [Test]
        public void GapToBox_IsZeroInside_AndTheStraightDistanceOutside()
        {
            Assert.That(Kit.GapToBox(Vector2.zero, -Vector2.one, Vector2.one), Is.EqualTo(0f));
            Assert.That(Kit.GapToBox(new Vector2(4f, 5f), Vector2.zero, Vector2.one), Is.EqualTo(5f).Within(1e-5f));
        }
    }
}
