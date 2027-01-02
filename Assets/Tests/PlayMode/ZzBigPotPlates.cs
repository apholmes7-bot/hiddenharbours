using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The Big Pot in the real St Peters scene: its front by day and at night, someone walking in, the room, the shut door
    /// on a Monday and after hours. Asks for a graphics device and <c>-bigPotPlates folder</c>, which takes the pictures.
    /// </summary>
    public class ZzBigPotPlates
    {
        WharfNightStage _stage;
        ISaveService _previousSave;
        bool _capturing;
        float _previousCapture;
        GameClock _clock;
        CafeHouse _house;

        sealed class PlateSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator TheShopByDay_FromInside_AndAtNight()
        {
            string output = Asked("-bigPotPlates");
            yield return Open(output);
            GameClock clock = _clock;
            CafeHouse house = _house;
            var interior = house.GetComponent<BuildingInterior>();
            Vector2 pivot = house.transform.position, door = interior.DoorWorld, front = pivot + new Vector2(0.8f, 0.2f);
            Transform player = GameServices.PlayerTransform;

            // By day, open: Wednesday, ten o'clock.
            Put(door + new Vector2(-1.2f, -1.6f));
            yield return Shoot(clock, output, "day-front", front, 2, 10f);
            Assert.IsTrue(house.IsOpen && !house.IsShut);
            Assert.IsFalse(interior.IsInside);
            Assert.IsTrue(interior.transform.GetComponent<SpriteRenderer>().enabled);
            // In through the doorway: the roof, then the street wall lift off.
            Vector2 at0 = door + Vector2.down * 0.5f, at1 = door + Vector2.up * 1.1f;
            for (int i = 0; i <= 30; i++) { Put(Vector2.Lerp(at0, at1, i / 30f)); yield return null; if (house.IsLifting) break; }
            Assert.IsTrue(interior.IsInside, "walking in at the door does not go in");
            Assert.IsTrue(house.IsLifting, "the roof is gone at once");
            for (int i = 0; i < 6; i++) yield return null;
            Save(output, "going-in");
            yield return Shoot(clock, output, "day-inside", pivot, 2, 10f);
            Assert.IsFalse(house.IsLifting || house.Roof.enabled || house.Street.enabled || house.Shell.enabled);
            Assert.IsTrue(interior.RoomRenderer.enabled);
            Put(house.SquareWorld(0, 4));
            yield return Shoot(clock, output, "day-inside-by-the-pot", pivot, 2, 10f);

            // The regulars at ten to eight, as they come of themselves; Ginny at the counter, the range and the sink.
            yield return Shoot(clock, output, "day-breakfast", pivot, 2, 7.82f);
            yield return Shoot(clock, output, "day-shut-washing-up", pivot, 2, 15.6f);
            // A full house, every chair: eight of the island given a morning here.
            var stations = Object.FindFirstObjectByType<RoutineStations>();
            var lanes = Object.FindFirstObjectByType<RoutineLanes>();
            string[] chairs = stations.Stations.Where(s => s.Id.StartsWith("station.st_peters.big_pot_") && s.Why.StartsWith("a chair")).Select(s => s.Id).ToArray();
            Assert.AreEqual(8, chairs.Length);
            var all = Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None).Where(v => !v.IsVisitor && v.Routine != null).ToList();
            RoutineEntry seated = all.SelectMany(v => v.Routine.Entries).First(e => chairs.Contains(e.StationId));
            var guests = all.Where(v => v.Routine.Npc != null && v.Routine.Npc.Id != "npc.aunt_ginny" && v.IsLiving && !v.IsAway && !v.LeavesRegion)
                            .OrderBy(v => v.Routine.Entries.Any(e => chairs.Contains(e.StationId)) ? 0 : 1).ThenBy(v => v.Routine.Id).Take(8).ToArray();
            Assert.AreEqual(8, guests.Length, "too few of the island to fill the room");
            var before = guests.Select(v => v.Routine).ToArray();
            for (int i = 0; i < guests.Length; i++)
            {
                RoutineDef day = Object.Instantiate(before[i]);
                RoutineEntry sit = seated;
                sit.StationId = chairs[i]; sit.StartHour = 7f; sit.ArriveByStartHour = false;
                day.WeeklyDays = new RoutineWeeklyDay[0];
                day.Entries = new[] { sit, before[i].Entries[before[i].Entries.Length - 1] };
                day.Entries[1].StartHour = 20f;
                guests[i].Configure(day, stations, lanes, guests[i].GetComponent<SpriteRenderer>());
            }
            yield return Shoot(clock, output, "day-full-house", pivot, 2, 10.6f);
            Assert.AreEqual(8, guests.Count(v => interior.Covers(v.transform.position)), "someone is not in the room");
            // The same eight with soup before them: as many as there are bowls, each a little further on.
            CafeService soup = house.GetComponent<CafeServing>().Service;
            int[] at = chairs.Select(s => System.Array.IndexOf(house.Def.ServingStations.Seats, s)).ToArray();
            CafeThing held = CafeThing.None;
            int coins = 0;
            foreach (int seat in at)
            {
                if (soup.Do(CafeDeed.TakeCoins, ref held, ref coins, seat)) soup.Do(CafeDeed.PutInTill, ref held, ref coins);
                if (soup.Do(CafeDeed.Clear, ref held, ref coins, seat)) soup.Do(CafeDeed.Wash, ref held, ref coins);
                soup.Rise(seat);
                soup.Sit(seat);
            }
            for (int i = 0; i < 4 && soup.CleanBowls > 0; i++)
            {
                soup.Do(CafeDeed.TakeBowl, ref held, ref coins); soup.Do(CafeDeed.Fill, ref held, ref coins);
                soup.Do(CafeDeed.Serve, ref held, ref coins, at[i]);
                soup.Step(1.4f);
            }
            for (int i = 0; i < 60; i++) yield return null;
            Time.timeScale = 0f;
            for (int i = 0; i < 4; i++) yield return null;
            Save(output, "full-house-served");
            Time.timeScale = 1f;
            Put(house.SquareWorld(4, 1));
            for (int i = 0; i < guests.Length; i++) guests[i].Configure(before[i], stations, lanes, guests[i].GetComponent<SpriteRenderer>());
            Put(house.SquareWorld(0, 4));

            // Still inside after closing time: never shut in; the lamps are lit after dark.
            yield return Shoot(clock, output, "night-inside", pivot, 2, 22.5f);
            Assert.IsFalse(house.IsShut, "someone is shut in");
            Assert.IsTrue(house.RoomLit.All(l => l.activeSelf), "the room is dark round the player");

            // No shadow from outdoors on the room: without them its picture is the same.
            // Within the drawn walls: the picture's clear margin shows the ground outside, whose shadows do go.
            Rect sheet = OnScreen(interior.RoomRenderer.bounds);
            float texel = sheet.width / interior.RoomRenderer.sprite.rect.width;
            Rect room = Rect.MinMaxRect(sheet.xMin + 9 * texel, sheet.yMin, sheet.xMin + 211 * texel, sheet.yMax - 25 * texel);
            yield return Settle();   // time stands still from here, or a lamp's flicker would count
            Color32[] with = Pixels();
            var outdoors = Object.FindObjectsByType<SceneLight>(FindObjectsSortMode.None).Where(l => !l.Indoor && l.CastsShadows).ToList();
            Assert.IsNotEmpty(outdoors);
            foreach (SceneLight l in outdoors) l.CastsShadows = false;
            for (int i = 0; i < 4; i++) yield return null;
            Assert.Less(Furthest(with, Pixels(), room, new Rect(), true, out string where), 1.5f, "a shadow from outdoors lies on the lit room at " + where);
            foreach (SceneLight l in outdoors) l.CastsShadows = true;
            for (int i = 0; i < 4; i++) yield return null;

            // Out, at night.
            Put(door + new Vector2(-1.2f, -1.6f));
            yield return Shoot(clock, output, "night-front", front, 2, 22.5f);
            Assert.IsTrue(house.IsShut && !interior.IsInside);
            // The ground outside looks as it did from inside (but for the front, its lamp and the player himself).
            yield return Shoot(clock, output, "night-front-centred", pivot, 2, 22.5f);
            Bounds front3 = house.Shell.bounds;
            front3.Encapsulate(front3.max + new Vector3(1f, 0.2f));
            front3.Encapsulate(front3.min - new Vector3(0.2f, 0f));
            front3.Encapsulate(new Vector3(player.position.x, player.position.y - 1.5f));
            Color32[] without = Pixels();
            Rect him = OnScreen(new Bounds(player.position, new Vector3(5f, 4f)));
            // In again at the same minute: the evening's own light has had its time to settle since the clock was turned.
            Vector2 stood = player.position;
            Put(door + Vector2.up * 1.1f);
            for (int i = 0; i < 30; i++) yield return null;
            Put(house.SquareWorld(0, 4));
            yield return Shoot(clock, output, "night-inside", pivot, 2, 22.5f);
            Assert.IsTrue(interior.IsInside);
            // The village dims a little round every room that is shown (VillageRecede), here as at the tavern; what is
            // asked of this room is that nothing else out there changes, so the dimming is held off for the comparison.
            var light = Resources.Load<LampShadowProfile>(LampShadowSystem.ProfileResourcePath);
            float recede = light.RoomRecedeStrength;
            Color32[] within;
            try
            {
                light.RoomRecedeStrength = 0f;
                Time.timeScale = 0f;
                for (int i = 0; i < 4; i++) yield return null;
                within = Pixels();
            }
            finally { light.RoomRecedeStrength = recede; Time.timeScale = 1f; }
            Put(door + Vector2.down * 0.5f);
            yield return null;
            Put(stood);
            for (int i = 0; i < 30; i++) yield return null;
            Assert.Less(Furthest(within, without, OnScreen(front3), him, false, out where), 10f,
                        "the ground outside changes as one goes in, most at " + where);
            Assert.IsTrue(house.transform.Find("LampGlow").GetComponent<SpriteRenderer>().enabled, "the lamp by the door is dark");
            // Monday, ten o'clock: shut.
            yield return Shoot(clock, output, "monday-front", front, 0, 10f);
            Assert.IsTrue(house.IsShut && !house.IsOpen);
            // The trodden way behind it, from Ginny's path down to the road.
            yield return Shoot(clock, output, "footpath-top", new Vector2(72.6f, 21f), 2, 10f);
            yield return Shoot(clock, output, "footpath-foot", new Vector2(72.6f, 5f), 2, 10f);
        }

        static string Asked(string flag)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int arg = System.Array.IndexOf(args, flag);
            if (arg < 0) Assert.Ignore("The Big Pot's pictures are an explicitly requested GPU run.");
            WharfNightStage.RequireAGraphicsDevice();
            return args[arg + 1];
        }

        static void Put(Vector2 at)
        {
            Transform player = GameServices.PlayerTransform;
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) body.position = at;
            player.position = at;
        }

        /// <summary>The island as it is played, the game's own camera held on the cafe, and the clock stopped.</summary>
        IEnumerator Open(string output)
        {
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            Directory.CreateDirectory(output);
            _capturing = true;
            _previousCapture = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();
            _stage = new WharfNightStage("StPeters", "BigPotPlates");
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None)) opening.enabled = false;
            var clock = Object.FindFirstObjectByType<GameClock>();
            GameServices.Clock = clock;
            GameServices.Config = clock.Config;
            clock.IsPaused = true;
            clock.IsHeld = false;
            _clock = clock;
            _house = Object.FindFirstObjectByType<CafeHouse>();
            Assert.IsNotNull(_house, "The Big Pot is not in the scene");
            Time.timeScale = 1f;
            yield return _stage.FrameOn(_house.transform.position);
            Object.FindAnyObjectByType<CameraFollow>().enabled = false;
        }

        /// <summary>
        /// A film, asked for with <c>-bigPotFilm folder</c>: Rene comes in by the road, sits down to his breakfast, drinks,
        /// and goes, as his own day has it. Thirty pictures a second, cut close round the shop; the long middle of his
        /// sitting is left out.
        /// </summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator AGuestComesIn_Sits_AndGoes_OnFilm()
        {
            string output = Asked("-bigPotFilm");
            yield return Open(output);
            Vector2 pivot = _house.transform.position;
            Put(_house.SquareWorld(3, 3));   // someone in the room, or its roof is on: before the till
            VillagerRoutine guest = Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None)
                .Single(v => v.Routine != null && v.Routine.Id == "routine.theresa_gillis");
            _clock.SeekTo((2 + 7.0 / 24.0) * _clock.Config.SecondsPerDay);
            for (int i = 0; i < 30; i++) yield return null;
            float perHour = _clock.Config.SecondsPerDay / 24f;
            RoutinePlan day = guest.Today;
            int seat = System.Array.FindIndex(day.Doings, d => d != null && d.name == "BigPotSeatActivity");
            Assert.That(seat, Is.GreaterThan(0), "she does not come today");
            float there = day.ArrivalHour(seat, perHour), off = day.DepartureHours[seat + 1];
            _stage.Camera.transform.position = new Vector3(pivot.x + 0.6f, pivot.y - 0.2f, _stage.Camera.transform.position.z);
            _clock.IsPaused = false;
            _clock.SeekTo(2.0 * _clock.Config.SecondsPerDay + there * perHour + 3f);
            for (int i = 0; i < 30; i++) yield return null;
            Assert.IsTrue(_house.GetComponent<BuildingInterior>().Covers(guest.transform.position), "she is not in the room");
            // The whole of it in one piece, from the walk to the walk, the drink where it falls.
            int frame = 0;
            yield return Film(output, there * perHour - 7f, (off - there) * perHour + 13.5f, () => frame++);
        }

        /// <summary>Takes the picture once everybody stands where this frame has them: a test's own turn comes before that.</summary>
        [DefaultExecutionOrder(32000)]
        sealed class AfterAll : MonoBehaviour
        {
            public System.Action Once;
            void LateUpdate() { System.Action now = Once; Once = null; now?.Invoke(); }
        }

        sealed class Steps : IControlIntentSource<WalkIntents>
        {
            public Vector2 Move;
            public WalkIntents Read() => new WalkIntents(Move, false, false, false);
        }

        /// <summary>
        /// The first lesson, played through the player's own walk, E and the gamepad's button: Ginny serves the first guest; the second is
        /// the player's: a bowl taken, filled, set down; he eats and pays; the coins go to the till, the bowl is cleared and
        /// washed. Nothing may change place before a hand is at it. Asked for with <c>-bigPotLesson folder</c>, where the film goes.
        /// </summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator TheFirstLesson_ServedByThePlayer()
        {
            string output = Asked("-bigPotLesson");
            yield return Open(output);
            Time.timeScale = 1f;   // the stage leaves it stopped
            var walker = GameServices.PlayerTransform.GetComponent<PlayerWalkController>();
            IControlIntentSource<WalkIntents> own = walker.WalkInputSource;
            var steps = new Steps();
            var after = new GameObject("After all").AddComponent<AfterAll>();
            walker.ConfigureWalkInput(steps);
            InputSettings settings = InputSystem.settings, always = Object.Instantiate(settings);
            always.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            always.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = always;
            var keys = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            DevicePadInput.Install();
            int pressed = 0;
            Vector2 pivot = _house.transform.position;
            _stage.Camera.transform.position = new Vector3(pivot.x + 0.3f, pivot.y + 0.4f, _stage.Camera.transform.position.z);
            Put(_house.FloorPoint(new Vector2(1.3f, -0.4f), 0f));   // by the order place, out of her way
            _clock.SeekTo((2 + 7.25 / 24.0) * _clock.Config.SecondsPerDay);
            for (int i = 0; i < 30; i++) yield return null;
            _clock.IsPaused = false;
            var serving = _house.GetComponent<CafeServing>();
            Assert.IsNotNull(serving, "nobody serves here");
            CafeService service = serving.Service;
            int first = System.Array.IndexOf(_house.Def.ServingStations.Seats, "station.st_peters.big_pot_door_east");
            int second = System.Array.IndexOf(_house.Def.ServingStations.Seats, "station.st_peters.big_pot_big_east");
            int frame = 0;
            bool wasHeld = false;
            var picture = new Texture2D(384, 216, TextureFormat.RGBA32, false);
            bool rolling = false;
            IEnumerator Frame()
            {
                yield return null;
                service = serving.Service;
                bool held = serving.PlayersThing != null;
                if (held && !wasHeld) Assert.IsTrue(walker.GetComponent<PlayerHandActs>().IsReaching, "it came into his hands with no hand out for it");
                wasHeld = held;
                if (rolling && frame++ % 2 == 0) { int n = frame / 2; after.Once = () => Cut(output, "lesson", n, picture); }
            }
            IEnumerator Until(System.Func<bool> done, float seconds, string what)
            {
                for (int i = 0; i < seconds * 60f; i++) { if (done()) yield break; yield return Frame(); }
                after.Once = () => Save(output, "lesson-stuck");
                yield return null;
                Assert.Fail(what + $"; he stands at {(Vector2)walker.transform.position - pivot}, holds {(serving.PlayersThing != null ? serving.PlayersThing.Thing.ToString() : "nothing")}, offered {InteractVerb.CurrentCandidateId}, talk claims {InteractActionClaim.IsClaimed}, {_clock.HourOfDay:0.00} h, guests {string.Join(" ", Enumerable.Range(0, service.SeatCount).Select(k => service.GuestAt(k) + "/" + service.BowlAt(k)))}");
            }
            IEnumerator Go(params Vector2[] way)
            {
                foreach (Vector2 m in way)
                {
                    Vector2 to = _house.FloorPoint(m, 0f);
                    yield return Until(() =>
                    {
                        Vector2 d = to - (Vector2)walker.transform.position;
                        steps.Move = d.magnitude < 0.08f ? Vector2.zero : d.normalized;
                        return d.magnitude < 0.08f;
                    }, 6f, $"he never got to {m}");
                }
                steps.Move = Vector2.zero;
            }
            IEnumerator Press(string id, System.Func<bool> done)
            {
                yield return Until(() => InteractVerb.CurrentCandidateId == id, 3f, id + " is not offered");
                pressed++;
                if (pressed % 2 == 0) { pad.MakeCurrent(); InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.South)); }
                else { keys.MakeCurrent(); InputSystem.QueueStateEvent(keys, new KeyboardState(Key.E)); }
                for (int i = 0; i < 3; i++) yield return Frame();
                InputSystem.QueueStateEvent(pad, new GamepadState());
                InputSystem.QueueStateEvent(keys, new KeyboardState());
                yield return Until(done, 4f, id + " did nothing");
                for (int i = 0; i < 24; i++) yield return Frame();
            }
            CafeThing Holds() => serving.PlayersThing != null ? serving.PlayersThing.Thing : CafeThing.None;
            var said = new System.Collections.Generic.List<string>();
            void Hears(AmbientSpeechRequested x) => said.Add(x.Line);
            EventBus.Subscribe<AmbientSpeechRequested>(Hears);
            CafeLines lines = _house.Def.Lines;
            float mealHour = _house.Def.Serving.MealFromHour;
            int meals = 0;
            void Eats(AteFood x) { if (x.ItemId == _house.Def.Serving.MealItem) meals++; }
            EventBus.Subscribe<AteFood>(Eats);
            try
            {
                // Hers first.
                yield return Until(() => service.GuestAt(first) != CafeGuest.Away, 30f, "the first guest never sat down");
                rolling = true;
                yield return Until(() => service.BowlAt(first) != CafeThing.None, 25f, "she never served him");
                Assert.IsFalse(service.PlayerServed(first));
                Assert.AreEqual(0, service.ServedByPlayer);
                CollectionAssert.Contains(said, lines.WatchMe);
                // His next, up the west side to the kitchen, and back.
                yield return Go(new Vector2(1.15f, -1.8f), new Vector2(-1.75f, -2f), new Vector2(-1.75f, 2.2f), new Vector2(0.02f, 2.2f));
                yield return Press("cafe.bowls", () => Holds() == CafeThing.CleanBowl);
                yield return Go(new Vector2(-1.75f, 2.2f), new Vector2(-1.75f, 0.2f));
                yield return Press("cafe.pot", () => Holds() == CafeThing.FullBowl);
                yield return Go(new Vector2(-1.75f, -2f), new Vector2(-0.1f, -1.8f));
                yield return Until(() => service.GuestAt(second) == CafeGuest.Waiting, 20f, "nobody waits at the big table");
                yield return Press("cafe.seat." + second, () => service.BowlAt(second) == CafeThing.FullBowl);
                Assert.IsTrue(service.PlayerServed(second));
                Assert.AreEqual(CafeThing.None, Holds());
                yield return Go(new Vector2(0.9f, -1.9f));
                yield return Until(() => service.CoinsAt(second) > 0, 15f, "he never paid");
                yield return Go(new Vector2(-0.1f, -1.8f));
                yield return Press("cafe.seat." + second, () => Holds() == CafeThing.Coins);
                yield return Go(new Vector2(1.15f, -1.8f), new Vector2(2.05f, 0.1f));
                yield return Press("cafe.till", () => Holds() == CafeThing.None);
                yield return Go(new Vector2(1.15f, -1.8f), new Vector2(-0.1f, -1.8f));
                yield return Press("cafe.seat." + second, () => Holds() == CafeThing.EatenBowl);
                yield return Go(new Vector2(-1.75f, -2f), new Vector2(-1.75f, 2.2f), new Vector2(0.02f, 2.2f));
                yield return Press("cafe.sink", () => Holds() == CafeThing.None);
                Assert.AreEqual(1, service.ServedByPlayer);
                CollectionAssert.Contains(said, lines.Of("npc.rene_chiasson"));
                CollectionAssert.Contains(said, lines.FirstServed);
                rolling = false;
                // His own bowl, as at the end of the breakfasts.
                _house.Def.Serving.MealFromHour = 0f;
                yield return Go(new Vector2(-1.75f, 2.2f), new Vector2(-1.75f, -2f), new Vector2(1.15f, -1.8f), new Vector2(1.25f, 0.1f));
                yield return Until(() => service.MealOnCounter, 45f, "she set him no bowl");
                after.Once = () => Save(output, "his-bowl");
                CollectionAssert.Contains(said, lines.HisMeal);
                yield return Press("cafe.counter", () => Holds() == CafeThing.FullBowl);
                yield return Press("cafe.carried", () => serving.PlayerEats);
                Assert.IsTrue(HandActs.FigureOf(InteractActorProbe.Current).TryWay(out string eats, out bool shown) && shown, "his arm does not move");
                Assert.AreEqual(_house.Def.Serving.EatWay, eats);
                for (int i = 0; i < 8; i++)
                {
                    string name = "eats-" + i;
                    after.Once = () => Save(output, name);
                    yield return new WaitForSeconds(0.32f);
                }
                yield return Until(() => Holds() == CafeThing.EatenBowl, 12f, "he never ate it");
                Assert.AreEqual(1, meals, "he was not fed once");
            }
            finally
            {
                _house.Def.Serving.MealFromHour = mealHour;
                EventBus.Unsubscribe<AmbientSpeechRequested>(Hears);
                EventBus.Unsubscribe<AteFood>(Eats);
                walker.ConfigureWalkInput(own);
                InputSystem.RemoveDevice(keys);
                InputSystem.RemoveDevice(pad);
                InputSystem.settings = settings;
                Object.Destroy(always);
                ActiveControlDevice.Reset();
                Object.DestroyImmediate(after.gameObject);
                Object.DestroyImmediate(picture);
            }
        }

        void Cut(string output, string name, int number, Texture2D picture)
        {
            int x0 = (_stage.Width - picture.width) / 2, y0 = (_stage.Height - picture.height) / 2, row = picture.width * 4;
            SortingGroup.UpdateAllSortingGroups();
            byte[] all = _stage.Capture();
            var cut = new byte[row * picture.height];
            for (int y = 0; y < picture.height; y++)
                System.Buffer.BlockCopy(all, ((y0 + y) * _stage.Width + x0) * 4, cut, y * row, row);
            picture.LoadRawTextureData(cut);
            File.WriteAllBytes(Path.Combine(output, $"{name}_{number:0000}.png"), picture.EncodeToPNG());
        }

        IEnumerator Film(string output, float fromSecond, float seconds, System.Func<int> number)
        {
            const int Wide = 384, High = 216;
            Time.timeScale = 1f;
            _clock.SeekTo(2.0 * _clock.Config.SecondsPerDay + fromSecond - 3f);
            for (int i = 0; i < 180; i++) yield return null;
            var picture = new Texture2D(Wide, High, TextureFormat.RGBA32, false);
            int x0 = (_stage.Width - Wide) / 2, y0 = (_stage.Height - High) / 2;
            var cut = new byte[Wide * High * 4];
            for (int i = 0; i < seconds * 60f; i++)
            {
                yield return null;
                if (i % 2 == 1) continue;
                SortingGroup.UpdateAllSortingGroups();
                byte[] all = _stage.Capture();
                for (int y = 0; y < High; y++)
                    System.Buffer.BlockCopy(all, ((y0 + y) * _stage.Width + x0) * 4, cut, y * Wide * 4, Wide * 4);
                picture.LoadRawTextureData(cut);
                File.WriteAllBytes(Path.Combine(output, $"frame_{number():0000}.png"), picture.EncodeToPNG());
            }
            Object.DestroyImmediate(picture);
        }

        IEnumerator Shoot(GameClock clock, string output, string name, Vector2 at, int day, float hour)
        {
            Time.timeScale = 1f;
            _stage.Camera.transform.position = new Vector3(at.x, at.y, _stage.Camera.transform.position.z);
            clock.SeekTo((day + hour / 24.0) * clock.Config.SecondsPerDay);
            for (int i = 0; i < 120; i++) yield return null;
            Time.timeScale = 0f;
            foreach (var cycle in Object.FindObjectsByType<DayNightController>(FindObjectsSortMode.None))
                typeof(DayNightController).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(cycle, null);
            if (MoodGradeDirector.Instance != null) MoodGradeDirector.Instance.Tick();
            for (int i = 0; i < 4; i++) yield return null;
            Save(output, name);
            Time.timeScale = 1f;
        }

        IEnumerator Settle()
        {
            Time.timeScale = 1f;
            for (int i = 0; i < 30; i++) yield return null;
            Time.timeScale = 0f;
            for (int i = 0; i < 4; i++) yield return null;
        }

        /// <summary>World bounds in the picture's own pixels, from its top-left corner.</summary>
        Rect OnScreen(Bounds b)
        {
            Vector3 lo = _stage.Camera.WorldToViewportPoint(b.min), hi = _stage.Camera.WorldToViewportPoint(b.max);
            return Rect.MinMaxRect(lo.x * _stage.Width, lo.y * _stage.Height, hi.x * _stage.Width, hi.y * _stage.Height);
        }

        Color32[] Pixels()
        {
            SortingGroup.UpdateAllSortingGroups();
            var texture = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(_stage.Capture());
            texture.Apply();
            Color32[] all = texture.GetPixels32();
            Object.DestroyImmediate(texture);
            return all;
        }

        /// <summary>The largest change of a 16-pixel block's mean colour between two pictures: over the blocks wholly inside
        /// <paramref name="box"/>, or over those that touch neither box.</summary>
        float Furthest(Color32[] a, Color32[] b, Rect box, Rect also, bool inside, out string where)
        {
            const int block = 16;
            float worst = 0f;
            where = "";
            for (int y = 0; y + block <= _stage.Height; y += block)
            for (int x = 0; x + block <= _stage.Width; x += block)
            {
                var cell = new Rect(x, y, block, block);
                if (inside ? !(box.Contains(cell.min) && box.Contains(cell.max)) : box.Overlaps(cell) || also.Overlaps(cell)) continue;
                float r = 0f, g = 0f, l = 0f;
                for (int j = 0; j < block; j++)
                for (int i = 0; i < block; i++)
                {
                    Color32 p = a[(y + j) * _stage.Width + x + i], q = b[(y + j) * _stage.Width + x + i];
                    r += p.r - q.r; g += p.g - q.g; l += p.b - q.b;
                }
                float most = Mathf.Max(Mathf.Abs(r), Mathf.Abs(g), Mathf.Abs(l)) / (block * block);
                if (most <= worst) continue;
                worst = most;
                where = $"{x},{y} from the bottom left: {r / 256f:0.0} {g / 256f:0.0} {l / 256f:0.0}";
            }
            Debug.Log($"[BigPotPlates] furthest block {(inside ? "in the room" : "outside")}: {worst:0.00} at {where}");
            return worst;
        }

        void Save(string output, string name)
        {
            SortingGroup.UpdateAllSortingGroups();
            var texture = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(_stage.Capture());
            texture.Apply();
            File.WriteAllBytes(Path.Combine(output, name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (!_capturing) yield break;
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            Time.timeScale = 1f;
            Time.captureDeltaTime = _previousCapture;
            LogAssert.ignoreFailingMessages = false;
            ShellRestart.DestroyPersistentCore();
            ShellFlow.Reset();
            GameServices.Save = _previousSave;
            _capturing = false;
            yield return null;
        }
    }
}
