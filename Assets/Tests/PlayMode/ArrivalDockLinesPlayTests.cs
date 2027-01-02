using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The skipper of the boat the game begins on, at the real St Peters wharf: he leaves the wheel, puts a bow
    /// and a stern line on from her own fittings, and goes up the ladder. With HH_DOCK_LINES_FILM set to a folder
    /// the film test writes one picture every thirtieth of a second of it there.
    /// </summary>
    public class ArrivalDockLinesPlayTests
    {
        private const int Fps = 30;

        private sealed class FreshSave : ISaveService
        {
            private readonly Dictionary<string, bool> _flags = new Dictionary<string, bool>();
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => _flags.TryGetValue(key, out bool v) && v;
            public void SetFlag(string key, bool value) => _flags[key] = value;
            public void Save() { }
        }

        [DefaultExecutionOrder(32000)]
        private sealed class FrameTaker : MonoBehaviour
        {
            public System.Action Take;
            private void LateUpdate() => Take?.Invoke();
        }

        private WharfNightStage _stage;
        private ArrivalOpening _opening;
        private float _capture;
        private ISaveService _save;
        private bool _loaded;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            Time.captureDeltaTime = _capture;
            Time.timeScale = 1f;
            if (!_loaded) yield break;
            _loaded = false;
            GameServices.Save = _save;
            yield return _stage.TearDown();
            GameServices.Reset();
            GameServices.OpeningCinematicRunning = false;
            ShellFlow.Reset();
            InteractionGate.Reset();
        }

        private IEnumerator Begin(float hour)
        {
            _capture = Time.captureDeltaTime;
            _stage = new WharfNightStage("StPeters", "dock-lines", 720);
            _loaded = true;
            yield return _stage.Load();
            ShellFlow.Reset();
            InteractionGate.Reset();
            GameServices.OpeningCinematicRunning = false;
            var clock = Object.FindAnyObjectByType<HiddenHarbours.Environment.GameClock>();
            GameServices.Clock = clock;
            GameServices.Config = clock.Config;
            yield return _stage.SetNight(hour);
            for (int day = 1; day < 60; day++)
            {
                clock.SeekTo((day + hour / 24.0) * clock.Config.SecondsPerDay);
                EnvironmentSample e = GameServices.Environment.Sample();
                if (e.Visibility >= 0.97f && e.SeaState01 <= 0.35f) break;
            }
            _save = GameServices.Save;
            GameServices.Save = new FreshSave();
            _opening = Object.FindAnyObjectByType<ArrivalOpening>(FindObjectsInactive.Include);
            Assert.IsNotNull(_opening, "no arrival in the region");
            _opening.ConfigureSea(null, null);
            _opening.ConfigureCabin(startBelowDecks: false);
            // As the game runs it: home from the crossing, the passenger on deck and his cabin there to walk into.
            typeof(ArrivalOpening).GetField("_seaJourney", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(_opening, true);
            Time.captureDeltaTime = 1f / Fps;
            Time.timeScale = 1f;
            Assert.IsTrue(_opening.TryBegin(), "the arrival did not begin");
        }

        private IEnumerator Until(System.Func<bool> reached, float gameSeconds, string what)
        {
            float t = 0f;
            for (; t < gameSeconds && !reached(); t += Time.deltaTime) yield return null;
            Assert.IsTrue(reached(), $"never {what}: {_opening.Current}, work {_opening.RopeWork?.Now} " +
                                     $"line {_opening.RopeWork?.Line}, boat {_opening.Boat.transform.position}");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator HePutsABowAndASternLineOn_FromHerOwnFittings_ThenGoesUpTheLadder()
        {
            yield return Begin(8f);
            yield return Until(() => _opening.RopeWork != null, 300f, "left the wheel");
            Vector3 alongside = _opening.Boat.transform.position;
            Assert.IsFalse(_opening.LinesAreFast, "a line is on her before he has thrown one");

            // The passenger can walk about meanwhile.
            Vector3 stood = GameServices.PlayerTransform.position;
            for (int i = 0; i < 20; i++) { _opening.WalkTheDeck(Vector2.right, Time.deltaTime); yield return null; }
            Assert.IsTrue(_opening.CanWalkTheDeck, "the passenger is held while he works");
            Debug.Log($"[dock lines] the passenger moved {Vector3.Distance(stood, GameServices.PlayerTransform.position):F2} m");

            yield return Until(() => _opening.Current == ArrivalOpening.Phase.Moored, 60f, "had his lines on");
            BoatMooring lines = _opening.Mooring;
            Assert.AreEqual(2, lines.LineCount);
            for (int i = 0; i < 2; i++)
            {
                StringAssert.StartsWith("deck.", lines.LineBoatCleat(i).Id, "a line from a point she has no fitting at");
                Assert.IsTrue(Listed(lines.LineShoreCleat(i)), "a line to a cleat that is not on the dock");
            }
            Assert.AreNotSame(lines.LineShoreCleat(0), lines.LineShoreCleat(1));
            Assert.AreNotSame(lines.LineBoatCleat(0), lines.LineBoatCleat(1));
            Assert.IsTrue(_opening.CanStepAshore, "the wharf is offered as soon as the lines are on");
            Debug.Log($"[dock lines] lines on in {_opening.RopeWork.TotalSeconds:F1} s; " +
                      $"{lines.LineBoatCleat(0).Id}->{lines.LineShoreCleat(0).Id}, {lines.LineBoatCleat(1).Id}->" +
                      $"{lines.LineShoreCleat(1).Id}; alongside at {alongside}, lies at {_opening.Boat.transform.position}");
            Assert.LessOrEqual(_opening.RopeWork.TotalSeconds, 15f);

            // The drawn ends of her lines are on the drawn fittings, however she rides and trims.
            Transform posed = _opening.Boat.GetComponentInChildren<IHullMeshRenderer>().PosedMesh;
            for (int i = 0; i < 2; i++)
            {
                Vector2 fitting = posed.TransformPoint(((PrivateHullCleat)lines.LineBoatCleat(i)).LocalMetres);
                float nearest = float.PositiveInfinity;
                foreach (LineRenderer rope in _opening.Boat.GetComponentsInChildren<LineRenderer>())
                    if (rope.enabled && rope.positionCount > 1)
                        nearest = Mathf.Min(nearest, Vector2.Distance(fitting, rope.GetPosition(rope.positionCount - 1)));
                Assert.Less(nearest, 0.06f, $"line {i} ends {nearest:F2} m from the fitting it is on");
            }

            yield return Until(() => _opening.SkipperIsAshore, 40f, "went up the ladder");
            Assert.IsTrue(_opening.CanStepAshore, "the passenger is left aboard with no way off");
            Assert.IsTrue(_opening.StepAshore());
            yield return Until(() => _opening.Current == ArrivalOpening.Phase.HandedOver, 20f, "put the passenger ashore");
            yield return Until(() => _opening.Boat != null, 1f, "kept the boat");
            Assert.AreEqual(2, lines.LineCount, "her lines went when the passenger did");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator PressingAtOnce_ThePassengerGoesFirst_AndHeFollows()
        {
            yield return Begin(8f);
            yield return Until(() => _opening.CanStepAshore, 360f, "offered the wharf");
            Assert.IsTrue(_opening.StepAshore());
            yield return Until(() => _opening.Current == ArrivalOpening.Phase.HandedOver, 20f, "put the passenger ashore");
            Assert.IsFalse(_opening.SkipperIsAshore, "he shared the ladder with the passenger");
            yield return Until(() => _opening.SkipperIsAshore, 30f, "followed");
        }

        private static bool Listed(IMooringCleat cleat)
        {
            foreach (IMooringCleat c in MooringCleats.Active) if (ReferenceEquals(c, cleat)) return true;
            return false;
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator Film()
        {
            string folder = System.Environment.GetEnvironmentVariable("HH_DOCK_LINES_FILM");
            if (string.IsNullOrEmpty(folder)) Assert.Ignore("no HH_DOCK_LINES_FILM folder: nothing filmed");
            WharfNightStage.RequireAGraphicsDevice();
            string hourText = System.Environment.GetEnvironmentVariable("HH_DOCK_LINES_HOUR");
            float hour = string.IsNullOrEmpty(hourText) ? 9f
                : float.Parse(hourText, System.Globalization.CultureInfo.InvariantCulture);
            Directory.CreateDirectory(folder);
            yield return Begin(hour);
            yield return Until(() => _opening.Boat.transform.position.x < 245f
                                     && _opening.Current != ArrivalOpening.Phase.Approaching, 300f, "came to the wharf");
            Camera.main.aspect = 16f / 9f;
            // The game's own lens, held still over the berth so both ends of her are in it.
            yield return _stage.FrameOn(new Vector2(230.2f, 1.6f));
            Time.captureDeltaTime = 1f / Fps;
            Time.timeScale = 1f;

            int frame = 0;
            var taker = new GameObject("FrameTaker").AddComponent<FrameTaker>();
            var tex = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
            taker.Take = () =>
            {
                UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();
                tex.LoadRawTextureData(_stage.Capture());
                File.WriteAllBytes(Path.Combine(folder, $"f{frame++:0000}.jpg"), tex.EncodeToJPG(95));
            };
            string said = null;
            for (float t = 0f, after = 0f; t < 90f && after < 2f; t += Time.deltaTime)
            {
                if (_opening.Current == ArrivalOpening.Phase.Moored && _opening.RopeWork == null) break;
                string now = $"{_opening.Current} {_opening.RopeWork?.Now} line {_opening.RopeWork?.Line} " +
                             $"ladder {_opening.SkipperHasTheLadder} ashore {_opening.SkipperIsAshore}";
                if (now != said) { Debug.Log($"[dock lines film] frame {frame}: {now}"); said = now; }
                // The passenger wanders a little while he works.
                if (_opening.RopeWork != null && _opening.RopeWork.TotalSeconds > 5f && _opening.RopeWork.TotalSeconds < 6.5f)
                    _opening.WalkTheDeck(Vector2.right, Time.deltaTime);
                if (_opening.SkipperIsAshore) after += Time.deltaTime;
                yield return null;
            }
            EnvironmentSample e = GameServices.Environment.Sample();
            Debug.Log($"[dock lines film] {frame} frames, hour {GameServices.Clock.HourOfDay:F1}, water " +
                      $"{GameServices.Environment.WaterLevelAt(GameServices.Clock.TotalSeconds):F2}, wind {e.WindVector}");

            // Her lines at the top and the bottom of the tide, clock moved on.
            double start = GameServices.Clock.TotalSeconds, day = GameServices.Config.SecondsPerDay;
            double low = start, high = start;
            for (double s = start; s < start + day; s += day / 96.0)
            {
                if (GameServices.Environment.WaterLevelAt(s) < GameServices.Environment.WaterLevelAt(low)) low = s;
                if (GameServices.Environment.WaterLevelAt(s) > GameServices.Environment.WaterLevelAt(high)) high = s;
            }
            string film = folder;
            foreach ((string name, double at) in new[] { ("high", high), ("low", low) })
            {
                taker.Take = null;
                ((HiddenHarbours.Environment.GameClock)GameServices.Clock).SeekTo(at);
                for (int i = 0; i < 120; i++) yield return null;
                UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();
                tex.LoadRawTextureData(_stage.Capture());
                File.WriteAllBytes(Path.Combine(film, $"tide-{name}.png"), tex.EncodeToPNG());
                BoatMooring m = _opening.Mooring;
                Debug.Log($"[dock lines film] {name} water {GameServices.Environment.WaterLevelAt(at):F2}: " +
                          $"{m.LineCount} lines, loads {m.LineLoad01(0):F2} {(m.LineCount > 1 ? m.LineLoad01(1) : 0f):F2}");
            }
            Object.DestroyImmediate(taker.gameObject);
            Object.DestroyImmediate(tex);
        }
    }
}
