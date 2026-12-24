using System.Collections;
using System.Collections.Generic;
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
        private const float SettleSeconds = 1f;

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
        public IEnumerator ADryTank_PutsTheTillersLampsOut()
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
            Assert.IsFalse(_host.TillerCard.RunLampsLit, "dry: the motor is dead");
            Assert.AreEqual(0, _host.TillerCard.StepsLit, "and no step is lit");
            Assert.IsNull(_host.TillerCard.GearLit, "nor a gear lamp");
            Assert.AreEqual(0, _host.TillerCard.FuelFrame, "the needle on empty");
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
            yield return null;
            yield return null;
            Assert.AreEqual("helm_dash.punt", _host.Dash.Id);
            Assert.IsTrue(first == null, "the first boat's dash is gone from memory");
            Assert.AreEqual(0, LoadedTextures(firstArm), "and her tiller's pictures");
            Assert.AreEqual(1, Resources.FindObjectsOfTypeAll<HelmDashDef>().Length, "one dash is held");

            // And the same tiller art comes back whole for the next boat that has it.
            _boat.SetHull(Hull("OysterSkiff"));
            yield return null;
            yield return null;
            Assert.AreEqual("helm_piece.dory_tiller", _host.Dash.Tiller.Id);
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
        public IEnumerator AStripBoat_AfterATillerBoat_StillDrawsHerArt()
        {
            yield return Aboard("ConsoleSkiff");
            int art = ArtPieces();
            Assert.Greater(art, 0, "premise: the console skiff's strip draws from the art");
            _boat.SetHull(Hull("DoryOutboard"));
            yield return null;
            yield return null;
            _boat.SetHull(Hull("ConsoleSkiff"));
            yield return null;
            yield return null;
            Assert.IsFalse(_host.TillerCard.Up, "no tiller over the strip");
            Assert.AreEqual(art, ArtPieces(), "the pixel copies were emptied and read again");
            int wheel = _host.BandController.Band.WheelIndex;
            int drawn = 0;
            foreach (Color32 c in _host.BandController.SurfaceOf(wheel).Pixels) if (c.a != 0) drawn++;
            Assert.Greater(drawn, 1000, "her wheel is on the strip, not a hole");
        }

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
            yield return null;
            yield return null;
            float until = Time.realtimeSinceStartup + SettleSeconds;
            while (_host.CardKind == HelmOverlayHost.HelmCardKind.None && Time.realtimeSinceStartup < until) yield return null;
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