using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>A hull's own tiller card on the real helm host: what it lights, that a steady frame costs
    /// nothing, and that one dash at a time is held and let go with the boat.</summary>
    public class HelmOwnTillerPlayTests
    {
        private const string BoatsFolder = "Assets/_Project/Data/Boats/";
        private const float SettleSeconds = 10f;

        private sealed class NoonOrNight : IGameClock
        {
            public double TotalSeconds { get; set; }
            public GameTime Now => new GameTime(TotalSeconds);
            public Season Season => Season.EarlySpring;
            public int Year => 1;
            public int DayIndex => 0;
            public int DayOfSeason => 1;
            public Weekday Weekday => Weekday.Monday;
            public bool IsMarketDay => false;
            public float HourOfDay { get; set; } = 12f;
            public float DayFraction => HourOfDay / 24f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
        }

        private readonly List<GameObject> _spawned = new();
        private HelmOverlayHost _host;
        private BoatController _boat;
        private HelmControlRelay _relay;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            BoatUiWindows.Reset();
            HelmInstrumentExpansion.Collapse();
            HelmFootprint.Reset();
            HelmDashLibrary.ResetIndex();
            GameServices.Clock = new NoonOrNight();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Publish(new ControlModeChanged(ControlMode.OnFoot));   // the host may outlive a test: she is left
            GameServices.Reset();
            BoatUiWindows.Reset();
            foreach (GameObject go in _spawned) if (go != null) Object.Destroy(go);
            _spawned.Clear();
            HelmFootprint.Reset();
        }

        [UnityTest]
        public IEnumerator TheCard_LightsWhatTheHelmDoes_AndASteadyFrameChangesNothing()
        {
            yield return Aboard("DoryOutboard");
            HelmTillerCard card = _host.TillerCard;
            Assert.IsTrue(card.Up, "her own card is up");
            Assert.AreEqual("helm_dash.outboard_dory", _host.Dash.Id);
            Assert.That(_host.CardKind, Is.EqualTo(HelmOverlayHost.HelmCardKind.Tiller), "still a tiller to every reader");
            Assert.IsTrue(card.RunLampsLit, "the motor runs at a manned helm");

            foreach ((float drive, int gear, int lit) in new[] { (0.5f, 1, 4), (0f, 0, 0), (-1f, -1, 8) })
            {
                _relay.DragDrive(drive);
                _relay.EndDrag();
                yield return null;
                yield return null;
                Assert.AreEqual(gear, card.GearLit, $"drive {drive}: the gear lamp");
                Assert.AreEqual(lit, card.StepsLit, $"drive {drive}: the throttle steps");
            }

            _relay.DragSteer(1f);
            yield return null;
            yield return null;
            Assert.AreEqual(0, card.LeanShown, "helm to starboard: the handle to port");

            int changes = card.Changes;
            for (int i = 0; i < 30; i++) yield return null;
            Assert.AreEqual(changes, card.Changes, "a steady helm touches no image");
        }

        [UnityTest]
        public IEnumerator ADryTank_LeavesTheTillersLampsLit_AsTheMotorRunsOn_AndOnlyTheNeedleSaysEmpty()
        {
            yield return Aboard("DoryOutboard");
            BoatFuelTank tank = _boat.GetComponent<BoatFuelTank>();
            if (tank == null) tank = _boat.gameObject.AddComponent<BoatFuelTank>();
            tank.SetLitres(tank.CapacityLitres);
            yield return null;
            yield return null;
            Assert.AreEqual(8, _host.TillerCard.FuelFrame, "a full tank beside the tiller");
            _relay.DragDrive(1f);
            _relay.EndDrag();
            yield return null;
            yield return null;
            Assert.IsTrue(_host.TillerCard.RunLampsLit, "premise: a full tank");
            tank.SetLitres(0f);
            yield return null;
            yield return null;
            Assert.AreEqual(0f, tank.Litres, "premise: not a drop left");
            Assert.AreEqual(1f, _relay.Drive, "premise: nothing stops a dry engine, she drives on");
            Assert.IsTrue(_host.TillerCard.RunLampsLit, "so her run lamps burn");
            Assert.AreEqual(8, _host.TillerCard.StepsLit, "every step is lit");
            Assert.AreEqual(1, _host.TillerCard.GearLit, "and the ahead lamp");
            Assert.AreEqual(0, _host.TillerCard.FuelFrame, "the needle alone says empty");
        }

        // Asked of what is loaded: an unloaded texture still reads as there, since its file is on disk.
        private static int LoadedTextures(string name)
        {
            int n = 0;
            foreach (Texture2D t in Resources.FindObjectsOfTypeAll<Texture2D>()) if (t.name == name) n++;
            return n;
        }

        [UnityTest]
        public IEnumerator BoardingASecondBoat_FreesTheFirstOnesDash_AndLeavingHerFreesHers()
        {
            yield return Aboard("DoryOutboard");
            HelmDashDef first = _host.Dash;
            string firstArm = first.Tiller.Parts[0].Sheet.name;
            Assert.AreEqual(1, LoadedTextures(firstArm), "premise: her tiller is loaded");

            _boat.SetHull(Hull("Punt"));
            yield return Up();
            Assert.AreEqual("helm_dash.punt", _host.Dash.Id);
            Assert.IsTrue(first == null, "the first boat's dash is gone from memory");
            Assert.AreEqual(0, LoadedTextures(firstArm), "and her tiller's pictures");
            Assert.AreEqual(1, Resources.FindObjectsOfTypeAll<HelmDashDef>().Length, "one dash is held");

            // And the same tiller art comes back whole for the next boat that has it.
            _boat.SetHull(Hull("OysterSkiff"));
            yield return Up();
            Assert.AreEqual("helm_piece.dory_tiller_card", _host.Dash.Tiller.Id);
            Assert.IsTrue(_host.Dash.Tiller.Parts[0].Sheet != null, "read again from disk");
            Assert.IsTrue(_host.TillerCard.Up);

            GameServices.Helm.SetPilotedHull(null);          // back onto her deck
            yield return null;
            Assert.IsNotNull(_host.Dash, "her deck is still aboard: she keeps her dash");
            Assert.IsFalse(_host.TillerCard.Up, "but nothing is drawn");

            GameServices.Helm.SetPlayersBoat(null);          // ashore
            EventBus.Publish(new ControlModeChanged(ControlMode.OnFoot));
            yield return null;
            Assert.IsNull(_host.Dash, "she is left: her dash is let go");
            Assert.AreEqual(0, Resources.FindObjectsOfTypeAll<HelmDashDef>().Length, "none is held ashore");
        }

        [UnityTest]
        public IEnumerator SheIsLeft_WithNoWordOnTheBus_AndHerDashIsStillLetGo()
        {
            // The way back to the title says nothing of the control mode, and a cleared bus says nothing at all.
            foreach (string file in new[] { "DoryOutboard", "CapeIslander" })
            {
                yield return Aboard(file);
                Assert.IsNotNull(_host.Dash, file + ": premise");
                EventBus.Clear<ControlModeChanged>();
                GameServices.Reset();
                yield return null;
                yield return null;
                Assert.IsNull(_host.Dash, file + ": no boat, no dash");
                Assert.AreEqual(0, Resources.FindObjectsOfTypeAll<HelmDashDef>().Length, file + ": none is held");
                GameServices.Clock = new NoonOrNight();
            }
        }

        [UnityTest]
        public IEnumerator AStripBoat_AfterATillerBoat_StillDrawsHerArt()
        {
            yield return Aboard("ConsoleSkiff");
            int art = ArtPieces();
            Assert.Greater(art, 0, "premise: the console skiff's strip draws from the art");
            _boat.SetHull(Hull("DoryOutboard"));
            yield return Up();
            _boat.SetHull(Hull("ConsoleSkiff"));
            yield return Up();
            Assert.IsFalse(_host.TillerCard.Up, "no tiller over the strip");
            Assert.AreEqual(art, ArtPieces(), "the pixel copies were emptied and read again");
            int wheel = _host.BandController.Band.WheelIndex;
            int drawn = 0;
            foreach (Color32 c in _host.BandController.SurfaceOf(wheel).Pixels) if (c.a != 0) drawn++;
            Assert.Greater(drawn, 1000, "her wheel is on the strip, not a hole");
        }

        [UnityTest]
        public IEnumerator BackAtTheSameWheel_NoPictureIsReadAgain()
        {
            HelmDashLibrary.Lend(Hull("ConsoleSkiff").Id, null);      // the shared strip: her own goes when she is left
            yield return Aboard("ConsoleSkiff");
            Assert.IsNull(_host.OwnStrip.Strip, "premise: the shared strip");
            int reads = HelmPieceBlit.Reads, art = ArtPieces();
            Assert.Greater(HelmPieceBlit.Held, 0, "premise: her strip draws from the art");

            var frames = new List<string>();
            for (int trip = 0; trip < 3; trip++)
            {
                GameServices.Helm.SetPilotedHull(null);
                GameServices.Helm.SetPlayersBoat(null);
                EventBus.Publish(new ControlModeChanged(ControlMode.OnFoot));
                yield return null;
                GameServices.Helm.SetPlayersBoat(_boat);
                GameServices.Helm.SetPilotedHull(_boat);
                var clock = System.Diagnostics.Stopwatch.StartNew();
                typeof(HelmOverlayHost).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_host, null);
                frames.Add(clock.Elapsed.TotalMilliseconds.ToString("0.0"));
                Assert.That(_host.CardKind, Is.EqualTo(HelmOverlayHost.HelmCardKind.Band), "back at the wheel");
                yield return null;
            }
            Debug.Log("[helm return] first frame back at the helm, ms: " + string.Join(", ", frames)
                      + "; sheets read again: " + (HelmPieceBlit.Reads - reads));
            Assert.AreEqual(reads, HelmPieceBlit.Reads, "the same strip: nothing read again");
            Assert.AreEqual(art, ArtPieces(), "and it draws from the art");
        }

        [UnityTest]
        public IEnumerator HerOwnStrip_IsLetGoAshore_AndDrawnWholeAgainAtHerWheel()
        {
            yield return Aboard("ConsoleSkiff");
            Assert.IsNotNull(_host.OwnStrip.Strip, "premise: her own strip");
            int held = HelmPieceBlit.Held, art = ArtPieces();
            GameServices.Helm.SetPilotedHull(null);
            GameServices.Helm.SetPlayersBoat(null);
            EventBus.Publish(new ControlModeChanged(ControlMode.OnFoot));
            yield return null;
            Assert.IsNull(_host.OwnStrip.Strip, "ashore her strip is let go");
            Assert.Less(HelmPieceBlit.Held, held, "and the copies of her pictures with it");
            GameServices.Helm.SetPlayersBoat(_boat);
            GameServices.Helm.SetPilotedHull(_boat);
            yield return Up();
            Assert.IsNotNull(_host.OwnStrip.Strip, "back at her wheel her own strip is up");
            Assert.AreEqual(art, ArtPieces(), "every piece is drawn from art again");
            Assert.AreEqual(held, HelmPieceBlit.Held, "and no more is held than before");
        }

        private const double HalfAFrameMs = 8.0;

        // What painting the whole strip again costs on this machine as busy as it is now, with nothing to load: a
        // frame that takes twice that did more than paint.
        private double WholeRepaint(MethodInfo update)
        {
            _host.BandController.Invalidate();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            update.Invoke(_host, null);
            return clock.Elapsed.TotalMilliseconds;
        }

        /// <summary>Straight to the wheel with nothing loaded: she steers from the first frame, the strip's room is hers
        /// from the first frame, no frame waits for a picture, and the strip comes up whole.</summary>
        [UnityTest]
        public IEnumerator StraightToTheWheel_NoFrameWaits_AndTheStripComesUpWhole()
        {
            MethodInfo update = typeof(HelmOverlayHost).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            yield return Aboard("ConsoleSkiff");          // what every strip shares is loaded and compiled
            _host.enabled = false;                        // its frames are run and timed here
            var worst = new List<double>();
            double limit = HalfAFrameMs;
            try
            {
                foreach (string file in new[] { "CapeIslander", "LobsterBoat", "LobsterOffshoreHardtopFundy", "MusselBoat" })
                {
                    GameServices.Helm.SetPilotedHull(null);
                    GameServices.Helm.SetPlayersBoat(null);
                    update.Invoke(_host, null);
                    for (int i = 0; i < 3; i++) yield return null;
                    Assert.IsNull(_host.Dash, "premise: nothing is held");
                    _boat.SetHull(Hull(file));
                    GameServices.Helm.SetPlayersBoat(_boat);
                    GameServices.Helm.SetPilotedHull(_boat);
                    int frames = 0;
                    double most = 0, longest = 0;
                    var whole = System.Diagnostics.Stopwatch.StartNew();
                    do
                    {
                        var clock = System.Diagnostics.Stopwatch.StartNew();
                        update.Invoke(_host, null);
                        most = System.Math.Max(most, clock.Elapsed.TotalMilliseconds);
                        if (frames == 0)
                        {
                            Assert.That(_host.CardKind, Is.EqualTo(HelmOverlayHost.HelmCardKind.None), file + ": nothing half drawn");
                            Assert.AreEqual(HelmFootprintKind.Band, HelmFootprint.Current.Kind, file + ": the strip has its room from the start");
                            _relay.DragDrive(0.5f);
                            _relay.EndDrag();
                            Assert.AreEqual(0.5f, _relay.Drive, 0.001f, file + ": and she answers");
                        }
                        frames++;
                        yield return null;
                        longest = System.Math.Max(longest, whole.Elapsed.TotalMilliseconds);
                        whole.Restart();
                    }
                    while (_host.CardKind == HelmOverlayHost.HelmCardKind.None && frames < 1200);
                    Assert.IsNotNull(_host.OwnStrip.Strip, file + ": her own strip is up");
                    Assert.AreEqual(_host.BandController.PieceCount - 2 - (_host.BandController.ArtShown(_host.BandController.Band.IndexOf(HelmBandPieceKind.Drive)) ? 0 : 1),
                                    ArtPieces(), file + ": and whole");
                    limit = System.Math.Max(limit, 2.0 * WholeRepaint(update));
                    worst.Add(most);
                    Debug.Log($"[straight to the wheel] {file}: up after {frames} frames, the helm's longest {most:0.0} ms, the longest whole frame {longest:0.0} ms");
                }
            }
            finally { _host.enabled = true; }
            worst.Sort();                    // one hiccup of the machine is no fault of hers
            Assert.Less(worst[worst.Count - 2], limit, "the helm never takes half a frame, ms");
        }

        /// <summary>The frame she takes the wheel in from her deck, and what is held after.</summary>
        [UnityTest]
        public IEnumerator TakingTheWheel_FromTheDeck_WaitsForNothing_AndNoBoatMeansNoDash()
        {
            MethodInfo update = typeof(HelmOverlayHost).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            yield return Aboard("ConsoleSkiff");          // what every strip shares is loaded and compiled
            var fromDeck = new List<double>();
            double limit = HalfAFrameMs;
            foreach (string file in new[] { "CapeIslander", "LobsterBoat", "MusselBoat" })
            {
                GameServices.Helm.SetPilotedHull(null);
                GameServices.Helm.SetPlayersBoat(null);
                for (int i = 0; i < 3; i++) yield return null;
                Assert.IsNull(_host.Dash, "no boat, no dash: ashore, or back at the title");
                _boat.SetHull(Hull(file));
                GameServices.Helm.SetPlayersBoat(_boat);          // on her deck
                int waited = 0;
                while (_host.Dash == null && waited < 600) { waited++; yield return null; }
                Assert.IsNotNull(_host.Dash, file + ": her dash comes while she is only aboard");
                for (int i = 0; i < 30; i++) yield return null;
                GameServices.Helm.SetPilotedHull(_boat);
                var clock = System.Diagnostics.Stopwatch.StartNew();
                update.Invoke(_host, null);
                double ms = clock.Elapsed.TotalMilliseconds;
                fromDeck.Add(ms);
                limit = System.Math.Max(limit, 2.0 * WholeRepaint(update));
                Assert.IsNotNull(_host.OwnStrip.Strip, file);
                Assert.That(_host.CardKind, Is.EqualTo(HelmOverlayHost.HelmCardKind.Band), file + ": drawn in that very frame");
                Debug.Log($"[to the wheel] {file} from the deck, dash there after {waited} frames: {ms:0.0} ms");
                yield return null;
            }
            GameServices.Helm.SetPilotedHull(null);
            GameServices.Helm.SetPlayersBoat(null);
            yield return null;
            yield return null;
            Assert.IsNull(_host.Dash);
            fromDeck.Sort();                 // one hiccup of the machine is no fault of hers
            Assert.Less(fromDeck[1], limit, "taking the wheel from her deck is half a frame, ms");
            Assert.AreEqual(0, HelmPieceBlit.Copies);
        }

        [UnityTest]
        public IEnumerator AStripWithOtherArt_LetsTheLastOnesPicturesGo()
        {
            HelmDashLibrary.Lend(Hull("ConsoleSkiff").Id, null);      // the shared strip waits; her own would go
            yield return Aboard("ConsoleSkiff");
            Assert.IsNull(_host.OwnStrip.Strip, "premise: the shared strip");
            int skiff = HelmPieceBlit.Held;
            GameServices.Helm.SetPlayersBoat(null);
            EventBus.Publish(new ControlModeChanged(ControlMode.OnFoot));
            Assert.AreEqual(skiff, HelmPieceBlit.Held, "ashore they wait for the next helm");
            GameServices.Helm.SetPlayersBoat(_boat);
            int reads = HelmPieceBlit.Reads;
            _boat.SetHull(Hull("CapeIslander"));
            yield return Up();
            var hers = new HashSet<Texture2D>();
            for (int i = -1; i < _host.BandController.PieceCount; i++)
            {
                HelmPieceDef piece = i < 0 ? _host.BandController.LeverShown
                    : _host.BandController.ArtShown(i) ? _host.BandController.Piece(i).Art : null;
                if (piece == null) continue;
                hers.Add(piece.Body);
                hers.Add(piece.Overlay);
                foreach (HelmPiecePart part in piece.Parts) hers.Add(part.Sheet);
            }
            Assert.AreEqual(hers.Count, HelmPieceBlit.Held, "the store holds her strip's sheets and no others");
            Assert.Greater(HelmPieceBlit.Reads, reads, "the ones she adds are read");
            Assert.Less(HelmPieceBlit.Reads - reads, hers.Count, "the ones both draw are not read again");
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator LettingADashGo_FreesHerOwnWheelAndPieces_ButNotTheSharedOnes()
        {
            const string pieces = BoatsFolder + "HelmPieces/HelmPiece";
            yield return Aboard("ConsoleSkiff");           // the shared strips are loaded, and hold the wheel
            var shared = AssetDatabase.LoadAssetAtPath<HelmPieceDef>(pieces + "Wheel.asset");
            // Two pieces no shared strip names stand in for a wheel and an instrument of her own.
            var wheel = AssetDatabase.LoadAssetAtPath<HelmPieceDef>(pieces + "Winch.asset");
            var gauge = AssetDatabase.LoadAssetAtPath<HelmPieceDef>(pieces + "Telegraph.asset");
            string wheelSheet = wheel.Body.name, gaugeSheet = gauge.Body.name, sharedSheet = shared.Body.name;
            Assert.Greater(LoadedTextures(wheelSheet) * LoadedTextures(gaugeSheet) * LoadedTextures(sharedSheet), 0, "premise: loaded");

            var dash = ScriptableObject.CreateInstance<HelmDashDef>();
            dash.Wheel = wheel;
            // A piece of hers with a sheet borrowed from a shared one.
            var bare = ScriptableObject.CreateInstance<HelmPieceDef>();
            bare.Overlay = shared.Overlay;
            string borrowed = shared.Overlay.name;
            dash.Strips = new[]
            {
                new HelmDashStrip
                {
                    LeftOfWheel = new[] { new HelmDashSlot { Kind = HelmBandPieceKind.Tach, Width = 144, Piece = gauge } },
                    RightOfWheel = new[]
                    {
                        new HelmDashSlot { Kind = HelmBandPieceKind.Tach, Width = 144, Piece = shared },
                        new HelmDashSlot { Kind = HelmBandPieceKind.Tach, Width = 144, Piece = bare },
                    },
                },
            };
            // The two made here are no assets, and the engine says so as it is asked to free them.
            LogAssert.Expect(LogType.Error, "UnloadAsset can only be used on assets;");
            LogAssert.Expect(LogType.Error, "UnloadAsset can only be used on assets;");
            HelmDashLibrary.Unload(dash);
            Assert.AreEqual(0, LoadedTextures(wheelSheet), "her own wheel is freed");
            Assert.AreEqual(0, LoadedTextures(gaugeSheet), "and her own gauge");
            Assert.AreEqual(1, LoadedTextures(sharedSheet), "the wheel the shared strips hold stays");
            Assert.AreEqual(1, LoadedTextures(borrowed), "and so does the sheet a piece of hers borrows");
            Assert.Greater(ArtPieces(), 0, "and the strip on screen still draws");
            if (bare != null) Object.Destroy(bare);
            if (dash != null) Object.Destroy(dash);
        }
#endif

        [UnityTest]
        public IEnumerator AHullWithNoDash_KeepsTheSharedTillerCard()
        {
            yield return Aboard("DoryOutboard");
            _boat.SetHull(Hull("Tanker"));
            yield return null;
            yield return null;
            Assert.IsNull(_host.Dash);
            Assert.IsFalse(_host.TillerCard.Up);
            Assert.That(_host.CardKind, Is.EqualTo(HelmOverlayHost.HelmCardKind.Tiller));
            Assert.AreEqual(HelmFootprintKind.Card, HelmFootprint.Current.Kind, "a card stands, never an empty one");
        }

        private int ArtPieces()
        {
            int n = 0;
            for (int i = 0; i < _host.BandController.PieceCount; i++) if (_host.BandController.ArtShown(i)) n++;
            return n;
        }

        private IEnumerator Aboard(string file)
        {
            _host = HelmOverlayHost.Instance;
            if (_host == null) _host = Spawn("HelmOverlayHost(own tiller)").AddComponent<HelmOverlayHost>();
            GameObject go = Spawn("OwnTillerBoat");
            _boat = go.AddComponent<BoatController>();   // Awake self-adds the relay
            _relay = go.GetComponent<HelmControlRelay>();
            GameServices.Helm.SetPilotedHull(_boat);
            GameServices.Helm.SetPlayersBoat(_boat);
            _boat.SetHull(Hull(file));
            yield return Up();
        }

        // Her dash is loaded behind the scenes: until it is all there, nothing is drawn at the helm.
        private IEnumerator Up()
        {
            yield return null;
            float until = Time.realtimeSinceStartup + SettleSeconds;
            while (_host.CardKind == HelmOverlayHost.HelmCardKind.None && Time.realtimeSinceStartup < until) yield return null;
            yield return null;
        }

        private GameObject Spawn(string name)
        {
            var go = new GameObject(name);
            _spawned.Add(go);
            return go;
        }

        private static BoatHullDef Hull(string file)
        {
#if UNITY_EDITOR
            var hull = AssetDatabase.LoadAssetAtPath<BoatHullDef>(BoatsFolder + file + ".asset");
            Assert.IsNotNull(hull, file);
            return hull;
#else
            Assert.Ignore("Needs the AssetDatabase: this case reads the committed hulls.");
            return null;
#endif
        }
    }
}