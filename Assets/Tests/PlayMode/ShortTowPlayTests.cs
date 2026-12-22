using System.Collections;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    public sealed class ShortTowPlayTests
    {
        WharfNightStage _stage;
        ParkedVehicle _pickup;
        BallHitch _ball;
        BallTrailer _body;
        HeldDriveInput _pedals;
        ControlSwitcher _controls;
        PlayerWalkController _walk;
        string _dir;
        float _oldStep;
        int _prints;
        bool _idle, _start, _stop;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            EventBus.Unsubscribe<GroundPrintMade>(Tread);
            Time.captureDeltaTime = _oldStep;
            if (_stage != null) yield return _stage.TearDown();
        }

        void Tread(GroundPrintMade e)
        {
            if (e.Kind == GroundPrintKind.TirePair && Mathf.Approximately(e.GaugeMetres, 2.094f)) _prints++;
        }

        IEnumerator Frame(string name)
        {
            Time.timeScale = 0;
            for (int i = 0; i < 3; i++) yield return null;
            if (_dir != null) _stage.SavePlate(name + ".png", _stage.Capture());
        }

        IEnumerator Run(string name, int frames, float gas = 0, float steer = 0, bool brake = false)
        {
            _pedals.Set(gas, steer, brake);
            yield return null;
            for (int i = 0; i < frames; i++)
            {
                Time.timeScale = 1;
                yield return null;
                yield return Frame($"{name}-{i:000}");
                if (_ball.Trailer != null)
                {
                    Assert.Less(Vector2.Distance(_ball.WorldPosition, _body.Socket), 0.002f);
                    float fold = Vector2.Angle(_pickup.transform.up, _body.transform.up);
                    Assert.LessOrEqual(fold, _body.Rating.MaxFoldDegrees + 0.01f);
                }
                if (gas != 0 && i == 1) _start |= Playing("truck_depart");
            }
        }

        static bool Playing(string clip)
        {
            foreach (var source in Object.FindObjectsByType<AudioSource>())
                if (source.clip != null && source.clip.name == clip && source.isPlaying && source.volume > 0)
                    return true;
            return false;
        }

        void Stand(Vector2 at)
        {
            _walk.GetComponent<Rigidbody2D>().position = at;
            _walk.transform.position = at;
        }

        void Enter()
        {
            Stand(_pickup.Door.WorldPosition);
            Assert.True(_controls.TryEnterDriving(_pickup.Door));
        }

        void WorkBall()
        {
            Assert.True(_controls.LeaveDriving());
            Vector2 at = _ball.WorldPosition - (Vector2)_pickup.transform.right;
            Stand(at);
            Assert.True(_ball.IsAvailable, _ball.VerbLabel);
            _ball.Interact(InteractActor.For(at, _pickup.transform.right, ControlMode.OnFoot));
        }

        // Optional second camera pass. Present each rig broadside so the jack travel
        // and the two separate loads are visible, then leave the parked trailer behind.
        IEnumerator SideView(string key)
        {
            _body = GameObject.Find("Wharf_" + key).GetComponent<BallTrailer>();
            var bay = new Vector2(-113, key == "bunk_dory" ? 64 : 57);
            var facing = Quaternion.Euler(0, 0, -90);
            var rb = _pickup.GetComponent<Rigidbody2D>();
            rb.position = bay;
            rb.rotation = -90;
            _pickup.transform.SetPositionAndRotation(bay, facing);
            _body.gameObject.SetActive(false);
            yield return null;
            _body.transform.SetPositionAndRotation(bay + Vector2.right *
                (_body.Rating.BallY - _body.Rating.SocketY - 1.5f), facing);
            _body.gameObject.SetActive(true);
            _pedals.Release();
            Enter();
            yield return _stage.ReFrameOn(bay);
            yield return Run(key + "-side-back", 10, -0.55f);
            WorkBall();
            Assert.AreSame(_body, _ball.Trailer);
            yield return Run(key + "-side-hitch", 22);
            Enter();
            yield return Run(key + "-side-tow", 20, 0.6f, -0.7f);
            yield return Run(key + "-side-stop", 9, 0, 0, true);
            WorkBall();
            yield return Run(key + "-side-drop", 22);
            Assert.True(_body.JackDown);
            Vector2 parked = _body.transform.position;
            Enter();
            yield return Run(key + "-side-clear", 13, 0.6f);
            yield return Run(key + "-side-park", 8, 0, 0, true);
            Assert.Greater(Vector2.Distance(_body.Socket, _ball.WorldPosition), 2);
            Assert.Less(Vector2.Distance(parked, _body.transform.position), 0.001f);
            Assert.True(_controls.LeaveDriving());
        }

        [UnityTest]
        public IEnumerator LoanPickupHitchesTurnsReversesAndParksBothLoads()
        {
            _oldStep = Time.captureDeltaTime;
            WharfNightStage.RequireAGraphicsDevice();
            _dir = System.Environment.GetEnvironmentVariable("HH_TOW_PROOF");
            _stage = new WharfNightStage("NineMileCreek", _dir ?? "ShortTow");
            yield return _stage.Load();
            yield return _stage.SetNight(10);
            _pickup = GameObject.Find("WharfLoanPickup").GetComponent<ParkedVehicle>();
            _ball = _pickup.GetComponent<BallHitch>();
            _walk = Object.FindAnyObjectByType<PlayerWalkController>();
            _controls = Object.FindAnyObjectByType<ControlSwitcher>();
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();
            _pedals = new HeldDriveInput();
            _controls.ConfigureDriveInput(_pedals);
            yield return _stage.FrameOn(GameObject.Find("WharfLoanFlatbed").transform.position);
            if (_dir != null && System.Environment.GetEnvironmentVariable("HH_TOW_SIDE") == "1")
            {
                Time.captureDeltaTime = 0.125f;
                yield return SideView("bunk_dory");
                yield return SideView("utility_short");
                yield break;
            }
            yield return Frame("yard");
            EventBus.Subscribe<GroundPrintMade>(Tread);
            Time.captureDeltaTime = 0.125f;
            foreach (string key in new[] { "bunk_dory", "utility_short" })
            {
                _body = GameObject.Find("Wharf_" + key).GetComponent<BallTrailer>();
                Assert.True(_body.JackDown);
                if (key == "utility_short")
                {
                    // Start a second independent approach in the next bay.
                    var pos = new Vector2(_body.Socket.x, 78);
                    var rb = _pickup.GetComponent<Rigidbody2D>();
                    rb.position = pos;
                    rb.rotation = 0;
                    _pickup.transform.SetPositionAndRotation(pos, Quaternion.identity);
                }
                Enter();
                yield return _stage.ReFrameOn(_pickup.transform.position);
                yield return Frame(key + "-idle");
                _idle |= Playing("truck_idle");
                yield return Run(key + "-back", 12, -0.55f);
                Assert.Zero(_pickup.Controller.SpeedMetersPerSecond);
                WorkBall();
                Assert.AreSame(_body, _ball.Trailer);
                yield return Run(key + "-hitch", 8);
                _stop |= !Playing("truck_idle");
                Enter();
                yield return Run(key + "-raise", 16, 0, 0, true);
                Assert.True(_body.JackRaised);
                var start = _body.transform.position;
                yield return Run(key + "-turn", 24, 0.65f, -1);
                yield return Run(key + "-brake", 10, 0, 0, true);
                Assert.Greater(Vector2.Distance(start, _body.transform.position), 3);
                Assert.Greater(Vector2.Angle(Vector2.up, _pickup.transform.up), 10);
                var forward = _pickup.Controller.OdometerMeters;
                yield return Run(key + "-reverse", 18, -0.8f, 1);
                yield return Run(key + "-park", 6, 0, 0, true);
                Assert.Less(_pickup.Controller.OdometerMeters, forward - 1);
                WorkBall();
                yield return Run(key + "-unhitch", 23);
                Assert.IsNull(_ball.Trailer);
                Assert.True(_body.JackDown);
                Assert.False(_pickup.Controller.IsTowing);
            }
            Assert.Positive(_prints, "Bunk axle left no tracks");
            Assert.True(_idle, "Idle not heard");
            Assert.True(_start, "No pull-away from rest");
            Assert.True(_stop, "Idle did not stop");
        }
    }
}