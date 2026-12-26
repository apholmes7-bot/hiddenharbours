using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Audio;
using HiddenHarbours.Core;
using HiddenHarbours.UI;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.Audio
{
    /// <summary>
    /// The one-shot cues through the real audio director: each moment that exists plays its sound once (and
    /// nothing else of the batch), the door's near and far takes split by distance, the tavern's sounds stop at
    /// its walls, the store bell rings on walking in and not on standing there, and a busy tavern never sounds
    /// more than the cap.
    /// </summary>
    public class IndoorSoundsPlayTests
    {
        internal const string StPeters = "region.st_peters";
        internal const string Tavern = "tavern.st_peters";
        internal static readonly Vector2 StoreInside = new Vector2(2.5f, 35f);
        internal static readonly Vector2 StoreOutside = new Vector2(2.5f, 28f);

        private readonly List<Object> _made = new List<Object>();
        private readonly List<AudioListener> _silenced = new List<AudioListener>();
        private Venue _venue;
        private AudioDirector _director;
        private string _regionWas;
        private Transform _playerWas;

        internal sealed class Venue : IMusicVenue
        {
            public string VenueId { get; set; }
            public bool MusicWanted { get; set; }
            public bool ListenerInside { get; set; }
            public Vector2 Position { get; set; }
        }

        /// <summary>
        /// The player's controls as a test found them: the modal interaction gate, the move action and the cancel
        /// key. <see cref="WardrobeRequested"/> is also heard by the live <see cref="WardrobePicker"/>, which opens
        /// and takes the gate and the move action; a test that publishes it closes the picker through its own
        /// cancel path (<see cref="CloseWardrobe"/>), and TearDown proves nothing was left held.
        /// </summary>
        internal struct Controls
        {
            public bool Gate, Move, Cancel;

            public static Controls Now() => new Controls
            {
                Gate = InteractionGate.IsBlocked, Move = MoveActionClaim.IsClaimed, Cancel = CancelKeyClaim.IsHeld,
            };

            /// <summary>Empty when the controls are as <paramref name="before"/>; otherwise what is still held.</summary>
            public string LeakSince(Controls before)
            {
                var held = new List<string>();
                if (Gate != before.Gate) held.Add($"InteractionGate.IsBlocked {before.Gate} -> {Gate}");
                if (Move != before.Move) held.Add($"MoveActionClaim.IsClaimed {before.Move} -> {Move}");
                if (Cancel != before.Cancel) held.Add($"CancelKeyClaim.IsHeld {before.Cancel} -> {Cancel}");
                return string.Join("; ", held);
            }
        }

        /// <summary>Close the live wardrobe the cupboard's signal opened, through its cancel path: the preview goes
        /// back to the saved outfit, the panel shuts and both holds are released.</summary>
        internal static void CloseWardrobe()
        {
            WardrobePicker picker = WardrobePicker.Instance;
            if (picker != null && picker.IsOpen) picker.CancelAndClose();
        }

        /// <summary>TearDown's check: fail this class (not a later one) if the controls are not as SetUp found them,
        /// after closing what was left open and restoring them, so the leak stops here.</summary>
        internal static void AssertControlsReleased(Controls before)
        {
            string leak = Controls.Now().LeakSince(before);
            if (leak.Length == 0) return;
            CloseWardrobe();
            InteractionGate.IsBlocked = before.Gate;
            MoveActionClaim.IsClaimed = before.Move;
            if (before.Cancel) CancelKeyClaim.Hold(); else CancelKeyClaim.Release();
            Assert.Fail("the test left the player's controls taken: " + leak);
        }

        private Controls _controls;

        [SetUp]
        public void Remember()
        {
            _regionWas = GameServices.CurrentRegionId;
            _playerWas = GameServices.PlayerTransform;
            _controls = Controls.Now();
        }

        [TearDown]
        public void Clean()
        {
            GameServices.CurrentRegionId = _regionWas;
            GameServices.PlayerTransform = _playerWas;
            if (_venue != null) MusicVenues.Unregister(_venue);
            _venue = null;
            PlayerStorey.Clear();
            foreach (var o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
            foreach (var l in _silenced) if (l != null) l.enabled = true;
            _silenced.Clear();
            AssertControlsReleased(_controls);
        }

        private Transform Ears(Vector2 at)
        {
            foreach (var l in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (l.enabled) { l.enabled = false; _silenced.Add(l); }
            var go = new GameObject("[one-shot ears]");
            _made.Add(go);
            go.AddComponent<AudioListener>();
            go.transform.position = new Vector3(at.x, at.y, -10f);
            return go.transform;
        }

        private IEnumerator Begin()
        {
            _director = FootstepsRainHearthPlayTests.Director(_made);
            yield return FootstepsRainHearthPlayTests.Seconds(1.5f);   // past every cue's spacing from a test before
            Assert.IsNotNull(_director.OneShots, "the director builds the one-shot voices");
        }

        private Dictionary<string, int> Counts()
        {
            var d = new Dictionary<string, int>();
            foreach (OneShotCue c in _director.OneShots.Tuning.Cues) d[c.Id] = _director.OneShots.StartedOf(c.Id);
            return d;
        }

        /// <summary>Publish, wait a frame, and check exactly <paramref name="expected"/> of the batch started, once each.</summary>
        private IEnumerator Expect(Action publish, params string[] expected)
        {
            Dictionary<string, int> before = Counts();
            publish();
            yield return null;
            Dictionary<string, int> after = Counts();
            foreach (var kv in after)
            {
                int want = Array.IndexOf(expected, kv.Key) >= 0 ? 1 : 0;
                Assert.AreEqual(want, kv.Value - before[kv.Key], $"{kv.Key} after {string.Join("+", expected)}");
            }
            yield return FootstepsRainHearthPlayTests.Seconds(1.3f);
        }

        internal const string MugGroup = "tavern.mugs";

        /// <summary>Wait until the tavern's room-wide mug gap is open again.</summary>
        private IEnumerator MugGapOpen()
        {
            while (Time.unscaledTimeAsDouble < _director.OneShots.GroupOpensAt(MugGroup) + 0.05) yield return null;
        }

        private int MugStarts()
        {
            int n = 0;
            foreach (OneShotCue c in _director.OneShots.Tuning.Cues)
                if (c.GapGroup == MugGroup) n += _director.OneShots.StartedOf(c.Id);
            return n;
        }

        [UnityTest]
        public IEnumerator EachMoment_PlaysItsSoundOnce()
        {
            yield return Begin();
            Ears(Vector2.zero);
            _venue = new Venue { VenueId = Tavern, MusicWanted = false, ListenerInside = true, Position = Vector2.zero };
            MusicVenues.Register(_venue);

            // Doors: the soft close near, a distant door further off, nothing past earshot, nothing on opening.
            yield return Expect(() => EventBus.Publish(new DoorLeafSwung("building.test", new Vector2(1f, 0f), false)), "cue.door_shut_soft");
            yield return Expect(() => EventBus.Publish(new DoorLeafSwung("building.test", new Vector2(14f, 0f), false)), "cue.door_shut_far");
            yield return Expect(() => EventBus.Publish(new DoorLeafSwung("building.test", new Vector2(1f, 0f), true)));
            yield return Expect(() => EventBus.Publish(new DoorLeafSwung("building.test", new Vector2(60f, 0f), false)));
            yield return Expect(() => EventBus.Publish(new InteractPerformed("door.stp_ne_light_house")), "cue.door_knock");
            yield return Expect(() => EventBus.Publish(new InteractPerformed("fixture.something_else")));

            // The tavern: each drawn contact, inside the room; none from outside it.
            yield return MugGapOpen();
            yield return Expect(() => EventBus.Publish(new FigureClipContact("drinkSeated", 18, new Vector2(2f, 1f), 1)), "cue.mug_down_seated");
            yield return MugGapOpen();
            yield return Expect(() => EventBus.Publish(new FigureClipContact("drinkStanding", 18, new Vector2(2f, 1f), 1)), "cue.mug_down_standing");
            yield return MugGapOpen();
            yield return Expect(() => EventBus.Publish(new FigureClipContact("barPutDownGlass", 6, new Vector2(2f, 1f), 2)), "cue.mug_down_bar");
            yield return MugGapOpen();
            yield return Expect(() => EventBus.Publish(new FigureClipContact("barPutDownGlassAndCloth", 7, new Vector2(2f, 1f), 2)), "cue.mug_down_bar_cloth");
            yield return MugGapOpen();
            yield return Expect(() => EventBus.Publish(new FigureClipContact("barServe", 5, new Vector2(2f, 1f), 2)), "cue.mug_served");
            yield return MugGapOpen();
            yield return Expect(() => EventBus.Publish(new FigureClipContact("barPutDownJug", 7, new Vector2(2f, 1f), 2)), "cue.jug_down");
            yield return Expect(() => EventBus.Publish(new FigureClipContact("toast", 9, new Vector2(2f, 1f), 3)), "cue.toast_clink");
            yield return Expect(() => EventBus.Publish(new FigureClipContact("barPour", 1, new Vector2(2f, 1f), 2)), "cue.keeper_pour");
            yield return MugGapOpen();
            yield return Expect(() => EventBus.Publish(new FigureClipContact("drinkSeated", 17, new Vector2(2f, 1f), 1)));
            yield return MugGapOpen();
            _venue.ListenerInside = false;
            yield return Expect(() => EventBus.Publish(new FigureClipContact("drinkSeated", 18, new Vector2(2f, 1f), 1)));
            _venue.ListenerInside = true;

            // Home: the cupboard, a light switch, the stove and the board.
            // The live wardrobe hears this too and opens: close it through its own cancel path at once.
            yield return Expect(() => { EventBus.Publish(new WardrobeRequested("fixture.test_wardrobe")); CloseWardrobe(); }, "cue.cupboard");
            yield return Expect(() => EventBus.Publish(new CabinLightSwitchThrown(default, "fixture.boat.test.light_switch.a", true)), "cue.light_switch");
            yield return Expect(() => EventBus.Publish(new FoodCookStarted("cooking_station.stove", "stove.test", "recipe.test", "item.test", 0d)), "cue.stove_lights");
            yield return Expect(() => EventBus.Publish(new FoodCookStarted("cooking_station.prep_counter", "prep.test", "recipe.test", "item.test", 0d)), "cue.chopping");

            // Paper and the camera: flat, wherever the player is.
            yield return Expect(() => EventBus.Publish(new NotebookShown(true)), "cue.notebook_open");
            yield return Expect(() => EventBus.Publish(new NotebookPageTurned(false)), "cue.page_turn");
            yield return Expect(() => EventBus.Publish(new NotebookShown(false)), "cue.notebook_close");
            yield return Expect(() => { EventBus.Publish(new DialogueOpened("npc.ned_letter")); EventBus.Publish(new DialogueClosed("npc.ned_letter")); }, "cue.letter_unfold");
            yield return Expect(() => { EventBus.Publish(new DialogueOpened("npc.someone")); EventBus.Publish(new DialogueClosed("npc.someone")); });
            yield return Expect(() => EventBus.Publish(new QuestStepCompleted("quest.test", 0, false)), "cue.pencil_line");
            yield return Expect(() => EventBus.Publish(new PhotoTaken("player.test", 1)), "cue.camera_shutter");
            // Taken before it is named: at the press, and not again with the name.
            yield return Expect(() => EventBus.Publish(new PhotoShutterClicked()), "cue.camera_shutter");
            yield return Expect(() => EventBus.Publish(new PhotoTaken("player.test", 2, true)));

            // A sale away from the store: the chime alone, no till.
            yield return Expect(() => EventBus.Publish(new CatchSold(10, 1)));
        }

        [UnityTest]
        public IEnumerator TheStore_RingsTheBellOnWalkingIn_AndTheTillOnASaleThere()
        {
            yield return Begin();
            GameServices.CurrentRegionId = StPeters;
            var player = new GameObject("[one-shot player]");
            _made.Add(player);
            GameServices.PlayerTransform = player.transform;
            Ears(StoreOutside);
            player.transform.position = StoreOutside;
            PlayerStorey.Report(this, false, 0);
            int bell0 = _director.OneShots.StartedOf("cue.store_bell");
            yield return FootstepsRainHearthPlayTests.Seconds(0.5f);
            Assert.AreEqual(bell0, _director.OneShots.StartedOf("cue.store_bell"), "standing outside rings nothing");

            player.transform.position = StoreInside;
            Ears(StoreInside);
            PlayerStorey.Report(this, true, 0);
            yield return FootstepsRainHearthPlayTests.Seconds(1f);
            Assert.AreEqual(bell0 + 1, _director.OneShots.StartedOf("cue.store_bell"), "walking in rings it once");
            yield return FootstepsRainHearthPlayTests.Seconds(2.5f);
            Assert.AreEqual(bell0 + 1, _director.OneShots.StartedOf("cue.store_bell"), "standing inside does not ring it again");

            yield return Expect(() => EventBus.Publish(new CatchSold(24, 3)), "cue.till_register", "cue.till_coins");
        }

        [UnityTest]
        public IEnumerator ABusyTavern_NeverSoundsMoreThanTheCap()
        {
            yield return Begin();
            Ears(Vector2.zero);
            _venue = new Venue { VenueId = Tavern, MusicWanted = false, ListenerInside = true, Position = Vector2.zero };
            MusicVenues.Register(_venue);
            int cap = _director.OneShots.Tuning.WorldVoices;
            int dropped0 = _director.OneShots.Dropped;
            int most = 0;
            string[] keys = { "drinkSeated", "drinkStanding", "barPutDownGlass", "barServe", "toast", "barPour", "barPutDownJug" };
            int[] frames = { 18, 18, 6, 5, 9, 1, 7 };
            float t = 0f;
            int n = 0;
            yield return MugGapOpen();
            int mugsSeen = MugStarts();
            var mugTimes = new List<double>();
            float minGap = float.MaxValue;
            foreach (OneShotCue c in _director.OneShots.Tuning.Cues)
                if (c.GapGroup == MugGroup) minGap = Mathf.Min(minGap, c.GroupGapSeconds);
            const float Busy = 12f;
            while (t < Busy)
            {
                int now = MugStarts();
                if (now != mugsSeen) { mugTimes.Add(Time.unscaledTimeAsDouble); Assert.AreEqual(mugsSeen + 1, now, "one mug at a time"); mugsSeen = now; }
                // Eight drinkers and the keeper all landing at once, every frame, and the door going too.
                for (int i = 0; i < keys.Length; i++)
                    EventBus.Publish(new FigureClipContact(keys[i], frames[i], new Vector2(i - 3f, 1f), 100 + n++));
                EventBus.Publish(new DoorLeafSwung("building.test", new Vector2(1f, 0f), false));
                most = Mathf.Max(most, _director.OneShots.WorldPlaying);
                Assert.LessOrEqual(_director.OneShots.WorldPlaying, cap, "the cap");
                yield return null;
                t += Time.unscaledDeltaTime;
            }
            var gaps = new List<string>();
            for (int i = 1; i < mugTimes.Count; i++)
            {
                double gap = mugTimes[i] - mugTimes[i - 1];
                gaps.Add(gap.ToString("F2"));
                Assert.GreaterOrEqual(gap, minGap - 0.05, "the room's mug gap holds under a crowd");
            }
            Assert.That(mugTimes.Count, Is.InRange(2, 1 + (int)(Busy / minGap)), "a crowd setting mugs down every frame is heard now and then");
            Debug.Log($"[Audio test] busy tavern over {Busy:F0} s: most at once {most}, cap {cap}, dropped {_director.OneShots.Dropped - dropped0}, " +
                      $"mugs heard {mugTimes.Count} with gaps {string.Join(", ", gaps)} s (room gap from {minGap:F1} s)");
            Assert.Greater(_director.OneShots.Dropped - dropped0, 0, "a crowd that wants more than the cap is thinned, not stacked");
        }
    }
}
