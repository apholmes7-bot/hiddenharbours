#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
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

        // the walker these cases move (the region's own player), and what was taken from him to hold him still
        PlayerWalkController _walker;
        IsoCharacterSprite _walkerIso;
        Rigidbody2D _walkerBody;
        bool _walkerBodyTaken, _walkerBodyWasSimulated;
        const float FacingTheCamera = 180f;
        /// <summary>How far past the sill the walker is stood, metres: well onto the floor, clear of the doorway.</summary>
        const float PastTheSillMetres = 1.5f;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_walkerIso != null) _walkerIso.ReleaseHeading();
            if (_walkerBody != null && _walkerBodyTaken) _walkerBody.simulated = _walkerBodyWasSimulated;
            _walker = null; _walkerIso = null; _walkerBody = null; _walkerBodyTaken = false;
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

        /// <summary>The region's own on-foot player. A region loaded on its own sits at the title, where no player is
        /// published to the rooms (<see cref="GameServices.PlayerTransform"/>), so each house is told he is its
        /// occupant, as the walk-in case does with its stand-in; the room still opens only from where he stands.</summary>
        IEnumerator FindTheWalker()
        {
            for (int f = 0; f < 240 && _walker == null; f++)
            {
                _walker = Object.FindAnyObjectByType<PlayerWalkController>();
                if (_walker == null) yield return null;
            }
            Assert.IsNotNull(_walker, "the region loaded no on-foot player");
            _walkerIso = _walker.GetComponent<IsoCharacterSprite>();
            _walkerBody = _walker.GetComponent<Rigidbody2D>();
        }

        void Occupy(BuildingInterior building)
        {
            building.SetOccupant(_walker.transform);
            if (!_occupied.Contains(building)) _occupied.Add(building);
        }

        void PutTheWalkerAt(Vector2 at)
        {
            if (_walkerBody != null)
            {
                if (!_walkerBodyTaken) { _walkerBodyWasSimulated = _walkerBody.simulated; _walkerBodyTaken = true; }
                _walkerBody.linearVelocity = Vector2.zero;
                _walkerBody.angularVelocity = 0f;
                _walkerBody.position = at;
                _walkerBody.simulated = false;
            }
            Vector3 was = _walker.transform.position;
            _walker.transform.position = new Vector3(at.x, at.y, was.z);
            if (_walkerIso != null) _walkerIso.HoldHeading(FacingTheCamera);
        }

        /// <summary>A point on a house's floor just past its sill, where the walker is stood.</summary>
        static Vector2 PastTheSill(NmcBuildingArt.ArtDressing d)
        {
            Vector2 door = NmcBuildingShells.DoorWorld(d.Shell);
            return door - (door - d.Shell.Centre).normalized * PastTheSillMetres;
        }

        static readonly NmcBuildingArt.ArtDressing[] Houses = { NmcBuildingArt.Saltbox, NmcBuildingArt.CentreGable, NmcBuildingArt.Bungalow };

        /// <summary>The region's own player, not a stand-in: stood on each house's floor past its sill, the house he
        /// is in opens (roof off, furnished room shown), and standing outside its door it stays shut.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator TheRegionsPlayer_StandsInsideEachHouseForSale_AndItsRoomOpens()
        {
            _stage = new WharfNightStage("NineMileCreek", PlateDir);
            yield return _stage.Load();
            yield return FindTheWalker();
            foreach (NmcBuildingArt.ArtDressing d in Houses)
            {
                BuildingInterior building = Find(d.Shell.Name);
                Assert.That(building, Is.Not.Null, d.Shell.Name + " is not in the region");
                Occupy(building);
                Vector2 door = NmcBuildingShells.DoorWorld(d.Shell);
                PutTheWalkerAt(door + (door - d.Shell.Centre).normalized * PastTheSillMetres);
                for (int i = 0; i < 3; i++) yield return null;
                Assert.That(building.IsInside, Is.False, d.Shell.Name + ": the player outside the door reads inside");
                PutTheWalkerAt(PastTheSill(d));
                for (int i = 0; i < 30 && !building.IsInside; i++) yield return null;
                Assert.That(building.IsInside, Is.True, $"{d.Shell.Name}: the player stands at {PastTheSill(d)}, on the floor, and the room did not open");
                Assert.That(building.RoomRenderer.enabled, Is.True, d.Shell.Name + ": the room is not shown");
                Assert.That(building.transform.Find("Shell").GetComponent<SpriteRenderer>().enabled, Is.False,
                    d.Shell.Name + ": the roof stays on with the player inside");
            }
        }

        /// <summary>The houses' plates with the region's player in each: by day on the floor past the sill, and the
        /// same at night. Part of the explicitly requested GPU evidence run.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator PlatesOfTheThreeHouses_WithThePlayerInside_DayAndNight()
        {
            WharfNightStage.RequireAGraphicsDevice();
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), PlateArg) < 0)
                Assert.Ignore("The houses' plates are an explicitly requested GPU evidence run (" + PlateArg + ").");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "HH_TEST_RUN_SAVE must point the run's save away from the owner's");

            _stage = new WharfNightStage("NineMileCreek", PlateDir);
            yield return _stage.Load();
            yield return FindTheWalker();
            foreach (float hour in new[] { 12f, 22f })
            {
                yield return _stage.SetNight(hour);
                yield return _stage.FrameOn(PastTheSill(Houses[0]));
                foreach (NmcBuildingArt.ArtDressing d in Houses)
                {
                    BuildingInterior building = Find(d.Shell.Name);
                    Occupy(building);
                    PutTheWalkerAt(PastTheSill(d));
                    yield return _stage.ReFrameOn(d.Shell.Centre);
                    for (int i = 0; i < 30 && !building.IsInside; i++) yield return null;
                    Assert.That(building.IsInside, Is.True, d.Shell.Name);
                    _stage.SavePlate($"player-inside-{(hour < 18f ? "noon" : "night")}-{d.Shell.Name}.png", _stage.Capture());
                }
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
