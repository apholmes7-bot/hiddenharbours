namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>A task in the notebook has just been done</b>: one step of a quest the book shows went from
    /// not done to done. Published by the World module (the quest book's owner) on that transition only,
    /// never for a step that was already done when a game was loaded or begun, and never for a step of a
    /// quest that is not yet in the book.
    ///
    /// <para><b>Nothing new is saved.</b> A quest is a reading of the flags the world already keeps
    /// (<c>QuestDef</c>); this is the edge of that reading, observed, not a record. Its first listener is
    /// the score's "done" stinger; it is a picture of a change, and nothing may decide game state off it.</para>
    /// </summary>
    public readonly struct QuestStepCompleted
    {
        /// <summary>The quest's stable id (<c>quest.snake_case</c>).</summary>
        public readonly string QuestId;

        /// <summary>The step's index in the quest's authored order.</summary>
        public readonly int StepIndex;

        /// <summary>True when, with this step done, every step of the quest is done: the quest is finished.</summary>
        public readonly bool QuestFinished;

        public QuestStepCompleted(string questId, int stepIndex, bool questFinished)
        {
            QuestId = questId;
            StepIndex = stepIndex;
            QuestFinished = questFinished;
        }
    }
}
