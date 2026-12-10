using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// One stack of the player's own pots: where it stands (<see cref="SpotId"/>, a deck or a wharf spot), which
    /// trap it is (<see cref="TrapDefId"/>, a stable <c>TrapDef</c> id) and how many pots are in it. A plain
    /// serialisable row so a later save step can store a list of these as it is; nothing saves it today.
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
    /// The player's pot stacks as plain data: a list of <see cref="PotStackRecord"/> plus the pots in his hands
    /// (<see cref="Carried"/>). Pure, engine-light, and checked by EditMode tests. Every pot he has is in exactly one
    /// place: a stack, his hands, or (outside this ledger) set on the bottom. The licence cap counts the first two.
    /// </summary>
    public sealed class PotStacksState
    {
        private readonly List<PotStackRecord> _records = new List<PotStackRecord>();

        public IReadOnlyList<PotStackRecord> Records => _records;

        /// <summary>Pots in his hands (one, two-handed). Transient: a later save step stores it with the held item.</summary>
        public int Carried { get; private set; }

        /// <summary>The trap of the pot in his hands, or empty.</summary>
        public string CarriedTrapDefId { get; private set; } = "";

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

        /// <summary>Pots he has on stacks or in hand: what the licence cap counts here.</summary>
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

        /// <summary>Replace every stack with <paramref name="start"/> (merged by spot) and empty his hands.</summary>
        public void Seed(IEnumerable<PotStackRecord> start)
        {
            _records.Clear();
            Carried = 0;
            CarriedTrapDefId = "";
            if (start == null) return;
            foreach (PotStackRecord s in start)
            {
                if (s == null || string.IsNullOrEmpty(s.SpotId) || string.IsNullOrEmpty(s.TrapDefId) || s.Count <= 0) continue;
                PotStackRecord r = Find(s.SpotId);
                if (r == null) _records.Add(s.Copy());
                else if (r.TrapDefId == s.TrapDefId) r.Count += s.Count;
            }
        }

        /// <summary>A copy of every non-empty stack: what a save step would write.</summary>
        public PotStackRecord[] Snapshot()
        {
            var list = new List<PotStackRecord>(_records.Count);
            foreach (PotStackRecord r in _records) if (r.Count > 0) list.Add(r.Copy());
            return list.ToArray();
        }

        /// <summary>
        /// Can the pot in his hands go onto <paramref name="spotId"/>, which holds at most
        /// <paramref name="spotCapacity"/>? It is already his, so the licence cap does not bite here.
        /// </summary>
        public PotStackRefusal CanStack(string spotId, int spotCapacity)
        {
            if (string.IsNullOrEmpty(spotId)) return PotStackRefusal.NoSpot;
            if (Carried <= 0) return PotStackRefusal.NothingCarried;
            PotStackRecord r = Find(spotId);
            if (r != null && r.Count > 0 && r.TrapDefId != CarriedTrapDefId) return PotStackRefusal.OtherTrap;
            if ((r != null ? r.Count : 0) >= spotCapacity) return PotStackRefusal.SpotFull;
            return PotStackRefusal.None;
        }

        /// <summary>Put the pot in his hands on the stack at <paramref name="spotId"/>.</summary>
        public PotStackRefusal TryStack(string spotId, int spotCapacity)
        {
            PotStackRefusal why = CanStack(spotId, spotCapacity);
            if (why != PotStackRefusal.None) return why;
            PotStackRecord r = Find(spotId);
            if (r == null) _records.Add(r = new PotStackRecord(spotId, CarriedTrapDefId, 0));
            else if (r.Count == 0) r.TrapDefId = CarriedTrapDefId;
            r.Count++;
            Carried--;
            if (Carried == 0) CarriedTrapDefId = "";
            return PotStackRefusal.None;
        }

        /// <summary>Can he take a pot off <paramref name="spotId"/>? His hands must be free of pots.</summary>
        public PotStackRefusal CanTake(string spotId)
        {
            if (string.IsNullOrEmpty(spotId)) return PotStackRefusal.NoSpot;
            if (CountAt(spotId) <= 0) return PotStackRefusal.Empty;
            return PotStackRefusal.None;
        }

        /// <summary>Take the top pot off <paramref name="spotId"/> into his hands.</summary>
        public PotStackRefusal TryTake(string spotId, out string trapDefId)
        {
            trapDefId = "";
            PotStackRefusal why = CanTake(spotId);
            if (why != PotStackRefusal.None) return why;
            PotStackRecord r = Find(spotId);
            trapDefId = r.TrapDefId;
            r.Count--;
            Carried++;
            CarriedTrapDefId = trapDefId;
            return PotStackRefusal.None;
        }

        /// <summary>
        /// Lift a loose pot (one that is in no stack: bought, given, brought up from the bottom) into his hands.
        /// This is where the licence cap bites: he may have at most <paramref name="licenceCap"/> pots.
        /// </summary>
        public PotStackRefusal TryTakeLoose(string trapDefId, int licenceCap)
        {
            if (string.IsNullOrEmpty(trapDefId)) return PotStackRefusal.NothingCarried;
            if (HeldPots >= licenceCap) return PotStackRefusal.LicenceCap;
            Carried++;
            CarriedTrapDefId = trapDefId;
            return PotStackRefusal.None;
        }

        /// <summary>The pot in his hands leaves the ledger (set over the side, set down loose). False when none is held.</summary>
        public bool ReleaseCarried()
        {
            if (Carried <= 0) return false;
            Carried--;
            if (Carried == 0) CarriedTrapDefId = "";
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

    /// <summary>
    /// The session's ledger of the player's pot stacks (<see cref="State"/>) and the data that bounds it
    /// (<see cref="Def"/>). Not saved: on every load the stacks start from <see cref="PlayerPotStacksDef.Starting"/>.
    /// Anyone who changes the state calls <see cref="NotifyChanged"/> so the stacks are redrawn and re-weighed.
    /// </summary>
    public static class PlayerPotStacks
    {
        public static PotStacksState State { get; } = new PotStacksState();

        public static PlayerPotStacksDef Def { get; private set; }

        public static event Action Changed;

        /// <summary>The licence's pot allowance (0 with no data: nothing loose may be taken).</summary>
        public static int LicenceCap => Def != null ? Def.LicenceCap : 0;

        /// <summary>Start the session's stacks from <paramref name="def"/>'s authored starting state.</summary>
        public static void Begin(PlayerPotStacksDef def)
        {
            Def = def;
            State.Seed(def != null ? def.Starting : null);
            NotifyChanged();
        }

        public static PotStackRefusal TryStack(IPotStackSpot spot)
        {
            if (spot == null || !spot.IsLive) return PotStackRefusal.NoSpot;
            PotStackRefusal why = State.TryStack(spot.SpotId, spot.Capacity);
            if (why == PotStackRefusal.None) NotifyChanged();
            return why;
        }

        public static PotStackRefusal TryTake(IPotStackSpot spot, out string trapDefId)
        {
            trapDefId = "";
            if (spot == null || !spot.IsLive) return PotStackRefusal.NoSpot;
            PotStackRefusal why = State.TryTake(spot.SpotId, out trapDefId);
            if (why == PotStackRefusal.None) NotifyChanged();
            return why;
        }

        public static void NotifyChanged() => Changed?.Invoke();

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
}
