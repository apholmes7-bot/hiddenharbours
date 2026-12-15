using System;
using System.Collections.Generic;
using System.IO;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// <b>Bakes the bodies a boat's lights are bolted into</b> — the searchlight, the two sidelight boxes
    /// and the all-round lantern — from <c>docs/art/rigs/boat-lamp-kit/boatLampRig.js</c>, and writes
    /// <see cref="BoatLampFittingSet"/> (<c>Resources/BoatLampFittings.asset</c>), the one table every hull's
    /// lamps take their fittings from.
    ///
    /// <para>Extraction, mesh building and the refresh-in-place guard are <see cref="RigPropMeshBaker.Bake"/>'s,
    /// unchanged. What this adds: the flat-tones flag every boat fitting carries (the 2026-12-04 ruling) and
    /// each fitting's post depth, read off the rig's own <c>foot(kind)</c> so no size is typed twice. The
    /// set's two tolerances are the owner's to tune and are only written when the asset is first made.</para>
    /// </summary>
    public static class BoatLampFittingBaker
    {
        public const string RigPath = "docs/art/rigs/boat-lamp-kit/boatLampRig.js";
        public const string GlobalName = "BoatLamp";
        public const string Folder = "Assets/_Project/Data/Boats/LampFittings";
        public const string SetPath = "Assets/_Project/Resources/BoatLampFittings.asset";

        /// <summary>The rig's fittings: its own name, the asset, and the id.</summary>
        public static readonly (string Kind, string Asset, string Id, string Label)[] Fittings =
        {
            ("searchlight",   "LampSearchlightPropMesh",        "hullprop.lamp_searchlight",        "Searchlight on its pedestal"),
            ("sidelightPort", "LampSidelightPortPropMesh",      "hullprop.lamp_sidelight_port",      "Port sidelight (red) with screen"),
            ("sidelightStar", "LampSidelightStarboardPropMesh", "hullprop.lamp_sidelight_starboard", "Starboard sidelight (green) with screen"),
            ("lantern",       "LampLanternPropMesh",            "hullprop.lamp_lantern",             "All-round lantern (masthead, stern, anchor, range)"),
            ("postUnit",      "LampPostUnitPropMesh",           "hullprop.lamp_post_unit",           "Unit post a lamp's post is carried down to the hull with"),
        };

        /// <summary>Where the hulls whose lamps are fitted live.</summary>
        public const string BoatsFolder = "Assets/_Project/Data/Boats";

        public static FleetProp PropFor(int i) => new FleetProp(
            key: "boatLamp_" + Fittings[i].Kind,
            scriptPath: RigPath,
            globalName: GlobalName,
            assetPath: $"{Folder}/{Fittings[i].Asset}.asset",
            propId: Fittings[i].Id,
            extraction: new RigPropExtraction
            {
                FaceBuilderCall = $"faces('{Fittings[i].Kind}')",
                PivotCall = "origin()",
                PrerequisiteRigKeys = new[] { DeckGearMeshFleet.TurntableKey },
            },
            wornBy: Array.Empty<(string, string)>(),
            label: Fittings[i].Label);

        [MenuItem("Hidden Harbours/Art/Bake Boat Lamp Fittings", priority = 71)]
        public static void BakeMenu() => Bake();

        /// <summary>Batch entry: <c>-executeMethod HiddenHarbours.Tools.RigBaking.BoatLampFittingBaker.BakeFromCommandLine</c>.</summary>
        public static void BakeFromCommandLine()
        {
            try
            {
                Bake();
                Debug.Log("[boat-lamp-fittings] CLI bake OK.");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"[boat-lamp-fittings] CLI bake FAILED: {e}");
                EditorApplication.Exit(1);
            }
        }

        public static BoatLampFittingSet Bake()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder(Path.GetDirectoryName(Folder).Replace('\\', '/'), Path.GetFileName(Folder));

            var baked = new Dictionary<string, BoatLampFittingSet.Fitting>(StringComparer.Ordinal);
            for (int i = 0; i < Fittings.Length; i++)
            {
                HullPropMeshDef def = RigPropMeshBaker.Bake(PropFor(i));
                def.FlatTones = true;
                def.StandsOnDeck = false;
                EditorUtility.SetDirty(def);
                baked[Fittings[i].Kind] = new BoatLampFittingSet.Fitting
                {
                    Mesh = def,
                    FootDepthMetres = ReadNumber($"foot('{Fittings[i].Kind}')"),
                    PostHalfWidthMetres = ReadNumber($"postHalf('{Fittings[i].Kind}')"),
                };
            }

            var set = AssetDatabase.LoadAssetAtPath<BoatLampFittingSet>(SetPath);
            bool made = set == null;
            if (made)
            {
                set = ScriptableObject.CreateInstance<BoatLampFittingSet>();
                AssetDatabase.CreateAsset(set, SetPath);
            }
            Undo.RecordObject(set, "Boat lamp fittings");
            set.Searchlight = baked["searchlight"];
            set.SidelightPort = baked["sidelightPort"];
            set.SidelightStarboard = baked["sidelightStar"];
            set.Lantern = baked["lantern"];
            set.PostUnit = baked["postUnit"].Mesh;
            set.Drops = MeasureDrops(set);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"[boat-lamp-fittings] {SetPath}{(made ? " (made)" : "")}: " +
                      $"searchlight foot {set.Searchlight.FootDepthMetres} m, sidelights {set.SidelightPort.FootDepthMetres} m, " +
                      $"lantern {set.Lantern.FootDepthMetres} m; {set.Drops.Length} fitting(s) bracketed to the hull");
            return set;
        }

        static float ReadNumber(string call)
        {
            using IRigScriptHost host = RigScriptHostFactory.Create();
            RigCatalog.InstallModule(host, RigCatalog.Get(DeckGearMeshFleet.TurntableKey));
            host.Execute(File.ReadAllText(Path.Combine(RigCatalog.RepoRoot, RigPath)));
            return (float)host.EvaluateNumber($"{GlobalName}.{call}");
        }

        /// <summary>
        /// For every lamped hull, every fitting whose post does not reach her hull: how much further down
        /// her hull is, straight below the post's foot. Measured against her own mesh, so the post lands
        /// on whatever is really there (an arch's bar, a flybridge deck, a bridge wing). A foot with no
        /// hull under it at all is left alone and the fitting test names it.
        /// </summary>
        public static BoatLampFittingSet.PostDrop[] MeasureDrops(BoatLampFittingSet set)
        {
            var drops = new List<BoatLampFittingSet.PostDrop>();
            foreach (string guid in AssetDatabase.FindAssets("t:HullMeshDef", new[] { BoatsFolder }))
            {
                var hull = AssetDatabase.LoadAssetAtPath<HullMeshDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (hull == null || hull.Mesh == null || hull.Lamps == null || hull.Lamps.Length == 0) continue;
                Vector3[] v = hull.Mesh.vertices;
                int[] t = hull.Mesh.triangles;
                foreach (HiddenHarbours.Art.HullLampFittings.Placement p in
                         HiddenHarbours.Art.HullLampFittings.Placements(set, hull.Lamps, null))
                {
                    Vector3 foot = p.PostFootRigMetres;
                    if (LampMountGeometry.SegmentToMesh(p.LensRigMetres, foot, v, t) <= set.MountToleranceMetres) continue;
                    // The nearest of her to the post's foot; failing that (nothing near), straight below it.
                    Vector3 near = LampMountGeometry.ClosestOnMesh(foot, v, t);
                    Vector3 bracket = near - foot;
                    if (bracket.magnitude > set.MaxBracketMetres)
                    {
                        if (!LampMountGeometry.HullBelow(foot, v, t, out float hullZ) || foot.z - hullZ > set.MaxBracketMetres)
                        {
                            Debug.LogWarning($"[boat-lamp-fittings] {hull.Id} row {p.Row} {p.Kind}: nothing of her within " +
                                             $"{set.MaxBracketMetres} m of the fitting; left unmounted (an art ask)");
                            continue;
                        }
                        bracket = new Vector3(0f, 0f, hullZ - foot.z);
                    }
                    drops.Add(new BoatLampFittingSet.PostDrop { HullId = hull.Id, Row = p.Row, BracketMetres = bracket });
                    Debug.Log($"[boat-lamp-fittings] {hull.Id} row {p.Row} {p.Kind}: bracket {bracket.magnitude:F3} m to her hull {bracket:F3}");
                }
            }
            drops.Sort((a, b) => a.HullId != b.HullId ? string.CompareOrdinal(a.HullId, b.HullId) : a.Row.CompareTo(b.Row));
            return drops.ToArray();
        }
    }
}
