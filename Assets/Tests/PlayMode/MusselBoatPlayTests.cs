#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    public class MusselBoatPlayTests : WorkingBoatCameraStage
    {
        protected override string Subject => "MusselBoat";
        protected override string Neighbour => "LobsterBoat";
        protected override string PhotoVariable => "HH_MUSSEL_PHOTOS";
    }

    /// <summary>Opt-in camera proof. All hulls and owner records live only on this stage.</summary>
    public abstract class WorkingBoatCameraStage
    {
        protected abstract string Subject { get; }
        protected abstract string Neighbour { get; }
        protected abstract string PhotoVariable { get; }
        protected virtual IEnumerator BelowDeck(GameObject player, BoatController boat) { yield break; }
        const string Boats = "Assets/_Project/Data/Boats/";
        internal WharfNightStage _stage;
        bool _intro;
        string _output;
        HiddenHarbours.Environment.GameClock _clock;

        protected static BoatHullDef Hull(string name) => AssetDatabase.LoadAssetAtPath<BoatHullDef>(Boats + name + ".asset");

        protected IEnumerator Load(string scene, string variable = null)
        {
            _output = System.Environment.GetEnvironmentVariable(variable ?? PhotoVariable);
            if (string.IsNullOrEmpty(_output)) Assert.Ignore($"Set {variable ?? PhotoVariable} to capture {Subject}.");
            WharfNightStage.RequireAGraphicsDevice();
            Directory.CreateDirectory(_output);
            _intro = GameServices.OpeningCinematicRunning;
            _stage = new WharfNightStage(scene, _output, 800);
            yield return _stage.Load();
            ShellFlow.Reset();
            InteractionGate.Reset();
            GameServices.OpeningCinematicRunning = false;
            _clock = Object.FindAnyObjectByType<HiddenHarbours.Environment.GameClock>();
            GameServices.Clock = _clock;
            GameServices.Config = _clock.Config;
            yield return _stage.SetNight(12);
        }

        [UnityTearDown]
        public IEnumerator Release()
        {
            if (_stage == null) yield break;
            if (_clock != null) _clock.TimeScale = 1;
            yield return _stage.TearDown();
            GameServices.OpeningCinematicRunning = _intro;
            ShellFlow.Reset();
            InteractionGate.Reset();
            _stage = null;
        }

        protected MooredBoat Spawn(string name, Vector2 at, float heading, bool crew = false)
        {
            var owner = _stage.Track(ScriptableObject.CreateInstance<BoatOwnerDef>());
            owner.Boat = Hull(name);
            owner.Id = "owner.plate_" + owner.Boat.Id.Replace("boat.", "");
            owner.DisplayName = name;
            if (crew) owner.Skipper = AssetDatabase.LoadAssetAtPath<BoatOwnerDef>(Boats + "Owners/BernardCeleste.asset").Skipper;
            var go = _stage.Track(new GameObject(name));
            go.SetActive(false);
            go.transform.position = at;
            var boat = go.AddComponent<MooredBoat>();
            boat.Configure(owner, heading);
            go.SetActive(true);
            boat.SetWay(VesselWay.UnderWay);
            Assert.IsTrue(boat.IsPresented, name);
            return boat;
        }

        protected IEnumerator Grab(string name, Vector2 at)
        {
            yield return _stage.ReFrameOn(at);
            for (int i = 0; i < 3; i++) yield return null;
            _stage.SavePlate(name + ".png", _stage.Capture());
            Debug.Log($"[{Subject}] {name} hour {GameServices.Clock.HourOfDay:F2} water {HullTideRide.WaterLevelNow():F3} zoom {_stage.Camera.orthographicSize}");
        }

        [UnityTest]
        public IEnumerator NineMileCreekAndFleet()
        {
            yield return Load("NineMileCreek");
            foreach (var b in Object.FindObjectsByType<MooredBoat>())
                if (b.Owner != null && !b.Owner.LiesAtTheFloat) b.gameObject.SetActive(false);
            Vector2 at = new Vector2(121, 84);
            yield return _stage.FrameOn(at);
            var follow = _stage.Camera.GetComponent<CameraFollow>();
            follow.FramingHeld = true;
            follow.SetFraming(Hull(Subject).CameraWorldHeightMeters, false);
            yield return Grab("wharf-before", at);
            var boat = Spawn(Subject, at, 90, true);
            var ride = boat.GetComponentInChildren<HullTideRide>();
            var lamps = boat.GetComponentInChildren<BoatLamps>();
            Assert.IsNotNull(lamps);
            lamps.SetCabinLights(CabinLightsSwitch.On);
            float Water(double t) => GameServices.Environment.WaterLevelAt(t);
            double step = GameServices.Config.SecondsPerDay / 144.0;
            foreach (bool night in new[] { false, true })
            {
                var times = Enumerable.Range(0, 28 * 144).Where(i => night ? i % 144 < 24 : i % 144 >= 60 && i % 144 < 96)
                    .Select(i => i * step).Where(t => Water(t) > ride.BedElevation + ride.DraughtMetres + .05f).OrderBy(Water).ToArray();
                double low = times.First(t => Water(t) <= Water(t-step) && Water(t) <= Water(t+step));
                double high = times.Last(t => Water(t) >= Water(t-step) && Water(t) >= Water(t+step));
                foreach (var tide in new[] { ("low", low), ("high", high) })
                {
                    Time.timeScale = 1f;
                    _clock.SeekTo(tide.Item2);
                    yield return new WaitForSeconds(.35f);
                    yield return Grab($"wharf-{(night ? "night" : "day")}-{tide.Item1}", at);
                    Assert.IsFalse(ride.IsAgroundNow());
                }
            }
            Object.DestroyImmediate(boat.gameObject);
            yield return _stage.SetNight(12);
            at += new Vector2(5, -24); // Keep the outer boats off the finger pier as they turn.
            for (int i = 0; i < 8; i++)
            {
                float heading = i * 45f;
                Vector2 side = new Vector2(Mathf.Cos(heading * Mathf.Deg2Rad), -Mathf.Sin(heading * Mathf.Deg2Rad));
                var left = Spawn(Neighbour, at - side * 7, heading);
                var right = Spawn("CapeIslander", at + side * 7, heading);
                var middle = Spawn(Subject, at, heading);
                yield return Grab($"fleet-{heading:000}", at);
                foreach (var b in new[] { left, right, middle }) Object.DestroyImmediate(b.gameObject);
            }
        }

        protected IEnumerator BoardAtWheel(string variable = null)
        {
            yield return Load("StPeters", variable);
            var picker = Object.FindAnyObjectByType<DevBoatPicker>();
            var sw = Object.FindAnyObjectByType<ControlSwitcher>();
            var player = Object.FindAnyObjectByType<PlayerWalkController>();
            var boat = picker.GetComponent<BoatController>();
            var hull = Hull(Subject);
            Vector2 sea = NewHullsPlatePlayTests.FindSea(boat.transform.position, 3f, out _);
            // The St Peters starter dory was placed against the high pier's
            // picture datum. FindSea returns a plan point at mean sea level.
            var ride = boat.GetComponent<HullTideRide>();
            Debug.Log($"[{Subject}] {sea} pier datum {ride.BakedWaterlineElevation} rise {ride.ScreenRiseNow()}");
            ride.Configure(0f);
            boat.transform.position = sea;
            Physics2D.SyncTransforms();
            picker.Show(hull);
            yield return null;
            RepairLedger.MarkRepaired(GameServices.Save?.Current, hull.Id);
            sw.ConfigureInTheWater(() => false);
            player.transform.position = boat.transform.position + boat.transform.right;
            Assert.IsTrue(sw.BeginInteract());
            for (float t = 0; t < 10 && sw.IsBoardingMove; t += Time.unscaledDeltaTime) yield return null;
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode);
            player.transform.position = sw.HelmWorldPosition;
            Assert.IsTrue(sw.BeginInteract());
            Assert.AreEqual(ControlMode.Aboard, sw.Mode);
            yield return null;
            boat.GetComponent<DevBoatInput>().enabled = false;
            boat.Stop();
            boat.enabled = false;
            boat.transform.rotation = Quaternion.identity;
            yield return _stage.FrameOn(boat.transform.position);
        }

        [UnityTest]
        public IEnumerator AtTheWheelAndUnderWay()
        {
            yield return BoardAtWheel();
            var sw = Object.FindAnyObjectByType<ControlSwitcher>();
            var boat = Object.FindAnyObjectByType<DevBoatPicker>().GetComponent<BoatController>();
            var player = Object.FindAnyObjectByType<PlayerWalkController>();
            var hull = Hull(Subject);
            Vector2 sea = boat.transform.position;
            var follow = _stage.Camera.GetComponent<CameraFollow>();
            follow.FramingHeld = true;
            follow.SetFraming(8f, false);
            // Follow normally leaves room ahead and for helm instruments. Centre this
            // inspection view on the drawn hull, including its vertical tide offset.
            var presenter = player.GetComponent<DeckRiderMeshPresenter>();
            var rider = player.GetComponent<DeckRiderVisual>();
            var presence = boat.GetComponent<IHullPresence>();
            var camera = _stage.Camera;
            Assert.IsTrue(presenter.DrawsInsteadOfSprite, presenter.NotDrawingReason);
            // The room faces carry their depth shift in UV0.z. UV1.y marks
            // those faces. Compare the pilot to the actual bake at each heading.
            var lamps = boat.GetComponentInChildren<BoatLamps>();
            var kit = lamps.GetComponentsInChildren<IsoFacetPropRenderer>(true)
                .Single(r => r.name == HullLampFittings.Slot);
            var mesh = hull.Visual.HullMesh.Mesh;
            var attrs = new List<Vector4>();
            var tags = new List<Vector3>();
            mesh.GetUVs(0, attrs);
            mesh.GetUVs(1, tags);
            // The rig shifts every room face by the shell diagonal. Trim may have
            // negative depth offsets, so use the untrimmed majority as the datum.
            var rooms = attrs.Where((_, i) => tags[i].y > .5f).ToArray();
            var plain = rooms.GroupBy(a => a.z).OrderByDescending(g => g.Count()).First();
            Assert.Greater(plain.Count(), rooms.Length / 2);
            float roomShift = plain.Key;
            follow.enabled = false;
            foreach (int angle in new[] { 0, 45, 315, 270 })
            {
                boat.transform.rotation = Quaternion.Euler(0, 0, -angle);
                for (int i = 0; i < 6; i++) yield return null;
                Vector2 center = HelmHullView.Outline(presence).center;
                camera.transform.position = new Vector3(center.x, center.y, camera.transform.position.z);
                Time.timeScale = 1;
                yield return new WaitForSeconds(.25f);
                Time.timeScale = 0;
                for (int i = 0; i < 3; i++) yield return null;
                _stage.SavePlate($"wheelhouse-{angle:000}.png", _stage.Capture());
                Assert.IsFalse(kit.Visible, "Lamp bodies left behind by the lifted mast");
                for (int row = 0; row < lamps.Lamps.Length; row++)
                    if (lamps.Lights[row] != null && lamps.Lamps[row].Kind != HullLampKind.CabinGlow
                        && !(BoatLampFittingSet.IsHullLight(lamps.Lamps[row].Kind)
                             && BoatLampFittingSet.Current.HullLightsStay(hull.Visual.HullMesh.Id)))
                        Assert.IsFalse(lamps.Lights[row].enabled, "Orphan navigation glow");
                Assert.AreEqual(hull.Visual.SeatedHelmState, presenter.DrawnStateKey);
                Assert.AreEqual(hull.Visual.SeatedHelmFloorOrigin, rider.DeckStandRigLocal);
                var root = presenter.PresentationRoot;
                Vector3 stand = root.parent.TransformPoint(presenter.DrawnFigureLocalMetres);
                Assert.That(stand.z - root.position.z, Is.EqualTo(roomShift).Within(.001f), "Pilot behind room");
                Debug.Log($"[{Subject}] helm {angle} at {rider.DeckStandRigLocal} state {presenter.DrawnStateKey} mesh {presenter.DrawsInsteadOfSprite} reason {presenter.NotDrawingReason} mode {sw.Mode}");
            }
            yield return BelowDeck(player.gameObject, boat);
            follow.enabled = true;
            follow.SetFraming(hull.CameraWorldHeightMeters, false);
            var env = Object.FindAnyObjectByType<HiddenHarbours.Environment.EnvironmentService>();
            env.DevForceSeaState = true;
            var rb = boat.GetComponent<Rigidbody2D>();
            var driver = boat.GetComponent<MeshHullDriver>();
            rb.rotation = -90;
            boat.transform.rotation = Quaternion.Euler(0, 0, -90);
            double time = _clock.TotalSeconds;
            foreach (bool laden in new[] { false, true })
            {
                if (laden)
                {
                    var hold = boat.GetComponent<ShipHold>();
                    var items = new List<CatchItem>();
                    for (int i = 0; i < hull.HoldUnits; i++)
                        items.Add(new CatchItem("fish.atlantic_cod", "Atlantic cod", FishCategory.InshoreGroundfish, 5f, 10, 0.5f));
                    hold.ReplaceAll(items);
                }
                boat.TickUnmannedDrift();
                if (laden) Assert.Greater(boat.LoadEffect.LoadKg, 0);
                foreach (bool rough in new[] { false, true })
                {
                    env.DevSeaState01 = rough ? (float)hull.MaxSafeSeaState / (float)SeaState.Storm : 0;
                    Time.timeScale = 1f;
                    for (int i = 0; i < 30; i++)
                    {
                        _clock.SeekTo(time += .1f);
                        for (int j = 0; j < 3; j++) yield return null;
                    }
                    yield return Grab($"{(laden ? "laden" : "empty")}-{(rough ? "rough" : "calm")}", boat.transform.position);
                    Debug.Log($"[{Subject}] motion {rb.linearVelocity:F3} current {env.Sample().CurrentVector:F3} kg {boat.LoadEffect.LoadKg} sink {driver.LoadSinkMeters} roll {driver.AppliedRollDegrees} pitch {driver.AppliedPitchDegrees}");
                }
            }
            env.DevSeaState01 = 0;
            float top = hull.EnginePower / (hull.ForwardDrag + hull.MassKg * BoatController.HullLinearDamping);
            foreach (var leg in new[] { ("slow", top * .45f), ("full", top) })
            {
                Time.timeScale = 1;
                _clock.TimeScale = 1;
                rb.position = sea - Vector2.right * 7;
                rb.linearDamping = 0;
                for (float t = 0; t < 4; t += Time.deltaTime)
                {
                    rb.linearVelocity = Vector2.right * leg.Item2;
                    yield return null;
                }
                _clock.TimeScale = 0;
                yield return Grab("wake-" + leg.Item1, (Vector2)boat.transform.position - Vector2.right * 4);
            }
            boat.Stop();
            Time.timeScale = 1;
            // Hold the clock still while the last wake particles age out.
            yield return new WaitForSeconds(12);
            Assert.Less(rb.linearVelocity.magnitude, .001f);
            Debug.Log($"[{Subject}] stopped current {env.Sample().CurrentVector:F3}");
            yield return Grab("stopped", boat.transform.position);
            var injector = boat.GetComponentInChildren<FoamInjector>();
            Assert.IsFalse(injector.TrailFromBow, "Following tide alone moved the wake to the bow");
            Time.timeScale = 1; // ReFrameOn pauses after each exposure.
            rb.linearVelocity = -Vector2.right * top * .45f;
            yield return new WaitForSeconds(1);
            Assert.IsTrue(injector.TrailFromBow, "Real reverse still sheds from the bow");
            boat.Stop();
            env.DevForceSeaState = false;
        }
    }
}
#endif
