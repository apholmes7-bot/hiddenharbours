using System.IO;
using System.Linq;
using HiddenHarbours.Boats;
using HiddenHarbours.Tools.RigBaking;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    public static partial class RicePointLayer
    {
        const string WreckFolder = "Assets/_Project/Data/Wrecks/";
        const string MeshPath = WreckFolder + "RptWreckHullMesh.asset";
        const string VisualPath = WreckFolder + "RptWreckVisual.asset";

        [MenuItem("Hidden Harbours/Rice Point/Bake derelict")]
        public static void BakeWreck()
        {
            var wreck = AssetDatabase.LoadAssetAtPath<WreckDef>(WreckFolder + "RicePointSternTrawler.asset");
            var info = Read(Kit + "gameplay/RptWreck.gameplay.json");
            var pose = info.Get("pose");
            if (At(pose) != wreck.Position || Number(pose.Get("heading")) != wreck.HeadingDegrees ||
                Number(pose.Get("heel")) != wreck.HeelDegrees)
                throw new InvalidDataException("Reissue the heeled outline for the new wreck pose.");
            var mesh = RigMeshAssetBaker.Bake(Kit + "rptWreck.js", "RptWreck", MeshPath,
                "hullmesh.rpt_wreck", new RigHullExtraction { FaceExpression = "faceList()" });
            var visual = AssetDatabase.LoadAssetAtPath<BoatVisualDef>(VisualPath);
            if (!visual)
            {
                visual = ScriptableObject.CreateInstance<BoatVisualDef>();
                visual.Id = "visual.rpt_wreck";
                AssetDatabase.CreateAsset(visual, VisualPath);
            }
            visual.Variant = wreck.Hull.Visual.Variant;
            visual.HullMesh = mesh;
            wreck.BeachedVisual = visual;
            wreck.Paint = null;
            wreck.SolidOutline = info.Get("footprint").Get("solid").Items.Select(XY).ToArray();
            EditorUtility.SetDirty(visual);
            EditorUtility.SetDirty(wreck);
            AssetDatabase.SaveAssets();
        }
    }
}
