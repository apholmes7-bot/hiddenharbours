#if UNITY_EDITOR
using System;
using System.Globalization;
using System.Linq;
using System.Text;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// <b>Bakes ONE new vehicle body end to end, and nothing else in the fleet.</b> The path every new car
    /// body takes after its rig, sidecar and <see cref="VehicleRigFleet"/> row land:
    /// <list type="number">
    ///   <item>the mesh and its fittings through <see cref="VehicleMeshAssetBaker.Bake"/> (which also
    ///   creates or refreshes the model's VehicleDef, writing only its id and mesh);</item>
    ///   <item>flat stepped tones switched on for the mesh and every fitting (the house rule for
    ///   vehicles, owner ruling 2026-12-05; the baker itself leaves the field alone);</item>
    ///   <item>the ramp tables of that mesh's paint schemes, and only that mesh's, read from the rig by
    ///   <see cref="VehiclePaintSchemeBaker.RigPaintReader"/>.</item>
    /// </list>
    /// <para>Headless: <c>-executeMethod HiddenHarbours.Tools.RigBaking.VehicleBodyBakeCli.Bake
    /// -vehicleKey sedan4door</c>. Exits 1 on any refusal. Other vehicles' assets are never loaded for
    /// writing, so a body bake cannot re-save the fleet.</para>
    /// </summary>
    public static class VehicleBodyBakeCli
    {
        public static void Bake()
        {
            var log = new StringBuilder();
            try
            {
                string key = Arg("-vehicleKey");
                if (string.IsNullOrEmpty(key)) throw new ArgumentException("pass -vehicleKey <fleet key>.");
                BakeOne(key, log);
                Debug.Log($"[vehicle-body] OK\n{log}");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"[vehicle-body] FAILED\n{log}\n{e}");
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Mesh, flat tones, then this mesh's schemes. Returns the baked mesh def.</summary>
        public static VehicleMeshDef BakeOne(string key, StringBuilder log)
        {
            VehicleRigFleet.Vehicle v = VehicleRigFleet.Get(key);
            VehicleMeshDef mesh = VehicleMeshAssetBaker.Bake(v);
            log.AppendLine($"{key}: body {mesh.Mesh.vertexCount} verts, {mesh.Wheels.Length} fittings, " +
                           $"{mesh.Ramps.Length} ramps, wheelbase {mesh.WheelbaseMeters.ToString("0.###", CultureInfo.InvariantCulture)} m.");

            ApplyFlatTones(mesh);

            var schemes = VehiclePaintSchemeBaker.LoadAll().Where(s => s.VehicleMeshId == v.MeshId).ToList();
            if (schemes.Count > 0)
            {
                using var rig = new VehiclePaintSchemeBaker.RigPaintReader(v);
                if (rig.Names.Length != mesh.Ramps.Length)
                    throw new InvalidOperationException(
                        $"{key}: the rig resolves {rig.Names.Length} materials but the mesh holds {mesh.Ramps.Length}.");
                foreach (VehiclePaintSchemeDef s in schemes)
                {
                    s.Ramps = rig.ReadTable(s.RigPaint, s.RigTrim, s.RigWeather, s.RigPaintRamp);
                    s.SourceRigPath = v.ScriptPath;
                    EditorUtility.SetDirty(s);
                    log.AppendLine($"  {s.Id}: {s.RigPaint} weather {s.RigWeather.ToString("0.00", CultureInfo.InvariantCulture)}" +
                                   (VehiclePaintSchemeBaker.SameTable(s.Ramps, mesh.Ramps) ? "  [= the mesh's own ramps]" : ""));
                }
            }
            AssetDatabase.SaveAssets();
            return mesh;
        }

        internal static void ApplyFlatTones(VehicleMeshDef mesh)
        {
            mesh.FlatTones = true;
            EditorUtility.SetDirty(mesh);
            foreach (VehicleFitment f in mesh.Wheels)
            {
                if (f.Prop != null) { f.Prop.FlatTones = true; EditorUtility.SetDirty(f.Prop); }
                if (f.StateProps == null) continue;
                foreach (HullPropMeshDef s in f.StateProps)
                    if (s != null) { s.FlatTones = true; EditorUtility.SetDirty(s); }
            }
        }

        static string Arg(string name)
        {
            string[] a = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < a.Length; i++) if (a[i] == name) return a[i + 1];
            return null;
        }
    }
}
#endif
