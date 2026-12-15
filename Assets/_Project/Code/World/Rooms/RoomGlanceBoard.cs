using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>The room's notice</b>: the one <see cref="ICharacterGlanceSource"/> (installed at boot by
    /// <see cref="RoomGlanceInstaller"/>), answering every figure that asks with the glance it makes now, by the
    /// rules and numbers of a <see cref="RoomGlanceDef"/>.
    ///
    /// <para><b>Someone comes in.</b> Every figure that asks says where it stands; the board keeps the last place
    /// and room of each, by key. A figure that was outside a shown room on its last ask (a moment ago) and is now
    /// under its roof near the doorway has come in; so has the player, whose crossing is the moment the cutaway
    /// opens the room. For a couple of seconds after, each other person in that room turns head and eyes to the
    /// doorway on their own chance and after their own short wait (both a hash of their key and the arrival),
    /// never the one arriving, and never while drawing a clip that pins the head. At most one regular, seated with
    /// a mug, raises it.</para>
    ///
    /// <para><b>The band.</b> On each bar line of the music (its own bar count while the venue loop plays; the
    /// band's tempo on the figure clock otherwise) a player may glance at the lead, or at another player; the lead
    /// at another player. The keeper, in turns of his own, may glance at the stage.</para>
    ///
    /// <para><b>Any roofed room</b> the cutaway shows (<see cref="ShownRoofedRooms"/>, with its doorway from
    /// <see cref="IRoomDoorway"/>); the tavern is the first with a band. Presentation only: nothing saved, no
    /// random source; every choice is a hash of keys and the game's clocks, so the same people at the
    /// same moments glance the same way on every run (rule 5). Allocation-free once each figure has been seen
    /// (rule 7).</para>
    /// </summary>
    public sealed class RoomGlanceBoard : ICharacterGlanceSource
    {
        /// <summary>The rooms the board watches: those the cutaway shows, by default.</summary>
        public interface IRoomList
        {
            /// <summary>How many rooms are shown now.</summary>
            int Count { get; }

            /// <summary>The i-th shown room.</summary>
            IRoofedRoom Get(int index);
        }

        // The rooms the cutaway shows (ShownRoofedRooms).
        private sealed class ShownRooms : IRoomList
        {
            /// <inheritdoc/>
            public int Count => ShownRoofedRooms.Count;

            /// <inheritdoc/>
            public IRoofedRoom Get(int index) => ShownRoofedRooms.Get(index);
        }

        // Salts keep the separate rolls of one key and one index apart.
        private const long GlanceSalt = 0x1F2E3D4C, DelaySalt = 0x2B3C4D5E, MugSalt = 0x3C4D5E6F,
                           BarSalt = 0x4D5E6F70, LeadSalt = 0x5E6F7081, KeeperSalt = 0x6F708192;

        /// <summary>The most arrivals remembered at once; the oldest goes first.</summary>
        public const int MaxArrivals = 8;

        private sealed class Seen
        {
            public string Key;
            public uint Hash;
            public Vector2 Position;
            public string Clip;
            public IRoofedRoom Room;
            public double At = double.NaN;
        }

        /// <summary>One crossing into a room, as remembered.</summary>
        public struct Arrival
        {
            /// <summary>The room come into.</summary>
            public IRoofedRoom Room;

            /// <summary>Who came in (null for the player, who never asks).</summary>
            public string ArriverKey;

            /// <summary>The room's doorway, where heads turn.</summary>
            public Vector2 Door;

            /// <summary>The figure clock reading of the crossing.</summary>
            public double At;

            /// <summary>The arrival's own index, a hash of its clock reading and who came in: every roll for it is
            /// keyed by this.</summary>
            public long Index;

            /// <summary>The one person who raises a mug at it, or null.</summary>
            public string RaiserKey;
        }

        private readonly Dictionary<string, Seen> _seen = new Dictionary<string, Seen>(32, StringComparer.Ordinal);
        private readonly List<Arrival> _arrivals = new List<Arrival>(MaxArrivals);
        private readonly List<IRoofedRoom> _shown = new List<IRoofedRoom>(4);
        private readonly List<double> _shownSince = new List<double>(4);
        private readonly List<IRoofedRoom> _scratchRooms = new List<IRoofedRoom>(4);
        private static readonly IRoomList s_shownRooms = new ShownRooms();
        private readonly IRoomList _rooms;
        private double _tickedAt = double.NaN;

        /// <summary>The rules and numbers (null: nobody glances).</summary>
        public RoomGlanceDef Def { get; set; }

        /// <summary>The music clock the band's bars are read from. Null: the venue loop's
        /// (<see cref="MusicClocks.Current"/>).</summary>
        public IMusicClock MusicOverride { get; set; }

        /// <summary>A board reading <paramref name="def"/>, watching <paramref name="rooms"/> (null: the rooms the
        /// cutaway shows).</summary>
        public RoomGlanceBoard(RoomGlanceDef def, IRoomList rooms = null)
        {
            Def = def;
            _rooms = rooms ?? s_shownRooms;
        }

        /// <summary>The arrivals remembered now (tests, plates).</summary>
        public IReadOnlyList<Arrival> Arrivals => _arrivals;

        /// <summary>Forget everyone and every arrival.</summary>
        public void Clear()
        {
            _seen.Clear();
            _arrivals.Clear();
            _shown.Clear();
            _shownSince.Clear();
            _tickedAt = double.NaN;
        }

        // ------------------------------------------------------------------------------------------- the ask

        /// <inheritdoc/>
        public bool TryGetGlance(string figureKey, Vector3 figureWorldPosition, string clipKey, double nowSeconds,
                                 out CharacterGlance glance)
        {
            glance = default;
            RoomGlanceDef def = Def;
            if (def == null || !def.Enabled || string.IsNullOrEmpty(figureKey) || double.IsNaN(nowSeconds)
                || double.IsInfinity(nowSeconds))
                return false;

            Tick(nowSeconds);

            if (!_seen.TryGetValue(figureKey, out Seen me))
            {
                me = new Seen { Key = figureKey, Hash = FigureKeyHash.Of(figureKey) };
                _seen.Add(figureKey, me);
            }

            var position = new Vector2(figureWorldPosition.x, figureWorldPosition.y);
            IRoofedRoom room = CoveringRoom(position);
            if (room != null && Fresh(me, nowSeconds) && !ReferenceEquals(me.Room, room)
                && ShownSince(room, out double since) && since <= me.At && NearDoor(room, position, def))
                Announce(room, figureKey, nowSeconds);

            me.Position = position;
            me.Clip = clipKey;
            me.Room = room;
            me.At = nowSeconds;

            if (room != null && TryArrivalGlance(me, room, nowSeconds, def, ref glance)) return true;
            if (TryBandGlance(me, nowSeconds, def, ref glance)) return true;
            return TryKeeperGlance(me, nowSeconds, def, ref glance);
        }

        // ------------------------------------------------------------------------------------ rooms and time

        // Once per clock reading: which rooms are shown, and a room newly shown is the player coming in. Time run
        // backwards (a seek) forgets everything, so nothing is judged against a future that did not happen.
        private void Tick(double now)
        {
            if (now.Equals(_tickedAt)) return;
            if (!double.IsNaN(_tickedAt) && now < _tickedAt) Clear();
            bool recent = !double.IsNaN(_tickedAt) && now - _tickedAt <= (Def != null ? Def.StaleSeconds : 0f);

            _scratchRooms.Clear();
            int count = _rooms.Count;
            for (int i = 0; i < count; i++)
            {
                IRoofedRoom room = _rooms.Get(i);
                if (room != null) _scratchRooms.Add(room);
            }
            for (int i = _shown.Count - 1; i >= 0; i--)
            {
                if (_scratchRooms.Contains(_shown[i])) continue;
                _shown.RemoveAt(i);
                _shownSince.RemoveAt(i);
            }
            for (int i = 0; i < _scratchRooms.Count; i++)
            {
                IRoofedRoom room = _scratchRooms[i];
                if (_shown.Contains(room)) continue;
                _shown.Add(room);
                _shownSince.Add(now);
                // The cutaway opens the moment the player crosses the threshold. A room found open on the board's
                // first reading, or after a gap (a load, nobody asking), is not a crossing.
                if (recent) Announce(room, null, now);
            }

            for (int i = _arrivals.Count - 1; i >= 0; i--)
                if (now - _arrivals[i].At > ArrivalMemorySeconds(Def)) _arrivals.RemoveAt(i);
            _tickedAt = now;
        }

        /// <summary>How long an arrival is remembered: the longest wait, the turn there and back, and the hold.</summary>
        public static double ArrivalMemorySeconds(RoomGlanceDef def) => def == null ? 0d
            : Math.Max(def.StaggerMinSeconds, def.StaggerMaxSeconds) + 2d * def.GlanceEaseSeconds + def.GlanceHoldSeconds;

        private IRoofedRoom CoveringRoom(Vector2 position)
        {
            for (int i = 0; i < _shown.Count; i++)
                if (_shown[i].Covers(position)) return _shown[i];
            return null;
        }

        private bool ShownSince(IRoofedRoom room, out double since)
        {
            int at = _shown.IndexOf(room);
            since = at >= 0 ? _shownSince[at] : double.NaN;
            return at >= 0;
        }

        private bool Fresh(Seen s, double now) =>
            !double.IsNaN(s.At) && now >= s.At && now - s.At <= (Def != null ? Def.StaleSeconds : 0f);

        private static bool NearDoor(IRoofedRoom room, Vector2 position, RoomGlanceDef def) =>
            room is IRoomDoorway door && (position - door.DoorWorld).sqrMagnitude <= def.DoorReachMetres * def.DoorReachMetres;

        // ------------------------------------------------------------------------------------------ arrivals

        /// <summary>The index every roll for an arrival is keyed by: its clock reading (to the millisecond) and who
        /// came in.</summary>
        public static long ArrivalIndex(double at, string arriverKey) =>
            unchecked((long)Math.Floor(at * 1000d) ^ ((long)FigureKeyHash.Of(arriverKey) << 21));

        private void Announce(IRoofedRoom room, string arriverKey, double now)
        {
            RoomGlanceDef def = Def;
            var arrival = new Arrival
            {
                Room = room,
                ArriverKey = arriverKey,
                Door = room is IRoomDoorway door ? door.DoorWorld : Vector2.zero,
                At = now,
                Index = ArrivalIndex(now, arriverKey),
            };
            if (!(room is IRoomDoorway)) return;   // no doorway to turn to

            // At most one regular raises his mug: of the eligible whose roll passes, the lowest roll. Order-free, so
            // the same room gives the same raiser whatever order its people were seen in.
            double best = double.PositiveInfinity;
            foreach (KeyValuePair<string, Seen> pair in _seen)
            {
                Seen s = pair.Value;
                if (!Fresh(s, now) || !ReferenceEquals(s.Room, room)
                    || string.Equals(s.Key, arriverKey, StringComparison.Ordinal)
                    || !def.MayRaiseMugFrom(s.Clip) || def.PinsHead(s.Clip))
                    continue;
                double roll = TavernClipSchedule.Hash01(s.Hash, arrival.Index ^ MugSalt);
                if (roll < def.MugRaiseChance && roll < best)
                {
                    best = roll;
                    arrival.RaiserKey = s.Key;
                }
            }

            if (_arrivals.Count >= MaxArrivals) _arrivals.RemoveAt(0);
            _arrivals.Add(arrival);
        }

        /// <summary>True when the person hashed <paramref name="keyHash"/> turns at the arrival indexed
        /// <paramref name="arrivalIndex"/>: their roll is under the chance.</summary>
        public static bool Glances(uint keyHash, long arrivalIndex, float chance) =>
            TavernClipSchedule.Hash01(keyHash, arrivalIndex ^ GlanceSalt) < chance;

        /// <summary>The wait, seconds, before the person hashed <paramref name="keyHash"/> turns at the arrival
        /// indexed <paramref name="arrivalIndex"/>: between the def's least and most wait.</summary>
        public static double StaggerSeconds(uint keyHash, long arrivalIndex, RoomGlanceDef def)
        {
            double lo = Math.Min(def.StaggerMinSeconds, def.StaggerMaxSeconds);
            double hi = Math.Max(def.StaggerMinSeconds, def.StaggerMaxSeconds);
            return lo + TavernClipSchedule.Hash01(keyHash, arrivalIndex ^ DelaySalt) * (hi - lo);
        }

        /// <summary>
        /// How far into a glance the head is, 0..1, <paramref name="t"/> seconds after it began: a smoothstep turn
        /// over <paramref name="ease"/>, a hold of <paramref name="hold"/>, a smoothstep turn back. 0 before and after.
        /// </summary>
        public static float Window(double t, float ease, float hold)
        {
            if (!(t >= 0d)) return 0f;
            float e = Math.Max(0f, ease), h = Math.Max(0f, hold);
            if (t < e) return Smooth((float)(t / e));
            if (t < e + h) return 1f;
            if (t < 2f * e + h) return e > 0f ? Smooth(1f - (float)((t - e - h) / e)) : 0f;
            return 0f;
        }

        private static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        private bool TryArrivalGlance(Seen me, IRoofedRoom room, double now, RoomGlanceDef def,
                                      ref CharacterGlance glance)
        {
            for (int i = _arrivals.Count - 1; i >= 0; i--)
            {
                Arrival a = _arrivals[i];
                if (!ReferenceEquals(a.Room, room) || string.Equals(a.ArriverKey, me.Key, StringComparison.Ordinal))
                    continue;
                bool raiser = string.Equals(a.RaiserKey, me.Key, StringComparison.Ordinal);
                if (!raiser && (def.PinsHead(me.Clip) || !Glances(me.Hash, a.Index, def.ArrivalGlanceChance))) continue;
                double start = a.At + StaggerSeconds(me.Hash, a.Index, def);
                float w = Window(now - start, def.GlanceEaseSeconds, def.GlanceHoldSeconds);
                if (!(w > 0f)) continue;
                glance.TargetWorld = new Vector3(a.Door.x, a.Door.y, 0f);
                glance.Weight01 = w;
                glance.MaxYawDegrees = def.MaxYawDegrees;
                if (raiser)
                {
                    glance.GestureClip = def.MugRaiseClip;
                    glance.GestureStartSeconds = start;
                }
                return true;
            }
            return false;
        }

        // -------------------------------------------------------------------------------------------- the band

        /// <summary>The band part index whose clip is <paramref name="clip"/>, or -1.</summary>
        private static int PartOf(TavernBandDef band, string clip)
        {
            if (band == null || band.Players == null || string.IsNullOrEmpty(clip)) return -1;
            for (int i = 0; i < band.Players.Length; i++)
            {
                NpcBandActivityDef part = band.Players[i];
                if (part != null && string.Equals(part.StateKey, clip, StringComparison.Ordinal)) return i;
            }
            return -1;
        }

        private static bool IsLead(RoomGlanceDef def, string clip) =>
            def.LeadPart != null && string.Equals(def.LeadPart.StateKey, clip, StringComparison.Ordinal);

        /// <summary>
        /// The bar the band is in, and seconds into it: the venue loop's own beats while it plays in the band's
        /// tavern, the band's fallback tempo on the figure clock otherwise.
        /// </summary>
        public static long BarAt(TavernBandDef band, IMusicClock music, int fallbackBeatsPerBar, double now,
                                 out double secondsIntoBar, out double secondsPerBeat)
        {
            double beats, bpm;
            int perBar;
            if (music != null && music.Playing && band != null
                && string.Equals(music.VenueId, band.VenueId, StringComparison.Ordinal) && music.Bpm > 0f)
            {
                beats = music.BeatsSinceStart;
                bpm = music.Bpm;
                perBar = music.BeatsPerBar > 0 ? music.BeatsPerBar : Math.Max(1, fallbackBeatsPerBar);
            }
            else
            {
                bpm = band != null && band.FallbackBpm > 0f ? band.FallbackBpm : 60d;
                beats = now * bpm / 60d;
                perBar = Math.Max(1, fallbackBeatsPerBar);
            }
            secondsPerBeat = 60d / bpm;
            if (double.IsNaN(beats) || double.IsInfinity(beats)) beats = 0d;
            long bar = (long)Math.Floor(beats / perBar);
            secondsIntoBar = (beats - bar * (double)perBar) * secondsPerBeat;
            return bar;
        }

        /// <summary>True when the player hashed <paramref name="keyHash"/> glances on bar <paramref name="bar"/>.</summary>
        public static bool GlancesOnBar(uint keyHash, long bar, float chance) =>
            TavernClipSchedule.Hash01(keyHash, bar ^ BarSalt) < chance;

        private bool TryBandGlance(Seen me, double now, RoomGlanceDef def, ref CharacterGlance glance)
        {
            TavernBandDef band = def.Band;
            if (PartOf(band, me.Clip) < 0) return false;
            long bar = BarAt(band, MusicOverride ?? MusicClocks.Current, def.FallbackBeatsPerBar, now,
                             out double into, out double perBeat);
            if (!GlancesOnBar(me.Hash, bar, def.PlayerGlanceChancePerBar)) return false;
            float hold = Math.Max(0f, (float)(def.PlayerGlanceBeats * perBeat) - 2f * def.GlanceEaseSeconds);
            float w = Window(into, def.GlanceEaseSeconds, hold);
            if (!(w > 0f)) return false;

            bool toLead = !IsLead(def, me.Clip)
                          && TavernClipSchedule.Hash01(me.Hash, bar ^ LeadSalt) < def.LookAtLeadShare;
            Seen target = toLead ? FindLead(me, now, def) : FindOtherPlayer(me, bar, now, band, def);
            if (target == null) return false;
            glance.TargetWorld = new Vector3(target.Position.x, target.Position.y, 0f);
            glance.Weight01 = w;
            glance.MaxYawDegrees = def.MaxYawDegrees;
            return true;
        }

        private Seen FindLead(Seen me, double now, RoomGlanceDef def)
        {
            foreach (KeyValuePair<string, Seen> pair in _seen)
            {
                Seen s = pair.Value;
                if (!ReferenceEquals(s, me) && Fresh(s, now) && IsLead(def, s.Clip)) return s;
            }
            return null;
        }

        // Another player than me (never the lead, unless I am the lead): the one whose hash with the bar is lowest,
        // so the choice does not depend on the order people were seen in.
        private Seen FindOtherPlayer(Seen me, long bar, double now, TavernBandDef band, RoomGlanceDef def)
        {
            bool iLead = IsLead(def, me.Clip);
            Seen best = null;
            double bestRoll = double.PositiveInfinity;
            foreach (KeyValuePair<string, Seen> pair in _seen)
            {
                Seen s = pair.Value;
                if (ReferenceEquals(s, me) || !Fresh(s, now) || PartOf(band, s.Clip) < 0) continue;
                if (!iLead && IsLead(def, s.Clip)) continue;
                double roll = TavernClipSchedule.Hash01(s.Hash ^ me.Hash, bar);
                if (roll < bestRoll)
                {
                    bestRoll = roll;
                    best = s;
                }
            }
            return best;
        }

        // ------------------------------------------------------------------------------------------ the keeper

        private bool TryKeeperGlance(Seen me, double now, RoomGlanceDef def, ref CharacterGlance glance)
        {
            TavernBandDef band = def.Band;
            TavernDef tavern = band != null ? band.Tavern : null;
            if (tavern == null || !tavern.KeeperStaffed || tavern.Keeper == null
                || !string.Equals(tavern.Keeper.Id, me.Key, StringComparison.Ordinal) || def.PinsHead(me.Clip))
                return false;
            Seen stage = FindLead(me, now, def) ?? FindOtherPlayer(me, 0, now, band, def);
            if (stage == null) return false;   // nobody playing

            double turn = Math.Max(0.1f, def.KeeperTurnSeconds);
            double t = now + TavernClipSchedule.KeyPhase01(me.Hash) * turn;
            long index = (long)Math.Floor(t / turn);
            if (!(TavernClipSchedule.Hash01(me.Hash, index ^ KeeperSalt) < def.KeeperGlanceChance)) return false;
            float w = Window(t - index * turn, def.GlanceEaseSeconds, def.KeeperGlanceSeconds);
            if (!(w > 0f)) return false;
            glance.TargetWorld = new Vector3(stage.Position.x, stage.Position.y, 0f);
            glance.Weight01 = w;
            glance.MaxYawDegrees = def.MaxYawDegrees;
            return true;
        }
    }

    /// <summary>
    /// Installs the shipped <see cref="RoomGlanceBoard"/> as the glance seam's source at boot (the
    /// <see cref="BeachLifeDirector"/> idiom, with no host object: the board does its work when figures ask). No
    /// asset shipped, or the asset switched off: no source, and nobody glances.
    /// </summary>
    public static class RoomGlanceInstaller
    {
        /// <summary>The installed board, or null.</summary>
        public static RoomGlanceBoard Board { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            RoomGlanceDef def = RoomGlanceDef.Shipped;
            if (def == null) return;
            Board = new RoomGlanceBoard(def);
            CharacterGlances.Source = Board;
        }
    }
}
