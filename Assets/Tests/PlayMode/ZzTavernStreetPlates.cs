using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The tavern street, stage 1, in play.</b> An evidence run only, by name, into the folder named by
    /// <c>HH_MEDIA_DIR</c> (<c>HH_TS_TAG</c> names the files, before or after); ignored everywhere else (CI has no
    /// graphics device). The tavern-quarter study's three key frames on its day at the game lens, at 13:00, dusk and
    /// night, with the plain-ground shares measured the study's way; and, once the street stands, a villager and the
    /// player each in front of and behind the woodshed, the net loft and the cedar. The save is never written (a no-op
    /// save stands in) and the real save's redirect is asserted first.
    /// </summary>
    public partial class ZzTavernStreetPlates
    {
        const string Scene = "StPeters";
        const string PlateDir = "zz-tavern-street";
        const string DirEnv = "HH_MEDIA_DIR";
        const string TagEnv = "HH_TS_TAG";
        const string StreetRoot = "StPetersTavernStreet";
        const int Fps = 60;
        const int W = 1920, H = 1080;
        const int Timeout = 3_600_000;
        const int StudyDay = 1101;
        /// <summary>The game lens: 1080 px at 3 px per art pixel and 32 art pixels a metre.</summary>
        const float GameLens = 1080f / (3f * 32f);
        static readonly float[] KeyHours = { 13f, 20f, 21f, 22.5f };
        static readonly (string name, Vector2 at)[] KeyFrames =
        {
            ("k1-tavern-front", new Vector2(-7.25f, 7f)),
            ("k2-green", new Vector2(3f, 6f)),
            ("k3-south-road", new Vector2(-20f, 5f)),
        };
        /// <summary>Walker spots: the piece, the camera, in front (south of its foot), behind (north of it).</summary>
        static readonly (string piece, Vector2 cam, Vector2 front, Vector2 behind)[] Walks =
        {
            ("woodshed", new Vector2(-17.3f, 9f), new Vector2(-17.6f, 5.7f), new Vector2(-17.6f, 9.5f)),
            ("net_loft", new Vector2(-30f, 9f), new Vector2(-29f, 5.6f), new Vector2(-30.6f, 10.4f)),
            ("white_cedar", new Vector2(-16.3f, 7.5f), new Vector2(-16.1f, 4.7f), new Vector2(-16.0f, 6.05f)),
        };

        sealed class PlateSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        WharfNightStage _stage;
        bool _loadedAny, _introOnEntry;
        ISaveService _saveBefore;
        bool _saveSwapped;
        HiddenHarbours.Environment.EnvironmentService _env;
        IGameClock _clock;
        PlayerWalkController _player;
        Rigidbody2D _playerBody;
        CameraFollow _follow;
        RenderTexture _rt;
        Texture2D _read, _out;
        Color32[] _pixels, _pixA, _pixB;
        string _dir, _tag;
        readonly StringBuilder _log = new StringBuilder();
        double _spd;
        GameObject _anchor;
        bool _hidePlayer;
        readonly List<Behaviour> _playerShadows = new List<Behaviour>();
        VillagerRoutine _parked;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
            if (_parked != null) { _parked.enabled = true; _parked = null; }
            TreeSeasonBridge.ClearOverride();
            FoliageSnowBridge.ClearOverride();
            ShowThePlayer();
            if (_env != null) { _env.DevForceSeaState = false; _env = null; }
            if (_saveSwapped) { GameServices.Save = _saveBefore; _saveSwapped = false; }
            if (_read != null) Object.DestroyImmediate(_read);
            if (_out != null) Object.DestroyImmediate(_out);
            _read = null; _out = null; _pixels = null; _pixA = null; _pixB = null;
            if (_rt != null)
            {
                if (_stage?.Camera != null && _stage.Camera.targetTexture == _rt) _stage.Camera.targetTexture = null;
                _rt.Release();
                Object.DestroyImmediate(_rt);
                _rt = null;
            }
            _player = null; _playerBody = null; _clock = null; _follow = null; _anchor = null;
            if (_stage != null) { yield return _stage.TearDown(); _stage = null; }
            if (!_loadedAny) yield break;
            GameServices.Reset();
            GameServices.OpeningCinematicRunning = _introOnEntry;
            ShellFlow.Reset();
            InteractionGate.Reset();
            _loadedAny = false;
            yield return null;
        }

        [UnityTest, Timeout(Timeout), Explicit("evidence run; by name only")]
        public IEnumerator Zz_TavernStreet_KeyFrames_AndWalkers()
        {
            yield return Begin();
            var cover = new StringBuilder("frame,hour,state,trees,plants,props,buildings,plainGround\n");
            foreach (var (name, at) in KeyFrames)
                foreach (float h in KeyHours)
                {
                    yield return Frame(at, h, new Vector2(60f, 30f), true);
                    if (h > 20.75f)
                    {
                        // Night as first taken (40 frames after the seek), then after the lamps' own real-second
                        // check has had time to run (TavernDef.CheckRealSeconds), as a player arriving would see.
                        SaveFrame(Path.Combine(_dir, $"{name}_{Tag(h)}_{_tag}-quick.png"));
                        Note($"{name} {Tag(h)} quick: {LampState()}");
                        yield return Settle();
                        Note($"{name} {Tag(h)} settled: {LampState()}");
                    }
                    string png = $"{name}_{Tag(h)}_{_tag}.png";
                    SaveFrame(Path.Combine(_dir, png));
                    yield return Coverage(name, Tag(h), _tag, cover);
                    Note($"{png}: view {ViewRect()}; in view {WhoIsInView()}");
                }
            File.WriteAllText(Path.Combine(_dir, $"coverage-{_tag}.csv"), cover.ToString());

            GameObject street = GameObject.Find(StreetRoot);
            Note($"street root {(street != null ? street.transform.childCount + " pieces" : "absent")}");
            if (street != null)
            {
                // Pick a villager who is out and drawn at the walkers' hour (at night they are all indoors).
                yield return Frame(Walks[0].cam, 13f, new Vector2(60f, 30f), true);
                VillagerRoutine walker = null;
                foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None))
                    if (v.Routine != null && Drawn(v)) { walker = v; break; }
                Assert.IsNotNull(walker, "no villager drawn to stand in");
                foreach (var (piece, cam, front, behind) in Walks)
                {
                    Transform t = street.transform.Find(piece);
                    Note($"{piece}: {(t != null ? Pt(t.position) : "missing")}");
                    foreach (var (side, spot) in new[] { ("front", front), ("behind", behind) })
                    {
                        yield return Frame(cam, 13f, spot, false);
                        PutThePlayerAt(spot);
                        for (int i = 0; i < 10; i++) yield return null;
                        SaveFrame(Path.Combine(_dir, $"walk-player-{piece}-{side}_{_tag}.png"));
                        Note($"player {side} of {piece} at {Pt(_player.transform.position)} (asked {Pt(spot)}), order {OrderOf(_player.gameObject)}");

                        yield return Frame(cam, 13f, new Vector2(60f, 30f), true);
                        Park(walker, spot);
                        for (int i = 0; i < 10; i++) { Park(walker, spot); yield return null; }
                        SaveFrame(Path.Combine(_dir, $"walk-villager-{piece}-{side}_{_tag}.png"));
                        Note($"{walker.Routine.Id} {side} of {piece} at {Pt(walker.transform.position)}, order {OrderOf(walker.gameObject)}");
                        walker.enabled = true;
                        _parked = null;
                    }
                }
            }
            Flush();
        }

        /// <summary>Behind a building, with the walker's cast shadow on and then off: whether the dark figure over
        /// the roof is that shadow, and whether the tavern and a village house show the same.</summary>
        [UnityTest, Timeout(Timeout), Explicit("evidence run; by name only")]
        public IEnumerator Zz_TavernStreet_ShadowBehindBuildings()
        {
            yield return Begin();
            var spots = new List<(string name, Vector2 at)>
            {
                ("woodshed", new Vector2(-17.6f, 9.5f)),
                ("tavern", new Vector2(-7.25f, 12.2f)),
            };
            foreach (BuildingInterior b in Object.FindObjectsByType<BuildingInterior>(FindObjectsSortMode.None))
            {
                string n = b.name.ToLowerInvariant();
                if (!(n.Contains("saltbox") || n.Contains("farmhouse") || n.Contains("cottage") || n.Contains("gable"))) continue;
                Vector2[] c = b.Footprint.Corners();
                float top = float.MinValue; foreach (Vector2 v in c) top = Mathf.Max(top, v.y);
                spots.Add(("house-" + b.name, new Vector2(b.Footprint.Centre.x, top + 0.6f)));
                break;
            }
            foreach (float h in new[] { 13f, 17f })
                foreach (var (name, at) in spots)
                {
                    yield return Frame(at + new Vector2(0f, -2.5f), h, at, false);
                    PutThePlayerAt(at);
                    for (int i = 0; i < 10; i++) yield return null;
                    SaveFrame(Path.Combine(_dir, $"shadow-{name}-{Tag(h)}-on_{_tag}.png"));
                    var shadows = new List<Behaviour>();
                    var orders = new StringBuilder();
                    foreach (SpriteShadow sh in _player.GetComponentsInChildren<SpriteShadow>(true))
                        if (sh.enabled) { shadows.Add(sh); sh.enabled = false; }
                    foreach (SpriteRenderer r in _player.GetComponentsInChildren<SpriteRenderer>(true))
                        if (r.name.StartsWith("SpriteShadow")) orders.Append($"{r.name}:{r.sortingLayerName}/{r.sortingOrder}/{(r.enabled ? "on" : "off")} ");
                    for (int i = 0; i < 10; i++) yield return null;
                    SaveFrame(Path.Combine(_dir, $"shadow-{name}-{Tag(h)}-off_{_tag}.png"));
                    foreach (Behaviour sh in shadows) if (sh != null) sh.enabled = true;
                    Note($"shadow {name} {Tag(h)} player at {Pt(_player.transform.position)} order {OrderOf(_player.gameObject)}; shadow renderers {orders}");
                }
            Flush();
        }

        /// <summary>Stage 2, Basil's house: the tavern front and the south road at 13:00, 20:00 and 22:30 (240 frames
        /// after each jump) with the plain-ground shares; his door close up; his room with the player in it, by day and
        /// with him home; Basil leaving at 05:00 and coming home after 23:00; the sage cottage with Junior home alone.</summary>
        [UnityTest, Timeout(Timeout), Explicit("evidence run; by name only")]
        public IEnumerator Zz_TavernStreet_BasilsHouse()
        {
            yield return Begin();
            var cover = new StringBuilder("frame,hour,state,trees,plants,props,buildings,plainGround\n");
            foreach (var (name, at) in new[] { KeyFrames[0], KeyFrames[2] })
                foreach (float h in new[] { 13f, 20f, 22.5f })
                {
                    yield return Frame(at, h, new Vector2(60f, 30f), true);
                    yield return Settle();
                    string png = $"basil-{name}_{Tag(h)}_{_tag}.png";
                    SaveFrame(Path.Combine(_dir, png));
                    yield return Coverage(name, Tag(h), _tag, cover);
                    Note($"{png}: view {ViewRect()}; in view {WhoIsInView()}; {LampState()}");
                }
            File.WriteAllText(Path.Combine(_dir, $"basil-coverage-{_tag}.csv"), cover.ToString());

            GameObject street = GameObject.Find(StreetRoot);
            Assert.IsNotNull(street, "no tavern street");
            Transform houseT = street.transform.Find("basil_house");
            Assert.IsNotNull(houseT, "no basil_house under the street");
            BuildingInterior house = houseT.GetComponent<BuildingInterior>();
            Assert.IsNotNull(house, "basil_house has no inside");
            Vector2 door = house.DoorWorld;
            Note($"house at {Pt(houseT.position)}, door {Pt(door)}, centre {Pt(house.Footprint.Centre)}");

            VillagerRoutine basil = null, junior = null;
            foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None))
            {
                string id = v.Routine != null ? v.Routine.Id : v.name;
                if (id.Contains("basil")) basil = v;
                else if (id.Contains("junior")) junior = v;
            }
            Assert.IsNotNull(basil, "no Basil");

            foreach (float h in new[] { 13f, 20f })
            {
                yield return Frame(door + new Vector2(0f, 1.2f), h, new Vector2(60f, 30f), true);
                yield return Camera(door + new Vector2(0f, 1.2f), GameLens * 0.5f);
                yield return Settle();
                SaveFrame(Path.Combine(_dir, $"basil-door_{Tag(h)}_{_tag}.png"));
            }

            Vector2 inside = house.Footprint.Centre + (door - house.Footprint.Centre) * 0.45f;
            foreach (float h in new[] { 13f, 23.75f })
            {
                yield return Frame(house.Footprint.Centre, h, inside, false);
                PutThePlayerAt(inside);
                yield return Settle();
                PutThePlayerAt(inside);
                for (int i = 0; i < 20; i++) yield return null;
                SaveFrame(Path.Combine(_dir, $"basil-room-ground_{Tag(h)}_{_tag}.png"));
                Note($"room {Tag(h)}: player {Pt(_player.transform.position)} inside {house.IsInside}; Basil at {Pt(basil.transform.position)} " +
                     $"in his house {house.Footprint.Contains(basil.transform.position, 0f)} drawn {Drawn(basil)}");
            }

            // Leaving: from just before 05:00, a frame every second of play until he is 8 m from his door.
            yield return Frame(door + new Vector2(0f, -1.5f), 4.9f, new Vector2(60f, 30f), true);
            yield return Settle();
            Note($"{Tag(HourNow())} Basil at {Pt(basil.transform.position)} in his house {house.Footprint.Contains(basil.transform.position, 0f)}");
            for (int s = 0, shot = 0; s < 240 && shot < 8; s++)
            {
                for (int i = 0; i < Fps; i++) { yield return null; ForceHidden(); }
                float away = Vector2.Distance(basil.transform.position, door);
                Note($"leave t+{s}s {Tag(HourNow())}: Basil {Pt(basil.transform.position)} {(basil.Pose.Walking ? "walking" : "still")} drawn {Drawn(basil)} {away:0.0} m from door");
                if (Drawn(basil) && away < 9f && s % 2 == 0) SaveFrame(Path.Combine(_dir, $"basil-leaving-{shot++}_{_tag}.png"));
                if (away > 9f) break;
            }

            // Coming home: from 23:00 he walks from the tavern's stage; a frame every 2 s until he is inside.
            yield return Frame(door + new Vector2(5f, -1.5f), 23f, new Vector2(60f, 30f), true);
            for (int s = 0, shot = 0; s < 300; s++)
            {
                for (int i = 0; i < Fps; i++) { yield return null; ForceHidden(); }
                bool home = house.Footprint.Contains(basil.transform.position, 0f);
                Note($"home t+{s}s {Tag(HourNow())}: Basil {Pt(basil.transform.position)} {(basil.Pose.Walking ? "walking" : "still")} drawn {Drawn(basil)} home {home}");
                if (s % 2 == 0 && shot < 10 && ViewRect().Contains(basil.transform.position))
                    SaveFrame(Path.Combine(_dir, $"basil-coming-home-{shot++}_{_tag}.png"));
                if (home) { SaveFrame(Path.Combine(_dir, $"basil-home-in_{_tag}.png")); break; }
            }

            // The sage cottage at night: the player inside, Junior home, Basil not.
            BuildingInterior sage = null;
            foreach (BuildingInterior b in Object.FindObjectsByType<BuildingInterior>(FindObjectsSortMode.None))
                if (b.name.ToLowerInvariant().Contains("sage")) { sage = b; break; }
            Assert.IsNotNull(sage, "no sage cottage");
            Vector2 sIn = sage.Footprint.Centre + (sage.DoorWorld - sage.Footprint.Centre) * 0.45f;
            yield return Frame(sage.Footprint.Centre, 23.75f, sIn, false);
            PutThePlayerAt(sIn);
            yield return Settle();
            PutThePlayerAt(sIn);
            for (int i = 0; i < 20; i++) yield return null;
            SaveFrame(Path.Combine(_dir, $"sage-cottage-junior_{Tag(23.75f)}_{_tag}.png"));
            var who = new StringBuilder();
            foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None))
                if (sage.Footprint.Contains(v.transform.position, 0f)) who.Append(v.name).Append(' ');
            Note($"sage cottage {sage.name} at 23:45 holds: {who}(Junior {(junior != null ? Pt(junior.transform.position) : "absent")}, Basil {Pt(basil.transform.position)})");
            Flush();
        }

        /// <summary>The tavern front, the south road and Basil's door at 13:00 and 20:00 (240 frames after each jump).</summary>
        [UnityTest, Timeout(Timeout), Explicit("evidence run; by name only")]
        public IEnumerator Zz_TavernStreet_BasilFrames()
        {
            yield return Begin();
            var cover = new StringBuilder("frame,hour,state,trees,plants,props,buildings,plainGround\n");
            Vector2 door = new Vector2(-24f, 5.88f);
            foreach (float h in new[] { 13f, 20f })
            {
                foreach (var (name, at) in new[] { KeyFrames[0], KeyFrames[2] })
                {
                    yield return Frame(at, h, new Vector2(60f, 30f), true);
                    yield return Settle();
                    SaveFrame(Path.Combine(_dir, $"basil-{name}_{Tag(h)}_{_tag}.png"));
                    yield return Coverage(name, Tag(h), _tag, cover);
                }
                yield return Frame(door + new Vector2(0f, 1.2f), h, new Vector2(60f, 30f), true);
                yield return Camera(door + new Vector2(0f, 1.2f), GameLens * 0.5f);
                yield return Settle();
                SaveFrame(Path.Combine(_dir, $"basil-door_{Tag(h)}_{_tag}.png"));
            }
            File.WriteAllText(Path.Combine(_dir, $"basil-coverage-{_tag}.csv"), cover.ToString());
            Flush();
        }

        /// <summary>Stage 3, the kit pieces: the tavern front, the south road and the meadow south of it at 13:00, 20:00
        /// and 22:30 (240 frames after each jump) with the plain-ground shares; the stone walks close up at both doors;
        /// the player and a villager behind the road hedge and behind the apple tree; the tree in autumn; the smokehouse
        /// close up by day and at dusk. Taken the same way before the pieces stand and after. The apple is the pass-6
        /// tree now: its autumn is its fall state, pinned through the season driver.</summary>
        [UnityTest, Timeout(Timeout), Explicit("evidence run; by name only")]
        public IEnumerator Zz_TavernStreet_Stage3()
        {
            yield return Begin();
            var cover = new StringBuilder("frame,hour,state,trees,plants,props,buildings,plainGround\n");
            var frames = new[] { KeyFrames[0], KeyFrames[2], ("k4-south-meadow", new Vector2(-21f, 0.5f)) };
            foreach (var (name, at) in frames)
                foreach (float h in new[] { 13f, 20f, 22.5f })
                {
                    yield return Frame(at, h, new Vector2(60f, 30f), true);
                    yield return Settle();
                    string png = $"s3-{name}_{Tag(h)}_{_tag}.png";
                    SaveFrame(Path.Combine(_dir, png));
                    yield return Coverage(name, Tag(h), _tag, cover);
                    Note($"{png}: view {ViewRect()}; in view {WhoIsInView()}; {LampState()}");
                }
            File.WriteAllText(Path.Combine(_dir, $"s3-coverage-{_tag}.csv"), cover.ToString());

            foreach (var (name, at) in new[] { ("walk-basil", new Vector2(-24f, 4.4f)),
                                               ("smokehouse", new Vector2(-15.6f, -1.4f)) })
                foreach (float h in name == "smokehouse" ? new[] { 13f, 20f } : new[] { 13f })
                {
                    yield return Frame(at, h, new Vector2(60f, 30f), true);
                    yield return Camera(at, GameLens * 0.5f);
                    yield return Settle();
                    SaveFrame(Path.Combine(_dir, $"s3-{name}_{Tag(h)}_{_tag}.png"));
                }

            // The tree in autumn (the season pinned for the frame, then given back to the clock).
            Vector2 treeCam = AppleFoot + new Vector2(0f, 1.4f);
            TreeStateRenderer apple = TheOldApple();
            yield return Frame(treeCam, 13f, new Vector2(60f, 30f), true);
            TreeSeasonBridge.OverrideDay(DayIn(apple, "fall"));
            yield return Camera(treeCam, GameLens * 0.5f);
            yield return Settle();
            SaveFrame(Path.Combine(_dir, $"s3-apple-autumn_{Tag(13f)}_{_tag}.png"));
            TreeSeasonBridge.OverrideDay(DayIn(apple, "summer"));
            for (int i = 0; i < 3; i++) yield return null;
            SaveFrame(Path.Combine(_dir, $"s3-apple-summer_{Tag(13f)}_{_tag}.png"));
            TreeSeasonBridge.ClearOverride();

            // Behind the hedge and behind the tree: the player, then a villager parked on the same spot.
            yield return Frame(KeyFrames[2].at, 13f, new Vector2(60f, 30f), true);
            VillagerRoutine walker = null;
            foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None))
                if (v.Routine != null && Drawn(v)) { walker = v; break; }
            foreach (var (piece, cam, behind) in new[]
                     {
                         ("hedge", new Vector2(-20.6f, 4.6f), new Vector2(-20.6f, 4.15f)),
                         ("apple", AppleFoot + new Vector2(0f, 1.6f), AppleFoot + new Vector2(0.1f, 0.65f)),
                     })
            {
                yield return Frame(cam, 13f, behind, false);
                yield return Camera(cam, GameLens * 0.5f);
                PutThePlayerAt(behind);
                for (int i = 0; i < 10; i++) yield return null;
                SaveFrame(Path.Combine(_dir, $"s3-behind-{piece}-player_{_tag}.png"));
                Note($"player behind {piece} at {Pt(_player.transform.position)} (asked {Pt(behind)}), order {OrderOf(_player.gameObject)}");
                if (walker == null) continue;
                yield return Frame(cam, 13f, new Vector2(60f, 30f), true);
                yield return Camera(cam, GameLens * 0.5f);
                Park(walker, behind);
                for (int i = 0; i < 10; i++) { Park(walker, behind); yield return null; }
                SaveFrame(Path.Combine(_dir, $"s3-behind-{piece}-villager_{_tag}.png"));
                Note($"{walker.Routine.Id} behind {piece} at {Pt(walker.transform.position)}, order {OrderOf(walker.gameObject)}");
                walker.enabled = true;
                _parked = null;
            }
            GameObject street = GameObject.Find(StreetRoot);
            Note($"street root {(street != null ? street.transform.childCount + " pieces" : "absent")}");
            Flush();
        }

        /// <summary>The old apple's foot (the street builder's <c>old_apple</c> piece).</summary>
        static readonly Vector2 AppleFoot = new Vector2(-27.6f, -2.7f);

        /// <summary>The pass-6 old apple standing in the street, read from the scene.</summary>
        static TreeStateRenderer TheOldApple()
        {
            foreach (TreeStateRenderer t in Object.FindObjectsByType<TreeStateRenderer>(FindObjectsSortMode.None))
                if (t.Species != null && t.Species.SpeciesKey == "AppleTree") return t;
            Assert.Fail("no pass-6 apple in the scene");
            return null;
        }

        /// <summary>The middle of the run of days on which this tree stands wholly in <paramref name="state"/> (not
        /// turning), on the game's year and its own number: the day the season driver is pinned to for its picture.</summary>
        static double DayIn(TreeStateRenderer tree, string state)
        {
            int year = TreeSeasonClock.YearDays(TreeSeasonBridge.DaysPerSeason);
            double u = TreeSeasonClock.TreeNumber(TreeSeasonBridge.WorldSeed, tree.PlacementKey);
            var days = new List<double>();
            for (double d = 0.5; d < year; d += 0.25)
            {
                TreeSeasonClock.TreeLook look = TreeSeasonClock.LookAt(tree.Species, d, u, year);
                if (look.State == state && look.FromRow == look.ToRow) days.Add(d);   // not turning: both rows the same
            }
            Assert.Greater(days.Count, 0, $"the apple is never wholly {state}");
            // the longest unbroken run (bare comes twice a year, at both ends of the table)
            int bestAt = 0, bestLen = 0;
            for (int i = 0; i < days.Count;)
            {
                int j = i;
                while (j + 1 < days.Count && days[j + 1] - days[j] < 0.3) j++;
                if (j - i + 1 > bestLen) { bestLen = j - i + 1; bestAt = i; }
                i = j + 1;
            }
            return days[bestAt + bestLen / 2];
        }

        /// <summary>The pass-6 old apple (phase 2): the south meadow's key frame at 13:00, 20:00 and 22:30 in summer
        /// (240 frames after each jump); the tree close up in blossom, fruit, peak, fall, bare and under snow at 13:00;
        /// the player and a villager behind its crown. The season is pinned through the driver and given back.</summary>
        [UnityTest, Timeout(Timeout), Explicit("evidence run; by name only")]
        public IEnumerator Zz_TavernStreet_OldApple()
        {
            yield return Begin();
            TreeStateRenderer apple = TheOldApple();
            Note($"apple at {Pt(apple.transform.position)}, variant {apple.Variant}, placement {apple.PlacementKey}, " +
                 $"order {apple.GetComponent<SpriteRenderer>().sortingOrder}");
            Vector2 k4 = new Vector2(-21f, 0.5f);
            foreach (float h in new[] { 13f, 20f, 22.5f })
            {
                yield return Frame(k4, h, new Vector2(60f, 30f), true);
                TreeSeasonBridge.OverrideDay(DayIn(apple, "summer"));
                FoliageSnowBridge.OverrideCoverage(0f);
                yield return Settle();
                string png = $"apple-k4-summer_{Tag(h)}_{_tag}.png";
                SaveFrame(Path.Combine(_dir, png));
                Note($"{png}: state {apple.Look.State} {apple.Look.Shape} turn {apple.Look.Turn:0.00}; {LampState()}");
            }

            Vector2 cam = AppleFoot + new Vector2(0f, 1.4f);
            foreach (string state in new[] { "blossom", "fruit", "peak", "fall", "bare", "snow" })
            {
                yield return Frame(cam, 13f, new Vector2(60f, 30f), true);
                double day = DayIn(apple, state == "snow" ? "bare" : state);
                TreeSeasonBridge.OverrideDay(day);
                FoliageSnowBridge.OverrideCoverage(state == "snow" ? 1f : 0f);
                yield return Camera(cam, GameLens * 0.5f);
                yield return Settle();
                string png = $"apple-close-{state}_{Tag(13f)}_{_tag}.png";
                SaveFrame(Path.Combine(_dir, png));
                Note($"{png}: day {day:0.00}, state {apple.Look.State} {apple.Look.Shape} rows {apple.Look.FromRow}->{apple.Look.ToRow} turn {apple.Look.Turn:0.00}");
            }
            // Pinned clear rather than given back: given back, the calendar's own cover for the study day is
            // published, and the summer frames behind the crown would carry snow.
            FoliageSnowBridge.OverrideCoverage(0f);

            // Behind the crown: the player, then a villager parked on the same spot, in summer leaf.
            Vector2 behind = AppleFoot + new Vector2(0.1f, 0.65f), close = AppleFoot + new Vector2(0f, 1.6f);
            yield return Frame(k4, 13f, new Vector2(60f, 30f), true);
            TreeSeasonBridge.OverrideDay(DayIn(apple, "summer"));
            VillagerRoutine walker = null;
            foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None))
                if (v.Routine != null && Drawn(v)) { walker = v; break; }
            yield return Frame(close, 13f, behind, false);
            yield return Camera(close, GameLens * 0.5f);
            PutThePlayerAt(behind);
            for (int i = 0; i < 10; i++) yield return null;
            SaveFrame(Path.Combine(_dir, $"apple-behind-player_{Tag(13f)}_{_tag}.png"));
            Note($"player behind the apple at {Pt(_player.transform.position)} (asked {Pt(behind)}), order {OrderOf(_player.gameObject)}");
            if (walker != null)
            {
                yield return Frame(close, 13f, new Vector2(60f, 30f), true);
                yield return Camera(close, GameLens * 0.5f);
                Park(walker, behind);
                for (int i = 0; i < 10; i++) { Park(walker, behind); yield return null; }
                SaveFrame(Path.Combine(_dir, $"apple-behind-villager_{Tag(13f)}_{_tag}.png"));
                Note($"{walker.Routine.Id} behind the apple at {Pt(walker.transform.position)}, order {OrderOf(walker.gameObject)}");
                walker.enabled = true;
                _parked = null;
            }
            else Note("no villager drawn to park behind the apple");
            TreeSeasonBridge.ClearOverride();
            Flush();
        }

        /// <summary>Which renderers draw at given points on and before Basil's house: path, sprite, sorting, position.</summary>
        [UnityTest, Timeout(Timeout), Explicit("evidence run; by name only")]
        public IEnumerator Zz_TavernStreet_BasilProbe()
        {
            yield return Begin();
            yield return Frame(new Vector2(-24f, 7.08f), 13f, new Vector2(60f, 30f), true);
            var points = new[]
            {
                ("roof-east", new Vector2(-20.55f, 9.4f)), ("blade-1175", new Vector2(-22.88f, 5.4f)),
                ("blade-1390", new Vector2(-21.76f, 5.4f)), ("blade-1475", new Vector2(-21.32f, 5.4f)),
                ("blade-1560", new Vector2(-20.88f, 5.4f)), ("blade-615", new Vector2(-25.8f, 5.4f)),
            };
            foreach (var (name, p) in points)
            {
                Note($"== {name} {Pt(p)}");
                foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                    Bounds b = r.bounds;
                    if (p.x < b.min.x || p.x > b.max.x || p.y < b.min.y || p.y > b.max.y) continue;
                    if (b.size.x * b.size.y > 400f) continue;
                    var sr = r as SpriteRenderer;
                    string path = r.name; for (Transform t = r.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
                    Note($"  {path} [{r.GetType().Name}] sprite {(sr != null && sr.sprite != null ? sr.sprite.name : "-")} " +
                         $"layer {r.sortingLayerName}/{r.sortingOrder} pos {Pt(r.transform.position)} bounds {Pt(b.min)}..{Pt(b.max)}");
                }
            }
            foreach (PlantField pf in Object.FindObjectsByType<PlantField>(FindObjectsSortMode.None))
            {
                var roots = new List<Vector2>();
                pf.CopyRootsTo(roots);
                foreach (var (name, p) in points)
                    foreach (Vector2 q in roots)
                        if (Mathf.Abs(q.x - p.x) < 0.6f && q.y < p.y + 0.3f && q.y > p.y - 3f)
                            Note($"  plant root near {name}: {Pt(q)} ({pf.name})");
            }
            Flush();
        }

        float HourNow() => (float)((_clock.TotalSeconds / _spd - StudyDay) * 24.0);

        IEnumerator Settle()
        {
            for (int i = 0; i < 240; i++) { yield return null; ForceHidden(); }
        }

        static string LampState()
        {
            var sb = new StringBuilder();
            foreach (TavernLamps t in Object.FindObjectsByType<TavernLamps>(FindObjectsSortMode.None))
                sb.Append($"tavern lamps lit {t.Lit}, flat lit {t.FlatLit}; ");
            int lights = 0, on = 0;
            foreach (Behaviour b in Object.FindObjectsByType<Behaviour>(FindObjectsSortMode.None))
                if (b.GetType().Name == "Light2D") { lights++; if (b.isActiveAndEnabled) on++; }
            sb.Append($"Light2D {on}/{lights} active");
            return sb.ToString();
        }

        void Park(VillagerRoutine v, Vector2 at)
        {
            _parked = v;
            v.enabled = false;
            v.transform.position = new Vector3(at.x, at.y, v.transform.position.z);
        }

        static string OrderOf(GameObject go)
        {
            var sb = new StringBuilder();
            foreach (SpriteRenderer r in go.GetComponentsInChildren<SpriteRenderer>())
                if (r.enabled) { sb.Append(r.sortingOrder); break; }
            return sb.Length > 0 ? sb.ToString() : "-";
        }

        // ------------------------------------------------------------------------------------------ the study's harness

        IEnumerator Begin()
        {
            string root = System.Environment.GetEnvironmentVariable(DirEnv);
            if (string.IsNullOrEmpty(root)) Assert.Ignore($"films only into a folder named by {DirEnv}");
            WharfNightStage.RequireAGraphicsDevice();
            _tag = System.Environment.GetEnvironmentVariable(TagEnv) ?? "plate";
            LogAssert.ignoreFailingMessages = true;
            string active = SaveStore.ActivePath;
            Assert.AreNotEqual(Path.GetFullPath(SaveStore.DefaultPath), Path.GetFullPath(active), "the real save must never be active");
            Assert.IsTrue(Path.GetFullPath(active).StartsWith(@"D:\hh-boxes\", System.StringComparison.OrdinalIgnoreCase), "save not box-local: " + active);
            _dir = root;
            Directory.CreateDirectory(_dir);
            Note($"tag {_tag}; active save {active}");

            if (!_loadedAny) _introOnEntry = GameServices.OpeningCinematicRunning;
            _loadedAny = true;
            _saveBefore = GameServices.Save;
            GameServices.Save = new PlateSave();
            _saveSwapped = true;
            _stage = new WharfNightStage(Scene, PlateDir);
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None)) opening.enabled = false;
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();
            if (GameServices.Clock == null)
            {
                var live = Object.FindFirstObjectByType<HiddenHarbours.Environment.GameClock>();
                if (live != null) { GameServices.Clock = live; if (GameServices.Config == null) GameServices.Config = live.Config; }
            }
            _clock = GameServices.Clock;
            Assert.IsNotNull(_clock, "harness: no clock");
            Assert.IsNotNull(GameServices.Config, "harness: no config");
            _clock.IsHeld = false;
            _clock.IsPaused = false;
            _clock.TimeScale = 1f;
            _spd = GameServices.Config.SecondsPerDay;
            _env = GameServices.Environment as HiddenHarbours.Environment.EnvironmentService;
            Assert.IsNotNull(_env, "harness: no environment service");
            _env.DevForceSeaState = true;
            _env.DevSeaState01 = 0f;
            Note($"seed {_env.WorldSeed}; SecondsPerDay {_spd}; day {StudyDay}");
            for (int f = 0; f < 240 && _player == null; f++)
            {
                Transform published = GameServices.PlayerTransform;
                _player = published != null ? published.GetComponent<PlayerWalkController>() : null;
                if (_player == null) yield return null;
            }
            Assert.IsNotNull(_player, "harness: no on-foot player");
            _playerBody = _player.GetComponent<Rigidbody2D>();
            foreach (CameraFollow f in Object.FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
                if (f != null) _follow = f;
            Time.captureFramerate = Fps;
            yield return SeekHour(16f, 60);
        }

        double At(float hour) => (StudyDay + hour / 24.0) * _spd;

        IEnumerator SeekHour(float hour, int frames)
        {
            _clock.SeekTo(At(hour));
            for (int i = 0; i < frames; i++) { _clock.SeekTo(At(hour)); yield return null; ForceHidden(); }
        }

        void PutThePlayerAt(Vector2 at)
        {
            if (_playerBody != null) { _playerBody.linearVelocity = Vector2.zero; _playerBody.position = at; }
            Vector3 was = _player.transform.position;
            _player.transform.position = new Vector3(at.x, at.y, was.z);
        }

        IEnumerator Frame(Vector2 c, float h, Vector2 playerAt, bool hidePlayer)
        {
            HideThePlayer(hidePlayer);
            PutThePlayerAt(playerAt);
            yield return SeekHour(h - 0.05f, 20);
            PutThePlayerAt(playerAt);
            yield return Camera(c, GameLens);
            yield return SeekHour(h, 20);
        }

        IEnumerator Camera(Vector2 at, float worldHeight)
        {
            if (_rt == null)
            {
                yield return _stage.FrameOn(at);
                _rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGBHalf);
                _rt.Create();
                _stage.Camera.targetTexture = _rt;
            }
            if (_anchor == null) _anchor = _stage.Track(new GameObject("ClipAnchor"));
            _anchor.transform.position = new Vector3(at.x, at.y, 0f);
            _follow.Target = _anchor.transform;
            _follow.Smooth = 1000f;
            Time.timeScale = 1f;
            _follow.SetFraming(worldHeight, 0f);
            for (int f = 0; f < 20; f++) { yield return null; ForceHidden(); }
        }

        Rect ViewRect()
        {
            UnityEngine.Camera cam = _stage.Camera;
            float hh = cam.orthographicSize, hw = hh * cam.aspect;
            Vector2 c = cam.transform.position;
            return new Rect(c.x - hw, c.y - hh, 2 * hw, 2 * hh);
        }

        /// <summary>people / trees / plants / props / buildings / ground, as the study grouped them.</summary>
        static string Group(Renderer r, out bool skip)
        {
            skip = false;
            Bounds b = r.bounds;
            float area = b.size.x * b.size.y;
            if (r.GetComponentInParent<VillagerRoutine>() != null || r.GetComponentInParent<PlayerWalkController>() != null) return "people";
            if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) { skip = true; return ""; }
            if (r.GetComponentInParent<TreeTrunkAnchor>() != null || r.GetComponentInParent<TreeStateRenderer>() != null) return "trees";
            if (r.GetComponentInParent<GrassField>() != null) return "ground";
            if (r.GetComponentInParent<PlantField>() != null) return "plants";
            var sr = r as SpriteRenderer;
            if (sr != null && sr.sprite != null && sr.sprite.name.Contains("_atGreen")) return "plants";
            if (area > 600f) return "ground";
            if (r.GetComponentInParent<BuildingInterior>() != null || area >= 16f) return "buildings";
            return "props";
        }

        /// <summary>The study's pixel shares: render whole (people hidden), then hide trees, plants, props, buildings in
        /// turn; a pixel that changes belongs to what was just hidden; what never changes is plain ground.</summary>
        IEnumerator Coverage(string frame, string hour, string state, StringBuilder sb)
        {
            var groups = new Dictionary<string, List<Renderer>>
            {
                ["people"] = new List<Renderer>(), ["trees"] = new List<Renderer>(), ["plants"] = new List<Renderer>(),
                ["props"] = new List<Renderer>(), ["buildings"] = new List<Renderer>()
            };
            Rect v = ViewRect();
            v.yMax += 12f;
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || r.forceRenderingOff) continue;
                Bounds b = r.bounds;
                if (!v.Overlaps(new Rect(b.min.x, b.min.y, b.size.x, b.size.y))) continue;
                string g = Group(r, out bool skip);
                if (skip || !groups.ContainsKey(g)) continue;
                groups[g].Add(r);
            }
            foreach (Renderer r in groups["people"]) r.forceRenderingOff = true;
            Grab(ref _pixA);
            var share = new Dictionary<string, float>();
            var fields = new List<Behaviour>();
            foreach (string g in new[] { "trees", "plants", "props", "buildings" })
            {
                foreach (Renderer r in groups[g]) r.forceRenderingOff = true;
                if (g == "plants")
                {
                    foreach (PlantField pf in Object.FindObjectsByType<PlantField>(FindObjectsSortMode.None))
                        if (pf.enabled) { pf.enabled = false; fields.Add(pf); }
                    yield return null;
                }
                Grab(ref _pixB);
                share[g] = Diff(_pixA, _pixB);
                Color32[] t = _pixA; _pixA = _pixB; _pixB = t;
            }
            foreach (var kv in groups) foreach (Renderer r in kv.Value) if (r != null) r.forceRenderingOff = false;
            foreach (Behaviour b in fields) if (b != null) b.enabled = true;
            for (int i = 0; i < 3; i++) yield return null;
            ForceHidden();
            float rest = 1f - share["trees"] - share["plants"] - share["props"] - share["buildings"];
            sb.Append(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3:0.000},{4:0.000},{5:0.000},{6:0.000},{7:0.000}\n",
                frame, hour, state, share["trees"], share["plants"], share["props"], share["buildings"], rest));
            yield return null;
        }

        void Grab(ref Color32[] into)
        {
            Render();
            if (into == null || into.Length != _pixels.Length) into = new Color32[_pixels.Length];
            System.Array.Copy(_pixels, into, _pixels.Length);
        }

        static float Diff(Color32[] a, Color32[] b)
        {
            int n = 0;
            for (int i = 0; i < a.Length; i++)
                if (Mathf.Abs(a[i].r - b[i].r) > 6 || Mathf.Abs(a[i].g - b[i].g) > 6 || Mathf.Abs(a[i].b - b[i].b) > 6) n++;
            return n / (float)a.Length;
        }

        void Render()
        {
            UnityEngine.Camera cam = _stage.Camera;
            cam.Render();
            int w = _rt.width, h = _rt.height;
            if (_read == null) _read = new Texture2D(w, h, TextureFormat.RGBAFloat, false, true);
            if (_pixels == null) _pixels = new Color32[w * h];
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            _read.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            _read.Apply(false);
            RenderTexture.active = prev;
            Color[] px = _read.GetPixels();
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                c.r = Mathf.Clamp01(c.r); c.g = Mathf.Clamp01(c.g); c.b = Mathf.Clamp01(c.b);
                c = c.gamma;
                _pixels[i] = new Color32((byte)Mathf.RoundToInt(c.r * 255f), (byte)Mathf.RoundToInt(c.g * 255f),
                                         (byte)Mathf.RoundToInt(c.b * 255f), 255);
            }
        }

        void SaveFrame(string path)
        {
            Render();
            if (_out == null) _out = new Texture2D(_rt.width, _rt.height, TextureFormat.RGBA32, false);
            _out.SetPixels32(_pixels);
            _out.Apply(false);
            File.WriteAllBytes(path, _out.EncodeToPNG());
        }

        void HideThePlayer(bool hide)
        {
            _hidePlayer = hide;
            if (!hide) { ShowThePlayer(); return; }
            if (_playerShadows.Count == 0)
                foreach (SpriteShadow s in _player.GetComponentsInChildren<SpriteShadow>(true))
                    if (s.enabled) { s.enabled = false; _playerShadows.Add(s); }
            ForceHidden();
        }

        void ForceHidden()
        {
            if (_player == null || !_hidePlayer) return;
            foreach (Renderer r in _player.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;
        }

        void ShowThePlayer()
        {
            _hidePlayer = false;
            if (_player != null) foreach (Renderer r in _player.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = false;
            foreach (Behaviour s in _playerShadows) if (s != null) s.enabled = true;
            _playerShadows.Clear();
        }

        string WhoIsInView()
        {
            var sb = new StringBuilder();
            Rect view = ViewRect();
            foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None))
            {
                if (!view.Contains(v.transform.position) || !Drawn(v)) continue;
                sb.Append($"{v.name}[{(v.Pose.Walking ? "walking" : "still")} {Pt(v.transform.position)}] ");
            }
            return sb.ToString();
        }

        static bool Drawn(VillagerRoutine v)
        {
            foreach (Renderer r in v.GetComponentsInChildren<Renderer>()) if (r.enabled && r.gameObject.activeInHierarchy) return true;
            return false;
        }

        static string Tag(float h)
        {
            int m = Mathf.RoundToInt(Mathf.Repeat(h, 24f) * 60f);
            return $"{m / 60:00}{m % 60:00}";
        }

        static string Pt(Vector2 p) => string.Format(CultureInfo.InvariantCulture, "({0:0.00}, {1:0.00})", p.x, p.y);

        void Note(string s) => _log.AppendLine(s);

        void Flush()
        {
            if (_dir != null) File.WriteAllText(Path.Combine(_dir, $"log-{TestContext.CurrentContext.Test.Name}-{_tag}.txt"), _log.ToString(), new UTF8Encoding(false));
        }
    }
}
