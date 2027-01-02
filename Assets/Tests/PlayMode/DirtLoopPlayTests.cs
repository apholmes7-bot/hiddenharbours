using System.Collections;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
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
            yield return null;
            InteractionGate.Reset();
            if (_stage != null) yield return _stage.TearDown();
        }

        private int _dustFrames;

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
            var ground = Object.FindAnyObjectByType<DirtLoopGround>();
            Assert.That(ground, Is.Not.Null, "St Peters has its loop");
            _trial = ground.Trial;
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
            yield return null;
            LoopRunCard card = Object.FindAnyObjectByType<LoopRunCard>();
            Assert.That(card, Is.Not.Null, "the loop brings its own card");
            Assert.That(card.BigLine, Is.EqualTo(string.Format(loop.Words.AtStart, KeyNames.Interact)));

            // The one key asks: race, or get off.
            Assert.That(_trial.Ask(), Is.True);
            Assert.That(InteractChooser.IsOpen, Is.True);
            Assert.That(hands.Mode, Is.EqualTo(ControlMode.Driving));
            InteractChooser.Cancel();
            yield return null;

            GameServices.Clock.SeekTo((System.Math.Floor(GameServices.Clock.TotalSeconds / GameServices.SecondsPerDay) + 0.5) * GameServices.SecondsPerDay);
            yield return null;
            double clock = GameServices.Clock.TotalSeconds;
            Assert.That(_trial.WallsUp, Is.False);
            TrackLanterns lanterns = Object.FindAnyObjectByType<TrackLanterns>();
            Assert.That(lanterns.Out, Is.False, "no lantern out before a race");
            Assert.That(_trial.TryStart(), Is.True);
            Assert.That(_trial.Stage, Is.EqualTo(LoopRunStage.SettingUp));
            yield return new WaitForSeconds(loop.DarkSeconds.x + loop.DarkSeconds.y * 0.5f);
            Assert.That(card.DarkLine, Is.EqualTo(loop.Words.RollOut));
            Assert.That(_trial.WallsUp, Is.True);
            Assert.That(GameServices.Clock.TotalSeconds - clock, Is.GreaterThanOrEqualTo(loop.RollOutGameMinutes / 1440f * GameServices.SecondsPerDay));
            yield return new WaitForSeconds(loop.DarkSeconds.y * 0.5f + loop.DarkSeconds.z + 0.1f);
            Assert.That(_trial.Stage, Is.EqualTo(LoopRunStage.Countdown));
            Assert.That(card.DarkLine, Is.Empty);
            Assert.That(lanterns.Out, Is.True, "out with the bales");
            Assert.That(lanterns.Lanterns.Any(l => l.IsLit), Is.False, "and dark by day");
            held.Set(1f, 0f, false);
            for (int i = 0; i < 50; i++) yield return new WaitForFixedUpdate();
            Assert.That(InteractionGate.IsBlocked, Is.True);
            Assert.That(Vector2.Distance(body.position, loop.StartPlace), Is.LessThan(0.2f), "held through the countdown");

            Time.timeScale = Haste;
            yield return Ride(held, parked, loop);
            Assert.That(InteractionGate.IsBlocked, Is.False);
            Assert.That(_trial.Stage, Is.EqualTo(LoopRunStage.Finished), $"stopped at gate {_trial.Run.Next + 1}, {body.position}");
            Assert.That(_trial.Run.Missed, Is.Zero);
            Assert.That(_dustFrames, Is.GreaterThan(0), "her wheels threw dust that was drawn");
            Debug.Log($"[DirtLoop] quad lap {_trial.Run.TotalSeconds:0.00} s");
            Assert.That(_trial.Run.TotalSeconds, Is.InRange(40f, 75f));
            yield return null;
            Assert.That(card.FootLine, Is.EqualTo(string.Format(loop.Words.Again, KeyNames.Backspace)));
            Assert.That(_trial.Book.Best("vehicle.utility_quad"), Is.EqualTo(_trial.Run.TotalSeconds).Within(0.06f));

            Assert.That(_trial.Again(), Is.True);
            yield return new WaitForFixedUpdate();
            Assert.That(_trial.Stage, Is.EqualTo(LoopRunStage.Countdown));
            Assert.That(_trial.Run.TotalSeconds, Is.Zero);
            Assert.That(Vector2.Distance(body.position, loop.StartPlace), Is.LessThan(0.3f));

            // Nothing comes down while anybody is about, and all of it is away once they are not.
            held.Set(0f, 0f, false);
            Time.timeScale = 1f;
            yield return new WaitForSeconds(loop.CountdownSeconds + 0.5f);
            EventBus.Publish(new DriveSeatLeaveRequested());
            yield return new WaitForSeconds(1f);
            Assert.That(hands.Mode, Is.EqualTo(ControlMode.OnFoot));
            Assert.That(_trial.Stage, Is.EqualTo(LoopRunStage.Waiting), "getting off gives the run up");
            Assert.That(_trial.WallsUp, Is.True, "still standing beside the track");
            double raced = GameServices.Clock.TotalSeconds;
            GameServices.Clock.SeekTo((System.Math.Floor(raced / GameServices.SecondsPerDay) + 1.0 + 1.0 / 24.0) * GameServices.SecondsPerDay);
            for (int i = 0; i < 5; i++) yield return null;
            Assert.That(lanterns.Lanterns.All(l => l.IsLit), Is.True, "every one alight at one in the morning");
            for (int i = 0; i < 600 && hands.Mode != ControlMode.Driving; i++) { hands.TryEnterDriving(parked.Door); yield return null; }
            body.transform.position = new Vector3(0f, 90f, body.transform.position.z);
            body.position = new Vector2(0f, 90f);
            yield return new WaitForSeconds(1.2f);
            Assert.That(_trial.WallsUp, Is.False, "away with nobody near");
            Assert.That(lanterns.Out, Is.False, "the lanterns with them");

            // The hen goes along to whichever machine is ridden, and there is only ever one of it.
            RideMascotDef hen = Resources.LoadAll<RideMascotDef>(RideMascotDef.ResourcesFolder).Single();
            GameServices.Save.SetFlag(hen.OwnedFlag, true);
            VehicleDoor[] doors = new[] { StPetersMachines.QuadName, StPetersMachines.TrikeName, StPetersMachines.EnduroName }
                .Select(placed => GameObject.Find(placed).GetComponentInChildren<ParkedVehicle>().Door).ToArray();
            foreach (int ridden in new[] { 0, 1, 1, 2, 0 })
            {
                EventBus.Publish(new ActiveVehicleChanged(loop.Boards[ridden].VehicleId, 12f, doors[ridden]));
                yield return null;
                yield return null;
                // Looked for on the machines: a search of the scene passes over what is never saved with it.
                Assert.That(doors.Select(d => d.Root.GetComponentsInChildren<RideMascot>(true).Length),
                    Is.EqualTo(doors.Select((_, i) => i == ridden ? 1 : 0)), loop.Boards[ridden].VehicleId);
            }
        }

        private IEnumerator Ride(HeldDriveInput held, ParkedVehicle parked, DirtLoopDef loop)
        {
            var rider = new RouteDriver(parked.Controller.transform, new RouteFollowMath.RouteFollowTuning(3f, 7f, 0.8f, 0.5f, 16f, 18f));
            rider.Follow(loop.RidingLine);
            WheelPuffs puffs = Object.FindAnyObjectByType<WheelPuffs>();
            Assert.That(puffs, Is.Not.Null, "the loop brings the dust its wheels throw");
            for (float t = 0f; t < LongestSeconds && _trial.Stage != LoopRunStage.Finished; t += Time.fixedDeltaTime)
            {
                held.Set(rider.Read());
                if (puffs.Flying > 0) _dustFrames++;
                yield return new WaitForFixedUpdate();
            }
        }
    }
}
