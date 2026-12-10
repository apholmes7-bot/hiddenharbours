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
    /// The chandlery and the post office on Nine Mile Creek's main street (<see cref="NmcMainStreetShops"/>): each shell
    /// stands on its record lot with the record's front wall line, is the size of its room picture, keeps its door and
    /// every place someone stands clear of its solid layout, and its prefab wears its pictures with the greybox off; a
    /// second dressing run changes nothing. The scene side (the patch is what the scene carries, no road or placed thing
    /// inside a footprint, a working seamless room) is <see cref="NmcBuildingShellsTests"/>', which covers both shells.
    /// </summary>
    public class NmcMainStreetShopsPlacementTests
    {
        const float Tolerance = 1e-3f;

        static IEnumerable<NmcMainStreetShops.Dressing> All() => NmcMainStreetShops.All;
        static IEnumerable<string> Names() => NmcMainStreetShops.All.Select(d => d.Shell.Name);
        static NmcMainStreetShops.Dressing Of(string name) => NmcMainStreetShops.All.Single(d => d.Shell.Name == name);

        static Vector2 RecordAt(string id)
        {
            var record = AssetDatabase.LoadAssetAtPath<KeySceneDef>(NmcMainStreetShops.RecordPath);
            Assert.That(record, Is.Not.Null, NmcMainStreetShops.RecordPath);
            return record.Pieces.First(p => p.Id == id).At;
        }

        [Test]
        public void BothShellsArePlacedByTheBuildingsPatch()
        {
            foreach (NmcMainStreetShops.Dressing d in All())
                Assert.That(NmcBuildingShells.All, Does.Contain(d.Shell), d.Shell.Name);
            Assert.That(NmcBuildingShells.All.Select(s => s.Name).Distinct().Count(), Is.EqualTo(NmcBuildingShells.All.Length));
            Assert.That(NmcBuildingShells.All.Select(s => s.Step).Distinct().Count(), Is.EqualTo(NmcBuildingShells.All.Length));
        }

        [Test]
        public void TheChandleryStandsOnItsLot_WithTheRecordsFrontWallLine()
        {
            Vector2 at = RecordAt(NmcMainStreetShops.ChandleryId);
            Rect lot = NmcMainStreetShops.SidecarFootprint(NmcMainStreetShops.ArtFolder + "/NmcMainStreet_chandlery.json");
            Rect r = NmcBuildingShells.WorldRect(NmcMainStreetShops.Chandlery);
            Assert.That(r.center.x, Is.EqualTo(at.x).Within(Tolerance));
            // the record's footprint is the set piece's: +y the street side, so its street face is lot.yMax south of the point
            Assert.That(r.yMin, Is.EqualTo(at.y - lot.yMax).Within(Tolerance), "the front wall leaves the record's line");
            Assert.That(r.height, Is.EqualTo(lot.height * IsoGround.GroundDepthScale).Within(Tolerance));
        }

        [Test]
        public void ThePostOfficeStandsOnItsLot_ItsFrontWallOnTheRecordsPoint()
        {
            Vector2 at = RecordAt(NmcMainStreetShops.PostOfficeId);
            Rect wall = NmcMainStreetShops.TownRowWall(NmcMainStreetShops.PostOfficeId);
            Rect r = NmcBuildingShells.WorldRect(NmcMainStreetShops.PostOffice);
            Assert.That(r.center.x, Is.EqualTo(at.x + wall.center.x).Within(Tolerance));
            Assert.That(r.yMin, Is.EqualTo(at.y + wall.yMin).Within(Tolerance), "the front wall leaves the record's point");
            Assert.That(r.width, Is.EqualTo(wall.width).Within(Tolerance), "the shell is not the block's width");
            Assert.That(r.height, Is.EqualTo(wall.height * IsoGround.GroundDepthScale).Within(Tolerance));
        }

        [Test]
        public void EachShellIsTheSizeOfItsRoomPicture([ValueSource(nameof(Names))] string name)
        {
            NmcMainStreetShops.Dressing d = Of(name);
            Rect room = NmcMainStreetShops.SidecarFootprint(d.RoomSidecar);
            Assert.That(d.Shell.WidthMetres, Is.EqualTo(room.width).Within(Tolerance));
            Assert.That(d.Shell.LengthMetres, Is.EqualTo(room.height).Within(Tolerance));
            Assert.That(d.Shell.DoorOnPlusY, Is.False, "the street door is on the south wall");
            // the picture's street door is the shell's doorway (rig +y the street side is model -y)
            Vector2 door = NmcMainStreetShops.RoomAnchorModel(d, "door");
            Assert.That(door.x, Is.EqualTo(d.Shell.DoorAcrossMetres).Within(Tolerance));
            Assert.That(door.y, Is.EqualTo(-d.Shell.LengthMetres * 0.5f).Within(Tolerance));
        }

        static readonly Dictionary<string, string[]> StandingPlaces = new Dictionary<string, string[]>
        {
            ["NmcChandlery"] = new[] { "doorInside", "counter", "keeper", "rodRack" },
            ["NmcPostOffice"] = new[] { "doorInside", "wicketWest", "wicketEast", "keeper", "boxes", "writingDesk", "bench" },
        };

        [Test]
        public void EveryPlaceSomeoneStandsIsOnTheFloor_ClearOfEverySolidBlock([ValueSource(nameof(Names))] string name)
        {
            NmcMainStreetShops.Dressing d = Of(name);
            float hw = d.Shell.WidthMetres * 0.5f, hl = d.Shell.LengthMetres * 0.5f;
            var solids = NmcBuildingShells.Layout(d.Shell).Where(b => b.Solid).ToList();
            foreach (string anchor in StandingPlaces[name])
            {
                Vector2 p = NmcMainStreetShops.RoomAnchorModel(d, anchor);
                Assert.That(Mathf.Abs(p.x) < hw && Mathf.Abs(p.y) < hl, Is.True, $"{name}/{anchor} {p} is off the floor");
                foreach (NmcBuildingShells.Block b in solids)
                    Assert.That(b.Model.Contains(p), Is.False, $"{name}/{anchor} {p} stands inside {b.Name} {b.Model}");
            }
            foreach (NmcBuildingShells.Block b in solids)
                Assert.That(b.Model.xMin >= -hw - Tolerance && b.Model.xMax <= hw + Tolerance && b.Model.yMin >= -hl - Tolerance && b.Model.yMax <= hl + Tolerance,
                    Is.True, $"{name}/{b.Name} {b.Model} runs out of the room");
        }

        [Test]
        public void TheExteriorStandsOnThePlanCentre_AndSortsAtItsFrontWall()
        {
            (Vector2 at, float foot) = NmcMainStreetShops.ExteriorPlacement(NmcMainStreetShops.ChandleryArt);
            Assert.That(at, Is.EqualTo(Vector2.zero), "the chandlery's picture is pivoted at its plan centre");
            Assert.That(foot, Is.EqualTo(-3.5f * IsoGround.GroundDepthScale).Within(Tolerance));
            (at, foot) = NmcMainStreetShops.ExteriorPlacement(NmcMainStreetShops.PostOfficeArt);
            Assert.That(at.x, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(at.y, Is.EqualTo(-NmcMainStreetShops.PostOffice.LengthMetres * 0.5f * IsoGround.GroundDepthScale).Within(Tolerance),
                "the block's picture is pivoted at its front wall's foot");
            Assert.That(foot, Is.EqualTo(0f).Within(Tolerance));
        }

        [Test]
        public void ThePrefabWearsItsPictures_WithTheGreyboxOff([ValueSource(nameof(Names))] string name)
        {
            NmcMainStreetShops.Dressing d = Of(name);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(d.Shell.PrefabPath);
            Assert.That(prefab, Is.Not.Null, d.Shell.PrefabPath);
            SpriteRenderer shell = prefab.transform.Find("Shell").GetComponent<SpriteRenderer>();
            Assert.That(AssetDatabase.GetAssetPath(shell.sprite), Is.EqualTo(d.Exterior));
            Assert.That(shell.GetComponent<SpriteShadow>(), Is.Null, "a baked sprite shadow on the picture");
            SpriteRenderer room = prefab.transform.Find(BuildingInteriorStander.RoomChildName).GetComponent<SpriteRenderer>();
            Assert.That(AssetDatabase.GetAssetPath(room.sprite), Is.EqualTo(d.Room));
            Assert.That((Vector2)room.transform.localPosition, Is.EqualTo(Vector2.zero), "the room picture is pivoted at the floor's middle");
            Transform props = prefab.transform.Find(BuildingInteriorStander.PropsChildName);
            foreach (SpriteRenderer r in props.GetComponentsInChildren<SpriteRenderer>(true))
                Assert.That(r.enabled && r.sprite != null, Is.False, $"{name}/{r.name} still draws its greybox");
        }

        [Test]
        public void ASecondDressingRunChangesNothing()
        {
            List<string> lines = NmcMainStreetShops.Plan(apply: false);
            Assert.That(lines.Count, Is.EqualTo(NmcMainStreetShops.All.Length));
            foreach (string line in lines) Assert.That(line, Does.StartWith("same"), line);
        }
    }
}
