#if UNITY_EDITOR
using System.Collections;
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
    /// The chandlery and the post office on Nine Mile Creek's main street, as the region loads them. <b>State, never
    /// pixels</b> for the walk-in: the region's own player stood past each sill opens the room (roof off, the room
    /// picture shown), and stood outside the door it stays shut. The plates (each street front at noon and at night,
    /// each room with the player in it) are an explicitly requested GPU evidence run: <c>-nmcMainStreetShopsPlates</c>.
    /// </summary>
    public class NmcMainStreetShopsPlayTests
    {
        const string PlateDir = "NmcMainStreetShops";
        const string PlateArg = "-nmcMainStreetShopsPlates";
        /// <summary>How far past the sill the player is stood, metres: well onto the floor, clear of the doorway.</summary>
        const float PastTheSillMetres = 1.5f;
        const float FacingTheCamera = 180f;

        WharfNightStage _stage;
        PlayerWalkController _walker;
        IsoCharacterSprite _walkerIso;
        Rigidbody2D _walkerBody;
        bool _walkerBodyTaken, _walkerBodyWasSimulated;
        BuildingInterior _occupied;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_walkerIso != null) _walkerIso.ReleaseHeading();
            if (_walkerBody != null && _walkerBodyTaken) _walkerBody.simulated = _walkerBodyWasSimulated;
            if (_occupied != null) _occupied.SetOccupant(null);
            _walker = null; _walkerIso = null; _walkerBody = null; _walkerBodyTaken = false; _occupied = null;
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
        }

        static BuildingInterior Find(string name) =>
            Object.FindObjectsByType<BuildingInterior>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .SingleOrDefault(b => b.gameObject.name == name);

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
            if (_occupied != null && _occupied != building) _occupied.SetOccupant(null);
            building.SetOccupant(_walker.transform);
            _occupied = building;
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

        static Vector2 Door(NmcMainStreetShops.Dressing d) => NmcBuildingShells.DoorWorld(d.Shell);
        static Vector2 Outward(NmcMainStreetShops.Dressing d) => (Door(d) - d.Shell.Centre).normalized;
        static Vector2 PastTheSill(NmcMainStreetShops.Dressing d) => Door(d) - Outward(d) * PastTheSillMetres;
        static Vector2 OutsideTheDoor(NmcMainStreetShops.Dressing d) => Door(d) + Outward(d) * PastTheSillMetres;

        [UnityTest, Timeout(300000)]
        public IEnumerator TheRegionsPlayer_OpensEachRoomFromItsFloor_AndNotFromTheStreet()
        {
            _stage = new WharfNightStage("NineMileCreek", PlateDir);
            yield return _stage.Load();
            yield return FindTheWalker();
            foreach (NmcMainStreetShops.Dressing d in NmcMainStreetShops.All)
            {
                BuildingInterior building = Find(d.Shell.Name);
                Assert.That(building, Is.Not.Null, d.Shell.Name + " is not in the region");
                Assert.That(((Vector2)building.transform.position - d.Shell.Centre).magnitude, Is.LessThan(0.01f));
                SpriteRenderer shell = building.transform.Find("Shell").GetComponent<SpriteRenderer>();
                string id = d.RecordId + ".midwinter";
                var trim = shell.transform.Find(id);
                Assert.NotNull(trim, id);
                Assert.AreEqual(Vector3.zero, trim.localPosition, id);
                Assert.NotNull(trim.Find(id + ".lit"), id);
                Occupy(building);
                PutTheWalkerAt(OutsideTheDoor(d));
                for (int i = 0; i < 3; i++) yield return null;
                Assert.That(building.IsInside, Is.False, d.Shell.Name + ": the player outside the door reads inside");
                Assert.That(shell.enabled, Is.True, d.Shell.Name + ": the outside is not drawn");
                PutTheWalkerAt(PastTheSill(d));
                for (int i = 0; i < 30 && !building.IsInside; i++) yield return null;
                Assert.That(building.IsInside, Is.True, $"{d.Shell.Name}: the player stands at {PastTheSill(d)}, on the floor, and the room did not open");
                Assert.That(shell.enabled, Is.False, d.Shell.Name + ": the roof stays on with the player inside");
                yield return null; // allow the seasonal observer to see the hidden shell
                Assert.False(trim.gameObject.activeInHierarchy, id + " floats over the open room");
                Assert.That(building.RoomRenderer.enabled, Is.True, d.Shell.Name + ": the room is not shown");
                Assert.That(building.RoomRenderer.sprite.name, Is.EqualTo(System.IO.Path.GetFileNameWithoutExtension(d.Room)), d.Shell.Name);
                PutTheWalkerAt(OutsideTheDoor(d));
                for (int i = 0; i < 30 && building.IsInside; i++) yield return null;
                Assert.That(building.IsInside, Is.False, d.Shell.Name + ": walking out leaves the roof off");
            }
        }

        /// <summary>A front's plate is framed on the middle of its exterior picture, so the whole roof and the walk under
        /// the front both show (the post office's block stands tall over its front wall).</summary>
        static Vector2 FrameOf(NmcMainStreetShops.Dressing d)
        {
            (Vector2 at, _) = NmcMainStreetShops.ExteriorPlacement(d);
            Sprite s = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(d.Exterior).OfType<Sprite>().First();
            return d.Shell.Centre + at + new Vector2(0f, (s.rect.height * 0.5f - s.pivot.y) / s.pixelsPerUnit);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator PlatesOfTheFronts_NoonAndNight_AndEachRoomWithThePlayerInIt()
        {
            WharfNightStage.RequireAGraphicsDevice();
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), PlateArg) < 0)
                Assert.Ignore("The main street shops' plates are an explicitly requested GPU evidence run (" + PlateArg + ").");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "HH_TEST_RUN_SAVE must point the run's save away from the owner's");

            _stage = new WharfNightStage("NineMileCreek", PlateDir);
            yield return _stage.Load();
            yield return FindTheWalker();
            NmcMainStreetShops.Dressing first = NmcMainStreetShops.All[0];
            // The post office's block stands against the region's north edge (its parapet is past the authored extent),
            // so the game's camera, held inside that extent, cannot show its whole roof. For the front plates only the
            // camera is let past the edge; the extent is put back before the rooms.
            Rect bounds = GameServices.CurrentRegionBounds;
            GameServices.CurrentRegionBounds = default;
            foreach (float hour in new[] { 12f, 22f })
            {
                yield return _stage.SetNight(hour);
                yield return _stage.FrameOn(FrameOf(first));
                foreach (NmcMainStreetShops.Dressing d in NmcMainStreetShops.All)
                {
                    BuildingInterior building = Find(d.Shell.Name);
                    Occupy(building);
                    PutTheWalkerAt(OutsideTheDoor(d));
                    yield return _stage.ReFrameOn(FrameOf(d));
                    for (int i = 0; i < 30 && building.IsInside; i++) yield return null;
                    Assert.That(building.IsInside, Is.False, d.Shell.Name);
                    _stage.SavePlate($"front-{(hour < 18f ? "noon" : "night")}-{d.Shell.Name}.png", _stage.Capture());
                }
            }
            GameServices.CurrentRegionBounds = bounds;

            yield return _stage.SetNight(12f);
            foreach (NmcMainStreetShops.Dressing d in NmcMainStreetShops.All)
            {
                BuildingInterior building = Find(d.Shell.Name);
                Occupy(building);
                PutTheWalkerAt(PastTheSill(d));
                yield return _stage.ReFrameOn(d.Shell.Centre);
                for (int i = 0; i < 30 && !building.IsInside; i++) yield return null;
                Assert.That(building.IsInside, Is.True, d.Shell.Name);
                _stage.SavePlate($"room-noon-{d.Shell.Name}.png", _stage.Capture());
            }
        }
    }
}
#endif
