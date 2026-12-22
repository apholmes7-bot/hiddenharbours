#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using UnityEditor;
using UnityEngine;
using static HiddenHarbours.Tools.RigBaking.VehicleRigFleet;

namespace HiddenHarbours.Tools.RigBaking
{
    // Separate intake so refreshing these variants never replaces the legacy mesh subassets.
    public static class WorkingRoadBake
    {
        const string Root = "docs/art/rigs/";
        const string Assets = "Assets/_Project/Data/Vehicles/";
#pragma warning disable CS0649
        [Serializable] class Pick
        {
            public string id, label, exportSymbol, pick, rig, derivedFromRigSha256;
            public Body BODY;
            public Wheels WHEELS;
            public Lights LIGHTS;
            public Tow TOW;
            public Seat[] SEATS;
        }
        [Serializable] class Seat { public string id; }
        [Serializable] class Body { public float mass_kg; }
        [Serializable] class Wheels { public float radius_m, tire_width_m; public Wheel[] list; }
        [Serializable] class Wheel { public string roll; public float[] pos; }
        [Serializable] class Lights { public Lens[] lenses; }
        [Serializable] class Lens { public string lens; public float[] pos; }
        [Serializable] class Tow { public Hitch hitch; public float max_kg; }
        [Serializable] class Hitch { public float[] coupling_point; }
#pragma warning restore CS0649

        // Only published chassis folders belong to this intake.
        public static string[] Sidecars()
        {
            string[] folders = { "crane", "cube", "fish", "freight", "highroof", "oil",
                                 "panel", "pickup", "service", "stake", "tipper", "tractor" };
            return folders.SelectMany(folder => Directory.GetFiles(Root + "road-fleet-kit-2/" + folder,
                                                                    "*.gameplay.json"))
                          .Select(path => path.Replace('\\', '/'))
                          .OrderBy(path => path, StringComparer.Ordinal).ToArray();
        }

        public static void BakeMissing()
        {
            int failed = 0;
            foreach (string file in Sidecars())
            {
                try { Bake(file); }
                catch (Exception e) { Debug.LogError($"Working road {file}: {e}"); failed++; }
            }
            AssetDatabase.SaveAssets();
            EditorApplication.Exit(failed == 0 ? 0 : 1);
        }

        static Vector3 Point(float[] p) => new Vector3(p[0], p[1], p[2]);

        public static System.Collections.Generic.IEnumerable<Vehicle> Catalogue()
        {
            foreach (var file in Sidecars())
                yield return Describe(file);
        }

        static Vehicle Describe(string file)
        {
            var data = JsonUtility.FromJson<Pick>(File.ReadAllText(file));
            string key = data.id.Substring("vehicle.".Length);
            string asset = Assets + key + ".asset";
            string script = Root + data.rig;
            using var sha = SHA256.Create();
            var bytes = System.Text.Encoding.UTF8.GetBytes(File.ReadAllText(script).Replace("\r", ""));
            if (BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant() != data.derivedFromRigSha256)
                throw new InvalidDataException("Stale rig stamp");
            string g = data.exportSymbol, pose = "{variant:'" + data.pick + "'}";
            string ch = g + ".chassis('" + data.pick + "').";
            // Dual wheels rotate on one axle. Group by the published roll control, including tandem suffixes.
            var axes = data.WHEELS.list.GroupBy(w => w.roll).Select(group =>
            {
                string slot = group.Key.Substring(1);
                return new Axis("Wheel" + slot, "{" + group.Key + ":0.25}",
                    slot[0] == 'F' ? VehicleFitmentMotion.SteerAndRoll : VehicleFitmentMotion.RollOnly,
                    slot[1] == 'L' ? VehicleFitmentSide.Left : VehicleFitmentSide.Right, 0, Point(group.First().pos));
            }).ToArray();
            return new Vehicle(key, script, file, g, pick: data.pick,
                meshAssetPath: Assets + "Meshes/" + key + "VehicleMesh.asset", meshId: "vehiclemesh." + key,
                faceBuilderName: "build", restPose: pose, axes: axes,
                extraction: new RigHullExtraction
                {
                    FaceExpression = $"build({g}.resolve({pose}))", ViewOptions = pose
                },
                chassisSource: new VehicleChassisSource
                {
                    Wheelbase = ch + "G.wheelbase", FrontTrack = ch + "G.frontWX*2", WheelRadius = ch + "G.wheelR",
                    FrontAxleY = ch + "G.axF", RearAxleY = ch + "G.axR", MaxInnerDeg = ch + "steer.maxInnerDeg",
                    MaxOuterDeg = ch + "steer.maxOuterDeg", TravelFront = ch + "travel.F", TravelRear = ch + "travel.R"
                },
                azimuthAftAnchor: "hitch", azimuthForeAnchor: "hoodLatch",
                vehicleDefPath: asset, vehicleId: data.id, label: data.label);
        }

        static void Bake(string file)
        {
            var v = Describe(file);
            var asset = v.VehicleDefPath;
            if (File.Exists(asset))
            {
                // Upgrade the drawing flags in place, preserving the baked geometry and authored cargo.
                VehicleBodyBakeCli.ApplyFlatTones(AssetDatabase.LoadAssetAtPath<VehicleMeshDef>(v.MeshAssetPath));
                return;
            }
            var data = JsonUtility.FromJson<Pick>(File.ReadAllText(file));
            var mesh = VehicleMeshAssetBaker.Bake(v);
            mesh.TireWidthMeters = data.WHEELS.tire_width_m;
            mesh.HeadLenses = data.LIGHTS.lenses.Where(l => l.lens == "head").Select(l => Point(l.pos)).ToArray();
            mesh.TailLenses = data.LIGHTS.lenses.Where(l => l.lens == "tail").Select(l => Point(l.pos)).ToArray();
            mesh.SeatCount = data.SEATS.Length;
            // trailer-kit-2 owner decision 2. Geometry is measurable but the vertical rating is missing.
            // The pickup plate is display-only even if a receiver rating becomes available.
            mesh.FifthWheel.Published = false;
            if (data.TOW.hitch?.coupling_point?.Length == 3)
            {
                mesh.ReceiverBall = Point(data.TOW.hitch.coupling_point);
                mesh.TowRatingKg = data.TOW.max_kg;
            }
            VehicleBodyBakeCli.ApplyFlatTones(mesh);
            var def = AssetDatabase.LoadAssetAtPath<VehicleDef>(asset);
            def.MassKg = data.BODY.mass_kg;
            def.WorkFleetOnly = true;
            EditorUtility.SetDirty(def);
        }
    }
}
#endif
