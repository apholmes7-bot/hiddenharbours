using System;
using System.Collections.Generic;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// <b>Bakes the deck gear as hull fittings and hands them to the Defs that draw them</b>
    /// (<see cref="DeckGearMeshFleet"/>): the catch crate to every pot day that stows as crates, the wooden
    /// bow-top pot, dry and wet, to the lobster trap.
    ///
    /// <para>Extraction, mesh building and the refresh-in-place guard are <see cref="RigPropMeshBaker.Bake"/>'s,
    /// unchanged. What this adds is three fields that fitting baker does not write and a deck fitting must
    /// carry: <see cref="HullPropMeshDef.FlatTones"/> (the 2026-12-04 flat-tones ruling; the fitting tests
    /// require it of every def under Data/Boats), <see cref="HullPropMeshDef.StandsOnDeck"/> (so the gear hides
    /// a figure behind it the way her bulwark does), and the crate's footprint on each pot day, read off the
    /// rig's own <c>DIMS</c> so no size is typed twice.</para>
    ///
    /// <para>Data only. A pot day that lays its catch loose, and every trap but the lobster pot, are left
    /// alone.</para>
    /// </summary>
    public static class DeckGearMeshBaker
    {
        /// <summary>The trap whose build the pot meshes are: the wooden bow-top lobster pot.</summary>
        public const string LobsterTrapId = "trap.lobster";

        [MenuItem("Hidden Harbours/Art/Bake Deck Gear Meshes (crate, lobster pot)", priority = 70)]
        public static void BakeMenu() => Bake();

        /// <summary>Batch entry: <c>-executeMethod HiddenHarbours.Tools.RigBaking.DeckGearMeshBaker.BakeFromCommandLine</c>.</summary>
        public static void BakeFromCommandLine()
        {
            try
            {
                Bake();
                Debug.Log("[deck-gear] CLI bake OK.");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"[deck-gear] CLI bake FAILED: {e}");
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Bake every row, mark each as flat-toned deck gear, and assign them.</summary>
        public static void Bake()
        {
            // The crate picture (sprite hulls, the landing) is drawn from the same rig as the crate mesh, so it is
            // re-baked with it: the two never drift apart.
            DeckCrateSheetBaker.Bake(assignToPotDays: false);

            var baked = new Dictionary<string, HullPropMeshDef>(StringComparer.Ordinal);
            try
            {
                for (int i = 0; i < DeckGearMeshFleet.All.Count; i++)
                {
                    FleetProp p = DeckGearMeshFleet.All[i];
                    EditorUtility.DisplayProgressBar("Baking deck gear", p.Label, (i + 0.5f) / DeckGearMeshFleet.All.Count);
                    HullPropMeshDef def = RigPropMeshBaker.Bake(p);
                    MarkAsDeckGear(def);
                    baked[p.Key] = def;
                }
            }
            finally { EditorUtility.ClearProgressBar(); }

            AssignToPotDays(baked[DeckGearMeshFleet.CrateKey], ReadCrateFootprint());
            AssignToLobsterTrap(baked[DeckGearMeshFleet.PotDryKey], baked[DeckGearMeshFleet.PotWetKey]);
            AssignToPotStack(baked[DeckGearMeshFleet.PotDryKey], baked[DeckGearMeshFleet.PotWetKey],
                             baked[DeckGearMeshFleet.PotRiggingKey], baked[DeckGearMeshFleet.PotFarTierKey]);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Where the lobster pot's stack def lives.</summary>
        public const string PotStackPath = "Assets/_Project/Data/Resources/Catalog/Boats/LobsterPotStack.asset";

        /// <summary>Where every hull's pot stowage lives.</summary>
        public const string PotStowageFolder = "Assets/_Project/Data/Boats/DeckGear/PotStowage";

        /// <summary>
        /// The stack def gets the four meshes and the rig's stacking facts: the step and the height (the rig's
        /// <c>STACK</c> and <c>DIMS.h</c>) and the plan the pot really covers (its baked mesh's bounds; the lowest
        /// laths stand proud of the runners). Tier caps and the pot's mass are the owner's to tune and are only
        /// written when the asset is first made.
        /// </summary>
        public static PotStackDef AssignToPotStack(HullPropMeshDef dry, HullPropMeshDef wet, HullPropMeshDef rigging,
                                                   HullPropMeshDef farTier)
        {
            var def = AssetDatabase.LoadAssetAtPath<PotStackDef>(PotStackPath);
            bool made = def == null;
            if (made)
            {
                def = ScriptableObject.CreateInstance<PotStackDef>();
                def.Id = "potstack.lobster_wood";
                def.TrapDefId = LobsterTrapId;
                AssetDatabase.CreateAsset(def, PotStackPath);
            }
            Undo.RecordObject(def, "Pot stack");
            using (IRigScriptHost host = RigScriptHostFactory.Create())
            {
                RigCatalog.InstallModule(host, RigCatalog.Get(DeckGearMeshFleet.TurntableKey));
                host.Execute(System.IO.File.ReadAllText(System.IO.Path.Combine(RigCatalog.RepoRoot, DeckGearMeshFleet.PotRigPath)));
                string g = DeckGearMeshFleet.PotGlobalName;
                def.StepMeters = (float)host.EvaluateNumber($"{g}.STACK.step_m");
                def.HeightMeters = (float)host.EvaluateNumber($"{g}.DIMS.h");
            }
            Bounds b = dry.Mesh.bounds;
            def.FootprintMeters = new Vector2(Mathf.Round(b.size.x * 1000f) / 1000f, Mathf.Round(b.size.y * 1000f) / 1000f);
            def.SourceRigPath = DeckGearMeshFleet.PotRigPath;
            def.PotMesh = dry;
            def.PotMeshWet = wet;
            def.RiggingMesh = rigging;
            def.FarTierMesh = farTier;
            // Every hull's stowage, in a fixed order (by asset path), so the runtime finds a deck's without a scene reference.
            var stowages = new System.Collections.Generic.List<string>();
            foreach (string gd in AssetDatabase.FindAssets("t:DeckPotStowageDef", new[] { PotStowageFolder }))
                stowages.Add(AssetDatabase.GUIDToAssetPath(gd));
            stowages.Sort(System.StringComparer.Ordinal);
            def.Stowages = stowages.ConvertAll(AssetDatabase.LoadAssetAtPath<DeckPotStowageDef>).ToArray();
            EditorUtility.SetDirty(def);
            Debug.Log($"[deck-gear] {PotStackPath}: step {def.StepMeters} m, height {def.HeightMeters} m, plan " +
                      $"{def.FootprintMeters} m, {def.Stowages.Length} stowages{(made ? " (made)" : "")}");
            return def;
        }

        /// <summary>The two flags every deck fitting carries.</summary>
        public static void MarkAsDeckGear(HullPropMeshDef def)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            def.FlatTones = true;
            def.StandsOnDeck = true;
            EditorUtility.SetDirty(def);
        }

        /// <summary>The crate's footprint, metres across (x) and along (y) her hull, from the rig.</summary>
        public static Vector2 ReadCrateFootprint()
        {
            using IRigScriptHost host = RigScriptHostFactory.Create();
            DeckCrateSheetBaker.Install(host);
            string g = DeckCrateSheetBaker.GlobalName;
            return new Vector2((float)host.EvaluateNumber($"{g}.footprint()[0]"),
                               (float)host.EvaluateNumber($"{g}.footprint()[1]"));
        }

        /// <summary>Every pot day that stows as crates gets the mesh crate and its footprint.</summary>
        public static void AssignToPotDays(HullPropMeshDef crate, Vector2 footprint)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:NpcPotDayDef"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var day = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(path);
                if (day == null || !day.StowAsCrates) continue;
                Undo.RecordObject(day, "Deck crate mesh");
                day.DeckCrateMesh = crate;
                day.DeckCrateFootprintMeters = footprint;
                EditorUtility.SetDirty(day);
                Debug.Log($"[deck-gear] {path}: deck crates now drawn as {crate.Id}, footprint {footprint} m");
            }
        }

        /// <summary>The lobster trap gets the pot meshes, dry and wet.</summary>
        public static void AssignToLobsterTrap(HullPropMeshDef dry, HullPropMeshDef wet)
        {
            int found = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:TrapDef"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var trap = AssetDatabase.LoadAssetAtPath<TrapDef>(path);
                if (trap == null || trap.Id != LobsterTrapId) continue;
                Undo.RecordObject(trap, "Lobster pot mesh");
                trap.PotMesh = dry;
                trap.PotMeshWet = wet;
                EditorUtility.SetDirty(trap);
                found++;
                Debug.Log($"[deck-gear] {path}: the pot on deck is now drawn as {dry.Id} / {wet.Id}");
            }
            if (found != 1)
                throw new InvalidOperationException($"Expected exactly one TrapDef with id {LobsterTrapId}, found {found}.");
        }
    }
}
