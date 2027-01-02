using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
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
        private const double WholeFrameMs = 16.0;

        // How busy the machine is, told by a sum that is none of the helm's code: always the same sum, timed on the
        // spot, against the time it takes here when nothing else runs. A slower helm cannot loosen its own test. The
        // sum goes over more numbers than the processor keeps at hand, because the memory is what a busy machine is short of.
        private const int SumNumbers = 1 << 20;
        private const double QuietSumMs = 0.70;
        private static readonly int[] _from = new int[SumNumbers], _to = new int[SumNumbers];

        private static double SumMs()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < SumNumbers; i++) _to[i] = _from[i] + i;
            return clock.Elapsed.TotalMilliseconds;
        }

        /// <summary>Half a frame; on a busy machine as much more as the sum took longer, and never a whole frame.</summary>
        private static double Allowed(double sumMs) =>
            System.Math.Min(WholeFrameMs, HalfAFrameMs * System.Math.Max(1.0, sumMs / QuietSumMs));

        // While she loads, or as he takes the wheel, no whole frame of the game may last longer than this: one missed
        // frame at sixty a second.
        private const double OneMissedFrameMs = 34.0;

        // One frame of the helm, timed: the most of its allowance that any frame took so far, and the longest of all.
        // Straight to the wheel both may be tried again (see StraightGo); ready ahead only the allowance.
        private struct Longest { public double Ms, Allowed, Sum, Most; public int Sweeps; public bool Over => Ms > Allowed; }

        // Her helm is ready before he takes the wheel, so next to nothing is left to do then: no second try here.
        private static void StaysUnderAFrame(Longest most, string file) =>
            Assert.Less(most.Most, WholeFrameMs, $"{file}: the helm took {most.Most:0.0} ms of one frame ({most.Sweeps} memory sweeps in it)");

        // What the engine spends in a frame on putting loaded pictures in place, whoever asked for them.
        private const string PuttingInPlace = "Loading.UpdatePreloading";
        // And what this thread waits while the loader opens files: any script that asks after a missing object waits so.
        // In the editor each of her pictures is a file of its own and the first time that can be 80 to 150 ms; in a
        // built game they lie together in one file that is open already, and the wait measured there, in a development
        // build over eight boats, was under 1 ms. So it is told here by itself, and is not held against her.
        private const string WaitingForFiles = "Loading.LockPersistentManager";
        private const int FramesWithoutHer = 20;
        private const int FramesToBeReady = 60;      // from her dash's coming: room, places, screens, paint, a picture each

        // Ready before he takes the wheel, her dash is there in that very frame.
        private const int MostFramesToShow = 1;

        // One go straight to a boat's wheel. Every limit on it, the whole frame too, is judged the same way: over one of
        // them she goes again, from her pictures on disk, and the last go counts as it is. A hiccup of the machine
        // passes, a slow helm fails every time.
        private struct StraightGo
        {
            public Longest Helm;
            public double WholeFrame;
            public bool Passes => !Helm.Over && Helm.Most < WholeFrameMs && WholeFrame <= OneMissedFrameMs;
            public bool GoAgain(int tries) => !Passes && tries < MostTries;
        }

        private Longest _wheel;
        private int _shownAfter;
        private double _wholeFrame;

        // Every frame from the one the wheel is taken in to the one after her strip is up, timed; and in each no more
        // pictures sent than the setting allows.
        private IEnumerator TakeTheWheel(MethodInfo update, string file)
        {
            _wheel = default;
            _shownAfter = 0;
            _host.enabled = false;                 // its frames are run here, one each
            GameServices.Helm.SetPilotedHull(_boat);
            try
            {
                int most = GameServices.HelmOverlay.PicturesSentAFrame;
                Assert.Greater(most, 0, "premise: the setting is on");
                bool up = false, after = false;
                _wholeFrame = 0;
                while (!after && _shownAfter < MostFramesToShow)
                {
                    after = up;
                    int sent = _host.BandController.UploadCount;
                    _wheel = Timed(update, _wheel);
                    Assert.LessOrEqual(_host.BandController.UploadCount - sent, most, file + ": pictures sent in one frame");
                    Assert.AreEqual(HelmFootprintKind.Band, HelmFootprint.Current.Kind, file + ": the strip has its room from the start");
                    up = _host.CardKind == HelmOverlayHost.HelmCardKind.Band;
                    if (!up) _shownAfter++;
                    var whole = System.Diagnostics.Stopwatch.StartNew();
                    yield return null;
                    _wholeFrame = System.Math.Max(_wholeFrame, whole.Elapsed.TotalMilliseconds);
                }
                _shownAfter++;
            }
            finally { _host.enabled = true; }
            Assert.That(_host.CardKind, Is.EqualTo(HelmOverlayHost.HelmCardKind.Band), $"{file}: up in {MostFramesToShow} frame(s)");
            StaysUnderAFrame(_wheel, file);
        }

        private static Unity.Profiling.ProfilerRecorder Counting(string marker, Unity.Profiling.ProfilerRecorderOptions also)
        {
            var all = new List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>();
            Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(all);
            foreach (var one in all)
                if (Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(one).Name == marker)
                    return new Unity.Profiling.ProfilerRecorder(one, 1, also
                        | Unity.Profiling.ProfilerRecorderOptions.SumAllSamplesInFrame
                        | Unity.Profiling.ProfilerRecorderOptions.WrapAroundWhenCapacityReached
                        | Unity.Profiling.ProfilerRecorderOptions.StartImmediately);
            Assert.Fail("premise: the engine still counts " + marker);
            return default;
        }

        private const int MostTries = 3;
        private static int Tries(List<string> boats, string file) => boats.FindAll(b => b == file).Count;

        // What she takes of the frames while he walks up. A memory sweep stops the whole game and is counted against
        // whoever is at work then, so a frame with one in it is kept apart: if that one alone is too long, the walk is
        // measured again. Her own frames get no second chance, and the last try is judged, sweep or no sweep.
        private struct WalkUp
        {
            public double Hers, Swept;
            public double Most => System.Math.Max(Hers, Swept);
            public void Frame(double ms, int sweeps)
            {
                if (sweeps == 0) Hers = System.Math.Max(Hers, ms);
                else Swept = System.Math.Max(Swept, ms);
            }
            public bool MeasureAgain(int tries) => Hers < OneMissedFrameMs && Swept >= OneMissedFrameMs && tries < MostTries;
            public bool Passes => Most < OneMissedFrameMs;
        }

        [Test]
        public void AWalkUp_IsMeasuredAgainOnlyForAMemorySweep_AndOnlySoOften()
        {
            WalkUp Of(params (double ms, int sweeps)[] frames)
            {
                WalkUp walk = default;
                foreach ((double ms, int sweeps) in frames) walk.Frame(ms, sweeps);
                return walk;
            }
            const double quick = OneMissedFrameMs * 0.1, slow = OneMissedFrameMs + 1;

            WalkUp fine = Of((quick, 0), (quick, 1));
            Assert.IsTrue(fine.Passes);
            Assert.IsFalse(fine.MeasureAgain(1), "a sweep that did no harm is no reason");

            WalkUp swept = Of((quick, 0), (slow, 1), (quick, 0));
            Assert.IsFalse(swept.Passes, "and it is never let through as it is");
            for (int tries = 1; tries < MostTries; tries++) Assert.IsTrue(swept.MeasureAgain(tries));
            Assert.IsFalse(swept.MeasureAgain(MostTries), "the last try is judged");

            WalkUp heavy = Of((slow, 0));
            Assert.IsFalse(heavy.Passes);
            Assert.IsFalse(heavy.MeasureAgain(1), "her own slow frame fails the first time");

            WalkUp both = Of((slow, 1), (slow, 0));
            Assert.IsFalse(both.MeasureAgain(1), "a sweep elsewhere does not excuse it");
        }

        // How long the next timed frame is made to last at least; 0 = as long as it takes.
        private double _holdUpMs;

        private Longest Timed(MethodInfo update, Longest most)
        {
            double sum = SumMs(), allowed = Allowed(sum);        // before her own work, which it must not feel
            int sweeps = System.GC.CollectionCount(0);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            update.Invoke(_host, null);
            while (clock.Elapsed.TotalMilliseconds < _holdUpMs) { }      // a slow helm, made by the two tests of the measure
            _holdUpMs = 0;
            double ms = clock.Elapsed.TotalMilliseconds;
            if (ms > most.Most) { most.Most = ms; most.Sweeps = System.GC.CollectionCount(0) - sweeps; }
            if (most.Allowed > 0 && ms / allowed <= most.Ms / most.Allowed) return most;
            most.Ms = ms;
            most.Allowed = allowed;
            most.Sum = sum;
            return most;
        }

        [Test]
        public void TheAllowance_IsHalfAFrame_StretchedOnlyByABusyMachine_AndNeverAWholeFrame()
        {
            Assert.AreEqual(HalfAFrameMs, Allowed(QuietSumMs * 0.5), 1e-9, "a faster machine gets no less");
            Assert.AreEqual(HalfAFrameMs, Allowed(QuietSumMs), 1e-9);
            Assert.AreEqual(HalfAFrameMs * 1.5, Allowed(QuietSumMs * 1.5), 1e-9);
            Assert.AreEqual(WholeFrameMs, Allowed(QuietSumMs * 50), 1e-9, "the hard top");
        }

        private int PicturesUp()
        {
            int up = 0;
            foreach (UnityEngine.UI.RawImage image in _host.GetComponentsInChildren<UnityEngine.UI.RawImage>())
                if (image.isActiveAndEnabled && image.texture != null) up++;
            return up;
        }

        /// <summary>Straight to the wheel with nothing loaded: she steers from the first frame, the strip's room is hers
        /// from the first frame with the plain strip in it, no frame waits for a picture, and her own comes up whole.</summary>
        [UnityTest]
        public IEnumerator StraightToTheWheel_NoFrameWaits_AndTheStripComesUpWhole()
        {
            yield return Aboard("ConsoleSkiff");          // what every strip shares is loaded and compiled
            var last = new Dictionary<string, StraightGo>();
            string[] boats = { "CapeIslander", "LobsterBoat", "LobsterOffshoreHardtopFundy", "MusselBoat" };
            yield return GoStraight(boats, last);
            foreach (string file in boats)
            {
                StraightGo go = last[file];
                StaysUnderAFrame(go.Helm, file + ", each time");
                Assert.IsFalse(go.Helm.Over, $"{file}: the helm took {go.Helm.Ms:0.0} ms of a frame, each time over her {go.Helm.Allowed:0.0} ms");
                Assert.LessOrEqual(go.WholeFrame, OneMissedFrameMs, file + ": the longest whole frame, each time");
            }
        }

        [UnityTest]
        public IEnumerator StraightToTheWheel_AHelmSlowEveryTime_Fails()
        {
            yield return Aboard("ConsoleSkiff");
            var last = new Dictionary<string, StraightGo>();
            int goes = 0;
            yield return GoStraight(new[] { "CapeIslander" }, last, tries => { goes = tries; return WholeFrameMs + 1; });
            Assert.AreEqual(MostTries, goes, "she gets every try there is");
            Assert.IsFalse(last["CapeIslander"].Passes, "and is not let through on the last");
            Assert.GreaterOrEqual(last["CapeIslander"].Helm.Most, WholeFrameMs, "for the whole frame she took");
        }

        [UnityTest]
        public IEnumerator StraightToTheWheel_OneSlowFrame_Passes()
        {
            yield return Aboard("ConsoleSkiff");
            var last = new Dictionary<string, StraightGo>();
            int goes = 0;
            yield return GoStraight(new[] { "CapeIslander" }, last, tries => { goes = tries; return tries == 1 ? WholeFrameMs + 1 : 0; });
            Assert.Greater(goes, 1, "the slow frame is seen, and she goes again");
            Assert.IsTrue(last["CapeIslander"].Passes, "and then passes");
        }

        [Test]
        public void AGoStraightToTheWheel_IsTriedAgainOverAnyLimit_AndTheLastIsJudged()
        {
            StraightGo Of(double ms, double whole) => new StraightGo
            {
                Helm = new Longest { Ms = ms, Most = ms, Allowed = HalfAFrameMs, Sum = QuietSumMs },
                WholeFrame = whole,
            };
            Assert.IsTrue(Of(HalfAFrameMs, OneMissedFrameMs).Passes, "at her limits");
            Assert.IsFalse(Of(HalfAFrameMs, OneMissedFrameMs).GoAgain(1), "and no reason to go again");
            StraightGo[] slow =
            {
                Of(HalfAFrameMs + 0.1, 0),             // over her allowance
                Of(WholeFrameMs, 0),                   // a whole frame
                Of(0, OneMissedFrameMs + 0.1),         // the game held up around her
            };
            foreach (StraightGo go in slow)
            {
                Assert.IsFalse(go.Passes, "never let through as it is");
                for (int tries = 1; tries < MostTries; tries++) Assert.IsTrue(go.GoAgain(tries));
                Assert.IsFalse(go.GoAgain(MostTries), "the last is judged");
            }
        }

        // Each boat in turn straight to her wheel with none of her pictures loaded, again for one over a limit; the last
        // go of each is left in `last`. `holdUp`: how long the first frame of her try (1, 2, ..) is made to last.
        private IEnumerator GoStraight(string[] files, Dictionary<string, StraightGo> last, System.Func<int, double> holdUp = null)
        {
            MethodInfo update = typeof(HelmOverlayHost).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            var boats = new List<string>(files);
            _host.enabled = false;                        // its frames are run and timed here
            using var opening = Counting(WaitingForFiles, Unity.Profiling.ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
            try
            {
                for (int n = 0; n < boats.Count; n++)
                {
                    string file = boats[n];
                    int tries = Tries(boats.GetRange(0, n + 1), file);
                    if (tries > 1)
                    {
                        // From another kind of strip, as the first go was: what only a change of strip costs is paid again.
                        _boat.SetHull(Hull("ConsoleSkiff"));
                        _host.enabled = true;
                        yield return Up();
                        _host.enabled = false;
                    }
                    GameServices.Helm.SetPilotedHull(null);
                    GameServices.Helm.SetPlayersBoat(null);
                    update.Invoke(_host, null);
                    for (int i = 0; i < 3; i++) yield return null;
                    Assert.IsNull(_host.Dash, "premise: nothing is held");
                    _boat.SetHull(Hull(file));
                    GameServices.Helm.SetPlayersBoat(_boat);
                    GameServices.Helm.SetPilotedHull(_boat);
                    int frames = 0, slowest = 0;
                    double longest = 0, waited = 0;
                    Longest most = default;
                    _holdUpMs = holdUp != null ? holdUp(tries) : 0;
                    var whole = System.Diagnostics.Stopwatch.StartNew();
                    do
                    {
                        double before = most.Most;
                        most = Timed(update, most);
                        if (most.Most > before) slowest = frames;
                        bool hers = _host.CardKind == HelmOverlayHost.HelmCardKind.Band;
                        Assert.AreEqual(!hers, _host.StandInShown, $"{file}, frame {frames}: the plain strip stands there till hers does");
                        Assert.AreEqual(hers, _host.OwnStrip.Plates.gameObject.activeInHierarchy, $"{file}, frame {frames}: and never both");
                        Assert.Greater(PicturesUp(), 0, $"{file}, frame {frames}: no hole at the wheel");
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
                        waited = System.Math.Max(waited, opening.LastValue / 1e6);
                        whole.Restart();
                    }
                    while (_host.CardKind == HelmOverlayHost.HelmCardKind.None && frames < 1200);
                    Assert.IsNotNull(_host.OwnStrip.Strip, file + ": her own strip is up");
                    Assert.AreEqual(_host.BandController.PieceCount - 2 - (_host.BandController.ArtShown(_host.BandController.Band.IndexOf(HelmBandPieceKind.Drive)) ? 0 : 1),
                                    ArtPieces(), file + ": and whole");
                    Debug.Log($"[straight to the wheel{(holdUp != null ? ", held up on purpose" : "")}] {file}, try {tries}: up after {frames} frames, the helm's longest {most.Ms:0.0} of {most.Allowed:0.0} ms (sum {most.Sum:0.00} ms), at most {most.Most:0.0} ms in frame {slowest} with {most.Sweeps} memory sweeps in it, the longest whole frame {longest:0.0} ms, waiting for the editor's files {waited:0.0} ms in one frame");
                    var go = new StraightGo { Helm = most, WholeFrame = longest };
                    last[file] = go;
                    if (go.GoAgain(tries))
                    {
                        boats.Add(file);
                        if (holdUp == null)           // the words to look for, to see whether it becomes frequent
                            Debug.Log($"[wheel retry] {file}, try {tries} was over a limit: the helm at most {most.Most:0.0} ms, the longest whole frame {longest:0.0} ms; she goes again");
                    }
                }
            }
            finally { _host.enabled = true; _holdUpMs = 0; }
        }

        /// <summary>The way it goes in play: he comes near her berth, walks up and boards, and by then her helm is there.
        /// It is drawn in the very frame he takes the wheel; one dash is held at a time, and none when he has gone.</summary>
        [UnityTest]
        public IEnumerator NearHerBerth_HerHelmIsMadeReady_AndIsThereAtTheWheel()
        {
            MethodInfo update = typeof(HelmOverlayHost).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            yield return Aboard("ConsoleSkiff");          // what every strip shares is loaded and compiled
            string last = _host.Dash.Id;
            var boats = new List<string> { "CapeIslander", "LobsterBoat", "LobsterOffshoreHardtopFundy", "MusselBoat" };
            for (int n = 0; n < boats.Count; n++)
            {
                string file = boats[n];
                GameServices.Helm.SetPilotedHull(null);
                GameServices.Helm.SetPlayersBoat(null);
                for (int i = 0; i < 3; i++) yield return null;
                Assert.IsNull(_host.Dash, file + ": gone from her, nothing is held");
                _boat.SetHull(Hull(file));

                // The same frames without her dash first: what the boat and the machine take by themselves.
                double without = 0;
                var whole = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < FramesWithoutHer; i++)
                {
                    whole.Restart();
                    yield return null;
                    without = System.Math.Max(without, whole.Elapsed.TotalMilliseconds);
                }

                GameServices.Helm.SetBoatAtHand(_boat);          // on the wharf, near her
                float from = Time.realtimeSinceStartup;
                int frames = 0, sweeps = System.GC.CollectionCount(0);
                double longest = 0, last2 = 0, waited = 0;
                WalkUp walk = default;
                int before = sweeps, before2 = sweeps;           // the count as this frame began, and the one before
                _host.enabled = false;                           // its frames are run and timed here
                using (var placed = Counting(PuttingInPlace, Unity.Profiling.ProfilerRecorderOptions.None))
                using (var files = Counting(WaitingForFiles, Unity.Profiling.ProfilerRecorderOptions.CollectOnlyOnCurrentThread))
                {
                    Assert.IsTrue(placed.Valid && files.Valid, "premise: both are counted");
                    do
                    {
                        whole.Restart();
                        update.Invoke(_host, null);
                        double helm = whole.Elapsed.TotalMilliseconds;
                        Assert.That(_host.CardKind, Is.EqualTo(HelmOverlayHost.HelmCardKind.None), file + ": nothing is drawn ashore");
                        Assert.AreEqual(HelmFootprintKind.None, HelmFootprint.Current.Kind, file + ": nor any room taken");
                        yield return null;
                        longest = System.Math.Max(longest, whole.Elapsed.TotalMilliseconds);
                        // The count is of the frame that ended last, which may be this one or the one before.
                        int now = System.GC.CollectionCount(0);
                        walk.Frame(System.Math.Max(helm, last2) + placed.LastValue / 1e6, now - before2);
                        before2 = before;
                        before = now;
                        waited = System.Math.Max(waited, files.LastValue / 1e6);
                        last2 = helm;
                        frames++;
                    }
                    while (!_host.HelmReady && Time.realtimeSinceStartup - from < SettleSeconds);
                }
                _host.enabled = true;
                float seconds = Time.realtimeSinceStartup - from;
                int tries = Tries(boats.GetRange(0, n + 1), file);
                Debug.Log($"[walking up] {file}, try {tries}: the longest whole frame {longest:0.0} ms, of it hers at most {walk.Hers:0.0} ms, {walk.Swept:0.0} ms in a frame with a memory sweep, waiting for the editor's files {waited:0.0} ms; without her dash {without:0.0} ms; {System.GC.CollectionCount(0) - sweeps} memory sweeps");
                Assert.IsTrue(_host.HelmReady, file + ": ready while he is still on the wharf");
                if (walk.MeasureAgain(tries))
                {
                    GameServices.Helm.SetBoatAtHand(null);
                    boats.Add(file);
                    last = _host.Dash.Id;
                    continue;
                }
                // The first time is the one he feels: no try may go over by her own work.
                Assert.IsTrue(walk.Passes, $"{file}, try {tries}: what her dash takes of one frame while he walks up is {walk.Hers:0.0} ms, {walk.Swept:0.0} ms in a frame with a memory sweep, and {OneMissedFrameMs:0} is too much");
                if (n == 0 || boats[n - 1] != file)              // the last boat of all may be the one tried again
                    Assert.AreNotEqual(last, _host.Dash.Id, "hers, and only hers");
                last = _host.Dash.Id;

                GameServices.Helm.SetBoatAtHand(null);
                GameServices.Helm.SetPlayersBoat(_boat);
                yield return TakeTheWheel(update, file);
                Longest wheel = _wheel;
                Debug.Log($"[near her berth] {file}: ready after {frames} frames, {seconds:0.00} s, the longest {longest:0.0} ms; up {_shownAfter} frames after he takes the wheel, {wheel.Ms:0.0} of {wheel.Allowed:0.0} ms (sum {wheel.Sum:0.00} ms)");
                longest = System.Math.Max(longest, _wholeFrame);
                if ((wheel.Over || longest > OneMissedFrameMs) && Tries(boats, file) < MostTries) boats.Add(file);
                else
                {
                    Assert.IsFalse(wheel.Over, $"{file}: taking the wheel took {wheel.Ms:0.0} ms, each time over {wheel.Allowed:0.0} ms");
                    Assert.LessOrEqual(longest, OneMissedFrameMs, file + ": the longest whole frame, each time");
                }
                yield return null;
            }

            // Back on the wharf beside her she is kept; when he has gone she is let go.
            HelmDashDef kept = _host.Dash;
            GameServices.Helm.SetPilotedHull(null);
            GameServices.Helm.SetPlayersBoat(null);
            GameServices.Helm.SetBoatAtHand(_boat);
            EventBus.Publish(new ControlModeChanged(ControlMode.OnFoot));
            yield return null;
            Assert.AreSame(kept, _host.Dash, "stepped ashore beside her: not loaded over again");
            GameServices.Helm.SetBoatAtHand(null);
            yield return null;
            yield return null;
            Assert.IsNull(_host.Dash, "gone from her");
        }

        /// <summary>The frame she takes the wheel in from her deck, and what is held after.</summary>
        [UnityTest]
        public IEnumerator TakingTheWheel_FromTheDeck_WaitsForNothing_AndNoBoatMeansNoDash()
        {
            MethodInfo update = typeof(HelmOverlayHost).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            yield return Aboard("ConsoleSkiff");          // what every strip shares is loaded and compiled
            var boats = new List<string> { "CapeIslander", "LobsterBoat", "MusselBoat" };
            for (int n = 0; n < boats.Count; n++)
            {
                string file = boats[n];
                GameServices.Helm.SetPilotedHull(null);
                GameServices.Helm.SetPlayersBoat(null);
                for (int i = 0; i < 3; i++) yield return null;
                Assert.IsNull(_host.Dash, "no boat, no dash: ashore, or back at the title");
                _boat.SetHull(Hull(file));
                GameServices.Helm.SetPlayersBoat(_boat);          // on her deck
                int waited = 0;
                while (_host.Dash == null && waited < 600) { waited++; yield return null; }
                Assert.IsNotNull(_host.Dash, file + ": her dash comes while she is only aboard");
                int sent = _host.BandController.UploadCount;
                for (int i = 0; i < FramesToBeReady && !_host.HelmReady; i++)
                {
                    yield return null;
                    Assert.LessOrEqual(_host.BandController.UploadCount - sent, 1, file + ": one picture a frame while nobody waits for it");
                    sent = _host.BandController.UploadCount;
                }
                Assert.IsTrue(_host.HelmReady, file + ": painted and sent while he stands on her deck");
                yield return TakeTheWheel(update, file);
                Longest wheel = _wheel;
                Assert.IsNotNull(_host.OwnStrip.Strip, file);
                Debug.Log($"[to the wheel] {file} from the deck, dash there after {waited} frames, up {_shownAfter} frames after he takes the wheel: {wheel.Ms:0.0} of {wheel.Allowed:0.0} ms (sum {wheel.Sum:0.00} ms), the longest whole frame {_wholeFrame:0.0} ms; {wheel.Sweeps} memory sweeps");
                if ((wheel.Over || _wholeFrame > OneMissedFrameMs) && Tries(boats, file) < MostTries) boats.Add(file);
                else
                {
                    Assert.IsFalse(wheel.Over, $"{file}: taking the wheel took {wheel.Ms:0.0} ms, each time over {wheel.Allowed:0.0} ms");
                    Assert.LessOrEqual(_wholeFrame, OneMissedFrameMs, file + ": the longest whole frame, each time");
                }
                yield return null;
            }
            GameServices.Helm.SetPilotedHull(null);
            GameServices.Helm.SetPlayersBoat(null);
            yield return null;
            yield return null;
            Assert.IsNull(_host.Dash);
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

#if UNITY_EDITOR
        /// <summary>A change of region drops what nothing uses. The shared strips must still be known after it, or
        /// stepping off the next boat would free the wheel and gauges they draw from.</summary>
        [UnityTest]
        public IEnumerator AfterAChangeOfRegion_SteppingOffStillLeavesTheSharedStripsTheirPieces()
        {
            yield return Aboard("CapeIslander");
            yield return Ashore();

            Scene before = SceneManager.GetActiveScene(), next = SceneManager.CreateScene("OwnTillerNextRegion");
            SceneManager.SetActiveScene(next);
            yield return Resources.UnloadUnusedAssets();

            yield return Aboard("CapeIslander");
            Assert.IsNotNull(_host.Dash, "premise: she has a dash of her own");
            HelmBandLayoutDef[] strips = HelmBandLayoutDef.Shipped;
            Assert.IsNotEmpty(strips, "premise: there are shared strips");
            yield return Ashore();
            Assert.IsNull(_host.Dash, "premise: her dash is let go");
            foreach (HelmBandLayoutDef strip in strips)
            {
                Assert.IsTrue(System.Linq.Enumerable.Any(HelmBandLayoutDef.Loaded, l => ReferenceEquals(l, strip)), strip.Id + ": known");
                Assert.AreEqual(1, LoadedTextures(strip.WheelArt.Body.name), strip.Id + ": her wheel is in memory");
                foreach (HelmBandSlot slot in System.Linq.Enumerable.Concat(strip.LeftOfWheel, strip.RightOfWheel))
                    Assert.IsTrue(ReferenceEquals(slot.Art, null) || slot.Art != null, $"{strip.Id} {slot.Kind}: her piece is in memory");
            }
            SceneManager.SetActiveScene(before);
            yield return SceneManager.UnloadSceneAsync(next);
        }

        private IEnumerator Ashore()
        {
            GameServices.Helm.SetPilotedHull(null);
            GameServices.Helm.SetPlayersBoat(null);
            EventBus.Publish(new ControlModeChanged(ControlMode.OnFoot));
            yield return null;
            foreach (GameObject go in _spawned) if (go != null && go != _host.gameObject) Object.Destroy(go);
            _boat = null;
            _relay = null;
            yield return null;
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