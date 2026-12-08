#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Art.Editor
{
    /// <summary>
    /// <b>Interior sheets drawn by a script of their own</b> (the light station's rooms and furniture,
    /// <c>tools/light-station-rooms/build.mjs</c>), brought into the interior kit's one contract.
    ///
    /// <para>The kit's bake renders its rooms from <c>interiorIsoRig.js</c> and writes
    /// <see cref="InteriorKit.ContractPath"/> whole, so a hand edit of that file is undone by the next
    /// bake. These sheets are not drawn by that rig: their numbers live in the script's own
    /// <see cref="ManifestPath"/>, and this class is the one reader of it. The bake asks
    /// <see cref="CarryInto"/> for these rows every time it writes the contract, so a re-bake keeps them,
    /// and <see cref="ImportAll"/> copies the sheets in, merges the rows and slices the sheets with the
    /// kit's own <see cref="InteriorSheetSlicer.SliceOne"/> (Multiple, 32 px a metre, point filter, no
    /// compression, no mips). Nothing here measures or guesses: every number is the manifest's.</para>
    ///
    /// <para>These rows take no part in the kit's facing-offset measurement: they are carried after it.</para>
    /// </summary>
    public static class SourcedInteriorRooms
    {
        /// <summary>The script's generated manifest (do not hand-edit it: re-run the script).</summary>
        public const string ManifestPath = "docs/art/light-station-interiors/rooms.json";

        /// <summary>Where the script writes its sheets.</summary>
        public const string SourceRoot = "docs/art/light-station-interiors/";

        /// <summary>The <c>rig</c> every row from here carries, so a reader can tell them from the bake's.</summary>
        public const string RigName = "lightStationRooms";
        public const string RigScript = "tools/light-station-rooms/build.mjs";

        const string LogPrefix = "[SourcedInteriorRooms]";

        [Serializable] class Anchor { public float[] x; public float[] y; }
        [Serializable] class Anchors { public Anchor floor; public Anchor door; public Anchor hearth; }

        [Serializable]
        class Sheet
        {
            public string key, label, sheet;
            public int facings, cols, rows, cellW, cellH, nativeCellW, nativeCellH, cropX, cropY, sheetW, sheetH;
            public float pivotX, pivotY, footprintWidthMetres, footprintLengthMetres, storeyHeightMetres;
            public float propFootprintWidth, propFootprintDepth;
            public Anchors anchors;
        }

        [Serializable] class Manifest { public string schema; public int ppu; public int facings; public Sheet[] rooms; public Sheet[] props; }

        static Manifest Read()
        {
            if (!File.Exists(ManifestPath)) return null;
            return JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
        }

        /// <summary>The manifest's pixels per metre (0 when there is no manifest).</summary>
        public static int ManifestPixelsPerMetre => Read()?.ppu ?? 0;

        /// <summary>The rooms the manifest names, as contract rows (empty when there is no manifest).</summary>
        public static List<InteriorKit.Entry> Rooms() => Rows(Read()?.rooms, isProp: false);

        /// <summary>The furniture the manifest names, as contract rows.</summary>
        public static List<InteriorKit.Entry> Props() => Rows(Read()?.props, isProp: true);

        static List<InteriorKit.Entry> Rows(Sheet[] sheets, bool isProp)
        {
            var list = new List<InteriorKit.Entry>();
            if (sheets == null) return list;
            foreach (Sheet s in sheets)
            {
                if (s == null || string.IsNullOrEmpty(s.key)) continue;
                string target = (isProp ? InteriorKit.PropsRoot : InteriorKit.RoomsRoot) + s.sheet;
                var e = new InteriorKit.Entry
                {
                    key = s.key,
                    label = s.label,
                    rig = RigName,
                    rigScript = RigScript,
                    rigGlobal = "",
                    propName = isProp ? s.key : "",
                    sheet = s.sheet,
                    optionsJs = "",
                    facings = s.facings,
                    cols = s.cols,
                    rows = s.rows,
                    cellW = s.cellW,
                    cellH = s.cellH,
                    nativeCellW = s.nativeCellW,
                    nativeCellH = s.nativeCellH,
                    cropX = s.cropX,
                    cropY = s.cropY,
                    pivotX = s.pivotX,
                    pivotY = s.pivotY,
                    sheetW = s.sheetW,
                    sheetH = s.sheetH,
                    footprintWidthMetres = isProp ? 0f : s.footprintWidthMetres,
                    footprintLengthMetres = isProp ? 0f : s.footprintLengthMetres,
                    storeyHeightMetres = isProp ? 0f : s.storeyHeightMetres,
                    propFootprintWidth = isProp ? s.propFootprintWidth : 0f,
                    propFootprintDepth = isProp ? s.propFootprintDepth : 0f,
                    convention = "CounterClockwise",
                    doorX = s.anchors?.door?.x ?? Array.Empty<float>(),
                    doorY = s.anchors?.door?.y ?? Array.Empty<float>(),
                    floorX = s.anchors?.floor?.x ?? Array.Empty<float>(),
                    floorY = s.anchors?.floor?.y ?? Array.Empty<float>(),
                    hearthX = s.anchors?.hearth?.x ?? Array.Empty<float>(),
                    hearthY = s.anchors?.hearth?.y ?? Array.Empty<float>(),
                    pngBytes = File.Exists(target) ? new FileInfo(target).Length : 0,
                    runtimeBytesRgba32 = (long)s.sheetW * s.sheetH * 4,
                    cropSaving = 0f,
                };
                Vector2 pivot = InteriorKit.NormalizedPivot(e);
                e.unityPivotX = pivot.x;
                e.unityPivotY = pivot.y;
                list.Add(e);
            }
            return list;
        }

        /// <summary>
        /// The bake's rows with this manifest's appended, every earlier copy of them dropped. A key the bake
        /// already owns is refused: two rows under one key would leave the room to whichever sorts first.
        /// </summary>
        public static List<InteriorKit.Entry> CarryInto(IEnumerable<InteriorKit.Entry> baked, bool isProp)
        {
            var result = new List<InteriorKit.Entry>();
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var e in baked)
            {
                if (e == null || e.rig == RigName) continue;
                result.Add(e);
                keys.Add(e.key);
            }
            foreach (var e in isProp ? Props() : Rooms())
            {
                if (!keys.Add(e.key))
                    throw new InvalidOperationException(
                        $"{LogPrefix} '{e.key}' is in {ManifestPath} and is also baked by the interior kit. " +
                        "Rename one: a key is one room.");
                result.Add(e);
            }
            return result;
        }

        /// <summary>
        /// Copy the script's sheets into the kit's folders, merge their rows into the contract and slice
        /// them. Returns the number of sheets sliced; <paramref name="problem"/> says why when one was not.
        /// </summary>
        public static int ImportAll(out string problem)
        {
            problem = null;
            Manifest m = Read();
            if (m == null) { problem = "no manifest at " + ManifestPath; return 0; }
            InteriorKit.Contract contract = InteriorKit.Load();
            if (contract == null) { problem = "no interior contract at " + InteriorKit.ContractPath; return 0; }
            if (m.ppu != contract.ppu) { problem = $"the manifest is drawn at {m.ppu} px/m and the kit at {contract.ppu}"; return 0; }

            foreach (var (sheets, src, dst) in new[]
                     {
                         (m.rooms, SourceRoot + "Rooms/", InteriorKit.RoomsRoot),
                         (m.props, SourceRoot + "Props/", InteriorKit.PropsRoot),
                     })
            {
                if (sheets == null) continue;
                foreach (Sheet s in sheets)
                {
                    if (!File.Exists(src + s.sheet)) { problem = "no sheet at " + src + s.sheet; return 0; }
                    File.Copy(src + s.sheet, dst + s.sheet, overwrite: true);
                }
            }
            AssetDatabase.Refresh();

            contract.rooms = CarryInto(contract.rooms, isProp: false).ToArray();
            contract.props = CarryInto(contract.props ?? Array.Empty<InteriorKit.Entry>(), isProp: true).ToArray();
            File.WriteAllText(InteriorKit.ContractPath, JsonUtility.ToJson(contract, prettyPrint: true));
            AssetDatabase.ImportAsset(InteriorKit.ContractPath);

            int sliced = 0;
            foreach (var e in Rooms())
                if (InteriorSheetSlicer.SliceOne(InteriorKit.RoomSheetPath(e.key), InteriorKit.RoomStemFor(e.key), e,
                                                 InteriorKit.RoomSpriteNameFor)) sliced++;
                else problem = "could not slice " + e.key;
            foreach (var e in Props())
                if (InteriorSheetSlicer.SliceOne(InteriorKit.PropSheetPath(e.key), InteriorKit.PropStemFor(e.key), e,
                                                 InteriorKit.PropSpriteNameFor)) sliced++;
                else problem = "could not slice " + e.key;
            AssetDatabase.SaveAssets();
            return sliced;
        }

        [MenuItem("Hidden Harbours/Art/Import (after a new drop)/Import Light Station Interiors", priority = 204)]
        public static void ImportMenu()
        {
            int n = ImportAll(out string problem);
            if (problem != null) Debug.LogError($"{LogPrefix} {problem} ({n} sliced)");
            else Debug.Log($"{LogPrefix} imported and sliced {n} sheet(s) from {ManifestPath}");
        }

        /// <summary>For <c>-executeMethod</c>: fails the run on any problem.</summary>
        public static void ImportBatch()
        {
            int n = 0;
            string problem;
            try { n = ImportAll(out problem); }
            catch (Exception e) { problem = e.ToString(); }
            if (problem != null) { Debug.LogError($"{LogPrefix} {problem} ({n} sliced)"); EditorApplication.Exit(1); return; }
            Debug.Log($"{LogPrefix} imported and sliced {n} sheet(s)");
            EditorApplication.Exit(0);
        }
    }
}
#endif
