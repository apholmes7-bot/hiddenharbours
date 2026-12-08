#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Tools.RigBaking;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The keel-up dory, made into game content</b>: the dory turned bottom-up on two cribs, for the Whelps
    /// cottage's yard. Writes the sprite's import settings, one prefab and one site Def, the island yard's
    /// pattern (<see cref="StPetersIslandYardBuilder"/>). Idempotent: a second run writes the same assets, and an
    /// existing prefab keeps its root's file ids (a placed instance points at them).
    ///
    /// <para><b>Everything is read off the art.</b> The sprite and its pivot come from the bake
    /// (<c>tools/rig-recipes/dory-keel-up.mjs</c>, recorded in <see cref="BakeRecordPath"/>); the footprint is the
    /// kit sidecar's collider (prop metres, +y her bow), turned to the baked facing the kit's own way
    /// (<see cref="SetPieceDef.ToWorld"/>) and put on screen (a metre north is <c>sin(40 degrees)</c> units up).
    /// She sorts on her own pivot, amidships. Baked side-on (the kit's broadside, rig 1.2.0 <c>VIEWS.broadside</c>,
    /// dir 2, bow W; the owner's ruling), her footprint lies level on screen, so the one level sort line through
    /// her middle holds along her whole length: in front of it the player draws over her, behind it under her.</para>
    ///
    /// <para>No shadow component: the island yard's pieces carry none, and the bake leaves out the kit's painted
    /// shade, so nothing under her is painted either.</para>
    /// </summary>
    public static class StPetersKeelUpDoryBuilder
    {
        public const string KitSidecarPath = "docs/art/rigs/dory-keel-up-kit/gameplay/prop.stp_whelps_dory_keel_up.gameplay.json";
        public const string BakeRecordPath = "docs/art/rigs/gameplay/doryKeelUp.yard.bake.json";
        public const string SpritePath = StPetersIslandYardBuilder.PieceSprites + "/IslandYard_doryKeelUp.png";
        public const string PrefabPath = StPetersIslandYardBuilder.PrefabFolder + "/IslandYard_DoryKeelUp.prefab";
        public const string PrefabName = "IslandYard_DoryKeelUp";
        public const string SitePath = StPetersLayerRefresh.KeelUpDoryFolder + "/IslandYardSite_dory_keel_up.asset";

        public const string PropId = "prop.stp_whelps_dory_keel_up";
        public const string SiteId = "yardsite.st_peters_dory_keel_up";
        public const string SceneName = "dory_keel_up";

        /// <summary>The build targets whose import entries the meta carries (the island yard sprites' list).</summary>
        public static readonly string[] PlatformsWritten = { "Standalone", "iOS" };

        /// <summary>Where she stands in StPeters.unity (world units). See <see cref="Why"/>.</summary>
        public static readonly Vector2 SiteAt = new Vector2(164.3f, -35.35f);

        public const string Why = "In the Whelps cottage's yard, on the mown grass in front of the house, south of its " +
            "south-west wall and north of the path down to the footbridge, side-on to the camera with her bow to the " +
            "west: the cottage's dory turned over on two cribs to dry and be mended, beside the house and out of the " +
            "cliff walk. Moved 1.52 m east-north-east of (162.8, -35.6) so no fern or shrub draws over her hull or " +
            "either crib; her stern stays clear of the cliff walk and her drawn box clear of the cottage. One black " +
            "huckleberry, rooted at (162.7, -35.2), stands under her hull just behind her sort line and is left as it " +
            "is: the hull hides it. (The first site, off the west wall, stood her in the pond's sedge at the water's edge.)";

        /// <summary>The bake record: what <c>dory-keel-up.mjs</c> wrote beside the sprite.</summary>
        [Serializable] public sealed class BakeRecord { public string id, key; public int dir; public BakeSprite sprite; }
        [Serializable] public sealed class BakeSprite { public string file; public int w, h, ppu; public int[] pivotPx; }

        public static BakeRecord ReadBake()
        {
            if (!File.Exists(BakeRecordPath)) throw new InvalidOperationException("no bake record " + BakeRecordPath);
            return JsonUtility.FromJson<BakeRecord>(File.ReadAllText(BakeRecordPath));
        }

        /// <summary>The sprite's pivot as Unity takes it (0..1, from the bottom-left), from the bake's pixel pivot
        /// (from the top-left, on pixel corners).</summary>
        public static Vector2 NormalisedPivot(BakeRecord bake) =>
            new Vector2(bake.sprite.pivotPx[0] / (float)bake.sprite.w, 1f - bake.sprite.pivotPx[1] / (float)bake.sprite.h);

        /// <summary>The kit's walk-blocking footprint, prop metres (+x right, +y her bow).</summary>
        public static Vector2[] FootprintPlan()
        {
            object doc = DeckSidecarJson.Parse(File.ReadAllText(KitSidecarPath));
            var colliders = DeckSidecarJson.AsArray(DeckSidecarJson.Member(doc, "colliders"));
            if (colliders == null || colliders.Count != 1) throw new InvalidOperationException(KitSidecarPath + " needs one collider.");
            var pts = DeckSidecarJson.AsArray(DeckSidecarJson.Member(colliders[0], "pts"));
            return pts.Select(p =>
            {
                var a = DeckSidecarJson.AsArray(p);
                return new Vector2(DeckSidecarJson.Float(a[0]), DeckSidecarJson.Float(a[1]));
            }).ToArray();
        }

        /// <summary>The footprint on screen at the baked facing, units from the pivot, rounded to the millimetre.</summary>
        public static Vector2[] FootprintScreen(int rigDir) => FootprintPlan()
            .Select(p => SetPieceDef.ToWorld(p, rigDir))
            .Select(StPetersIslandYardBuilder.ToScreen)
            .Select(p => new Vector2(Round(p.x), Round(p.y)))
            .ToArray();

        static float Round(float v) => (float)Math.Round(v, 3);

        [MenuItem("Hidden Harbours/World/Island Yard/Build the Keel-up Dory Prefab and Site")]
        static void BuildMenu() => Build();

        /// <summary>For <c>-executeMethod</c>.</summary>
        public static void BuildBatch()
        {
            bool ok;
            try { Build(); ok = true; }
            catch (Exception e) { Debug.LogError("[KeelUpDoryBuilder] FAILED: " + e); ok = false; }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        public static void Build()
        {
            BakeRecord bake = ReadBake();
            if (bake.id != PropId) throw new InvalidOperationException($"the bake is {bake.id}, not {PropId}.");
            if (bake.sprite.ppu != (int)ArtImportPipeline.PixelsPerUnit)
                throw new InvalidOperationException($"the bake draws {bake.sprite.ppu} px a metre; sprites import at {ArtImportPipeline.PixelsPerUnit}.");
            ImportSprite(bake);
            EnsureFolder(StPetersIslandYardBuilder.PrefabFolder);
            EnsureFolder(StPetersLayerRefresh.KeelUpDoryFolder);
            GameObject prefab = BuildPrefab(bake);
            BuildSite(prefab);
            AssetDatabase.SaveAssets();
            Debug.Log("[KeelUpDoryBuilder] built the keel-up dory prefab and site.");
        }

        /// <summary>The locked import (PPU 32, point, uncompressed, no mips) as one sprite with the bake's pivot.</summary>
        static void ImportSprite(BakeRecord bake)
        {
            AssetDatabase.ImportAsset(SpritePath, ImportAssetOptions.ForceSynchronousImport);
            var imp = AssetImporter.GetAtPath(SpritePath) as TextureImporter
                ?? throw new InvalidOperationException("no texture importer at " + SpritePath);
            ArtImportPipeline.ApplyLockedSettings(imp, SpritePath);
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.isReadable = false;
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = NormalisedPivot(bake);
            imp.SetTextureSettings(s);
            // The per-platform entries say uncompressed too, as the island yard's sprites do, so no platform
            // override switched on later inherits a compressed default.
            foreach (string platform in PlatformsWritten)
            {
                TextureImporterPlatformSettings p = imp.GetPlatformTextureSettings(platform);
                p.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SetPlatformTextureSettings(p);
            }
            FitLeftoverSliceRows(imp, bake);
            imp.SaveAndReimport();
        }

        /// <summary>The meta keeps an old slice row from before the sprite was Single (unused: the prefab points at
        /// the single sprite). A re-bake at another size would leave its stored rect outside the new PNG, so it is
        /// set to the bake's full size. Written through the importer's serialized data so the row's name and ids
        /// stay as they are.</summary>
        static void FitLeftoverSliceRows(TextureImporter imp, BakeRecord bake)
        {
            var so = new SerializedObject(imp);
            SerializedProperty rows = so.FindProperty("m_SpriteSheet.m_Sprites");
            if (rows == null || !rows.isArray) return;
            var full = new Rect(0f, 0f, bake.sprite.w, bake.sprite.h);
            for (int i = 0; i < rows.arraySize; i++)
            {
                SerializedProperty rect = rows.GetArrayElementAtIndex(i).FindPropertyRelative("m_Rect");
                if (rect != null && rect.rectValue != full) rect.rectValue = full;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static GameObject BuildPrefab(BakeRecord bake)
        {
            GameObject root;
            bool existed = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
            if (existed)
            {
                root = PrefabUtility.LoadPrefabContents(PrefabPath);
                for (int i = root.transform.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
                // Keep the one SpriteRenderer, YSortSprite, PolygonCollider2D and ContactShade in place (their file
                // ids and the shade's tuned values too, so a re-bake changes only what the art changed); anything
                // else, and any extra copy, goes.
                var keep = new HashSet<Component>
                {
                    root.GetComponent<SpriteRenderer>(), root.GetComponent<YSortSprite>(), root.GetComponent<PolygonCollider2D>(),
                    root.GetComponent<ContactShade>(),
                };
                foreach (Component c in root.GetComponents<Component>().Where(c => !(c is Transform) && !keep.Contains(c)).ToArray())
                    UnityEngine.Object.DestroyImmediate(c);
                root.name = PrefabName;
            }
            else root = new GameObject(PrefabName);

            var sr = GetOrAdd<SpriteRenderer>(root);
            sr.sprite = AssetDatabase.LoadAllAssetsAtPath(SpritePath).OfType<Sprite>().FirstOrDefault()
                ?? throw new InvalidOperationException("no sprite at " + SpritePath);
            sr.drawMode = SpriteDrawMode.Simple;
            sr.size = sr.sprite.rect.size / sr.sprite.pixelsPerUnit;   // a kept renderer re-reads the re-baked size
            sr.flipX = sr.flipY = false;
            GetOrAdd<YSortSprite>(root).SortPivotYOffset = 0f;
            var poly = GetOrAdd<PolygonCollider2D>(root);
            poly.isTrigger = false;
            poly.offset = Vector2.zero;
            poly.pathCount = 1;
            poly.SetPath(0, FootprintScreen(bake.dir));
            // Her contact shade: no authored footprint, so the shade takes the polygon above, the kit's own
            // footprint. Roundness and weight are the component's data (a hull: fully rounded ends, solid on the
            // grass); a kept shade keeps whatever they were tuned to.
            GetOrAdd<ContactShade>(root).FootprintSize = Vector2.zero;

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool ok);
            if (existed) PrefabUtility.UnloadPrefabContents(root);
            else UnityEngine.Object.DestroyImmediate(root);
            if (!ok || saved == null) throw new InvalidOperationException("could not save " + PrefabPath);
            return saved;
        }

        // Unity's own null test (an editor GetComponent can hand back a stand-in object that only compares null).
        static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        static void BuildSite(GameObject prefab)
        {
            var site = AssetDatabase.LoadAssetAtPath<IslandYardSiteDef>(SitePath);
            if (site == null)
            {
                site = ScriptableObject.CreateInstance<IslandYardSiteDef>();
                AssetDatabase.CreateAsset(site, SitePath);
            }
            site.Id = SiteId;
            site.RegionId = StPetersIslandYardBuilder.RegionId;
            site.SceneName = SceneName;
            site.Prefab = prefab;
            site.Position = SiteAt;
            site.Why = Why;
            EditorUtility.SetDirty(site);
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
#endif
