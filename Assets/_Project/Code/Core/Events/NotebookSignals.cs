namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>The notebook was opened or put away</b>, on the frame it happens. Published by the book's presenter
    /// (World) so the Audio module can hear the cover without referencing it. Presentation only.
    /// </summary>
    public readonly struct NotebookShown
    {
        /// <summary>True when it opened, false when it was put away.</summary>
        public readonly bool Open;

        public NotebookShown(bool open) { Open = open; }
    }

    /// <summary>
    /// <b>A page of the open notebook was turned</b>: to the next or previous spread, or to another tab's first.
    /// Published by the book's presenter once per turn the reader sees. Presentation only.
    /// </summary>
    public readonly struct NotebookPageTurned
    {
        /// <summary>True when the turn went to another tab, false for a spread within the same tab.</summary>
        public readonly bool ToTab;

        public NotebookPageTurned(bool toTab) { ToTab = toTab; }
    }
}
