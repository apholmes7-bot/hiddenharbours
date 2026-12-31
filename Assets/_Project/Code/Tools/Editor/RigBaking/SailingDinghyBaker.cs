using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// Bakes the sailing dinghy in the order her parts depend on each other: hull, deck, the sail rig def's
    /// measures (read off the rig, never typed), rudder and sail fittings, paint, polar and lantern. Tuned
    /// fields (motion, the seat, her boat def) are left as they are on every later bake.
    /// </summary>
    public static class SailingDinghyBaker
    {
        public const string Key = "sailingDinghy";
        public const string SailRigPath = "Assets/_Project/Data/Boats/SailRigs/SailingDinghy.asset";

        static readonly string[] Measures =
            { "MAST", "GZ", "BOOM", "SAILP", "SAIL_MAKE", "SHEET_BLOCK", "RUD", "HEEL_MAX", "HEEL_K", "HEEL_EMPTY" };

        /// <summary>Her rig's source with these private constants added to what it exports, in memory only.</summary>
        public static string Expose(params string[] symbols)
        {
            FleetHull fleet = HullMeshFleet.Get(Key);
            return RigMeshExtractor.WidenExportedLiteral(HullPaintSchemeBaker.ReadRigSource(fleet.ScriptPath),
                                                         fleet.GlobalName, symbols, fleet.ScriptPath);
        }

        [MenuItem("Hidden Harbours/Art/3D Hulls/Bake the sailing dinghy")]
        public static void BakeMenu() => Debug.Log(Bake());

        /// <summary>Batch entry: <c>-executeMethod HiddenHarbours.Tools.RigBaking.SailingDinghyBaker.Cli</c>.</summary>
        public static void Cli()
        {
            try { Debug.Log("[dinghy] BAKE_OK\n" + Bake()); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("[dinghy] BAKE_FAILED " + e); EditorApplication.Exit(1); }
        }

        public static string Bake()
        {
            var log = new StringBuilder();
            FleetHull fleet = HullMeshFleet.Get(Key);
            HullMeshDef mesh = RigMeshAssetBaker.BakeOne(Key);
            if (mesh.RestingDraftMeters <= 0f) SetTheWaterUnderHer(mesh);
            mesh.FlatTones = true;   // the fleet's flat stepped tones, never the dither
            EditorUtility.SetDirty(mesh);
            log.AppendLine($"hull {mesh.Mesh.vertexCount} vertices, counter-clockwise {mesh.AzimuthCounterClockwise}");

            var visual = AssetDatabase.LoadAssetAtPath<BoatVisualDef>(fleet.VisualAssetPaths.Single());
            using (IRigScriptHost host = RigScriptHostFactory.Create())
            {
                RigMeshData rig = RigMeshExtractor.ExtractFrom(host, fleet.ScriptPath, fleet.GlobalName, hull: fleet.Extraction);
                HullWalkImportResult walk = HullWalkSidecarImporter.Import(rig, visual.name, mesh, new[] { visual });
                if (!walk.Ok) throw new FormatException(string.Join("; ", walk.Refusals));
            }

            visual.SailRig = WriteSailRig(fleet);
            EditorUtility.SetDirty(visual);
            AssetDatabase.SaveAssets();

            // Each of these stands alone, so one refusal does not hide the next.
            var refusals = new List<string>();
            void Step(string name, Action work)
            {
                try { work(); AssetDatabase.SaveAssets(); }
                catch (Exception e) { refusals.Add(name + ": " + e); }
            }
            Step("rudder", () => Fitting("sailingDinghyRudder", log));
            Step("sail", () =>
            {
                int corners = SailRigMath.QuadCount(visual.SailRig) * 4, baked = Fitting("sailingDinghySail", log);
                if (baked != corners)
                    throw new InvalidOperationException($"the baked sail holds {baked} corners, SailRigMath lays {corners}");
            });
            Step("paint", () => HullPaintSchemeBaker.Bake(HullPaintSchemeBaker.Fleet.Single(p => p.RigKey == Key), log));
            Step("polar", () =>
            {
                string polar = SailPolarImporter.Import();
                log.AppendLine(polar);
                if (polar.Contains("✗")) throw new FormatException(polar);
            });
            Step("lantern", () => Lantern(fleet.MeshId));
            AssetDatabase.Refresh();
            if (refusals.Count > 0) throw new InvalidOperationException(log + "\n" + string.Join("\n", refusals));
            return log.ToString();
        }

        static int Fitting(string key, StringBuilder log)
        {
            HullPropMeshDef def = RigPropMeshBaker.Bake(HullPropFleet.All.Single(p => p.Key == key));
            def.FlatTones = true;
            EditorUtility.SetDirty(def);
            log.AppendLine($"{def.Id} {def.Mesh.vertexCount} vertices, {def.Ramps.Length} paints, turns about {def.PivotLocalMeters}");
            return def.Mesh.vertexCount;
        }

        /// <summary>First bake only: where she floats and what keeps the sea out, off her rig and loft. Tuned
        /// by hand afterwards, like every hull's.</summary>
        static void SetTheWaterUnderHer(HullMeshDef mesh)
        {
            using IRigScriptHost host = RigScriptHostFactory.Create();
            host.Execute(HullPaintSchemeBaker.ReadRigSource(HullMeshFleet.Get(Key).ScriptPath));
            float loa = (float)host.EvaluateNumber("DinghyIso.loa");
            mesh.RestingDraftMeters = (float)host.EvaluateNumber("DinghyIso.DWL");
            mesh.WatertightDeckHeightMeters = (float)host.EvaluateNumber("DinghyIso.cockpitZ");
            mesh.WatertightHalfBeamMeters = 0.79f;
            mesh.WakeSternOffsetMeters = loa * 0.5f;
            mesh.WakeRequiresGroundMotion = true;
            mesh.WakeTrailHalfWidthMeters = 0.85f;   // the dory's: at her own 0.79 most of the trail is too thin to draw
            EditorUtility.SetDirty(mesh);
        }

        /// <summary>The measures of her spars and cloth, straight from the rig's own constants.</summary>
        static SailRigDef WriteSailRig(FleetHull fleet)
        {
            var def = AssetDatabase.LoadAssetAtPath<SailRigDef>(SailRigPath);
            if (def == null)
            {
                if (File.Exists(SailRigPath)) throw new IOException(SailRigPath + ": exists but did not load");
                string folder = Path.GetDirectoryName(SailRigPath).Replace('\\', '/');
                if (!AssetDatabase.IsValidFolder(folder))
                    AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder));
                def = ScriptableObject.CreateInstance<SailRigDef>();
                def.Id = "sailrig.sailing_dinghy";
                AssetDatabase.CreateAsset(def, SailRigPath);
            }
            using (IRigScriptHost host = RigScriptHostFactory.Create())
            {
                host.Execute(Expose(Measures));
                float N(string e) => (float)host.EvaluateNumber(fleet.GlobalName + "." + e);
                float[] Row(string e) => Enumerable.Range(0, (int)N(e + ".length")).Select(i => N($"{e}[{i}]")).ToArray();
                def.MastY = N("MAST.y");
                def.GooseneckAft = N("MAST.y") - N("geometry().parts[2].gooseneck[1]");
                def.GooseneckZ = N("GZ");
                def.MastDeckZ = N("MAST.deck");
                def.BoomLength = N("BOOM.len");
                def.BoomRadius = N("BOOM.r");
                def.LuffLength = N("SAILP.P");
                def.FootLength = N("SAILP.E");
                def.HeadWidth = N("SAILP.head");
                def.RoachDepth = N("SAILP.roach");
                def.SheetBlock = new Vector3(N("SHEET_BLOCK[0]"), N("SHEET_BLOCK[1]"), N("SHEET_BLOCK[2]"));
                def.SeamHeights = Row("SAIL_MAKE.seams");
                def.ReefHeight = N("SAIL_MAKE.reef");
                def.BattenHeights = Row("SAIL_MAKE.battens");
                def.TillerRoot = new Vector3(0f, N("RUD.y"), N("RUD.headZ") - 0.03f);
                def.TillerLength = N("RUD.tiller");
                def.ExtensionLength = N("RUD.ext");
                def.HeelMaxDegrees = N("HEEL_MAX");
                def.HeelPerKnotSquared = N("HEEL_K");
                def.HeelUnmannedMaxDegrees = N("HEEL_EMPTY");
            }
            // Written inline in the rig's drawing code, so stated here; SailRigMathTests holds them to it.
            def.TackAboveBoom = 0.05f;
            def.TillerRise = 0.05f;
            def.ExtensionReach = new Vector3(0.75f, 0.45f, 0.10f);
            def.SeamHalfHeight = 0.006f;
            def.ReefHalfHeight = 0.012f;
            def.BattenHalfHeight = 0.008f;
            def.BattenInner = 0.52f;
            EditorUtility.SetDirty(def);
            return def;
        }

        static void Lantern(string meshId)
        {
            var set = AssetDatabase.LoadAssetAtPath<BoatLampFittingSet>(BoatLampFittingBaker.SetPath);
            if (set.WorkLightChoices.All(c => c.HullId != meshId))
            {
                var row = BoatLampFittingBaker.FirstWorkTable.Single(m => m.HullId == meshId);
                set.WorkLightChoices = set.WorkLightChoices.Append(new BoatLampFittingSet.WorkLightChoice
                    { HullId = meshId, Kind = row.Kind, Reason = row.Reason, ReachMetres = 3.2f, Strength = 1f,
                      StationShare = BoatLampFittingBaker.FirstShare(meshId),
                      ClothAboveMetres = 0.2f }).ToArray();
                EditorUtility.SetDirty(set);
                AssetDatabase.SaveAssets();
            }
            BoatLampFittingBaker.Bake();
        }
    }
}
