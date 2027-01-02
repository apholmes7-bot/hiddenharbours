using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>How the demo ends</b>, and only in the demo configuration (<see cref="DemoBuild.Enabled"/>). Where
    /// the ferry stands (<see cref="DemoFerry.Stands"/>) it ends when the player goes aboard
    /// (<see cref="Board"/>), on whatever day that is, and the word is just a word. Where she does not, it
    /// ends at the islander's word (<see cref="StoryWordGiven"/>). Either way the ending is recorded in the
    /// save's existing flag list and <see cref="DemoEnded"/> is raised for whoever shows it. In the full
    /// game nothing here does anything.
    ///
    /// <para><b>The ending is the household's.</b> The word is heard by whoever talked to her; the
    /// ending is raised for everyone. Only the host owns the save, so only the host writes
    /// (<see cref="IsHost"/>); a guest raises the same signal and writes nothing. Until there is more
    /// than one player the host is always here.</para>
    ///
    /// <para>It owns no screen and moves nobody. Nothing here runs per frame.</para>
    /// </summary>
    public static class DemoWeek
    {
        /// <summary>The saved flag that says this demo game has ended. A key in the existing flag list;
        /// no saved field and no format change. The full game never writes or reads it.</summary>
        public const string EndedKey = "demo.island_week_ended";

        /// <summary>Whether this machine owns the save. Null (the only state today) means it does. A
        /// session with guests assigns this; a guest then never writes the ending.</summary>
        public static Func<bool> IsHost { get; set; }

        /// <summary>
        /// True from "yes, cast off" until the title is back. Nothing is written in between
        /// (<see cref="SaveService.Save"/>), whichever way the player leaves, so the game opens again on the
        /// morning she was boarded.
        /// </summary>
        public static bool Sailing { get; private set; }

        /// <summary>The title is up, or a fixture is done: saves may be written again.</summary>
        public static void EndSailing() => Sailing = false;

        private static bool HostHere => IsHost == null || IsHost();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install()
        {
            IsHost = null;
            EndSailing();
            Listen();
        }

        /// <summary>Listen for the word. Safe to call again: it never listens twice, and a call after
        /// the bus was cleared puts the listener back.</summary>
        public static void Listen()
        {
            EventBus.Unsubscribe<StoryWordGiven>(OnWordSignal);
            EventBus.Subscribe<StoryWordGiven>(OnWordSignal);
        }

        /// <summary>True when this is the demo and its loaded game has ended. Read from the save, so it
        /// is still true after the game is closed and opened again.</summary>
        public static bool Ended
        {
            get
            {
                if (!DemoBuild.Enabled) return false;
                ISaveService save = GameServices.Save;
                return save != null && save.GetFlag(EndedKey);
            }
        }

        private static void OnWordSignal(StoryWordGiven word) => OnWord(in word);

        /// <summary>
        /// Decide whether this word ends the demo, and end it. True when it did. Never twice for one
        /// game: once the ending is in the save, a second word (or the same one raised again) ends
        /// nothing.
        /// </summary>
        public static bool OnWord(in StoryWordGiven word)
        {
            if (!DemoBuild.Enabled || !word.EndsDemo || DemoFerry.Stands) return false;

            if (HostHere)
            {
                ISaveService save = GameServices.Save;
                if (save == null || save.Current == null || save.GetFlag(EndedKey)) return false;
                save.SetFlag(EndedKey, true);   // the flag write is the save: the demo's own file
            }

            EventBus.Publish(new DemoEnded(false));
            return true;
        }

        /// <summary>
        /// Go aboard: write the game once with the ending in it, hold every later write, and raise the
        /// ending. False when she cannot be boarded now. A game that ended before, at the word or aboard,
        /// ends again: the scene and the card are shown each time.
        /// </summary>
        public static bool Board()
        {
            if (Sailing || !DemoFerry.BoardingNow) return false;

            if (HostHere)
            {
                ISaveService save = GameServices.Save;
                if (save == null || save.Current == null) return false;
                using (save.DeferWrites())
                {
                    if (!save.GetFlag(EndedKey)) save.SetFlag(EndedKey, true);
                    save.Save();    // a second boarding changes no flag, and is still this morning's save
                }
            }

            Sailing = true;
            EventBus.Publish(new DemoEnded(true));
            return true;
        }
    }
}
