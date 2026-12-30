#if UNITY_EDITOR
using System;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public sealed class LensTestPower : MonoBehaviour, IRoadLightSwitch
    {
        public bool RunningLights => true;
    }

    public class VehicleLensTests
    {
        [Test]
        public void EveryVehicleGlowsAtEachLensAndThrowsOneBeamPerSide()
        {
            var ids = AssetDatabase.FindAssets("t:VehicleMeshDef", new[] { "Assets/_Project/Data/Vehicles/Meshes" });
            Assert.IsNotEmpty(ids);
            var root = new GameObject("Vehicle", typeof(LensTestPower));
            try
            {
                var lamps = new GameObject("Lights").AddComponent<RoadLamps>();
                lamps.transform.SetParent(root.transform, false);
                foreach (string guid in ids)
                {
                    var d = AssetDatabase.LoadAssetAtPath<VehicleMeshDef>(AssetDatabase.GUIDToAssetPath(guid));
                    lamps.Fit(root.transform, d);
                    var heads = d.HeadLenses ?? Array.Empty<Vector3>();
                    var lights = lamps.GetComponentsInChildren<SceneLight>();
                    var glows = lights.Where(l => l.DrawsBloom && l.transform.position.y > 0);
                    CollectionAssert.AreEquivalent(heads, glows.Select(Socket).ToArray(), d.Id);
                    var beams = lights.Where(l => l.Shape == SceneLight.LightShape.Cone).ToArray();
                    var sides = heads.Select(p => Math.Sign(p.x)).Distinct().ToArray();
                    Assert.AreEqual(sides.Length, beams.Length, d.Id);
                    foreach (int side in sides)
                    {
                        var points = heads.Where(p => Math.Sign(p.x) == side).ToArray();
                        var beam = beams.Single(l => Math.Sign(l.transform.position.x) == side);
                        var centre = new Vector3(points.Average(p => p.x), points.Average(p => p.y), points.Average(p => p.z));
                        Assert.AreEqual(centre, Socket(beam), d.Id);
                        Assert.IsFalse(beam.DrawsBloom, d.Id);
                        Assert.AreEqual(d.HeadlightRange, beam.ReachMetres, d.Id);
                        Assert.AreEqual(d.HeadlightHalfAngle, beam.ConeHalfAngle, d.Id);
                        Assert.AreEqual(d.RoadPoolIntensity, beam.Intensity, d.Id);
                    }
                    CollectionAssert.AreEquivalent(d.TailLenses ?? Array.Empty<Vector3>(),
                        lights.Where(l => l.transform.position.y < 0).Select(Socket).ToArray(), d.Id);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static Vector3 Socket(SceneLight light) =>
            new Vector3(light.transform.position.x, light.transform.position.y, light.LampHeightMeters);

        [Test]
        public void EverySocketIsMirroredAndOnItsOwnGlass()
        {
            var ids = AssetDatabase.FindAssets("t:VehicleMeshDef", new[] { "Assets/_Project/Data/Vehicles/Meshes" });
            Assert.IsNotEmpty(ids);
            foreach (string guid in ids)
            {
                var d = AssetDatabase.LoadAssetAtPath<VehicleMeshDef>(AssetDatabase.GUIDToAssetPath(guid));
                bool trailer = d.Id.StartsWith("vehiclemesh.trailer_", StringComparison.Ordinal);
                Check(d, d.HeadLenses, true, trailer);
                Check(d, d.TailLenses, false, trailer);
            }
        }

        static void Check(VehicleMeshDef d, Vector3[] points, bool head, bool optional)
        {
            string label = d.Id + (head ? " head" : " tail");
            if (optional && (points == null || points.Length == 0)) return;
            Assert.IsNotEmpty(points, label);
            bool twin = d.Id is "vehiclemesh.aero_semi" or "vehiclemesh.classic_semi" or
                "vehiclemesh.cabover_box" or "vehiclemesh.conv_box" or "vehiclemesh.hightop_van" or "vehiclemesh.modern_3500";
            if (head && twin) Assert.AreEqual(4, points.Length, label);
            foreach (var p in points)
            {
                Assert.AreEqual(1, Array.FindAll(points, q => q == new Vector3(-p.x, p.y, p.z)).Length, label + p);
                Assert.Positive(head ? p.y : -p.y, label + p);
                // On the shared-glass rigs the highest fog pod ends below the
                // lowest projector. A universal height limit would reject quads.
                if (head && (twin || d.Id is "vehiclemesh.modern_2500" or "vehiclemesh.modern_350"))
                    Assert.GreaterOrEqual(p.z, .9f, label + " on bumper " + p);

                bool found = OnGlass(d.Mesh, d.Ramps, p, head, d.Id);
                foreach (var part in d.Wheels)
                {
                    if (found) break;
                    if (part.Slot is "Hood" or "CabTilt" or "ForkF")
                        found = OnGlass(part.Prop.Mesh, part.Prop.Ramps, p, head, d.Id);
                }
                Assert.IsTrue(found, label + " misses glass at " + p.ToString("F5"));
            }
        }

        // Shoot along rig Y through the socket. Flat panes must be hit within
        // 3 mm. Thick lenses can enclose a socket between front and back faces.
        static bool OnGlass(Mesh mesh, HullMeshDef.Ramp[] ramps, Vector3 p, bool head, string id)
        {
            var v = mesh.vertices;
            var uv = mesh.uv;
            var t = mesh.triangles;
            bool front = false, back = false;
            for (int i = 0; i < t.Length; i += 3)
            {
                var ramp = ramps[Mathf.RoundToInt(uv[t[i]].x)].Colors;
                Color32 c = ramp[ramp.Length - 1];
                int rgb = (c.r << 16) | (c.g << 8) | c.b;
                // Ramp highlights for legacy head, working road head, the
                // 3500's smoked projector glass, and red rear lenses.
                if (head ? rgb != 0xb0c7c8 && rgb != 0xf2f4e9 && !(id == "vehiclemesh.modern_3500" && rgb == 0x96b6ba)
                         : rgb != 0xe4573f) continue;

                Vector3 a = v[t[i]], b = v[t[i + 1]] - a, e = v[t[i + 2]] - a, q = p - a;
                float det = b.x * e.z - b.z * e.x;
                if (Mathf.Abs(det) < 1e-9f) continue;
                float u = (q.x * e.z - q.z * e.x) / det;
                float w = (q.z * b.x - q.x * b.z) / det;
                if (u < -.0001f || w < -.0001f || u + w > 1.0001f) continue;
                float dy = q.y - u * b.y - w * e.y;
                if (Mathf.Abs(dy) >= .055f) continue; // deepest solid lens is 106 mm
                front |= dy < .003f;
                back |= dy > -.003f;
                if (front && back) return true;
            }
            return false;
        }
    }
}
#endif
