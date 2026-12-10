using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// One stack of the player's own pots: where it stands (<see cref="SpotId"/>, a deck or a wharf spot), which
    /// trap it is (<see cref="TrapDefId"/>, a stable <c>TrapDef</c> id) and how many pots are in it. A plain
    /// serialisable row: the save keeps a list of these as they are (<see cref="SaveData.PotStacks"/>, v32).
    /// </summary>
    [Serializable]
    public sealed class PotStackRecord
    {
        public string SpotId = "";
        public string TrapDefId = "";
        [Min(0)] public int Count;

        public PotStackRecord() { }

        public PotStackRecord(string spotId, string trapDefId, int count)
        {
            SpotId = spotId ?? "";
            TrapDefId = trapDefId ?? "";
            Count = Mathf.Max(0, count);
        }

        public PotStackRecord Copy() => new PotStackRecord(SpotId, TrapDefId, Count);
    }

    /// <summary>Why a pot could not go onto, or come off, a stack.</summary>
    public enum PotStackRefusal
    {
        None = 0,
        /// <summary>No stack spot here (none in reach, or an empty id).</summary>
        NoSpot = 1,
        /// <summary>The spot holds all it can: the deck's packer columns, or the wharf spot's rows.</summary>
        SpotFull = 2,
        /// <summary>The licence allows no more pots than the player already has.</summary>
        LicenceCap = 3,
        /// <summary>The stack is of another trap; one stack holds one kind.</summary>
        OtherTrap = 4,
        /// <summary>There is no pot on this stack to take.</summary>
        Empty = 5,
        /// <summary>No pot is in his hands to stack.</summary>
        NothingCarried = 6,
    }

    /// <summary>
    /// The pot stacks of one save as plain data: a list of <see cref="PotStackRecord"/> (shared: the stacks stand in the
    /// world) plus the pots each carrier has in his arms, keyed by that carrier's save key (per player:
    /// <c>CarryHands.SaveKey</c>; empty means the local player, the <c>SavePlayerKeys</c> convention). Pure,
    /// engine-light, and checked by EditMode tests. Every pot is in exactly one place: a stack, someone's arms, or
    /// (outside this ledger) set on the bottom or in the locker.
    /// </summary>
    public sealed class PotStacksState
    {
        /// <summary>The pot one carrier has in his arms: how many (one, two-handed), which trap, and where from.</summary>
        public struct Carry
        {
            public int Count;
            public string TrapDefId;
            public string FromSpotId;
        }

        private readonly List<PotStackRecord> _records = new List<PotStackRecord>();
        private readonly Dictionary<string, Carry> _carried = new Dictionary<string, Carry>(StringComparer.Ordinal);

        public IReadOnlyList<PotStackRecord> Records => _records;

        /// <summary>What <paramref name="carrier"/> has in his arms (Count 0 when nothing).</summary>
        public Carry CarriedBy(string carrier)
            => _carried.TryGetValue(carrier ?? "", out Carry c) ? c : new Carry { TrapDefId = "", FromSpotId = "" };

        /// <summary>Pots in everyone's arms.</summary>
        public int Carried
        {
            get
            {
                int n = 0;
                foreach (Carry c in _carried.Values) n += c.Count;
                return n;
            }
        }

        /// <summary>Pots of <paramref name="trapDefId"/> in everyone's arms.</summary>
        public int CarriedOf(string trapDefId)
        {
            int n = 0;
            foreach (Carry c in _carried.Values) if (c.TrapDefId == trapDefId) n += c.Count;
            return n;
        }

        /// <summary>
        /// The rows as a save keeps them: <see cref="Snapshot"/>, with every pot in someone's arms put back on the
        /// stack it came from when that has room (by <paramref name="capacityOf"/>), else on another stack of the same
        /// trap with room, nearest first by <paramref name="distanceTo"/> (from the stack it came from). A pot that
        /// fits nowhere is left out of the rows: it is still owned, and a load stows it with the other unplaced pots.
        /// Live state is untouched.
        /// </summary>
        public List<PotStackRecord> SaveRows(Func<string, int> capacityOf, Func<string, string, float> distanceTo = null)
        {
            var rows = new List<PotStackRecord>(Snapshot());
            var carriers = new List<string>(_carried.Keys);
            carriers.Sort(StringComparer.Ordinal);   // a fixed order, so a save is the same whoever asks
            foreach (string key in carriers)
            {
                Carry c = _carried[key];
                for (int n = 0; n < c.Count; n++)
                {
                    PotStackRecord into = null;
                    PotStackRecord source = FindIn(rows, c.FromSpotId);
                    if (source != null && Fits(source, c)) into = source;
                    else if (source == null && !string.IsNullOrEmpty(c.FromSpotId) && capacityOf(c.FromSpotId) > 0)
                        rows.Add(into = new PotStackRecord(c.FromSpotId, c.TrapDefId, 0));
                    if (into == null)
                    {
                        float best = float.MaxValue;
                        foreach (PotStackRecord r in rows)
                        {
                            if (!Fits(r, c)) continue;
                            float d = distanceTo != null ? distanceTo(c.FromSpotId, r.SpotId) : 0f;
                            if (into == null || d < best) { into = r; best = d; }
                        }
                    }
                    if (into != null) into.Count++;
                }
            }
            return rows;

            bool Fits(PotStackRecord r, Carry c) => r.TrapDefId == c.TrapDefId && r.Count < capacityOf(r.SpotId);
        }

        private static PotStackRecord FindIn(List<PotStackRecord> rows, string spotId)
        {
            if (string.IsNullOrEmpty(spotId)) return null;
            foreach (PotStackRecord r in rows) if (r.SpotId == spotId) return r;
            return null;
        }

        /// <summary>Pots of <paramref name="trapDefId"/> in every stack.</summary>
        public int StackedOf(string trapDefId)
        {
            int n = 0;
            for (int i = 0; i < _records.Count; i++)
                if (_records[i] != null && _records[i].TrapDefId == trapDefId) n += _records[i].Count;
            return n;
        }

        /// <summary>Put <paramref name="count"/> pots straight onto a spot (bought, brought back aboard): no hands.</summary>
        public int AddDirect(string spotId, string trapDefId, int count, int spotCapacity)
        {
            if (string.IsNullOrEmpty(spotId) || string.IsNullOrEmpty(trapDefId) || count <= 0) return 0;
            PotStackRecord r = Find(spotId);
            if (r != null && r.Count > 0 && r.TrapDefId != trapDefId) return 0;
            int have = r != null ? r.Count : 0;
            int n = Mathf.Min(count, spotCapacity - have);
            if (n <= 0) return 0;
            if (r == null) _records.Add(r = new PotStackRecord(spotId, trapDefId, 0));
            r.TrapDefId = trapDefId;
            r.Count += n;
            return n;
        }

        /// <summary>Take one pot of <paramref name="trapDefId"/> straight off a spot (set over the side): no hands.</summary>
        public bool RemoveDirect(string spotId, string trapDefId)
        {
            PotStackRecord r = Find(spotId);
            if (r == null || r.Count <= 0 || r.TrapDefId != trapDefId) return false;
            r.Count--;
            return true;
        }

        /// <summary>Pots in every stack.</summary>
        public int StackedPots
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _records.Count; i++) n += _records[i].Count;
                return n;
            }
        }

        /// <summary>Pots on stacks or in anyone's arms: what the licence cap counts here.</summary>
        public int HeldPots => StackedPots + Carried;

        public int CountAt(string spotId)
        {
            PotStackRecord r = Find(spotId);
            return r != null ? r.Count : 0;
        }

        /// <summary>The trap stacked at <paramref name="spotId"/>, or empty when the spot holds none.</summary>
        public string TrapAt(string spotId)
        {
            PotStackRecord r = Find(spotId);
            return r != null && r.Count > 0 ? r.TrapDefId : "";
        }

        /// <summary>Replace every stack with <paramref name="start"/> (merged by spot) and empty every carrier's arms.</summary>
        public void Seed(IEnumerable<PotStackRecord> start)
        {
            _records.Clear();
            _carried.Clear();
            if (start == null) return;
            foreach (PotStackRecord s in start)
            {
                if (s == null || string.IsNullOrEmpty(s.SpotId) || string.IsNullOrEmpty(s.TrapDefId) || s.Count <= 0) continue;
                PotStackRecord r = Find(s.SpotId);
                if (r == null) _records.Add(s.Copy());
                else if (r.TrapDefId == s.TrapDefId) r.Count += s.Count;
            }
        }

        /// <summary>A copy of every non-empty stack.</summary>
        public PotStackRecord[] Snapshot()
        {
            var list = new List<PotStackRecord>(_records.Count);
            foreach (PotStackRecord r in _records) if (r.Count > 0) list.Add(r.Copy());
            return list.ToArray();
        }

        /// <summary>
        /// Can the pot in <paramref name="carrier"/>'s arms go onto <paramref name="spotId"/>, which holds at most
        /// <paramref name="spotCapacity"/>? It is already owned, so the licence cap does not bite here.
        /// </summary>
        public PotStackRefusal CanStack(string spotId, int spotCapacity, string carrier)
        {
            if (string.IsNullOrEmpty(spotId)) return PotStackRefusal.NoSpot;
            Carry c = CarriedBy(carrier);
            if (c.Count <= 0) return PotStackRefusal.NothingCarried;
            PotStackRecord r = Find(spotId);
            if (r != null && r.Count > 0 && r.TrapDefId != c.TrapDefId) return PotStackRefusal.OtherTrap;
            if ((r != null ? r.Count : 0) >= spotCapacity) return PotStackRefusal.SpotFull;
            return PotStackRefusal.None;
        }

        /// <summary>Put the pot in <paramref name="carrier"/>'s arms on the stack at <paramref name="spotId"/>.</summary>
        public PotStackRefusal TryStack(string spotId, int spotCapacity, string carrier)
        {
            PotStackRefusal why = CanStack(spotId, spotCapacity, carrier);
            if (why != PotStackRefusal.None) return why;
            Carry c = CarriedBy(carrier);
            PotStackRecord r = Find(spotId);
            if (r == null) _records.Add(r = new PotStackRecord(spotId, c.TrapDefId, 0));
            else if (r.Count == 0) r.TrapDefId = c.TrapDefId;
            r.Count++;
            ReleaseCarried(carrier);
            return PotStackRefusal.None;
        }

        /// <summary>Can a pot be taken off <paramref name="spotId"/>?</summary>
        public PotStackRefusal CanTake(string spotId)
        {
            if (string.IsNullOrEmpty(spotId)) return PotStackRefusal.NoSpot;
            if (CountAt(spotId) <= 0) return PotStackRefusal.Empty;
            return PotStackRefusal.None;
        }

        /// <summary>Take the top pot off <paramref name="spotId"/> into <paramref name="carrier"/>'s arms.</summary>
        public PotStackRefusal TryTake(string spotId, string carrier, out string trapDefId)
        {
            trapDefId = "";
            PotStackRefusal why = CanTake(spotId);
            if (why != PotStackRefusal.None) return why;
            PotStackRecord r = Find(spotId);
            trapDefId = r.TrapDefId;
            r.Count--;
            Carry c = CarriedBy(carrier);
            _carried[carrier ?? ""] = new Carry { Count = c.Count + 1, TrapDefId = trapDefId, FromSpotId = spotId };
            return PotStackRefusal.None;
        }

        /// <summary>
        /// Lift a loose pot (one that is in no stack: bought, given, brought up from the bottom) into
        /// <paramref name="carrier"/>'s arms. This is where the licence cap bites: at most <paramref name="licenceCap"/> pots.
        /// </summary>
        public PotStackRefusal TryTakeLoose(string trapDefId, int licenceCap, string carrier)
        {
            if (string.IsNullOrEmpty(trapDefId)) return PotStackRefusal.NothingCarried;
            if (HeldPots >= licenceCap) return PotStackRefusal.LicenceCap;
            Carry c = CarriedBy(carrier);
            _carried[carrier ?? ""] = new Carry { Count = c.Count + 1, TrapDefId = trapDefId, FromSpotId = "" };
            return PotStackRefusal.None;
        }

        /// <summary>The pot in <paramref name="carrier"/>'s arms leaves the ledger (set over the side, stacked). False when none is held.</summary>
        public bool ReleaseCarried(string carrier)
        {
            Carry c = CarriedBy(carrier);
            if (c.Count <= 0) return false;
            if (c.Count == 1) _carried.Remove(carrier ?? "");
            else _carried[carrier ?? ""] = new Carry { Count = c.Count - 1, TrapDefId = c.TrapDefId, FromSpotId = c.FromSpotId };
            return true;
        }

        private PotStackRecord Find(string spotId)
        {
            if (string.IsNullOrEmpty(spotId)) return null;
            for (int i = 0; i < _records.Count; i++)
                if (string.Equals(_records[i].SpotId, spotId, StringComparison.Ordinal)) return _records[i];
            return null;
        }
    }

    /// <summary>A place where the player's pots stack: his deck (its packer columns) or a wharf spot.</summary>
    public interface IPotStackSpot
    {
        string SpotId { get; }
        bool IsDeck { get; }
        /// <summary>How many pots it holds when full.</summary>
        int Capacity { get; }
        /// <summary>Where he stands to stack or take (world metres).</summary>
        Vector2 WorldPosition { get; }
        float ReachMeters { get; }
        bool IsLive { get; }
    }

    /// <summary>The live stack spots, registered by whoever draws them; read by the hands that stack and take.</summary>
    public static class PotStackSpots
    {
        private static readonly List<IPotStackSpot> Spots = new List<IPotStackSpot>();

        public static int Count => Spots.Count;
        public static IPotStackSpot Get(int i) => Spots[i];

        public static void Register(IPotStackSpot spot)
        {
            if (spot != null && !Spots.Contains(spot)) Spots.Add(spot);
        }

        public static void Unregister(IPotStackSpot spot) => Spots.Remove(spot);

        public static IPotStackSpot ById(string spotId)
        {
            for (int i = 0; i < Spots.Count; i++)
                if (Spots[i] != null && Spots[i].IsLive && Spots[i].SpotId == spotId) return Spots[i];
            return null;
        }

        /// <summary>The nearest live spot whose reach covers <paramref name="at"/>, or null.</summary>
        public static IPotStackSpot Nearest(Vector2 at)
        {
            IPotStackSpot best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < Spots.Count; i++)
            {
                IPotStackSpot s = Spots[i];
                if (s == null || !s.IsLive) continue;
                float d = (s.WorldPosition - at).sqrMagnitude;
                if (d > s.ReachMeters * s.ReachMeters || d >= bestD) continue;
                best = s;
                bestD = d;
            }
            return best;
        }
    }

    /// <summary>Where a pot set over the side came from.</summary>
    public enum PotSetSource
    {
        /// <summary>No pot was free: the set is refused.</summary>
        None = 0,
        /// <summary>Off the boat's deck stack.</summary>
        DeckStack = 1,
        /// <summary>From his pots kept nowhere in particular (the pot locker's remainder), as before stacks.</summary>
        Locker = 2,
        /// <summary>The pot in his arms (a dory has no deck stack: he carries one aboard and sets it).</summary>
        Carried = 3,
    }

    /// <summary>
    /// <b>The player's pot stacks, one tally with the pots he owns.</b> The pots he owns
    /// (<see cref="PotLocker.OwnedCount"/>) are the pots that exist; each is set on the bottom
    /// (<see cref="SaveData.PlacedTraps"/>), worked on a deck (the aboard counter), in his arms, on one of his
    /// stacks (<see cref="SaveData.PotStacks"/>, saved since v32), or, when none of those, kept in the locker
    /// (<see cref="Unplaced"/>). Buying a pot, and every load, stows the locker's pots onto his wharf spots while
    /// they have room. Anyone who changes the stacks calls <see cref="NotifyChanged"/> so they are redrawn and
    /// re-weighed.
    /// </summary>
    public static class PlayerPotStacks
    {
        private static SaveData _bound;

        /// <summary>The stacks, bound to the current save's rows (see <see cref="EnsureBound"/>).</summary>
        public static PotStacksState State
        {
            get
            {
                EnsureBound();
                return _state;
            }
        }

        private static readonly PotStacksState _state = new PotStacksState();

        public static PlayerPotStacksDef Def { get; private set; }

        /// <summary>How many pots of a kind are being worked on a deck right now (wired by the deck work).</summary>
        public static Func<string, int> AboardCounter;

        public static event Action Changed;

        /// <summary>How high one wharf stack goes (the shore pot's tiers; the runtime sets it from the pot data).</summary>
        public static int ShoreTiers = 5;

        /// <summary>The spot id of his deck stack aboard the hull <paramref name="hullId"/>: one per hull.</summary>
        public static string DeckSpotOf(string hullId)
            => (Def != null && !string.IsNullOrEmpty(Def.DeckSpotId) ? Def.DeckSpotId : "spot.player_deck") + "." +
               (string.IsNullOrEmpty(hullId) ? "hull" : hullId);

        /// <summary>The live deck stack of the hull he is skipper of (<see cref="SaveData.ActiveHullId"/>), or null.</summary>
        public static IPotStackSpot ActiveDeck(SaveData save)
            => save == null || string.IsNullOrEmpty(save.ActiveHullId) ? null : PotStackSpots.ById(DeckSpotOf(save.ActiveHullId));

        /// <summary>The pots a wharf spot holds: stacks per row x rows x <see cref="ShoreTiers"/>.</summary>
        public static int WharfCapacity(WharfPotStackSpotEntry e)
            => Mathf.Max(1, e.StacksPerRow) * Mathf.Max(1, e.Rows) * Mathf.Max(1, ShoreTiers);

        /// <summary>The licence's pot allowance, as data (not enforced at a purchase: see the stacks' PR).</summary>
        public static int LicenceCap => Def != null ? Def.LicenceCap : 0;

        /// <summary>
        /// Start with <paramref name="def"/>: bind to the current save's rows when there is a save, else seed the
        /// authored starting state (fixtures and tests).
        /// </summary>
        public static void Begin(PlayerPotStacksDef def)
        {
            Def = def;
            _bound = null;
            EventBus.Unsubscribe<SaveSnapshotting>(OnSaveSnapshotting);
            EventBus.Subscribe<SaveSnapshotting>(OnSaveSnapshotting);
            if (GameServices.Save?.Current != null) EnsureBound();
            else _state.Seed(def != null ? def.Starting : null);
            NotifyChanged();
        }

        /// <summary>Forget the data and the binding (fixtures).</summary>
        public static void End()
        {
            Def = null;
            _bound = null;
            _state.Seed(null);
            AboardCounter = null;
            EventBus.Unsubscribe<SaveSnapshotting>(OnSaveSnapshotting);
        }

        /// <summary>
        /// When the current save is not the one the stacks are bound to (a load, a new game), bind to its rows
        /// and stow the locker's pots onto his wharf spots. Idempotent; cheap when nothing changed.
        /// </summary>
        public static void EnsureBound()
        {
            SaveData save = GameServices.Save?.Current;
            if (save == null || ReferenceEquals(save, _bound)) return;
            _bound = save;
            save.PotStacks ??= new List<PotStackRecord>();
            _state.Seed(save.PotStacks);
            StowUnplaced(save);
        }

        /// <summary>
        /// His pots of <paramref name="trapDefId"/> that are nowhere else: owned, less set, worked aboard, in his
        /// arms and stacked. Can read below zero on a hand-edited save; callers treat that as none.
        /// </summary>
        public static int Unplaced(SaveData save, string trapDefId)
        {
            if (save == null || string.IsNullOrEmpty(trapDefId)) return 0;
            PotStacksState s = ReferenceEquals(save, _bound) ? _state : null;
            int stacked = s != null ? s.StackedOf(trapDefId) : StackedIn(save, trapDefId);
            int carried = s != null ? s.CarriedOf(trapDefId) : 0;
            int aboard = AboardCounter != null ? Mathf.Max(0, AboardCounter(trapDefId)) : 0;
            return PotLocker.OwnedCount(save, trapDefId) - PotLocker.DeployedCount(save, trapDefId) - stacked - carried - aboard;
        }

        private static int StackedIn(SaveData save, string trapDefId)
        {
            int n = 0;
            if (save?.PotStacks == null) return 0;
            foreach (PotStackRecord r in save.PotStacks) if (r != null && r.TrapDefId == trapDefId) n += r.Count;
            return n;
        }

        /// <summary>
        /// Stow the locker's pots of his stacking trap (<see cref="PlayerPotStacksDef.TrapDefId"/>, the kind the stack
        /// art draws) onto his wharf spots (<see cref="PlayerPotStacksDef.WharfSpots"/>, in order) while they have
        /// room. Other kinds (the starter crab pot) keep the locker's behaviour: they are set from the locker as
        /// before. Returns how many were stowed. Called on every bind (so an older save's unset pots go onto his
        /// wharf spot) and whenever he comes to own more (<see cref="PotLocker.AddOwned"/>).
        /// </summary>
        public static int StowUnplaced(SaveData save)
        {
            if (save?.PotStock == null || Def == null || Def.WharfSpots == null || Def.WharfSpots.Length == 0) return 0;
            if (!ReferenceEquals(save, _bound) || string.IsNullOrEmpty(Def.TrapDefId)) return 0;
            int free = Unplaced(save, Def.TrapDefId), stowed = 0;
            foreach (WharfPotStackSpotEntry spot in Def.WharfSpots)
            {
                if (free <= 0) break;
                int n = _state.AddDirect(spot.SpotId, Def.TrapDefId, free, WharfCapacity(spot));
                free -= n;
                stowed += n;
            }
            if (stowed > 0) NotifyChanged();
            return stowed;
        }

        /// <summary>
        /// Can a pot of <paramref name="trapDefId"/> go over the side from <paramref name="deck"/> (his boat's
        /// deck stack, or null)? Off the deck stack when it holds one, else from the locker's remainder.
        /// </summary>
        public static PotSetSource SetSourceFor(SaveData save, string trapDefId, IPotStackSpot deck, string carrier)
        {
            PotStacksState s = State;   // bound to the save first
            if (deck != null && deck.IsLive && s.TrapAt(deck.SpotId) == trapDefId && s.CountAt(deck.SpotId) > 0)
                return PotSetSource.DeckStack;
            PotStacksState.Carry c = s.CarriedBy(carrier);
            if (c.Count > 0 && c.TrapDefId == trapDefId) return PotSetSource.Carried;
            return Unplaced(save, trapDefId) > 0 ? PotSetSource.Locker : PotSetSource.None;
        }

        /// <summary>
        /// A pot of <paramref name="trapDefId"/> went over the side from <paramref name="from"/> (read by
        /// <see cref="SetSourceFor"/> before the set was written): off the deck stack, or out of his arms. A pot from
        /// the locker needs nothing: once it is set the remainder counts it gone.
        /// </summary>
        public static PotSetSource TakeForSet(SaveData save, string trapDefId, IPotStackSpot deck, PotSetSource from, string carrier)
        {
            if (from == PotSetSource.DeckStack && _state.RemoveDirect(deck.SpotId, trapDefId)) NotifyChanged();
            else if (from == PotSetSource.Carried && _state.ReleaseCarried(carrier)) NotifyChanged();   // his hands let it go
            return from;
        }

        /// <summary>
        /// A pot of <paramref name="trapDefId"/> hauled and kept aboard for good: onto <paramref name="deck"/>'s
        /// stack when it has room (it stops weighing as the worked pot the same moment it weighs in the stack),
        /// else it is simply his again in the locker. True when it went onto the stack.
        /// </summary>
        public static bool ReturnFromWork(string trapDefId, IPotStackSpot deck)
        {
            if (deck == null || !deck.IsLive) return false;
            if (State.AddDirect(deck.SpotId, trapDefId, 1, deck.Capacity) <= 0) return false;
            NotifyChanged();
            return true;
        }

        public static PotStackRefusal TryStack(IPotStackSpot spot, string carrier)
        {
            if (spot == null || !spot.IsLive) return PotStackRefusal.NoSpot;
            PotStackRefusal why = State.TryStack(spot.SpotId, spot.Capacity, carrier);
            if (why == PotStackRefusal.None) NotifyChanged();
            return why;
        }

        public static PotStackRefusal TryTake(IPotStackSpot spot, string carrier, out string trapDefId)
        {
            trapDefId = "";
            if (spot == null || !spot.IsLive) return PotStackRefusal.NoSpot;
            PotStackRefusal why = State.TryTake(spot.SpotId, carrier, out trapDefId);
            if (why == PotStackRefusal.None) NotifyChanged();
            return why;
        }

        public static void NotifyChanged() => Changed?.Invoke();

        private static void OnSaveSnapshotting(SaveSnapshotting _) => WriteTo(GameServices.Save?.Current);

        /// <summary>
        /// Write the stacks into <paramref name="save"/>'s rows (just before every save): the snapshot, with the pot
        /// in his arms put back on the stack it came from or the nearest of his stacks with room
        /// (<see cref="PotStacksState.SaveRows"/>). Only the save he is playing is written.
        /// </summary>
        public static void WriteTo(SaveData save)
        {
            if (save == null || !ReferenceEquals(save, _bound)) return;
            save.PotStacks = _state.SaveRows(CapacityOf, (fromId, id) =>
            {
                IPotStackSpot from = PotStackSpots.ById(fromId), s = PotStackSpots.ById(id);
                Vector2 at = from != null ? from.WorldPosition : Vector2.zero;
                return s != null ? (s.WorldPosition - at).sqrMagnitude : float.MaxValue;
            });
        }

        /// <summary>The pots spot <paramref name="spotId"/> holds: a live spot's own, else a wharf entry's, else no limit.</summary>
        public static int CapacityOf(string spotId)
        {
            IPotStackSpot s = PotStackSpots.ById(spotId);
            if (s != null) return s.Capacity;
            if (Def?.WharfSpots != null)
                foreach (WharfPotStackSpotEntry e in Def.WharfSpots) if (e.SpotId == spotId) return WharfCapacity(e);
            return int.MaxValue;
        }

        /// <summary>A plain sentence for a refusal, for the toast.</summary>
        public static string Message(PotStackRefusal why) => why switch
        {
            PotStackRefusal.SpotFull => "No room for another pot here.",
            PotStackRefusal.LicenceCap => "Your licence covers no more pots.",
            PotStackRefusal.OtherTrap => "That stack is of another kind of trap.",
            PotStackRefusal.Empty => "No pots left on this stack.",
            PotStackRefusal.NothingCarried => "You have no pot in hand.",
            PotStackRefusal.NoSpot => "Nowhere to stack a pot here.",
            _ => "",
        };
    }

    /// <summary>
    /// <b>The pot stack rows in the save</b> (v32, <see cref="SaveData.PotStacks"/>). The load repair lives here so
    /// the writer and the load agree: asset-free and idempotent.
    /// </summary>
    public static class PotStackRows
    {
        /// <summary>
        /// A null row, a row with no spot or trap id, or a count that is not above zero is dropped. A second row for
        /// a spot already seen is merged into the first when it is the same trap and dropped when it is not. Then
        /// no kind may have more pots stacked than he owns and has not set (owned less set): the excess is taken off
        /// the last rows first. Ids are never rewritten and the remaining rows keep their order.
        /// </summary>
        public static void Heal(SaveData save)
        {
            if (save == null) return;
            save.PotStacks ??= new List<PotStackRecord>();
            List<PotStackRecord> rows = save.PotStacks;
            var first = new Dictionary<string, PotStackRecord>(StringComparer.Ordinal);
            for (int i = 0; i < rows.Count; i++)
            {
                PotStackRecord r = rows[i];
                if (r == null || string.IsNullOrEmpty(r.SpotId) || string.IsNullOrEmpty(r.TrapDefId) || r.Count <= 0)
                {
                    rows.RemoveAt(i--);
                    continue;
                }
                if (first.TryGetValue(r.SpotId, out PotStackRecord kept))
                {
                    if (kept.TrapDefId == r.TrapDefId) kept.Count += r.Count;
                    rows.RemoveAt(i--);
                    continue;
                }
                first.Add(r.SpotId, r);
            }
            var kinds = new HashSet<string>(StringComparer.Ordinal);
            foreach (PotStackRecord r in rows) kinds.Add(r.TrapDefId);
            foreach (string kind in kinds)
            {
                int allowed = Mathf.Max(0, PotLocker.OwnedCount(save, kind) - PotLocker.DeployedCount(save, kind));
                int stacked = 0;
                foreach (PotStackRecord r in rows) if (r.TrapDefId == kind) stacked += r.Count;
                for (int i = rows.Count - 1; i >= 0 && stacked > allowed; i--)
                {
                    if (rows[i].TrapDefId != kind) continue;
                    int cut = Mathf.Min(rows[i].Count, stacked - allowed);
                    rows[i].Count -= cut;
                    stacked -= cut;
                    if (rows[i].Count <= 0) rows.RemoveAt(i);
                }
            }
        }
    }
}