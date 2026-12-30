using System;
using System.Collections.Generic;
using HiddenHarbours.Core;

namespace HiddenHarbours.World
{
    /// <summary>One chip on the fore-edge: a page of the open group, or a closed group that opens on a press.
    /// Places are kit pixels from the cover's top left corner.</summary>
    public readonly struct NotebookChip
    {
        public readonly string Label;
        public readonly string Group;

        /// <summary>The page it opens, or -1 for a closed group.</summary>
        public readonly int Tab;
        public readonly int Y, Height, Pitch;

        public NotebookChip(string label, string group, int tab, int y, int height, int pitch)
        {
            Label = label;
            Group = group;
            Tab = tab;
            Y = y;
            Height = height;
            Pitch = pitch;
        }

        public bool IsClosedGroup => Tab < 0;
    }

    /// <summary>
    /// <b>The pages in four groups</b>: TO DO, WATER, FOUND and MINE. The open group shows its own pages; each
    /// of the others is folded into one chip. A page this does not know (one added later) stands in MINE, so no
    /// page can ever be left without a door.
    /// </summary>
    public static class NotebookTabGroups
    {
        public const string ToDo = "group.to_do";
        public const string Water = "group.water";
        public const string Found = "group.found";
        public const string Mine = "group.mine";

        private static readonly string[] Order = { ToDo, Water, Found, Mine };

        public const int PitchPx = NotebookKit.TabHeight + NotebookKit.TabGap;

        /// <summary>A finger's pitch: 22 kit pixels are 44 on the glass at the phone's scale of two.</summary>
        public const int TouchPitchPx = 22;

        public static string GroupOf(NotebookTab tab)
        {
            switch (tab.Kind)
            {
                case NotebookPageKind.Quests:
                case NotebookPageKind.Done:
                case NotebookPageKind.Map: return ToDo;
                case NotebookPageKind.Tide: return Water;
                case NotebookPageKind.Caught:
                case NotebookPageKind.Seen:
                case NotebookPageKind.Photos: return Found;
                default: return tab.Key == NotebookContent.TabTide ? Water : Mine;
            }
        }

        public static string LabelOf(string group)
        {
            switch (group)
            {
                case ToDo: return NotebookPageStrings.GroupToDo;
                case Water: return NotebookPageStrings.GroupWater;
                case Found: return NotebookPageStrings.GroupFound;
                default: return NotebookPageStrings.GroupMine;
            }
        }

        /// <summary>The same tabs, group by group, each group's in the order they came.</summary>
        public static List<NotebookTab> Arrange(IReadOnlyList<NotebookTab> tabs)
        {
            var arranged = new List<NotebookTab>(tabs.Count);
            foreach (string group in Order)
                for (int i = 0; i < tabs.Count; i++)
                    if (GroupOf(tabs[i]) == group) arranged.Add(tabs[i]);
            return arranged;
        }

        /// <summary>The chips down the fore-edge with the tab <paramref name="open"/> showing.</summary>
        public static List<NotebookChip> Chips(IReadOnlyList<NotebookTab> tabs, int open, int lines, bool touch)
        {
            var named = new List<(string Label, string Group, int Tab)>();
            string openGroup = open >= 0 && open < tabs.Count ? GroupOf(tabs[open]) : "";
            foreach (string group in Order)
            {
                bool any = false;
                for (int i = 0; i < tabs.Count; i++)
                {
                    if (GroupOf(tabs[i]) != group) continue;
                    any = true;
                    if (group == openGroup) named.Add((tabs[i].Label, group, i));
                }
                if (any && group != openGroup) named.Add((LabelOf(group), group, -1));
            }

            var chips = new List<NotebookChip>(named.Count);
            int top = touch ? 1 : NotebookKit.TabTop;
            int pitch = Math.Min(touch ? TouchPitchPx : PitchPx,
                                 (NotebookKit.SpreadHeightFor(lines) - top) / Math.Max(1, named.Count));
            int height = touch ? pitch - 2 : Math.Min(NotebookKit.TabHeight, pitch);
            for (int i = 0; i < named.Count; i++)
                chips.Add(new NotebookChip(named[i].Label, named[i].Group, named[i].Tab, top + i * pitch, height, pitch));
            return chips;
        }
    }
}
