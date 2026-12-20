using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Art.Editor;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// <b>The St Peters tavern's shell, on its own.</b> Like Ginny's cottage it stands outside the village kit
    /// (so the kit's contract, which claims every sheet under the village folder, never moves). Unlike hers it
    /// is not baked here: the sheets are the tavern art drop's (<c>docs/art/st-peters-tavern/out</c>), baked
    /// from the house rig with <see cref="Dialled"/> and checked in beside their sidecar,
    /// <c>Buildings/Tavern/Village_stPetersTavern.json</c>. This class says what house that is (so the room
    /// kit can register the barroom against it) and slices the four sheets with the village kit's own slicer
    /// and import lock, against an entry read from that sidecar.
    /// </summary>
    public static class StPetersTavernShell
    {
        /// <summary>The build key, which is also the barroom's room key and the sheet stem root.</summary>
        public const string Key = "stPetersTavern";

        /// <summary>The keeper's flat over the barroom: the room kit's upper-storey room inside the same shell.</summary>
        public const string UpperKey = "stPetersTavernUpper";

        /// <summary>Where the sheets live: outside the village kit's folder on purpose.</summary>
        public const string Folder = "Assets/_Project/Art/Sprites/Buildings/Tavern";

        /// <summary>The sidecar the art drop wrote beside the sheets.</summary>
        public static string SidecarPath => $"{Folder}/{VillageBuildingKit.StemFor(Key)}.json";

        /// <summary>The house rig's dials the art drop baked (its sidecar's <c>optionsJs</c>, key for key).</summary>
        public static readonly IReadOnlyDictionary<string, object> Dialled = new Dictionary<string, object>
        {
            ["era"] = "plain",
            ["shape"] = "gable",
            ["siding"] = "shingle",
            ["body"] = "greyShingle",
            ["roof"] = "asphaltBrown",
            ["size"] = 1.2,
            ["windows"] = "twoOverTwo",
            ["winDensity"] = 0.75,
            ["attic"] = "gable",
            ["porch"] = "none",
            ["upperWindows"] = true,
            ["dormers"] = 0,
            ["chimneys"] = 1,
            ["shutters"] = "none",
            ["doorPaint"] = "red",
            ["stovepipe"] = true,
            ["roofPatches"] = 3,
            ["weather"] = 0.6,
            // The doorstep in boards: seams, joints, a pale nosing, darker risers and the middle worn bare (12-19).
            ["entrySteps"] = "planked",
        };

        /// <summary>The shell as a village-kit build (never added to the kit's tables).</summary>
        public static VillageBuildingKit.Build Build()
        {
            var dialled = new Dictionary<string, object>();
            foreach (var kv in Dialled) dialled[kv.Key] = kv.Value;
            return VillageBuildingKit.Build.FromDialled(Key, "St Peters tavern", VillageBuildingKit.LightChannelRig,
                dialled, "the tavern on the village road, open noon to midnight: grey shingle, brown roof, red door");
        }

        /// <summary>The slicing entry, read from the sidecar: the grid, the cell and the ground-centre pivot.</summary>
        public static VillageBuildingKit.Entry Entry()
        {
            string abs = Path.Combine(Directory.GetCurrentDirectory(), SidecarPath);
            if (!File.Exists(abs)) throw new InvalidOperationException($"no tavern sidecar at {SidecarPath}.");
            var e = JsonUtility.FromJson<VillageBuildingKit.Entry>(File.ReadAllText(abs));
            e.key = Key;
            e.label = "St Peters tavern";
            e.sheetW = e.cols * e.cellW;
            e.sheetH = e.rows * e.cellH;
            if (!string.Equals(e.rig, VillageBuildingKit.LightChannelRig, StringComparison.Ordinal) || e.facings != 8)
                throw new InvalidOperationException($"{SidecarPath} is not an eight-facing house-rig sheet.");
            return e;
        }

        /// <summary>Slice the albedo and its three light channels. Returns how many sheets were sliced.</summary>
        public static int Slice()
        {
            VillageBuildingKit.Entry entry = Entry();
            var stems = new List<string> { VillageBuildingKit.StemFor(Key) };
            foreach (VillageBuildingKit.Channel c in VillageBuildingKit.LightChannels)
                stems.Add(VillageBuildingKit.StemFor(Key, c));
            foreach (string s in stems)
            {
                string path = $"{Folder}/{s}.png";
                if (!VillageBuildingSheetSlicer.SliceOne(path, s, entry))
                    throw new InvalidOperationException($"slicing '{path}' failed; see the errors above.");
            }
            return stems.Count;
        }
    }
}
