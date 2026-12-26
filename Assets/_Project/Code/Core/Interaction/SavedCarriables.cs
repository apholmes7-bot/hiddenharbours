using System.Collections.Generic;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>A carried thing the save can put back</b> (save v30): a thing placed in a region with an authored id,
    /// so a load can find THAT one again and put it in the hand it was in, or on the deck it stood on, instead
    /// of leaving it at its scene spot. Implemented by the Player lane's carriables (the tool, the pail, the
    /// fuel can); read by the Player lane's hands and the Boats lane's deck host through Core (rule 4).
    /// </summary>
    public interface ISavedCarriable : ICarriable
    {
        /// <summary>The authored instance id this thing was placed under in its region, or null/empty when it
        /// has none (a thing made at runtime, or placed without an id): such a thing cannot be found again after
        /// a load, so it is not saved as held or set down.</summary>
        string SaveInstanceId { get; }

        /// <summary>True while it is NOT at its scene spot: in a hand, or standing on a deck. The duplicate
        /// rule reads it (<see cref="SavedCarriables.Register"/>).</summary>
        bool AwayFromItsSpot { get; }

        /// <summary>Write what is in it: a pail's catch into <paramref name="catchRows"/> (cleared first), a
        /// can's litres into <paramref name="litres"/>. A thing that holds nothing writes nothing.</summary>
        void SaveContents(List<HeldCatchDto> catchRows, out float litres);

        /// <summary>Put back what was in it, as <see cref="SaveContents"/> wrote it. Load only.</summary>
        void LoadContents(IReadOnlyList<HeldCatchDto> catchRows, float litres);
    }

    /// <summary>
    /// <b>Every placed carried thing that is loaded, by its authored id</b> — how a load finds the shovel it
    /// saved in his hand, and the rule that keeps a thing from being in two places at once.
    ///
    /// <para>A thing registers in <c>Awake</c> (so a thing in a region that is loaded but switched off is
    /// found too) and leaves in <c>OnDestroy</c>. <b>The duplicate rule:</b> when a region is loaded (again)
    /// while the thing with the same id is already in a hand or on a deck, the newcomer is the scene's second
    /// copy and must go; <see cref="Register"/> answers false and the newcomer removes itself.</para>
    ///
    /// <para>World state, not per player: one shovel is one shovel whoever holds it. A destroyed thing's
    /// entry is dropped the next time it is read (<see cref="TryGet"/>).</para>
    /// </summary>
    public static class SavedCarriables
    {
        private static readonly Dictionary<string, ISavedCarriable> _live =
            new Dictionary<string, ISavedCarriable>(System.StringComparer.Ordinal);

        private static readonly HashSet<ISavedCarriable> _setDown = new HashSet<ISavedCarriable>();

        /// <summary>Counts every thing that has registered: a change means something may have to be put back.</summary>
        public static int Arrivals { get; private set; }

        /// <summary>Remember (or forget) that this thing lies ashore where he left it, not at its scene spot. A
        /// second copy of it from a region that loads again is then turned away.</summary>
        public static void MarkSetDown(ISavedCarriable thing, bool down)
        {
            if (thing == null) return;
            if (down) _setDown.Add(thing); else _setDown.Remove(thing);
        }

        /// <summary>True while <see cref="MarkSetDown"/> says so.</summary>
        public static bool IsSetDown(ISavedCarriable thing) => thing != null && _setDown.Contains(thing);

        /// <summary>Forget every mark: another game's rows are about to be laid out.</summary>
        public static void ClearSetDown() => _setDown.Clear();

        /// <summary>How many are registered. For tests.</summary>
        public static int Count => _live.Count;

        /// <summary>
        /// Register a placed thing. False when another live thing already holds its id AND is away from its
        /// spot (held or on a deck): this one is a second copy of a thing that is elsewhere, and its caller
        /// removes it. True otherwise (also for a thing with no id, which is simply not registered).
        /// </summary>
        public static bool Register(ISavedCarriable thing)
        {
            if (thing == null) return true;
            string id = thing.SaveInstanceId;
            if (string.IsNullOrEmpty(id)) return true;
            if (_live.TryGetValue(id, out ISavedCarriable other) && Alive(other) && !ReferenceEquals(other, thing))
                return !other.AwayFromItsSpot && !IsSetDown(other);   // two at their spots: the first keeps the id
            _live[id] = thing;
            Arrivals++;
            return true;
        }

        /// <summary>Forget a thing that is going away. Only removes the entry if it is this thing's.</summary>
        public static void Unregister(ISavedCarriable thing)
        {
            if (thing == null) return;
            _setDown.Remove(thing);
            string id = thing.SaveInstanceId;
            if (string.IsNullOrEmpty(id)) return;
            if (_live.TryGetValue(id, out ISavedCarriable mine) && ReferenceEquals(mine, thing)) _live.Remove(id);
        }

        /// <summary>The live thing with this authored id, or false (not loaded yet, or never placed).</summary>
        public static bool TryGet(string id, out ISavedCarriable thing)
        {
            thing = null;
            if (string.IsNullOrEmpty(id) || !_live.TryGetValue(id, out ISavedCarriable found)) return false;
            if (!Alive(found)) { _live.Remove(id); return false; }
            thing = found;
            return true;
        }

        /// <summary>Put <paramref name="item"/> into the nearest container within <paramref name="reach"/> metres of
        /// <paramref name="at"/> that takes it: in his hands, on the deck or on the ground. Ties go by id. False
        /// when none does. Event time only.</summary>
        public static bool TryStowNear(CatchItem item, UnityEngine.Vector2 at, float reach)
        {
            _refused.Clear();
            while (true)
            {
                ISavedCarriable best = null;
                float bestSqr = reach * reach;
                foreach (KeyValuePair<string, ISavedCarriable> pair in _live)
                {
                    ISavedCarriable c = pair.Value;
                    if (!Alive(c) || !(c is IHold) || c.Transform == null || !c.Transform.gameObject.activeInHierarchy
                        || _refused.Contains(c)) continue;
                    float sqr = ((UnityEngine.Vector2)c.Transform.position - at).sqrMagnitude;
                    if (sqr > bestSqr || (sqr == bestSqr && best != null
                        && string.CompareOrdinal(c.SaveInstanceId, best.SaveInstanceId) > 0)) continue;
                    best = c;
                    bestSqr = sqr;
                }
                if (best == null) return false;
                if (((IHold)best).TryAdd(item)) return true;
                _refused.Add(best);
            }
        }

        private static readonly List<ISavedCarriable> _refused = new List<ISavedCarriable>();

        /// <summary>Forget everything (teardown, tests; and on entering play mode with domain reload off).</summary>
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            _live.Clear();
            _setDown.Clear();
        }

        private static bool Alive(ISavedCarriable c) => !(c is UnityEngine.Object o && o == null);
    }

    /// <summary>
    /// Raised by the save service just before it copies the live game into the save blob and writes it: the
    /// edge on which a lane that holds live state with no change signal of its own (what is in the hands, what
    /// stands on a deck) writes its rows. Raised only for a write that is allowed to happen. Carries nothing:
    /// readers write into <see cref="ISaveService.Current"/>.
    /// </summary>
    public readonly struct SaveSnapshotting
    {
    }
}
