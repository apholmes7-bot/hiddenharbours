namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>The sound IS the bubble populating</b> — one of these per audible character as the speech
    /// bubble fills (`design/dialogue-and-knowledge.md` §2, the owner's 2026-07-30 direction: "the sounds
    /// can be the speak bubble itself populating"). No voice, no animalese synth: the fill event is the
    /// audio event.
    ///
    /// <para><b>Why the presenter publishes rather than plays.</b> The World module may not reach into
    /// Audio and Audio may not reach into World (CLAUDE.md rule 4), so the tick crosses through Core the
    /// same way <see cref="InteractPerformed"/> does. The presenter owns WHEN a character lands; the audio
    /// lane owns what that sounds like (<c>Audio.TalkTickPlayer</c>, through the director).</para>
    ///
    /// <para><b>Not every character ticks.</b> The presenter emits on the voice's stride and skips
    /// whitespace (a space is not a syllable), so this is a handful of events per second and not one per
    /// revealed glyph — see <c>DialogueTypewriter.IsAudible</c>, which is where that rule lives and is
    /// tested.</para>
    /// </summary>
    public readonly struct DialogueTypewriterTick
    {
        /// <summary>Whose cadence is filling — the speaker's <c>NpcDef.Id</c>, or null on the legacy
        /// string-driven path. What an audio lane keys a per-character timbre off.</summary>
        public readonly string SpeakerId;

        /// <summary>The voice asset's id (<c>voice.snake_case</c>), or null when the speaker has no
        /// authored voice and is filling at the default cadence.</summary>
        public readonly string VoiceId;

        /// <summary>Index of the character just revealed, within the line being filled.</summary>
        public readonly int CharIndex;

        /// <summary>The character just revealed. Punctuation reads differently from a letter, and the
        /// audio lane may want to know that without re-deriving it.</summary>
        public readonly char Character;

        /// <summary>Which bubble is filling: the conversation the player is in, a line overheard, or the
        /// player's own thought. The audio lane plays an overheard line quieter than the conversation and
        /// the thought quieter still, and it cannot tell them apart from the speaker id alone (a thought
        /// has none, and an overheard villager has the same id as when you talk to him).</summary>
        public readonly DialogueTickSource Source;
        public readonly UnityEngine.Vector2? WorldPosition;

        public DialogueTypewriterTick(string speakerId, string voiceId, int charIndex, char character)
            : this(speakerId, voiceId, charIndex, character, DialogueTickSource.Conversation)
        {
        }

        public DialogueTypewriterTick(string speakerId, string voiceId, int charIndex, char character,
                                      DialogueTickSource source, UnityEngine.Vector2? worldPosition = null)
        {
            SpeakerId = speakerId;
            VoiceId = voiceId;
            CharIndex = charIndex;
            Character = character;
            Source = source;
            WorldPosition = worldPosition;
        }
    }

    /// <summary>Which bubble a <see cref="DialogueTypewriterTick"/> came from. Zero is the conversation, so
    /// a tick built without a source reads as the one the player is in.</summary>
    public enum DialogueTickSource
    {
        /// <summary>The conversation the player opened (the modal bubble).</summary>
        Conversation = 0,

        /// <summary>A villager talking where the player can see it, not to the player.</summary>
        Overheard = 1,

        /// <summary>The player's own thought.</summary>
        InnerVoice = 2,
    }

    /// <summary>
    /// <b>The player chose something in a conversation.</b> Published AFTER the option bubble has closed on
    /// that row, so a listener sees the choice as made rather than as pending.
    ///
    /// <para>This is the seam that lets world-content author a choice that DOES something —
    /// "can you front me the fee?" — without any module referencing any other (rule 4): the option is a
    /// row of data on a <c>DialogueDef</c>, the pick is this signal, and whichever system cares
    /// (economy, quests) subscribes and matches on <see cref="OptionId"/>. Nothing in the World module
    /// branches on an option id.</para>
    ///
    /// <para>The always-last close row ("See you later.") publishes too, under the reserved id
    /// <c>DialogueOption.CloseId</c> — uniform is easier to reason about than special, and content
    /// validation keeps authored ids off that one.</para>
    /// </summary>
    public readonly struct DialogueOptionPicked
    {
        /// <summary>The <c>DialogueDef.Id</c> the option was authored on.</summary>
        public readonly string DialogueId;

        /// <summary>The chosen option's stable id (<c>option.snake_case</c>).</summary>
        public readonly string OptionId;

        /// <summary>The speaker's <c>NpcDef.Id</c>, so one shared option id can mean "ask THIS person".</summary>
        public readonly string SpeakerId;

        public DialogueOptionPicked(string dialogueId, string optionId, string speakerId)
        {
            DialogueId = dialogueId;
            OptionId = optionId;
            SpeakerId = speakerId;
        }
    }

    /// <summary>
    /// <b>A conversation has come up on screen</b> — the modal bubble the player reads and answers.
    /// Published by the dialogue presenter on the transition from no conversation to one, never on a
    /// re-assert (a second conversation chained onto the first, or a re-show while one is up, says
    /// nothing). Always followed by exactly one <see cref="DialogueClosed"/> from the same presenter.
    ///
    /// <para><b>Why it exists.</b> The score quietens a place's tune while somebody is talking to the
    /// player (the general store's quiet mix). Audio may not reach into World (rule 4), so the open and
    /// close cross through Core, the same way <see cref="DialogueTypewriterTick"/> does. It is a picture
    /// of the bubble, not a gameplay fact: nothing may decide game state off it.</para>
    /// </summary>
    public readonly struct DialogueOpened
    {
        /// <summary>Who is talking: the speaker's <c>NpcDef.Id</c>, or null (a sign, a device, the legacy
        /// string-driven path).</summary>
        public readonly string SpeakerId;

        /// <summary>Initiating actor, or null for a scripted or legacy bubble.</summary>
        public readonly string PlayerKey;

        public DialogueOpened(string speakerId, string playerKey = null)
        { SpeakerId = speakerId; PlayerKey = playerKey; }
    }

    /// <summary>
    /// <b>The conversation is gone from the screen</b>: heard to its end, walked away from, or its
    /// presenter disabled. The bookend to <see cref="DialogueOpened"/>, published once per opening.
    /// </summary>
    public readonly struct DialogueClosed
    {
        /// <summary>Who was talking (as on <see cref="DialogueOpened"/>).</summary>
        public readonly string SpeakerId;

        /// <summary>The actor announced at open, even if control has since changed.</summary>
        public readonly string PlayerKey;

        public DialogueClosed(string speakerId, string playerKey = null)
        { SpeakerId = speakerId; PlayerKey = playerKey; }
    }
}
