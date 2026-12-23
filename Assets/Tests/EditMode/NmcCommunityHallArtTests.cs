using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class NmcCommunityHallArtTests
    {
        [TestCase(true)]
        [TestCase(false)]
        public void ReportUniqueBuildingAndEquipmentTextures(bool plant)
        {
            var b = plant ? NmcBuildingShells.FishPlant : NmcBuildingShells.CommunityHall;
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(b.PrefabPath);
            var front = AssetDatabase.LoadAssetAtPath<StoreFrontDef>(
                plant ? NmcFishPlantArt.FrontPath : NmcCommunityHallArt.FrontPath);
            string kit = plant ? "/NineMileCreek/FishPlant/" : "/NineMileCreek/Gym/";
            var textures = root.GetComponentsInChildren<SpriteRenderer>(true).Select(r => r.sprite)
                .Concat(front.Pieces.SelectMany(piece => new[] { piece.Sprite, piece.NightSprite }))
                .Where(sprite => sprite).Select(sprite => sprite.texture).Distinct()
                .Where(t => t.name.StartsWith(b.Name + "_", System.StringComparison.Ordinal)
                            || AssetDatabase.GetAssetPath(t).Contains(kit)).ToList();
            Assert.That(textures, Is.Not.Empty);
            long rgba = textures.Sum(t => 4L * t.width * t.height);
            long runtime = textures.Sum(t => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t));
            Debug.Log($"NMC textures {b.Name} sheets {textures.Count} RGBA bytes {rgba} runtime {runtime} " +
                string.Join(", ", textures.Select(t => $"{t.name} {t.width}x{t.height} {t.format}")));
        }

        [Test]
        public void BothRoofsUseTheSameShellRendererPathAsTheWholesalers()
        {
            SpriteRenderer Roof(NmcBuildingShells.Shell building)
            {
                var shell = AssetDatabase.LoadAssetAtPath<GameObject>(building.PrefabPath).transform.Find("Shell");
                Assert.That(shell.GetComponent<YSortSprite>(), Is.Not.Null, building.Name);
                return shell.GetComponent<SpriteRenderer>();
            }

            var material = Roof(NmcBuildingShells.BoatGearWholesaler).sharedMaterial;
            Assert.That(material, Is.Not.Null);
            foreach (var b in new[] { NmcBuildingShells.FishingGearWholesaler,
                NmcBuildingShells.FishPlant, NmcBuildingShells.CommunityHall })
                Assert.That(Roof(b).sharedMaterial, Is.EqualTo(material), b.Name);
        }

        [Test]
        public void ParishHallHasItsOwnCutawayAndTheEightFittedGymPieces()
        {
            var hall = NmcBuildingShells.CommunityHall;
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(hall.PrefabPath).transform;
            var shell = root.Find("Shell");
            var room = root.Find(BuildingInteriorStander.RoomChildName).GetComponent<SpriteRenderer>();
            Assert.That(room.sprite.name, Is.EqualTo("NmcCommunityHall_cutaway"));
            Assert.That(room.sortingOrder, Is.EqualTo(InteriorCatalog.RoomSortingOrder));
            Assert.That(shell.GetComponent<YSortSprite>().SortPivotYOffset, Is.EqualTo(-5.785f).Within(.002f));
            var outer = shell.GetComponent<SpriteRenderer>().sprite;
            Assert.That(outer.name, Is.EqualTo("communityHall_day"));
            var front = AssetDatabase.LoadAssetAtPath<StoreFrontDef>(NmcCommunityHallArt.FrontPath);
            Assert.That(front.BuildingName, Is.EqualTo(hall.Name));
            var glass = front.Pieces.Single(p => p.NightSprite).NightSprite;
            Assert.That(glass, Is.SameAs(NmcOutskirtsLayer.Load("communityHall_night")));
            Assert.That(glass.pixelsPerUnit, Is.EqualTo(outer.pixelsPerUnit));
            Assert.That(front.Pieces.All(p => p.HideWhileInside), Is.True);
            Assert.That(front.Pieces.Count(p => p.Glows), Is.EqualTo(1));
            var props = root.Find(BuildingInteriorStander.PropsChildName);
            var fp = NmcBuildingShells.FootprintAt(hall, Vector2.zero);
            var blocks = NmcBuildingShells.Layout(hall);
            Assert.That(NmcCommunityHallArt.Equipment.Length, Is.EqualTo(hall.Fittings.Length + 1));
            foreach (var (block, key, direction) in NmcCommunityHallArt.Equipment)
            {
                var t = props.Find(key);
                var centre = blocks.Single(b => b.Name == block).Model.center;
                Assert.That(Vector2.Distance(t.position - root.position, fp.ModelToWorld(centre)), Is.LessThan(.001f), key);
                Assert.That(t.GetComponent<SpriteRenderer>().sprite.name,
                    Is.EqualTo("SetPiece_" + key + "_" + SetPieceDef.FrameForRigDir(direction)));
            }
        }
    }
}
