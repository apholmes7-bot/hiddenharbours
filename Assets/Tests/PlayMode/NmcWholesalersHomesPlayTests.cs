#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Nine Mile Creek's two wholesalers and three houses for sale, as the region loads them. <b>State, never
    /// pixels</b> for the walk-in: stepping onto each floor takes the roof off and shows the furnished room (and a
    /// shop's sign and lamps go with its wall), stepping back out puts the house back. The plates (noon and night
    /// outside, the room inside, and the sites) are an explicitly requested GPU evidence run:
    /// <c>-nmcWholesalersHomesPlates</c>.
    /// </summary>
    public class NmcWholesalersHomesPlayTests
    {
        const string PlateDir = "NmcWholesalersHomes";
        const string PlateArg = "-nmcWholesalersHomesPlates";

        WharfNightStage _stage;
        GameObject _standIn;
        readonly List<BuildingInterior> _occupied = new List<BuildingInterior>();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (BuildingInterior b in _occupied) if (b != null) b.SetOccupant(null);
            _occupied.Clear();
            if (_standIn != null) Object.Destroy(_standIn);
            _standIn = null;
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
        }

        static BuildingInterior Find(string name) =>
            Object.FindObjectsByType<BuildingInterior>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .SingleOrDefault(b => b.gameObject.name == name);

        [UnityTest, Timeout(300000)]
        public IEnumerator EachOfTheFive_OpensWhenSteppedInto_AndClosesWhenLeft()
        {
            _stage = new WharfNightStage("NineMileCreek", PlateDir);
            yield return _stage.Load();
            _standIn = new GameObject("WalkInStandIn");
            foreach (NmcBuildingArt.ArtDressing d in NmcBuildingArt.All)
            {
                BuildingInterior building = Find(d.Shell.Name);
                Assert.That(building, Is.Not.Null, d.Shell.Name + " is not in the region");
                Assert.That(((Vector2)building.transform.position - d.Shell.Centre).magnitude, Is.LessThan(0.01f));
                building.SetOccupant(_standIn.transform);
                _occupied.Add(building);
                var shell = building.transform.Find("Shell").GetComponent<SpriteRenderer>();
                StoreFront front = building.GetComponentInChildren<StoreFront>(true);
                Assert.That(front != null, Is.EqualTo(d.IsShop), d.Shell.Name + (d.IsShop ? " has no front" : " has a front"));

                Vector2 door = NmcBuildingShells.DoorWorld(d.Shell);
                Vector2 outward = (door - d.Shell.Centre).normalized;
                _standIn.transform.position = door + outward * 1.5f;
                for (int i = 0; i < 3; i++) yield return null;
                Assert.That(building.IsInside, Is.False, d.Shell.Name + ": outside the door reads inside");
                Assert.That(shell.enabled, Is.True, d.Shell.Name + ": the outside is not drawn");

                _standIn.transform.position = door - outward * 1.5f;
                for (int i = 0; i < 3; i++) yield return null;
                Assert.That(building.IsInside, Is.True, d.Shell.Name + ": a step through the door reads outside");
                Assert.That(shell.enabled, Is.False, d.Shell.Name + ": the roof stays on inside");
                Assert.That(building.RoomRenderer.enabled, Is.True, d.Shell.Name + ": the room is not shown");
                Assert.That(building.RoomRenderer.sprite.name, Does.EndWith("_cutaway"), d.Shell.Name);
                if (front != null)
                {
                    for (int i = 0; i < 2; i++) yield return null;
                    Assert.That(front.WallPiecesShown, Is.False, d.Shell.Name + ": the sign stays up with the wall away");
                }

                _standIn.transform.position = door + outward * 1.5f;
                for (int i = 0; i < 3; i++) yield return null;
                Assert.That(building.IsInside, Is.False, d.Shell.Name + ": walking out leaves the roof off");
                Assert.That(shell.enabled, Is.True);
                building.SetOccupant(null);
            }
        }

        /// <summary>Where a building's plate is framed: a little up the screen from its ground centre, so its roof
        /// and the ground in front of it both show.</summary>
        static Vector2 FrameOf(NmcBuildingArt.ArtDressing d) => d.Shell.Centre + new Vector2(0f, d.Shell.LengthMetres * 0.25f);

        [UnityTest, Timeout(600000)]
        public IEnumerator PlatesOfTheFive_NoonNightAndInside_AndTheirSites()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string[] args = System.Environment.GetCommandLineArgs();
            if (System.Array.IndexOf(args, PlateArg) < 0)
                Assert.Ignore("The wholesalers' and houses' plates are an explicitly requested GPU evidence run (" + PlateArg + ").");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "HH_TEST_RUN_SAVE must point the run's save away from the owner's");

            _stage = new WharfNightStage("NineMileCreek", PlateDir);
            yield return _stage.Load();
            bool placed = NmcBuildingArt.All.All(d => Find(d.Shell.Name) != null);
            string phase = placed ? "after" : "before";

            yield return _stage.SetNight(12f);
            yield return _stage.FrameOn(FrameOf(NmcBuildingArt.All[0]));
            foreach (NmcBuildingArt.ArtDressing d in NmcBuildingArt.All)
            {
                yield return _stage.ReFrameOn(FrameOf(d));
                _stage.SavePlate($"site-{phase}-{d.Shell.Name}.png", _stage.Capture());
            }
            if (!placed) yield break;   // the sites before the buildings stood: nothing more to photograph

            yield return _stage.SetNight(22f);
            foreach (NmcBuildingArt.ArtDressing d in NmcBuildingArt.All)
            {
                yield return _stage.ReFrameOn(FrameOf(d));
                _stage.SavePlate($"night-{d.Shell.Name}.png", _stage.Capture());
            }

            yield return _stage.SetNight(12f);
            _standIn = new GameObject("PlateStandIn");
            foreach (NmcBuildingArt.ArtDressing d in NmcBuildingArt.All)
            {
                BuildingInterior building = Find(d.Shell.Name);
                building.SetOccupant(_standIn.transform);
                _occupied.Add(building);
                _standIn.transform.position = d.Shell.Centre;
                yield return _stage.ReFrameOn(d.Shell.Centre);
                Assert.That(building.IsInside, Is.True, d.Shell.Name);
                _stage.SavePlate($"inside-{d.Shell.Name}.png", _stage.Capture());
                building.SetOccupant(null);
                for (int i = 0; i < 3; i++) yield return null;
            }
        }
    }
}
#endif
