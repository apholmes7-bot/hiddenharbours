using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The figure cut (the 12-17 fifth review: a lone patch of the rower's reflected hair under the dory in calm
    /// drift). A figure aboard a hull is mirrored only up to the top of her hull. Twin of the shader's
    /// <c>HHMeshReflectFigureCutKeeps</c>, and of its <c>dot(float4(wp, 1), plane)</c> height.
    /// </summary>
    public class HullReflectionFigureCutTests
    {
        [Test]
        public void TheFigureCut_KeepsHerCrewUpToTheTopOfHerHull()
        {
            var cut = new Vector4(0.7f, 1f, 0f, 0f);
            Assert.IsTrue(HullMeshReflection.FigureCutKeeps(0.69f, cut));
            Assert.IsTrue(HullMeshReflection.FigureCutKeeps(0.7f, cut));
            Assert.IsFalse(HullMeshReflection.FigureCutKeeps(0.71f, cut));
            Assert.IsTrue(HullMeshReflection.FigureCutKeeps(9f, Vector4.zero), "off: everything kept");
            Assert.AreEqual(Vector4.zero, HullMeshReflection.FigureCut(null, null, Vector4.zero), "no hull mesh: off");
            Assert.AreEqual(2.5f, HullMeshReflection.FigureCutKeepsHeight(new Vector3(1f, 2f, 3f),
                                                                          new Vector4(0f, 1f, 0f, 0.5f)), 1e-6f);
        }

        [Test]
        public void TheFigureCut_IsTheTopOfHerHullMesh()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                go.transform.position = new Vector3(0f, 2f, 0f);
                Mesh mesh = go.GetComponent<MeshFilter>().sharedMesh;
                // A plane measuring height along +y from y = 0: the unit cube at y 2 reaches 2.5.
                Vector4 cut = HullMeshReflection.FigureCut(go.GetComponent<MeshRenderer>(), mesh, new Vector4(0f, 1f, 0f, 0f));
                Assert.AreEqual(2.5f, cut.x, 1e-5f);
                Assert.AreEqual(1f, cut.y, 1e-6f, "on");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void AFigureAmidships_IsCutAtTheGunwaleBesideHim_NotAtTheStemHead()
        {
            // A sheered hull: stem and stern heads 1 m up at y = -2 and 2, gunwale 0.5 m up amidships.
            var go = new GameObject("sheer");
            var mesh = new Mesh
            {
                vertices = new[]
                {
                    new Vector3(0f, -2f, 0f), new Vector3(0f, -2f, 1f), new Vector3(-0.5f, 0f, 0f),
                    new Vector3(0.5f, 0f, 0.5f), new Vector3(0f, 2f, 0f), new Vector3(0f, 2f, 1f),
                },
                triangles = new[] { 0, 1, 2, 2, 3, 4, 4, 5, 3 },
            };
            try
            {
                var renderer = go.AddComponent<MeshRenderer>();
                var plane = new Vector4(0f, 0f, 1f, 0f);
                var amidships = new Bounds(new Vector3(0f, 0f, 0.6f), new Vector3(0.4f, 0.4f, 1.2f));
                Assert.AreEqual(0.5f, HullMeshReflection.FigureCut(renderer, mesh, plane, amidships).x, 1e-5f,
                    "amidships: the gunwale beside him");
                var byTheStem = new Bounds(new Vector3(0f, 1.9f, 0.6f), new Vector3(0.4f, 0.2f, 1.2f));
                Assert.AreEqual(1f, HullMeshReflection.FigureCut(renderer, mesh, plane, byTheStem).x, 1e-5f,
                    "by the stem: the stem head");
                Assert.AreEqual(1f, HullMeshReflection.FigureCut(renderer, mesh, plane).x, 1e-5f,
                    "the whole hull: her highest point");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(mesh);
            }
        }
    }
}
