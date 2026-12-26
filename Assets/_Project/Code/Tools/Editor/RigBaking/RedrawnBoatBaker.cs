using System;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// Bakes the Cape boat and every lobster boat that has moved to the redrawn rig (<see cref="LobsterVariantFleet.Redrawn"/>):
    /// hull, deck and room, seat at the wheel, paint, lamps and window glow, in the order they depend on each
    /// other. The lobster boats share one rig file, so all of them are baked again and carry its stamp together.
    /// </summary>
    public static class RedrawnBoatBaker
    {
        const string SeatedHelm = "drive_helm_express_cruiser";   // the seated clip at a chair with a wheel before it
        const float FeetForwardOfTheSeat = 0.02f;

        [MenuItem("Hidden Harbours/Art/3D Hulls/Bake the redrawn Cape and lobster boats")]
        public static void BakeMenu() => Debug.Log(Bake());

        /// <summary>Batch entry: <c>-executeMethod HiddenHarbours.Tools.RigBaking.RedrawnBoatBaker.Cli</c>.</summary>
        public static void Cli()
        {
            try { Debug.Log("[redrawn] BAKE_OK\n" + Bake()); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("[redrawn] BAKE_FAILED " + e); EditorApplication.Exit(1); }
        }

        public static string Bake()
        {
            var log = new StringBuilder();
            FleetHull[] boats = new[] { "capeIslander" }.Concat(LobsterVariantFleet.All.Where(v => v.Redrawn).Select(v => v.Key))
                .Select(HullMeshFleet.Get).ToArray();
            foreach (FleetHull boat in boats) BakeHull(boat, log);
            Lights(boats, log);
            return log.ToString();
        }

        static void BakeHull(FleetHull fleet, StringBuilder log)
        {
            log.AppendLine($"{fleet.Key}\n  was {Facts(AssetDatabase.LoadAssetAtPath<HullMeshDef>(fleet.MeshAssetPath))}");
            HullMeshDef mesh = RigMeshAssetBaker.BakeOne(fleet.Key);
            mesh.WakeRequiresGroundMotion = true;   // or the tide alone turns her wake round while she lies still
            EditorUtility.SetDirty(mesh);
            log.AppendLine("  now " + Facts(mesh));

            var visual = AssetDatabase.LoadAssetAtPath<BoatVisualDef>(fleet.VisualAssetPaths.Single());
            using (IRigScriptHost host = RigScriptHostFactory.Create())
            {
                RigMeshData rig = RigMeshExtractor.ExtractFrom(host, fleet.ScriptPath, fleet.GlobalName, hull: fleet.Extraction);
                HullWalkImportResult walk = HullWalkSidecarImporter.Import(rig, visual.name, mesh, new[] { visual });
                if (!walk.Ok) throw new FormatException(string.Join("; ", walk.Refusals));
                string her = $"{fleet.GlobalName}.{fleet.Extraction.HullScope}";
                visual.SeatedHelmFloorOrigin = new Vector3((float)host.EvaluateNumber(her + ".HELM_SEAT.x"),
                    (float)host.EvaluateNumber(her + ".HELM_SEAT.y") + FeetForwardOfTheSeat, (float)host.EvaluateNumber(her + ".cockpitZ"));
            }
            visual.SeatedHelmState = SeatedHelm;
            visual.HelmUsesRoomDepth = true;
            visual.WalkUsesRoomDepth = true;
            EditorUtility.SetDirty(visual);
            HullPaintSchemeBaker.Bake(HullPaintSchemeBaker.Fleet.Single(p => p.RigKey == fleet.Key), log);
            AssetDatabase.SaveAssets();
        }

        static void Lights(FleetHull[] boats, StringBuilder log)
        {
            foreach (var hull in BoatLampAnchorProbe.Measure().Where(m => boats.Any(b => b.Key == m.Key)))
            {
                var def = AssetDatabase.LoadAssetAtPath<HullMeshDef>(hull.MeshAssetPath);
                def.Lamps = hull.Stations.OrderBy(s => s.Kind == HullLampKind.AnchorLight)
                    .Select(s => new HullLamp(s.Kind, s.RigLocalMetres)).ToArray();
                EditorUtility.SetDirty(def);
                log.AppendLine($"{hull.Key} lamps {string.Join(" ", def.Lamps.Select(l => l.Kind + l.RigLocalMetres.ToString("F3")))}");
            }

            // Her rows in the fittings asset follow the baker's tables; the other hulls' rows are left as they are tuned.
            var set = AssetDatabase.LoadAssetAtPath<BoatLampFittingSet>(BoatLampFittingBaker.SetPath);
            foreach (string id in boats.Select(b => b.MeshId))
            {
                set.MountChoices[Array.FindIndex(set.MountChoices, m => m.HullId == id)] =
                    BoatLampFittingBaker.FirstMountChoices().Single(m => m.HullId == id);
                var work = BoatLampFittingBaker.FirstWorkTable.Single(m => m.HullId == id);
                set.WorkLightChoices[Array.FindIndex(set.WorkLightChoices, m => m.HullId == id)] =
                    new BoatLampFittingSet.WorkLightChoice { HullId = id, Kind = work.Kind, Reason = work.Reason };
            }
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            BoatLampFittingBaker.Bake();
            BoatWindowProbe.WriteIntoDefs();
            AssetDatabase.SaveAssets();
        }

        static string Facts(HullMeshDef d) =>
            $"verts {d.Mesh.vertexCount} indices {d.Mesh.triangles.Length} subs {d.Mesh.subMeshCount} deck {d.WatertightDeckHeightMeters} " +
            $"half {d.WatertightHalfBeamMeters} draft {d.RestingDraftMeters}";
    }
}