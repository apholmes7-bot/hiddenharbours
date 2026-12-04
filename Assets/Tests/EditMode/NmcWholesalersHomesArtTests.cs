using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Nine Mile Creek's two wholesalers and three houses for sale, dressed in their baked art
    /// (<see cref="NmcBuildingArt"/>): each prefab wears its exterior and its furnished cutaway at one pixel size
    /// (no mixels), sorted at its front wall's foot, with no projected sprite shadow (as no building has); the greybox is switched off but its
    /// walls still stand; each shop piece stands on a solid block of the layout; each shop's front keeps its
    /// keeper's counter hours and lights a lamp at every gooseneck on its face; each house has a kitchen and a
    /// bathroom, and a FOR SALE sign in front of it, clear of the roads. The shells' placing, footprints, roads and
    /// rooms are <see cref="NmcBuildingShellsTests"/>' (the houses are among its shells).
    /// </summary>
    public class NmcWholesalersHomesArtTests
    {
        const float Tolerance = 1e-3f;

        static IEnumerable<string> Names() => NmcBuildingArt.All.Select(d => d.Shell.Name);
        static IEnumerable<string> ShopNames() => NmcBuildingArt.All.Where(d => d.IsShop).Select(d => d.Shell.Name);
        static IEnumerable<string> HouseNames() => NmcBuildingArt.All.Where(d => !d.IsShop).Select(d => d.Shell.Name);
        static NmcBuildingArt.ArtDressing Of(string name) => NmcBuildingArt.All.Single(d => d.Shell.Name == name);

        static GameObject Prefab(NmcBuildingArt.ArtDressing d)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(d.Shell.PrefabPath);
            Assert.That(prefab, Is.Not.Null, d.Shell.PrefabPath);
            return prefab;
        }

        static StoreFrontDef Front(NmcBuildingArt.ArtDressing d)
        {
            StoreFrontDef[] all = Resources.LoadAll<StoreFrontDef>(StoreFrontDef.ResourcesFolder);
            Assert.That(all.Count(f => f.Id == d.FrontId), Is.EqualTo(1), "exactly one " + d.FrontId);
            return all.Single(f => f.Id == d.FrontId);
        }

        [Test]
        public void TheFiveAreDistinct_AndEachIsOneOfTheTownsShells()
        {
            Assert.That(NmcBuildingArt.All.Select(d => d.Shell.Name).Distinct().Count(), Is.EqualTo(5));
            Assert.That(NmcBuildingArt.All.Select(d => d.Shell.BuildingKey).Distinct().Count(), Is.EqualTo(5), "building keys");
            Assert.That(NmcBuildingArt.All.Select(d => d.Art).Distinct().Count(), Is.EqualTo(5), "art");
            foreach (var d in NmcBuildingArt.All)
                Assert.That(NmcBuildingShells.All, Does.Contain(d.Shell), d.Shell.Name + " is placed by the buildings patch");
            var fronts = NmcBuildingArt.All.Where(d => d.IsShop).Select(d => d.FrontId).ToList();
            Assert.That(fronts.Distinct().Count(), Is.EqualTo(fronts.Count));
            Assert.That(fronts.All(f => f.StartsWith("storefront.nmc_")), Is.True, string.Join(", ", fronts));
        }

        [Test]
        public void EachPrefabWearsItsExteriorAndCutaway_AtOnePixelSize([ValueSource(nameof(Names))] string name)
        {
            var d = Of(name);
            GameObject prefab = Prefab(d);
            Transform shell = prefab.transform.Find("Shell");
            Transform room = prefab.transform.Find(BuildingInteriorStander.RoomChildName);
            var shellArt = shell.GetComponent<SpriteRenderer>();
            var roomArt = room.GetComponent<SpriteRenderer>();
            Assert.That(shellArt.sprite, Is.SameAs(NmcBuildingArt.LoadSprite(d.Exterior)));
            Assert.That(roomArt.sprite, Is.SameAs(NmcBuildingArt.LoadSprite(d.Cutaway)));
            Assert.That(prefab.GetComponent<BuildingInterior>(), Is.Not.Null);
            Assert.That(((Vector2)shell.localPosition - NmcBuildingArt.ExteriorAt(d)).magnitude, Is.LessThan(Tolerance),
                        "the exterior stands where its plan centre lands on the art's offset");
            Assert.That(((Vector2)room.localPosition - NmcBuildingArt.ArtOffset(d)).magnitude, Is.LessThan(Tolerance),
                        "the cutaway stands at the art's pivot");
            foreach (Transform t in new[] { shell, room })
            {
                Assert.That(t.localScale, Is.EqualTo(Vector3.one), t.name + ": scaled art is a mixel");
                Assert.That(t.GetComponent<SpriteRenderer>().color, Is.EqualTo(Color.white), t.name + " untinted");
            }
            Assert.That(shell.GetComponent<YSortSprite>().SortPivotYOffset, Is.EqualTo(NmcBuildingArt.SortFootFromPivot(d)).Within(Tolerance));
            Assert.That(NmcBuildingArt.SortFoot(d),
                        Is.EqualTo(-d.Shell.LengthMetres * 0.5f * IsoGround.GroundDepthScale).Within(0.01f),
                        "the sidecar's sort foot is the shell's front wall's foot");
            Assert.That(prefab.GetComponentsInChildren<SpriteShadow>(true), Is.Empty,
                        "no baked sprite shadow on the prefab: the runtime sun caster gives each building its own");
        }

        /// <summary>The bungalow's site had a red oak standing over its east end; each house keeps a front yard clear
        /// of trees and hedges, so its face and its room are never drawn under a canopy.</summary>
        [Test]
        public void EachHouseClearsAFrontYard_InFrontOfItsDoor([ValueSource(nameof(HouseNames))] string name)
        {
            var d = Of(name);
            Assert.That(d.Shell.YardMetres, Is.EqualTo(NmcSaleHouses.FrontYardMetres));
            Rect footprint = NmcBuildingShells.WorldRect(d.Shell), clear = NmcBuildingShells.ClearRect(d.Shell);
            Assert.That(footprint.yMin - clear.yMin,
                        Is.EqualTo(NmcBuildingShells.ClearMarginMetres + NmcSaleHouses.FrontYardMetres).Within(Tolerance),
                        "the yard runs out in front of the south door");
            Assert.That(clear.yMax - footprint.yMax, Is.EqualTo(NmcBuildingShells.ClearMarginMetres).Within(Tolerance), "behind");
            Assert.That(footprint.xMin - clear.xMin, Is.EqualTo(NmcBuildingShells.ClearMarginMetres).Within(Tolerance), "west");
        }

        [Test]
        public void EverySpriteTheFiveWear_IsThirtyTwoToTheMetre_PointFiltered_AndUnscaled([ValueSource(nameof(Names))] string name)
        {
            GameObject prefab = Prefab(Of(name));
            foreach (SpriteRenderer r in prefab.GetComponentsInChildren<SpriteRenderer>(true).Where(r => r.enabled && r.sprite != null))
            {
                if (PrefabUtility.IsPartOfPrefabInstance(r.gameObject)) continue;   // the shared fixtures keep their own rules
                string path = AssetDatabase.GetAssetPath(r.sprite);
                Assert.That(r.sprite.pixelsPerUnit, Is.EqualTo(32f), path);
                Assert.That(r.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point), path);
                Assert.That(r.transform.lossyScale, Is.EqualTo(Vector3.one), $"{r.name} draws {path} scaled");
            }
        }

        [Test]
        public void TheGreyboxIsSwitchedOff_ButItsWallsStand([ValueSource(nameof(Names))] string name)
        {
            var d = Of(name);
            GameObject prefab = Prefab(d);
            Transform props = prefab.transform.Find(BuildingInteriorStander.PropsChildName);
            var blocks = NmcBuildingShells.Layout(d.Shell);
            foreach (var b in blocks)
            {
                Transform quad = props.Find(b.Name);
                Assert.That(quad, Is.Not.Null, b.Name);
                Assert.That(quad.GetComponent<SpriteRenderer>().enabled, Is.False, b.Name + " still draws its greybox");
            }
            foreach (Transform c in props)
                if (c.name.StartsWith("Zone_")) Assert.That(c.GetComponent<SpriteRenderer>().enabled, Is.False, c.name);
            Transform step = prefab.transform.Find("DoorStep");
            if (step != null) Assert.That(step.GetComponent<SpriteRenderer>().enabled, Is.False, "the greybox doorstep");
            var inner = prefab.transform.Find("InnerWalls").GetComponents<PolygonCollider2D>();
            Assert.That(inner.Length, Is.EqualTo(blocks.Count(b => b.Solid) + d.Shell.Fixtures.Count(f => f.SolidFootprint)),
                        "one inner wall per solid block");
        }

        [Test]
        public void EachShopPieceStandsOnASolidBlock_SortedAtItsFrontFoot([ValueSource(nameof(ShopNames))] string name)
        {
            var d = Of(name);
            GameObject prefab = Prefab(d);
            Transform props = prefab.transform.Find(BuildingInteriorStander.PropsChildName);
            InteriorFootprint fp = NmcBuildingShells.FootprintAt(d.Shell, Vector2.zero);
            Assert.That(d.Pieces, Is.Not.Empty);
            foreach ((string blockName, string sprite) in d.Pieces)
            {
                var b = NmcBuildingShells.Layout(d.Shell).Single(x => x.Name == blockName);
                Assert.That(b.Solid, Is.True, blockName + " is walked through");
                Transform art = props.Find(NmcBuildingArt.ArtPrefix + blockName);
                Assert.That(art, Is.Not.Null, blockName + " has no art");
                Assert.That(art.GetComponent<SpriteRenderer>().sprite, Is.SameAs(NmcBuildingArt.LoadSprite(sprite)));
                Vector2 want = fp.ModelToWorld(b.Model.center) - (Vector2)props.localPosition;
                Assert.That(((Vector2)art.localPosition - want).magnitude, Is.LessThan(Tolerance), blockName);
                Assert.That(art.GetComponent<YSortSprite>().SortPivotYOffset,
                            Is.EqualTo(-b.Model.height * 0.5f * IsoGround.GroundDepthScale).Within(Tolerance));
                float hw = d.Shell.WidthMetres * 0.5f + Tolerance, hl = d.Shell.LengthMetres * 0.5f + Tolerance;
                Rect inner = Rect.MinMaxRect(-hw, -hl, hw, hl);
                Assert.That(inner.Contains(b.Model.min) && inner.Contains(b.Model.max), Is.True, blockName + " is inside the walls");
            }
        }

        [Test]
        public void EachFrontKeepsItsKeepersCounterHours_AndLightsEveryGooseneckOnTheFace([ValueSource(nameof(ShopNames))] string name)
        {
            var d = Of(name);
            StoreFrontDef front = Front(d);
            (float opens, float closes) = NmcBuildingArt.Hours(d);
            Assert.That(front.OpensHour, Is.EqualTo(opens));
            Assert.That(front.ClosesHour, Is.EqualTo(closes));
            Assert.That(closes, Is.GreaterThan(opens));
            Assert.That(front.BuildingName, Is.EqualTo(d.Shell.Name), "the director finds the building by this name");
            Assert.That(front.Material, Is.Not.Null, "the village props' material");

            var lamps = NmcBuildingArt.Lamps(d);
            Assert.That(lamps.Count, Is.GreaterThanOrEqualTo(2), "the board has a gooseneck at each end");
            var glows = front.Pieces.Where(p => p.Glows).ToList();
            Assert.That(glows.Count, Is.EqualTo(lamps.Count), "a light per painted lamp");
            Sprite ext = NmcBuildingArt.LoadSprite(d.Exterior);
            Vector2 art = NmcBuildingArt.ExteriorAt(d);
            float halfWidth = d.Shell.WidthMetres * 0.5f, foot = NmcBuildingArt.SortFoot(d);
            float top = (ext.rect.height - ext.pivot.y) / ext.pixelsPerUnit;
            foreach (StoreFrontPiece lamp in glows)
            {
                Vector2 o = lamp.Offset - art;
                Assert.That(Mathf.Abs(lamp.Offset.x), Is.LessThanOrEqualTo(halfWidth), lamp.Id + " is off the face");
                Assert.That(o.y, Is.GreaterThan(foot).And.LessThan(top), lamp.Id + " is on the wall, above the ground");
                Assert.That(lamp.HideWhileInside, Is.True, lamp.Id + " goes with the wall");
                Assert.That(lamp.Id, Does.Match("^front\\.[a-z0-9_]+$"));
            }
            Assert.That(front.Pieces.Select(p => p.Id).Distinct().Count(), Is.EqualTo(front.Pieces.Count), "piece ids");
        }

        [Test]
        public void EachFrontsNightPictures_LieExactlyOverTheExterior([ValueSource(nameof(ShopNames))] string name)
        {
            var d = Of(name);
            StoreFrontDef front = Front(d);
            Sprite ext = NmcBuildingArt.LoadSprite(d.Exterior);
            StoreFrontPiece night = front.Pieces.Single(p => p.NightSprite != null);
            Assert.That(night.HideWhileInside, Is.True);
            Assert.That((night.Offset - NmcBuildingArt.ExteriorAt(d)).magnitude, Is.LessThan(Tolerance));
            Assert.That(night.NightSpriteWhileOpen, Is.Not.Null, "the windows lit while it is open after dark");
            Assert.That(night.NightSprite, Is.Not.SameAs(night.NightSpriteWhileOpen));
            foreach (Sprite s in new[] { night.NightSprite, night.NightSpriteWhileOpen })
            {
                Assert.That(s.rect.size, Is.EqualTo(ext.rect.size), s.name);
                Assert.That(s.pivot, Is.EqualTo(ext.pivot), s.name);
                Assert.That(s.pixelsPerUnit, Is.EqualTo(ext.pixelsPerUnit), s.name);
            }
        }

        /// <summary>A house's exterior is pivoted at its front wall's foot, so the runtime sun shadow grows from the
        /// foot back over the roof; pivoted at the plan centre it laid a dark slab out over the front yard.</summary>
        [Test]
        public void EachHouseExterior_IsPivotedAtItsFrontWallsFoot([ValueSource(nameof(HouseNames))] string name)
        {
            var d = Of(name);
            Assert.That(NmcBuildingArt.SortFootFromPivot(d), Is.EqualTo(0f).Within(1f / 32f), "the pivot is the front wall's foot");
            Sprite ext = NmcBuildingArt.LoadSprite(d.Exterior), night = NmcBuildingArt.LoadSprite(d.Night);
            Assert.That(night, Is.Not.Null, d.Night);
            Assert.That(night.pivot, Is.EqualTo(ext.pivot), "the night picture lies exactly over the day one");
            Assert.That(night.rect.size, Is.EqualTo(ext.rect.size));
        }

        [Test]
        public void EachHouseHasAKitchenAndABathroom([ValueSource(nameof(HouseNames))] string name)
        {
            var s = Of(name).Shell;
            Assert.That(s.Zones.Any(z => z.Name == "Kitchen"), Is.True, s.Name + " has no kitchen");
            Assert.That(s.Zones.Any(z => z.Name == "Bath"), Is.True, s.Name + " has no bathroom");
            Assert.That(s.Blocks.Any(b => b.Name.StartsWith("KitchenCounter") && b.Solid), Is.True, "a kitchen counter");
            Assert.That(s.Blocks.Any(b => b.Name == "Tub" && b.Solid), Is.True, "a tub");
            // grown by a hair: a room runs right up to its walls, and Rect.Contains leaves out the far edges
            float hw = s.WidthMetres * 0.5f + Tolerance, hl = s.LengthMetres * 0.5f + Tolerance;
            Rect inner = Rect.MinMaxRect(-hw, -hl, hw, hl);
            foreach (var z in s.Zones)
                Assert.That(inner.Contains(z.Model.min) && inner.Contains(z.Model.max), Is.True, $"{s.Name}/{z.Name} is outside its walls");
        }

        [Test]
        public void EachHouseHasAForSaleSignInFrontOfIt_ClearOfTheRoadsAndTheWalls([ValueSource(nameof(HouseNames))] string name)
        {
            var d = Of(name);
            GameObject prefab = Prefab(d);
            Transform sign = prefab.transform.Find(NmcBuildingArt.OutsideName + "/" + NmcBuildingArt.ForSaleSignName);
            Assert.That(sign, Is.Not.Null, "no FOR SALE sign");
            Assert.That(sign.GetComponent<SpriteRenderer>().sprite.name, Is.EqualTo(NmcBuildingArt.ForSaleSignSprite));
            Assert.That(sign.GetComponent<YSortSprite>(), Is.Not.Null);
            Assert.That(sign.GetComponent<BoxCollider2D>(), Is.Not.Null, "its post blocks walking");
            Vector2 at = d.Shell.Centre + (Vector2)(sign.position - prefab.transform.position);
            Rect walls = NmcBuildingShells.WorldRect(d.Shell);
            Assert.That(at.y, Is.LessThan(walls.yMin), "the sign stands in front of the house, where the view reads it");
            Assert.That(walls.Contains(at), Is.False);
            var net = NineMileCreekRoadNetwork.Load();
            Rect post = new Rect(at - Vector2.one * NmcBuildingArt.ForSalePostMetres * 0.5f, Vector2.one * NmcBuildingArt.ForSalePostMetres);
            foreach (var r in net.Routes.Concat(net.Flares))
                Assert.That(r.EdgeDistanceTo(post), Is.GreaterThanOrEqualTo(0f), $"{r} runs over {d.Shell.Name}'s sign");
        }

        [Test]
        public void TheHousesAreVacant_NoLitWindowsAndNoSale()
        {
            foreach (var d in NmcBuildingArt.All.Where(x => !x.IsShop))
            {
                GameObject prefab = Prefab(d);
                Assert.That(prefab.GetComponentInChildren<StoreFront>(true), Is.Null, d.Shell.Name);
                Assert.That(Resources.LoadAll<StoreFrontDef>(StoreFrontDef.ResourcesFolder).Any(f => f.BuildingName == d.Shell.Name),
                            Is.False, d.Shell.Name + " has no front: nobody lives there yet");
                Assert.That(string.IsNullOrEmpty(d.Shell.SellerId), Is.True);
            }
        }
    }
}
