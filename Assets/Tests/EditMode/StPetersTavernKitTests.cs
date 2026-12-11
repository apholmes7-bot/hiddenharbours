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
        public void TheBackBarAndBoothsReplaceTheShelfAndBackTables_ThePubTableAndStoolAreNotStood()
        {
            string[] doubles = { "pubTable", "pubStool" };
            Assert.That(Kit.Furniture.Where(p => doubles.Contains(p.Key)), Is.Empty);
            Assert.That(Kit.Furniture.Count(p => p.Key == "backBar"), Is.EqualTo(1));
            Assert.That(Kit.Furniture.Count(p => p.Key == "booth"), Is.EqualTo(2));
            foreach (string name in Kit.Retired)
                Assert.That(StPetersTavern.Furniture.Any(p => p.Name == name), Is.False, name + " is retired");
            Assert.That(StPetersTavern.Furniture.Count(p => p.Sheet.Stem == StPetersTavern.BackShelf.Stem), Is.Zero,
                        "no shelf beside the back bar");
        }

        [Test]
        public void ThePrefabHasNoRetiredPiece_AndEachMovedPieceStandsWhereTheListSays()
        {
            var go = Object.Instantiate(Prefab());
            try
            {
                Transform ground = go.transform.Find(BuildingInteriorStander.PropsChildName);
                Transform upper = go.transform.Find(BuildingInteriorStander.UpperPropsChildName);
                foreach (var (name, change) in Kit.Tidy(ground, upper, Lift(go), apply: false))
                    Assert.That(change, Is.EqualTo(Kit.OwnChange.Unchanged), name);
                foreach (string name in Kit.Retired)
                    Assert.That(ground.Cast<Transform>().Concat(upper.Cast<Transform>()).Any(t => t.name == name), Is.False, name);
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>The west booth's two benches are the table seats A and B: each seat is one of the booth's
        /// <c>seatW</c> and <c>seatE</c> points, turned by its facing, the sitters facing each other.</summary>
        [Test]
        public void TheWestBoothsBenches_AreTheTwoTableSeats()
        {
            Kit.KitPiece booth = Kit.Furniture.Single(p => p.Name == "booth west");
            var def = AssetDatabase.LoadAssetAtPath<SetPieceDef>(booth.DefPath);
            var benches = new System.Collections.Generic.List<Vector2>();
            foreach (string anchor in new[] { "seatW", "seatE" })
            {
                Assert.That(def.TryGetAnchor(anchor, out Vector3 at), Is.True, anchor);
                Vector2 across = SetPieceDef.ToWorld(new Vector2(at.x, at.y), booth.RigDir);
                benches.Add(booth.Offset + new Vector2(across.x, across.y * SpriteLightMath.GroundDepthScale));
            }
            Assert.That(booth.Seats, Is.EquivalentTo(new[] { StPetersRoutines.StationTavernTableA, StPetersRoutines.StationTavernTableB }));
            foreach (string id in booth.Seats)
            {
                StPetersTavern.Seat seat = StPetersTavern.Seats.Single(s => s.Id == id);
                Assert.That(benches.Min(b => Vector2.Distance(b, seat.Offset)), Is.LessThan(0.01f), id + " is on a bench");
                bool west = seat.Offset.x < booth.Offset.x;
                Assert.That(seat.Heading, Is.EqualTo(west ? 90f : 270f), id + " faces across the table");
            }
        }

        [Test]
        public void WallPieces_HangOnTheBackWall_AndRankBehindTheRoom_OrJustOverWhatTheyStandAbove()
        {
            var go = Object.Instantiate(Prefab());
            try
            {
                var plan = Kit.Plan(new Kit.EditorKitAssets(), Lift(go));
                foreach (Kit.Stood s in plan.Where(s => s.Piece.How == Kit.Mount.Wall))
                {
                    Assert.That(s.Piece.Offset.y, Is.EqualTo(Kit.BackWallY).Within(1e-4f), s.Piece.Name);
                    Assert.That(s.Walls, Is.Empty, s.Piece.Name + " blocks nobody");
                    if (s.Piece.Over == null)
                    {
                        Assert.That(s.Local.y + s.SortPivotYOffset, Is.EqualTo(Kit.BackWallY).Within(1e-4f),
                                    s.Piece.Name + " is ranked at the wall's foot");
                        continue;
                    }
                    Kit.Stood under = plan.Single(u => u.Piece.Name == s.Piece.Over);
                    float rank = s.Local.y + s.SortPivotYOffset;
                    Assert.That(rank, Is.LessThan(under.Local.y + under.SortPivotYOffset), s.Piece.Name + " draws over the " + under.Piece.Name);
                    Assert.That(rank, Is.EqualTo(under.FootMin.y - Kit.OverRankMetres).Within(1e-4f), s.Piece.Name + " is ranked at its front edge");
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>The back bar is ranked at its front edge, so the keeper behind the counter draws over it; a
        /// booth just inside its back edge, so the people on its benches draw over it.</summary>
        [Test]
        public void TheBackBarRanksAtItsFront_TheBoothsInsideTheirBack()
        {
            var go = Object.Instantiate(Prefab());
            try
            {
                var plan = Kit.Plan(new Kit.EditorKitAssets(), Lift(go));
                Kit.Stood bar = plan.Single(s => s.Piece.Name == "back bar");
                Vector2 keeper = StPetersTavern.Posts.Single(s => s.Id == StPetersRoutines.StationTavernKeeper).Offset;
                Assert.That(bar.Local.y + bar.SortPivotYOffset, Is.EqualTo(bar.FootMin.y).Within(1e-4f));
                Assert.That(keeper.y, Is.LessThan(bar.FootMin.y), "the keeper stands in front of the back bar");
                // The Y-sort's order is round(-y x OrdersPerMetre): the chalkboard on the back bar's top must land
                // on an order of its own between the back bar's and the keeper's.
                Kit.Stood board = plan.Single(s => s.Piece.Name == "chalkboard");
                int Order(float y) => Mathf.RoundToInt(-y * HiddenHarbours.Core.SortingBands.OrdersPerMetre);
                Assert.That(Order(board.Local.y + board.SortPivotYOffset), Is.GreaterThan(Order(bar.FootMin.y)), "the board draws over the back bar");
                Assert.That(Order(keeper.y), Is.GreaterThan(Order(board.Local.y + board.SortPivotYOffset)), "the keeper draws over the board");
                foreach (Kit.Stood booth in plan.Where(s => s.Piece.Key == "booth"))
                {
                    float rank = booth.Local.y + booth.SortPivotYOffset;
                    Assert.That(rank, Is.EqualTo(booth.FootMax.y - Kit.BackRankInsetMetres).Within(1e-4f), booth.Piece.Name);
                    foreach (string id in booth.Piece.Seats)
                        Assert.That(StPetersTavern.Seats.Single(s => s.Id == id).Offset.y, Is.LessThan(rank), id + " draws over the booth");
                    // its back on the wall's foot, within the centimetre the foot was measured to off the plates
                    Assert.That(booth.FootMax.y, Is.EqualTo(Kit.BackWallFootY).Within(0.01f), booth.Piece.Name + " backs onto the wall");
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
