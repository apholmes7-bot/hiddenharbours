using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using HiddenHarbours.Art;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>THE SEA'S AND THE SPLAT'S COPY OF ST PETERS' HEIGHT RANGE</b> (named step <c>stp_seabed_range</c>). The water and
    /// the ground splat each carry the painted height map's range (<c>_heightMin</c>/<c>_heightMax</c>) beside the texture,
    /// and must read it as the map does (the terrain plan's <c>SeaRangeIsTheMapRange</c> guard). The map writer sets the
    /// seabed asset's range; the scene cannot be rebuilt, so this step carries that range into its two components as a text
    /// edit of the committed Force Text: only those two fields, only on the WaterSurface and the TerrainSplatSurface that bind
    /// St Peters' height texture. Idempotent: a second run changes nothing. <see cref="DryRunBatch"/> lists what a run would
    /// change and writes nothing.
    /// </summary>
    public static class StPetersSeabedRangePatch
    {
        public const string StepName = "stp_seabed_range";
        const string Tag = "[" + StepName + "] ";

        /// <summary>One field the step changes: the component's file id and type, the field, and its value before and after.</summary>
        public readonly struct Change
        {
            public readonly long FileId;
            public readonly string Component, Field, From, To;
            public Change(long fileId, string component, string field, string from, string to)
            {
                FileId = fileId; Component = component; Field = field; From = from; To = to;
            }
            public override string ToString() => Component + " &" + FileId + " " + Field + ": " + From + " -> " + To;
        }

        /// <summary>
        /// The scene text with the range set on every component whose script is one of <paramref name="scriptGuids"/> (name by
        /// guid) and which binds the texture <paramref name="heightTextureGuid"/>; the changes made go to <paramref name="changes"/>.
        /// Pure: no engine call. A component that already holds the range is left byte for byte.
        /// </summary>
        public static string Apply(string sceneText, IReadOnlyDictionary<string, string> scriptGuids, string heightTextureGuid,
                                   float min, float max, List<Change> changes)
        {
            if (sceneText == null) throw new ArgumentNullException(nameof(sceneText));
            string minText = Format(min), maxText = Format(max);
            var docs = Regex.Split(sceneText, @"(?=^--- !u!)", RegexOptions.Multiline);
            var o = new StringBuilder(sceneText.Length + 64);
            foreach (string doc in docs)
            {
                string type = TypeOf(doc, scriptGuids);
                if (type == null || doc.IndexOf("guid: " + heightTextureGuid, StringComparison.Ordinal) < 0) { o.Append(doc); continue; }
                long id = long.Parse(Regex.Match(doc, @"^--- !u!\d+ &(-?\d+)").Groups[1].Value, CultureInfo.InvariantCulture);
                string d = SetField(doc, "_heightMin", minText, id, type, changes);
                d = SetField(d, "_heightMax", maxText, id, type, changes);
                o.Append(d);
            }
            return o.ToString();
        }

        static string TypeOf(string doc, IReadOnlyDictionary<string, string> scriptGuids)
        {
            var m = Regex.Match(doc, @"^  m_Script: \{fileID: 11500000, guid: ([0-9a-f]{32}), type: 3\}", RegexOptions.Multiline);
            return m.Success && scriptGuids.TryGetValue(m.Groups[1].Value, out string name) ? name : null;
        }

        static string SetField(string doc, string field, string value, long id, string type, List<Change> changes)
        {
            var re = new Regex(@"^(  " + field + @": )([^\r\n]*)", RegexOptions.Multiline);
            var m = re.Match(doc);
            if (!m.Success) throw new InvalidDataException(Tag + type + " &" + id + " has no " + field + " field.");
            if (re.Matches(doc).Count != 1) throw new InvalidDataException(Tag + type + " &" + id + " holds " + field + " more than once.");
            string was = m.Groups[2].Value;
            if (was == value) return doc;
            changes?.Add(new Change(id, type, field, was, value));
            return doc.Substring(0, m.Groups[2].Index) + value + doc.Substring(m.Groups[2].Index + m.Groups[2].Length);
        }

        /// <summary>A float as Unity's Force Text writes it: the shortest round-trip form, invariant.</summary>
        public static string Format(float v) => v.ToString("R", CultureInfo.InvariantCulture);

        // ---- in the editor ---------------------------------------------------------------------------------------------------

        /// <summary>The step against the committed scene and the seabed asset's range; writes only when <paramref name="write"/>.</summary>
        public static List<Change> Run(bool write)
        {
            var map = StPetersTerrainPlan.LoadSeabed();
            string texGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(map.HeightTexture));
            var guids = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [StPetersTerrainPlan.ScriptGuid(typeof(WaterSurface))] = nameof(WaterSurface),
                [StPetersTerrainPlan.ScriptGuid(typeof(TerrainSplatSurface))] = nameof(TerrainSplatSurface),
            };
            string path = StPetersTerrainPlan.ScenePath;
            string text = File.ReadAllText(path);
            var changes = new List<Change>();
            string patched = Apply(text, guids, texGuid, map.MinElevation, map.MaxElevation, changes);
            foreach (var c in changes) Debug.Log(Tag + (write ? "" : "dry run: ") + c);
            Debug.Log(Tag + changes.Count + " field(s) " + (write ? "changed" : "would change") + " in " + path +
                      " (range " + Format(map.MinElevation) + " to " + Format(map.MaxElevation) + ")");
            if (write && changes.Count > 0)
            {
                File.WriteAllText(path, patched, new UTF8Encoding(false));
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            return changes;
        }

        [MenuItem("Hidden Harbours/World/St Peters/Seabed range into the scene (dry run)")]
        public static void DryRunMenu() => Run(false);

        [MenuItem("Hidden Harbours/World/St Peters/Seabed range into the scene")]
        public static void ApplyMenu() => Run(true);

        /// <summary>-executeMethod HiddenHarbours.App.Editor.StPetersSeabedRangePatch.DryRunBatch</summary>
        public static void DryRunBatch() => Batch(false);

        /// <summary>-executeMethod HiddenHarbours.App.Editor.StPetersSeabedRangePatch.ApplyBatch</summary>
        public static void ApplyBatch() => Batch(true);

        static void Batch(bool write)
        {
            bool ok;
            try { Run(write); ok = true; }
            catch (Exception e) { Debug.LogError(Tag + "FAILED: " + e); ok = false; }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
