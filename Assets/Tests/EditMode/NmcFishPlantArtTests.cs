using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The Nine Mile Creek fish plant in its own art (<see cref="NmcFishPlantArt"/>): the kit's pieces are the
    /// today file's and each has its Def; the shell and the room draw the baked pictures; every piece stands on its
    /// Def at its place, inside the room, sorted at its foot or with the floor, solid where its Def is and clear of
    /// the walls, the fixtures and each other; every working lamp is on its wall at the kit's anchor and casts
    /// shadows; the front carries the night picture and the gooseneck lamps; and the door has not moved.
    /// </summary>
    public class NmcFishPlantArtTests
    {
        static NmcBuildingShells.Shell Plant => NmcBuildingShells.FishPlant;
        static GameObject Prefab => AssetDatabase.LoadAssetAtPath<GameObject>(Plant.PrefabPath);
        static InteriorFootprint Fp => NmcBuildingShells.FootprintAt(Plant, Vector2.zero);
        static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

        const float Tolerance = 1e-3f;

        /// <summary>How far two pieces in one run (tables end to end) may share an edge, metres.</summary>
        const float RunContactMetres = 0.05f;

        /// <summary>How far proud of its wall's line a lamp's foot may stand, metres on the ground.</summary>
        const float LampProudMetres = 0.2f;

        static Vector2 Local(Transform t) => (Vector2)(t.position - Prefab.transform.position);

        static Vector2 ToModel(Vector2 world) => new Vector2(world.x, world.y / IsoGround.GroundDepthScale);

        static string KitId(string key) => NmcFishPlantKit.Pieces.Single(p => p.Key == key).Value;

        [Test]
        public void TheKitsPiecesAreTheTodayFiles_AndEachHasItsDef()
        {
            object today = DeckSidecarJson.Parse(File.ReadAllText(Path.Combine(ProjectRoot, NmcFishPlantKit.TodayPath)));
            var pieces = DeckSidecarJson.AsArray(DeckSidecarJson.Member(today, "pieces"));
            var fromFile = pieces.Select(p => (DeckSidecarJson.String(DeckSidecarJson.Member(p, "key")), DeckSidecarJson.String(DeckSidecarJson.Member(p, "id")))).ToList();
            Assert.That(fromFile, Is.EqualTo(NmcFishPlantKit.Pieces.Select(p => (p.Key, p.Value)).ToList()));
            foreach (var p in NmcFishPlantKit.Pieces)
            {
                SetPieceDef def = NmcFishPlantArt.LoadDef(p.Key);
                Assert.That(def.Id, Is.EqualTo(p.Value), p.Key);
                Assert.That(def.RigKey, Is.EqualTo(p.Key));
                Assert.That(def.SpriteFor(SetPieceDef.FrameForRigDir(NmcFishPlantArt.FrontDir)), Is.Not.Null, $"{p.Key} has no dir-4 sprite");
            }

        }

        [Test]
        public void TheShellAndTheRoomDrawTheBakedPictures_AndNoGreyboxTheyReplacedIsLeft()
        {
            NmcFishPlantArt.Sidecar side = NmcFishPlantArt.ReadSidecar();
            Transform shell = Prefab.transform.Find("Shell");
            var sr = shell.GetComponent<SpriteRenderer>();
            Assert.That(sr.sprite.name, Is.EqualTo(side.ExteriorSprite));
            Assert.That(sr.color, Is.EqualTo(Color.white));
            Assert.That(shell.localScale, Is.EqualTo(Vector3.one));
            Assert.That(shell.GetComponent<YSortSprite>().SortPivotYOffset, Is.EqualTo(side.SortPivotYOffset).Within(Tolerance));
            // the south wall's foot: the sort line is the footprint's front edge
            Assert.That(side.SortPivotYOffset, Is.EqualTo(-Plant.LengthMetres * 0.5f * IsoGround.GroundDepthScale).Within(0.01f));

            Transform room = Prefab.transform.Find(BuildingInteriorStander.RoomChildName);
            var rr = room.GetComponent<SpriteRenderer>();
            Assert.That(rr.sprite.name, Is.EqualTo(side.CutawaySprite));
            Assert.That(rr.sortingOrder, Is.EqualTo(InteriorCatalog.RoomSortingOrder));
            Assert.That(room.localScale, Is.EqualTo(Vector3.one));

            var interior = Prefab.GetComponent<BuildingInterior>();
            Assert.That(interior, Is.Not.Null);
            Transform props = Prefab.transform.Find(BuildingInteriorStander.PropsChildName);
            Assert.That(Prefab.GetComponentsInChildren<SpriteRenderer>(true)
                .Any(r => r.sprite && r.sprite.name == "Square"), Is.False);
            Assert.That(NmcBuildingShells.InnerWallPaths(Plant, Fp).Count,
                Is.EqualTo(Prefab.transform.Find("InnerWalls").GetComponents<PolygonCollider2D>().Length));
        }

        [Test]
        public void TheDoorHasNotMoved_AndLandsWhereTheArtDrawsIt()
        {
            InteriorFootprint fp = Prefab.GetComponent<BuildingInterior>().Footprint;
            Assert.That(fp.DoorSign, Is.EqualTo(-1f));
            Assert.That(fp.DoorAcrossMetres, Is.EqualTo(20f));
            object sidecar = DeckSidecarJson.Parse(File.ReadAllText(Path.Combine(ProjectRoot, NmcFishPlantArt.SidecarPath)));
            var world = DeckSidecarJson.AsArray(DeckSidecarJson.Member(DeckSidecarJson.Member(sidecar, "door"), "world"));
            Vector2 artDoor = new Vector2(DeckSidecarJson.Float(world[0]), DeckSidecarJson.Float(world[1]));
            Vector2 shellDoor = NmcBuildingShells.DoorWorld(Plant);
            Assert.That(Vector2.Distance(shellDoor, artDoor), Is.LessThan(0.01f),
                $"the shell's doorway {shellDoor} is not where the art draws its door {artDoor}");
        }

        [Test]
        public void EveryPieceInsideStandsOnItsDefAtItsPlace_SortedAtItsFootOrWithTheFloor()
        {
            Transform props = Prefab.transform.Find(BuildingInteriorStander.PropsChildName);
            Vector2[] corners = Fp.Corners();
            Rect floor = Rect.MinMaxRect(corners.Min(c => c.x), corners.Min(c => c.y), corners.Max(c => c.x), corners.Max(c => c.y));
            foreach (NmcFishPlantArt.Piece p in NmcFishPlantArt.Inside)
            {
                Transform t = props.Find(p.Name);
                Assert.That(t, Is.Not.Null, $"no {p.Name}");
                var placement = t.GetComponent<SetPiecePlacement>();
                Assert.That(placement != null && placement.MatchesDefinition, Is.True, $"{p.Name} carries no matching placement");
                Assert.That(placement.DefinitionId, Is.EqualTo(KitId(p.Key)), p.Name);
                Assert.That(placement.RigDir, Is.EqualTo(p.Dir), p.Name);
                Assert.That(placement.PlacementId, Is.EqualTo(NmcFishPlantArt.PlacementPrefix + p.Name));
                Vector2 at = Local(t);
                Assert.That(Vector2.Distance(at, Fp.ModelToWorld(p.At)), Is.LessThan(Tolerance), $"{p.Name} stands off {p.At}");
                Assert.That(floor.Contains(at), Is.True, $"{p.Name}'s foot {at} is outside the room");
                var sr = t.GetComponent<SpriteRenderer>();
                Assert.That(sr.sprite, Is.EqualTo(placement.Def.SpriteFor(SetPieceDef.FrameForRigDir(p.Dir))), $"{p.Name} draws the wrong frame");
                if (NmcFishPlantArt.LiesFlat(placement.Def))
                {
                    Assert.That(t.GetComponent<YSortSprite>(), Is.Null, $"{p.Name} lies flat but Y-sorts");
                    Assert.That(sr.sortingOrder, Is.EqualTo(InteriorCatalog.RoomSortingOrder + 1), $"{p.Name} does not sort with the floor");
                }
                else
                {
                    var sort = t.GetComponent<YSortSprite>();
                    Assert.That(sort, Is.Not.Null, $"{p.Name} stands but does not Y-sort");
                    Assert.That(sort.SortPivotYOffset, Is.EqualTo(0f), $"{p.Name} sorts off its foot");
                }
            }
        }

        [Test]
        public void EverySolidPieceIsSolid_InsideTheWalls_AndClearOfTheBlocksTheFixturesAndEachOther()
        {
            Transform props = Prefab.transform.Find(BuildingInteriorStander.PropsChildName);
            float hw = Plant.WidthMetres * 0.5f - BuildingInteriorStander.WallThicknessMetres;
            float hl = Plant.LengthMetres * 0.5f - BuildingInteriorStander.WallThicknessMetres;
            var solids = NmcBuildingShells.Layout(Plant).Where(b => b.Solid).Select(b => (b.Name, b.Model)).ToList();
            solids.AddRange(Plant.Fixtures.Select(f => (f.Name, NmcBuildingShells.FixtureFootprint(Plant, f))));
            var pieces = new List<(string name, Rect model)>();
            foreach (NmcFishPlantArt.Piece p in NmcFishPlantArt.Inside)
            {
                Transform t = props.Find(p.Name);
                SetPieceDef def = t.GetComponent<SetPiecePlacement>().Def;
                var poly = t.GetComponent<PolygonCollider2D>();
                if (p.ShellWall) { Assert.That(poly, Is.Null, p.Name + " duplicates the shell wall"); continue; }
                if (def.Colliders.Length == 0) { Assert.That(poly, Is.Null, $"{p.Name}'s Def lets you walk over it"); continue; }
                Assert.That(poly, Is.Not.Null, $"{p.Name} has no collider");
                Assert.That(poly.pathCount, Is.EqualTo(def.Colliders.Length), p.Name);
                var pts = Enumerable.Range(0, poly.pathCount).SelectMany(i => poly.GetPath(i)).Select(v => ToModel(v + Local(t))).ToList();
                var r = Rect.MinMaxRect(pts.Min(v => v.x), pts.Min(v => v.y), pts.Max(v => v.x), pts.Max(v => v.y));
                Assert.That(r.xMin >= -hw && r.xMax <= hw && r.yMin >= -hl && r.yMax <= hl, Is.True, $"{p.Name}'s footprint {r} runs into the outer wall");
                foreach (var (name, model) in solids)
                    Assert.That(model.Overlaps(r), Is.False, $"{p.Name}'s footprint {r} runs into {name} {model}");
                Rect inner = Rect.MinMaxRect(r.xMin + RunContactMetres, r.yMin + RunContactMetres, r.xMax - RunContactMetres, r.yMax - RunContactMetres);
                foreach (var (name, model) in pieces)
                    Assert.That(model.Overlaps(inner), Is.False, $"{p.Name}'s footprint {r} runs into {name} {model}");
                pieces.Add((p.Name, r));
            }
            Assert.That(pieces.Count, Is.GreaterThanOrEqualTo(25), "the working floor stands its machines");
        }

        [Test]
        public void TheOutsidePiecesStandOutsideTheWalls_TheDockOnTheIntakeFace()
        {
            Transform outside = Prefab.transform.Find("Outside");
            Rect walls = NmcBuildingShells.WorldRect(Plant);
            walls.position -= Plant.Centre;
            foreach (NmcFishPlantArt.Piece p in NmcFishPlantArt.Outside)
            {
                Transform t = outside.Find(p.Name);
                Assert.That(t, Is.Not.Null, $"no {p.Name}");
                var placement = t.GetComponent<SetPiecePlacement>();
                Assert.That(placement.DefinitionId, Is.EqualTo(KitId(p.Key)), p.Name);
                Vector2 at = Local(t);
                Assert.That(Vector2.Distance(at, p.At), Is.LessThan(Tolerance), p.Name);
                bool onTheEastWall = Mathf.Abs(at.x - walls.xMax) < Tolerance;
                Assert.That(!walls.Contains(at) || onTheEastWall, Is.True, $"{p.Name} at {at} stands inside the plant");
                if (NmcFishPlantArt.LiesFlat(placement.Def))
                    Assert.That(t.GetComponent<SpriteRenderer>().sortingOrder, Is.EqualTo(SortingBands.DecorFloor), $"{p.Name} lies flat but is not on the floor band");
            }
            Transform dock = outside.Find("PlantDock");
            Assert.That(Local(dock).x, Is.EqualTo(Plant.WidthMetres * 0.5f).Within(Tolerance), "the dock's threshold is not the east wall");
            Assert.That(placementDef(dock).GameplayJson, Does.Contain("\"levellers\":true"), "the dock has no levellers");
        }

        static SetPieceDef placementDef(Transform t) => t.GetComponent<SetPiecePlacement>().Def;

        [Test]
        public void EveryWorkingLampIsOnItsWallAtTheKitsAnchor_AndCastsShadows()
        {
            Transform lamps = Prefab.transform.Find(NmcFishPlantArt.LampsChildName);
            Assert.That(lamps, Is.Not.Null);
            var kit = NmcFishPlantArt.ReadKitLamps().Where(l => l.Role != NmcFishPlantArt.LampRole.Sign).ToList();
            Assert.That(kit.Count, Is.EqualTo(7), "three door lamps, three dock lamps and the gable flood");
            Assert.That(lamps.childCount, Is.EqualTo(kit.Count));
            float southWall = -Plant.LengthMetres * 0.5f, eastWall = Plant.WidthMetres * 0.5f;
            foreach (NmcFishPlantArt.KitLamp l in kit)
            {
                string name = NmcFishPlantArt.LampName(l.Role, l.Id);
                Transform t = lamps.Find(name);
                Assert.That(t, Is.Not.Null, $"no {name}");
                Assert.That(Vector2.Distance(Local(t), l.Ground), Is.LessThan(Tolerance), $"{name} is off its anchor");
                Vector2 ground = ToModel(Local(t));
                if (l.Role == NmcFishPlantArt.LampRole.Door)
                    Assert.That(southWall - ground.y, Is.InRange(0f, LampProudMetres), $"{name} is not on the south wall");
                else
                    Assert.That(ground.x - eastWall, Is.InRange(0f, LampProudMetres), $"{name} is not on the east wall");
                var light = t.GetComponent<SceneLight>();
                Assert.That(light, Is.Not.Null, name);
                Assert.That(light.CastsShadows, Is.True, $"{name} casts no shadows");
                Assert.That(light.LampHeightMeters, Is.EqualTo(l.At.z).Within(Tolerance), $"{name}'s head is not at the anchor's height");
                var carried = t.GetComponent<PreconfiguredLight>();
                Assert.That(carried.Preset, Is.EqualTo(NmcFishPlantArt.PresetOf(l.Role)), name);
                LampMounts.Mount mount = LampMounts.Current.For(name, carried.Preset);
                Assert.That(mount.HasWall, Is.True, $"{name} is free-standing in the lamp mounts");
                Assert.That(mount.Facing.normalized, Is.EqualTo(NmcFishPlantArt.WallFacingOf(l.Role)), $"{name}'s wall faces the wrong way");
            }
        }

        [Test]
        public void EachYardLightCarriesAShadowCastingFloodOnItsHead()
        {
            Transform outside = Prefab.transform.Find("Outside");
            foreach (NmcFishPlantArt.Piece p in NmcFishPlantArt.Outside.Where(p => p.Key == "yardLight"))
            {
                Transform pole = outside.Find(p.Name);
                SetPieceDef def = placementDef(pole);
                Assert.That(def.TryGetAnchor("light", out Vector3 head), Is.True);
                var light = pole.GetComponentsInChildren<SceneLight>().SingleOrDefault();
                Assert.That(light, Is.Not.Null, $"{p.Name} has no lamp");
                Assert.That(light.CastsShadows, Is.True);
                Assert.That(light.LampHeightMeters, Is.EqualTo(head.z).Within(Tolerance));
                Vector2 want = SetPieceDef.ToWorld(new Vector2(head.x, head.y), p.Dir);
                Assert.That(Vector2.Distance((Vector2)(light.transform.position - pole.position), want), Is.LessThan(Tolerance), $"{p.Name}'s lamp is off its head");
            }
        }

        [Test]
        public void TheFrontCarriesTheNightPictureAndTheGooseneckLamps_OnTheWall()
        {
            NmcFishPlantArt.Sidecar side = NmcFishPlantArt.ReadSidecar();
            var fronts = Resources.LoadAll<StoreFrontDef>(StoreFrontDef.ResourcesFolder).Where(d => d.Id == NmcFishPlantArt.FrontId).ToList();
            Assert.That(fronts.Count, Is.EqualTo(1), "one front for the plant");
            StoreFrontDef front = fronts[0];
            Assert.That(front.BuildingName, Is.EqualTo(Plant.Name));
            Assert.That(front.Pieces.All(p => p.HideWhileInside), Is.True, "a wall piece shows while the player is inside");

            Sprite exterior = Prefab.transform.Find("Shell").GetComponent<SpriteRenderer>().sprite;
            StoreFrontPiece glass = front.Pieces.Single(p => p.OnlyWhileOpen);
            Assert.That(glass.SortingOrder, Is.EqualTo(front.NightSortingOrder));
            Assert.That(front.IsOpenAt(5.5f), Is.True);
            Assert.That(front.IsOpenAt(18f), Is.False);
            Assert.That(glass.Opacity, Is.EqualTo(100f / 255f).Within(Tolerance));
            var porch = front.Pieces.Single(p => p.Id == "front.porch");
            Assert.That(porch.NightSprite.name, Is.EqualTo(side.Sign));
            Assert.That(porch.NightOnlyWhileOpen, Is.False);
            Assert.That(porch.GlowOffset, Is.EqualTo(side.Drawn("sign")));
            Assert.That(porch.NightSprite.pivot, Is.EqualTo(exterior.pivot));
            Assert.That(glass.Offset, Is.EqualTo(Vector2.zero));
            Assert.That(glass.Sprite.name, Is.EqualTo(side.NightSprite));
            Assert.That(glass.Sprite.rect.size, Is.EqualTo(exterior.rect.size), "the night picture is not the exterior's rect");
            Assert.That(glass.Sprite.pivot, Is.EqualTo(exterior.pivot), "the night picture is not on the exterior's pivot");

            var signs = NmcFishPlantArt.ReadKitLamps().Where(l => l.Role == NmcFishPlantArt.LampRole.Sign).ToList();
            Assert.That(signs.Count, Is.EqualTo(5), "three over the south board, two over the gable board");
            Bounds drawn = exterior.bounds;
            foreach (NmcFishPlantArt.KitLamp l in signs)
            {
                StoreFrontPiece glow = front.Pieces.SingleOrDefault(p => p.Id == "front." + l.Id.Substring("light.".Length));
                Assert.That(glow, Is.Not.Null, $"no glow for {l.Id}");
                Assert.That(glow.Glows, Is.True);
                Assert.That(Vector2.Distance(glow.Offset, side.Drawn(l.Id)), Is.LessThan(Tolerance), $"{l.Id} is off its drawn head");
                Assert.That(drawn.Contains(new Vector3(glow.Offset.x, glow.Offset.y, drawn.center.z)), Is.True, $"{l.Id} glows off the building");
                Assert.That(glow.GlowColor, Is.EqualTo(side.LampLook[l.Id].colour), l.Id);
            }
        }
    }
}
