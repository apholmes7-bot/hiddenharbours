using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>Adds what a neighbour has to tell or hand over once to a talk, and settles it when the talk is heard to its end.</summary>
    public static class SayOnceTalk
    {
        private static SayOnceDef[] _all;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _all = null;

        /// <summary>Speak from these instead of the ones in Resources (tests). Null = the ones in Resources.</summary>
        public static void Use(SayOnceDef[] all) => _all = all;

        public static SayOnceDef[] All => _all ??= Resources.LoadAll<SayOnceDef>(SayOnceDef.ResourcesFolder);

        /// <summary>What this person is due to say first, or null.</summary>
        public static SayOnceDef DueFrom(string npcId, IFlagStore flags, int dayIndex)
        {
            SayOnceDef due = null;
            foreach (SayOnceDef one in All)
                if (one != null && one.NpcId == npcId && IsDue(one, flags, dayIndex)
                    && (due == null || ComesBefore(one, due))) due = one;
            return due;
        }

        private static bool ComesBefore(SayOnceDef one, SayOnceDef than)
            => one.Order != than.Order ? one.Order < than.Order : string.CompareOrdinal(one.Id, than.Id) < 0;

        private static bool IsDue(SayOnceDef one, IFlagStore flags, int dayIndex)
        {
            if (dayIndex + 1 < one.FromDay || string.IsNullOrEmpty(one.HeardFlag) || flags.Get(one.HeardFlag)) return false;
            foreach (string need in one.NeedsFlags) if (!flags.Get(need)) return false;
            foreach (string over in one.UnlessFlags) if (flags.Get(over)) return false;
            return true;
        }

        public static string[] WithLines(string npcId, string[] lines, IFlagStore flags, out Action whenHeard)
        {
            whenHeard = null;
            IGameClock clock = GameServices.Clock;
            if (string.IsNullOrEmpty(npcId) || flags == null || clock == null) return lines;
            SayOnceDef due = DueFrom(npcId, flags, clock.DayIndex);
            if (due == null) return lines;
            whenHeard = () => Settle(due, flags, GameServices.Wallet);
            int own = lines?.Length ?? 0;
            var all = new string[own + due.Lines.Length];
            if (own > 0) Array.Copy(lines, all, own);
            Array.Copy(due.Lines, 0, all, own, due.Lines.Length);
            return all;
        }

        /// <summary>Heard: the coins once, then the note, which also writes them.</summary>
        public static void Settle(SayOnceDef one, IFlagStore flags, IWallet wallet)
        {
            if (one == null || flags == null || flags.Get(one.HeardFlag)) return;
            if (one.Coins > 0) wallet?.Add(one.Coins);
            flags.Set(one.HeardFlag, true);
            if (!string.IsNullOrEmpty(one.Notice)) EventBus.Publish(new DevNotice(one.Notice));
        }
    }
}
