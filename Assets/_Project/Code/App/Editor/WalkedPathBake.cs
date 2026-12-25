using System;
using System.IO;
using System.Linq;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    public static class WalkedPathBake
    {
        const string Plan = "Assets/_Project/Data/Terrain/StPetersPlan";
        const string Output = "Assets/_Project/Resources/StPetersWalkedPaths.asset";

        public static WalkedPathMap.Line[] ReadPlan() =>
            Directory.GetFiles(Plan, "Path_*.asset").OrderBy(p => p, StringComparer.Ordinal)
                .Select(p => AssetDatabase.LoadAssetAtPath<PathDef>(p.Replace('\\','/')))
                .Where(d => d.Weight > 0)
                .Select(d => new WalkedPathMap.Line {
                    PathId = d.Id, Width = d.Width,
                    Points = d.Points.Length > 0 ? d.Points : d.JoinPoints
                }).Where(line => line.Points.Length > 1).ToArray();

        [MenuItem("Hidden Harbours/World/Bake St Peters walked paths")]
        public static void Bake()
        {
            var map = AssetDatabase.LoadAssetAtPath<WalkedPathMap>(Output);
            if (!map)
            {
                map = ScriptableObject.CreateInstance<WalkedPathMap>();
                AssetDatabase.CreateAsset(map, Output);
            }
            map.RegionId = "region.st_peters";
            map.Paths = ReadPlan();
            EditorUtility.SetDirty(map);
            AssetDatabase.SaveAssetIfDirty(map);
        }
    }
}
