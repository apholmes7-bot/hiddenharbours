#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// Writes one <see cref="ShoreGrowthDef"/> per piece of the cliff-foot growth kit, every field read off the kit's
    /// contract (<see cref="ContractPath"/>), so the records cannot drift from the pictures. Idempotent: an existing
    /// asset keeps its guid and is only rewritten where the contract says otherwise.
    /// </summary>
    public static class ShoreGrowthDefBuilder
    {
        public const string ArtFolder = "Assets/_Project/Art/Sprites/Shore/CliffFootGrowth";
        public const string ContractPath = ArtFolder + "/CliffFootGrowth.json";
        public const string DefFolder = "Assets/_Project/Data/Decor/CliffFootGrowth";
        public const string IdPrefix = "decor.cliff_foot_";

        [Serializable]
        public sealed class Contract
        {
            public string kit;
            public int pxPerMetre;
            public Piece[] pieces;

            [Serializable]
            public sealed class Piece
            {
                public string id, file, kind, piece;
                public int[] size;
                public bool tile;
                public int[] corners;
                public float coverage;
            }

            public static Contract Parse(string json)
            {
                var c = JsonUtility.FromJson<Contract>(json);
                if (c == null || c.pieces == null || c.pieces.Length == 0)
                    throw new InvalidDataException(ContractPath + " lists no pieces.");
                return c;
            }
        }

        public static Contract LoadContract() => Contract.Parse(File.ReadAllText(ContractPath));

        /// <summary>The asset path of a piece's record: <c>ShoreGrowth_&lt;kind&gt;_&lt;piece&gt;.asset</c>.</summary>
        public static string DefPath(Contract.Piece p) => $"{DefFolder}/ShoreGrowth_{p.kind}_{p.piece}.asset";

        [MenuItem("Hidden Harbours/World/Cliff-Foot Growth/Build the Piece Records")]
        public static void Build()
        {
            Contract c = LoadContract();
            if (!AssetDatabase.IsValidFolder(DefFolder)) throw new DirectoryNotFoundException(DefFolder);
            int made = 0, changed = 0, reimported = 0;
            foreach (Contract.Piece p in c.pieces)
                if (EnsureWholePictureSprite(ArtFolder + "/" + p.file)) reimported++;
            foreach (Contract.Piece p in c.pieces)
            {
                string spritePath = ArtFolder + "/" + p.file;
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath)
                    ?? throw new FileNotFoundException("not an imported sprite: " + spritePath);
                string path = DefPath(p);
                var def = AssetDatabase.LoadAssetAtPath<ShoreGrowthDef>(path);
                bool fresh = def == null;
                if (fresh) def = ScriptableObject.CreateInstance<ShoreGrowthDef>();
                string before = fresh ? null : EditorJsonUtility.ToJson(def);
                def.Id = p.id;
                def.Kind = p.kind;
                def.Piece = p.piece;
                def.Role = p.tile ? ShoreGrowthDef.RoleTile : ShoreGrowthDef.RoleDecal;
                def.Sprite = sprite;
                def.SizePx = new Vector2Int(p.size[0], p.size[1]);
                def.Corners = p.tile && p.corners != null ? (int[])p.corners.Clone() : new int[0];
                def.Coverage = p.coverage;
                if (fresh) { AssetDatabase.CreateAsset(def, path); made++; }
                else if (EditorJsonUtility.ToJson(def) != before) { EditorUtility.SetDirty(def); changed++; }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[ShoreGrowthDefBuilder] {c.pieces.Length} pieces: {made} made, {changed} changed, {reimported} pictures set to one whole sprite.");
        }

        /// <summary>
        /// ⚠ A sprite in Multiple mode with no rects is cut to its OPAQUE box on import: an edge tile 64 px square comes
        /// in 64×40, off its grid and off its centre pivot. So each picture is one Single sprite of the whole picture,
        /// pivot centre, full-rect mesh (the kit's own import note); every other setting stays as the art import lock
        /// stamped it. True when the importer had to change.
        /// </summary>
        public static bool EnsureWholePictureSprite(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter
                      ?? throw new FileNotFoundException("not an imported texture: " + path);
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            bool right = imp.spriteImportMode == SpriteImportMode.Single && s.spriteAlignment == (int)SpriteAlignment.Center
                         && s.spriteMeshType == SpriteMeshType.FullRect;
            if (right) return false;
            imp.spriteImportMode = SpriteImportMode.Single;
            s.spriteMode = (int)SpriteImportMode.Single;
            s.spriteAlignment = (int)SpriteAlignment.Center;
            s.spriteMeshType = SpriteMeshType.FullRect;
            imp.SetTextureSettings(s);
            imp.SaveAndReimport();
            return true;
        }

        /// <summary>For <c>-executeMethod</c>: build, then exit 0, or 1 on any failure.</summary>
        public static void BuildBatch()
        {
            bool ok;
            try { AssetDatabase.Refresh(); Build(); ok = true; }
            catch (Exception e) { Debug.LogError("[ShoreGrowthDefBuilder] FAILED: " + e); ok = false; }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
#endif
