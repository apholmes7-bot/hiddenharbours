using System.Collections.Generic;
using HiddenHarbours.Core;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>Notices a task in the book being done</b> and says so on the bus (<see cref="QuestStepCompleted"/>).
    ///
    /// <para>A quest keeps no state (<see cref="QuestDef"/>): a step is done when its flag is set, and the flags
    /// are written from many places. So this does not hook the writers; it reads the same answer the book
    /// draws (<see cref="QuestBoard"/>) and reports the steps whose answer went from not done to done since
    /// the last look. What it remembers is that last look, in memory only: nothing is saved.</para>
    ///
    /// <para><b>A loaded or new game is a fresh first look.</b> <see cref="Observe"/> is handed the identity of
    /// the save it reads (the save's root object). When that changes, the steps are read and remembered with
    /// nothing published, so the steps a save already had done, and anything set while a new game is set up,
    /// never sound. A step of a quest that is not in the book yet (its opening flag unset) is remembered but
    /// not reported.</para>
    ///
    /// <para>Pure apart from the bus, allocation-free per look, and headless-testable with an
    /// <see cref="InMemoryFlagStore"/>.</para>
    /// </summary>
    public sealed class QuestCompletionWatch
    {
        /// <summary>How often the book's steps are read, real seconds. A step's flag is set by a beat the
        /// player has just played through, and its stinger needs no tighter timing than this; reading every
        /// frame would be a list scan per step per frame for an answer that changes a few times a game
        /// (rule 7, the slow tick).</summary>
        public const float CheckSeconds = 0.5f;

        private readonly QuestDef[] _quests;
        private readonly bool[][] _done;
        private object _lookedAt;
        private float _sinceCheck;

        public QuestCompletionWatch(IReadOnlyList<QuestDef> quests)
        {
            int n = quests != null ? quests.Count : 0;
            _quests = new QuestDef[n];
            _done = new bool[n][];
            for (int i = 0; i < n; i++)
            {
                _quests[i] = quests[i];
                int steps = quests[i]?.Steps != null ? quests[i].Steps.Count : 0;
                _done[i] = new bool[steps];
            }
        }

        /// <summary>Counts real time and looks every <see cref="CheckSeconds"/>. Returns how many steps were
        /// reported.</summary>
        public int Tick(float deltaSeconds, IFlagStore flags, object saveIdentity)
        {
            _sinceCheck += deltaSeconds > 0f ? deltaSeconds : 0f;
            if (_sinceCheck < CheckSeconds) return 0;
            _sinceCheck = 0f;
            return Observe(flags, saveIdentity);
        }

        /// <summary>
        /// Reads every step now and publishes <see cref="QuestStepCompleted"/> for each one done since the last
        /// look of the same save. With no save (<paramref name="saveIdentity"/> null) nothing is read and the
        /// next save seen is a first look. Returns how many steps were reported.
        /// </summary>
        public int Observe(IFlagStore flags, object saveIdentity)
        {
            if (saveIdentity == null || flags == null)
            {
                _lookedAt = null;
                return 0;
            }

            bool firstLook = !ReferenceEquals(saveIdentity, _lookedAt);
            _lookedAt = saveIdentity;
            int reported = 0;

            for (int q = 0; q < _quests.Length; q++)
            {
                QuestDef def = _quests[q];
                bool[] done = _done[q];
                if (def == null || def.Steps == null) continue;

                bool open = !firstLook && QuestBoard.IsOpen(def, flags);
                int count = done.Length < def.Steps.Count ? done.Length : def.Steps.Count;
                for (int s = 0; s < count; s++)
                {
                    bool now = QuestBoard.IsDone(def.Steps[s], flags);
                    bool newlyDone = now && !done[s];
                    done[s] = now;
                    if (!newlyDone || !open) continue;

                    bool finished = QuestBoard.IsArchived(def, flags);
                    EventBus.Publish(new QuestStepCompleted(def.Id, s, finished));
                    reported++;
                }
            }
            return reported;
        }
    }
}
