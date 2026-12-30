using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// Finds a hull's <see cref="HelmDashDef"/> by hull id and loads that one alone. The index is a small
    /// text file beside the dashes, one line per hull (<c>hull.id AssetName</c>), so finding a dash never
    /// loads the others' pictures.
    ///
    /// <para>The caller owns the dash it was handed and gives it back with <see cref="Unload"/> when the
    /// boat is left. A hull that is not in the index, a line whose asset is not in the build, and an asset
    /// that does not name the hull all read as "no dash of her own" (null).</para>
    /// </summary>
    public static class HelmDashLibrary
    {
        /// <summary>The Resources folder of the dashes. Not the shared strips' folder, which is loaded whole.</summary>
        public const string ResourcesFolder = "Boats/HelmDashes";

        /// <summary>The index's Resources path (a .txt file).</summary>
        public const string IndexPath = ResourcesFolder + "/index";

        private static Dictionary<string, string> s_index;

        // Dashes lent by a test: found before the index, and never unloaded.
        private static Dictionary<string, HelmDashDef> s_lent;

        /// <summary>Test seam: hand <paramref name="hullId"/> a dash made in code (<see cref="ResetIndex"/>
        /// takes every one back). It is the lender's to destroy.</summary>
        public static void Lend(string hullId, HelmDashDef dash)
        {
            if (s_lent == null) s_lent = new Dictionary<string, HelmDashDef>(StringComparer.Ordinal);
            s_lent[hullId] = dash;
        }

        /// <summary>The asset name the index gives <paramref name="hullId"/>, or null.</summary>
        public static string NameFor(string hullId)
        {
            if (string.IsNullOrEmpty(hullId)) return null;
            if (s_index == null)
            {
                var file = Resources.Load<TextAsset>(IndexPath);
                s_index = Parse(file != null ? file.text : null);
            }
            return s_index.TryGetValue(hullId, out string name) ? name : null;
        }

        /// <summary>Load <paramref name="hullId"/>'s own dash, or null when she has none.</summary>
        public static HelmDashDef Load(string hullId)
        {
            if (s_lent != null && hullId != null && s_lent.TryGetValue(hullId, out HelmDashDef lent)) return lent;
            string name = NameFor(hullId);
            if (name == null) return null;
            var dash = Resources.Load<HelmDashDef>(ResourcesFolder + "/" + name);
            return dash != null && dash.Serves(hullId) ? dash : null;
        }

        /// <summary>Begin to load <paramref name="hullId"/>'s own dash without waiting for it, or null when there
        /// is nothing to load. Its asset is the caller's, as <see cref="Load"/>'s is.</summary>
        public static ResourceRequest LoadAhead(string hullId)
        {
            if (s_lent != null && hullId != null && s_lent.ContainsKey(hullId)) return null;
            string name = NameFor(hullId);
            return name != null ? Resources.LoadAsync<HelmDashDef>(ResourcesFolder + "/" + name) : null;
        }

        /// <summary>
        /// Free a dash <see cref="Load"/> returned, and everything only she draws from
        /// (<see cref="OwnArt"/>). Reads nothing after: the next <see cref="Load"/> comes fresh from disk.
        /// </summary>
        /// <param name="keep">A dash still in use: what it draws from stays.</param>
        public static void Unload(HelmDashDef dash, HelmDashDef keep = null)
        {
            if (dash == null || (s_lent != null && s_lent.ContainsValue(dash))) return;
            var own = new HashSet<UnityEngine.Object>();
            OwnArt(dash, own);
            if (keep != null)
            {
                var hers = new HashSet<UnityEngine.Object>();
                OwnArt(keep, hers);
                own.ExceptWith(hers);
            }
            foreach (UnityEngine.Object art in own) Resources.UnloadAsset(art);
            Resources.UnloadAsset(dash);
        }

        /// <summary>
        /// Every piece and every sheet <paramref name="dash"/> draws from, less what a loaded shared strip
        /// holds too (the wheel, the gear lamps, the gauges, a sheet a piece of hers borrows from one).
        /// </summary>
        public static void OwnArt(HelmDashDef dash, HashSet<UnityEngine.Object> into)
        {
            if (dash == null) return;
            Add(into, dash.Stern.Sheet);
            Add(into, dash.SternTrim.Sheet);
            Add(into, dash.Tile.Sheet);
            Add(into, dash.Caps.Sheet);
            Add(into, dash.PlateSheet);
            AddPiece(into, dash.Tiller);
            AddPiece(into, dash.Gear);
            AddPiece(into, dash.FuelTank);
            AddPiece(into, dash.Wheel);
            for (int i = 0; dash.Strips != null && i < dash.Strips.Length; i++)
            {
                HelmDashStrip strip = dash.Strips[i];
                if (strip == null) continue;
                Add(into, strip.Panel.Sheet);
                Add(into, strip.Sill.Sheet);
                Add(into, strip.Trim.Sheet);
                Add(into, strip.HullLine.Sheet);
                for (int j = 0; strip.Ledges != null && j < strip.Ledges.Length; j++) Add(into, strip.Ledges[j].Things.Sheet);
                AddSlots(into, strip.LeftOfWheel);
                AddSlots(into, strip.RightOfWheel);
            }

            var shared = new HashSet<UnityEngine.Object>();
            foreach (HelmBandLayoutDef layout in HelmBandLayoutDef.Loaded)
            {
                if (layout == null || layout.ClearEmptyMounts) continue;       // made in memory from a dash
                AddPiece(shared, layout.WheelArt);
                AddSlots(shared, layout.LeftOfWheel);
                AddSlots(shared, layout.RightOfWheel);
            }
            into.ExceptWith(shared);
        }

        private static void AddSlots(HashSet<UnityEngine.Object> into, HelmDashSlot[] slots)
        {
            for (int i = 0; slots != null && i < slots.Length; i++)
            {
                AddPiece(into, slots[i].Piece);
                AddPiece(into, slots[i].Gear);
            }
        }

        private static void AddSlots(HashSet<UnityEngine.Object> into, HelmBandSlot[] slots)
        {
            for (int i = 0; slots != null && i < slots.Length; i++) AddPiece(into, slots[i].Art);
        }

        private static void AddPiece(HashSet<UnityEngine.Object> into, HelmPieceDef piece)
        {
            if (piece == null) return;
            Add(into, piece);
            Add(into, piece.Body);
            Add(into, piece.Overlay);
            for (int i = 0; piece.Parts != null && i < piece.Parts.Length; i++) Add(into, piece.Parts[i].Sheet);
        }

        private static void Add(HashSet<UnityEngine.Object> into, UnityEngine.Object art)
        {
            if (art != null) into.Add(art);
        }

        /// <summary>Read an index: one <c>hull.id AssetName</c> per line, blank lines and # notes skipped.
        /// A hull named twice throws, because one hull has one dash.</summary>
        public static Dictionary<string, string> Parse(string text)
        {
            var index = new Dictionary<string, string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(text)) return index;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                int gap = line.IndexOf(' ');
                if (gap < 1) throw new FormatException("helm dash index: no asset name on the line '" + line + "'");
                index.Add(line.Substring(0, gap), line.Substring(gap + 1).Trim());
            }
            return index;
        }

        /// <summary>Forget the index (domain reload off, or a test).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetIndex()
        {
            s_index = null;
            s_lent = null;
        }
    }
}