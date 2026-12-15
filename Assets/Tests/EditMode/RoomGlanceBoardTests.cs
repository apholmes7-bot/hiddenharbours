using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The room notices</b> (<see cref="RoomGlanceBoard"/>): someone coming through a roofed room's door turns
    /// some heads to the doorway, each on its own chance and after its own short wait, never the one arriving and
    /// never a head an instrument or a pour pins; at most one regular raises his mug; the band's players glance at
    /// the lead on a bar line and the keeper at the stage. Every answer is a pure function of keys and the clock,
    /// and any roofed room works.
    /// </summary>
    public sealed class RoomGlanceBoardTests
    {
        // A room 6 m wide and 5 m deep whose doorway is the middle of its south wall, at the origin.
        sealed class Room : IRoofedRoom, IRoomDoorway
        {
            public Rect Floor;
            public Vector2 Door;
            public bool Covers(Vector2 world) => Floor.Contains(world);
            public SpriteRenderer ShownRoomSheet => null;
            public Vector2 DoorWorld => Door;
            public static Room At(Vector2 door) =>
                new Room { Door = door, Floor = new Rect(door.x - 3f, door.y + 0.2f, 6f, 5f) };
        }

        sealed class Rooms : RoomGlanceBoard.IRoomList
        {
            public readonly List<IRoofedRoom> Shown = new List<IRoofedRoom>();
            public int Count => Shown.Count;
            public IRoofedRoom Get(int index) => Shown[index];
        }

        sealed class Music : IMusicClock
        {
            public string MusicId => "music.test";
            public string VenueId { get; set; }
            public bool Playing { get; set; } = true;
            public float Bpm { get; set; } = 60f;
            public int BeatsPerBar => 3;
            public int LoopBeats => 48;
            public double Beat => BeatsSinceStart % LoopBeats;
            public double BeatsSinceStart { get; set; }
            public int BeatInBar => (int)(BeatsSinceStart % 3);
            public int Bar => (int)(Beat / 3);
            public long Passes => (long)(BeatsSinceStart / LoopBeats);
            public bool Captured => false;
            public double PhaseOver(double cycleBeats) => cycleBeats > 0 ? BeatsSinceStart / cycleBeats % 1d : 0d;
        }

        readonly List<Object> _made = new List<Object>();
        RoomGlanceDef _def;
        Rooms _rooms;
        Room _room;
        RoomGlanceBoard _board;

        T Make<T>() where T : ScriptableObject
        {
            var t = ScriptableObject.CreateInstance<T>();
            _made.Add(t);
            return t;
        }

        [SetUp]
        public void SetUp()
        {
            _def = Make<RoomGlanceDef>();
            _def.Id = "room_glances.test";
            _def.ArrivalGlanceChance = 1f;
            _def.StaggerMinSeconds = 0.2f;
            _def.StaggerMaxSeconds = 1.2f;
            _def.GlanceHoldSeconds = 1.5f;
            _def.GlanceEaseSeconds = 0.3f;
            _def.DoorReachMetres = 2f;
            _def.StaleSeconds = 1f;
            _def.MaxYawDegrees = 100f;
            _def.HeadPinnedClips = new[] { "playFiddle", "barPour" };
            _def.MugRaiseChance = 0f;
            _def.MugRaiseClip = "toast";
            _def.MugRaiseFromClips = new[] { "sitIdle", "drinkSeated" };
            _rooms = new Rooms();
            _room = Room.At(Vector2.zero);
            _rooms.Shown.Add(_room);
            _board = new RoomGlanceBoard(_def, _rooms);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made) Object.DestroyImmediate(o);
            _made.Clear();
            CharacterGlances.Restore();
        }

        bool Ask(string key, Vector2 at, string clip, double t, out CharacterGlance g) =>
            _board.TryGetGlance(key, new Vector3(at.x, at.y, 0f), clip, t, out g);

        // Seats people, then walks "npc.walker" from the step outside to just inside the door at t = 1.
        void SeatAndWalkIn(double until, params (string key, Vector2 at, string clip)[] seated)
        {
            for (double t = 0d; t <= 1.0001d; t += 0.1d)
            {
                foreach (var s in seated) Ask(s.key, s.at, s.clip, t, out _);
                Ask("npc.walker", t < 0.95d ? new Vector2(0f, -1f) : new Vector2(0f, 0.6f), null, t, out _);
            }
        }

        /// <summary>The first glance weight seen by <paramref name="key"/> over the next seconds, its start time and
        /// end time (NaN for never).</summary>
        (double start, double end, CharacterGlance g) Watch(string key, Vector2 at, string clip, double from, double to)
            => WatchAll(from, to, (key, at, clip))[key];

        /// <summary>Everyone named asks together through the span (the clock only runs forward).</summary>
        Dictionary<string, (double start, double end, CharacterGlance g)> WatchAll(
            double from, double to, params (string key, Vector2 at, string clip)[] people)
        {
            var result = new Dictionary<string, (double start, double end, CharacterGlance g)>();
            foreach (var p in people) result[p.key] = (double.NaN, double.NaN, default);
            for (double t = from; t <= to; t += 0.02d)
            {
                Ask("npc.walker", new Vector2(0f, 1.5f), null, t, out _);
                foreach (var p in people)
                {
                    bool on = Ask(p.key, p.at, p.clip, t, out CharacterGlance g) && g.Weight01 > 0f;
                    var r = result[p.key];
                    if (on && double.IsNaN(r.start)) { r.start = t; r.g = g; }
                    if (on) r.end = t;
                    result[p.key] = r;
                }
            }
            return result;
        }

        [Test]
        public void SomeoneWalksIn_ThePeopleInTheRoomTurnToTheDoor_ThenBack()
        {
            SeatAndWalkIn(1d, ("npc.seated", new Vector2(1f, 3f), "sitIdle"));
            Assert.AreEqual(1, _board.Arrivals.Count, "walking in through the door is one arrival");
            Assert.AreEqual("npc.walker", _board.Arrivals[0].ArriverKey);

            var (start, end, g) = Watch("npc.seated", new Vector2(1f, 3f), "sitIdle", 1.02d, 6d);
            Assert.IsFalse(double.IsNaN(start), "the seated villager turned to the door");
            Assert.AreEqual(Vector3.zero, g.TargetWorld, "toward the doorway");
            Assert.GreaterOrEqual(start - 1d, _def.StaggerMinSeconds - 0.03d);
            Assert.LessOrEqual(start - 1d, _def.StaggerMaxSeconds + 0.03d);
            Assert.That(end - start, Is.EqualTo(2d * _def.GlanceEaseSeconds + _def.GlanceHoldSeconds).Within(0.05d),
                "turned, held, and turned back");
            Assert.AreEqual(_def.MaxYawDegrees, g.MaxYawDegrees);
        }

        [Test]
        public void TheOneArriving_NeverTurnsToHisOwnArrival()
        {
            SeatAndWalkIn(1d, ("npc.seated", new Vector2(1f, 3f), "sitIdle"));
            for (double t = 1.02d; t < 5d; t += 0.02d)
                Assert.IsFalse(Ask("npc.walker", new Vector2(0f, 1.5f), null, t, out _), "at " + t);
        }

        [Test]
        public void AHeadAnInstrumentOrAPourPins_NeverTurns()
        {
            var fiddler = ("npc.fiddler", new Vector2(1f, 3f), "playFiddle");
            var keeper = ("npc.keeper", new Vector2(-2f, 3f), "barPour");
            var free = ("npc.free", new Vector2(-1f, 4f), "sitIdle");
            SeatAndWalkIn(1d, fiddler, keeper, free);
            var seen = WatchAll(1.02d, 5d, fiddler, keeper, free);
            Assert.IsTrue(double.IsNaN(seen["npc.fiddler"].start));
            Assert.IsTrue(double.IsNaN(seen["npc.keeper"].start));
            Assert.IsFalse(double.IsNaN(seen["npc.free"].start), "the one with a free head still turns");
        }

        [Test]
        public void ChanceZero_NobodyTurns()
        {
            _def.ArrivalGlanceChance = 0f;
            SeatAndWalkIn(1d, ("npc.seated", new Vector2(1f, 3f), "sitIdle"));
            Assert.IsTrue(double.IsNaN(Watch("npc.seated", new Vector2(1f, 3f), "sitIdle", 1.02d, 5d).start));
        }

        [Test]
        public void TheChance_IsPerPerson_AndNotEveryoneTurns()
        {
            const int people = 400;
            long arrival = RoomGlanceBoard.ArrivalIndex(12.5d, "npc.walker");
            int turned = 0;
            for (int i = 0; i < people; i++)
                if (RoomGlanceBoard.Glances(FigureKeyHash.Of("npc.person_" + i), arrival, 0.6f)) turned++;
            Assert.That(turned / (double)people, Is.EqualTo(0.6d).Within(0.08d));
        }

        [Test]
        public void TheWait_IsStaggered_InsideTheDataRange()
        {
            long arrival = RoomGlanceBoard.ArrivalIndex(12.5d, "npc.walker");
            var waits = new HashSet<double>();
            for (int i = 0; i < 50; i++)
            {
                double w = RoomGlanceBoard.StaggerSeconds(FigureKeyHash.Of("npc.person_" + i), arrival, _def);
                Assert.GreaterOrEqual(w, _def.StaggerMinSeconds);
                Assert.LessOrEqual(w, _def.StaggerMaxSeconds);
                waits.Add(System.Math.Round(w, 3));
            }
            Assert.Greater(waits.Count, 40, "heads do not turn at once");
        }

        [Test]
        public void TheWindow_EasesIn_Holds_AndEasesOut()
        {
            Assert.AreEqual(0f, RoomGlanceBoard.Window(-0.01d, 0.3f, 1f));
            Assert.That(RoomGlanceBoard.Window(0.15d, 0.3f, 1f), Is.EqualTo(0.5f).Within(1e-4f));
            Assert.AreEqual(1f, RoomGlanceBoard.Window(0.8d, 0.3f, 1f));
            Assert.That(RoomGlanceBoard.Window(1.45d, 0.3f, 1f), Is.EqualTo(0.5f).Within(1e-4f));
            Assert.AreEqual(0f, RoomGlanceBoard.Window(1.61d, 0.3f, 1f));
        }

        [Test]
        public void FoundInsideFarFromTheDoor_IsNotAnArrival()
        {
            for (double t = 0d; t <= 1.0001d; t += 0.1d)
                Ask("npc.walker", t < 0.95d ? new Vector2(5f, -3f) : new Vector2(2.5f, 4.5f), null, t, out _);
            Assert.AreEqual(0, _board.Arrivals.Count);
        }

        [Test]
        public void SeenAgainAfterAGap_IsNotAnArrival()
        {
            Ask("npc.walker", new Vector2(0f, -1f), null, 0d, out _);
            Ask("npc.walker", new Vector2(0f, 0.6f), null, 3d, out _);
            Assert.AreEqual(0, _board.Arrivals.Count, "a figure not seen for longer than StaleSeconds is judged afresh");
        }

        [Test]
        public void ThePlayerComingIn_IsTheRoomOpening_NotTheBoardFindingItOpen()
        {
            Assert.IsFalse(Ask("npc.seated", new Vector2(1f, 3f), "sitIdle", 0d, out _));
            Assert.AreEqual(0, _board.Arrivals.Count, "a room open on the first reading is no crossing");

            var tavern = Room.At(new Vector2(20f, 0f));
            for (double t = 0.1d; t < 0.55d; t += 0.1d) Ask("npc.seated2", new Vector2(21f, 3f), "sitIdle", t, out _);
            _rooms.Shown.Add(tavern);   // the cutaway opens: the player has stepped in
            Ask("npc.seated2", new Vector2(21f, 3f), "sitIdle", 0.6d, out _);
            Assert.AreEqual(1, _board.Arrivals.Count);
            Assert.IsNull(_board.Arrivals[0].ArriverKey, "the player, who never asks");
            Assert.AreSame(tavern, _board.Arrivals[0].Room);
        }

        [Test]
        public void AnyRoom_AndOnlyTheRoomComeInto()
        {
            var other = Room.At(new Vector2(40f, 0f));
            _rooms.Shown.Add(other);
            var here = ("npc.seated", new Vector2(1f, 3f), "sitIdle");
            var there = ("npc.next_door", new Vector2(41f, 3f), "sitIdle");
            SeatAndWalkIn(1d, here, there);
            var seen = WatchAll(1.02d, 5d, here, there);
            Assert.IsFalse(double.IsNaN(seen["npc.seated"].start));
            Assert.IsTrue(double.IsNaN(seen["npc.next_door"].start), "people in another room do not turn");

            // The same walk into the other room turns the other room's people.
            for (double t = 6d; t <= 7.0001d; t += 0.1d)
            {
                Ask("npc.next_door", new Vector2(41f, 3f), "sitIdle", t, out _);
                Ask("npc.walker2", t < 6.95d ? new Vector2(40f, -1f) : new Vector2(40f, 0.6f), null, t, out _);
            }
            Assert.AreSame(other, _board.Arrivals[_board.Arrivals.Count - 1].Room);
            bool turned = false;
            for (double t = 7.02d; t < 10d; t += 0.02d)
                turned |= Ask("npc.next_door", new Vector2(41f, 3f), "sitIdle", t, out _);
            Assert.IsTrue(turned);
        }

        [Test]
        public void AtMostOneRegularRaisesHisMug_AndOnlyFromAMugClip()
        {
            _def.MugRaiseChance = 1f;
            var people = new[] { ("npc.a", new Vector2(1f, 3f), "sitIdle"), ("npc.b", new Vector2(-1f, 3f), "drinkSeated"),
                                 ("npc.c", new Vector2(2f, 4f), "drinkSeated"), ("npc.cards", new Vector2(-2f, 4f), "cardsSeated") };
            SeatAndWalkIn(1d, people);
            string raiser = _board.Arrivals[0].RaiserKey;
            CollectionAssert.Contains(new[] { "npc.a", "npc.b", "npc.c" }, raiser);

            int gestures = 0;
            foreach (var pair in WatchAll(1.02d, 5d, people))
            {
                var (start, _, g) = pair.Value;
                if (!double.IsNaN(start) && g.GestureClip != null)
                {
                    gestures++;
                    Assert.AreEqual(raiser, pair.Key);
                    Assert.AreEqual("toast", g.GestureClip);
                    Assert.That(g.GestureStartSeconds, Is.GreaterThanOrEqualTo(1d + _def.StaggerMinSeconds - 1e-6));
                }
            }
            Assert.AreEqual(1, gestures, "one mug, not a chorus");
        }

        [Test]
        public void TheRaiser_DoesNotDependOnTheOrderPeopleWereSeen()
        {
            _def.MugRaiseChance = 0.9f;
            string Run(bool reversed)
            {
                var board = new RoomGlanceBoard(_def, _rooms);
                var people = new List<string>();
                for (int i = 0; i < 8; i++) people.Add("npc.regular_" + i);
                if (reversed) people.Reverse();
                for (double t = 0d; t <= 1.0001d; t += 0.1d)
                {
                    foreach (string p in people) board.TryGetGlance(p, new Vector3(0f, 3f, 0f), "drinkSeated", t, out _);
                    board.TryGetGlance("npc.walker", new Vector3(0f, t < 0.95d ? -1f : 0.6f, 0f), null, t, out _);
                }
                return board.Arrivals[0].RaiserKey;
            }
            Assert.IsNotNull(Run(false));
            Assert.AreEqual(Run(false), Run(true));
        }

        [Test]
        public void SameClockSameKeys_SameGlances()
        {
            List<float> Trace()
            {
                var board = new RoomGlanceBoard(_def, _rooms);
                var trace = new List<float>();
                for (double t = 0d; t <= 5d; t += 0.05d)
                {
                    board.TryGetGlance("npc.walker", new Vector3(0f, t < 0.95d ? -1f : 0.6f, 0f), null, t, out _);
                    for (int i = 0; i < 6; i++)
                    {
                        board.TryGetGlance("npc.p" + i, new Vector3(i - 2.5f, 3f, 0f), "sitIdle", t, out CharacterGlance g);
                        trace.Add(g.Weight01);
                    }
                }
                return trace;
            }
            _def.ArrivalGlanceChance = 0.5f;
            CollectionAssert.AreEqual(Trace(), Trace());
        }

        [Test]
        public void SwitchedOff_NobodyGlances()
        {
            _def.Enabled = false;
            SeatAndWalkIn(1d, ("npc.seated", new Vector2(1f, 3f), "sitIdle"));
            Assert.AreEqual(0, _board.Arrivals.Count);
            Assert.IsTrue(double.IsNaN(Watch("npc.seated", new Vector2(1f, 3f), "sitIdle", 1.02d, 5d).start));
        }

        // ------------------------------------------------------------------------------------------ the band

        (TavernBandDef band, Music music) Band()
        {
            var tavern = Make<TavernDef>();
            tavern.Id = "tavern.test";
            var keeper = Make<NpcDef>();
            keeper.Id = "npc.keeper";
            tavern.KeeperStaffed = true;
            tavern.Keeper = keeper;
            var band = Make<TavernBandDef>();
            band.Tavern = tavern;
            band.FallbackBpm = 66f;
            var fiddle = Make<NpcBandActivityDef>();
            fiddle.StateKey = "playFiddle";
            var guitar = Make<NpcBandActivityDef>();
            guitar.StateKey = "playGuitar";
            var drum = Make<NpcBandActivityDef>();
            drum.StateKey = "playBodhran";
            band.Players = new[] { fiddle, guitar, drum };
            _def.Band = band;
            _def.LeadPart = fiddle;
            _def.PlayerGlanceChancePerBar = 1f;
            _def.LookAtLeadShare = 1f;
            _def.PlayerGlanceBeats = 2f;
            _def.KeeperGlanceChance = 1f;
            _def.KeeperTurnSeconds = 5f;
            _def.KeeperGlanceSeconds = 1f;
            var music = new Music { VenueId = "tavern.test", Bpm = 60f };
            _board.MusicOverride = music;
            return (band, music);
        }

        [Test]
        public void OnABarLine_APlayerGlancesAtTheLead_ForTheBeatsInTheData()
        {
            var (_, music) = Band();
            var fiddleAt = new Vector2(0f, 4f);
            double t = 10d;
            music.BeatsSinceStart = 3d * 7;   // the downbeat of bar 7
            _board.TryGetGlance("npc.fiddler", fiddleAt, "playFiddle", t, out _);
            music.BeatsSinceStart += 0.5d;   // half a beat into the bar
            Assert.IsTrue(_board.TryGetGlance("npc.guitarist", new Vector3(-1.5f, 4f, 0f), "playGuitar", t + 0.5d,
                                              out CharacterGlance g));
            Assert.AreEqual((Vector3)fiddleAt, g.TargetWorld, "the guitarist looks to the fiddle");
            Assert.AreEqual(1f, g.Weight01, "half a beat in, past the 0.3 s turn");

            music.BeatsSinceStart = 3d * 7 + 2.5d;   // past the two beats, still in the bar
            _board.TryGetGlance("npc.fiddler", fiddleAt, "playFiddle", t + 2.4d, out _);
            Assert.IsFalse(_board.TryGetGlance("npc.guitarist", new Vector3(-1.5f, 4f, 0f), "playGuitar", t + 2.5d, out _),
                "back to the instrument before the next bar line");
        }

        [Test]
        public void TheLead_GlancesAtAnotherPlayer_NeverHerself()
        {
            var (_, music) = Band();
            music.BeatsSinceStart = 3d * 4 + 0.5d;
            _board.TryGetGlance("npc.guitarist", new Vector3(-1.5f, 4f, 0f), "playGuitar", 5d, out _);
            _board.TryGetGlance("npc.drummer", new Vector3(1.5f, 4f, 0f), "playBodhran", 5d, out _);
            Assert.IsTrue(_board.TryGetGlance("npc.fiddler", new Vector3(0f, 4f, 0f), "playFiddle", 5.01d,
                                              out CharacterGlance g));
            Assert.That(g.TargetWorld, Is.EqualTo(new Vector3(-1.5f, 4f, 0f)).Or.EqualTo(new Vector3(1.5f, 4f, 0f)));
        }

        [Test]
        public void BarGlances_AreSparse_AtTheShippedChance()
        {
            Band();
            _def.PlayerGlanceChancePerBar = 0.15f;
            var music = (Music)_board.MusicOverride;
            int glanced = 0;
            const int bars = 400;
            for (int bar = 0; bar < bars; bar++)
            {
                music.BeatsSinceStart = bar * 3d + 0.5d;
                double t = 100d + bar * 3d;
                _board.TryGetGlance("npc.fiddler", new Vector3(0f, 4f, 0f), "playFiddle", t, out _);
                if (_board.TryGetGlance("npc.guitarist", new Vector3(-1.5f, 4f, 0f), "playGuitar", t + 0.01d, out _))
                    glanced++;
            }
            Assert.That(glanced / (double)bars, Is.EqualTo(0.15d).Within(0.05d));
        }

        [Test]
        public void WithNoMusicHeard_TheBarsAreCountedOnTheBandsTempo()
        {
            var (band, _) = Band();
            long bar = RoomGlanceBoard.BarAt(band, null, 3, 30d, out double into, out double perBeat);
            Assert.That(perBeat, Is.EqualTo(60d / 66d).Within(1e-9));
            Assert.AreEqual((long)System.Math.Floor(30d * 66d / 60d / 3d), bar);
            Assert.That(into, Is.InRange(0d, 3d * perBeat));
        }

        [Test]
        public void TheKeeper_GlancesAtTheStage_OnlyWhileTheBandPlays_AndNotMidPour()
        {
            Band();
            var fiddleAt = new Vector3(0f, 4f, 0f);
            bool sawGlance = false;
            for (double t = 0d; t < 12d; t += 0.05d)
            {
                ((Music)_board.MusicOverride).BeatsSinceStart = t;
                _board.TryGetGlance("npc.fiddler", fiddleAt, "playFiddle", t, out _);
                if (_board.TryGetGlance("npc.keeper", new Vector3(-3f, 1f, 0f), "idle", t, out CharacterGlance g))
                {
                    sawGlance = true;
                    Assert.AreEqual(fiddleAt, g.TargetWorld);
                }
                Assert.IsFalse(_board.TryGetGlance("npc.keeper", new Vector3(-3f, 1f, 0f), "barPour", t + 0.001d, out _),
                    "not while pouring");
            }
            Assert.IsTrue(sawGlance);

            // Nobody on the stage: no glance at it.
            var board = new RoomGlanceBoard(_def, _rooms) { MusicOverride = _board.MusicOverride };
            for (double t = 30d; t < 45d; t += 0.05d)
                Assert.IsFalse(board.TryGetGlance("npc.keeper", new Vector3(-3f, 1f, 0f), "idle", t, out _));
        }

        [Test]
        public void TheSeam_AsksNobodyByDefault_AndTheInstalledBoardWhenSet()
        {
            CharacterGlances.Restore();
            Assert.IsFalse(CharacterGlances.TryGet("npc.a", Vector3.zero, null, 1d, out _));
            CharacterGlances.Source = _board;
            Assert.AreSame(_board, CharacterGlances.Source);
            CharacterGlances.Restore();
            Assert.IsNull(CharacterGlances.Source);
        }

        [Test]
        public void TheShippedAsset_NamesTheTavernBandItsLeadAndTheToast()
        {
            RoomGlanceDef shipped = Resources.Load<RoomGlanceDef>(RoomGlanceDef.ResourcesPath);
            Assert.IsNotNull(shipped, "Resources/" + RoomGlanceDef.ResourcesPath);
            Assert.AreEqual("room_glances.default", shipped.Id);
            Assert.IsTrue(shipped.Enabled);
            Assert.IsNotNull(shipped.Band);
            Assert.IsNotNull(shipped.LeadPart);
            CollectionAssert.Contains(shipped.Band.Players, shipped.LeadPart, "the lead is one of the band's parts");
            foreach (NpcBandActivityDef part in shipped.Band.Players)
                Assert.IsTrue(shipped.PinsHead(part.StateKey), part.StateKey + " pins the head for a door glance");
            Assert.LessOrEqual(shipped.StaggerMinSeconds, shipped.StaggerMaxSeconds);
            Assert.IsFalse(string.IsNullOrEmpty(shipped.MugRaiseClip));
            Assert.IsFalse(shipped.MayRaiseMugFrom(shipped.MugRaiseClip), "a toast is not raised from a toast");
            Assert.That(shipped.ArrivalGlanceChance, Is.InRange(0.01f, 0.99f), "not everyone turns");
        }
    }
}
