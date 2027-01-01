using System.Collections;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.UI;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>The heath loop ridden in the real St Peters, by a computer rider on the game's own quad.</summary>
    public class DirtLoopPlayTests
    {
        private const float Haste = 5f, LongestSeconds = 120f;
        private WharfNightStage _stage;
        private DirtLoopTrial _trial;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (_trial != null) Object.Destroy(_trial.gameObject);
            yield return null;
            InteractionGate.Reset();
            if (_stage != null) yield return _stage.TearDown();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheQuadIsCountedDownRiddenRoundCleanAndSentAgain()
        {
            _stage = new WharfNightStage("StPeters", "DirtLoop");
            yield return _stage.Load();
            foreach (var intro in Object.FindObjectsByType<ArrivalOpening>()) intro.enabled = false;
            ShellFlow.ContinueGame();
            ShellFlow.Reset(); InteractionGate.Reset(); GameServices.OpeningCinematicRunning = false;
            GameServices.Clock.IsHeld = GameServices.Clock.IsPaused = false;

            var loop = AssetDatabase.LoadAssetAtPath<DirtLoopDef>("Assets/_Project/Data/Racing/StPetersHeath.asset");
            var parked = GameObject.Find("UtilityQuadAtTheStore").GetComponentInChildren<ParkedVehicle>();
            Rigidbody2D body = parked.Controller.GetComponent<Rigidbody2D>();
            _trial = DirtLoopTrial.PutUp(loop);
            var hands = Object.FindAnyObjectByType<ControlSwitcher>();
            var held = new HeldDriveInput();
            hands.ConfigureDriveInput(held);
            for (int i = 0; i < 600 && hands.Mode != ControlMode.Driving; i++) { hands.TryEnterDriving(parked.Door); yield return null; }
            Assert.That(hands.Mode, Is.EqualTo(ControlMode.Driving));
            Assert.That(_trial.TryStart(), Is.False, "nowhere near the start");

            Quaternion turn = Quaternion.LookRotation(Vector3.forward, loop.StartForward);
            body.transform.SetPositionAndRotation(new Vector3(loop.StartPlace.x, loop.StartPlace.y, body.transform.position.z), turn);
            body.position = loop.StartPlace; body.rotation = turn.eulerAngles.z;
            yield return new WaitForFixedUpdate();
            LoopRunCard card = LoopRunCard.Show(_trial, Camera.main);
            card.transform.SetParent(_trial.transform, false);
            Assert.That(card.BigLine, Does.Contain("Ready"));

            Assert.That(_trial.TryStart(), Is.True);
            held.Set(1f, 0f, false);
            for (int i = 0; i < 50; i++) yield return new WaitForFixedUpdate();
            Assert.That(InteractionGate.IsBlocked, Is.True);
            Assert.That(Vector2.Distance(body.position, loop.StartPlace), Is.LessThan(0.2f), "held through the countdown");

            Time.timeScale = Haste;
            yield return Ride(held, parked, loop);
            Assert.That(InteractionGate.IsBlocked, Is.False);
            Assert.That(_trial.Stage, Is.EqualTo(LoopRunStage.Finished), $"stopped at gate {_trial.Run.Next + 1}, {body.position}");
            Assert.That(_trial.Run.Missed, Is.Zero);
            Debug.Log($"[DirtLoop] quad lap {_trial.Run.TotalSeconds:0.00} s");
            Assert.That(_trial.Run.TotalSeconds, Is.InRange(40f, 75f));
            yield return null;
            Assert.That(card.FootLine, Does.Contain("again"));

            Assert.That(_trial.Again(), Is.True);
            yield return new WaitForFixedUpdate();
            Assert.That(_trial.Stage, Is.EqualTo(LoopRunStage.Countdown));
            Assert.That(_trial.Run.TotalSeconds, Is.Zero);
            Assert.That(Vector2.Distance(body.position, loop.StartPlace), Is.LessThan(0.3f));
        }

        private IEnumerator Ride(HeldDriveInput held, ParkedVehicle parked, DirtLoopDef loop)
        {
            var rider = new RouteDriver(parked.Controller.transform, new RouteFollowMath.RouteFollowTuning(3f, 7f, 0.8f, 0.5f, 16f, 18f));
            rider.Follow(loop.RidingLine);
            for (float t = 0f; t < LongestSeconds && _trial.Stage != LoopRunStage.Finished; t += Time.fixedDeltaTime)
            {
                held.Set(rider.Read());
                yield return new WaitForFixedUpdate();
            }
        }
    }
}
