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
        /// <summary>Every pot he owns of this kind is already out: set, aboard, stacked or in arms.</summary>
        NoneInLocker = 7,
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
        /// fits nowhere is left out of the rows: it is still owned, and counts as in the locker after a load. A spot
        /// that is not live reads its capacity as the count it already holds, so it is never written above what was
        /// read. Live state is untouched.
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
        /// Can one pot of <paramref name="trapDefId"/> come out of the locker onto <paramref name="spotId"/>?
        /// <paramref name="unplaced"/> is how many of his owned pots are in the locker; <paramref name="outOfLocker"/>
        /// is how many are already out (set, aboard, stacked, in arms). This is where the licence cap bites: at most
        /// <paramref name="licenceCap"/> pots out of the locker.
        /// </summary>
        public PotStackRefusal CanBringOut(string spotId, string trapDefId, int spotCapacity, int unplaced,
                                           int outOfLocker, int licenceCap)
        {
            if (string.IsNullOrEmpty(spotId) || string.IsNullOrEmpty(trapDefId)) return PotStackRefusal.NoSpot;
            if (unplaced <= 0) return PotStackRefusal.NoneInLocker;
            if (outOfLocker >= licenceCap) return PotStackRefusal.LicenceCap;
            PotStackRecord r = Find(spotId);
            if (r != null && r.Count > 0 && r.TrapDefId != trapDefId) return PotStackRefusal.OtherTrap;
            if ((r != null ? r.Count : 0) >= spotCapacity) return PotStackRefusal.SpotFull;
            return PotStackRefusal.None;
        }

        /// <summary>Bring one pot out of the locker onto <paramref name="spotId"/> (see <see cref="CanBringOut"/>).</summary>
        public PotStackRefusal TryBringOut(string spotId, string trapDefId, int spotCapacity, int unplaced,
                                           int outOfLocker, int licenceCap)
        {
            PotStackRefusal why = CanBringOut(spotId, trapDefId, spotCapacity, unplaced, outOfLocker, licenceCap);
            if (why != PotStackRefusal.None) return why;
            AddDirect(spotId, trapDefId, 1, spotCapacity);
            return PotStackRefusal.None;
        }

        /// <summary>
        /// Trim every stack to <paramref name="knownCapacity"/> where that is known (a value of zero or more; a
        /// negative value means the spot is not live and its row keeps its count). Pots trimmed off are not lost:
        /// they are still owned and count as in the locker. Returns how many were trimmed.
        /// </summary>
        public int CapTo(Func<string, int> knownCapacity) => PotStackRows.Cap(_records, knownCapacity);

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

        /// <summary>Where the pot with this number (the first is 0) stands or would stand: the foot of its column and the
        /// pot's own foot, both as drawn. False = this spot cannot say.</summary>
        bool TryPlace(int index, out Vector2 column, out Vector2 pot, out float heading)
        {
            column = pot = WorldPosition;
            heading = 0f;
            return false;
        }
    }

    /// <summary>The live stack spots, registered by whoever draws them; read by the hands that stack and take.</summary>
    public static class PotStackSpots
    {
        private static readonly List<IPotStackSpot> Spots = new List<IPotStackSpot>();

        public static int Count => Spots.Count;
        public static IPotStackSpot Get(int i) => Spots[i];

        public static void Register(IPotStackSpot spot)
        {
            if (spot == null) return;
            if (!Spots.Contains(spot)) Spots.Add(spot);
            // A spot registers again once configured: a deck now known trims a row the save held above its room.
            PlayerPotStacks.CapToLiveSpots();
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
    /// (<see cref="Unplaced"/>). Nothing moves a pot onto a stack on its own: a load, a bind and a purchase leave
    /// the locker as it was, and a pot reaches a stack only by his own act ("Bring a pot out" at his wharf spot,
    /// or stacking the pot in his arms). Anyone who changes the stacks calls <see cref="NotifyChanged"/> so they
    /// are redrawn and re-weighed.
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

        /// <summary>
        /// Every source of pots being worked on a deck right now (each deck-work controller registers its own).
        /// <see cref="AboardOf"/> sums them, so two decks worked at once both count; no source replaces another.
        /// </summary>
        private static readonly List<Func<string, int>> AboardCounters = new List<Func<string, int>>();

        public static void AddAboardCounter(Func<string, int> counter)
        {
            if (counter != null && !AboardCounters.Contains(counter)) AboardCounters.Add(counter);
        }

        public static void RemoveAboardCounter(Func<string, int> counter) => AboardCounters.Remove(counter);

        /// <summary>Pots of <paramref name="trapDefId"/> being worked on every deck.</summary>
        public static int AboardOf(string trapDefId)
        {
            int n = 0;
            for (int i = 0; i < AboardCounters.Count; i++) n += Mathf.Max(0, AboardCounters[i](trapDefId));
            return n;
        }

        public static event Action Changed;

        /// <summary>
        /// How high one wharf stack goes: the shore pot's tiers (<c>PotStackDef.ShoreTiers</c>), set by the runtime
        /// from that data. Zero until it is set, and a wharf spot then holds nothing.
        /// </summary>
        public static int ShoreTiers;

        /// <summary>The spot id of his deck stack aboard the hull <paramref name="hullId"/>: one per hull.</summary>
        public static string DeckSpotOf(string hullId) => DeckSpotOf(Def, hullId);

        /// <summary>The deck spot id <paramref name="def"/> names for the hull <paramref name="hullId"/>.</summary>
        public static string DeckSpotOf(PlayerPotStacksDef def, string hullId)
            => (def != null && !string.IsNullOrEmpty(def.DeckSpotId) ? def.DeckSpotId : PlayerPotStacksDef.DefaultDeckSpotId) +
               "." + (string.IsNullOrEmpty(hullId) ? "hull" : hullId);

        /// <summary>The live deck stack of the hull he is skipper of (<see cref="SaveData.ActiveHullId"/>), or null.</summary>
        public static IPotStackSpot ActiveDeck(SaveData save)
            => save == null || string.IsNullOrEmpty(save.ActiveHullId) ? null : PotStackSpots.ById(DeckSpotOf(save.ActiveHullId));

        /// <summary>The pots a wharf spot holds: stacks per row x rows x <see cref="ShoreTiers"/>.</summary>
        public static int WharfCapacity(WharfPotStackSpotEntry e)
            => Mathf.Max(1, e.StacksPerRow) * Mathf.Max(1, e.Rows) * Mathf.Max(0, ShoreTiers);

        /// <summary>
        /// The licence's pot allowance: how many of his pots may be out of the locker at once. Read where a pot
        /// leaves the locker for a stack (<see cref="TryBringOut"/>); a purchase is not capped. The tier is data
        /// (<see cref="PlayerPotStacksDef.LicenceTier"/>): the licence he holds in the save carries no tier yet.
        /// </summary>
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
            AboardCounters.Clear();
            ShoreTiers = 0;
            EventBus.Unsubscribe<SaveSnapshotting>(OnSaveSnapshotting);
        }

        /// <summary>
        /// When the current save is not the one the stacks are bound to (a load, a new game), bind to its rows.
        /// A row for a live spot is trimmed to that spot's room (the rest stays in the locker); nothing is stowed.
        /// Idempotent; cheap when nothing changed.
        /// </summary>
        public static void EnsureBound()
        {
            SaveData save = GameServices.Save?.Current;
            if (save == null || ReferenceEquals(save, _bound)) return;
            _bound = save;
            save.PotStacks ??= new List<PotStackRecord>();
            _state.Seed(save.PotStacks);
            CapAndTell();
        }

        /// <summary>Trim every stack whose spot is live to that spot's room. Called when a spot registers.</summary>
        public static void CapToLiveSpots()
        {
            if (CapAndTell() > 0) NotifyChanged();
        }

        /// <summary>
        /// Trim the stacks to their live spots' room and say once, in plain words, how many pots no longer fit aboard:
        /// they are his still, in the locker. A trimmed stack fits, so it is not said again.
        /// </summary>
        private static int CapAndTell()
        {
            int over = 0;
            for (int i = 0; i < PotStackSpots.Count; i++)
            {
                IPotStackSpot s = PotStackSpots.Get(i);
                if (s != null && s.IsLive && s.IsDeck && s.Capacity >= 0) over += Mathf.Max(0, _state.CountAt(s.SpotId) - s.Capacity);
            }
            int trimmed = _state.CapTo(LiveCapacity);
            if (over > 0) EventBus.Publish(new DevNotice(NotAboardNotice(over)));
            return trimmed;
        }

        /// <summary>What he is told when <paramref name="pots"/> of his pots no longer fit on a deck.</summary>
        public static string NotAboardNotice(int pots)
            => pots == 1 ? "1 pot would not fit aboard. It is in your pot locker."
                         : $"{pots} pots would not fit aboard. They are in your pot locker.";

        /// <summary>A live spot's room, or -1 when the spot is not live (its row keeps its count).</summary>
        private static int LiveCapacity(string spotId)
        {
            IPotStackSpot s = PotStackSpots.ById(spotId);
            return s != null ? s.Capacity : -1;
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
            int aboard = AboardOf(trapDefId);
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
        /// "Bring a pot out": one of his locker pots of the stacking trap (<see cref="PlayerPotStacksDef.TrapDefId"/>,
        /// the kind the stack art draws) goes onto the wharf spot <paramref name="spot"/>, by his own act. Refused
        /// on a deck, with none in the locker, at the licence cap (pots out of the locker), on another trap's stack,
        /// or when the spot is full. Nothing changes on a refusal.
        /// </summary>
        public static PotStackRefusal TryBringOut(SaveData save, IPotStackSpot spot)
        {
            PotStackRefusal why = CanBringOut(save, spot, out string trap, out int unplaced, out int outOfLocker);
            if (why != PotStackRefusal.None) return why;
            why = State.TryBringOut(spot.SpotId, trap, spot.Capacity, unplaced, outOfLocker, LicenceCap);
            if (why == PotStackRefusal.None) NotifyChanged();
            return why;
        }

        /// <summary>Would <see cref="TryBringOut"/> succeed here? Changes nothing.</summary>
        public static PotStackRefusal CanBringOut(SaveData save, IPotStackSpot spot)
            => CanBringOut(save, spot, out _, out _, out _);

        private static PotStackRefusal CanBringOut(SaveData save, IPotStackSpot spot, out string trap, out int unplaced,
                                                   out int outOfLocker)
        {
            trap = Def != null ? Def.TrapDefId : "";
            unplaced = 0;
            outOfLocker = 0;
            if (save == null || spot == null || !spot.IsLive || spot.IsDeck || string.IsNullOrEmpty(trap))
                return PotStackRefusal.NoSpot;
            PotStacksState s = State;   // bound to the save first
            if (!ReferenceEquals(save, _bound)) return PotStackRefusal.NoSpot;
            unplaced = Unplaced(save, trap);
            outOfLocker = PotLocker.OwnedCount(save, trap) - Mathf.Max(0, unplaced);
            return s.CanBringOut(spot.SpotId, trap, spot.Capacity, unplaced, outOfLocker, LicenceCap);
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
        /// A pot of <paramref name="trapDefId"/> hauled and kept aboard for good, called once it is off the bottom
        /// and no longer worked: onto <paramref name="deck"/>'s stack when it is the stack's own trap
        /// (<see cref="PlayerPotStacksDef.TrapDefId"/>) and the deck has room, else it is simply his again in the
        /// locker. Refused when <paramref name="save"/> is not the save the stacks are bound to, or when no owned pot
        /// of that kind is left in the locker to put there (stacked plus set may never exceed owned). True when it
        /// went onto the stack.
        /// </summary>
        public static bool ReturnFromWork(SaveData save, string trapDefId, IPotStackSpot deck)
        {
            if (save == null || deck == null || !deck.IsLive || Def == null || trapDefId != Def.TrapDefId) return false;
            PotStacksState s = State;   // bound to the save first
            if (!ReferenceEquals(save, _bound) || Unplaced(save, trapDefId) < 1) return false;
            if (s.AddDirect(deck.SpotId, trapDefId, 1, deck.Capacity) <= 0) return false;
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

        /// <summary>
        /// The pots spot <paramref name="spotId"/> holds: a live spot's own, else a wharf entry's, else (a deck that is
        /// not live) the count it already holds, so a save never writes it above what was read.
        /// </summary>
        public static int CapacityOf(string spotId)
        {
            IPotStackSpot s = PotStackSpots.ById(spotId);
            if (s != null) return s.Capacity;
            if (Def?.WharfSpots != null)
                foreach (WharfPotStackSpotEntry e in Def.WharfSpots) if (e.SpotId == spotId) return WharfCapacity(e);
            return _state.CountAt(spotId);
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
            PotStackRefusal.NoneInLocker => "No pots left in the locker.",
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
        /// the last rows first. Ids are never rewritten and the remaining rows keep their order. When
        /// <paramref name="knownCapacity"/> is given, a row whose spot it knows (zero or more) is also trimmed to that
        /// room; the trimmed pots stay owned and count as in the locker.
        /// </summary>
        public static void Heal(SaveData save, Func<string, int> knownCapacity = null)
        {
            if (save == null) return;
            HealRows(save);
            if (knownCapacity != null) Cap(save.PotStacks, knownCapacity);
        }

        /// <summary>
        /// Trim each row to <paramref name="knownCapacity"/> of its spot when that is zero or more; a negative value
        /// (the spot is not known) leaves the row as it is. Returns how many pots were trimmed.
        /// </summary>
        public static int Cap(List<PotStackRecord> rows, Func<string, int> knownCapacity)
        {
            if (rows == null || knownCapacity == null) return 0;
            int trimmed = 0;
            foreach (PotStackRecord r in rows)
            {
                if (r == null) continue;
                int cap = knownCapacity(r.SpotId);
                if (cap < 0 || r.Count <= cap) continue;
                trimmed += r.Count - cap;
                r.Count = cap;
            }
            return trimmed;
        }

        private static void HealRows(SaveData save)
        {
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