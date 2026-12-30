using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Fishing
{
    /// <summary>
    /// Where a banded keeper goes: the boat's hold, and when that is full any container within reach of the man
    /// who has it (in his other hand, set down on the deck, standing on the wharf alongside). One
    /// <see cref="IHold"/>, so the hand's banding and the squaring-away of a pot use the same places.
    /// </summary>
    public sealed class DeckStow : IHold
    {
        private readonly IHold _hold;
        private readonly System.Func<Vector2> _where;
        private readonly System.Func<float> _reach;

        public DeckStow(IHold hold, System.Func<Vector2> where, System.Func<float> reach)
        {
            _hold = hold;
            _where = where;
            _reach = reach;
        }

        /// <summary>True when the last one taken went into a container beside him, not into the hold.</summary>
        public bool WentBeside { get; private set; }

        public int CapacityUnits => _hold != null ? _hold.CapacityUnits : 0;
        public int UsedUnits => _hold != null ? _hold.UsedUnits : 0;
        public IReadOnlyList<CatchItem> Items => _hold != null ? _hold.Items : System.Array.Empty<CatchItem>();
        public void Clear() => _hold?.Clear();

        public bool TryAdd(CatchItem item)
        {
            WentBeside = false;
            if (_hold != null && _hold.TryAdd(item)) return true;
            return WentBeside = SavedCarriables.TryStowNear(item, _where(), _reach());
        }
    }
}
