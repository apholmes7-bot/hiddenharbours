using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// <b>The pot boats' deck crate, baked from its rig.</b> <c>docs/art/rigs/deck-crate-kit/deckCrateRig.js</c>
    /// draws the slatted lobster crate on the fleet turntable (<c>deckIsoSolid</c>, the deck-loop kit's
    /// <c>isoSolid.js</c>) in the three-quarter view the hulls are drawn in: lid and near side showing, eight
    /// facings, flat stepped tones, no outline. One sheet, one row of eight cells, pivot on the ground under the
    /// crate's centre, so it stands on the deck point it is placed at.
    ///
    /// <para><b>Host code, not a catalog entry</b> (the pot floats' pattern, <see cref="PotFloatSheetBaker"/>):
    /// the rig needs nothing from the catalog but its turntable. <c>DeckCrateArtTests</c> re-renders the sheet
    /// this way and holds the committed PNG to it, pixel for pixel.</para>
    ///
    /// <para><b>Who draws it.</b> Every pot day that stows its catch as crates: the crates on her deck take the
    /// facing nearest her drawn heading (<c>NpcPotDayDef.DeckCrateFacings</c>), and the crate she carries up the
    /// ladder and puts down at the buyer's counter is facing 0 (<c>NpcPotDayDef.LandingCrateSprite</c>).</para>
    /// </summary>
    public static class DeckCrateSheetBaker
    {
        public const string RigPath = "docs/art/rigs/deck-crate-kit/deckCrateRig.js";
        public const string GlobalName = "DeckCrate";
        public const string SheetPath = "Assets/_Project/Art/Fishing/DeckCrate.png";
        public const int PixelsPerUnit = 32;

        /// <summary>The sprite cut from cell <paramref name="facing"/>.</summary>
        public static string SpriteName(int facing) => $"DeckCrate_{facing}";

        /// <summary>Install the turntable and the rig into <paramref name="host"/>.</summary>
        public static void Install(IRigScriptHost host)
        {
            RigCatalog.InstallModule(host, RigCatalog.Get("deckIsoSolid"));
            string full = Path.Combine(RigCatalog.RepoRoot, RigPath);
            if (!File.Exists(full)) throw new FileNotFoundException("The deck-crate rig is missing.", full);
            host.Execute(File.ReadAllText(full));
            if (!host.EvaluateBool($"typeof {GlobalName} === 'object' && {GlobalName} !== null"))
                throw new InvalidOperationException($"{RigPath} ran but did not install globalThis.{GlobalName}.");
        }

        public static int Facings(IRigScriptHost host) => (int)host.EvaluateNumber($"{GlobalName}.FACINGS");
        public static int CellWidth(IRigScriptHost host) => (int)host.EvaluateNumber($"{GlobalName}.W");
        public static int CellHeight(IRigScriptHost host) => (int)host.EvaluateNumber($"{GlobalName}.H");
        public static Vector2 PivotFromTopLeft(IRigScriptHost host) =>
            new Vector2((float)host.EvaluateNumber($"{GlobalName}.cx"), (float)host.EvaluateNumber($"{GlobalName}.cy"));

        /// <summary>
        /// Render the whole sheet as Unity pixels (rows BOTTOM-up, as <see cref="Texture2D"/> stores them; the
        /// rig renders top-down). The host must already hold the rig (<see cref="Install"/>).
        /// </summary>
        public static Color32[] RenderSheet(IRigScriptHost host, out int width, out int height)
        {
            width = CellWidth(host) * Facings(host);
            height = CellHeight(host);
            byte[] rgba = host.EvaluateBytes($"{GlobalName}.sheet({{}})");
            if (rgba.Length != width * height * 4)
                throw new InvalidOperationException($"The deck-crate sheet came back {rgba.Length} bytes for {width}x{height}.");

            var px = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                int dst = (height - 1 - y) * width;
                for (int x = 0; x < width; x++)
                {
                    int i = (y * width + x) * 4;
                    px[dst + x] = new Color32(rgba[i], rgba[i + 1], rgba[i + 2], rgba[i + 3]);
                }
            }
            return px;
        }

        [MenuItem("Hidden Harbours/Art/Bake Deck Crate (pot boats, 8 facings)", priority = 69)]
        public static void BakeMenu() => Bake(assignToPotDays: true);

        /// <summary>Batch entry: <c>-executeMethod HiddenHarbours.Tools.RigBaking.DeckCrateSheetBaker.BakeFromCommandLine</c>.</summary>
        public static void BakeFromCommandLine()
        {
            try { Bake(assignToPotDays: true); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        /// <summary>Write the sheet, slice it, and (when asked) hand its facings to every pot day that stows as
        /// crates.</summary>
        public static void Bake(bool assignToPotDays)
        {
            int w, h, facings, cellW, cellH;
            Vector2 pivot;
            using (IRigScriptHost host = RigScriptHostFactory.Create())
            {
                Install(host);
                Color32[] px = RenderSheet(host, out w, out h);
                facings = Facings(host);
                cellW = CellWidth(host);
                cellH = CellHeight(host);
                pivot = PivotFromTopLeft(host);
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false, linear: false);
                try
                {
                    tex.SetPixels32(px);
                    tex.Apply(false, false);
                    File.WriteAllBytes(Path.Combine(RigCatalog.RepoRoot, SheetPath), tex.EncodeToPNG());
                }
                finally { UnityEngine.Object.DestroyImmediate(tex); }
                Debug.Log($"[DeckCrateSheetBaker] baked {SheetPath} ({w}x{h}, {facings} facings) on {host.EngineName}");
            }

            AssetDatabase.ImportAsset(SheetPath, ImportAssetOptions.ForceUpdate);
            if (!ApplianceSheetSlicer.Slice(SheetPath, 1, facings, cellW, cellH, pivot, PixelsPerUnit,
                                            (r, c) => SpriteName(c)))
                throw new InvalidOperationException($"{SheetPath} could not be sliced.");

            if (assignToPotDays) AssignToPotDays(facings);
        }

        /// <summary>Every pot day that stows as crates draws this crate: the deck facings, and facing 0 for the
        /// crate she carries ashore. Data only; a pot day that lays its catch loose is left alone.</summary>
        public static void AssignToPotDays(int facings)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToDictionary(s => s.name);
            var ordered = new Sprite[facings];
            for (int i = 0; i < facings; i++)
                if (!sprites.TryGetValue(SpriteName(i), out ordered[i]))
                    throw new InvalidOperationException($"{SheetPath} has no sprite {SpriteName(i)}.");

            foreach (string guid in AssetDatabase.FindAssets("t:NpcPotDayDef"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var def = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(path);
                if (def == null || !def.StowAsCrates) continue;
                Undo.RecordObject(def, "Deck crate art");
                def.DeckCrateFacings = (Sprite[])ordered.Clone();
                def.LandingCrateSprite = ordered[0];
                EditorUtility.SetDirty(def);
                Debug.Log($"[DeckCrateSheetBaker] {path}: deck crates and the landing crate now draw {SheetPath}");
            }
            AssetDatabase.SaveAssets();
        }
    }
}
