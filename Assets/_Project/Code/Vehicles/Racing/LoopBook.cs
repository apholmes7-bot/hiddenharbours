using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>Where a loop's numbers are kept.</summary>
    public interface ILoopNumbers
    {
        bool TryGet(string key, out double value);
        void Set(string key, double value);
    }

    /// <summary>Numbers that last as long as the loaded game.</summary>
    public sealed class SessionLoopNumbers : ILoopNumbers
    {
        private readonly Dictionary<string, double> _kept = new Dictionary<string, double>();
        public bool TryGet(string key, out double value) => _kept.TryGetValue(key, out value);
        public void Set(string key, double value) => _kept[key] = value;
    }

    /// <summary>Numbers in the player's saved game. They reach the disk with the next save.</summary>
    public sealed class SavedLoopNumbers : ILoopNumbers
    {
        public bool TryGet(string key, out double value) => SaveNumbers.TryGet(GameServices.Save?.Current, key, out value);
        public void Set(string key, double value) => SaveNumbers.Set(GameServices.Save?.Current, key, value);
    }

    /// <summary>What finishing a loop leaves behind: the best time on each machine, the notes the islanders talk from, and the
    /// small daily pay for beating yourself. The first prize is not here: somebody hands that over.</summary>
    public sealed class LoopBook
    {
        public const float TenthsPerSecond = 10f;

        public readonly struct Entry
        {
            public readonly bool NewBest;
            public readonly int Coins;
            public Entry(bool newBest, int coins) { NewBest = newBest; Coins = coins; }
        }

        /// <summary>Where the game keeps them.</summary>
        public static ILoopNumbers KeptNumbers() => new SavedLoopNumbers();

        private readonly DirtLoopDef _loop;
        private readonly ILoopNumbers _numbers;

        public LoopBook(DirtLoopDef loop, ILoopNumbers numbers)
        {
            _loop = loop;
            _numbers = numbers;
        }

        /// <summary>A time as it is shown, kept and compared: in whole tenths.</summary>
        public static int Tenths(float seconds) => Mathf.RoundToInt(seconds * TenthsPerSecond);

        private string BestKey(string vehicleId) => SaveNumberKeys.DirtLoopBest(_loop.Id, vehicleId);
        private string PaidKey => SaveNumberKeys.DirtLoopPaidDay(_loop.Id);

        /// <summary>Seconds; 0 when this machine has never been round.</summary>
        public float Best(string vehicleId)
            => _numbers.TryGet(BestKey(vehicleId), out double tenths) ? (float)tenths / TenthsPerSecond : 0f;

        public Entry Finish(string vehicleId, float seconds, LoopPostedTime[] posted, ISaveService save, IWallet wallet, int day)
        {
            int tenths = Tenths(seconds);
            bool before = _numbers.TryGet(BestKey(vehicleId), out double was);
            bool better = before && tenths < was;
            bool paid = _numbers.TryGet(PaidKey, out double last) && (int)last == day;
            int coins = better && !paid && wallet != null ? _loop.DailyCoins : 0;
            // Everything is changed before anything is written.
            using (save?.DeferWrites())
            {
                if (!before || better) _numbers.Set(BestKey(vehicleId), tenths);
                if (coins > 0)
                {
                    wallet.Add(coins);
                    _numbers.Set(PaidKey, day);
                }
                int beaten = LoopPostedTime.Beaten(posted, seconds);
                save?.SetFlag(LoopNotes.Rode(_loop.Id, vehicleId), true);
                save?.SetFlag(LoopNotes.Slow(_loop.Id), beaten == 0);
                if (beaten == posted.Length) save?.SetFlag(LoopNotes.Won(_loop.Id), true);
                if (!before || better) save?.Save();
            }
            return new Entry(better, coins);
        }
    }
}
