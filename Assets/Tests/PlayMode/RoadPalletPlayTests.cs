using System.Collections;
using System.IO;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    public sealed class RoadPalletPlayTests
    {
        WharfNightStage _stage;
        ParkedVehicle _truck, _tractor;
        RoadBed _bed;
        ForkCarrier _forks;
        Pallet _pallet;
        SaveService _save;
        string _path;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (_stage != null) yield return _stage.TearDown();
        }

        IEnumerator OpenYard(bool reload)
        {
            _stage = new WharfNightStage("NineMileCreek", "RoadPallet");
            yield return _stage.Load();
            var host = _stage.Track(new GameObject("RoadPalletSave"));
            host.SetActive(false);
            _save = host.AddComponent<SaveService>();
            _save.Open(_path);
            GameServices.Save = _save;
            Assert.AreEqual(reload, _save.LoadedExistingSave);
            ShellFlow.Reset();
            InteractionGate.Reset();
            EventBus.Publish(new GameLoaded());
            _truck = GameObject.Find("WharfLoanFlatbed").GetComponent<ParkedVehicle>();
            _tractor = GameObject.Find("WharfLoanTractor").GetComponent<ParkedVehicle>();
            _bed = _truck.GetComponent<RoadBed>();
            _forks = _tractor.GetComponent<ForkCarrier>();
            _pallet = GameObject.Find("WharfGroceryPallet").GetComponent<Pallet>();
            Assert.True(_tractor.PlayerMayDrive && _truck.PlayerMayDrive);
            yield return _stage.SetNight(10);
            yield return _stage.FrameOn(_truck.transform.position + Vector3.down * 3);
        }

        IEnumerator Settle(string name)
        {
            for (int i = 0; i < 3; i++) yield return null;
            string folder = System.Environment.GetEnvironmentVariable("HH_PALLET_PROOF");
            if (string.IsNullOrEmpty(folder)) yield break;
            Directory.CreateDirectory(folder);
            var pixels = _stage.Capture();
            int width = Mathf.Min(480, _stage.Width);
            int height = Mathf.Min(640, _stage.Height);
            int bottom = (_stage.Height - height) / 2;
            var crop = new byte[width * height * 4];
            for (int y = 0; y < height; y++)
                System.Buffer.BlockCopy(pixels, ((y + bottom) * _stage.Width + (_stage.Width - width) / 2) * 4,
                    crop, y * width * 4, width * 4);
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(crop);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        void Lift(float demand)
        {
            _forks.LiftDemand = demand;
            for (int i = 0; i < 200; i++) _forks.Step(0.02f);
            _forks.LiftDemand = 0;
        }

        void LineUp(float lateral)
        {
            Vector2 tip = _truck.Vehicle.PalletSlot.Tip;
            Vector2 local = tip - _tractor.Vehicle.ForkMountLocal - Vector2.up * _forks.Implement.ForkLengthMeters;
            Vector3 at = _truck.transform.TransformPoint(local + Vector2.right * lateral);
            var body = _tractor.GetComponent<Rigidbody2D>();
            body.position = at;
            body.rotation = _truck.transform.eulerAngles.z;
            _tractor.transform.SetPositionAndRotation(at, _truck.transform.rotation);
        }

        void AssertRiding()
        {
            Assert.AreSame(_pallet, _bed.Pallet);
            Assert.Zero(_bed.Count);
            Assert.False(_bed.IsEmpty, "A riding pallet rules out empty-bed towing, including after reload.");
            Assert.AreEqual(LoadSupportKind.VehicleBed, _pallet.Support);
            Vector2 target = _truck.transform.TransformPoint(_truck.Vehicle.PalletSlot.Anchor);
            Assert.Less(Vector2.Distance(target, _pallet.Position), 0.001f);
            Assert.AreEqual(_truck.Vehicle.PalletSlot.Anchor.z, _pallet.LiftMeters);
            var picture = _pallet.GetComponent<PalletPicture>();
            Assert.NotNull(picture.Shown);
            Assert.AreSame(_bed, picture.CarriedBy);
            Assert.Greater(picture.Renderer.sortingOrder, _truck.GetComponent<VehicleMeshDriver>().SortingOrder);
            Assert.Positive(_bed.LoadOccluderId);
            var shadow = picture.Renderer.GetComponent<SpriteShadow>();
            if (shadow != null) Assert.False(shadow.IsDrawing, "a bed load must not cast a ground sprite across the cab");
            Assert.True(picture.Renderer.transform.Find("Bed contact").GetComponent<SpriteRenderer>().enabled);
            var hull = _truck.GetComponentInChildren<IsoFacetHullRenderer>();
            var sun = hull.GetComponent<HullSunShadowCaster>();
            sun.Tick();
            Assert.True(sun.ShadowRenderer.enabled);
            Assert.NotNull(hull.GetComponent<HullLampShadowCaster>());
        }

        [UnityTest]
        public IEnumerator TractorLoadsTruckDrivesReopensAndUnloads()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string run = System.Environment.GetEnvironmentVariable(SaveStore.TestRunSaveVariable);
            Assert.That(run, Is.Not.Null.And.Not.Empty);
            string dir = Path.GetDirectoryName(Path.GetFullPath(run));
            Assert.AreEqual(TestRunSave.RunsRoot, Path.GetDirectoryName(dir));
            _path = Path.Combine(dir, "road-pallet-" + System.Guid.NewGuid().ToString("N") + ".json");
            yield return OpenYard(false);
            if (!string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("HH_PALLET_PROOF")))
            {
                _tractor.gameObject.SetActive(false);
                _pallet.gameObject.SetActive(false);
                yield return Settle("00-before");
                _tractor.gameObject.SetActive(true);
                _pallet.gameObject.SetActive(true);
                yield return null;
            }
            yield return Settle("01-yard");
            Assert.AreEqual(LoadSupportKind.Ground, _pallet.Support);
            Lift(1);
            Assert.AreSame(_pallet, _forks.Load);
            yield return Settle("02-approach");
            // Run the actual tractor controller to the measured tip handoff.
            var drive = _tractor.Controller;
            _tractor.Door.TakeControls();
            float stopY = _truck.transform.position.y + _truck.Vehicle.PalletSlot.Tip.y
                - _tractor.Vehicle.ForkMountLocal.y - _forks.Implement.ForkLengthMeters;
            drive.Throttle = 0.65f;
            Time.timeScale = 1;
            for (int i = 0; i < 500 && _tractor.transform.position.y < stopY - 0.08f; i++)
                yield return new WaitForFixedUpdate();
            drive.Throttle = 0;
            drive.Brake = true;
            for (int i = 0; i < 100 && drive.SpeedMetersPerSecond > 0; i++)
                yield return new WaitForFixedUpdate();
            _tractor.Door.ReleaseControls();
            Time.timeScale = 0;
            Assert.AreEqual(stopY, _tractor.transform.position.y, 0.15f);
            Vector3 approached = _tractor.transform.position;

            LineUp(0.5f);
            Lift(-1);
            Assert.AreSame(_pallet, _forks.Load, "off-centre lowering must not drop through a truck");
            Assert.AreEqual(ForkRefusal.NoRoom, _forks.LastRefusal);
            Lift(1);
            _tractor.GetComponent<Rigidbody2D>().position = approached;
            _tractor.transform.position = approached;
            yield return Settle("03-threshold");
            Lift(-1);
            Assert.IsNull(_forks.Load, _forks.LastRefusal.ToString());
            yield return Settle("04-bed");
            AssertRiding();
            Assert.AreEqual(DeckSetDownRefusal.DeckFull, _bed.CanPlace(Vector3.zero, out _));

            Vector2 start = _truck.transform.position;
            _truck.Door.TakeControls();
            _truck.Controller.Throttle = 1;
            _truck.Controller.SteerDemand = 0.4f;
            Time.timeScale = 1;
            for (int i = 0; i < 180 && _truck.Controller.OdometerMeters < 2; i++)
                yield return new WaitForFixedUpdate();
            _truck.Controller.Throttle = 0;
            _truck.Controller.Brake = true;
            for (int i = 0; i < 100 && _truck.Controller.SpeedMetersPerSecond > 0; i++)
                yield return new WaitForFixedUpdate();
            _truck.Door.ReleaseControls();
            Vector2 parked = _truck.transform.position;
            float yaw = _truck.transform.eulerAngles.z;
            Assert.Greater(Vector2.Distance(start, parked), 2);
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(0, yaw)), 1);
            yield return _stage.ReFrameOn(parked + Vector2.down * 3);
            yield return Settle("05-drive");
            AssertRiding();
            _save.Save();
            var disk = SaveStore.Read(_path);
            var row = PalletRows.Find(disk, _pallet.LiftableId);
            Assert.AreEqual(_truck.InstanceId, row.VehicleInstanceId);
            Assert.AreEqual(_truck.Vehicle.PalletSlot.SlotId, row.SlotId);
            Assert.AreEqual("region.nine_mile_creek", RoadVehicleRows.Find(disk, row.VehicleInstanceId).Region);
            var old = _pallet;
            yield return _stage.TearDown();
            _stage = null;
            Assert.True(old == null);
            yield return OpenYard(true);
            yield return Settle("06-reloaded");
            Assert.Less(Vector2.Distance(parked, _truck.transform.position), 0.001f);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(yaw, _truck.transform.eulerAngles.z)), 0.001f);
            AssertRiding();
            Assert.AreEqual(300, _pallet.LineAt(0).Units);

            LineUp(0);
            Lift(1);
            yield return Settle("07-lift");
            Assert.AreSame(_pallet, _forks.Load);
            Assert.IsNull(_bed.Pallet);
            Assert.True(_bed.IsEmpty, "The bed is clear after the forks take the pallet.");
            Assert.AreEqual(LoadSupportKind.Forks, _pallet.Support);
            Assert.AreEqual(DeckSetDownRefusal.None, _bed.CanPlace(Vector3.zero, out _));
            _save.Save();
            Assert.Zero(PalletRows.Find(SaveStore.Read(_path), _pallet.LiftableId).SupportKind);
        }
    }
}
