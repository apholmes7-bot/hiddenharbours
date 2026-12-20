using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.PlayMode
{
    public class PuntJourneyPlayTests
    {
        private sealed class TripSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        private WharfNightStage _stage;
        private string _dir;
        private BoatController _boat;
        private Rigidbody2D _body;
        private int _frame;

        [UnityTearDown]
        public IEnumerator Finish()
        {
            if (_stage == null) yield break;
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            yield return _stage.TearDown();
            GameServices.Reset();
            ShellFlow.Reset();
            InteractionGate.Reset();
            _stage = null;
        }

        private IEnumerator Shot(string part)
        {
            for (int f = 0; f < 3; f++) yield return null;
            _stage.SavePlate($"{_frame++:D3}-{part}.png", _stage.Capture());
            Debug.Log($"[punt] {part} {_body.position} velocity {_body.linearVelocity}");
        }

        [UnityTest, Explicit("Set HH_PUNT_DIR and an isolated save to film the yard grant."), Timeout(900000)]
        public IEnumerator FilmPunt()
        {
            _dir = System.Environment.GetEnvironmentVariable("HH_PUNT_DIR");
            Assert.True(Path.IsPathRooted(_dir));
            Assert.AreNotEqual(Path.GetFullPath(SaveStore.DefaultPath), Path.GetFullPath(SaveStore.ActivePath));
            WharfNightStage.RequireAGraphicsDevice();
            var save = new TripSave();
            GameServices.Save = save;
            _stage = new WharfNightStage("StPeters", _dir);
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var intro in Object.FindObjectsByType<ArrivalOpening>()) intro.enabled = false;
            ShellFlow.Reset();
            InteractionGate.Reset();
            GameServices.OpeningCinematicRunning = false;
            GameServices.Save = save;
            GameServices.Clock.IsHeld = GameServices.Clock.IsPaused = false;
            GameServices.Clock.TimeScale = 1;
            yield return _stage.SetNight(13);
            var fleet = Object.FindFirstObjectByType<OwnedFleet>(FindObjectsInactive.Include);
            fleet.gameObject.SetActive(true);
            _boat = fleet.GetComponent<BoatController>();
            _body = fleet.GetComponent<Rigidbody2D>();
            var line = fleet.GetComponent<BoatMooring>();
            var player = GameServices.PlayerTransform;
            var walk = player.GetComponent<DeckWalkController>();
            var control = Object.FindFirstObjectByType<ControlSwitcher>();
            Vector2 ladder = StPetersWharf.PlayerLadderPosition();
            var offer = UnityEditor.AssetDatabase.LoadAssetAtPath<ShipwrightOffer>(
                "Assets/_Project/Data/Resources/Catalog/Shipwright/PuntUpgradedOffer.asset");
            Time.captureFramerate = 30;
            line.Stow();
            _boat.Stop();
            _body.rotation = -StPetersBuilder.DoryMooredHeadingDegrees;
            _body.position = ladder + Vector2.down * (StPetersBuilder.AlongsideFenderGapMetres +
                                                      _boat.Hull.Visual.HullMesh.WatertightHalfBeamMeters);
            player.position = ladder;
            yield return _stage.FrameOn(_body.position);
            yield return Shot("dory");
            save.Current.ActiveHullId = offer.BoatId;
            save.Current.OwnedBoats.Add(offer.BoatId);
            RepairLedger.MarkRepaired(save.Current, offer.BoatId);
            fleet.RestoreFromSave(save.Current);
            Assert.AreEqual(offer.BoatId, _boat.Hull.Id);
            Vector2 berth = ladder + Vector2.down * (_boat.Hull.Visual.HullMesh.WatertightHalfBeamMeters +
                                                     StPetersBuilder.AlongsideFenderGapMetres);
            _body.position = berth;
            player.position = ladder;
            yield return Shot("punt");
            Time.timeScale = 1;
            Debug.Log($"[punt] boarding from {player.position} at {ladder} mode {control.Mode} reach {control.WithinBoardReach()}");
            Assert.True(control.BeginInteract());
            for (int i = 0; i < 30 && control.IsBoardingMove; i++) yield return Shot("boarding");
            yield return Shot("deck");
            Assert.AreEqual(ControlMode.OnDeck, control.Mode);
            walk.SnapToDeckLocal(_boat.Hull.Visual.Deck.HelmStationLocalMeters);
            yield return Shot("thwart");
            Assert.True(control.TryInteract());
            Assert.AreEqual(ControlMode.Aboard, control.Mode);
            yield return Shot("helm");
            var stack = _boat.GetComponent<PlayerDeckPotStack>();
            if (stack != null && stack.IsLive)
            {
                int count = stack.Capacity;
                PotLocker.AddOwned(save.Current, PlayerPotStacks.Def.TrapDefId, count);
                var shore = Object.FindFirstObjectByType<WharfPotStackSpot>();
                for (int i = 0; i < count; i++)
                {
                    Assert.AreEqual(PotStackRefusal.None, PlayerPotStacks.TryBringOut(save.Current, shore));
                    Assert.AreEqual(PotStackRefusal.None, PlayerPotStacks.TryTake(shore, "player", out _));
                    Assert.AreEqual(PotStackRefusal.None, PlayerPotStacks.TryStack(stack, "player"));
                    yield return Shot("pots");
                }
            }
            var input = _boat.GetComponent<DevBoatInput>();
            if (input != null) input.enabled = false;
            line.Stow();
            var follow = _stage.Camera.GetComponent<CameraFollow>();
            follow.Target = _boat.transform;
            // Run the engine astern out of the pocket, then ahead back to the ladder.
            for (int i = 0; i < 26; i++)
            {
                _boat.SetControl(-1f, 0f);
                yield return Shot("out");
            }
            _boat.Stop();
            GameServices.Clock.TimeScale = 1;
            yield return _stage.SetNight(22);
            for (int i = 0; i < 24; i++)
            {
                _boat.SetControl(1f, 0f);
                yield return Shot("home");
                if (_body.position.x <= berth.x) break;
            }
            _boat.Stop();
            var ring = _boat.GetComponent<BoatCleats>().Published[0];
            Assert.True(MooringCleats.TryFindNearestNow(ladder, CleatSide.Shore, _boat.Hull.LengthMeters, out var shoreRing));
            Assert.Less(Vector2.Distance(berth, _body.position), _boat.Hull.PainterLengthMeters);
            Assert.True(line.MakeFast(ring, shoreRing, _boat.Hull.PainterLengthMeters));
            yield return Shot("berthed");
        }
    }
}
