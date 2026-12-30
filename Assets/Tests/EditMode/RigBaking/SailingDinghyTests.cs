using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// The sailing dinghy's drawn sail against the rig it comes from. The game lays the cloth itself every
    /// frame (<see cref="SailRigMath"/>), so the rig's own faces are the ruler, not a copy of the maths.
    /// </summary>
    public class SailingDinghyTests
    {
        const string RigPath = "docs/art/rigs/dinghyIsoRig.js";
        const string VisualPath = "Assets/_Project/Data/Boats/Visuals/SailingDinghyIso.asset";
        const string HullPath = "Assets/_Project/Data/Boats/SailingDinghy.asset";

        static BoatVisualDef Visual() => AssetDatabase.LoadAssetAtPath<BoatVisualDef>(VisualPath);
        static BoatHullDef Hull() => AssetDatabase.LoadAssetAtPath<BoatHullDef>(HullPath);

        IRigScriptHost _host;

        [OneTimeSetUp]
        public void LoadTheRig()
        {
            _host = RigScriptHostFactory.Create();
            _host.Execute(HullPaintSchemeBaker.ReadRigSource(RigPath));
        }

        [OneTimeTearDown]
        public void DropTheRig() => _host?.Dispose();

        static string F(float v) => v.ToString("R", CultureInfo.InvariantCulture);

        float[] Numbers(string js)
        {
            string joined = _host.EvaluateString($"(function(){{return ({js}).join(',');}})()");
            return joined.Length == 0 ? Array.Empty<float>()
                : joined.Split(',').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray();
        }

        static IEnumerable<(float Awa, float Aws, float Main, float Hoist, float Rudder)> States()
        {
            foreach (float awa in new[] { -170f, -120f, -90f, -45f, -30f, -10f, 0f, 10f, 30f, 45f, 90f, 120f, 170f })
                foreach (float hoist in new[] { 0f, 0.5f, 1f })
                {
                    yield return (awa, 12f, 0.8f, hoist, 0.4f);
                    yield return (awa, 5f, 0.1f, hoist, -1f);
                }
        }

        [Test]
        public void ThePoseLaw_IsTheRigsOwn()
        {
            SailRigDef rig = Visual().SailRig;
            foreach (var s in States())
                foreach (int crew in new[] { 0, 1 })
                {
                    float[] want = Numbers("(function(){var p=DinghyIso.sailPose({awa:" + F(s.Awa) + ",aws:" + F(s.Aws) +
                        ",main:" + F(s.Main) + ",hoist:" + F(s.Hoist) + ",crew:" + crew + ",frame:3});" +
                        "return [p.boom,p.fill,p.luff,p.heel,p.irons?1:0];})()");
                    SailPose got = SailRigMath.Pose(rig, s.Awa, s.Aws, s.Main, s.Hoist, Mathf.Abs(s.Awa) < 25f, crew > 0, 3f);
                    string at = $"awa {s.Awa}, {s.Aws} kn, sheet {s.Main}, hoist {s.Hoist}, crew {crew}";
                    Assert.AreEqual(want[0], got.BoomDegrees, 0.01f, at + ": boom");
                    Assert.AreEqual(want[1], got.Fill, 0.001f, at + ": fill");
                    Assert.AreEqual(want[2], got.Luff, 0.001f, at + ": luff");
                    Assert.AreEqual(want[3], got.HeelDegrees, 0.01f, at + ": heel");
                    Assert.AreEqual(want[4] > 0f, got.InIrons, at + ": irons");
                }
        }

        [Test]
        public void EveryFaceSheLays_IsTheRigsOwnFace()
        {
            SailRigDef rig = Visual().SailRig;
            int corners = SailRigMath.QuadCount(rig) * 4;
            var v = new Vector3[corners];
            var n = new Vector3[corners];
            foreach (var s in States())
            {
                string at = $"awa {s.Awa}, {s.Aws} kn, sheet {s.Main}, hoist {s.Hoist}, rudder {s.Rudder}";
                string state = "{awa:" + F(s.Awa) + ",aws:" + F(s.Aws) + ",main:" + F(s.Main) + ",hoist:" + F(s.Hoist) +
                               ",rudder:" + F(s.Rudder) + ",crew:1,frame:3}";
                float[] want = Numbers("DinghyIso.partFaces('sail'," + state + ").concat(DinghyIso.partFaces('rudder'," + state +
                                       ").filter(function(f){return f.mat==='spar';})).map(function(f){return f.v.map(" +
                                       "function(c){return c.join(',');}).join(',');})");
                SailPose pose = SailRigMath.Pose(rig, s.Awa, s.Aws, s.Main, s.Hoist, Mathf.Abs(s.Awa) < 25f, true, 3f);
                SailRigMath.Lay(rig, pose, 3f, s.Rudder * 35f, s.Awa >= 0f ? 1f : -1f, v, n);

                int face = 0;
                for (int q = 0; q < corners; q += 4)
                {
                    if (v[q] == v[q + 1] && v[q] == v[q + 2] && v[q] == v[q + 3]) continue;   // not there this frame
                    Assert.Less(face * 12, want.Length, at + ": she lays more faces than the rig draws");
                    for (int c = 0; c < 4; c++)
                    {
                        var w = new Vector3(want[face * 12 + c * 3], want[face * 12 + c * 3 + 1], want[face * 12 + c * 3 + 2]);
                        Assert.Less(Vector3.Distance(w, v[q + c]), 0.002f, $"{at}: face {face}, corner {c}: {v[q + c]:F4}, rig {w:F4}");
                    }
                    face++;
                }
                Assert.AreEqual(want.Length / 12, face, at + ": faces drawn");
            }
        }

        [Test]
        public void TheBakedFitting_HoldsHerFacesInTheOrderSheLaysThem()
        {
            SailRigDef rig = Visual().SailRig;
            Mesh mesh = rig.SailMesh.Mesh;
            int corners = SailRigMath.QuadCount(rig) * 4;
            Assert.AreEqual(corners, mesh.vertexCount);
            var v = new Vector3[corners];
            var n = new Vector3[corners];
            // HullPropFleet.DinghySailBakeState
            SailPose pose = SailRigMath.Pose(rig, 60f, 10f, 0.7f, 0.5f, false, true, 2f);
            SailRigMath.Lay(rig, pose, 2f, 0.3f * 35f, 1f, v, n);
            Vector3[] baked = mesh.vertices, normals = mesh.normals;
            Vector3 pivot = rig.SailMesh.PivotLocalMeters;
            for (int i = 0; i < corners; i++)
            {
                Assert.Less(Vector3.Distance(baked[i], v[i]), 0.002f, $"corner {i}: baked {baked[i]:F4}, laid {v[i]:F4}, pivot {pivot}");
                Assert.Greater(Vector3.Dot(normals[i], n[i]), 0.99f, $"corner {i}: normal baked {normals[i]:F3}, laid {n[i]:F3}");
            }
        }

        [Test]
        public void TheTillerExtension_StartsWhereTheTurnedTillerEnds()
        {
            BoatVisualDef visual = Visual();
            foreach (float helm in new[] { -35f, 0f, 20f, 35f })
            {
                Vector3 pivot = visual.HelmBarMesh.PivotLocalMeters;
                Vector3 straight = SailRigMath.TillerEnd(visual.SailRig, 0f);
                // The bar turns by minus the helm about its own axis: HelmBarPose's rule.
                Vector3 turned = pivot + Quaternion.AngleAxis(-helm, visual.HelmBarMesh.SteerAxisLocal) * (straight - pivot);
                Assert.Less(Vector3.Distance(turned, SailRigMath.TillerEnd(visual.SailRig, helm)), 0.03f, $"helm {helm}");
                if (helm > 0f) Assert.Less(turned.x, 0f, "to go to starboard the tiller is pushed to port");
            }
        }

        [Test]
        public void HerPicturesTurnTheWayHerRigTurns()
        {
            using IRigScriptHost host = RigScriptHostFactory.Create();
            host.Execute(SailingDinghyBaker.Expose("projVert", "camBasis", "CELL"));
            double bow = host.EvaluateNumber(
                "DinghyIso.projVert(0,2,0,DinghyIso.camBasis({dir:2}),DinghyIso.CELL).sx-DinghyIso.CELL.cx");
            Assert.Greater(System.Math.Abs(bow), 10.0, "at a quarter turn she lies along the screen");
            Assert.AreEqual(bow < 0, Visual().HullMesh.AzimuthCounterClockwise, $"the rig puts her bow at {bow:0} px");
        }

        [Test]
        public void SheFloatsAtHerDrawnWaterline_WithADeckAPlaceToSitAndASail()
        {
            BoatVisualDef visual = Visual();
            BoatHullDef hull = Hull();
            Assert.AreEqual("boat.sailing_dinghy", hull.Id);
            Assert.AreSame(visual, hull.Visual);
            Assert.AreEqual((float)_host.EvaluateNumber("DinghyIso.DWL"), visual.HullMesh.RestingDraftMeters, 0.001f);
            Assert.IsTrue(hull.HasSailPlan, "a hull with a sail carries a polar");
            Assert.AreEqual("sailpolar.dinghy_iso", hull.SailPolar.Id);
            Assert.IsNotNull(visual.Deck, "boarded and left over her own measured deck");
            Assert.IsTrue(visual.SeatsAtTiller(hull.Propulsion), "steered sitting down");
            Assert.AreEqual(35f, visual.HelmBarMesh.MaxSteerDegrees, 0.01f);
            Assert.AreEqual(20f, visual.SailRig.HeelMaxDegrees, 0.01f);
        }
    }
}
