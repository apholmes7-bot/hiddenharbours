using System;
using HiddenHarbours.Art;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    public static class DeckMortarRackBaker
    {
        const string Script = "docs/art/rigs/deck-crate-kit/deckMortarRig.js";

        [MenuItem("Hidden Harbours/Rig Baking/Bake deck mortar racks")]
        public static void Bake()
        {
            BakeRack("DeckMortarFour", "deck_mortar_four");
            BakeRack("DeckMortarSix", "deck_mortar_six");
            AssetDatabase.SaveAssets();
        }

        static void BakeRack(string name, string id)
        {
            var prop = new FleetProp(name, Script, name, $"{DeckGearMeshFleet.PropFolder}/{name}.asset",
                "hullprop." + id, new RigPropExtraction
                {
                    FaceBuilderCall = "faces()",
                    PivotCall = "origin()",
                    PrerequisiteRigKeys = new[] { DeckGearMeshFleet.TurntableKey }
                }, Array.Empty<(string, string)>(), name);
            var mesh = RigPropMeshBaker.Bake(prop);
            DeckGearMeshBaker.MarkAsDeckGear(mesh);
            using var host = RigScriptHostFactory.Create();
            RigMeshExtractor.ExtractFrom(host, Script, name, prop.Extraction);
            var root = new GameObject(name);
            try
            {
                var rack = root.AddComponent<DeckMortarRack>();
                rack.Fitting = mesh;
                rack.LaunchPoints = new Transform[(int)host.EvaluateNumber(name + ".sockets.length")];
                for (int i = 0; i < rack.LaunchPoints.Length; i++)
                {
                    float Axis(int a) => (float)host.EvaluateNumber($"{name}.sockets[{i}][{a}]");
                    var point = new GameObject($"Launch_{i + 1:00}").transform;
                    point.SetParent(root.transform, false);
                    point.localPosition = new Vector3(Axis(0), Axis(1), Axis(2));
                    rack.LaunchPoints[i] = point;
                }
                PrefabUtility.SaveAsPrefabAsset(root, $"Assets/_Project/Prefabs/Boats/{name}.prefab", out bool ok);
                if (!ok) throw new InvalidOperationException(name + " export failed");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
