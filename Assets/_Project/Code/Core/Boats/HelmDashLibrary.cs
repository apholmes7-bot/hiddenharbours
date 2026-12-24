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

        /// <summary>
        /// Free a dash <see cref="Load"/> returned, and the pictures only a dash uses: her stern, her
        /// panel and her tiller. The pieces she shares with the strips (the gear lamps, the gauges) stay.
        /// Reads nothing after: the next <see cref="Load"/> comes fresh from disk.
        /// </summary>
        public static void Unload(HelmDashDef dash)
        {
            if (dash == null || (s_lent != null && s_lent.ContainsValue(dash))) return;
            Free(dash.Stern.Sheet);
            Free(dash.Tile.Sheet);
            Free(dash.Caps.Sheet);
            Free(dash.PlateSheet);
            for (int i = 0; dash.Strips != null && i < dash.Strips.Length; i++)
            {
                Free(dash.Strips[i].Panel.Sheet);
                Free(dash.Strips[i].Sill.Sheet);
                Free(dash.Strips[i].Trim.Sheet);
            }
            FreePiece(dash.Tiller);
            FreePiece(dash.FuelTank);
            Free(dash);
        }

        private static void FreePiece(HelmPieceDef piece)
        {
            if (piece == null) return;
            Free(piece.Body);
            Free(piece.Overlay);
            for (int i = 0; piece.Parts != null && i < piece.Parts.Length; i++) Free(piece.Parts[i].Sheet);
            Free(piece);
        }

        private static void Free(UnityEngine.Object asset)
        {
            if (asset != null) Resources.UnloadAsset(asset);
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