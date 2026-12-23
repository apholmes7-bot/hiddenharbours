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

        [UnityTest]
        public IEnumerator SwappingPunts_LeavesEachLoadOnItsOwnDeck()
        {
            var prior = GameServices.Save;
            var priorStacks = PlayerPotStacks.Def;
            var save = new TripSave();
            var root = new GameObject("Player boat");
            try
            {
                GameServices.Save = save;
                var boat = root.AddComponent<BoatController>();
                boat.enabled = false;
                var fleet = root.AddComponent<OwnedFleet>();
                var basic = UnityEditor.AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/Punt.asset");
                var dory = UnityEditor.AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/Dory.asset");
                var upgraded = basic.PurchaseVariants[0];
                fleet.Configure(new[] { dory, basic }, boat, null, null);
                void Wear(BoatHullDef hull)
                {
                    save.Current.ActiveHullId = hull.Id;
                    fleet.RestoreFromSave(save.Current);
                }
                Wear(dory);
                yield return null;
                Assert.Null(PlayerPotStacks.ActiveDeck(save.Current));
                // Restore into a fresh session without a scene load or a frame to set up the deck.
                PlayerPotStacksRuntime.End();
                Wear(upgraded);
                var stack = root.GetComponent<PlayerDeckPotStack>();
                Assert.NotNull(stack);
                Assert.AreSame(stack, PlayerPotStacks.ActiveDeck(save.Current));
                Assert.AreEqual(5, stack.Capacity);
                string trap = PlayerPotStacks.Def.TrapDefId;
                PotLocker.AddOwned(save.Current, trap, 6);
                for (int i = 0; i < 5; i++) Assert.True(PlayerPotStacks.ReturnFromWork(save.Current, trap, stack));
                Assert.False(PlayerPotStacks.ReturnFromWork(save.Current, trap, stack));
                PlayerPotStacks.WriteTo(save.Current);
                Assert.AreEqual(5, save.Current.PotStacks[0].Count);
                Wear(basic);
                Assert.AreSame(stack, PlayerPotStacks.ActiveDeck(save.Current));
                Assert.Zero(stack.PotsAboard);
                Wear(dory);
                Assert.False(stack.IsLive);
                Assert.Zero(stack.DeckLoadKg);
                Wear(upgraded);
                Assert.AreEqual(5, stack.PotsAboard);
                Assert.AreEqual(1, root.GetComponents<PlayerDeckPotStack>().Length);
            }
            finally
            {
                Object.Destroy(root);
                GameServices.Save = prior;
                if (priorStacks != null) PlayerPotStacksRuntime.Begin(priorStacks);
                else PlayerPotStacksRuntime.End();
            }
            yield return null;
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
            Time.captureFramerate = 12;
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
            for (int i = 0; i < 100 && control.IsBoardingMove; i++)
                yield return Shot("boarding");
            yield return Shot("deck");
            Assert.AreEqual(ControlMode.OnDeck, control.Mode);
            walk.SnapToDeckLocal(_boat.Hull.Visual.Deck.HelmStationLocalMeters);
            yield return Shot("thwart");
            float away = DeckRiderFacingMath.DeckBearingFor(180f, DeckWalkController.DrawnHeadingDegreesOf(_boat.transform));
            control.ConfigureDeckFacing(() => away);
            Assert.True(control.TakesTheHelmOnThisPress());
            Assert.True(control.BeginInteract());
            Assert.AreEqual(ControlMode.Aboard, control.Mode);
            // Let the seated pose and helm zoom settle before the empty-deck plate.
            for (int f = 0; f < 6; f++) yield return null;
            yield return Shot("helm");
            var stack = _boat.GetComponent<PlayerDeckPotStack>();
            Assert.NotNull(stack);
            Assert.True(stack.IsLive);
            Assert.AreEqual(5, stack.Capacity);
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
            Assert.AreEqual(5, stack.PotsAboard);
            Assert.Greater(stack.DeckLoadKg, 0);
            var input = _boat.GetComponent<DevBoatInput>();
            if (input != null) input.enabled = false;
            line.Stow();
            var follow = _stage.Camera.GetComponent<CameraFollow>();
            follow.Target = _boat.transform;
            // Run the engine astern out of the pocket, then ahead back to the ladder.
            for (int i = 0; i < 48; i++)
            {
                _boat.SetControl(-1f, 0f);
                yield return Shot("out");
                if (_body.position.x >= berth.x + 2 * _boat.Hull.LengthMeters) break;
            }
            Assert.Greater(_body.position.x, berth.x + 1f, "under power astern");
            _boat.Stop();
            GameServices.Clock.TimeScale = 1;
            // The moving sea and sky keep changing tint at the film's coarse time step.
            // Seek on the running clock, hold the hour and verify the actual lamp gate.
            GameServices.Clock.SeekTo((1.0 + 22.0 / 24.0) * GameServices.Config.SecondsPerDay);
            for (int i = 0; i < 12; i++) yield return null;
            GameServices.Clock.TimeScale = 0;
            for (int i = 0; i < 6; i++) yield return null;
            Assert.True(WharfNightStage.LampsAreGatedOn(Shader.GetGlobalColor("_DayNightTint")));
            Assert.AreEqual(22f, GameServices.Clock.HourOfDay, 0.1f);
            for (int i = 0; i < 42; i++)
            {
                _boat.SetControl(1f, 0f);
                yield return Shot("home");
                if (_body.position.x <= berth.x) break;
            }
            _boat.Stop();
            var ring = _boat.GetComponent<BoatCleats>().Published[0];
            Assert.True(MooringCleats.TryFindNearestNow(ladder, CleatSide.Shore, _boat.Hull.LengthMeters, out var shoreRing));
            Debug.Log($"[punt] berth {berth}, actual {_body.position}, shore {shoreRing.WorldPosition}");
            Assert.Less(Vector2.Distance(berth, _body.position), _boat.Hull.PainterLengthMeters);
            Assert.True(line.MakeFast(ring, shoreRing, _boat.Hull.PainterLengthMeters));
            yield return Shot("berthed");
            // The persistent player boat outlives this stage's shore cleats.
            Assert.True(line.CastOff());
        }
    }
}
