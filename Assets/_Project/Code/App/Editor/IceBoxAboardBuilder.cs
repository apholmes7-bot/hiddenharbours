#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Boats;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// The small boats' ice box as it stands aboard: lays the drawn sheets (the deck tray of catch-storage-1 and its lid
    /// of carried-things-1, eight headings each, one cell and one pivot) side by side in one picture and wires it to
    /// <see cref="DeckContainerDef.AboardSprites"/> in the order that Def reads. Which looks there are, and which species
    /// have them, is the asset's; which side of the box the lid is drawn on is the sheets' own manifest's.
    /// </summary>
    public static class IceBoxAboardBuilder
    {
        public const string ContainerPath = "Assets/_Project/Data/Boats/Containers/FishTray.asset";
        public const string PicturePath = "Assets/_Project/Art/Sprites/DeckGear/Trays/IceBoxAboard.png";
        const string TraySheets = "docs/art/rigs/catch-storage-1/sheets", LidSheets = "docs/art/rigs/carried-things-1/sheets";
        const int Cell = 48, Facings = DeckContainerDef.StandingFacings, StatesAcross = 2, PixelsPerUnit = 32;
        static readonly Vector2 Pivot = new Vector2(24f, 30f);
        static readonly string[] Fills = { "few", "half", "full", "brim" };

        [Serializable] class Manifest { public Lids lids; }
        [Serializable] class Lids { public Lid DeckTray_LidLeans; }
        [Serializable] class Lid { public bool[] over; }

        [MenuItem("Hidden Harbours/Art/Build the Ice Box Aboard")]
        public static void Build()
        {
            var def = AssetDatabase.LoadAssetAtPath<DeckContainerDef>(ContainerPath);
            string[] sheets = new[] { "DeckTray_Lid", "DeckTray_Empty", "DeckTray_Empty_ice" }.Select(n => $"{TraySheets}/{n}.png")
                .Concat(from look in def.AboardLooks from fill in Fills from ice in new[] { "", "_ice" }
                        select $"{TraySheets}/DeckTray_{fill}_{look.Name}{ice}.png")
                .Concat(new[] { $"{LidSheets}/DeckTray_LidLeans.png", $"{LidSheets}/DeckTray_LidOff.png" }).ToArray();

            int across = StatesAcross * Facings, rows = (sheets.Length + StatesAcross - 1) / StatesAcross;
            var all = new Texture2D(across * Cell, rows * Cell, TextureFormat.RGBA32, false);
            all.SetPixels32(new Color32[all.width * all.height]);
            for (int i = 0; i < sheets.Length; i++)
            {
                var one = new Texture2D(2, 2);
                if (!one.LoadImage(File.ReadAllBytes(sheets[i])) || one.width != Facings * Cell || one.height != Cell)
                    throw new InvalidOperationException($"{sheets[i]} is not a row of {Facings} cells of {Cell} pixels (a file not fetched?).");
                all.SetPixels32(i % StatesAcross * Facings * Cell, (rows - 1 - i / StatesAcross) * Cell, one.width, one.height, one.GetPixels32());
                Object.DestroyImmediate(one);
            }
            File.WriteAllBytes(PicturePath, all.EncodeToPNG());
            Object.DestroyImmediate(all);
            AssetDatabase.ImportAsset(PicturePath);
            if (!ApplianceSheetSlicer.Slice(PicturePath, rows, across, Cell, Cell, Pivot, PixelsPerUnit, (r, c) => Name(r * across + c)))
                throw new InvalidOperationException($"Slicing {PicturePath} failed; see above.");

            var sprites = AssetDatabase.LoadAllAssetsAtPath(PicturePath).OfType<Sprite>().ToDictionary(s => s.name);
            def.AboardSprites = Enumerable.Range(0, sheets.Length * Facings).Select(i => sprites[Name(i)]).ToArray();
            def.LidOverBox = JsonUtility.FromJson<Manifest>(File.ReadAllText(LidSheets + "/manifest.json")).lids.DeckTray_LidLeans.over;
            if (!def.HasAboardPictures) throw new InvalidOperationException("The ice box has not all its pictures.");
            EditorUtility.SetDirty(def);
            AssetDatabase.SaveAssets();
            Debug.Log($"[IceBoxAboardBuilder] {sheets.Length} states in {PicturePath}.");
        }

        /// <summary>The ice box, and the storage at home with its drawn locker.</summary>
        public static void BuildWithTheLockerCli()
        {
            try
            {
                Build();
                HomeStoragePlacement.BuildPrefabs();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
                return;
            }
            EditorApplication.Exit(0);
        }

        static string Name(int i) => $"IceBoxAboard_{i:000}";
    }
}
#endif
